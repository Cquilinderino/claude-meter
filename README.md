# Claude Meter

A small bubble that floats over your other windows and shows how much of your Claude plan you've used.

![The bubble with its card open, in light and dark mode](docs/preview.png)

- The outer ring is your session (five hours). The inner ring is your week.
- The number is whichever is fuller.
- It changes colour at 75% and again at 90%. At 100% it shows when you're back.
- Hover over it for both numbers, reset times and the light and dark switch.

## Set up a fresh PC

1. Install Claude Code. Open PowerShell (not as administrator) and run:

   ```powershell
   irm https://claude.ai/install.ps1 | iex
   ```

2. Download `ClaudeMeter.exe` from [Releases](https://github.com/Cquilinderino/claude-meter/releases/latest) and put it somewhere permanent, such as a `Tools` folder in Documents.
3. Run it. Windows may say "Windows protected your PC", because the file isn't signed. Choose More info, then Run anyway.
4. Hover over the bubble and press Sign in. Use the account that has your Claude plan.
5. Right-click the bubble and tick Start with Windows.

It needs Windows 10 or 11 and nothing else.

## Good to know

- **Move it:** drag it anywhere. It remembers the spot. Right-click and choose Move to corner to bring it back.
- **Light and dark:** use the sun or moon button on the card, or right-click for Light, Dark or Match Windows.
- **Alerts:** you get a Windows notification at 75%, 90% and 100%, and one if you're on pace to run out before the reset. Right-click to turn them off.
- **How often it checks:** every five minutes, and just after a reset. If a check fails, it fades after 12 minutes and keeps trying.
- **Full-screen games:** some will cover it.

## Privacy

It asks Claude Code for your usage. It never sees your password or sign-in token, sends nothing anywhere else and uses none of your plan. Settings are saved in `%APPDATA%\ClaudeMeter`.

## Change it

The code is in `src`. Double-click `build.cmd` to build it into `dist`. It uses the compiler that comes with Windows, so there's nothing to install.

To publish a new version, change the number in `VERSION` and push to `main`. GitHub builds it, tests it on Windows and adds the exe to Releases.

The font is [Figtree](https://github.com/erikdkennedy/figtree), under the SIL Open Font License. This is a personal project and isn't made or endorsed by Anthropic.
