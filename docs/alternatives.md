# When to reconsider the engine

The [main decision](engine-choice.md) assumes a PC game with stylized 3D art, an elevated camera and optional ports. This survey uses published capabilities. Only Godot was tested locally. No cross-engine performance ranking follows from these sources.

**Stride** is the closest alternative for testing the existing C# simulation with another renderer. **Bevy** is the most relevant alternative if profiling shows that large numbers of independent systems dominate the frame and the team wants to work in Rust.

| Candidate | What would justify a trial | Cost or risk to test |
| --- | --- | --- |
| [Stride](https://www.stride3d.net/features/) | A C# engine with shader and script hot reload could shorten visual iteration. | Time a real shader edit. The [editor requires Windows and consoles lack official support](https://www.stride3d.net/faq/). |
| [Bevy](https://bevy.org/) | Its parallel entity component system suits a simulation with many independent tasks. | Port a representative battle and budget for [breaking API changes](https://github.com/bevyengine/bevy). |
| [Fyrox](https://github.com/FyroxEngine/Fyrox) | The team wants Rust and a visual scene editor for authoring maps. | Measure the loop from moving a pad to replaying a wave, including rebuilds. |
| [O3DE](https://docs.o3de.org/docs/welcome-guide/features-intro/) and [CRYENGINE](https://www.cryengine.com/features) | Custom render passes in Atom or an existing Sandbox environment pipeline become central to production. | Rebuild the same small island and check how much detail survives at gameplay zoom. |
| [Defold](https://defold.com/product/) and [Cocos Creator](https://docs.cocos.com/creator/3.8/manual/en/editor/preview/index.html) | Mobile becomes a launch target. Defold offers live Lua and asset updates on devices. Cocos supports web and native previews. | Verify shadows, crowd visibility and thermal stability on a target phone in a release build. |
| [PlayCanvas](https://developer.playcanvas.com/user-manual/engine/) and [Babylon.js](https://www.babylonjs.com/specifications/) | One-click browser playtests drive distribution. Both support WebGPU and WebGL. | Test first-load latency, graphics fallback and desktop packaging. |
| [Three.js](https://threejs.org/docs/pages/InstancedMesh.html) and [PixiJS](https://pixijs.com/) | The game lives inside an existing web app. Three.js exposes mesh instancing. PixiJS supports both sprites and 3D. | Account for input, level editing, diagnostics and the simulation bridge. |
| [GameMaker](https://gamemaker.io/en), [LÖVE](https://love2d.org/) and [Phaser](https://github.com/phaserjs/phaser) | Art shifts to sprites or pre-rendered views. Choose an integrated 2D editor, Lua framework or browser workflow respectively. | Test directional animation, sprite memory and readability at multiple zoom levels. |
| [Construct](https://www.construct.net/en/make-games/games-editor) and [GDevelop](https://gdevelop.io/) | Designers need to experiment with game rules through visual tools. | Try reviewing a balance change in source control and running unattended replays before adopting either for production. |
| [MonoGame](https://monogame.net/), [libGDX](https://libgdx.com/) and [raylib](https://www.raylib.com/) | Existing C#, Java or C tools already cover much of the production pipeline. | Estimate the work to add map editing, materials, animation preview and asset validation. |

## How to test a challenger

Keep the route, tower placement schedule, enemy counts, camera, shadows and resolution fixed. Compare combat outcomes first. Then record release frame times, simulation cost, memory and the time from a balance or shader edit to visible feedback. Include a cold launch and repeated warm runs. Check that players can identify the leading enemy and available pads during overlapping effects.

Keep game-specific rules and replay tests in-house. If a profiler identifies a bottleneck, trial a focused change such as a spatial index or batched rendering before funding a custom engine. Replacing the entire stack also takes ownership of asset import, driver compatibility, debugging tools and future ports.
