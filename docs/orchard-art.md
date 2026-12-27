# The Bell Orchard

## Read the stage

A silent bell hangs opposite a cathedral. When the owl opens its eyes, an army spills across the last strip of a print. The rider, towers and bridge cast shadows in the same space. A distant painting beyond the arches gives the player a sense of the drop without moving the aiming plane.

| Choice from the [quality dictionary](quality-dictionary.md) | Player benefit | Workload and limits |
| --- | --- | --- |
| Value hierarchy, silhouette and color scripting | Ink enemies cross pale paper. The cathedral, rust-colored flowers and river frame the playable strip. Dusk rolls over three different night colors. | One distant textured plane. Economy skips the second mist octave and sun shafts. High contrast lowers the background intensity. |
| Modular geometry and atmospheric perspective | The arches narrow toward the gorge. Raised weapon sites read separately from the background. | A fixed 3D deck and orthographic camera keep screen-space input aligned. The shadowless backdrop uses screen UVs. |
| Procedural animation and instancing | Water moves below the cliff and moths follow the flowers. The cracked bell answers a curious player. | A single MultiMesh holds eleven residents and thirteen visitors. Presentation time stops during pause. Reduced motion replaces the spiral with a stationary formation. |
| Leading lines and anticipation | A tool rises from its socket before purchase. The guide emphasizes where the shot crosses the paper. | Sample the central ray of the active preview in 80 steps. This is a guide, not a damage prediction for the entire sweep. |
| Visual continuity | The workshop and field share brass engravings. Lock, check and fill marks make ownership readable without hue. | One mipmapped atlas for the four permanent tools. All player-facing labels use the catalogs. |

## Playtest

