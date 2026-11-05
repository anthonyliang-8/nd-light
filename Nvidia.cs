using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

record Driver(string Version, string ReleaseDate, string FileSize, string DownloadUrl, string ReleaseNotes);

// Everything that talks to the NVIDIA driver or NVIDIA's website.
static class Nvidia
{
    static readonly HttpClient http = new();

    // Asks nvidia-smi (installed with every NVIDIA driver) for the card name and driver version.
    // It prints a line like: "NVIDIA GeForce RTX 4080 SUPER, 616.92"
    public static (string GpuName, string Version) GetInstalledDriver()
    {
        var startInfo = new ProcessStartInfo("nvidia-smi", "--query-gpu=name,driver_version --format=csv,noheader")
        {
            RedirectStandardOutput = true,
            CreateNoWindow = true,
        };
        using var process = Process.Start(startInfo)!;
        string[] parts = process.StandardOutput.ReadLine()!.Split(", ");
        return (parts[0], parts[1]);
    }

    // Uses the same lookups as NVIDIA's driver download page. Returns the newest driver first.
    public static async Task<List<Driver>> GetGameReadyDrivers(string gpuName, int count)
    {
        // 1. NVIDIA identifies each card by a product ID (pfid) and a series ID (psid). Find ours by name.
        var products = XDocument.Parse(await http.GetStringAsync("https://www.nvidia.com/Download/API/lookupValueSearch.aspx?TypeID=3"));
        var product = products.Descendants("LookupValue").FirstOrDefault(p => p.Element("Name")?.Value == gpuName)
            ?? throw new Exception($"NVIDIA's driver site doesn't list \"{gpuName}\".");
        string pfid = product.Element("Value")!.Value;
        string psid = product.Attribute("ParentID")!.Value;

        // 2. Ask for the newest drivers for that card.
        //    osID=57 means Windows 10/11 64-bit, dch=1 is the modern driver type, upCRD=0 means Game Ready (not Studio).
        string url = "https://gfwsl.geforce.com/services_toolkit/services/com/nvidia/services/AjaxDriverService.php" +
                     $"?func=DriverManualLookup&psid={psid}&pfid={pfid}&osID=57&languageCode=1033&isWHQL=1&dch=1&upCRD=0&numberOfResults={count}";
        using var json = JsonDocument.Parse(await http.GetStringAsync(url));

        var drivers = new List<Driver>();
        foreach (var result in json.RootElement.GetProperty("IDS").EnumerateArray())
        {
            var info = result.GetProperty("downloadInfo");
            drivers.Add(new Driver(
                info.GetProperty("Version").GetString()!,
                info.GetProperty("ReleaseDateTime").GetString()!,
                info.GetProperty("DownloadURLFileSize").GetString()!,
                info.GetProperty("DownloadURL").GetString()!,
                HtmlToText(info.GetProperty("ReleaseNotes").GetString()!)));
        }
        return drivers;
    }

    // NVIDIA sends release notes as web-encoded HTML ("%3Cb%3EFixed%20Bugs%3C/b%3E...").
    // Turn it into plain text with bullet points so a simple text box can show it.
    static string HtmlToText(string encodedHtml)
    {
        string text = Uri.UnescapeDataString(encodedHtml);
        text = text.Replace("<li>", "• ");
        text = Regex.Replace(text, @"<br\s*/?>|</li>|</p>", "\n"); // line breaks
        text = Regex.Replace(text, "<[^>]+>", "");                  // remove all other tags
        text = WebUtility.HtmlDecode(text);                          // "&amp;" -> "&"

        // Tidy up: trim every line and allow at most one empty line in a row.
        var lines = text.Split('\n').Select(line => line.Trim());
        return Regex.Replace(string.Join("\r\n", lines), @"(\r\n){3,}", "\r\n\r\n").Trim();
    }

    // Versions look like "616.92", so they can be compared as numbers.
    public static bool IsNewer(string version, string thanVersion) =>
        decimal.Parse(version, CultureInfo.InvariantCulture) > decimal.Parse(thanVersion, CultureInfo.InvariantCulture);
}
