using System;
using Defense;
using Godot;

public partial class Outpost : Node3D
{
    private readonly bool bench = OS.GetCmdlineUserArgs().AsSpan().Contains("--bench");
    private readonly Node3D[] towers = new Node3D[Battle.Pads.Length];
    private readonly MeshInstance3D[] beams = new MeshInstance3D[Battle.Pads.Length];
    private readonly int[] flashUntil = new int[Battle.Pads.Length];
    private readonly Camera3D camera = new() { Projection = Camera3D.ProjectionType.Orthogonal, Size = 15.9f };
    private readonly Hud hud = new();
    private readonly MultiMesh enemies = new() {
        TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true,
        Mesh = new CylinderMesh { TopRadius = .285f, BottomRadius = .42f, Height = .82f, RadialSegments = 8, Rings = 0 },
        InstanceCount = 1000, VisibleInstanceCount = 0
    };
    private Battle battle = null!;
    private Battle? uploadedBattle;
    private int uploadedTick;
    private bool paused;
    private string? capture;
    private readonly double[] timings = new double[600];
    private ulong previous;
    private int frames;
    private int warmupTick;

    public override void _Ready()
    {
        string[] args = OS.GetCmdlineUserArgs();
        Words.Spanish = Array.IndexOf(args, "--es") >= 0;
        DisplayServer.WindowSetTitle(Words.T("classic.title"));
        int index = Array.IndexOf(args, "--capture");
        if (index >= 0 && index + 1 < args.Length) capture = args[index + 1];
        if (bench) DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        if (bench || capture != null) RenderingServer.FramePostDraw += OnFrame;

        var island = new Island();
        island.Create(this);
        AddChild(camera);
        camera.Position = new(-3.6f, 26, 22);
        camera.LookAt(Vector3.Zero);
        AddChild(new MultiMeshInstance3D {
            Multimesh = enemies, MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://Raider.gdshader") }
        });
        var ray = new BoxMesh {
            Material = new StandardMaterial3D {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new("89ffff")
            }
        };
        for (int i = 0; i < towers.Length; i++)
        {
            towers[i] = island.Tower(Island.At(Battle.Pads[i]));
            AddChild(towers[i]);
            beams[i] = new MeshInstance3D { Mesh = ray, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            AddChild(beams[i]);
        }
        AddChild(hud);
        Reset();
        if (capture != null && !bench)
        {
            battle.Build(1);
            battle.Build(3);
            for (int i = 0; i < 1300; i++) Step();
            battle.Build(4);
            while (battle.Shots.Count == 0 && battle.Tick < 1330) Step();
        }
    }

    private void Reset()
    {
        battle = new Battle(bench ? 1000 : 0);
        paused = !bench && capture == null;
        Array.Clear(flashUntil);
    }

    public override void _ExitTree()
    {
        if (bench || capture != null) RenderingServer.FramePostDraw -= OnFrame;
    }

    private void OnFrame()
    {
        ulong now = Time.GetTicksUsec();
        frames++;
        if (frames == 12 && capture != null)
        {
            using var image = GetViewport().GetTexture().GetImage();
            var result = image.SavePng(capture);
            if (result != Error.Ok) GD.PushError($"Capture failed: {result}");
            if (!bench || result != Error.Ok) GetTree().Quit(result == Error.Ok ? 0 : 1);
        }
        if (!bench || frames > 120 + timings.Length) return;
        if (frames == 120) warmupTick = battle.Tick;
        if (frames > 120) timings[frames - 121] = (now - previous) / 1000.0;
        previous = now;
        if (frames != 120 + timings.Length) return;
        Array.Sort(timings);
        var draws = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        GD.Print($"GPU {RenderingServer.GetVideoAdapterName()} | {RenderingServer.GetCurrentRenderingMethod()} / {RenderingServer.GetCurrentRenderingDriverName()}");
        using var frame = GetViewport().GetTexture().GetImage();
        GD.Print($"Window {GetWindow().Size} | framebuffer {frame.GetSize()} | draw calls {draws} | simulation ticks {battle.Tick - warmupTick}");
        GD.Print($"Frame intervals (600 samples, 1000 enemies): p50 {timings[299]:F3} ms, p95 {timings[569]:F3} ms, p99 {timings[593]:F3} ms");
        GetTree().Quit();
    }

    private int PadAt(Vector2 mouse)
    {
        for (int i = 0; i < towers.Length; i++)
            if (camera.UnprojectPosition(towers[i].Position + Vector3.Up * .27f).DistanceTo(mouse) < 35)
                return i;
        return -1;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (bench || capture != null) return;
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            if (key.Keycode == Key.R) Reset();
            if (key.Keycode == Key.Space) paused = !paused;
        }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
            battle.Build(PadAt(click.Position));
    }

    private void Step()
    {
        battle.Step();
        foreach (var shot in battle.Shots)
        {
            Vector3 a = towers[shot.Pad].Position + Vector3.Up * 2;
            Vector3 b = Island.At(shot.Target) + Vector3.Up * .45f;
            var basis = Basis.LookingAt(b - a) * Basis.FromScale(new(.064f, .064f, a.DistanceTo(b)));
            beams[shot.Pad].Transform = new Transform3D(basis, (a + b) / 2);
            flashUntil[shot.Pad] = battle.Tick + 7;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (bench || (!paused && capture == null && !battle.Won && !battle.Lost)) Step();
    }

    public override void _Process(double delta)
    {
        for (int i = 0; i < towers.Length; i++)
        {
            towers[i].Visible = battle.Built[i];
            beams[i].Visible = flashUntil[i] > battle.Tick && !battle.Lost && !battle.Won;
        }
        if (uploadedBattle != battle || uploadedTick != battle.Tick) UploadEnemies();
        int hover = bench || capture != null ? -1 : PadAt(GetViewport().GetMousePosition());
        hud.UpdateState(battle, camera, hover, paused, bench);
    }

    private void UploadEnemies()
    {
        enemies.VisibleInstanceCount = battle.Enemies.Count;
        for (int i = 0; i < battle.Enemies.Count; i++)
        {
            var enemy = battle.Enemies[i];
            var p = Island.At(enemy.Position);
            float phase = battle.Tick * .14f + p.X + p.Z;
            p.Y = .52f + Mathf.Sin(phase) * .07f;
            enemies.SetInstanceTransform(i, new Transform3D(new Basis(Vector3.Up, -.12f + .18f * Mathf.Sin(phase)), p));
            enemies.SetInstanceColor(i, new Color(.95f, .29f - .28f * enemy.HealthFraction, .058f));
        }
        uploadedBattle = battle;
        uploadedTick = battle.Tick;
    }
}
