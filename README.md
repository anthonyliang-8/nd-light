# NVIDIA Driver Reminder

A small Windows app that tells you when a new NVIDIA **Game Ready** driver is available for your graphics card.

## Features

- Shows your graphics card and the driver version you have installed.
- Checks NVIDIA's site and tells you whether a newer Game Ready driver is out.
- Lists the last 20 Game Ready drivers, with release date, download size and release notes for each.
- One-click **Download** of any listed driver.
- Optional **notify at sign-in**: checks quietly in the background when you sign in to Windows and shows a notification (with a Download button) only if there's an update.

## Build

Requires the .NET 10 SDK.

```powershell
dotnet publish -c Release -o publish
```

Then run `publish\NvidiaDriverReminder.exe`.
