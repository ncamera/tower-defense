# Windows prototype measurements

**2026-12-27 UTC** · Ryzen 9 7900X, 32 GB class system, GeForce RTX 4070 12 GB, driver 581.08, Windows x64, Vulkan, Godot 4.8 stable .NET and SDK 10.0.405. [Raw runs](baseline-windows.txt) are included. Each cell is the median of the corresponding nearest-rank percentile across three separate runs. Lower times are better.

## Rendering and game loop

| Windows release, 1,000 enemies | p50 ms | p95 ms | p99 ms | Draw calls at end | Ticks sampled |
| --- | ---: | ---: | ---: | ---: | ---: |
| Forward+ 1920×1080 window | 0.997 | 1.488 | 1.550 | 61 | 40 |
| Mobile 1920×1080 window | 0.519 | 0.840 | 1.029 | 37 | 20–21 |
| Forward+ 2560×1440 fullscreen | 1.873 | 2.415 | 2.529 | 61 | 68–70 |

The player measures wall time between post-draw callbacks with VSync disabled. It skips 120 frames and records 600 intervals. A pixel readback after the sampling window confirms the framebuffer size. The loop includes rendering and game work. GPU queueing, presentation and the OS affect it. This does not measure GPU execution time or display latency.

The scene has six firing towers and 1,000 simple overlapping instanced enemies on one short path. Enemies recycle. The 60 Hz simulation updates instance data only when the battle advances. Faster runs cover fewer simulation ticks. Each sample window lasts about a third of a second to just over a second. Mobile here is a renderer on the same desktop GPU. It drops features such as screen-space ambient occlusion. The 1440p run also changes the window mode.

**Implication.** The prototype has room to develop the art and combat on this PC. Keep Forward+ for the next art pass and evaluate Mobile on slower devices. Thousands of individually animated units, overlapping areas of effect, cold shader compilation, audio, sustained pacing and minimum-spec performance remain untested.

## Simulation only

| Release workload | p50 ms/tick | p95 ms/tick | p99 ms/tick | Managed bytes on measured thread |
| --- | ---: | ---: | ---: | ---: |
| 1,000 enemies | 0.0012 | 0.0024 | 0.0025 | 0 |
| 10,000 enemies | 0.0112 | 0.0234 | 0.0243 | 0 |

The console runner disables tiered compilation for Release, warms up 3,000 ticks and times 6,000 calls to `Battle.Step()` with a monotonic clock. It measures managed allocation on that thread during the loop. It excludes startup, display, input and sound. Six staggered towers scan for targets on cooldown. Movement uses precomputed samples. A larger map with pathfinding or hundreds of active towers is a different workload.

## Iteration

In a separate checkout with warm caches, touching `sim/Battle.cs` forced a rebuild before the 1280×720 debug capture. Median elapsed time from launching the capture command through process exit was **2.20 s** across five runs (2197, 2131, 2158, 2229 and 2197 ms in order). This includes the build, engine startup, replay to a combat pose, screenshot and shutdown. Asset imports, content editing and interactive Play Mode can have different costs.

## Reproduce

Run `./dev.ps1 setup`, then `./dev.ps1 export`. On a 2560×1440 display, run the following from PowerShell. The fullscreen trial follows the current display mode. Check the printed resolution and actual renderer on every device.

```powershell
foreach ($run in 1..3) {
    ./dev.ps1 bench
    foreach ($renderer in 'forward_plus', 'mobile') {
        ./out/windows/Outpost.console.exe --disable-vsync --resolution 1920x1080 --rendering-method $renderer --quit-after 800 -- --bench
    }
    ./out/windows/Outpost.console.exe --disable-vsync --fullscreen --rendering-method forward_plus --quit-after 800 -- --bench
}
foreach ($run in 1..5) {
    (Get-Item sim/Battle.cs).LastWriteTime = Get-Date
    (Measure-Command { ./dev.ps1 capture -Resolution 1280x720 | Out-Null }).TotalSeconds
}
```
