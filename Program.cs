static class Program
{
    [STAThread] // WinForms windows need this
    static void Main(string[] args)
    {
        _ = Updater.DeleteOldExe(); // leftover from a self-update, if any

        // Windows starts us with "--quiet" at sign-in (if notifications are on): check without opening the window.
        if (args.Contains("--quiet"))
        {
            CheckQuietly().Wait();
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainWindow());
    }

    // Only speaks up (with a notification) if there's an update. Errors are ignored; we'll try again next sign-in.
    static async Task CheckQuietly()
    {
        await Task.Delay(TimeSpan.FromMinutes(1)); // let Windows finish starting up and get online
        try
        {
            var (gpuName, installedVersion) = Nvidia.GetInstalledDriver();
            Driver latest = (await Nvidia.GetGameReadyDrivers(gpuName, count: 1))[0];
            if (Nvidia.IsNewer(latest.Version, installedVersion))
                Notifications.ShowUpdate(latest, installedVersion);
        }
        catch { }
    }
}
