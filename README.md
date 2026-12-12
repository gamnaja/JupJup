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

### [⬇ Download JupJup.exe](https://github.com/gamnaja/JupJup/releases/latest/download/JupJup.exe)

That one file is the whole app. Put it in any folder you like and run it.
Works on Windows 10 and 11 (64-bit); nothing else to install first.

> [Save only a part](#save-only-a-part) below is not in a release yet. To try it now, get the [latest build](#get-the-latest-build).

> The green **Code → Download ZIP** button on this page gives you the source code, not the app. You don't need it to use JupJup.

## First run

1. Double-click `JupJup.exe`.
   Your browser may warn that the file isn't commonly downloaded; choose **Keep**.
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

### Save only a part

Once the link is found, press **✂ Trim** on the title row to open a timeline below it.
Drag the two handles or type times like `1:30` or `1:02:30` into Start and End, then press **Play part** to check it (low quality, with sound). A part longer than 40 seconds plays its first and last 15 seconds. On a PC without Windows Media Player, the part is saved at low quality and opened in the PC's video player instead.
Press **Download** and only that part is saved as video or sound, with the range in the file name, like `[1m05s-2m30s]`.
The cut is made fast, so the part can start a few seconds early. Press Trim again to close it and save the whole video as usual.

### Change the language

Click ⚙ at the top and choose Automatic (Windows language), 한국어 or English.

### Videos that can't be saved

Private, age-restricted and members-only videos need a YouTube account, and JupJup doesn't sign in, so they can't be saved.
YouTube also sometimes blocks download tools for a while; if a normal video fails, try again later.

### If something goes wrong

When an unexpected error happens, JupJup tells you in a window and writes the details to `%LOCALAPPDATA%\JupJup\error.log`. Please include that file when you report a problem.

## Remove JupJup

Delete `JupJup.exe`. JupJup also keeps its settings in `%APPDATA%\JupJup` and unfinished downloads in `%LOCALAPPDATA%\JupJup`; delete those two folders as well. (yt-dlp keeps a small cache in `%USERPROFILE%\.cache\yt-dlp`.)
The tools installed through `winget` stay. If you don't need them, remove them in **Settings → Apps → Installed apps** (yt-dlp, FFmpeg, Deno).

## For advanced users

### Check the download

Each release has a `SHA256SUMS.txt`. To confirm your `JupJup.exe` is exactly the released file, run this in PowerShell in the folder where the exe is, and compare the result with that file:

```powershell
Get-FileHash .\JupJup.exe
```

### Get the latest build

Every change pushed to `main` makes a new `JupJup.exe` on GitHub Actions. Open the newest successful run of [build in Actions](https://github.com/gamnaja/JupJup/actions/workflows/build.yml) and download **JupJup** under **Artifacts**; the exe is inside the zip. You need to be signed in to GitHub, and the file is removed after 30 days. For a finished version, use the release above.

### Build from source

No Visual Studio needed — Windows already has the C# compiler for .NET Framework.

```powershell
.\build.ps1        # out\JupJup.exe
.\test.ps1         # offline tests
.\test.ps1 -Online # also downloads a Creative Commons test video
.\package.ps1      # out\release: JupJup.exe + SHA256SUMS.txt
```

## Please download responsibly

Only save videos you have the right to keep, such as your own uploads or videos under a licence that allows it, and follow YouTube's Terms of Service and the copyright law where you live.

## Licence

[MIT](LICENSE) © 2026 gamnaja. yt-dlp, FFmpeg and Deno are separate projects under their own licences; JupJup does not include them.
