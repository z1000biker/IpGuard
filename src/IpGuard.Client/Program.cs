using System.Reflection;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;using System.Security.Principal;

// IpGuard bilingual client (Greek / English).
// Talks to the IpGuard service over a named pipe. Read-only actions work for
// any signed-in user; changing mode, pausing or adding exceptions requires
// running the client as administrator (enforced by the service).

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

internal partial class MainForm : Form
{
    private string _lang = LoadLang();
    private JsonElement? _status;

    private readonly Label _title = new() { Font = new Font("Segoe UI", 16, FontStyle.Bold), AutoSize = true };
    private readonly Label _rating = new() { Font = new Font("Segoe UI", 28, FontStyle.Bold), AutoSize = true };
    private readonly Label _mode = new() { AutoSize = true };
    private readonly Label _stats = new() { AutoSize = true };
    private readonly Label _components = new() { AutoSize = true };
    private readonly Label _reasons = new() { AutoSize = false, Width = 700, Height = 90 };
    private readonly ListView _feeds = new() { View = View.Details, FullRowSelect = true, Height = 110, Width = 700 };
    private readonly ListView _recent = new() { View = View.Details, FullRowSelect = true, Height = 150, Width = 700 };
    private readonly TextBox _ipBox = new() { Width = 180 };
    private readonly Label _ipResult = new() { AutoSize = false, Width = 700, Height = 64 };
    private readonly Button _refresh = new() { AutoSize = true };
    private readonly Button _pause = new() { AutoSize = true };
    private readonly Button _modeBtn = new() { AutoSize = true };
    private readonly Button _langBtn = new() { Text = "EN / ΕΛ", AutoSize = true };
    private readonly Button _checkBtn = new() { AutoSize = true };
    private readonly Button _allowBtn = new() { AutoSize = true }; private readonly Label _author = new() { Text = "Nikiforos Kontopoulos, Kontopoulos Consulting, kontopoulos.tech", Font = new Font("Segoe UI", 8), ForeColor = Color.Gray, AutoSize = true };

