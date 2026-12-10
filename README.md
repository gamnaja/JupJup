# JupJup — YouTube downloader

[한국어](README.ko.md)

JupJup is a small Windows app that saves a YouTube video, or just its sound, to a folder you choose.
Paste a link, pick a quality, click **Download**.

![JupJup](docs/screenshot-en.png)

- **Video** — pick from the qualities YouTube offers (up to 4K/8K, 60 fps, HDR), or a "Compatible" H.264 version that plays everywhere.
- **Audio** — MP3, WAV, or the original audio track with no conversion.
- **Portable** — one `JupJup.exe`, no installer, no admin rights.
- **Korean / English** — follows your Windows language; you can change it in ⚙.

## Download

1. Open [Releases](../../releases) and download `JupJup-1.0.0-win-x64.zip`.
2. (Optional) Check the file: in PowerShell run `Get-FileHash .\JupJup-1.0.0-win-x64.zip` and compare it with `SHA256SUMS.txt` from the same release.
3. Unzip it anywhere, for example `Documents\JupJup`.

Requires Windows 10 or 11 (64-bit) with .NET Framework 4.8, which Windows already includes.

## First run

1. Double-click `JupJup.exe`.
   The app is not code-signed, so Windows SmartScreen may say "Windows protected your PC". Click **More info → Run anyway**.
2. JupJup asks for a save folder first. Click **Pick folder** and choose where your files should go. Files are saved straight into that folder.
3. If JupJup says tools are missing, click **Install tools**. It installs [yt-dlp](https://github.com/yt-dlp/yt-dlp), [FFmpeg](https://ffmpeg.org) and [Deno](https://deno.com) with Windows' own `winget` in the background, showing progress in the app. (`winget` comes with Windows 10/11 as "App Installer"; if it's missing, get App Installer from the Microsoft Store.)

## Using it

1. Copy a YouTube link (`youtube.com`, `youtu.be`, Shorts, YouTube Music).
2. Click **Paste** in JupJup, or press Ctrl+V in the link box.
3. Choose **Video** or **Audio**, and the quality or format.
4. Click **Download**. When it's done, **Show file** opens the folder.

To change the save folder later, click **📁 Save to** at the bottom.
To cancel a download, click **Cancel**; clicking **Download** again resumes it.

### Change the language

Click ⚙ at the top and choose Automatic (Windows language), 한국어 or English.

### Videos that can't be saved

Private, age-restricted and members-only videos need a YouTube account, and JupJup doesn't sign in, so they can't be saved.
YouTube also sometimes blocks download tools for a while; if a normal video fails, try again later.

## Remove JupJup

Delete the folder that contains `JupJup.exe`. JupJup also keeps its settings in `%APPDATA%\JupJup` and unfinished downloads in `%LOCALAPPDATA%\JupJup`; delete those two folders as well. (yt-dlp keeps a small cache in `%USERPROFILE%\.cache\yt-dlp`.)
The tools installed through `winget` stay; remove them with `winget uninstall yt-dlp.yt-dlp Gyan.FFmpeg DenoLand.Deno` if you don't need them.

## Build from source

No Visual Studio needed — Windows already has the C# compiler for .NET Framework.

```powershell
.\build.ps1        # out\JupJup.exe
.\test.ps1         # offline tests
.\test.ps1 -Online # also downloads a Creative Commons test video
.\package.ps1      # release zip + SHA256SUMS.txt in out\
```

## Please download responsibly

Only save videos you have the right to keep, such as your own uploads or videos under a licence that allows it, and follow YouTube's Terms of Service and the copyright law where you live.

## Licence

[MIT](LICENSE) © 2026 gamnaja. yt-dlp, FFmpeg and Deno are separate projects under their own licences; JupJup does not include them.
