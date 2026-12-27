# PC settings and playtest

Open **Settings** on the cover or from pause. Choose a category, then drag a slider or use the left and right arrows. Changes apply across the three save files. A normal session saves device preferences in `options.json`. Quick play keeps changes in memory.

## If the mouse feels too fast

1. Open **Mouse → Board pointer** and select **Adjustable**. **System** is the default. The cover, pause menu and settings keep the desktop pointer in either mode.
2. Start with both axes at **70%**. Move between two adjacent building sites. If you overshoot, lower both by five points and try again. Adjust one axis separately if vertical travel feels different. Each axis ranges from 25% to 200%.
3. Aim a weapon and hold **Shift** while lining up the shot. The default precision speed is 40% of the selected sensitivity. At 70% sensitivity, 100 units of mouse travel move the pen 70 board pixels normally and 28 with Shift. The same motion covers the same fraction of the board at different window sizes.
4. Change **Pointer size** from 75% to 200% for visibility. **Invert vertical axis** reverses up and down. Choose **System** to return to the desktop cursor while preserving the adjustments, or **Restore system pointer and defaults** to clear them.

The [board pointer](../game/BoardPointer.cs) uses [unscaled mouse motion](https://docs.godotengine.org/en/stable/classes/class_inputeventmousemotion.html#class-inputeventmousemotion-property-screen-relative) on a 1280 × 720 logical board. Mouse DPI and desktop acceleration can make the two modes feel different at 100%. No setting changes Windows pointer speed.

## Fine-tune a siege

| Category | Try this |
| --- | --- |
| Game | Slow combat to 75% while learning the Seal. Disable floating kill counts or context hints to reduce clutter. Enable pause on focus loss if you switch windows during attacks. |
| Sound | Lower combat effects while keeping alerts audible. **Soften attacks during alerts** briefly reduces weapon noise for breaches, Seal readiness and results. Background mute works independently of pause. |
| Graphics | Start at 60 FPS. Show FPS during play when comparing settings. Vertical sync can also limit presentation. Adjust board brightness from 75% to 125% without changing menu brightness. Confirm a window or fullscreen change within 12 seconds to keep it. |
| Rendering | Choose the 3D quality preset first. Then override resolution scale, cast shadows and anti-aliasing individually. Choosing another preset resets those three overrides to **Auto**. |
| Impacts | Tune contact size, recoil and camera shake separately. Switch off particle trails to simplify firing paths. Impact size leaves damage, reach and Seal radius unchanged. |
| Accessibility | Try larger text and high contrast. **Reduce motion** suppresses recoil and shake. Either **Reduce motion** or **Reduce flashes** disables particles and impact lights. High contrast also disables impact lights. |

| Preset | 3D scale | Cast shadows | MSAA | Maximum particles |
| --- | ---: | --- | --- | ---: |
| Economy | 67% | Off | Off | 0 |
| Balanced | 85% | Medium | 2× | 100 |
| Fine | 100% | High | 4× | 315 |

Economy also disables impact lights. The particle slider scales each preset's budget. Setting it to zero suppresses trails while weapon contacts remain visible. For a slower GPU, try lowering 3D scale before reducing the window size. The interface keeps its logical dimensions. Raising scale above 100% or choosing 8× MSAA can add substantial rendering work. Compare the [same crowded night](siege-metrics.md) before drawing performance conclusions.

## Lantern pass visual checks

The illustrated jacket in `game/LanternPass.png` is an original generated background. Godot draws all words and controls separately. The board uses modeled geometry and procedural water. The warm road, rider's cape and gate lamps should stay visible against the cooler banks. The white paper selection and gold start control distinguish the chosen tool from the next action.

- In Graphics or Rendering, hold **P** or press and hold the preview button. Compare brightness at 75% and 125%. Release over another setting and check that the active row and combat position remain unchanged. In Sound, adjust Combat and Alerts separately and listen for a matching example on slider release.
- After export, use the [capture procedure](localization.md#rendered-acceptance) on a verified secondary display. Compare `menu`, `day`, `proof`, `aim`, `attack`, `danger`, `book`, `dim` and `bright`. Check for silhouettes touching controls. Inspect the aiming guide with the mouse over the tray and confirm no target label covers a status bar.
- Use `--large` for enlarged labels alone, `--accessible` for high contrast too, `--quiet` for reduced effects, `--economy` for the lowest quality preset and `--speed 50` or `--speed 150` to check timing labels. These speed and quality switches apply only to disposable captures.

## Illustrated interface playtest

Repeat in English and Spanish with large text. Repeat again with high contrast and reduced motion. Keep targets in the same places during motion.

1. Move focus between cover actions. Open Settings, switch tabs quickly and drag a slider during page entry. The lantern should settle on the new choice and the slider should follow the pointer immediately.
2. Select each tool. Compare the cost beside the coin with the shortcut in a keycap. Cancel an aim using the replacement action, then build and begin the night. Hover over each proof on the next day and compare the effect with the [proof descriptions](../README.md) before committing.
3. Check the owl count and the Seal's eye. Stamp, wait for the timer and stamp again. Click the closed eye, the remaining count and the warning area. None should use the Seal. Compare the warning with an undefended approach. Only positive damage should display.
4. Use **B** on day one. Browse every branch with the arrows. Check the lock, price and completion marks, then use **Tab** to find purchase. Inspect a locked plate without spending Ink. Buy an available one and confirm the new balance. Repeat on the victory or defeat page.
5. Check the scene cuts and watch the moving focus at normal speed in a `--reel` recording. Reduced motion should settle all ornaments immediately, while the cooldown and changing values stay live.

The field uses a few short line and polygon animations from elapsed time. The owl's gaze, press turn, scissor cut and opening eye give feedback without extra textures or a full-screen effect. The counter no longer attracts a trail from every group of kills. This reduces overlapping movement across the road. No performance improvement is assumed.

## Design references

| Reference | Adapted here | Deferred |
| --- | --- | --- |
| [Fortnite PC controls and graphics](https://store.epicgames.com/news/fortnite-on-pc-best-settings-for-competitive-play-in-2026) | Independent axis sensitivity, 3D scale and an FPS readout | Input rebinding and a directional sound display |
| [Red Dead Redemption 2 PC tuning](https://support.rockstargames.com/articles/4dhIZ7x25mF7gO4NEhlUO9/graphics-performance-tuning-in-red-dead-redemption-2-on-pc) | A broad quality choice followed by advanced overrides and a repeatable developer benchmark | Hardware-based automatic tuning and a benchmark button in Settings |
| [Diablo IV accessibility](https://news.blizzard.com/en-us/article/23954932/combatting-demons-with-accessibility-in-diablo-iv) | Independent cursor and text sizing, adjustable sound groups | Fully remappable controls and per-event audio filters |
| [The Last of Us Part I accessibility](https://blog.playstation.com/2022/08/26/the-last-of-us-part-i-full-list-of-accessibility-features/) | Adjustable shake intensity, high contrast and flash controls | Screen magnification and camera assistance |

## Repeatable acceptance pass

For a disposable rehearsal, the player accepts `-- --quick --pen` to try the adjustable pointer and `-- --quick --quiet` to test reduced motion with low flashes. For automated checks, `./dev.ps1 check` exercises the normal and reduced-effects replays headlessly.

1. At 1280 × 720, set horizontal and vertical sensitivity to 50% and 100%. Aim Type, hold Shift, then cancel. Check that the nib, site highlight, firing preview and clicks agree. Reach the corners and open the workshop. Repeat at 1920 × 1080 and a different frame cap.
2. Pause and switch windows during combat, then repeat with automatic pause disabled. Confirm the desktop pointer is available outside play. Refocusing must not stamp the Seal. Repeat while placing a weapon and verify that refocusing cannot commit it.
3. Follow the [crossfire walkthrough](../README.md#checkpoints-and-preferences) through night three. Look for Type's square punch, crossed Shears cuts, Wax droplets and the Seal's open impression. Watch for light around the lamps and stamp. Check that a firing path through empty space leaves no contact mark.
4. Repeat muted with particles at zero, reduced motion and reduced flashes. Check firing direction, distinct hit shapes, gate danger and Seal readiness without sound or bright effects. Compare the same inputs and upgrade choices for equal results.
5. Check all seven categories in both languages with larger text, using the keyboard and mouse. Confirm disabled rows match the overrides above. Relaunch a normal session to check persistence. Let a display preview expire and verify the previous display returns.
6. Click a quality label while custom overrides are active. Confirm it only focuses the row. Use the arrows to change the preset. Switch reduced motion on and off and check that the recoil row explains the constraint and retains its prior value. Hover over Keep for three seconds during a window preview. The highlight should stay on Keep until the preview expires.
7. Aim the adjustable pen at the left bank. Pause via Escape, change the volume, then click Resume elsewhere. The pen should return to the left bank. With Wax selected, edit an existing Type gun and move across the tray. The last valid aim should hold. Cancel or confirm and check that Wax is still selected.
8. On day two, choose a proof twice to clear it. Pick another, set speed to 50% and start the attack. Click the proof banner to confirm it cannot spend a Seal. Stamp a group on the road and compare the countdown to a stopwatch while the game runs. On day three, sell the old Press and check that a new Press cannot consume gold.

## Combat motion and material sound

Use the [repeatable siege](../README.md) for a fixed layout. Use a disposable profile for experiments. Inspect the road at normal speed, then step through consecutive frames from a `--reel` recording. For direct comparisons, replay the same placements and inputs.

1. Watch the Type head snap forward and catch on the return. Check that the Shears close along the cut and reopen past rest. Enable a repeating cut and sweeping aim in the workshop and on the board respectively. A repeat keeps the original heading, even when the target has gone. Listen for the mechanism on an empty repeat and a separate wet or metallic accent on contact. Wax compresses and flicks back after firing.
2. Compare the short steps and tails of light enemies with the lower, slower armored step. Watch a mixed group cross the lanterns. A direct hit should briefly crumple paper or rock the helmet. Look for a torn mask at a lethal contact, a split lozenge for lingering damage, an opening eye inside the Seal and a wax flower when burning enemies burst.
3. On a crowded third night, listen for the change from wood to snips and hiss. Trigger the Seal with armored targets, then compare with an empty stamp. Repeat at 50% and 150% speed. On an undefended run, confirm breach warnings remain audible. Check Combat and Alerts independently, with ducking on and off.
4. Compare Spanish and English with large text. Repeat muted with reduced motion, reduced flashes and no particles. Keep the pointer over a mixed crowd. Check static contact shapes, the targeting ring and projected gate damage. Pause during a cut and check that the picture holds until resume.

The two enemy batches share a shader. Up to 18 marks, five torn masks and four wax flowers share the frame. Death debris samples at most six victims in each step. One material accent can play every 128 ms, with priority for armor within a batch. The limiter protects coincident peaks while dedicated voices keep combat separate from UI and alerts. These are presentation limits. Every eligible target still takes damage.
