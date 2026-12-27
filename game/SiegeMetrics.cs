using Godot;
using System;
using System.Diagnostics;
using System.Text.Json;

public partial class Cinderwatch
{
    private bool measuring;
    private int measureQuality, measureCap;
    private SiegeSample? sample;

    private void ReadMetrics(string[] args)
    {
        int i = Array.IndexOf(args, "--measure-siege");
        if (i < 0) return;
        measuring = true;
        if (i + 2 >= args.Length || !int.TryParse(args[i + 1], out measureQuality)
            || measureQuality is < 0 or > 2 || !int.TryParse(args[i + 2], out measureCap)
            || measureCap is < 0 or > 1000)
        {
            GD.PushError("Expected --measure-siege <quality 0..2> <FPS cap 0..1000>.");
            GetTree().Quit(1);
            measureQuality = measureCap = 0;
        }
    }

    // One tick per rendered frame fixes the horde and attack workload across
    // profiles. This deliberately measures throughput, not real-time game speed.
    private void MeasureFrame()
    {
        if (sample == null && (DisplayServer.GetName() == "headless" || game.Night != 3 ||
            game.Phase != Defense.Stage.Night || game.Tick != 0))
        {
            GD.PushError("The siege benchmark requires a rendered window at the start of night three.");
            GetTree().Quit(1);
            return;
        }
        sample ??= new SiegeSample(GetViewport().GetViewportRid());
        if (sample.Complete(this))
        {
            sample.Dispose();
            GetTree().Quit();
            return;
        }
        Advance(default);
    }

    private sealed class SiegeSample : IDisposable
    {
        private const int Warmup = 180, Count = 600;
        private const double MiB = 1024 * 1024;
        private readonly Process process = Process.GetCurrentProcess();
        private readonly double[] interval = new double[Count], cpu = new double[Count], gpu = new double[Count];
        private readonly Rid viewport;
        private int frames, tick, peakHorde;
        private ulong start, previous;
        private TimeSpan cpuStart;
        private long peakResident, peakPrivate;
        private ulong peakVideo, drawCalls;

        public SiegeSample(Rid viewport)
        {
            this.viewport = viewport;
            RenderingServer.ViewportSetMeasureRenderTime(viewport, true);
        }

        public void Dispose()
        {
            RenderingServer.ViewportSetMeasureRenderTime(viewport, false);
            process.Dispose();
        }

        private static object Distribution(double[] values)
        {
            Array.Sort(values);
            double At(double p) => values[(int)Math.Ceiling(p * values.Length) - 1];
            return new { p50 = At(.50), p95 = At(.95), p99 = At(.99) };
        }

        public bool Complete(Cinderwatch player)
        {
            int i = frames++ - Warmup;
            if (i < 0) return false;
            if (i == 0)
            {
                tick = player.game.Tick;
                cpuStart = process.TotalProcessorTime;
                previous = start = Time.GetTicksUsec();
                return false;
            }

            ulong now = Time.GetTicksUsec();
            interval[i - 1] = (now - previous) / 1000.0;
            previous = now;
            cpu[i - 1] = RenderingServer.ViewportGetMeasuredRenderTimeCpu(viewport);
            gpu[i - 1] = RenderingServer.ViewportGetMeasuredRenderTimeGpu(viewport);
            drawCalls += RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
            peakHorde = Math.Max(peakHorde, player.game.Horde.Count);
            if (i % 60 == 0)
            {
                process.Refresh();
                peakResident = Math.Max(peakResident, process.WorkingSet64);
                peakPrivate = Math.Max(peakPrivate, process.PrivateMemorySize64);
                peakVideo = Math.Max(peakVideo, RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed));
            }
            if (i < Count) return false;

            double durationMs = (now - start) / 1000.0;
            double processMs = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
            var window = player.GetWindow();
            var view = player.GetViewport();
            // Readback would force GPU synchronization. Do this after the timed window.
            using var image = view.GetTexture().GetImage();
            var result = new
            {
                quality = player.measureQuality, fpsCap = Engine.MaxFps, vsync = DisplayServer.WindowGetVsyncMode().ToString(),
                window = window.Size.ToString(), framebuffer = image.GetSize().ToString(), scale = view.Scaling3DScale,
                msaa = view.Msaa3D.ToString(), shadowAtlas = player.world.ShadowSize,
                gpu = RenderingServer.GetVideoAdapterName(), driver = RenderingServer.GetCurrentRenderingDriverName(),
                renderer = RenderingServer.GetCurrentRenderingMethod(), cpu = OS.GetProcessorName(),
                warmup = Warmup, frames = Count, startTick = tick, endTick = player.game.Tick,
                kills = player.game.Kills, peakHorde, durationMs, avgDraws = (double)drawCalls / Count,
                frameMs = Distribution(interval), viewportCpuMs = Distribution(this.cpu), viewportGpuMs = Distribution(this.gpu),
                processMsPerFrame = processMs / Count, processCpuPercent = 100 * processMs / (durationMs * System.Environment.ProcessorCount),
                logicalCores = System.Environment.ProcessorCount, sampledWorkingMiB = peakResident / MiB,
                sampledPrivateMiB = peakPrivate / MiB, sampledVideoMiB = peakVideo / MiB
            };
            GD.Print("SIEGE_METRICS " + JsonSerializer.Serialize(result));
            return true;
        }
    }
}
