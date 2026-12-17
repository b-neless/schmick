# King Schmick

## [⬇ Download KingSchmick.exe for Windows](https://github.com/b-neless/schmick/releases/latest/download/KingSchmick.exe)

[Release notes and SHA-256 checksums](https://github.com/b-neless/schmick/releases/latest) · [Windows builds](https://github.com/b-neless/schmick/actions/workflows/windows.yml)

**Open KingSchmick.exe once to install and play.** The game saves its files under `%LOCALAPPDATA%\KingSchmick`, adds a Start menu shortcut and opens immediately. No setup wizard or administrator access required. Windows may show a publisher warning because the download is unsigned.

The game runs locally on Windows 10 or 11 with .NET Framework 4.8. It opens in a dedicated Edge or Chrome window when available, with your default HTML viewer as a fallback. The full game is included and works offline.

![King Schmick battle menu](docs/Battle.jpg)

## Your first run

Choose **Battle**. Hold **J** to swing at the closest enemy or aim with your mouse and hold the left button. Every third swing cuts a full circle. Break crates and golden chests for XP and gold. Hit a red keg to set off nearby explosives.

At **15 kills** in a streak, your hood turns red and you swing faster. At **40**, your sword ignites and loot flies toward you. Keep the chain going to repeat the boost. Dash out of incoming red attacks and use **Q** when the crown meter is full.

## Build your kit

[See every skill, upgrade, evolution, rune and boss gift](SKILLS.md)

* Choose up to five skills from 28. Each reaches its final form at five stars. Open **Skills** to preview every rank.
* Try **Buzzwheel** for returning saws, **Wisp Twins** for orbiting companions or **Siege Camp** for ballistas. Upgrade an existing card to change how it attacks.
* Each skill rolls one of 20 runes. When all five skills are fully evolved you can trade one or change its rune. Pause to check your build and see which skills landed the most kills.
* Spend gold at the **Shop** on 12 items. Use **Equipment** to pick one item per slot. Gear carries into new runs. Claim repeatable **Bounties** for extra gold.

## Survive the royal court

Defeat **King Schmick**, **Sir Shom**, **Queen Shpid**, **Archmage Sham**, and **The Last Shim** to finish a lap. Watch for charging guards in Crown Plaza, furnace strikes in the Iron Foundry, web traps in Silk Gardens, crossing beams in Starfall Spire and expanding rings under the Black Sun. Each new lap gets harder.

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

The first launch uses the bundled game. On later launches, the game checks for updates automatically. It verifies the download size, SHA-256 digest and version before replacing the local game. If the check fails, you can still play the installed version. Choose **Play offline now** to skip a check.

Hold **Shift** while opening the downloaded **KingSchmick.exe** to change automatic updates, add a desktop shortcut, repair files or uninstall. You can download it again if needed. Updates replace game content only. Open the latest download to update the Windows launcher. Saves stay in the browser profile, so use the same browser and Windows account to keep your progress.

## Build on Windows

From the repository root, run `./windows/Build.ps1` in PowerShell with .NET Framework 4.8 installed. The script embeds the art, compiles the Windows executable, and tests first launch, repeat launches and updates in a temporary build folder. The game executable, standalone HTML and checksums appear in `dist/`.

Changes pushed to `game/` or `windows/` on `main` trigger [Windows release](.github/workflows/windows.yml). After the tests pass, GitHub Actions publishes a versioned release. The download above always points to the latest stable game.
