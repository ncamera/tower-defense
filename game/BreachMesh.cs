using Godot;
using System.Collections.Generic;
using static Godot.Vector3;

// Bake the small solids into one flat-shaded surface per independently moving part.
internal sealed class BreachMesh
{
    private readonly List<Vector3> vertices = [];
    private readonly List<Vector3> normals = [];
    private readonly List<Color> colors = [];
    private readonly Dictionary<string, Color> palette = [];

    // A leading + marks reserved stock or a bright pigment that stays readable at dusk.
    private Color Pigment(string hex)
    {
        if (palette.TryGetValue(hex, out Color color)) return color;
        bool lit = hex[0] == '+';
        color = new Color(lit ? hex[1..] : hex).SrgbToLinear();
        color.A = lit ? 1 : 0;
        return palette[hex] = color;
    }

    public void Face(Vector3 a, Vector3 b, Vector3 c, string hex)
    {
        var normal = (c - a).Cross(b - a).Normalized();
        var tint = Pigment(hex);
        vertices.Add(a); vertices.Add(b); vertices.Add(c);
        for (int i = 0; i < 3; i++)
        {
            normals.Add(normal);
            colors.Add(tint);
        }
    }

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, string hex)
    {
        Face(a, b, c, hex);
        Face(a, c, d, hex);
    }

    public void Box(Vector3 center, Vector3 size, string hex, float yaw = 0, float tilt = 0)
    {
        var rotation = new Basis(Up, yaw) * new Basis(Back, tilt);
        var u = rotation.X * (size.X / 2);
        var v = rotation.Y * (size.Y / 2);
        var w = rotation.Z * (size.Z / 2);
        void Side(Vector3 p, Vector3 x, Vector3 z) =>
            Quad(p - x - z, p + x - z, p + x + z, p - x + z, hex);
        Side(center + v, u, w); Side(center - v, w, u);
        Side(center + u, w, v); Side(center - u, v, w);
        Side(center + w, v, u); Side(center - w, u, v);
    }

    public void Spire(Vector3 foot, float radius, float topRadius, float height, string hex,
        int sides = 8, float yaw = 0)
    {
        var top = foot + Up * height;
        var start = Right.Rotated(Down, yaw);
        var a = start;
        for (int i = 1; i <= sides; i++)
        {
            var b = i == sides ? start : Right.Rotated(Down, yaw + Mathf.Tau * i / sides);
            var p = foot + a * radius;
            var q = foot + b * radius;
            var r = top + b * topRadius;
            Face(p, q, r, hex);
            if (topRadius > 0)
            {
                Face(p, r, top + a * topRadius, hex);
                Face(top, top + a * topRadius, r, hex);
            }
            Face(foot, q, p, hex);
            a = b;
        }
    }

    // A single tapered gouge, or a chisel mark with two different end widths.
    public void Cut(Vector3 start, Vector3 end, float width, string hex, float tip = 0)
    {
        Vector3 side = (end - start).Cross(Up).Normalized() * .5f;
        if (tip == 0) Face(start - side * width, end, start + side * width, hex);
        else Quad(start - side * width, end - side * tip, end + side * tip, start + side * width, hex);
    }

    public void Disc(Vector3 p, float radius, string hex, int sides = 24)
    {
        var a = Right * radius;
        for (int i = 1; i <= sides; i++)
        {
            var b = Right.Rotated(Down, Mathf.Tau * i / sides) * radius;
            Face(p, p + a, p + b, hex);
            a = b;
        }
    }

    public void Ring(float radius, float thickness, float y, string hex, int sides = 32, Vector3 center = default)
    {
        var a = Right;
        for (int i = 1; i <= sides; i++)
        {
            var b = Right.Rotated(Down, Mathf.Tau * i / sides);
            var p = center + Up * y;
            Quad(p + a * (radius - thickness), p + a * radius, p + b * radius,
                p + b * (radius - thickness), hex);
            a = b;
        }
    }

    public ArrayMesh Bake()
    {
        using var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        data[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        data[(int)Mesh.ArrayType.Color] = colors.ToArray();
        var result = new ArrayMesh();
        result.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data);
        return result;
    }
}
