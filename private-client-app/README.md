# Private Client Companion

A small installable PWA that runs in its own Edge/Chrome app window. It saves visual preference settings on the current device and exports a Luau configuration block for your own Roblox experience.

## Important limitation

The companion app does **not** connect to, inject into, or control a running Roblox process. Browser apps cannot change Roblox Player settings directly. To apply preferences, copy the generated `DEFAULT_CONFIG` into your own experience's Private Client LocalScript, then restart the game session.

## Features
- Standalone PWA installable through Microsoft Edge or Chrome
- Local settings storage
- Self-only aura preference
- Center-dot preference
- Camera FOV preference
- Four color presets
- Luau configuration snippet copy and download
- Offline app shell after first successful load

## Deploy on GitHub Pages
1. Open this repository's **Settings → Pages**.
2. Under **Build and deployment**, set Source to **GitHub Actions**.
3. The workflow at `.github/workflows/private-client-pages.yml` publishes the `private-client-app` folder.
4. When the Actions deployment finishes, open:
   `https://kihyun03188.github.io/-/`

## Install as a Windows app with Microsoft Edge
1. Open the deployed GitHub Pages address in Edge.
2. Open Edge's **...** menu → **Apps** → **Install this site as an app** (wording may vary).
3. Open the installed app. In the app window, use **... / right-click its taskbar icon → Pin to taskbar**.
4. Launch it from the taskbar like the Edge icon in your screenshot. Use Alt+Tab to switch between it and Roblox.

## Apply generated settings to your own Roblox game
1. In Studio, open the experience you own/manage.
2. Locate `StarterPlayer → StarterPlayerScripts → PrivateClientPanel`.
3. In the generated app snippet, copy the `local DEFAULT_CONFIG = { ... }` table.
4. Replace the equivalent default configuration table in the LocalScript. The compatible script should use this table when initializing its `state`.
5. Publish the experience and rejoin to load the changed LocalScript.

## Data and privacy
- Preferences are stored in this browser's localStorage.
- No account login, cloud sync, analytics, or third-party network calls are used by the app code.
- The app preview is illustrative and is not a live Roblox game view.
