using System.Diagnostics;
using System.IO.Pipes;
using System.Net;
using System.Net.NetworkInformation;
using System.Numerics;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

// IpGuard prototype service v0.1
// Local-only Windows service: pulls public IP blocklists, optionally enforces
// them inbound AND outbound through Windows Firewall rules, serves status to
// the bilingual client over a named pipe. Default mode is Monitor (no rules).
// Stopping the service removes its rules (clean fail-open).

internal static class Program
{
    public static async Task Main(string[] args)
    {
        var engine = new Engine();
        if (args.Contains("--once"))
        {
            await engine.RefreshAllAsync(force: true);
            Console.WriteLine(engine.StatusJson());
            return;
        }
        if (args.Contains("--console"))
        {
            Console.WriteLine("IpGuard console mode. Ctrl+C to stop.");
            using var cts = new CancellationTokenSource();
            Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };
            await engine.RunAsync(cts.Token);
            return;
        }
        ServiceBase.Run(new IpGuardService(engine));
    }
}

internal sealed class IpGuardService : ServiceBase
{
    private readonly Engine _engine;
    private CancellationTokenSource? _cts;
    public IpGuardService(Engine engine) { _engine = engine; ServiceName = "IpGuard"; }
    protected override void OnStart(string[] args)
    {
        _cts = new CancellationTokenSource();
        _ = Task.Run(() => _engine.RunAsync(_cts.Token));
    }
    protected override void OnStop()
    {
        _cts?.Cancel();
        _engine.RemoveOwnRules();
    }
}

internal sealed record FeedDef(string Id, string Url, string Kind, string Tier,
    double IntervalHours, int Min, int Max, int Precision);

internal sealed class FeedState
{
    public string Id { get; set; } = "";
    public int Count { get; set; }
    public DateTime? LastSuccessUtc { get; set; }
    public string? LastError { get; set; }
    public List<Cidr> Ranges { get; set; } = new();
    public List<string> Domains { get; set; } = new();
}

internal sealed class Config
{
    public string Mode { get; set; } = "Monitor"; // Monitor | Block
    public DateTime? PausedUntilUtc { get; set; }
    public Dictionary<string, bool> Categories { get; set; } = new();
    public List<string> Allowlist { get; set; } = new();
}

internal readonly struct Cidr
{
    public string Text { get; }
    public int Family { get; }
    public BigInteger Start { get; }
    public BigInteger End { get; }
    private Cidr(string text, int family, BigInteger start, BigInteger end)
        => (Text, Family, Start, End) = (text, family, start, end);

    public static bool TryParse(string text, out Cidr cidr)
    {
        cidr = default;
        try
        {
            var parts = text.Trim().Split('/');
            var ip = IPAddress.Parse(parts[0]);
            var bytes = ip.GetAddressBytes();
            int prefix = parts.Length == 2 ? int.Parse(parts[1]) : bytes.Length * 8;
            if (prefix < 0 || prefix > bytes.Length * 8) return false;
            var le = bytes.Reverse().Concat(new byte[] { 0 }).ToArray();
            var value = new BigInteger(le);
            int host = bytes.Length * 8 - prefix;
            var start = (value >> host) << host;
            var end = start + ((BigInteger.One << host) - 1);
            cidr = new Cidr($"{parts[0]}/{prefix}", bytes.Length, start, end);
            return true;
        }
        catch { return false; }
    }

    public bool Contains(IPAddress ip)
    {
        var bytes = ip.GetAddressBytes();
        if (bytes.Length != Family) return false;
        var value = new BigInteger(bytes.Reverse().Concat(new byte[] { 0 }).ToArray());
        return value >= Start && value <= End;
    }

    public bool Overlaps(Cidr other) =>
        Family == other.Family && Start <= other.End && other.Start <= End;
}

