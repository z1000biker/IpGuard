using System.IO.Compression;
using System.Net;
using System.Numerics;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;


internal sealed record CategoryDef(string Id, string ListId, bool DefaultEnabled);

internal partial class Engine
{
    // PeerGuardian/Bluetack categories mirrored by I-Blocklist. The update URLs
    // below are the ones published at https://www.iblocklist.com/lists.php and
    // were verified live on 2026-12-31. Lists are fetched at runtime from the
    // source and are not bundled or redistributed with IpGuard. Use is subject
    // to the terms of service of I-Blocklist.
    internal static readonly CategoryDef[] CategoryDefs =
    [
        new("bogon", "gihxqmhyunbxhbmgqrla", true),
        new("hijacked", "usrcshglbiilevmyfhse", true),
        new("spyware", "llvtlsjyoyiczbkjsxpf", true),
        new("ads", "dgxtneitpuvgqqcpfulq", false),
        new("level1", "ydxerpxkpcfqjaybcssw", false),
        new("level2", "gyisgncdhpssblwygoov", false),
        new("education", "imlmncgrkbnacgcwfjvh", false),
        new("microsoft", "xshktygkujudfnjfioro", false),
        new("proxy", "xoebmbyexwuiogmbyprb", false),
        new("spiders", "mcvxsnihddgutbjfbghy", false),
    ];

    internal static string CategoryFeedId(string id) => "cat-" + id;

    internal static FeedDef CategoryFeed(CategoryDef def) => new(
        CategoryFeedId(def.Id),
        "https://list.iblocklist.com/?list=" + def.ListId + "&fileformat=p2p&archiveformat=gz",
        "category", "Block", 24, 10, 2000000, 50);

    internal IEnumerable<FeedDef> AllFeeds => Feeds.Concat(CategoryDefs.Select(CategoryFeed));

    internal bool CategoryEnabled(string id) =>
        _config.Categories.TryGetValue(id, out var enabled)
            ? enabled
            : CategoryDefs.FirstOrDefault(c => c.Id == id)?.DefaultEnabled ?? false;

    internal bool FeedEnabled(FeedDef feed) =>
        feed.Kind != "category" || CategoryEnabled(feed.Id.Substring(4));

    internal JsonArray CategoriesJson()
    {
        var array = new JsonArray();
        foreach (var def in CategoryDefs)
        {
            var state = _state.TryGetValue(CategoryFeedId(def.Id), out var found) ? found : null;
            array.Add(new JsonObject
            {
                ["id"] = def.Id,
                ["enabled"] = CategoryEnabled(def.Id),
                ["defaultEnabled"] = def.DefaultEnabled,
                ["entries"] = state?.Count ?? 0,
                ["ranges"] = state?.Ranges.Count ?? 0,
                ["updatedUtc"] = state?.LastSuccessUtc?.ToString("o"),
                ["error"] = state?.LastError,
                ["source"] = "Bluetack via I-Blocklist",
            });
        }
        return array;
    }

    internal List<string> CategoriesForIp(IPAddress ip)
    {
        var result = new List<string>();
        foreach (var def in CategoryDefs)
        {
            if (!CategoryEnabled(def.Id)) continue;
            var state = _state.TryGetValue(CategoryFeedId(def.Id), out var found) ? found : null;
            if (state != null && state.Ranges.Any(r => r.Contains(ip))) result.Add(def.Id);
        }
        return result;
    }

    internal static IEnumerable<Cidr> ParseP2p(string text)
    {
        foreach (var raw in text.Split("\n"[0]))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#")) continue;
            var match = Regex.Match(line, @":(\d+\.\d+\.\d+\.\d+)-(\d+\.\d+\.\d+\.\d+)\s*$");
            if (!match.Success) continue;
            if (!IPAddress.TryParse(match.Groups[1].Value, out var first)) continue;
            if (!IPAddress.TryParse(match.Groups[2].Value, out var last)) continue;
            var start = ToNumber(first);
            var end = ToNumber(last);
            if (end < start) continue;
            foreach (var cidr in RangeToCidrs(start, end)) yield return cidr;
        }
    }

    internal static BigInteger ToNumber(IPAddress ip)
    {
        var bytes = ip.GetAddressBytes();
        var value = BigInteger.Zero;
        foreach (var b in bytes) value = (value << 8) + b;
        return value;
    }

    internal static string NumberToIp(BigInteger value)
    {
        var parts = new string[4];
        for (var i = 3; i >= 0; i--) { parts[i] = ((int)(value & 255)).ToString(); value >>= 8; }
        return string.Join(".", parts);
    }

    internal static IEnumerable<Cidr> RangeToCidrs(BigInteger start, BigInteger end)
    {
        var current = start;
        while (current <= end)
        {
            var remaining = end - current + 1;
            var maxSize = current == 0 ? BigInteger.One << 32 : current & -current;
            var size = BigInteger.One;
            while (size * 2 <= remaining && size * 2 <= maxSize) size *= 2;
            var bits = 0;
            var probe = size;
            while (probe > 1) { probe >>= 1; bits++; }
            if (Cidr.TryParse(NumberToIp(current) + "/" + (32 - bits), out var cidr)) yield return cidr;
            current += size;
        }
    }

    // Deduplication and union of overlapping or adjacent ranges across every
    // enabled list. Allowlist intervals are subtracted from the union.
    internal static List<string> UnionRangeTexts(
        IEnumerable<Cidr> ranges, IEnumerable<Cidr> allow)
    {
        var intervals = ranges.Where(r => r.Family == 4)
            .Select(r => (Start: r.Start, End: r.End))
            .OrderBy(r => r.Start).ThenBy(r => r.End).ToList();
        var merged = new List<(BigInteger Start, BigInteger End)>();
        foreach (var interval in intervals)
        {
            if (merged.Count > 0 && interval.Start <= merged[^1].End + 1)
            {
                if (interval.End > merged[^1].End)
                    merged[^1] = (merged[^1].Start, interval.End);
            }
            else merged.Add(interval);
        }
        var allowIntervals = allow.Where(r => r.Family == 4)
            .Select(r => (Start: r.Start, End: r.End))
            .OrderBy(r => r.Start).ToList();
        var result = new List<string>();
        foreach (var interval in merged)
        {
            var segments = new List<(BigInteger Start, BigInteger End)> { interval };
            foreach (var blocked in allowIntervals)
            {
                var next = new List<(BigInteger Start, BigInteger End)>();
                foreach (var segment in segments)
                {
                    if (blocked.End < segment.Start || blocked.Start > segment.End)
                    { next.Add(segment); continue; }
                    if (blocked.Start > segment.Start)
                        next.Add((segment.Start, blocked.Start - 1));
                    if (blocked.End < segment.End)
                        next.Add((blocked.End + 1, segment.End));
                }
                segments = next;
            }
            foreach (var segment in segments)
                foreach (var cidr in RangeToCidrs(segment.Start, segment.End))
                    result.Add(cidr.Text);
        }
        return result;
    }

    internal async Task<string> FetchCategoryTextAsync(FeedDef feed, CancellationToken ct)
    {
        using var response = await _http.GetAsync(feed.Url, ct);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        await using var gzip = new GZipStream(stream, System.IO.Compression.CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        return await reader.ReadToEndAsync(ct);
    }
}
