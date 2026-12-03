# Private Client Panel (LocalScript)

A personal, client-side visual settings panel for a Roblox experience you own or manage.

## Features
- RightShift toggles the panel.
- Self-only character Highlight aura.
- Optional screen-center dot.
- Local camera FOV control (60°–100°).
- Local ColorCorrection presets: Default, Vivid, Warm, Cool.
- Draggable panel and reset button.
- User access guard:
  - In a user-owned experience, only the creator account is enabled.
  - In a group-owned experience, add your Roblox UserId to `ALLOWED_USER_IDS`.

## Install
1. Open your own Roblox experience in Roblox Studio.
2. In Explorer, open **StarterPlayer**.
3. Right-click **StarterPlayerScripts** → **Insert Object** → **LocalScript**.
4. Name it `PrivateClientPanel`.
5. Copy all code from `private-client-panel.lua` into the LocalScript.
6. If the experience is group-owned, add your Roblox UserId to:
   ```lua
   local ALLOWED_USER_IDS = {123456789}
   ```
7. Press **Play** to test. Press **RightShift** to show or hide the panel.

## Scope and limitations
- This is not a replacement Roblox client and does not attach to third-party games.
- It only works when included in the place you own/manage.
- GUI, highlight, color correction, and camera FOV are created or changed on the local player's client.
- It does not change WalkSpeed, jump power, collision, tools, server data, other players, or RemoteEvents.
- It does not include ESP, aim assistance, noclip, teleport, or executor functionality.
- LocalScript code is not a way to enforce trusted permissions. The UserId check is a convenience gate for personal use, not a substitute for server-side authorization.

## Official Creator Hub docs
- LocalScript: https://create.roblox.com/docs/reference/engine/classes/LocalScript
- StarterPlayerScripts: https://create.roblox.com/docs/reference/engine/classes/StarterPlayerScripts
- Camera: https://create.roblox.com/docs/reference/engine/classes/Camera
- Highlighting objects: https://create.roblox.com/docs/effects/highlighting
