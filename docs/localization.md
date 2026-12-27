# Interface localization and quality review

## Shipping contract

The Last Linocut supports English (US) and Spanish (Argentina). Use consistent second-person instructions and the existing workshop vocabulary. The game title and Pinewatch are proper names. All code, comments, IDs, source copy, test fixtures, logs and documentation stay in English. Spanish belongs only in the values of `game/*.es.json`.

- [Words](../game/Words.cs) loads matching embedded catalogs in both development and exported builds. The device setting overrides the initial system language. Unsupported languages start in English. Language changes update Godot and the custom renderer. An absent translation logs a warning and falls back to English. Missing keys fail the project check.
- The canvas draws its own text. [Godot's automatic gettext extraction](https://docs.godotengine.org/en/stable/tutorials/i18n/localization_using_gettext.html) covers scenes and GDScript. Our C# code needs a separate source check. A key should describe its purpose, even if another label has the same wording.
- Use [Signika](https://github.com/google/fonts/tree/main/ofl/signika) for body text, figures and controls. Its tabular digits keep numbers steady. Use [Grenze Gotisch](https://github.com/google/fonts/tree/main/ofl/grenzegotisch) for the title and larger workshop headings. Keep the numeric OpenType weight axis in [PrintFonts](../game/PrintFonts.cs). Ship both licenses alongside the player.

## Adding a feature

1. Identify every visible or spoken state, including disabled actions, tutorial steps, tooltips, errors, empty files, timeouts, rewards and accessibility labels. Include alternate states for reduced motion, low flashes, disabled particles and mute. Put expected bilingual outcomes in the OpenSpec change.
2. Add a stable lowercase ID such as `menu.display.seconds_one` to both `game/Menu.en.json` and `game/Menu.es.json`. Use `Hud` for siege and `Classic` for Pinewatch. New domains use paired `Domain.en.json` and `Domain.es.json` files directly under `game/`, with the lowercase domain as the first ID segment. Keep these flat UTF-8 objects unique and static.
3. Pass complete sentences to translators. Use numbered arguments so word order can change. Preserve the index, format and repetitions in both locales. Keep formatting within the [validator's supported subset](../scripts/check-i18n.mjs). Use literal IDs for every possible branch. Parameterized IDs must appear directly in `T` with all their arguments. Only messages without variables can use an indirect table lookup. Do not build IDs from player data, concatenate translated words or bake text into images.
4. Route copy through `Words.T`. For example, use `Words.DisplayCountdown(seconds)` for the display preview. Select whole singular and plural messages for bounded integer counts, including the zero case. Neutral tally labels work well for multiple independent counters. Do not generalize a two-form rule to other languages, fractions or arbitrary magnitudes. Consult [Unicode CLDR plural categories](https://www.unicode.org/cldr/charts/latest/supplemental/language_plural_rules.html).
5. Pass numeric values to format placeholders with an explicit culture. Use `Words.Percent` for integer percentages and `Words.LocalTimestamp` for saved UTC instants. Keep timestamps, enum values, input bindings, prices and other data independent of localized text. See [.NET date and time patterns](https://learn.microsoft.com/en-us/dotnet/standard/base-types/standard-date-and-time-format-strings).
6. Show physical movement keys using [keyboard labels](https://docs.godotengine.org/en/stable/classes/class_displayserver.html#class-displayserver-method-keyboard-get-label-from-physical) where available. Keep logical shortcuts consistent with the input code. Test switching layouts, including a non-QWERTY layout. Preserve arrow-key alternatives. The current movement strip expects one printable BMP character per key and falls back to the physical reference letter if the platform returns no usable label.
7. Check `npm run check:i18n` before export. `npm run check` includes this gate. `./dev.ps1 check` adds the simulation, compiled catalog and glyph checks, variable weight check and input replays. The Windows workflow runs these on pushes and pull requests. The source check is lexical. It cannot prove that every dynamic branch, icon, new source language, image or sound conveys the right meaning. Review new exemptions and extend the checker with a failing fixture for new UI paths.

## Rendered acceptance

After `./dev.ps1 export`, capture a disposable session without touching a real profile. Run from the project root in PowerShell. Verify the secondary display index and replace the example index if needed.

```powershell
$player = './out/windows/Outpost.console.exe'
$secondary = 0
foreach ($pose in 'menu','saves','settings','graphics','access','countdown','help','day','aim','attack','proof','book','win','loss') {
    & $player --screen $secondary --no-focus --resolution 1280x720 --quit-after 30 -- --pose $pose --capture "$PWD/out/en-$pose.png"
    & $player --screen $secondary --no-focus --resolution 1280x720 --quit-after 30 -- --pose $pose --capture "$PWD/out/es-$pose.png" --es --accessible
}
& $player --screen $secondary --no-focus --resolution 1280x720 --quit-after 30 -- --pose help --capture "$PWD/out/expanded.png" --pseudo
```

Repeat with normal Spanish and enlarged English, then test 1080p and the smallest supported window. Use `--pseudo` with a capture or `--quick` for [pseudolocalization](https://docs.godotengine.org/en/stable/tutorials/i18n/pseudolocalization.html). The custom renderer brackets and pads messages after formatting. It reveals untranslated copy and tight spaces. It is a stress tool, not a new selectable language.

| Review area | Inspect on screen |
| --- | --- |
| Comprehension | Identify one primary action and the cost or outcome before clicking. Confirm disabled, selected, hovered and keyboard-focused states are distinct. |
| Legibility | Check actual rendered height, glyphs, diacritics, separators, keycaps, baselines and complete lines. Allow growth before shrinking. Inspect all 16 effects, the longest prompt and large counter values. |
| Accessible cues | Keep danger, refunds and impact readable without audio, animation or color alone. Keep focus visible after live switching and returning from a dialog. |
| Text in media | Separate labels from illustration. Review gestures, symbols and directional arrows in context. Plan alternative textures, captions, descriptions and timing for any localized media. |
| Load | Recheck crowded nights with the same settings and hardware after adding fonts or effects. Keep the simulation independent. Use the [measurement protocol](siege-metrics.md). |

Follow [Xbox Accessibility Guideline 101](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/101) for measured size and scaling goals. The existing larger-text preset does not deliver 200% reflow. The hand-drawn canvas does not expose full screen-reader navigation. Track these as separate accessibility work.

## Before shipping another language

Move the two-language preference to a versioned locale tag with migration and parent-language fallback. Review regional formats, grammatical gender and plural selection with a native speaker. Extend resource discovery, validator, glyph tests, font licenses and input prompts. Confirm line breaking, shaping and grapheme handling. For right-to-left languages, implement logical anchors, mirrored reading order, focus traversal and mixed-direction numeric isolates. Preserve the physical battlefield and control directions. [Godot's internationalization guide](https://docs.godotengine.org/en/stable/tutorials/i18n/internationalizing_games.html) explains how mirroring affects controls. Manually drawn coordinates require a separate layout review.
