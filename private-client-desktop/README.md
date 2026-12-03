# Private Client Companion — Windows Overlay

A standalone Windows desktop companion that can remain above the Roblox window. Press **F8** to show/hide it. It does not inject into Roblox or modify another game's process.

## Features
- Always-on-top compact window
- Global F8 show/hide hotkey
- System tray icon; closing the panel hides it to tray
- Quick notes saved in the current Windows user profile
- Break/practice countdown timer
- Window opacity control
- Saved local FOV/theme preferences
- Exports a Luau configuration snippet for a Roblox experience you own/manage

## Important distinction
This is a desktop overlay window, not an in-game injected menu. It can be visible over Roblox while Roblox runs in windowed/borderless-window mode, but it cannot read or modify game memory, alter another creator's game, or automatically apply FOV/theme settings to arbitrary experiences. FOV/theme values are local profile preferences and can be exported for your own game's LocalScript.

## Build
Requires Windows and .NET 8 SDK.

```powershell
dotnet publish .\PrivateClientOverlay.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

Published executable will be in:
`bin\Release\net8.0-windows\win-x64\publish\PrivateClientOverlay.exe`

## Install/use
1. Download the Windows x64 publish artifact from the GitHub Actions run.
2. Extract the ZIP to a folder.
3. Run `PrivateClientOverlay.exe`.
4. Launch Roblox in windowed or borderless-windowed mode.
5. Press **F8** to show/hide the overlay.
6. Use the tray icon to reopen it or exit.

The F8 shortcut is registered as a system-wide Windows hotkey. If another app already uses F8, the app will show a tray notification; close that conflicting app or change the hotkey in source.

## Files
- `Program.cs`: application entry point
- `MainForm.cs`: UI, hotkey, tray, timer, settings
- `PrivateClientOverlay.csproj`: Windows Forms project