    private static readonly Dictionary<string, (string El, string En)> S = new()
    {
        ["title"] = ("Φρουρός IP", "IP Guard"),
        ["rating"] = ("Βαθμολογία προστασίας", "Protection rating"),
        ["mode_monitor"] = ("Λειτουργία παρακολούθησης, χωρίς αποκλεισμό", "Monitor mode, nothing blocked"),
        ["mode_block"] = ("Αποκλεισμός εισερχόμενης και εξερχόμενης κίνησης", "Blocking inbound and outbound traffic"),
        ["paused"] = ("Σε παύση έως", "Paused until"),
        ["blocks_today"] = ("αποκλεισμοί σήμερα", "blocks today"),
        ["unique_ips"] = ("μοναδικές IP", "unique IPs"),
        ["accuracy"] = ("Ακρίβεια λιστών", "List accuracy"),
        ["freshness"] = ("Φρεσκάδα δεδομένων", "Data freshness"),
        ["coverage"] = ("Κάλυψη απειλών", "Threat coverage"),
        ["exposure"] = ("Εκτεθειμένες θύρες", "Exposed ports"),
        ["refresh"] = ("Ανανέωση", "Refresh"),
        ["pause"] = ("Παύση 15 λεπτά", "Pause 15 minutes"),
        ["resume"] = ("Συνέχεια προστασίας", "Resume protection"),
        ["to_block"] = ("Ενεργοποίηση αποκλεισμού", "Enable blocking"),
        ["to_monitor"] = ("Μόνο παρακολούθηση", "Monitor only"),
        ["check_ip"] = ("Έλεγχος IP", "Check IP"),
        ["allow_ip"] = ("Εξαίρεση IP", "Allow this IP"),
        ["feed"] = ("Λίστα", "List"),
        ["tier"] = ("Ενέργεια", "Action"),
        ["entries"] = ("Εγγραφές", "Entries"),
        ["updated"] = ("Τελευταία ενημέρωση", "Last updated"),
        ["time"] = ("Ώρα", "Time"),
        ["direction"] = ("Κατεύθυνση", "Direction"),
        ["port"] = ("Θύρα", "Port"),
        ["in"] = ("εισερχόμενη", "inbound"),
        ["out"] = ("εξερχόμενη", "outbound"),
        ["service_offline"] = ("Η υπηρεσία IpGuard δεν απαντά. Ο έλεγχος IP και η κατάσταση δεν χρειάζονται διαχειριστή. Η υπηρεσία ξεκινά αυτόματα· άνοιξε τις Υπηρεσίες των Windows (services.msc), βρες το IpGuard και ξεκίνα το αν είναι σταματημένο, μετά δοκίμασε ξανά. Διαχειριστής χρειάζεται μόνο για αλλαγές.",
                               "The IpGuard service is not responding. Checking an IP and viewing status do not need administrator rights. The service starts automatically; open Windows Services (services.msc), find IpGuard, start it if it is stopped, then try again. Administrator rights are needed only for changes."),
        ["admin_required"] = ("Χρειάζεται εκτέλεση ως διαχειριστής για αυτή την ενέργεια. Κλείστε το IpGuard και ανοίξτε το ξανά με δεξί κλικ και επιλογή «Εκτέλεση ως διαχειριστής».", "Administrator rights are required for this action. Close IpGuard and reopen it by right-clicking it and choosing Run as administrator."),
        ["clean"] = ("Δεν βρίσκεται σε καμία λίστα.", "Not on any list."),
        ["allowlisted"] = ("Βρίσκεται στη λίστα εξαιρέσεων.", "It is on the allowlist."),
        ["listed"] = ("Βρίσκεται στις πηγές", "Listed by"),
        ["invalid"] = ("Μη έγκυρη διεύθυνση IP.", "Invalid IP address."),
        ["monitor_mode"] = ("Η βαθμολογία μειώνεται επειδή είσαι σε παρακολούθηση.",
                            "Rating is reduced because you are in monitor mode."),
        ["paused_reason"] = ("Η προστασία είναι σε παύση.", "Protection is paused."),
        ["no_ipv6"] = ("Δεν φορτώθηκε λίστα IPv6.", "No IPv6 list loaded."),
        ["log_missing"] = ("Δεν βρέθηκε αρχείο καταγραφής τείχους, οπότε δεν μετριούνται αποκλεισμοί.",
                           "Firewall log not found, so blocks cannot be counted."),
        ["risky_ports"] = ("Ανοιχτές επικίνδυνες θύρες", "Risky listening ports"),
        ["feed_stale"] = ("Παλιά δεδομένα από", "Stale data from"),
        ["feed_never"] = ("Δεν φορτώθηκε ποτέ η πηγή", "Feed never loaded"),
        ["never"] = ("ποτέ", "never"),
        ["loading"] = ("Φόρτωση από την υπηρεσία…", "Loading from the service…"),
        ["open"] = ("Άνοιγμα", "Open"),
        ["exit"] = ("Έξοδος", "Exit"),
    };

