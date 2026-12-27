# Siege graphics and frame pacing

## Reproduction

From the project root in PowerShell, run the following with the desktop unlocked and other GPU workloads closed.

```powershell
./dev.ps1 export
./scripts/measure-siege.ps1 -Repeats 3 -Resolution 1920x1080
& ./out/windows/Outpost.console.exe --resolution 1280x720 --quit-after 135 -- --verify-display
```

The [script](../scripts/measure-siege.ps1) launches fresh Windows release processes and writes `out/siege-metrics.json`. The [sample code](../game/SiegeMetrics.cs) captures 600 intervals after 180 warmup frames on night three. One fixed simulation tick and one fixed visual update per frame isolate the same workload, independent of wall-clock duration. This is a throughput replay. Normal gameplay schedules 60 simulation ticks per second at 100% combat speed. The profile is disposable, input is disabled and audio is muted.

## Observations on 2026-12-27

Godot 4.8 .NET, Windows 10 Pro x64, Forward+ Vulkan on an NVIDIA GeForce RTX 4070, AMD Ryzen 9 7900X with 24 logical processors. The framebuffer and window both reported 1920 × 1080. VSync was disabled. All eleven runs sampled simulation ticks 180 through 780 inclusive of the last tick, reached 1,187 total kills and peaked at 180 simultaneous enemies. No camera or physics changes between presets. The graphics settings control 3D scale, MSAA, shadow atlas, shading detail and the maximum number of cosmetic sparks together. Text remains at native output resolution.

| Preset | Scale | MSAA | Shadows | Sparks | Frame p50 / p95 / p99 ms | GPU p50 ms | CPU ms/frame | Video MiB | Private MiB | Resident MiB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Economy | 67% | Off | Off | 0 | 1.584 / 2.208 / 6.695 | 0.188 | 1.953 | 69.2 | 798.8 | 589.5 |
| Balanced | 85% | 2× | 2048 | 100 | 1.592 / 2.118 / 6.729 | 0.409 | 1.979 | 139.5 | 929.6 | 589.8 |
| Fine | 100% | 4× | 4096 | 315 | 1.677 / 2.535 / 6.824 | 0.752 | 2.057 | 252.3 | 927.1 | 588.4 |

