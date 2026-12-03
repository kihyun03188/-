# Private Client Companion 2.0 — Windows Overlay + Roblox Studio Bridge

A Windows x64 desktop companion with an always-on-top overlay and an opt-in local WebSocket bridge for Roblox Studio plugins.

## Desktop features
- Always-on-top overlay and global F8 show/hide shortcut
- System tray quick access
- Local quick notes
- Countdown timer and Windows notification
- Stopwatch and quick calculator (existing desktop app tools)
- Roblox Player process and foreground-window detection
- Local FOV/theme preferences that can be exported for a game you own; they are not automatically applied

## Roblox Studio live connection
This release adds a local WebSocket server bound only to 127.0.0.1:43172. A companion Studio plugin connects to ws://127.0.0.1:43172/studio and sends a small read-only status packet about every 1.5 seconds.

The desktop app can display:
- Place ID and experience ID
- Whether Studio is currently in Play test mode
- Test player count only (no usernames)
- Number of top-level Workspace objects
- Names/classes of up to 10 currently selected Studio objects

The app generates a random per-session token. Copy it from the Bridge window and paste it into the Studio plugin. It is a local session token, not a Roblox password.

### Important scope
- This is a real-time connection to Roblox Studio through an explicitly installed local Studio plugin.
- It does not attach to arbitrary live Roblox games, read game memory, inject code, or automate gameplay.
- It does not read chat, credentials, or player usernames.
- It does not change the place or modify game objects. The plugin reads basic Studio/test status and the current Studio selection only.
- Roblox documents CreateWebStreamClient WebSocket support as Studio-only. Do not include this API in scripts that you publish with an experience.

## Install the Windows app
1. Download and extract PrivateClientCompanion-2.0-win-x64.zip.
2. Run PrivateClientOverlay.exe.
3. Press F8 to show/hide the overlay. Windowed or borderless Roblox mode is recommended.
4. Click Roblox Studio 실시간 연결 on the home page, or use the tray menu to open the Bridge window.

The package is self-contained and includes the .NET runtime.

## Install the Roblox Studio plugin
The ZIP contains PrivateClientStudioBridge.lua.
1. Open Roblox Studio and open a place.
2. In Explorer, create a Script inside ServerStorage.
3. Open PrivateClientStudioBridge.lua, copy the full source, and paste it into that Script.
4. With the Script selected, choose Plugins > Save as Local Plugin and save it as Private Client Studio Bridge.
5. Delete the temporary Script from ServerStorage after Studio confirms that the local plugin is installed.
6. Open the new Private Client toolbar button in Studio.
7. In the desktop app, open Roblox Studio 실시간 연결, copy the session token, paste it into the plugin, and click Connect.
8. Approve Studio's localhost permission prompt if shown.

The plugin uses Roblox Studio's HttpService:CreateWebStreamClient() WebSocket API. This is a Studio plugin integration, not an in-experience API.

## Troubleshooting
- If the app says the port is busy, close another local tool using port 43172 and restart the app.
- If Studio asks for localhost permission, review and approve the local connection.
- If the connection does not start, check that the desktop app is open, the token is current, and the plugin status says Connected.
- The session token changes each time the desktop app starts. Copy the new token after restarting.
- Some full-screen display modes may place other windows behind the game. Use windowed or borderless mode.

## Build from source
Requires Windows and .NET 8 SDK.

    dotnet publish .\PrivateClientOverlay.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