1. Use a disposable run with `-- --quick`. Hover over every empty socket. Check the weapon silhouette and guide against the `blueprint` capture. Move away and check that gold and buildings stayed unchanged. Try an unaffordable tool, then aim, cancel and re-aim.
2. Click the cracked bell at the upper right by day. Watch the moths rise, listen for the chime and check gold. Repeat while aiming and at night. The bell must yield to normal targeting. Sell an occupied upper-right Press by its blades.
3. Compare each sunset. Pause over the waterfall, then resume. Inspect the entry arch, gate warning, Seal and impact silhouettes as the horde grows. Repeat with high contrast, no sound, reduced flashes and reduced motion.
4. Before nights two and three compare the three effects. Select one, deselect it and start with another. Check that the effect matches the reminder and expires by the next day.
5. Inspect the workshop before the first night and after victory and defeat. Explain the Ink balance, which plates persist, which two plates unlock the final one, and what the next edition changes. Buy the two middle plates in either order. Verify the deduction against the preview, then reopen the file.
6. Repeat the [capture matrix](pc-options.md#bell-orchard-visual-checks) in both languages at the largest text size. Review `-- --reel` at normal speed for timing. Use the [measurement procedure](siege-metrics.md) for frame timing. Movie Writer renders at a fixed step and cannot measure live performance.

## Release sample

December 27, 2026 on Windows x64, Godot 4.8 .NET release, Ryzen 9 7900X and RTX 4070, Vulkan Forward+, 1920 × 1080 on the secondary monitor. VSync and the frame cap were off. The muted night-three replay advanced one tick per frame and recorded 600 intervals after 180 warmup frames. All nine runs reached 1,187 kills and a peak of 180 enemies. Columns show the median of three rotating runs per preset.

| Preset | Frame p50 / p95 / p99 ms | Viewport GPU p50 ms | Process CPU ms/frame | Sampled video MiB | Mean draws |
| --- | --- | ---: | ---: | ---: | ---: |
| Economy | 1.100 / 1.376 / 8.004 | 0.175 | 1.46 | 90.75 | 187 |
| Balanced | 1.470 / 1.859 / 8.406 | 0.340 | 1.77 | 161.30 | 264 |
| Fine | 1.464 / 1.900 / 8.532 | 0.565 | 1.80 | 274.14 | 266 |

This measures throughput during a repeatable fight. It excludes scene loading, live input latency and frame pacing under the player's chosen cap. Sampled video memory grew by roughly 5–6 MiB per preset over the [previous illustrated pass](siege-metrics.md). The working set stayed around 611–615 MiB across presets.

## Original artwork

Generated with the built-in image tool for this project. Godot supplies the lighting, scene motion, game meshes, text and controls. The following prompts document the art direction.

### [BellOrchard.png](../game/BellOrchard.png)

<details>
<summary>Generation prompt</summary>

Generate an original ultra wide 16:9 full bleed in-game environment painting, a premium hand-crafted dark fairy tale. The Drowned Bell Orchard, an awe-inspiring sacred mountain chasm seen looking steeply DOWN from a flying bird, high oblique aerial. This is JUST a distant world painting far below a floating stage. No stage, no road, NO bridge or walkway crossing the picture. No people, characters, text, logo, HUD or frame. The brightest most beautiful storytelling is in the UPPER QUARTER and very bottom corners, center is quiet deep negative space of muted shadowy indigo fog. At top left a dusky apricot glow catches hundreds of tiny amber lights and the sloping bell roofs of a forgotten pointed cathedral town cut into tall vertical slate precipices. At the very top around one third across a spectacular waterfall descends as luminous thin silver blue threads into indigo mist. Thin layers of receding vertical needle rock formations in icy jade light at top center, small silhouettes of swallows far off. At upper right in shadow a giant broken filigree bronze chime wrapped in red ribbons and twisting roots hangs from a bare crooked ancient tree over the abyss. Bottom corners silhouette framing, delicate twisted black navy thorn branches with clusters of glowing red bell-shaped hanging blossoms and spindly ferns silhouetted against blue-green mist way below. Bottom center descends to a luminous turquoise river winding FAR BELOW in depth among impossibly deep pointed spires, thousands of feet below. No horizon, no sky. Extreme feeling of altitude. Composition organic and beautifully asymmetric. Ink engraving aesthetic, masterful subtle layered gouache painted shapes with graphic cut-paper chiaroscuro, spare intricate etched highlights with lost edges in rich velvety blue shadows. Midnight indigo and muted peacock teal offset very selective sparks of burnt vermilion and saffron. Harmonized shapes, beautiful painterly details, expressive, dreamy melancholy, enigmatic and grand, never kitsch. NOT photorealistic, no 3d rendering, no vector clipart, no borders. Full-screen 16:9 landscape.

</details>

### [OrchardFlight.png](../game/OrchardFlight.png)

<details>
<summary>Generation prompt</summary>

An original wide 16:9 premium hand-painted title screen illustration for a lyrical dark fantasy game. Use the supplied image ONLY as a reference for the location, the distant cathedral spires, bell orchard, thin waterfall and palette, and paint this brand new, more intimate view from a ledge. NO logos, words, typography, watermarks, letters, interface, captions or symbols. Strong composition with all the important action at center RIGHT and full LEFT 40% nearly black indigo shadow with no subjects, quiet negative space for a future menu. In the right two thirds, a tiny intrepid masked traveller, back turned in a wide woven golden conical straw hat and a flowing vermilion scarf and cloak embroidered with ancient golden ink designs. Riding an elegant huge fantastical dark navy swallow with long deeply forked tail, a visible tiny warm eye, long bladelike feathered wings. The riding bird just taking off from a dark thicket of the luminous red hanging bell-shaped flowers at bottom right, wings spread. Focal point is the traveler in red, clearly visible center right, raised atop the bird's back. Beyond them an enormous glowing pale gold crescent moon and a kingdom of floating gothic bell towers above an indigo gorge with amber city lights and faint waterfalls. A giant cracked bronze bell with silk pennants and black twisted branches hangs from the upper right edge. Three tiny warm golden luminous moths guide the hero. Graceful wind through the cape, silhouette and composition full of longing, vast negative space at the left, dreamy dusk teal sky. A masterpiece of color and hand drawn brushwork, etched ink engraving, woodblock cut marks and textiles, organic shadow masses, softly painted gouache mist, intricate illustrative details. No 3D render or photorealism. Full-bleed landscape.

</details>

### [OrchardRelics.png](../game/OrchardRelics.png)

<details>
<summary>Generation prompt</summary>

Square 1:1 video game INVENTORY ART asset atlas. Exactly FOUR different, large, richly illustrated collectible relics on a completely transparent background in a strict 2x2 grid of equal squares, centered exactly at 25% 25%, 75% 25%, 25% 75%, 75% 75%. Each is isolated with a comfortable transparent margin, each object uses about 77% of its own square. No borders, text, numbers, captions, backdrop, UI, grid lines or cast shadow. Intricate art nouveau ink etching with flat, powerful two-tone gouache shapes, dark indigo ink outlines, luminous ivory highlights, filigree of antique gold, red ribbons and jewel tones, as in an illuminated gothic fairy tale. Distinct readable chunky silhouettes for display as tiny icons. Top left: an antique letterpress type block, a dark teal and gold thick metal cube viewed in three quarter perspective with an ivory top face containing a single huge ornate black uppercase letter T engraved on the top, on the side beautiful brass machinery. Top right: antique open pointed silver embroidery scissors with long blades and ornate gold handles in the shape of a swan, leaning diagonally. Bottom left: a sculptural cluster of three lit red sealing wax candles of different heights, drips of wax, yellow fire and a little gold brass base. Bottom right: a round crimson wax stamp seen face-on with ragged edges and an embossed gold all-seeing eye with rays, tiny gold filigree. NO other objects. Each relic fully visible. Crystal-clear and distinctive.

</details>
