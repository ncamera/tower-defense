using Defense;
using Godot;
using static Godot.Vector3;
using Point = System.Numerics.Vector2;

public partial class BreachWorld : Node3D
{
    private sealed class Site
    {
        public required MeshInstance3D Base, Weapon, Halo, Mechanism, LeftBlade, RightBlade;
        public Gear Built;
        public float Kick, Rise, Lift;
    }

    private readonly Site[] sites = new Site[Siege.Pads.Length];
    private readonly ArrayMesh[] buildings = new ArrayMesh[5];
    private readonly ArrayMesh[] platforms = new ArrayMesh[5];
    private readonly ArrayMesh[] mechanisms = new ArrayMesh[5];
    private readonly ShaderMaterial surface = new(), sea = new(), terrain = new(), crowd = new();
    private DirectionalLight3D sun = null!;
    private ArrayMesh vacant = null!, calmLamp = null!, warningLamp = null!;
    private MeshInstance3D lamps = null!, leftWing = null!, rightWing = null!;
    private MultiMesh grunts = null!, giants = null!;
    private MeshInstance3D eyes = null!, mount = null!, aura = null!, locator = null!;
    private Point lastRider;
    private float dusk, time, riderAngle = Mathf.Pi, step, flight, wingKick;
    private float lastBrightness, lastRecoil;
    private Vector4 sealPool, burstPool, waxPool;
    private bool lastContrast, lastWarning, lastReduced, lastLowFlash;
    public bool LowFlash { get; set; }
    public bool HighContrast { get; set; }
    public bool ImpactLights { get; set; } = true;
    public float Recoil { get; set; } = 1;
    public float Brightness { get; set; } = 1;
    public int ShadowSize { get; private set; }
    private int lastTick = -1;
    private Siege? lastSiege;
    private static Vector3 At(Point point) => new(point.X, 0, point.Y);

    private MeshInstance3D Model(Mesh mesh, Vector3 position)
    {
        var part = new MeshInstance3D { Mesh = mesh, MaterialOverride = surface, Position = position };
        AddChild(part);
        return part;
    }

    private MultiMesh Battalion(bool heavy)
    {
        var batch = new MultiMesh
        {
            Mesh = BreachPieces.Orc(heavy), TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true, VisibleInstanceCount = 0
        };
        AddChild(new MultiMeshInstance3D { Multimesh = batch, MaterialOverride = crowd });
        return batch;
    }