Each cell is the median of three uncapped runs per preset, rotating the order. Frame percentiles use elapsed process-loop intervals. GPU timing covers the measured viewport. CPU time sums process threads. Memory columns are sampled maxima every 60 frames, using Godot video allocations and .NET process private bytes and working set respectively. The first figure is an engine estimate, not a complete driver VRAM budget. See [Godot rendering counters](https://docs.godotengine.org/en/stable/classes/class_renderingserver.html), [.NET processor time](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.process.totalprocessortime) and [working set](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.process.workingset64).

Economy reduced reported video allocations by about 73% versus Fine, and GPU viewport time by about 75%. The resident working set stayed roughly flat. Uncapped CPU costs overlapped across runs, and the slowest 1% of frames remained near 7 ms. Lower visual quality alone does not establish a CPU improvement.

| Balanced limit | Frame p50 / p95 / p99 ms | CPU ms/frame | Process share of all logical cores |
| --- | ---: | ---: | ---: |
| 60 FPS | 16.665 / 16.685 / 16.696 | 2.552 | 0.638% |
| 120 FPS | 8.331 / 8.560 / 8.761 | 2.917 | 1.458% |

One additional process per limit. These windows lasted about ten and five seconds respectively. A lower cap reduced CPU usage per second on this test rig. The scripted replay also runs fewer ticks per second under a lower cap, so the percentage is not a prediction for a live match. Start with Balanced at 60 FPS. Try Economy for limited graphics memory and Fine for crisper silhouettes. Recheck on integrated graphics and lower-end CPUs before setting minimum requirements.

## Weapon feedback comparison

Measured on December 27, 2026 using Windows x64 release exports, Ryzen 9 7900X, GeForce RTX 4070, Vulkan Forward+, 1920 × 1080 window, VSync off, no cap. Baseline commit `6aaffaf` preceded the weapon feedback changes. The second build includes the additional hit records, lighting, particle drawing and articulated weapons. The baseline ran on the default monitor and the second build on a secondary display at the same resolution. Treat these as observed costs on one workstation. Background load, monitor scheduling and shader caches can affect the differences.

Each value is the median of three runs per preset in rotating order, with 180 warmup frames followed by 600 samples. All 18 runs started measurement at tick 180, ended at 780, recorded 1,187 kills and peaked at 180 living enemies. Use the reproduction script with `-Screen` and a verified secondary screen index. The benchmark covers automatic fire. Use the [PC playtest](pc-options.md) to evaluate the manual Seal and the audio mix separately.

| Build | Preset | Frame p50 / p95 / p99 ms | Viewport GPU p50 ms | CPU ms/frame | Video MiB | Mean draws |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Baseline | Economy | 1.602 / 2.300 / 7.828 | 0.183 | 1.901 | 68.53 | 278 |
| New | Economy | 1.402 / 1.658 / 7.752 | 0.202 | 1.641 | 69.11 | 267 |
| Baseline | Balanced | 1.816 / 2.815 / 8.311 | 0.408 | 2.005 | 138.86 | 306 |
| New | Balanced | 1.975 / 2.902 / 8.434 | 0.420 | 2.135 | 139.91 | 370 |
| Baseline | Fine | 1.698 / 2.441 / 8.007 | 0.750 | 1.979 | 251.72 | 306 |
| New | Fine | 2.080 / 2.914 / 8.726 | 0.766 | 2.240 | 252.80 | 383 |

The new Fine preset adds about 77 draw calls per frame in this sequence. All three p99 medians remain below a 60 Hz frame budget on this PC. Balanced and Fine both exceed the 8.33 ms interval of 120 Hz at p99. Measure batching of particle silhouettes and contact strokes on slower hardware before increasing the particle cap.

## Display verification

The rendered replay switches from a 1280 × 720 window to 960 × 540, exercises expiry, previews native 2560 × 1440 fullscreen on the test monitor, reverts and explicitly accepts a smaller window. It checks actual window dimensions and mode and leaves the player's settings untouched. The live confirmation lasts twelve seconds. The automated test advances its deadline to avoid waiting.

## Lantern Pass

Measured on December 27, 2026 in the Windows x64 release player on the same Ryzen 9 7900X and RTX 4070. Vulkan Forward+, 1920 × 1080 on the secondary display, VSync disabled. The automated third-night workload again reached 1,187 kills with a peak of 180 enemies. Each uncapped row shows the median of three rotating runs per quality level. Each run recorded 600 frames following 180 warmup frames. The later changes to menu focus, preview release and pause text do not occur in this workload.

| Preset | Frame p50 / p95 / p99 ms | Viewport GPU p50 ms | CPU ms/frame | Video MiB | Mean draws |
| --- | --- | ---: | ---: | ---: | ---: |
| Economy | 1.144 / 1.524 / 7.698 | 0.208 | 1.61 | 85.15 | 197 |
| Balanced | 1.646 / 2.120 / 8.300 | 0.433 | 1.98 | 155.96 | 300 |
| Fine | 1.651 / 2.442 / 8.024 | 0.815 | 1.95 | 268.85 | 313 |

The illustrated menu, new geometry and shaders coincide with about 16 MiB more sampled video memory per preset than the prior weapon feedback build. The observed draw count fell by about 70 per frame. The runs are separate samples on one PC. Background activity and caches make small timing differences difficult to attribute. A single Balanced run at each cap measured p95 of 16.692 ms at 60 and 8.370 ms at 120. These measurements do not cover menu startup, aiming with a physical mouse or other GPUs.
