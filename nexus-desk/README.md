# NEXUS Desk — Cyberpunk Desktop Dashboard

A touch- and mouse-friendly Windows desktop dashboard with a cyberpunk-inspired interface.

## Features
- Full-window dashboard with optional always-on-top mode and F11 fullscreen toggle
- Live system clock, CPU usage and memory usage
- Quick launch: File Explorer, Notepad, Calculator, Windows Settings and browser links
- Local music playlist: add audio files, play/pause, previous/next, seek and volume
- YouTube continuity: open your YouTube watch history or save a video URL to resume later
- Local quick notes and focus timer presets (15 / 25 / 45 minutes)
- Touch-friendly controls and keyboard shortcuts

## Download / build
The GitHub Actions workflow creates a Windows x64 portable folder artifact. Download the latest successful artifact named **NEXUS-Desk-Windows-x64** from the Actions run page and extract it.

Run `NexusDesk.exe` from the extracted folder.

This build is self-contained and includes the .NET desktop runtime as separate files (not a packed single-file executable). Keep all files in the same folder.

## Privacy and safety
- Notes, YouTube link, and playlist file paths are stored locally in `%LOCALAPPDATA%\NexusDesk\settings.json`.
- Music playback uses files you choose from your PC.
- The YouTube button opens YouTube in your default browser. The app does not read your Google password, browser cookies, or account watch history. To continue a previous video, open Watch History and select it there, or paste a YouTube URL into the app and save it.
- No background service, driver, injected code, hidden startup entry, or account login feature is installed.
- The app does not change Windows wallpaper or replace Explorer; it is a desktop dashboard window that can be minimized to return to the desktop.

## Controls
- `F11`: toggle fullscreen
- `Esc`: minimize to desktop
- `Ctrl + Space`: play/pause local music
- `PIN ON`: keep the dashboard above other windows

## Supported audio formats
Playback depends on Windows Media Foundation codecs installed on the PC. MP3 and WAV are recommended for compatibility. Some FLAC/AAC/M4A files may require an installed Windows codec.

## Build locally
Install the .NET 8 SDK on Windows, then run:

```powershell
dotnet publish .\NexusDesk.csproj -c Release -r win-x64 --self-contained true -o .\publish
```
