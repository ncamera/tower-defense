using Godot;
using static Godot.Vector3;

public partial class BreachWorld
{
    private const int Residents = 11, Choir = 13;
    private MultiMesh moths = null!;
    private readonly ShaderMaterial wings = new();

    // Both wings of a paper moth are hinged at its spine by a vertex shader.
    // One draw for the orchard, including the visitors called by the bell.
    private void CreateMoths()
    {
        var m = new BreachMesh();
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 tip = new(s, .58f, 0), elbow = new(.78f * s, -.09f, 0);
            Vector3 root = new(0, .22f, 0), body = new(0, -.16f, 0);
            m.Face(root, tip, elbow, "ffe8a1");
            m.Face(elbow, body, root, "f59f42");
            m.Face(root, new(.7f * s, .39f, .02f), new(.49f * s, .13f, .02f), "9a432f");
            m.Face(elbow, new(.43f * s, -.59f, 0), body, "ffcb70");
            m.Face(body, new(.48f * s, -.49f, 0), new(.2f * s, -.96f, 0), "ffecae");
        }
        m.Face(new(-.09f, .27f, .03f), new(.09f, .27f, .03f), new(0,-.5f,.03f), "602e29");
        wings.Shader = GD.Load<Shader>("res://Moth.gdshader");
        moths = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true,
            Mesh = m.Bake(), InstanceCount = Residents + Choir,
            CustomAabb = new Aabb(new(-19,-7,-19), new(38,14,38))
        };
        for (int i = 0; i < moths.InstanceCount; i++)
            moths.SetInstanceCustomData(i, new Color(i * .618f % 1, i < Residents ? 0 : 1, 0, 1));
        AddChild(new MultiMeshInstance3D
        {
            Multimesh = moths, MaterialOverride = wings,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    private void MoveMoths(bool reduced)
    {
        bool calling = Chime > 0;
        moths.VisibleInstanceCount = calling ? Residents + Choir : Residents;
        wings.SetShaderParameter("phase", reduced ? 0 : time);
        wings.SetShaderParameter("brightness", Brightness);
        float elapsed = (1 - Chime) * 3.4f;
        for (int i = 0; i < moths.VisibleInstanceCount; i++)
        {
            float seed = i * 2.39996f;
            float x, y, depth, angle, size;
            if (i < Residents)
            {
                // Perch near the hanging flowers or circle the cathedral windows.
                bool far = i < 5;
                float drift = reduced ? seed : seed + time * (.72f + .11f * (i % 4));
                x = (far ? 225 : i % 2 == 0 ? 152 : 1110) + (far ? 146 : 106) * Mathf.Cos(drift * .65f);
                y = (far ? 135 : 580) + 33 * Mathf.Sin(drift) + 9 * Mathf.Sin(3 * drift);
                angle = .45f * Mathf.Sin(drift * .65f);
                size = (far ? 4 : 6) + i % 3;
                depth = far ? -3 : 1;
                if (HighContrast || reduced) size = 0;
            }
            else
            {
                // An ascending spiral turns into a constellation in quiet mode.
                float t = reduced ? .47f : Mathf.Clamp((elapsed - (i - Residents) * .044f) / 2.65f, 0, 1);
                float reach = 43 + 125 * t;
                angle = seed + t * 5;
                x = 1022 + reach * Mathf.Sin(angle) - t * 119;
                y = 151 + reach * .41f * Mathf.Cos(angle) - t * 131;
                depth = -2;
                size = (i % 4 == 0 ? 15 : 8) * Mathf.Sin(Mathf.Pi * t);
                angle = .65f * Mathf.Cos(angle);
            }
            // Place the insect on a plane parallel to the painting, behind the deck.
            var position = new Vector3((x - 640) / 40, depth, (y - 360) / 33.282f + depth * (2f / 3));
            var pose = new Basis(Right, -.982794f) * new Basis(Back, angle);
            moths.SetInstanceTransform(i, new Transform3D(pose.Scaled(One * Mathf.Max(.001f, size) / 40), position));
        }
    }
}
