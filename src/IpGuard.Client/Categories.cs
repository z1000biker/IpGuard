using System.Text.Json;

internal partial class MainForm
{
    private readonly FlowLayoutPanel _categoryPanel = new()
    {
        FlowDirection = FlowDirection.LeftToRight,
        WrapContents = true,
        AutoSize = true,
        Width = 720,
    };
    private readonly Label _categoryTitle = new() { AutoSize = false, Width = 700, Height = 24 };
    private readonly Dictionary<string, CheckBox> _categoryBoxes = new();
    private bool _renderingCategories;

    private static readonly (string Id, string En, string El)[] CategoryLabels =
    [
        ("bogon", "Bogon", "Bogon"),
        ("hijacked", "Hijacked", "Hijacked"),
        ("spyware", "Spyware", "Spyware"),
        ("ads", "Ads/trackers", "Διαφημίσεις και ιχνηλάτες"),
        ("level1", "Level1", "Level1"),
        ("level2", "Level2", "Level2"),
        ("education", "Education", "Εκπαίδευση"),
        ("microsoft", "Microsoft", "Microsoft"),
        ("proxy", "Proxy", "Proxy"),
        ("spiders", "Spiders", "Spiders"),
    ];

    private string CategoryLabel(string id)
    {
        foreach (var item in CategoryLabels)
            if (item.Id == id) return (_lang == "el") ? item.El : item.En;
        return id;
    }

    private void BuildCategoryPanel()
    {
        _categoryPanel.Controls.Add(_categoryTitle);
        foreach (var item in CategoryLabels)
        {
            var box = new CheckBox { AutoSize = true, Tag = item.Id, Margin = new Padding(4, 2, 10, 2) };
            box.CheckedChanged += async (_, _) =>
            {
                if (_renderingCategories) return;
                var id = (string)box.Tag!;
                await PipeAsync("set-category", id + ":" + (box.Checked ? "on" : "off"));
            };
            _categoryBoxes[item.Id] = box;
            _categoryPanel.Controls.Add(box);
        }
    }

    private void RenderCategories(JsonElement s)
    {
        _categoryTitle.Text = (_lang == "el")
            ? "Κατηγορίες PeerGuardian/Bluetack"
            : "PeerGuardian/Bluetack categories";
        if (!s.TryGetProperty("categories", out var categories)) return;
        _renderingCategories = true;
        try
        {
            foreach (var category in categories.EnumerateArray())
            {
                var id = category.GetProperty("id").GetString() ?? "";
                if (!_categoryBoxes.TryGetValue(id, out var box)) continue;
                var enabled = category.GetProperty("enabled").GetBoolean();
                var entries = category.TryGetProperty("entries", out var e) ? e.GetInt32() : 0;
                box.Checked = enabled;
                box.Text = CategoryLabel(id) + (entries > 0 ? " (" + entries.ToString("N0") + ")" : "");
            }
        }
        finally { _renderingCategories = false; }
    }

    private string CategoryAttribution(JsonElement p)
    {
        if (!p.TryGetProperty("categories", out var categories)) return "";
        var names = categories.EnumerateArray()
            .Select(c => CategoryLabel(c.GetString() ?? ""))
            .Where(n => n.Length > 0).ToList();
        if (names.Count == 0) return "";
        return ((_lang == "el") ? " Κατηγορίες: " : " Categories: ") + string.Join(", ", names) + ".";
    }
}
