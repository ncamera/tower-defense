# The Last Linocut • Player experience

The Windows siege has three moments when a player needs help. Before play they need to configure the game and choose a file. During play they need to decide where to intervene. After an interruption they need to know exactly what they will recover. The classic benchmark scenario has its own older controls and interface.

## Entering and leaving a run

The cover gives **Play** or **Continue** the most visual weight. Continue names the file and night. **Save files**, **Settings**, **How to play** and **Quit** remain available without starting combat. Use arrows or Tab to move, Enter to select and Esc to back out. In settings, select a category and use left or right to change a value. In the plate tree the arrows inspect plates and Tab moves to the other actions. Inspecting a plate costs nothing.

The menu draws its own controls, so [Godot's focus guidance](https://docs.godotengine.org/en/stable/tutorials/ui/gui_navigation.html) translates into explicit initial focus, predictable navigation order, visible selection and focus restoration. A pointer moving over a statistic should never advertise a click. The player should be able to reach settings before the first attack, consistent with [Xbox Accessibility Guideline 112](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/112).

| When play stops | What the next visit restores |
| --- | --- |
| Save checkpoint during the day | Confirmed buildings, angles and sweep, resources, rider, proof, edition, integrity and kill totals. Unconfirmed aiming costs nothing. |
| Leave during combat | The preparation saved immediately before that attack. The player can change the defense before trying again. |
| Clear a night with another night remaining | The next day, including income. |
| Finish the siege | Earned Ink and edition progress. The completed checkpoint is cleared in the same profile write. |
| Select New run on an occupied file | Confirmation replaces the current checkpoint and preserves that workshop. Cancel leaves the checkpoint alone. |

A preparation checkpoint always gives the player time to react after loading. It can cost most of a night of progress if interrupted. Three independent files provide separate campaigns, each with one current checkpoint. There is no timeline of older saves or cloud synchronization. These are deliberate trade-offs against [XAG 108 on pacing, difficulty, saving and pausing](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/108) and [XAG 115 on preventing destructive errors](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/115).

The [checkpoint validator](../sim/Checkpoint.cs) checks the committed game state. The [profile reader and writer](../game/Workshop.cs) check schema version, plate ownership and edition access, retain an old-format backup on migration and serialize writes through an exclusive file lease. Device preferences live separately. Treat the temporary-session warning as a loss of persistence. Use an empty file or a disposable user directory for destructive tests.

## Making combat readable

The icon, label and state of a control should agree. A raised, warm primary action stands apart from quieter controls and unboxed statistics. Keep busy marks in the margins of the print and preserve an open route behind the imps. The Seal reticle and hit feedback should stay usable when particles, shake and sound are disabled. [XAG 103](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/103) recommends presenting essential cues through multiple sensory channels.

Two readouts guide the next decision.

- **Gate threat** adds one damage per light imp and three per heavy in the last five units before the gate. This is the potential loss if all of them get through. A group worth five can still be stopped.
- **Seal** rewards the first two heavies under the initial stamp. With a base seven-second recharge, zero, one and two heavies leave seven, six and a half and six seconds respectively. Royalty doubles the discount. A repeat stamp cannot discount its own recharge. Passive fire can clear a crowd without earning a timing bonus.

## Device options and limits

| Category | What to try | What to verify |
| --- | --- | --- |
| Game | Combat speed from 50% to 150%, focus-loss pause, initial sweeping aim, hints and language | A slower pace gives more real time to react. Returning from another window must never spend a Seal or change an aim. |
| Sound | Mute, master, combat effects, interface and alerts | With one group at zero, test a shot and a menu interaction separately. There is no music or dialogue track in this build. |
| Graphics | Windowed size, fullscreen, 3D quality, vertical sync, frame limit and particles | Fullscreen follows the monitor. Try a window change without confirming it, then confirm a second change. Check the displayed image, mouse alignment and restore behavior after relaunch. |
| Accessibility | Larger text, high contrast, reduced motion, camera shake and reduced flashes | Test these independently and together. Reduced motion overrides shake and suppresses decorative particles. A lower flash setting alone cannot establish photosensitivity safety. |

Separate volume groups follow [XAG 105](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/105). The options for background motion and camera impulses address [XAG 117](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/117). Validate actual rendered glyphs at the smallest supported window and at 1080p, including the longest plate effects. Follow [XAG 101 for text measurement](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/101) and target at least 4.5:1 against the local background for essential ordinary text and 3:1 for large elements per [XAG 102](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/102). These targets still need an accessibility audit.

Window resolution and internal render scale serve different purposes. The former sets the output area. The latter changes the cost and sharpness of the 3D world while leaving the HUD on its logical canvas. [Godot's DisplayServer](https://docs.godotengine.org/en/stable/classes/class_displayserver.html) and [Viewport](https://docs.godotengine.org/en/stable/classes/class_viewport.html) document this distinction. The quality levels also change anti-aliasing, shadows and cosmetic particle budgets. Use the [siege measurements](siege-metrics.md) to compare GPU time, process CPU use and memory separately. A cheaper 3D frame can produce more frames on an uncapped system.

## Language and release checks

The [localization guide](localization.md) describes the paired embedded catalogs, locale-aware formatting, physical key prompts, typography, automated checks and layout stress tests. The operating system supplies the initial language. A saved device preference takes precedence.

Before a release, run the [reference defense](../README.md#checkpoints-and-preferences) and repeat these checks in the exported player.

1. Start from the cover using the keyboard alone. Open all four options categories and the guide, switch languages both ways and return. Verify focus after every transition. Try the pointer next and check the same actions.
2. Save before night two with a proof selected, leave during the attack, restart and compare the restored state. Cancel a replacement, then select another file. Confirm that the settings carry over and the plates do not.
3. Change combat speed, lose focus mid-attack, open settings and resume. Check that combat and cooldowns remain frozen throughout pause. Confirm the gate forecast changes when a heavy dies.
4. Test both languages at 720p and 1080p with larger text, sound muted and reduced motion. Include insufficient funds, locked upgrades, read-only warnings, results, the display countdown and every plate description. Check accents, decimal separators, placeholders, wrapping and untranslated text.
5. Let display confirmation expire and restart. Repeat with explicit confirmation. Compare the same attack on each graphics preset. Check identical enemy and kill counts before interpreting timing differences.

## Next priorities

Observe first-time players choosing a file, aiming and resuming without coaching. Record wrong clicks, missed warnings and the first point where they ask for help. Include players with different motor, visual and hearing needs. Prioritize remappable actions and keyboard alternatives for pointer-based placement and stamping, then controller navigation and exposed screen-reader semantics for the custom controls. [XAG 107](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/107) explains why alternative inputs and limiting sustained actions matter. Before expanding beyond two languages, review plural categories, font fallback and bidirectional layouts for the proposed locale.
