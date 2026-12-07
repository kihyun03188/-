# NEXUS Desk 2.0 — Cyberpunk City Desktop

NEXUS Desk is a touch- and mouse-friendly Windows desktop companion. Its interface is intentionally set inside a **rainy neon cyberpunk city at night**: layered skyline silhouettes, cyan and magenta signs, elevated light trails, and a dimmable city backdrop sit behind translucent glass-style panels.

## What is included
- **Cyberpunk city background:** layered vector cityscape artwork rendered locally by WPF; no remote image download is required.
- **Command console:** press `Ctrl + K`, type a supported command, and press Enter. Examples: `유튜브 시청 기록`, `계산기`, `검색 우주`, `음악 다음`, `전체 화면`, `항상 위`.
- **System panel:** live clock, CPU load and physical memory usage.
- **App launcher:** Explorer, Notepad, Calculator, Windows Settings, YouTube, YouTube Music and web search.
- **Local music deck:** add audio files from your PC, play/pause, skip, seek, adjust volume and remove tracks. Playlist paths are remembered locally.
- **YouTube continuity:** open the signed-in browser's Watch History, or save up to 25 YouTube URLs for one-click reopening. Playback position/history is handled by YouTube in the browser; the app never reads Google cookies or passwords.
- **Notes:** autosaves locally using an atomic temporary-file replacement.
- **Focus timer:** 15, 25 and 45 minute presets.
- **Desktop controls:** pin-on-top, F11 fullscreen, Esc minimize, Ctrl+Space play/pause, and a city-background brightness toggle.

## Download and run
Download the latest successful **NEXUS-Desk-Windows-x64** artifact from the [GitHub Actions workflow](https://github.com/kihyun03188/-/actions/workflows/nexus-desk-windows.yml). Extract the artifact and run `NexusDesk.exe`. Keep all files in the same extracted folder. The app is self-contained for Windows x64 and does not need a separate .NET runtime installation.

## Local data and privacy
The app stores its settings in `%LOCALAPPDATA%\NexusDesk\settings.json`. It stores note text, YouTube links and selected music file paths. Music stays on your PC. The app does not install a service, driver, browser extension, startup task, game hook or code injector. It does not replace Windows Explorer or modify the actual Windows wallpaper; it is a desktop dashboard window.

## Security and VirusTotal
- This repository includes source code and a SHA-256 manifest in each build.
- The workflow can optionally submit the portable ZIP to VirusTotal when a repository Actions secret named `VIRUSTOTAL_API_KEY` is configured. The key is never stored in source code or the build.
- VirusTotal uploads are shared with its analysis ecosystem/community dataset under its terms. Do not upload files containing private data.
- Without that secret, the build does **not** claim a VirusTotal scan. You can manually upload the downloaded ZIP to [VirusTotal](https://www.virustotal.com/gui/home/upload) and review the detection ratio and individual engine names. A zero-detection result is not a guarantee of safety.
- Do not bypass Windows SmartScreen or antivirus warnings. If Windows flags the app, keep it blocked and share the detection name/report.

## Build locally
Install the .NET 8 SDK on Windows, then run:

```powershell
dotnet publish .\NexusDesk.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=false -o .\publish
```

No third-party NuGet packages are required by this project.
