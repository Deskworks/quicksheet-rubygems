using System.Net.Http;
using System.Text.Json;

/// <summary>
/// QuickSheet Ruby Gem Lookup Extension — gem info and search via rubygems.org API.
/// Prefix: "gem". Usage:
///   "gem: rails"            → detail view for a specific gem
///   "gem: search web"       → top 5 gems matching search query
/// No API key required. Responses cached 30 min (gem detail) / 10 min (search).
/// </summary>
class Program
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(12),
        DefaultRequestHeaders =
        {
            { "User-Agent", "quicksheet-rubygems/1.0 (github.com/Deskworks/quicksheet-rubygems)" }
        }
    };

    private static readonly Dictionary<string, (string result, DateTime fetchedAt)> GemCache =
        new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, (string result, DateTime fetchedAt)> SearchCache =
        new(StringComparer.OrdinalIgnoreCase);
    private static readonly TimeSpan GemCacheTtl    = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan SearchCacheTtl = TimeSpan.FromMinutes(10);

    static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        string? line;
        while ((line = Console.ReadLine()) != null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            try
            {
                using var doc = JsonDocument.Parse(line);
                string? type = doc.RootElement.TryGetProperty("type", out var tp) ? tp.GetString() : null;

                switch (type)
                {
                    case "init":
                        HandleInit();
                        break;
                    case "activate":
                        HandleActivate(doc.RootElement);
                        break;
                    case "deactivate":
                        HandleDeactivate();
                        break;
                }
            }
            catch (Exception ex)
            {
                SendStatus($"[rubygems] error: {ex.Message}");
            }
        }
    }

    static void HandleInit()
    {
        var response = new
        {
            type = "init_response",
            prefix = "gem",
            name = "Ruby Gem Lookup",
            description = "Look up Ruby gems on rubygems.org. Usage: gem: <name> or gem: search <query>"
        };
        Console.WriteLine(JsonSerializer.Serialize(response));
    }

    static void HandleDeactivate()
    {
        Console.WriteLine(JsonSerializer.Serialize(new { type = "deactivate_response" }));
    }

    static void HandleActivate(JsonElement root)
    {
        string? cellValue = root.TryGetProperty("value", out var v) ? v.GetString() : null;
        string? id        = root.TryGetProperty("id",    out var i) ? i.GetString() : null;
        int row           = root.TryGetProperty("row",   out var r) ? r.GetInt32() : 0;
        int col           = root.TryGetProperty("col",   out var c) ? c.GetInt32() : 0;

        if (string.IsNullOrWhiteSpace(cellValue))
        {
            WriteCells(id, row, col, new[] { "Usage: gem: <name>  or  gem: search <query>" });
            return;
        }

        string query = cellValue.Trim();
        string[] lines;

        if (query.StartsWith("search ", StringComparison.OrdinalIgnoreCase))
        {
            string searchTerm = query["search ".Length..].Trim();
            lines = FetchSearch(searchTerm);
        }
        else
        {
            lines = FetchGem(query);
        }

        WriteCells(id, row, col, lines);
    }

    static string[] FetchGem(string gemName)
    {
        if (GemCache.TryGetValue(gemName, out var cached) && DateTime.UtcNow - cached.fetchedAt < GemCacheTtl)
            return cached.result.Split('\n');

        try
        {
            string url = $"https://rubygems.org/api/v1/gems/{Uri.EscapeDataString(gemName)}.json";
            string json = Http.GetStringAsync(url).GetAwaiter().GetResult();
            using var doc = JsonDocument.Parse(json);
            var gem = doc.RootElement;

            string name        = GetStr(gem, "name");
            string version     = GetStr(gem, "version");
            long   downloads   = gem.TryGetProperty("downloads", out var dl) ? dl.GetInt64() : 0;
            string authors     = GetStr(gem, "authors");
            string licenses    = gem.TryGetProperty("licenses", out var lic)
                                    ? string.Join(", ", lic.EnumerateArray().Select(l => l.GetString() ?? ""))
                                    : GetStr(gem, "licenses");
            string rubyVersion = GetStr(gem, "required_ruby_version");
            string homepage    = GetStr(gem, "homepage_uri");
            string source      = GetStr(gem, "source_code_uri");
            string info        = GetStr(gem, "info");

            var lines = new List<string>
            {
                $"💎 {name} v{version}",
                $"📥 {downloads:N0} total downloads",
                $"👤 {authors}",
                $"📜 {(string.IsNullOrEmpty(licenses) ? "unknown" : licenses)}",
            };

            if (!string.IsNullOrEmpty(rubyVersion))
                lines.Add($"🔧 Ruby {rubyVersion}");

            if (!string.IsNullOrEmpty(homepage))
                lines.Add($"🌐 {homepage}");
            else if (!string.IsNullOrEmpty(source))
                lines.Add($"📦 {source}");

            if (!string.IsNullOrEmpty(info))
            {
                lines.Add("─");
                // Wrap info at ~55 chars
                foreach (string infoLine in WrapText(info, 55))
                    lines.Add(infoLine);
            }

            string result = string.Join("\n", lines);
            GemCache[gemName] = (result, DateTime.UtcNow);
            return lines.ToArray();
        }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return new[] { $"❌ Gem '{gemName}' not found on rubygems.org" };
        }
        catch (Exception ex)
        {
            return new[] { $"❌ Error: {ex.Message}" };
        }
    }

    static string[] FetchSearch(string query)
    {
        if (SearchCache.TryGetValue(query, out var cached) && DateTime.UtcNow - cached.fetchedAt < SearchCacheTtl)
            return cached.result.Split('\n');

        try
        {
            string url = $"https://rubygems.org/api/v1/search.json?query={Uri.EscapeDataString(query)}";
            string json = Http.GetStringAsync(url).GetAwaiter().GetResult();
            using var doc = JsonDocument.Parse(json);

            var results = doc.RootElement.EnumerateArray().Take(5).ToList();

            if (results.Count == 0)
            {
                return new[] { $"No gems found for '{query}'" };
            }

            var lines = new List<string> { $"🔍 Top gems for '{query}':" };
            foreach (var gem in results)
            {
                string name    = GetStr(gem, "name");
                string version = GetStr(gem, "version");
                long   dls     = gem.TryGetProperty("downloads", out var d) ? d.GetInt64() : 0;
                string desc    = GetStr(gem, "info");
                if (desc.Length > 50) desc = desc[..50] + "…";

                lines.Add($"  💎 {name} v{version}  ({dls:N0} ↓)");
                if (!string.IsNullOrEmpty(desc))
                    lines.Add($"     {desc}");
            }

            string result = string.Join("\n", lines);
            SearchCache[query] = (result, DateTime.UtcNow);
            return lines.ToArray();
        }
        catch (Exception ex)
        {
            return new[] { $"❌ Search error: {ex.Message}" };
        }
    }

    static void WriteCells(string? id, int anchorRow, int anchorCol, string[] lines)
    {
        var cells = lines.Select((line, idx) => new { r = idx, c = 0, v = line }).ToArray();
        var msg = new
        {
            type = "write",
            id,
            width = 1,
            height = lines.Length,
            cells
        };
        Console.WriteLine(JsonSerializer.Serialize(msg));
    }

    static void SendStatus(string message)
    {
        Console.WriteLine(JsonSerializer.Serialize(new { type = "status", message }));
    }

    static string GetStr(JsonElement el, string key) =>
        el.TryGetProperty(key, out var p) && p.ValueKind == JsonValueKind.String
            ? p.GetString() ?? "" : "";

    static IEnumerable<string> WrapText(string text, int maxWidth)
    {
        var words = text.Split(' ');
        var line  = new System.Text.StringBuilder();

        foreach (string word in words)
        {
            if (line.Length + word.Length + 1 > maxWidth && line.Length > 0)
            {
                yield return line.ToString();
                line.Clear();
            }
            if (line.Length > 0) line.Append(' ');
            line.Append(word);
        }
        if (line.Length > 0) yield return line.ToString();
    }
}
