using System.Diagnostics;
using System.Text.Json;

record Release(Version Version, string ExeUrl);

// Checks GitHub for a newer version of this app and installs it.
static class Updater
{
    // The GitHub repo (owner/name) where new versions are published as releases with the .exe attached.
    const string Repo = "anthonyliang-8/nd-light";
    static readonly HttpClient http = new() { DefaultRequestHeaders = { { "User-Agent", "NvidiaDriverReminder" } } }; // GitHub requires one
    public static string ReleasesPage => $"https://github.com/{Repo}/releases"; // every version, with its notes
    static string ExePath => Environment.ProcessPath!;
    static string OldExePath => ExePath + ".old";

    // The <Version> from NvidiaDriverReminder.csproj.
    public static Version CurrentVersion => typeof(Updater).Assembly.GetName().Version!;

    // Returns the newest release if it's newer than this copy (release tags look like "v1.2.0"), otherwise null.
    public static async Task<Release?> GetNewerRelease()
    {
        using var json = JsonDocument.Parse(await http.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/latest"));
        var version = Version.Parse(json.RootElement.GetProperty("tag_name").GetString()!.TrimStart('v'));
        if (version <= CurrentVersion) return null;
        string exeUrl = json.RootElement.GetProperty("assets").EnumerateArray()
            .Select(asset => asset.GetProperty("browser_download_url").GetString()!)
            .First(url => url.EndsWith(".exe"));
        return new Release(version, exeUrl);
    }

    // Windows won't let a running .exe be overwritten, but it can be renamed. So: move ourselves aside,
    // put the new .exe in our place, start it and quit. The new copy deletes the old one (DeleteOldExe).
    public static async Task Install(Release release)
    {
        byte[] newExe = await http.GetByteArrayAsync(release.ExeUrl);
        File.Move(ExePath, OldExePath, overwrite: true);
        File.WriteAllBytes(ExePath, newExe);
        Process.Start(ExePath);
        Application.Exit();
    }

    // Called at startup to clean up after an update. Retries for a bit while the old copy finishes closing.
    public static async Task DeleteOldExe()
    {
        for (int attempt = 0; attempt < 10 && File.Exists(OldExePath); attempt++)
        {
            try { File.Delete(OldExePath); }
            catch { await Task.Delay(1000); }
        }
    }
}
