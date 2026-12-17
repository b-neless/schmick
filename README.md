# King Schmick · Endless Reign

## [⬇ Download KingSchmick-Setup.exe for Windows](https://github.com/b-neless/schmick/releases/latest/download/KingSchmick-Setup.exe)

[Release notes and SHA-256 checksums](https://github.com/b-neless/schmick/releases/latest) · [Windows builds](https://github.com/b-neless/schmick/actions/workflows/windows.yml)

Run **KingSchmick-Setup.exe**, select **Install game**, then choose **Play game**. You can also start **King Schmick** from the Start menu. The installer is unsigned, so Windows may show an unknown publisher warning.

The game runs locally on Windows 10 or 11 with .NET Framework 4.8. It opens in a dedicated Edge or Chrome window when available, with your default HTML viewer as a fallback. The full game is included and works offline.

![The royal city](game/cityAsset.png)

## Survive the royal court

Start with a sword. Cut through the crowd, knock fireballs out of the air, and draft cards as you level up. Defeat **King Schmick**, **Sir Shom**, **Queen Shpid**, **Archmage Sham**, and **The Last Shim** to finish a lap. Each new lap gets harder.

Pick a boss gift to save your checkpoint. Try **Royal Riposte** to send five piercing blades back at a shooter, or take **Crown Splitter** for an extra strike every third swing.

| Action | Control |
| --- | --- |
| Move | WASD or arrow keys |
| Swing at the nearest enemy | Hold J |
| Aim and swing | Hold left mouse |
| Dash | Space |
| Unleash Crown Breaker | Q |
| Choose a card | 1, 2 or 3 |
| Pause and inspect your build | Esc |
| Mute / fullscreen | M / F |

## Updates and saves

The launcher checks this repository for a newer stable game release at startup. It verifies the download size, SHA-256 digest and version before replacing the local game. If the check fails, you can still play the installed version. Choose **Play offline now** to skip a check.

Run setup again to change automatic updates, manage the desktop shortcut, repair files or uninstall. Updates replace game content only. To update the Windows launcher, run the latest installer. Saves stay in the browser profile, so use the same browser and Windows account to keep your progress.

## Build on Windows

From the repository root, run `./windows/Build.ps1` in PowerShell with .NET Framework 4.8 installed. The script embeds the art, compiles the launcher and setup, and tests extraction and updates in a temporary build folder. The installer, standalone HTML and checksums appear in `dist/`.

Changes pushed to `game/` or `windows/` on `main` trigger [Windows release](.github/workflows/windows.yml). After the tests pass, GitHub Actions publishes a versioned release. The download above always points to the latest stable installer.
