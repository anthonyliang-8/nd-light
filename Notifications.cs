using System.Security;
using Microsoft.Win32;
using Windows.UI.Notifications;
using XmlDocument = Windows.Data.Xml.Dom.XmlDocument;

// The logon check and the Windows notification it shows.
static class Notifications
{
    const string AppId = "NvidiaDriverReminder";
    const string StartupKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run";
    static string StartupCommand => $"\"{Environment.ProcessPath}\" --quiet";

    // "Enabled" means Windows starts this app with --quiet every time you sign in.
    public static bool Enabled
    {
        get => (string?)Registry.GetValue(StartupKey, AppId, null) == StartupCommand;
        set
        {
            if (value)
                Registry.SetValue(StartupKey, AppId, StartupCommand);
            else
                Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true)?.DeleteValue(AppId, false);
        }
    }

    // Shows a Windows notification with a "Download" button, which hands the link to your browser
    // so the installer downloads right away.
    public static void ShowUpdate(Driver latest, string installedVersion)
    {
        // Windows only shows notifications from apps it knows by name, so register ours (no admin needed).
        Registry.SetValue($@"HKEY_CURRENT_USER\Software\Classes\AppUserModelId\{AppId}", "DisplayName", "NVIDIA Driver Reminder");

        var toast = new XmlDocument();
        toast.LoadXml($"""
            <toast>
              <visual>
                <binding template="ToastGeneric">
                  <text>New Game Ready driver: {latest.Version}</text>
                  <text>Installed: {installedVersion} · Released {SecurityElement.Escape(latest.ReleaseDate)}</text>
                </binding>
              </visual>
              <actions>
                <action content="Download" activationType="protocol" arguments="{latest.DownloadUrl}"/>
              </actions>
            </toast>
            """);
        ToastNotificationManager.CreateToastNotifier(AppId).Show(new ToastNotification(toast));
    }
}
