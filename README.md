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

Then run `publish\NvidiaDriverReminder.exe`. .NET is bundled inside the exe, so it runs on any 64-bit Windows 10/11 PC with nothing else to install.

## Releasing an update

The app checks this repo's latest GitHub release when it opens. If the release is newer, it shows an update button that downloads the new exe and restarts the app.

1. Raise `<Version>` in `NvidiaDriverReminder.csproj` (e.g. `1.0.0` → `1.0.1`).
2. Run `dotnet publish -c Release -o publish`.
3. On GitHub, create a new release tagged `v1.0.1` (matching the version) and attach `publish\NvidiaDriverReminder.exe`.