    private void StyleModern(Control root) { BackColor = Color.FromArgb(243, 246, 251); Font = new Font("Segoe UI", 10F); Width = 940; Height = 820; MinimumSize = new Size(840, 700); _title.Font = new Font("Segoe UI", 22F, FontStyle.Bold); _title.ForeColor = Color.FromArgb(18, 38, 74); _rating.Font = new Font("Segoe UI", 15F, FontStyle.Bold); _rating.BackColor = Color.White; _rating.Padding = new Padding(14, 8, 14, 8); _rating.Margin = new Padding(16, 4, 4, 4); _mode.Font = new Font("Segoe UI", 11F, FontStyle.Bold); _mode.ForeColor = Color.FromArgb(18, 38, 74); _ipBox.Font = new Font("Segoe UI", 12F); _ipBox.Width = 250; _ipBox.BorderStyle = BorderStyle.FixedSingle; _ipResult.BackColor = Color.White; _ipResult.BorderStyle = BorderStyle.FixedSingle; _ipResult.Padding = new Padding(14); _ipResult.Font = new Font("Segoe UI", 11F); _feeds.BackColor = Color.White; _recent.BackColor = Color.White; _feeds.BorderStyle = BorderStyle.FixedSingle; _recent.BorderStyle = BorderStyle.FixedSingle; _feeds.Padding = new Padding(12); _recent.Padding = new Padding(12); _feeds.Font = new Font("Consolas", 9.5F); _recent.Font = new Font("Consolas", 9.5F); _categoryPanel.BackColor = Color.White; _categoryPanel.Padding = new Padding(12); _author.ForeColor = Color.FromArgb(110, 122, 140); _author.Font = new Font("Segoe UI", 8.5F); _author.Margin = new Padding(4, 18, 4, 8); StyleControl(root); void Fit() { int w = Math.Max(720, ClientSize.Width - 72); _feeds.Width = w; _recent.Width = w; _feeds.Height = 150; _recent.Height = 130; foreach (var l in new Control[] { _mode, _stats, _components, _reasons, _feeds, _recent, _ipResult, _author }) l.MaximumSize = new Size(w, 0); _categoryPanel.MaximumSize = new Size(w, 0); } Resize += (_, _) => Fit(); Fit(); } private void StyleControl(Control root) { foreach (Control c in root.Controls) { c.Margin = new Padding(4, 4, 4, 7); if (c is Button b) { bool primary = b == _checkBtn; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = primary ? Color.FromArgb(22, 92, 200) : Color.FromArgb(190, 202, 220); b.FlatAppearance.BorderSize = 1; b.BackColor = primary ? Color.FromArgb(22, 92, 200) : Color.White; b.ForeColor = primary ? Color.White : Color.FromArgb(18, 38, 74); b.Font = new Font("Segoe UI", 10F, primary ? FontStyle.Bold : FontStyle.Regular); b.Padding = new Padding(14, 7, 14, 7); b.MinimumSize = new Size(122, 38); b.Cursor = Cursors.Hand; b.UseVisualStyleBackColor = false; } else if (c is CheckBox cb) { cb.BackColor = Color.White; cb.Font = new Font("Segoe UI", 10F); cb.ForeColor = Color.FromArgb(32, 45, 66); cb.Padding = new Padding(8, 5, 10, 5); cb.Margin = new Padding(4); cb.Cursor = Cursors.Hand; } else if (c is GroupBox g) { g.BackColor = Color.White; g.ForeColor = Color.FromArgb(18, 38, 74); g.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold); g.Padding = new Padding(12); } else if (c is Label l && l != _title && l != _rating && l != _author) { l.ForeColor = Color.FromArgb(32, 45, 66); if (l.Font.Size < 9.5F) l.Font = new Font("Segoe UI", 10F, l.Font.Style); } StyleControl(c); } } private string T(string key) => S.TryGetValue(key, out var v)
        ? (_lang == "el" ? v.El : v.En) : key;

    public MainForm()
    {
        Text = "IpGuard";
        var logoBox = new PictureBox { Width = 36, Height = 36, SizeMode = PictureBoxSizeMode.Zoom };
        try { var asm = Assembly.GetExecutingAssembly(); using var iconStream = asm.GetManifestResourceStream("IpGuard.Client.ipguard.ico"); if (iconStream != null) Icon = new Icon(iconStream); using var logoStream = asm.GetManifestResourceStream("IpGuard.Client.ipguard.png"); if (logoStream != null) logoBox.Image = new Bitmap(logoStream); } catch { }
        Width = 800;
        Height = 720;
        MinimumSize = new Size(760, 640);
        StartPosition = FormStartPosition.CenterScreen;

        var layout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(14)
        };
        var top = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        top.Controls.AddRange(new Control[] { _title, _rating }); top.Controls.Add(logoBox); top.Controls.SetChildIndex(logoBox, 0);
        var buttons = new FlowLayoutPanel { AutoSize = true };
        buttons.Controls.AddRange(new Control[]
            { _refresh, _pause, _modeBtn, _langBtn });
        var checkRow = new FlowLayoutPanel { AutoSize = true };
        checkRow.Controls.AddRange(new Control[]
            { _ipBox, _checkBtn, _allowBtn });
        layout.Controls.AddRange(new Control[]
        {
            top, _mode, _stats, _components, _reasons, buttons,
            _feeds, _recent, _categoryPanel, checkRow, _ipResult, _author
        });
        BuildCategoryPanel();
        Controls.Add(layout); StyleModern(layout);

        _refresh.Click += async (_, _) =>
        {
            await SendAsync("refresh");
            await Task.Delay(4000);
            await SendAsync("status");
        };
        _pause.Click += async (_, _) =>
            await SendAsync(IsPaused() ? "resume" : "pause");
        _modeBtn.Click += async (_, _) =>
            await SendAsync("set-mode", CurrentMode() == "Block" ? "Monitor" : "Block");
        _langBtn.Click += (_, _) =>
        {
            _lang = _lang == "el" ? "en" : "el";
            SaveLang(_lang);
            Render();
        };
        _checkBtn.Click += async (_, _) => await CheckIpAsync();
        _allowBtn.Click += async (_, _) =>
        {
            var ip = _ipBox.Text.Trim();
            if (ip.Length > 0)
                await SendAsync("allow-add", ip.Contains('/') ? ip : ip + "/32");
        };


        Render();
        Shown += async (_, _) => await SendAsync("status");
    }

    private string CurrentMode() =>
        _status?.GetProperty("mode").GetString() ?? "Monitor";
    private bool IsPaused() =>
        _status is { } s && s.TryGetProperty("pausedUntilUtc", out var p) &&
        p.ValueKind == JsonValueKind.String &&
        DateTime.TryParse(p.GetString(), out var until) && until > DateTime.UtcNow;

    private async Task SendAsync(string cmd, string arg = "")
    {
        var (ok, code, payload) = await PipeAsync(cmd, arg);
        if (payload is { } p) _status = p;
        Render();
        if (!ok)
            _ipResult.Text = code == "admin_required" ? T("admin_required")
                : T("service_offline");
    }

    private async Task CheckIpAsync()
    {
        var (ok, _, payload) = await PipeAsync("check-ip", _ipBox.Text.Trim()); if (!ok) { await Task.Delay(750); (ok, _, payload) = await PipeAsync("check-ip", _ipBox.Text.Trim()); }
        if (!ok || payload is not { } p)
        {
            _ipResult.ForeColor = Color.FromArgb(160, 40, 40); _ipResult.Text = T("service_offline") + " (" + payload + ")";
            return;
        }
        var verdict = p.GetProperty("verdict").GetString();
        _ipResult.Text = (verdict switch
        {
            "clean" => T("clean"),
            "allowlisted" => T("allowlisted"),
            "invalid" => T("invalid"),
            _ => T("listed") + ": " + string.Join(", ",
                p.GetProperty("hits").EnumerateArray()
                    .Select(h => h.GetProperty("feed").GetString()))
        }) + CategoryAttribution(p);
    }

    private static async Task<(bool Ok, string Code, JsonElement? Payload)>
        PipeAsync(string cmd, string arg)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(
                ".", "IpGuard", PipeDirection.InOut, PipeOptions.Asynchronous);
            await pipe.ConnectAsync(10000);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            // Length-prefixed framing, raw bytes only. StreamReader/Writer
            // buffering on a duplex pipe deadlocked the previous version.
            var request = Encoding.UTF8.GetBytes(
                JsonSerializer.Serialize(new { cmd, arg }));
            var header = BitConverter.GetBytes(request.Length);
            await pipe.WriteAsync(header, 0, header.Length, timeout.Token);
            await pipe.WriteAsync(request, 0, request.Length, timeout.Token);
            await pipe.FlushAsync(timeout.Token);

            var respHeader = new byte[4];
            if (!await ReadExactAsync(pipe, respHeader, timeout.Token))
                return (false, "no_reply", null);
            int length = BitConverter.ToInt32(respHeader, 0);
            if (length <= 0 || length > 5_000_000) return (false, "bad_reply", null);
            var payload = new byte[length];
            if (!await ReadExactAsync(pipe, payload, timeout.Token))
                return (false, "no_reply", null);
            using var doc = JsonDocument.Parse(Encoding.UTF8.GetString(payload));
            bool ok = doc.RootElement.GetProperty("ok").GetBoolean();
            string code = doc.RootElement.GetProperty("code").GetString() ?? "";
            JsonElement? result = doc.RootElement.TryGetProperty("payload", out var p)
                ? p.Clone() : null;
            return (ok, code, result);
        }
        catch
        {
            return (false, "offline", null);
        }
    }

    private static async Task<bool> ReadExactAsync(
        Stream stream, byte[] buffer, CancellationToken ct)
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

    private void Render()
    {
        _title.Text = T("title");
        _refresh.Text = T("refresh");
        _checkBtn.Text = T("check_ip");
        _allowBtn.Text = T("allow_ip");
        _pause.Text = IsPaused() ? T("resume") : T("pause");
        _modeBtn.Text = CurrentMode() == "Block" ? T("to_monitor") : T("to_block");

        if (_status is not { } s)
        {
            _rating.Text = "—";
            _mode.Text = T("loading");
            return;
        }
        RenderCategories(s);
        _rating.Text = s.GetProperty("rating").GetInt32() + " / 100";
        _mode.Text = (CurrentMode() == "Block" ? T("mode_block") : T("mode_monitor"))
            + (IsPaused() ? " · " + T("paused") + " " +
                DateTime.Parse(s.GetProperty("pausedUntilUtc").GetString()!)
                    .ToLocalTime().ToString("HH:mm") : "");
        _stats.Text = $"{s.GetProperty("blocksToday").GetInt32()} {T("blocks_today")} · " +
                      $"{s.GetProperty("uniqueIps").GetInt32()} {T("unique_ips")}";
        var c = s.GetProperty("components");
        _components.Text =
            $"{T("accuracy")} {c.GetProperty("accuracy").GetInt32()} · " +
            $"{T("freshness")} {c.GetProperty("freshness").GetInt32()} · " +
            $"{T("coverage")} {c.GetProperty("coverage").GetInt32()} · " +
            $"{T("exposure")} {c.GetProperty("exposure").GetInt32()}";
        _reasons.Text = string.Join("\n",
            s.GetProperty("reasons").EnumerateArray()
                .Select(r => ReasonText(r.GetString() ?? "")));

        _feeds.Clear();
        _feeds.Columns.Add(T("feed"), 200);
        _feeds.Columns.Add(T("tier"), 110);
        _feeds.Columns.Add(T("entries"), 110);
        _feeds.Columns.Add(T("updated"), 220);
        foreach (var f in s.GetProperty("feeds").EnumerateArray())
        {
            var when = f.GetProperty("lastSuccessUtc").ValueKind == JsonValueKind.String
                ? DateTime.Parse(f.GetProperty("lastSuccessUtc").GetString()!)
                    .ToLocalTime().ToString("yyyy-MM-dd HH:mm")
                : T("never");
            _feeds.Items.Add(new ListViewItem(new[]
            {
                f.GetProperty("id").GetString() ?? "",
                f.GetProperty("tier").GetString() ?? "",
                f.GetProperty("count").GetInt32().ToString(),
                when
            }));
        }

        _recent.Clear();
        _recent.Columns.Add(T("time"), 90);
        _recent.Columns.Add(T("direction"), 130);
        _recent.Columns.Add("IP", 200);
        _recent.Columns.Add(T("port"), 80);
        _recent.Columns.Add(T("feed"), 180);
        foreach (var r in s.GetProperty("recent").EnumerateArray())
        {
            _recent.Items.Add(new ListViewItem(new[]
            {
                r.GetProperty("Time").GetString() ?? "",
                T(r.GetProperty("Direction").GetString() ?? ""),
                r.GetProperty("Ip").GetString() ?? "",
                r.GetProperty("Port").GetString() ?? "",
                r.GetProperty("Feed").GetString() ?? ""
            }));
        }
    }

    private string ReasonText(string code)
    {
        var parts = code.Split(':', 2);
        return parts[0] switch
        {
            "monitor_mode" => T("monitor_mode"),
            "paused" => T("paused_reason"),
            "no_ipv6" => T("no_ipv6"),
            "log_missing" => T("log_missing"),
            "risky_ports" => T("risky_ports") + ": " + (parts.Length > 1 ? parts[1] : ""),
            "feed_stale" => T("feed_stale") + " " + (parts.Length > 1 ? parts[1] : ""),
            "feed_never" => T("feed_never") + " " + (parts.Length > 1 ? parts[1] : ""),
            _ => code
        };
    }

    private static string LangPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "IpGuard", "client-lang.txt");
    private static string LoadLang()
    {
        try { return File.ReadAllText(LangPath).Trim() == "en" ? "en" : "el"; }
        catch { return "el"; }
    }
    private static void SaveLang(string lang)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LangPath)!);
            File.WriteAllText(LangPath, lang);
        }
        catch { }
    }
}