internal partial class Engine
{
    private static readonly FeedDef[] Feeds =
    {
        new("spamhaus-drop",  "https://www.spamhaus.org/drop/drop.txt",   "ip", "Block",   12, 500, 5000, 98),
        new("spamhaus-drop6", "https://www.spamhaus.org/drop/dropv6.txt", "ip", "Block",   12, 10,  1000, 98),
        new("dshield",        "https://feeds.dshield.org/block.txt",      "ip", "Block",   1,  5,   100,  90),
        new("et-compromised", "https://rules.emergingthreats.net/blockrules/compromised-ips.txt",
                                                                             "ip", "Block", 12, 100, 10000, 80),
        new("gr-catalogue",   "https://cyber.gov.gr/ethnikos-katalogos-apokleismoy-kakovoylon-istotopon/",
                                                                             "domain", "Block", 12, 1, 5000, 95),
    };

    private static readonly string[] DefaultAllow =
    {
        "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "100.64.0.0/10",
        "127.0.0.0/8", "169.254.0.0/16", "224.0.0.0/4", "240.0.0.0/4",
        "::1/128", "fe80::/10", "fc00::/7", "ff00::/8"
    };

    private readonly string _dataDir;
    private readonly string _cacheDir;
    private readonly Config _config;
    private readonly Dictionary<string, FeedState> _state = new();
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(30) };
    private readonly SemaphoreSlim _gate = new(1, 1);
    private List<RecentBlock> _recent = new();
    private int _blocksToday;
    private int _uniqueIps;
    private bool _logPresent;

    public Engine()
    {
        _dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "IpGuard");
        _cacheDir = Path.Combine(_dataDir, "cache");
        Directory.CreateDirectory(_cacheDir);
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("IpGuard/0.1 (local prototype)");
        _config = LoadConfig();
        foreach (var feed in AllFeeds.Where(FeedEnabled)) _state[feed.Id] = LoadCache(feed);
    }

    private string ConfigPath => Path.Combine(_dataDir, "config.json");
    private Config LoadConfig()
    {
        try
        {
            if (File.Exists(ConfigPath))
                return JsonSerializer.Deserialize<Config>(File.ReadAllText(ConfigPath)) ?? new Config();
        }
        catch { }
        return new Config();
    }
    private void SaveConfig() =>
        File.WriteAllText(ConfigPath, JsonSerializer.Serialize(_config,
            new JsonSerializerOptions { WriteIndented = true }));

    private FeedState LoadCache(FeedDef feed)
    {
        var state = new FeedState { Id = feed.Id };
        try
        {
            var file = Path.Combine(_cacheDir, feed.Id + ".txt");
            var meta = Path.Combine(_cacheDir, feed.Id + ".meta");
            if (!File.Exists(file)) return state;
            foreach (var line in File.ReadAllLines(file))
            {
                if (feed.Kind == "ip" && Cidr.TryParse(line, out var c)) state.Ranges.Add(c);
                else if (feed.Kind == "domain" && line.Length > 0) state.Domains.Add(line);
            }
            state.Count = feed.Kind == "ip" ? state.Ranges.Count : state.Domains.Count;
            if (File.Exists(meta) && DateTime.TryParse(File.ReadAllText(meta), null,
                    System.Globalization.DateTimeStyles.RoundtripKind, out var when))
                state.LastSuccessUtc = when;
        }
        catch { }
        return state;
    }

    private void SaveCache(FeedDef feed, FeedState state)
    {
        var lines = feed.Kind == "ip"
            ? state.Ranges.Select(r => r.Text)
            : state.Domains;
        File.WriteAllLines(Path.Combine(_cacheDir, feed.Id + ".txt"), lines);
        File.WriteAllText(Path.Combine(_cacheDir, feed.Id + ".meta"),
            state.LastSuccessUtc?.ToString("o") ?? "");
    }

    public async Task RunAsync(CancellationToken ct)
    {
        _ = Task.Run(() => PipeLoopAsync(ct), ct);
        while (!ct.IsCancellationRequested)
        {
            await RefreshAllAsync(force: false);
            ParseFirewallLog();
            WriteStatusFile();
            try { await Task.Delay(TimeSpan.FromMinutes(1), ct); }
            catch (TaskCanceledException) { break; }
        }
        RemoveOwnRules();
    }

    public async Task RefreshAllAsync(bool force)
    {
        await _gate.WaitAsync();
        try
        {
            bool changed = false;
            foreach (var feed in Feeds)
            {
                var state = _state[feed.Id];
                bool due = force || state.LastSuccessUtc is null ||
                    DateTime.UtcNow - state.LastSuccessUtc.Value >
                        TimeSpan.FromHours(feed.IntervalHours);
                if (!due) continue;
                if (await FetchFeedAsync(feed, state)) changed = true;
            }
            if (_config.PausedUntilUtc is { } until && until <= DateTime.UtcNow)
            {
                _config.PausedUntilUtc = null;
                SaveConfig();
                changed = true;
            }
            if (changed || force) Enforce();
        }
        finally { _gate.Release(); }
    }

    private async Task<bool> FetchFeedAsync(FeedDef feed, FeedState state)
    {
        try
        {
            using var resp = await _http.GetAsync(feed.Url,
                HttpCompletionOption.ResponseHeadersRead);
            resp.EnsureSuccessStatusCode();
            if (resp.Content.Headers.ContentLength > 5_000_000)
                throw new InvalidOperationException("feed too large");
            var text = feed.Kind == "category" ? await FetchCategoryTextAsync(feed, CancellationToken.None) : await resp.Content.ReadAsStringAsync();
            if (feed.Kind != "category" && text.Length > 5_000_000) throw new InvalidOperationException("feed too large");

            var ranges = new List<Cidr>();
            var domains = new List<string>();
            if (feed.Kind == "category") { ranges = ParseP2p(text).Distinct().ToList(); } else if (feed.Kind == "domain")
            {
                domains = Regex.Matches(text, @"hxxps?://([^/\s""'<]+)")
                    .Select(m => m.Groups[1].Value.ToLowerInvariant())
                    .Distinct().ToList();
            }
            else if (feed.Id == "dshield")
            {
                foreach (var line in text.Split('\n'))
                {
                    var f = line.Trim().Split('\t');
                    if (f.Length >= 3 && Cidr.TryParse($"{f[0]}/{f[2]}", out var c))
                        ranges.Add(c);
                }
            }
            else
            {
                foreach (var line in text.Split('\n'))
                {
                    var token = line.Trim().Split(' ', '\t', ';')[0];
                    if (Cidr.TryParse(token, out var c)) ranges.Add(c);
                }
            }
            ranges = ranges.GroupBy(r => r.Text).Select(g => g.First()).ToList();
            int count = feed.Kind == "domain" ? domains.Count : ranges.Count;
            if (count < feed.Min || count > feed.Max)
                throw new InvalidOperationException(
                    $"count {count} outside sane bounds {feed.Min}-{feed.Max}");

            state.Ranges = ranges;
            state.Domains = domains;
            state.Count = count;
            state.LastSuccessUtc = DateTime.UtcNow;
            state.LastError = null;
            SaveCache(feed, state);
            return true;
        }
        catch (Exception ex)
        {
            state.LastError = ex.Message; // keep last good data
            return false;
        }
    }

    private List<Cidr> AllowRanges()
    {
        var list = new List<Cidr>();
        foreach (var text in DefaultAllow.Concat(_config.Allowlist))
            if (Cidr.TryParse(text, out var c)) list.Add(c);
        return list;
    }

    private bool Paused => _config.PausedUntilUtc is { } u && u > DateTime.UtcNow;

    private void Enforce()
    {
        if (_config.Mode != "Block" || Paused)
        {
            RemoveOwnRules();
            return;
        }
        var allow = AllowRanges();
        var generation = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var newRules = new List<string>();
        var unionRanges = new List<Cidr>();
        foreach (var feed in AllFeeds.Where(FeedEnabled))
        {
            if (feed.Tier != "Block" || feed.Kind == "domain") continue;
            if (!_state.TryGetValue(feed.Id, out var feedState) || feedState.Ranges.Count == 0) continue;
            unionRanges.AddRange(feedState.Ranges);
        }
        var unionTexts = UnionRangeTexts(unionRanges, allow);
        var unionChunks = unionTexts.Chunk(400).ToList();
        for (var i = 0; i < unionChunks.Count; i++)
        {
            foreach (var dir in new[] { "in", "out" })
            {
                var remote = string.Join(",", unionChunks[i]);
                var ruleName = $"IpGuard-union-{dir}-{generation}-{i}";
                if (RunNetsh($"advfirewall firewall add rule name=\"{ruleName}\" dir={dir} action=block remoteip={remote} profile=any enable=yes"))
                    newRules.Add(ruleName);
            }
        }
        ApplyHostsBlock();        var oldRules = ReadRuleState();
        File.WriteAllLines(Path.Combine(_dataDir, "rules.txt"), newRules);
        foreach (var old in oldRules.Except(newRules))
            RunNetsh($"advfirewall firewall delete rule name=\"{old}\"");
    }

    private const string HostsBegin = "# BEGIN IpGuard Greek catalogue"; private const string HostsEnd = "# END IpGuard Greek catalogue"; private const string HostsPath = @"C:\Windows\System32\drivers\etc\hosts"; private void ApplyHostsBlock() { try { if (!_state.TryGetValue("gr-catalogue", out var feedState)) return; var domains = feedState.Domains.Select(d => d.Trim().TrimEnd('.').ToLowerInvariant()).Where(d => d.Length > 0 && d.Contains('.') && d.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '.') && d != "gov.gr" && !d.EndsWith(".gov.gr", StringComparison.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToList(); var existing = File.Exists(HostsPath) ? File.ReadAllText(HostsPath) : ""; var kept = StripHostsSection(existing).TrimEnd(); var lines = new List<string> { HostsBegin }; foreach (var domain in domains) { lines.Add($"0.0.0.0 {domain}"); if (!domain.StartsWith("www.", StringComparison.OrdinalIgnoreCase)) lines.Add($"0.0.0.0 www.{domain}"); } lines.Add(HostsEnd); var updated = (kept.Length > 0 ? kept + Environment.NewLine + Environment.NewLine : "") + string.Join(Environment.NewLine, lines) + Environment.NewLine; if (!string.Equals(existing, updated, StringComparison.Ordinal)) File.WriteAllText(HostsPath, updated); } catch { } } private void RemoveHostsBlock() { try { if (!File.Exists(HostsPath)) return; var existing = File.ReadAllText(HostsPath); var updated = StripHostsSection(existing); if (!string.Equals(existing, updated, StringComparison.Ordinal)) File.WriteAllText(HostsPath, updated.TrimEnd() + Environment.NewLine); } catch { } } private static string StripHostsSection(string content) { var lines = content.Replace(((char)13).ToString() + (char)10, ((char)10).ToString()).Split((char)10); var kept = new List<string>(); var inSection = false; foreach (var line in lines) { var trimmed = line.Trim(); if (trimmed == HostsBegin) { inSection = true; continue; } if (trimmed == HostsEnd) { inSection = false; continue; } if (!inSection) kept.Add(line); } return string.Join(Environment.NewLine, kept).TrimEnd() + Environment.NewLine; } private List<string> ReadRuleState()
    {
        try
        {
            var file = Path.Combine(_dataDir, "rules.txt");
            return File.Exists(file) ? File.ReadAllLines(file).ToList() : new();
        }
        catch { return new(); }
    }

    public void RemoveOwnRules() { RemoveHostsBlock(); RemoveOwnRulesCore(); } private void RemoveOwnRulesCore()
    {
        foreach (var name in ReadRuleState())
            RunNetsh($"advfirewall firewall delete rule name=\"{name}\"");
        try { File.WriteAllText(Path.Combine(_dataDir, "rules.txt"), ""); } catch { }
    }

    private static bool RunNetsh(string args)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo("netsh", args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });
            if (p is null) return false;
            p.WaitForExit(30_000);
            return p.ExitCode == 0;
        }
        catch { return false; }
    }

    private void ParseFirewallLog()
    {
        _recent = new();
        _blocksToday = 0;
        _uniqueIps = 0;
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),
            "LogFiles", "Firewall", "pfirewall.log");
        _logPresent = File.Exists(path);
        if (!_logPresent) return;
        try
        {
            var today = DateTime.Now.ToString("yyyy-MM-dd");
            var seen = new HashSet<string>();
            string[] lines;
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read,
                       FileShare.ReadWrite))
            using (var sr = new StreamReader(fs))
                lines = sr.ReadToEnd().Split('\n');
            foreach (var line in lines.TakeLast(50_000))
            {
                var f = line.Trim().Split(' ');
                // date time action protocol src-ip dst-ip src-port dst-port ...
                if (f.Length < 8 || f[0] != today || f[2] != "DROP") continue;
                if (!IPAddress.TryParse(f[4], out var src) ||
                    !IPAddress.TryParse(f[5], out var dst)) continue;
                var hit = Attribute(src, "in") ?? Attribute(dst, "out");
                if (hit is null) continue;
                _blocksToday++;
                seen.Add(hit.Ip);
                _recent.Add(new RecentBlock
                {
                    Time = f[1],
                    Direction = hit.Direction,
                    Ip = hit.Ip,
                    Port = hit.Direction == "in" ? f[7] : f[7],
                    Feed = hit.Feed
                });
            }
            _uniqueIps = seen.Count;
            _recent = _recent.TakeLast(20).Reverse().ToList();
        }
        catch { }
    }

    private RecentBlock? Attribute(IPAddress ip, string direction)
    {
        foreach (var feed in Feeds.Where(f => f.Kind == "ip"))
            if (_state[feed.Id].Ranges.Any(r => r.Contains(ip)))
                return new RecentBlock
                    { Direction = direction, Ip = ip.ToString(), Feed = feed.Id };
        return null;
    }

    private (int Rating, Dictionary<string, int> Parts, List<string> Reasons) ComputeRating()
    {
        var reasons = new List<string>();
        var blockFeeds = Feeds.Where(f => f.Tier == "Block").ToList();
        int accuracy = (int)blockFeeds.Average(f => f.Precision);

        double freshnessSum = 0;
        foreach (var feed in Feeds)
        {
            var state = _state[feed.Id];
            if (state.LastSuccessUtc is null)
            {
                reasons.Add($"feed_never:{feed.Id}");
                continue;
            }
            double ageHours = (DateTime.UtcNow - state.LastSuccessUtc.Value).TotalHours;
            double score = ageHours <= feed.IntervalHours ? 100
                : Math.Max(0, 100 - (ageHours - feed.IntervalHours) * 4);
            if (score < 70) reasons.Add($"feed_stale:{feed.Id}");
            freshnessSum += score;
        }
        int freshness = (int)(freshnessSum / Feeds.Length);

        int coverage = 40
            + (blockFeeds.Any(f => _state[f.Id].Count > 0) ? 25 : 0)
            + (_state["spamhaus-drop6"].Count > 0 ? 15 : 0)
            + (_config.Mode == "Block" ? 20 : 0);
        if (_state["spamhaus-drop6"].Count == 0) reasons.Add("no_ipv6");
        if (_config.Mode != "Block") reasons.Add("monitor_mode");
        if (Paused) reasons.Add("paused");
        if (!_logPresent) reasons.Add("log_missing");

        var risky = new[] { 21, 23, 135, 139, 445, 1433, 3306, 3389, 5900 };
        var listening = IPGlobalProperties.GetIPGlobalProperties()
            .GetActiveTcpListeners().Select(e => e.Port).Distinct()
            .Intersect(risky).ToList();
        int exposure = Math.Max(0, 100 - listening.Count * 15);
        if (listening.Count > 0)
            reasons.Add("risky_ports:" + string.Join(",", listening));

        int rating = (int)Math.Round(
            accuracy * 0.35 + freshness * 0.25 + coverage * 0.25 + exposure * 0.15);
        var parts = new Dictionary<string, int>
        {
            ["accuracy"] = accuracy, ["freshness"] = freshness,
            ["coverage"] = coverage, ["exposure"] = exposure
        };
        return (rating, parts, reasons);
    }

    public string StatusJson()
    {
        var (rating, parts, reasons) = ComputeRating();
        var status = new
        {
            mode = _config.Mode,
            pausedUntilUtc = _config.PausedUntilUtc,
            rating,
            components = parts,
            reasons,
            blocksToday = _blocksToday,
            categories = CategoriesJson(),
            uniqueIps = _uniqueIps,
            recent = _recent,
            allowlist = _config.Allowlist,
            feeds = Feeds.Select(f => new
            {
                id = f.Id,
                kind = f.Kind,
                tier = f.Tier,
                count = _state[f.Id].Count,
                lastSuccessUtc = _state[f.Id].LastSuccessUtc,
                lastError = _state[f.Id].LastError
            }),
            updatedUtc = DateTime.UtcNow
        };
        return JsonSerializer.Serialize(status);
    }

    private void WriteStatusFile()
    {
        try
        {
            var tmp = Path.Combine(_dataDir, "status.json.tmp");
            File.WriteAllText(tmp, StatusJson());
            File.Move(tmp, Path.Combine(_dataDir, "status.json"), overwrite: true);
        }
        catch { }
    }

    private async Task PipeLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            NamedPipeServerStream? pipe = null;
            try
            {
                var security = new PipeSecurity();
                security.AddAccessRule(new PipeAccessRule(
                    new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                    PipeAccessRights.FullControl, AccessControlType.Allow));
                security.AddAccessRule(new PipeAccessRule(
                    new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null),
                    PipeAccessRights.ReadWrite, AccessControlType.Allow));
                pipe = NamedPipeServerStreamAcl.Create(
                    "IpGuard", PipeDirection.InOut,
                    NamedPipeServerStream.MaxAllowedServerInstances,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous,
                    0, 0, security);
                await pipe.WaitForConnectionAsync(ct);
                var connected = pipe; pipe = null;
                _ = Task.Run(async () =>
                {
                    using (connected)
                    {
                        try
                        {
                            var line = await ReadFramedAsync(connected, ct);
                            if (line is null) return;
                            string response; try { response = await HandleCommandAsync(line, connected); } catch (Exception ex) { response = Reply(false, "service_error: " + ex.GetType().Name); }
                            await WriteFramedAsync(connected, response, ct);
                        }
                        catch { }
                    }
                }, ct);
            }
            catch (OperationCanceledException) { pipe?.Dispose(); break; }
            catch
            {
                pipe?.Dispose();
                try { await Task.Delay(1000, ct); }
                catch (OperationCanceledException) { break; }
            }
        }
    }

    // Length-prefixed framing: 4-byte little-endian length + UTF-8 payload.
    // No StreamReader/StreamWriter on the pipe: their buffering deadlocked
    // request/response on a single duplex pipe.
    private static async Task<string?> ReadFramedAsync(Stream stream, CancellationToken ct)
    {
        var header = new byte[4];
        if (!await ReadExactAsync(stream, header, ct)) return null;
        int length = BitConverter.ToInt32(header, 0);
        if (length <= 0 || length > 1_000_000) return null;
        var payload = new byte[length];
        if (!await ReadExactAsync(stream, payload, ct)) return null;
        return Encoding.UTF8.GetString(payload);
    }

    private static async Task<bool> ReadExactAsync(Stream stream, byte[] buffer, CancellationToken ct)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
            int read = await stream.ReadAsync(buffer, offset, buffer.Length - offset, ct);
            if (read == 0) return false;
            offset += read;
        }
        return true;
    }

    private static async Task WriteFramedAsync(Stream stream, string text, CancellationToken ct)
    {
        var payload = Encoding.UTF8.GetBytes(text);
        var header = BitConverter.GetBytes(payload.Length);
        await stream.WriteAsync(header, 0, header.Length, ct);
        await stream.WriteAsync(payload, 0, payload.Length, ct);
        await stream.FlushAsync(ct);
    }

    private async Task<string> HandleCommandAsync(string line, NamedPipeServerStream pipe)
    {
        string cmd = "", arg = "";
        try
        {
            using var doc = JsonDocument.Parse(line);
            cmd = doc.RootElement.GetProperty("cmd").GetString() ?? "";
            if (doc.RootElement.TryGetProperty("arg", out var a))
                arg = a.GetString() ?? "";
        }
        catch { return Reply(false, "bad_request"); }

        bool mutating = cmd is "set-mode" or "set-category" or "pause" or "resume" or "allow-add" or "allow-remove" or "refresh";
        if (mutating && !ClientIsAdmin(pipe))
            return Reply(false, "admin_required");

        // Read-only commands never wait behind a feed download.
        if (cmd == "status") return Reply(true, "ok", StatusJson());
        if (cmd == "check-ip") return Reply(true, "ok", CheckIp(arg));
        if (cmd == "refresh")
        {
            _ = Task.Run(async () =>
            {
                await RefreshAllAsync(force: true);
                ParseFirewallLog();
                WriteStatusFile();
            });
            return Reply(true, "refreshing", StatusJson());
        }

        if (!await _gate.WaitAsync(TimeSpan.FromSeconds(5)))
            return Reply(false, "busy");
        try
        {
            switch (cmd)
            {
                case "set-category":
                {
                    var parts = (arg ?? "").Split(":"[0]);
                    if (parts.Length != 2 || CategoryDefs.All(c => c.Id != parts[0]))
                        return Reply(false, "unknown category");
                    _config.Categories[parts[0]] = parts[1] == "on";
                    SaveConfig();
                    if (parts[1] == "on")
                    {
                        _ = Task.Run(async () =>
                        {
                            await RefreshAllAsync(force: true);
                            WriteStatusFile();
                        });
                    }
                    else Enforce();
                    return Reply(true, "ok", StatusJson());
                }
                case "status":
                    return Reply(true, "ok", StatusJson());
                case "check-ip":
                    return Reply(true, "ok", CheckIp(arg));
                case "set-mode":
                    _config.Mode = arg == "Block" ? "Block" : "Monitor";
                    SaveConfig();
                    Enforce();
                    return Reply(true, "ok", StatusJson());
                case "pause":
                    _config.PausedUntilUtc = DateTime.UtcNow.AddMinutes(15);
                    SaveConfig();
                    Enforce();
                    return Reply(true, "ok", StatusJson());
                case "resume":
                    _config.PausedUntilUtc = null;
                    SaveConfig();
                    Enforce();
                    return Reply(true, "ok", StatusJson());
                case "allow-add":
                    if (!Cidr.TryParse(arg, out _)) return Reply(false, "bad_cidr");
                    if (!_config.Allowlist.Contains(arg)) _config.Allowlist.Add(arg);
                    SaveConfig();
                    Enforce();
                    return Reply(true, "ok", StatusJson());
                case "refresh":
                    // handled outside the gate below
                    break;
                default:
                    return Reply(false, "unknown_cmd");
            }
        }
        finally { _gate.Release(); }

        await RefreshAllAsync(force: true);
        ParseFirewallLog();
        WriteStatusFile();
        return Reply(true, "ok", StatusJson());
    }

    private static bool ClientIsAdmin(NamedPipeServerStream pipe)
    {
        bool admin = false;
        try
        {
            pipe.RunAsClient(() =>
            {
                using var identity = WindowsIdentity.GetCurrent();
                admin = new WindowsPrincipal(identity)
                    .IsInRole(WindowsBuiltInRole.Administrator);
            });
        }
        catch { }
        return admin;
    }

    private string CheckIp(string text)
    {
        if (!IPAddress.TryParse(text.Trim(), out var ip))
            return JsonSerializer.Serialize(new { ip = text, verdict = "invalid" });
        var allow = AllowRanges().Any(r => r.Contains(ip));
        var hits = AllFeeds.Where(FeedEnabled).Where(f => f.Kind != "domain" &&
                (_state.TryGetValue(f.Id, out var st) && st.Ranges.Any(r => r.Contains(ip))))
            .Select(f => new { feed = f.Id, tier = f.Tier }).ToList();
        return JsonSerializer.Serialize(new
        {
            ip = ip.ToString(),
            verdict = allow ? "allowlisted" : hits.Count > 0 ? "listed" : "clean",
            categories = CategoriesForIp(ip),
            hits
        });
    }

    private static string Reply(bool ok, string code, string? payloadJson = null) =>
        "{\"ok\":" + (ok ? "true" : "false") +
        ",\"code\":\"" + code + "\"" +
        (payloadJson is null ? "" : ",\"payload\":" + payloadJson) + "}";
}

internal sealed class RecentBlock
{
    public string Time { get; set; } = "";
    public string Direction { get; set; } = "";
    public string Ip { get; set; } = "";
    public string Port { get; set; } = "";
    public string Feed { get; set; } = "";
}