    public void Create()
    {
        sun = new DirectionalLight3D
        {
            RotationDegrees = new(-49, -137, 0), DirectionalShadowMaxDistance = 52,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal,
            ShadowBias = .032f, ShadowNormalBias = .8f, ShadowBlur = 1.18f
        };
        AddChild(sun);
        surface.Shader = GD.Load<Shader>("res://Breach.gdshader");
        crowd.Shader = terrain.Shader = surface.Shader;
        crowd.SetShaderParameter("horde", true);
        terrain.SetShaderParameter("terrain", true);
        Vector3 upper = BreachLandscape.Beacon(-1), lower = BreachLandscape.Beacon(1);
        terrain.SetShaderParameter("lamps", new Vector4(upper.X, upper.Z, lower.X, lower.Z));
        sea.Shader = GD.Load<Shader>("res://Cove.gdshader");
        AddChild(new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new(52, 52) }, MaterialOverride = sea, Position = Down * 1.41f
        });
        Model(new BreachLandscape().Bake(), Zero).MaterialOverride = terrain;
        calmLamp = BreachPieces.Lamps(false);
        warningLamp = BreachPieces.Lamps(true);
        lamps = Model(calmLamp, Zero);
        lamps.MaterialOverride = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true
        };
        eyes = Model(BreachPieces.Eyes(), BreachLandscape.Mask + Up * .31f);
        for (int i = 0; i < platforms.Length; i++) platforms[i] = BreachPieces.Platform(i);
        vacant = BreachPieces.Platform(0, true);
        var leftBlade = BreachPieces.Blade(-1);
        var rightBlade = BreachPieces.Blade(1);
        var halo = BreachPieces.Halo(1.09f);
        mechanisms[(int)Gear.Mill] = BreachPieces.Sails();
        mechanisms[(int)Gear.Repeater] = BreachPieces.Striker();
        mechanisms[(int)Gear.Flame] = BreachPieces.Candles();
        for (int i = 1; i < buildings.Length; i++) buildings[i] = BreachPieces.Building((Gear)i);
        for (int i = 0; i < sites.Length; i++)
        {
            var p = At(Siege.Pads[i]);
            var site = sites[i] = new Site
            {
                Base = Model(platforms[0], p), Weapon = Model(buildings[1], p), Halo = Model(halo, p),
                Mechanism = new MeshInstance3D { MaterialOverride = surface },
                LeftBlade = Model(leftBlade, p), RightBlade = Model(rightBlade, p)
            };
            site.Weapon.AddChild(site.Mechanism);
            site.LeftBlade.Visible = site.RightBlade.Visible = false;
            site.Weapon.Visible = site.Halo.Visible = site.Mechanism.Visible = false;
        }
        grunts = Battalion(false);
        giants = Battalion(true);
        mount = Model(BreachPieces.Mount(), Zero);
        MeshInstance3D Wing(int sign)
        {
            var wing = new MeshInstance3D { Mesh = BreachPieces.Wing(sign), MaterialOverride = surface,
                Position = new(0,.45f,sign * .13f) };
            mount.AddChild(wing);
            return wing;
        }
        leftWing = Wing(-1);
        rightWing = Wing(1);
        aura = Model(BreachPieces.Halo(.87f), Zero);
        // Buildings can overlap the rider when viewed from above. Keep a small compass
        // marker readable even while the bird is behind a press or a leaf.
        var pointer = new BreachMesh();
        pointer.Face(new(-.19f, 0, -.13f), new(.19f, 0, -.13f), new(0, 0, .14f), "+ab422e");
        locator = Model(pointer.Bake(), Zero);
        locator.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        locator.MaterialOverride = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new("ab422e"),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha, NoDepthTest = true, RenderPriority = 5
        };
        Light(0);
    }

    public void Quality(int level, int shadowLevel)
    {
        // The whole play area fits one independently adjustable orthographic map.
        int size = shadowLevel switch { 0 => 0, 1 => 2048, _ => 4096 };
        sun.ShadowEnabled = size > 0;
        if (ShadowSize != size || size == 0)
            RenderingServer.DirectionalShadowAtlasSetSize(Mathf.Max(size, 512), true);
        ShadowSize = size;
        terrain.SetShaderParameter("fine", level > 0);
        surface.SetShaderParameter("fine", level > 0);
    }

    private void Light(float shade)
    {
        dusk = shade;
        sun.LightColor = new Color(1f, .98f, .94f).Lerp(new Color(.88f, .99f, 1f), dusk);
        surface.SetShaderParameter("dusk", shade);
        terrain.SetShaderParameter("dusk", shade);
        crowd.SetShaderParameter("dusk", shade);
        sea.SetShaderParameter("dusk", shade);
    }

    // One independent slot per source keeps overlapping Wax volleys from erasing
    // the Seal. XY is the board point, Z the inverse squared radius and W the life.
    public void Pulse(Point position, bool seal)
    {
        if (seal) sealPool = new(position.X, position.Y, .067f, 1);
        else burstPool = new(position.X, position.Y, .21f, 1);
    }

    private static bool UpdatePool(ref Vector4 pool, float duration, float dt, bool clear)
    {
        if (pool.W <= 0) return false;
        pool.W = clear ? 0 : Mathf.Max(0, pool.W - dt / duration);
        return true;
    }

    public void Fire(Volley shot)
    {
        if (shot.Pad < 0)
        {
            riderAngle = -Mathf.Atan2(shot.To.Y - shot.From.Y, shot.To.X - shot.From.X);
            wingKick = 1;
            return;
        }
        sites[shot.Pad].Kick = 1;
        if (shot.Kind == Gear.Flame)
        {
            var mouth = Point.Lerp(shot.From, shot.To, .23f);
            waxPool = new(mouth.X, mouth.Y, .24f, 1);
        }
    }

    public void Display(Siege s, int hoverPad, int aimPad, float previewAngle, Gear previewGear, bool reduced, float dt)
    {
        bool reset = s != lastSiege;
        if (reset)
        {
            lastRider = s.Rider;
            riderAngle = Mathf.Pi;
            step = flight = wingKick = 0;
            lastSiege = s;
        }
        if (Brightness != lastBrightness)
        {
            lastBrightness = Brightness;
            sun.LightEnergy = Brightness;
            sea.SetShaderParameter("brightness", Brightness);
        }
        bool clear = reset || reduced || LowFlash || HighContrast || !ImpactLights || s.Phase != Stage.Night;
        if (UpdatePool(ref sealPool, .46f, dt, clear)) terrain.SetShaderParameter("seal_pool", sealPool);
        if (UpdatePool(ref burstPool, .26f, dt, clear)) terrain.SetShaderParameter("burst_pool", burstPool);
        if (UpdatePool(ref waxPool, .21f, dt, clear)) terrain.SetShaderParameter("wax_pool", waxPool);
        if (reset || HighContrast != lastContrast)
        {
            lastContrast = HighContrast;
            terrain.SetShaderParameter("contrast", HighContrast);
            crowd.SetShaderParameter("contrast", HighContrast);
            surface.SetShaderParameter("contrast", HighContrast);
        }
        if (!reduced && dt > 0)
        {
            time += dt;
            sea.SetShaderParameter("phase", time);
        }
        float blink = reduced ? 0 : Mathf.Max(0, 1 - Mathf.Abs(time % 4.8f - 4.5f) * 7.5f);
        eyes.Scale = new(1, 1, 1 - .96f * blink);
        float night = s.Phase == Stage.Day ? 0 : 1;
        if (dusk != night) Light(reset || reduced ? night : Mathf.MoveToward(dusk, night, dt * 1.45f));
        if (reset || lastTick != s.Tick || lastReduced != reduced || lastLowFlash != LowFlash || lastRecoil != Recoil)
        {
            Upload(s, reduced);
            lastRecoil = Recoil;
            lastTick = s.Tick;
            lastReduced = reduced;
            lastLowFlash = LowFlash;
            bool warning = s.Phase == Stage.Night && s.GateDanger > 0;
            if (warning != lastWarning)
            {
                lamps.Mesh = warning ? warningLamp : calmLamp;
                terrain.SetShaderParameter("alarm", warning);
                lastWarning = warning;
            }
        }
        var travel = s.Rider - lastRider;
        if (travel.LengthSquared() > .00001f)
        {
            riderAngle = -Mathf.Atan2(travel.Y, travel.X);
            step += travel.Length() * 8;
            flight = 1;
        }
        flight = Mathf.MoveToward(flight, 0, dt * 3.5f);
        lastRider = s.Rider;
        aura.Position = At(s.Rider);
        wingKick = reduced ? 0 : Mathf.Max(0, wingKick - dt * 5);
        float pull = wingKick * wingKick * Recoil;
        float wing = reduced ? 0 : Mathf.Sin(time * 3) * .09f + flight * Mathf.Sin(step) * .49f - pull * .63f;
        leftWing.Rotation = Right * wing;
        rightWing.Rotation = Left * wing;
        mount.Position = aura.Position + Up * (.06f + (reduced ? 0 : .13f * flight + Mathf.Sin(step + time * 3) * .043f));
        locator.Position = mount.Position + Up * 2.29f;
        mount.Rotation = Up * riderAngle + Back * (pull * .18f);
        for (int i = 0; i < sites.Length; i++)
        {
            Site site = sites[i];
            bool aiming = i == aimPad;
            var kind = aiming ? previewGear : s.Buildings[i];
            if (site.Built != s.Buildings[i] || reset)
            {
                site.Built = s.Buildings[i];
                site.Rise = reset ? 0 : 1;
                site.Kick = 0;
            }
            site.Halo.Visible = s.Phase == Stage.Day && (aiming || i == hoverPad);
            site.Lift = reduced || reset ? 0 : Mathf.MoveToward(site.Lift, site.Halo.Visible ? .12f : 0, dt * 1.1f);
            site.Base.Position = At(Siege.Pads[i]) + Up * site.Lift;
            site.Base.Visible = kind != Gear.Empty || s.Phase == Stage.Day;
            site.Weapon.Visible = kind != Gear.Empty;
            site.Mechanism.Visible = mechanisms[(int)kind] != null;
            site.LeftBlade.Visible = site.RightBlade.Visible = kind == Gear.Lance;
            int rank = kind is Gear.Empty or Gear.Mill ? 0 :
                System.Numerics.BitOperations.PopCount((uint)(s.Plates >> (4 * ((int)kind - 1))) & 15u);
            var platform = kind == Gear.Empty ? vacant : platforms[rank];
            if (site.Base.Mesh != platform) site.Base.Mesh = platform;
            if (kind == Gear.Empty) continue;
            site.Weapon.Position = site.LeftBlade.Position = site.RightBlade.Position = site.Base.Position;
            if (site.Weapon.Mesh != buildings[(int)kind]) site.Weapon.Mesh = buildings[(int)kind];
            float angle = aiming ? previewAngle : s.Facing(i);
            site.Weapon.Rotation = Down * angle;
            float duration = kind switch { Gear.Lance => .33f, Gear.Flame => .23f, _ => .1f };
            site.Kick = reduced || s.Phase != Stage.Night ? 0 : Mathf.Max(0, site.Kick - dt / duration);
            site.Rise = reduced ? 0 : Mathf.Max(0, site.Rise - dt * 4.2f);
            float size = 1 - .43f * Mathf.Cos(site.Rise * Mathf.Tau) * site.Rise * site.Rise;
            site.Weapon.Scale = new(1, size, 1);
            float kick = site.Kick * site.Kick * Recoil;
            if (kind == Gear.Lance)
            {
                // Hold the crossing briefly, then spring open past the rest angle.
                float snip = Recoil * (.305f * Mathf.SmoothStep(.44f, .87f, site.Kick)
                    - .058f * Mathf.Sin(Mathf.Pi * Mathf.Min(1, site.Kick / .44f)));
                site.LeftBlade.Rotation = Down * (angle - snip);
                site.RightBlade.Rotation = Down * (angle + snip);
                site.LeftBlade.Scale = site.RightBlade.Scale = new(1, size, 1);
            }
            else
            {
                var part = site.Mechanism;
                if (part.Mesh != mechanisms[(int)kind]) part.Mesh = mechanisms[(int)kind];
                float height = kind switch { Gear.Mill => 1.34f, Gear.Flame => .8f, _ => 1.03f };
                part.Position = Up * height;
                part.Scale = One;
                part.Rotation = Zero;
                if (kind == Gear.Mill) part.Rotation = Down * time * 1.23f;
                if (kind == Gear.Repeater)
                {
                    // The hammer slides inside its sleeve. Only the moving head recoils.
                    part.Position += Left * (.49f * kick * Mathf.Cos((1 - site.Kick) * 3.9f));
                }
                if (kind == Gear.Flame)
                {
                    float flex = kick * Mathf.Cos((1 - site.Kick) * 5.5f);
                    float flicker = reduced ? 0 : .038f * Mathf.Sin(time * 7 + i * 3);
                    part.Scale = new(1 + .10f * flex, 1 - .29f * flex + flicker, 1 + .10f * flex);
                    part.Rotation = Back * (.28f * flex + flicker);
                }
            }
        }
    }

    private void Upload(Siege s, bool reduced)
    {
        if (grunts.InstanceCount < s.Count) grunts.InstanceCount = s.Count;
        if (giants.InstanceCount < s.Count) giants.InstanceCount = s.Count;
        int heavy = 0, light = 0;
        foreach (var unit in s.Horde)
        {
            var mesh = unit.Heavy ? giants : grunts;
            int index = unit.Heavy ? heavy++ : light++;
            var p = At(unit.Position);
            // The cosmetic seed stays with a unit when the horde list is compacted.
            float seed = (unit.GetHashCode() & 255) / 255f;
            float beat = reduced ? 0 : Mathf.Sin(p.X * 6 + p.Z * 4 + seed * Mathf.Tau);
            p.Y = .08f + .11f * Mathf.Clamp(-p.X - 11.4f, 0, 1) + .051f * Mathf.Abs(beat);
            float yaw = .37f * Mathf.Cos(p.X * .33f);
            var basis = new Basis(Up, yaw + .13f * beat) * new Basis(Right, beat * .17f);
            float hit = unit.HitTicks / 5f;
            if (!reduced && hit > 0)
            {
                float stagger = hit * hit * Recoil * (unit.Heavy ? .65f : 1);
                basis *= new Basis(Back, .37f * stagger);
                basis = basis.Scaled(new(1 + .14f * stagger, 1 - .27f * stagger, 1 + .13f * stagger));
            }
            if (unit.Heavy) basis = basis.Scaled(One * 1.52f);
            mesh.SetInstanceTransform(index, new Transform3D(basis, p));
            mesh.SetInstanceCustomData(index, new Color(LowFlash ? hit * .19f : hit, seed,
                unit.BurnTicks > 0 ? .88f : 0, reduced ? 0 : beat));
        }
        giants.VisibleInstanceCount = heavy;
        grunts.VisibleInstanceCount = light;
    }
}
