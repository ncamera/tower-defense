# The Last Linocut

An owl carved from ink wakes above the Bell Orchard. Defend a paper bridge suspended between a cliffside cathedral and a cracked bronze bell. Survive three nights of 260, 600 and 1,100 imps on Windows x64.

**Play on Windows** · On a fresh checkout, follow [Development](#development). After a local export, open `out/windows/Outpost.exe` with the adjacent PCK and data folder in place.

Choose **Play** or **Continue** on the cover. **Save files** opens three independent workshops. Use the mouse or navigate menus with the arrow keys, **Enter** and **Esc**. **How to play** explains the tools. **Settings** is available before play and from pause. In Graphics or Rendering, hold **P** or the preview button to inspect the frozen board.

## First print

1. Choose a tool or press **1–4**. Hover over an empty site to preview an affordable build. The bright section shows where the center of your shot crosses the road. Click to place a Press or aim a weapon, then click again to lock the weapon in place. **Tab** toggles between fixed and sweeping fire. Click an existing weapon to re-aim for free. Right-click cancels aiming or sells a building for a full refund during the day.
2. Start with **180 gold**. Each dawn adds 110 and 45 per Press. Unspent gold carries over. Sell your Presses before the final night. Day three closes new Press construction. On days two and three, choose a free proof for that night. Select it again to clear it. Staccato shortens reloads, Red Letter increases damage against heavies and Night Shift accelerates the Seal.
3. Press **Space** to start a night. Move your rider with **WASD** or the **arrow keys** for automatic covering fire. Left-click to stamp the **Seal**. At 100% speed its base recharge is seven seconds. Each of the first two heavies you catch saves half a second, or one second with Royalty. Automatic kills and repeat stamps earn no bonus.
4. Protect your 45 integrity. An imp reaching the gate costs one, a heavy costs three. The danger indicator adds up the damage enemies in the final stretch could still deal. **Esc** opens the menu when you are free of placement and workshop controls. **M** toggles mute and **V** reduces motion.

The owl counts incoming enemies by day and those still to defeat by night. With hints enabled, hover over it during combat to check kills and projected Ink. The Seal closes its eye between stamps. A ring and timer show the remaining cooldown. The gate warning disappears when the approach clears.

| Key | Tool | Gold | Use it for |
| --- | --- | ---: | --- |
| 1 | Type | 50 | Pick off the first imp in line. Every fifth shot can bounce. |
| 2 | Shears | 80 | Slice an entire line, shove heavies back and burst burning imps. |
| 3 | Wax | 65 | Ignite groups at short range. Cover the same stretch of paper with Shears to trigger bursts. |
| 4 | Press | 50 | Invest in the next dawn. It takes up a weapon site. |

## Permanent plates

Pick a tool with **Left/Right**. Read its route from left to right. Use **Up/Down** to inspect individual plates, **Tab** to focus the purchase button and **Enter** to confirm. Review the Ink balance after purchase before you commit. The **Edition** control changes the difficulty of your next siege.

Each completed victory or defeat banks one **Ink** per 75 kills rounded up, plus three for a win or six for a flawless win. Select a plate and confirm the purchase on the results page or in the first-day workshop (**B**). A root costs one Ink, each specialty seven and the final plate eighteen. You need both specialties before the final plate. A flawless first edition earns exactly one full branch. Try Watermark to stamp the same spot twice, or Ellipsis to jump through a crowd.

Win to unlock the next edition. Cycle editions in the workshop. II, III and IV give enemies 60%, 160% and 500% additional health and award 6, 12 and 18 extra Ink on a win. Press **R** after a result to replay the opening layout at its original gold cost. This convenience layout lasts only within a session and clears when loading a file.

## Checkpoints and preferences

For a slower pointer choose **Settings → Mouse → Board pointer → Adjustable**. Both axes start at 70%. Hold **Shift** to line up a shot. The [PC settings guide](docs/pc-options.md) explains cursor size, comfort, graphics overrides and sound mixing.

Each file autosaves at dawn and before an attack. Choose **Save checkpoint** during the day to keep confirmed placements. Leaving during combat or choosing **Restart this night** returns you to preparation for that night. **New run** replaces the checkpoint after confirmation and keeps the file's plates, Ink and unlocked editions. Only a completed victory or defeat pays out.

The Windows save directory is usually `%APPDATA%\Godot\app_userdata\Cinderwatch\`. File 1 keeps `workshop.json`. Files 2 and 3 use `workshop-2.json` and `workshop-3.json`. The first migrated write keeps a sibling `.v1.bak` or `.v2.bak` copy. Legacy ranks are refunded in Ink. A locked or invalid file permits temporary play only.

Device preferences in `options.json` apply across all three files. Choose English or Spanish, adjust combat speed and volume groups, change the display or tune motion, contrast and text. Confirm display changes before the countdown expires. See the [player experience guide](docs/player-experience.md) for limitations and QA.

<details>
<summary>Crossfire walkthrough and repeatable playtest</summary>

Use an empty save file for exact budgets or `./dev.ps1 quick` for a temporary run. Count five sites per row from left to right, starting at one. Aim every weapon at screen center in fixed mode. Leave the rider still and skip proofs and stamps to reproduce the [simulation check](tests/SiegeChecks.cs).

| Day | Available gold | Add to the existing defense |
| --- | ---: | --- |
| 1 | 180 | Shears on lower 4, Type on upper 2, Press on upper 5 |
| 2 | 155 | Wax on lower 3 and upper 3 |
| 3 | 180 | Shears on upper 4 and lower 2 |

Look for bounces off the first imp and circular bursts where the wax crosses a cut. Expect 1,960 kills, 45 integrity and 33 Ink. Inspect Ellipsis before buying Boldface, both specialties and then Ellipsis. Select edition II and retry. Check the three opening sites and zero remaining gold. Stamp a heavy and pause. Confirm the cooldown and creatures freeze. For a defeat test, start an undefended night and check that the rider's kills earn Ink.

For persistence, use a normal launch. Prepare day two with a proof and save. Start the attack, return to the cover and quit. Relaunch and select the same file. Verify that day two reopens with the original proof, layout, gold and integrity. Check that another file has its own progress.

</details>

## Development

Use PowerShell 7.2+ on Windows x64 with Node.js 22.19+ and npm, Windows curl and tar. From the repository root, run these once for a new checkout.

```powershell
./dev.ps1 setup
./dev.ps1 check
./dev.ps1 play
```

Setup downloads a pinned [Godot .NET editor](https://godotengine.org/download/archive/4.8-stable/) and [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) into ignored `.tools/`, verifies their hashes, restores dependencies and builds the project. The script sets the SDK path for this invocation. Use `./dev.ps1 editor` to open Godot with that SDK. The first export downloads the 1.18 GB template archive and extracts Windows x64 templates. Internet access is required for initial downloads and restores.

| Command | Result |
| --- | --- |
| `./dev.ps1 play` | Open the title menu with local saves and device preferences |
| `./dev.ps1 quick` | Start on a temporary interactive board. The exported player accepts `Outpost.exe -- --quick` |
| `./dev.ps1 check` | Validate agents and specs, run simulation checks, build, replay siege input and check both scenes headlessly |
| `./dev.ps1 capture` | Render a scripted Linocut battle to `out/preview.png` |
| `./dev.ps1 capture -Screen 0` | Target Godot display index 0. Choose a verified secondary display for QA. Play, quick, classic, frames and `scripts/measure-siege.ps1` also accept `-Screen`. |
| `./dev.ps1 classic` | Play Pinewatch, the original single-wave defense. The Windows player also accepts `Outpost.exe -- --classic` |
| `./dev.ps1 bench` | Measure the classic simulation in isolation with 1,000 and 10,000 enemies |
| `./dev.ps1 export` | Build a local Windows release under `out/windows/` |
| `./out/windows/Outpost.console.exe --resolution 1920x1080 -- --measure-siege 1 0` | Run the exported siege benchmark at quality 1 with no frame cap. See [siege measurements](docs/siege-metrics.md) |
| `./dev.ps1 frames` | Export and measure 600 classic frame intervals at a requested 1920×1080 |
| `./dev.ps1 frames -Renderer mobile -Resolution 1280x720` | Repeat the classic benchmark with the lighter renderer on the same PC |
| `npm run --silent spec -- list --specs` | Inspect the project-local OpenSpec baseline |

## Where to work

- [Localization and UI review](docs/localization.md) covers new messages, device prompts, layout stress tests and release checks. Run `npm run check:i18n` for immediate feedback.
- [Quality dictionary](docs/quality-dictionary.md) collects 345 graphics, animation, audio, game feel and performance ideas with experiments for this game.

- [Engine decision](docs/engine-choice.md), [alternative engines](docs/alternatives.md) and [classic measurements](docs/measurements.md) cover the tradeoffs and when to revisit them.
- [Siege](sim/Siege.cs) owns the fixed-step combat rules. [Cinderwatch](game/Cinderwatch.cs) connects the world, input, HUD, effects and profile. [Checks](tests/Program.cs) runs the rules without a renderer.
- [Battle](sim/Battle.cs) and [Outpost](game/Outpost.cs) retain the classic scenario and benchmark.
- [Agent guidance](AGENTS.md), [OpenSpec](openspec/specs/) and [notices](THIRD_PARTY_NOTICES.md) document the adapted harness. Use the npm wrapper to avoid relying on a global CLI.

The release is a local test build. Public distribution still needs release QA and the appropriate [Godot and component notices](https://docs.godotengine.org/en/stable/about/complying_with_licenses.html), runtime notices and signing decisions.
