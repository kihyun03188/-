# NEXUS Desk 3.0 — Night City Live Wallpaper

NEXUS Desk 3.0 is a Windows desktop companion with an original neon-dystopian city scene inspired by futuristic cyberpunk visuals. It can place its animated city scene behind the Windows desktop icons, rather than merely stretching the dashboard window across the screen.

## What is included
- **Live desktop wallpaper:** an original WPF cityscape with animated rain, moving traffic light trails, pulsing holographic signage and an on-wallpaper clock. Choose the 라이브 배경 적용 button in the dashboard. Desktop icons and the taskbar remain in front of the scene.
- **Persistent preference:** the live-wallpaper choice is saved locally and restored the next time NEXUS Desk is opened. The app does not create a Windows startup task; launch NEXUS Desk and minimize its dashboard to keep the wallpaper running.
- **Desktop integration:** uses the Windows desktop WorkerW window layout. This is a Windows shell implementation detail rather than a documented wallpaper API, so behavior may differ between Windows builds or after Explorer restarts. If NEXUS cannot find a valid desktop layer, it reports the problem instead of putting a fullscreen window over your apps.
- **Hardware sensors:** CPU temperature, GPU temperature, GPU utilization, hotspot, fan and core clock when exposed by the hardware and its driver. GPU sensor coverage varies by NVIDIA/AMD/Intel model and driver. Unavailable values remain shown as dashes; the app does not invent readings.
- **System panel:** live clock, CPU load and physical memory usage.
- **Command console:** press Ctrl + K, type a supported command, and press Enter.
- **App launcher:** Explorer, Notepad, Calculator, Windows Settings, YouTube, YouTube Music and web search.
- **Local music deck:** add audio files from your PC, play/pause, skip, seek, adjust volume and remove tracks.
- **YouTube continuity:** open the signed-in browser's Watch History, or save up to 25 YouTube URLs for one-click reopening. The app never reads Google cookies or passwords.
- **Notes and focus timer:** autosaving local notes and 15/25/45 minute timer presets.
- **Existing dashboard controls:** pin-on-top, F11 fullscreen, Esc minimize and Ctrl + Space play/pause.

## Download and run
Download the latest successful NEXUS-Desk-Windows-x64 artifact from the GitHub Actions workflow. Extract the artifact and run NexusDesk.exe. Keep all files in the same extracted folder. The app is self-contained for Windows x64.

## Hardware sensor and security notes
- Sensor values are provided by LibreHardwareMonitorLib 0.9.6. Some sensors are not exposed by every GPU/driver, and some low-level sensors may be unavailable when Windows security settings block access. In that case NEXUS shows a dash or an unavailable status.
- NEXUS does not change GPU clocks, voltage, power limits or fan curves. It only reads sensor values. It does not ask you to disable Memory Integrity, bypass SmartScreen, or create antivirus exclusions.
- The application does not provide a driver installer or create a Windows service. Do not install a driver or bypass a security warning just to make a temperature value appear.
- VirusTotal submission remains optional and only runs when the repository Actions secret VIRUSTOTAL_API_KEY is configured. Uploads to VirusTotal are shared with its analysis ecosystem; do not upload files containing private data. A zero-detection result is not a guarantee of safety.
- Do not bypass Windows SmartScreen or antivirus warnings. If Windows flags the app, keep it blocked and review the detection instead of choosing Allow on device.

## Local data and privacy
The app stores notes, YouTube links, selected music paths and the live-wallpaper preference in the NexusDesk settings folder under the current Windows user's Local AppData. The app does not read browser passwords or cookies, install game hooks, inject code into other processes or modify Windows security settings.

## Build locally
Install the .NET 8 SDK on Windows, then run:

    dotnet restore .\NexusDesk.csproj
    dotnet publish .\NexusDesk.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=false -o .\publish
