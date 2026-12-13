using System.Diagnostics;

// The small window you see when you open the app.
class MainWindow : Form
{
    readonly Button updateButton = new() { AutoSize = true, Visible = false }; // shown when a newer version of this app is out
    readonly Label gpuLabel = new() { AutoSize = true };
    readonly Label installedLabel = new() { AutoSize = true };
    readonly Label statusLabel = new() { AutoSize = true, Text = "Checking for updates…" };
    readonly FlowLayoutPanel versionRow = new() { AutoSize = true, Margin = new Padding(0, 8, 0, 0), Enabled = false };
    readonly ComboBox versionBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    readonly Button downloadButton = new() { AutoSize = true, Text = "Download" };
    readonly Label detailsLabel = new() { AutoSize = true };
    readonly TextBox notesBox = new()
    {
        Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, TabStop = false,
        Size = new Size(560, 300), BackColor = SystemColors.Window,
    };
    readonly CheckBox notifyCheckBox = new() { AutoSize = true, Text = "Notify me at sign-in when a new driver is out" };
    readonly Button releaseNotesButton = new() { AutoSize = true, Text = "App release notes" };
    List<Driver> drivers = [];

    public MainWindow()
    {
        Text = $"NVIDIA Driver Reminder v{Updater.CurrentVersion.ToString(3)}";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true; // the window grows to fit its contents
        AutoSizeMode = AutoSizeMode.GrowAndShrink;

        // "Version: [dropdown] [Download]" side by side. Disabled until the driver list has loaded.
        versionRow.Controls.AddRange([new Label { AutoSize = true, Text = "Version:", Anchor = AnchorStyles.Left }, versionBox, downloadButton]);

        // Stack everything top to bottom.
        var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Padding = new Padding(12) };
        layout.Controls.AddRange([updateButton, gpuLabel, installedLabel, statusLabel, versionRow, detailsLabel, notesBox, notifyCheckBox, releaseNotesButton]);
        Controls.Add(layout);

        versionBox.SelectedIndexChanged += (_, _) => ShowDetails(drivers[versionBox.SelectedIndex]);
        // Opening the link in your browser downloads the installer right away.
        downloadButton.Click += (_, _) =>
            Process.Start(new ProcessStartInfo(drivers[versionBox.SelectedIndex].DownloadUrl) { UseShellExecute = true });

        notifyCheckBox.Checked = Notifications.Enabled;
        notifyCheckBox.CheckedChanged += (_, _) => Notifications.Enabled = notifyCheckBox.Checked;

        // Opens this app's GitHub releases page in your browser.
        releaseNotesButton.Click += (_, _) =>
            Process.Start(new ProcessStartInfo(Updater.ReleasesPage) { UseShellExecute = true });
    }

    // Runs once the window is on screen, so it appears instantly while we check online.
    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        CheckForAppUpdate();
        try
        {
            var (gpuName, installedVersion) = Nvidia.GetInstalledDriver();
            gpuLabel.Text = gpuName;
            installedLabel.Text = $"Installed driver: {installedVersion}";

            drivers = await Nvidia.GetGameReadyDrivers(gpuName, count: 20);
            statusLabel.Text = Nvidia.IsNewer(drivers[0].Version, installedVersion)
                ? $"New Game Ready driver available: {drivers[0].Version}"
                : "You have the latest Game Ready driver.";

            // Fill the dropdown (newest first) and label the newest and the installed versions.
            foreach (Driver driver in drivers)
            {
                string name = driver.Version;
                if (driver == drivers[0]) name += " (newest)";
                if (driver.Version == installedVersion) name += " (installed)";
                versionBox.Items.Add(name);
            }
            versionBox.SelectedIndex = 0; // shows the newest driver's details
            versionRow.Enabled = true;
        }
        catch (Exception ex)
        {
            statusLabel.Text = $"Couldn't check for updates: {ex.Message}";
        }
    }

    // Shows the update button if GitHub has a newer version of this app. If the check fails, it just stays hidden.
    async void CheckForAppUpdate()
    {
        try
        {
            if (await Updater.GetNewerRelease() is not Release release) return;
            updateButton.Text = $"App update available (v{release.Version.ToString(3)}): click to install";
            updateButton.Click += async (_, _) =>
            {
                updateButton.Enabled = false;
                updateButton.Text = "Downloading update…";
                try { await Updater.Install(release); }
                catch (Exception ex) { updateButton.Text = $"Update failed: {ex.Message}"; }
            };
            updateButton.Visible = true;
        }
        catch { }
    }

    void ShowDetails(Driver driver)
    {
        detailsLabel.Text = $"Released {driver.ReleaseDate} · Download size {driver.FileSize}\nWhat's in this driver:";
        notesBox.Text = driver.ReleaseNotes;
    }
}
