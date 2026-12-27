using System;
using System.Collections.Generic;
using System.Linq;
using Defense;
using Godot;
using static Godot.Vector3;

internal sealed class Island
{
    private readonly Random random = new(53);
    private readonly Mesh box = new BoxMesh();
    private readonly Mesh ring = new CylinderMesh { RadialSegments = 12, Rings = 0 };
    private readonly Mesh pine = new CylinderMesh { RadialSegments = 7, Rings = 0, TopRadius = 0 };
    private readonly Mesh stone = new CylinderMesh { RadialSegments = 6, Rings = 0, TopRadius = .33f };
    private readonly List<(Mesh Mesh, Transform3D Pose, Color Color)> pieces = [];

    public static Vector3 At(System.Numerics.Vector2 point) => new(point.X, 0, point.Y);

    private void Place(Mesh mesh, Vector3 pos, Vector3 size, string color, float yaw = 0)
    {
        // Godot's default cylinders are two units high.
        if (mesh is CylinderMesh) size.Y *= .5f;
        var basis = new Basis(Up, yaw) * Basis.FromScale(size);
        pieces.Add((mesh, new Transform3D(basis, pos), new Color(color).SrgbToLinear()));
    }

    private void Flush(Node parent)
    {
        foreach (var batch in pieces.GroupBy(p => p.Mesh))
        {
            var mesh = new MultiMesh {
                Mesh = batch.Key, TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseColors = true, InstanceCount = batch.Count()
            };
            int i = 0;
            foreach (var part in batch)
            {
                mesh.SetInstanceTransform(i, part.Pose);
                mesh.SetInstanceColor(i++, part.Color);
            }
            parent.AddChild(new MultiMeshInstance3D {
                Multimesh = mesh, MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true }
            });
        }
        pieces.Clear();
    }

    public void Create(Node parent)
    {
        parent.AddChild(new WorldEnvironment {
            Environment = new Godot.Environment {
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color("bcd8ff"), AmbientLightEnergy = .64f,
                SsaoEnabled = true, SsaoRadius = .85f, SsaoIntensity = 2f
            }
        });
        parent.AddChild(new DirectionalLight3D {
            RotationDegrees = new(-43, -130, 0), LightColor = new Color("fff0c8"),
            LightEnergy = .96f, ShadowEnabled = true, DirectionalShadowMaxDistance = 50
        });
        parent.AddChild(new MeshInstance3D {
            Position = Down * 1.05f, Mesh = new PlaneMesh { Size = new(64, 64) },
            MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://Sea.gdshader") }
        });

        for (int x = -12; x < 12; x++)
        for (int z = -6; z < 6; z++)
        {
            Vector3 p = new(x + .5f, 0, z + .5f);
            float edge = Math.Max(Math.Abs(p.X) - 8, 0) + Math.Abs(p.Z);
            if (edge > 7 + random.NextSingle() || Math.Abs(p.Z) > 5 && random.NextSingle() < .35f)
                continue;

            Place(box, p + Down * (.985f + ((x & 1) + (z & 1) * 2) * .003f), new(1.18f, .135f, 1.18f), "91eee5");
            Place(box, p + Down * .62f, new(1, .96f, 1), Pick("5b5269", "655b71", "665e6c"));
            Place(box, p + Down * .145f, new(1, .28f, 1), Pick("69ae68", "74b866", "70ad63"));
            if (Battle.Pads.Any(pad => At(pad).DistanceTo(p) < 1.4f) || NearRoad(p)) continue;

            float chance = random.NextSingle();
            if (chance < .47f && (Math.Abs(p.Z) > 3 || Math.Abs(p.X) > 9))
            {
                float h = .88f + random.NextSingle() * 1.26f;
                if (p.Z > 0) h *= .78f;
                Place(box, p + Up * (.16f * h), new(.13f, h * .32f, .13f), "74453b");
                for (int i = 0; i < 3; i++)
                    Place(pine, p + Up * h * (.38f + .19f * i), new Vector3(.65f - i * .11f, .57f, .65f - i * .11f) * h,
                        i == 0 ? "145451" : i == 1 ? "167364" : "31946a", i);
            }
            else if (chance < .2f)
                Place(stone, p, new(.9f, .75f, .7f), "7b8782", x);
            else
                for (int i = 0; i < 3; i++)
                    Place(box, p + new Vector3(random.NextSingle() * .5f, .05f, random.NextSingle() * .5f),
                        new(.085f, .13f, .085f), Pick("ffcf48", "ffffdd", "549956"), i);
        }
        Road();
        Beacon(At(Battle.Path[0]), "ff3451");
        Beacon(At(Battle.Path[^1]), "33efff");
        foreach (var pad in Battle.Pads)
        {
            var p = At(pad);
            Place(ring, p + Up * .08f, new(1.58f, .16f, 1.58f), "253444");
            Place(ring, p + Up * .17f, new(1.47f, .07f, 1.47f), "ffca4b");
            Place(ring, p + Up * .23f, new(1.33f, .065f, 1.33f), "34546a");
            for (int i = 0; i < 2; i++)
                Place(box, p + Up * .27f, new(.72f, .05f + .003f * i, .155f), "ffea9f", Mathf.Pi * i / 2);
        }
        Flush(parent);
    }

    private string Pick(params string[] colors) => colors[random.Next(colors.Length)];

    private static bool NearRoad(Vector3 p)
    {
        for (int i = 1; i < Battle.Path.Length; i++)
            if (Geometry3D.GetClosestPointToSegment(p, At(Battle.Path[i-1]), At(Battle.Path[i])).DistanceTo(p) < 1.24f)
                return true;
        return false;
    }

    private void Road()
    {
        for (int i = 1; i < Battle.Path.Length; i++)
        {
            var a = At(Battle.Path[i - 1]);
            var d = At(Battle.Path[i]) - a;
            float yaw = Mathf.Atan2(-d.Z, d.X);
            int n = (int)d.Length();
            Place(box, a + d / 2, new(n + 1.3f, .07f, 1.32f), "aa774c", yaw);
            for (int j = 0; j < n + (i == Battle.Path.Length - 1 ? 1 : 0); j++)
            {
                var p = a + j * d.Normalized();
                Place(box, p + Up * .05f, new(.992f, .06f, 1.05f), Pick("ffda9b", "f5c786", "fad397"), yaw);
                if (j != n / 2) continue;
                foreach (int sign in new[] { -1, 1 })
                    Place(box, p + Up * .09f + d.Normalized().Cross(Up) * (.105f * sign),
                        new(.37f, .012f, .105f), "a96c3f", yaw + sign * .75f);
            }
        }
    }

    private void Beacon(Vector3 p, string accent)
    {
        Place(stone, p + Up * .25f, new(2, .5f, 2), "414358");
        Place(ring, p + Up * .51f, new(1.36f, .11f, 1.36f), accent);
        for (int i = 0; i < 4; i++)
        {
            var offset = new Vector3(.54f, 0, .54f).Rotated(Up, i * Mathf.Pi / 2);
            Place(stone, p + offset + Up * .87f, new(.53f, 1.3f, .53f), "253444");
            Place(ring, p + offset + Up * 1.55f, new(.35f, .12f, .35f), accent);
        }
        Place(pine, p + Up * 1.75f, new(1.15f, 1.7f, 1.15f), accent);
    }

    public Node3D Tower(Vector3 p)
    {
        var tower = new Node3D { Position = p, Visible = false };
        Place(stone, Up * .72f, new(1.36f, .96f, 1.36f), "24465d");
        Place(ring, Up * .55f, new(1.3f, .12f, 1.3f), "34dfef");
        Place(ring, Up * 1.22f, new(1.18f, .22f, 1.18f), "ffd464");
        Place(stone, Up * 1.44f, new(1.02f, .3f, 1.02f), "26314b");
        Place(pine, Up * 1.9f, new(.69f, .8f, .69f), "52ffff");
        Flush(tower);
        return tower;
    }
}
