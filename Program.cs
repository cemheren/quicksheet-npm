using System.Net.Http;
using System.Text.Json;

var http = new HttpClient();
http.DefaultRequestHeaders.Add("Accept", "application/json");
http.DefaultRequestHeaders.Add("User-Agent", "quicksheet-npm/1.0");
http.Timeout = TimeSpan.FromSeconds(10);

var cache = new Dictionary<string, (List<(int r, int c, string v)> cells, DateTime exp)>(StringComparer.OrdinalIgnoreCase);

string? line;
string activationId = "";
while ((line = Console.ReadLine()) != null)
{
    if (string.IsNullOrWhiteSpace(line)) continue;
    JsonElement msg;
    try { msg = JsonDocument.Parse(line).RootElement; } catch { continue; }

    var type = msg.TryGetProperty("type", out var t) ? t.GetString() : null;

    if (type == "init")
    {
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            type = "register",
            prefix = "npm:",
            name = "npm package info",
            description = "Show npm package info: version, downloads, description, author.",
            version = "1.0.0",
            width = 2,
            height = 7
        }));
        continue;
    }

    if (type == "activate")
    {
        activationId = msg.TryGetProperty("id", out var idEl) ? idEl.GetString() ?? "" : "";
        var rawValue = msg.TryGetProperty("value", out var vEl) ? vEl.GetString() ?? "" : "";
        var param = rawValue.StartsWith("npm:", StringComparison.OrdinalIgnoreCase)
            ? rawValue["npm:".Length..].Trim()
            : rawValue.Trim();

        if (string.IsNullOrWhiteSpace(param))
        {
            WriteStatus("Usage: npm: react  or  npm: react,vue,lodash");
            continue;
        }

        var packages = param.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var capturedId = activationId;

        var task = Task.Run(async () =>
        {
            List<(int r, int c, string v)> cells;
            if (packages.Length == 1)
            {
                cells = await FetchSingleAsync(packages[0]);
            }
            else
            {
                cells = new List<(int r, int c, string v)>
                {
                    (0, 0, "Package"), (0, 1, "Version"), (0, 2, "Wkly DL"), (0, 3, "License")
                };
                for (int i = 0; i < packages.Length && i < 20; i++)
                {
                    var info = await FetchInfoAsync(packages[i]);
                    var dl = await FetchDownloadsAsync(packages[i]);
                    cells.Add((i + 1, 0, info.name));
                    cells.Add((i + 1, 1, info.version));
                    cells.Add((i + 1, 2, FormatNum(dl)));
                    cells.Add((i + 1, 3, info.license));
                }
            }
            var cellObjs = cells.Select(x => new { r = x.r, c = x.c, v = x.v }).ToArray();
            var output = JsonSerializer.Serialize(new { type = "write", id = capturedId, cells = cellObjs });
            Console.WriteLine(output);
        });
        task.Wait();
        continue;
    }
}

void WriteStatus(string message) =>
    Console.WriteLine(JsonSerializer.Serialize(new { type = "status", id = activationId, message }));

async Task<List<(int r, int c, string v)>> FetchSingleAsync(string pkg)
{
    if (cache.TryGetValue(pkg, out var hit) && hit.exp > DateTime.UtcNow)
        return hit.cells;

    var info = await FetchInfoAsync(pkg);
    var dl = await FetchDownloadsAsync(pkg);

    var cells = new List<(int r, int c, string v)>
    {
        (0, 0, "Package"),   (0, 1, info.name),
        (1, 0, "Version"),   (1, 1, info.version),
        (2, 0, "Wkly DL"),   (2, 1, FormatNum(dl) + "/wk"),
        (3, 0, "License"),   (3, 1, info.license),
        (4, 0, "Author"),    (4, 1, info.author),
        (5, 0, "Updated"),   (5, 1, info.updated),
    };
    if (!string.IsNullOrWhiteSpace(info.description))
        cells.Add((6, 0, info.description));

    cache[pkg] = (cells, DateTime.UtcNow.AddMinutes(30));
    return cells;
}

async Task<(string name, string version, string description, string license, string author, string updated)> FetchInfoAsync(string pkg)
{
    try
    {
        var url = $"https://registry.npmjs.org/{Uri.EscapeDataString(pkg).Replace("%40", "@")}";
        var json = await http.GetStringAsync(url);
        var doc = JsonDocument.Parse(json).RootElement;

        var latest = doc.TryGetProperty("dist-tags", out var dt) && dt.TryGetProperty("latest", out var lv)
            ? lv.GetString() ?? "?" : "?";

        var desc = doc.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "";

        string license = "";
        if (doc.TryGetProperty("versions", out var versions) && versions.TryGetProperty(latest, out var vObj)
            && vObj.TryGetProperty("license", out var lic))
            license = lic.GetString() ?? "";
        if (string.IsNullOrEmpty(license) && doc.TryGetProperty("license", out var gl))
            license = gl.GetString() ?? "";

        string author = "";
        if (doc.TryGetProperty("author", out var au))
        {
            if (au.ValueKind == JsonValueKind.Object && au.TryGetProperty("name", out var an))
                author = an.GetString() ?? "";
            else if (au.ValueKind == JsonValueKind.String)
                author = au.GetString() ?? "";
        }

        string updated = "";
        if (doc.TryGetProperty("time", out var time) && time.TryGetProperty(latest, out var tv)
            && DateTime.TryParse(tv.GetString(), out var dt2))
            updated = dt2.ToString("yyyy-MM-dd");

        return (pkg, latest, desc, license, author, updated);
    }
    catch
    {
        return (pkg, "?", "", "", "", "");
    }
}

async Task<long> FetchDownloadsAsync(string pkg)
{
    try
    {
        var url = $"https://api.npmjs.org/downloads/point/last-week/{Uri.EscapeDataString(pkg).Replace("%40", "@")}";
        var json = await http.GetStringAsync(url);
        var doc = JsonDocument.Parse(json).RootElement;
        return doc.TryGetProperty("downloads", out var dl) ? dl.GetInt64() : 0;
    }
    catch { return 0; }
}

string FormatNum(long n) => n switch
{
    >= 1_000_000_000 => $"{n / 1_000_000_000.0:0.#}B",
    >= 1_000_000 => $"{n / 1_000_000.0:0.#}M",
    >= 1_000 => $"{n / 1_000.0:0.#}k",
    _ => n.ToString()
};
