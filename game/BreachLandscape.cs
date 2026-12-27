using System;
using Defense;
using Godot;
using static Godot.Vector3;

internal sealed class BreachLandscape
{
    private readonly BreachMesh m = new();
    private readonly Random random = new(404);
    private float R(float low, float high) => Mathf.Lerp(low, high, random.NextSingle());
    private const string Ink = "17263d", Blue = "365c79", Stock = "f0e0b8", Red = "b84b34";
    public static readonly Vector3 Sun = new(-13.75f, .10f, Siege.Center(-13));

    public ArrayMesh Bake()
    {
        Sheet();
        Road();
        Margins();
        Eclipse();
        Quills();
        WatchLine();
        return m.Bake();
    }

    private void Sheet()
    {
        // A shallow pile of prints with visibly torn, misregistered edges.
        m.Box(new(0, -.34f, 0), new(30.25f, .56f, 16.18f), Ink);
        m.Box(new(-.05f, -.22f, 0), new(30.38f, .16f, 16.27f), Red);
        m.Box(new(0, -.085f, 0), new(29.8f, .17f, 15.94f), Ink);
        foreach (int side in new[] { -1, 1 })
        {
            var edge = Right * (14.85f * side);
            for (float z = -8.06f; z <= 8; z += .14f)
            {
                var a = edge + Back * z;
                var b = a + Back * .145f;
                m.Quad(a, b, b + Right * (R(.15f,.34f) * side), a + Right * (R(.14f,.29f) * side), Stock);
            }
            for (float x = -15.1f; x <= 15; x += .17f)
            {
                var a = new Vector3(x, .004f, side * 7.84f);
                var b = a + Right * .17f;
                m.Quad(a, b, b + Back * (R(.19f,.32f) * side), a + Back * (R(.18f,.34f) * side), Stock);
            }
        }
        for (int i = 0; i < 320; i++)
        {
            var p = new Vector3(R(-14.6f,14.2f), .008f, R(-7.8f,7.8f));
            m.Cut(p, p + new Vector3(R(.2f,.58f), 0, R(-.36f,-.1f)), R(.02f,.074f),
                i % 5 == 0 ? "253e51" : "243449");
        }
    }

    private void Road()
    {
        // Cobalt curls follow the bounding curves of the actual collision lane.
        static Vector3 Edge(float x, float offset, float y) => new(x, y, Siege.Center(x) + offset);
        for (int i = 0; i < 128; i++)
        {
            float x = -13.5f + .20f * i, end = x + .20f;
            float w = Siege.Width(x), next = Siege.Width(end);
            m.Quad(Edge(x, -w, .04f), Edge(end, -next, .04f), Edge(end, next, .04f), Edge(x, w, .04f), "efe0c4");
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 Stripe(float distance, float offset, float y) =>
                    Edge(distance, side * (Siege.Width(distance) + offset), y);
                void Band(float inside, float outside, float h, string color) =>
                    m.Quad(Stripe(x, inside, h), Stripe(end, inside, h),
                        Stripe(end, outside, h), Stripe(x, outside, h), color);
                Band(-.05f, 2.1f, .012f, "294558");
                Band(.26f, .82f, .018f, Blue);
                // Several folded edges support the pale lane. The dark outer lip
                // separates the road from the adjacent banks at every quality.
                Band(.13f, .36f, .024f, Ink);
                m.Quad(Stripe(x, .12f, .115f), Stripe(end, .12f, .115f),
                    Stripe(end, .33f, .032f), Stripe(x, .33f, .032f), "815c3e");
                m.Quad(Stripe(x, 0, .041f), Stripe(end, 0, .041f),
                    Stripe(end, .12f, .115f), Stripe(x, .12f, .115f), "cd9960");
                m.Cut(Stripe(x, 1.16f, .022f), Stripe(x + .64f, R(1.22f,1.82f), .022f), R(.03f,.105f), "446478");
                if (i % 4 == 0)
                    m.Cut(Stripe(x, .48f, .026f), Stripe(x + .21f, .67f, .026f), .07f, "8ea3a1");
                if (i % 4 == 0)
                    m.Cut(Stripe(x, -.24f, .044f), Stripe(x + .55f, -.15f, .044f), .055f, "d6b792");
            }
            for (int k = 0; k < 3; k++)
            {
                var a = Edge(x, R(-w,w) * .87f, .046f);
                m.Cut(a, a + new Vector3(R(.09f,.38f), 0, R(-.12f,.1f)), R(.025f,.07f),
                    k == 0 ? "e7d4b8" : "ecdbc2");
            }
        }
        for (int x = -10; x <= 10; x += 4)
        {
            var p = Edge(x, 0, .053f);
            foreach (int side in new[] { -1, 1 })
            {
                m.Cut(p + Right * .25f, p + new Vector3(-.22f, 0, .32f * side), .13f, "bf8e62");
                m.Cut(p, p + new Vector3(-.38f, 0, .25f * side), .065f, "bf8e62");
            }
        }
    }

    private void Margins()
    {
        foreach (int side in new[] { -1, 1 })
        {
            // Independent, hand-set stems. Work from the outer border inward.
            for (float x = -11.5f; x < 11.8f; x += R(1.39f,2.04f))
            {
                float depth = R(1.35f,3.2f);
                var foot = new Vector3(x, .069f, side * R(7.25f,7.77f));
                var end = foot + new Vector3(R(-1.08f,.84f), R(.15f,.48f), -side * depth);
                foreach (var pad in Siege.Pads)
                {
                    if (Mathf.Abs(end.X - pad.X) > 1.65f) continue;
                    end.Z = side * Mathf.Max(end.Z * side, pad.Y * side + 1.5f);
                }
                if (side * (foot.Z - end.Z) < .55f) continue;
                Fern(foot, end, R(0,1) < .11f);
            }
            // Flower heads double as watchful eyes in the margins.
            foreach (float x in new[] { -10.92f, -2.55f, 10.98f })
            {
                float z = Mathf.Max(4.14f, Siege.Center(x) * side + Siege.Width(x) + 1.74f);
                var p = new Vector3(x + R(-.18f,.18f), .48f, side * (z + R(0,.56f)));
                Fern(new(p.X + .73f, .14f, side * 7.43f), p, false);
                Rosette(p, R(.45f,.61f));
            }
            for (int i = 0; i < 24; i++)
            {
                var p = new Vector3(R(-11.32f,11.63f), .11f, side * R(3.2f,7.48f));
                if ((p.Z - Siege.Center(p.X)) * side < Siege.Width(p.X) + 1.18f) continue;
                float length = R(.045f,.16f);
                m.Cut(p, p + Back * length * 1.7f, length, Stock);
                m.Cut(p, p - Back * length * 1.7f, length, Stock);
                m.Cut(p, p + Right * length, length, Stock);
                m.Cut(p, p - Right * length, length, Stock);
            }
        }
    }

    private void Fern(Vector3 foot, Vector3 end, bool hot)
    {
        Vector3 axis = end - foot, across = axis.Cross(Up).Normalized();
        m.Cut(foot, end, .079f, hot ? "a68159" : "60838b", .02f);
        for (int i = 0; i < 7; i++)
        {
            var p = foot + axis * (.02f + i * .121f);
            float sign = i % 2 == 0 ? -1 : 1;
            var tip = p + axis * .24f + across * (sign * R(.38f,.76f) * (1 - i * .061f));
            var joint = p.Lerp(tip, .49f) + Up * .20f;
            var half = (tip - p).Cross(Up).Normalized() * .197f;
            m.Quad(p, joint + half, tip, joint, hot ? Red : Blue);
            m.Quad(p, joint - half, tip, joint, hot ? "83544a" : "497585");
            m.Cut(joint + Up * .01f, tip + Up * .01f, .025f, hot ? "ae7651" : Ink);
        }
    }

    private void Rosette(Vector3 p, float r)
    {
        m.Disc(p, r * .73f, Ink);
        for (int j = 0; j < 12; j++)
        {
            var v = Right.Rotated(Down, Mathf.Tau * j / 12);
            var across = v.Cross(Up);
            var a = p + Up * .035f + v * (.23f * r);
            var b = p + Up * R(.13f,.31f) + v * (R(.84f,1.15f) * r);
            var ridge = p + v * (.64f * r) + Up * .2f;
            m.Quad(a, ridge + across * (.155f*r), b, ridge, j % 3 == 0 ? "c57848" : Red);
            m.Quad(a, ridge - across * (.155f*r), b, ridge, "874034");
            m.Cut(ridge + Up * .006f, b + Up * .006f, .04f, Stock);
        }
        m.Spire(p + Up * .04f, .38f * r, .32f * r, .15f, Ink, 12);
        m.Disc(p + Up * .20f, .21f * r, Stock, 12);
        m.Disc(p + Up * .22f + Right * .035f, .118f * r, Ink, 10);
    }

    private void Eclipse()
    {
        var p = Sun;
        m.Disc(p, 2.1f, Ink, 60);
        m.Disc(p + Up * .012f, 1.95f, Red, 60);
        m.Ring(1.81f, .055f, .023f, Stock, 60, p);
        for (int i = 0; i < 64; i++)
        {
            var d = Right.Rotated(Down, Mathf.Tau * i / 64);
            float r = i % 2 == 0 ? R(2.55f,3.64f) : R(2.23f,2.57f);
            var a = p + d * 1.98f;
            var b = p + d * r;
            if (b.X > -11.65f) b = a.Lerp(b, .24f);
            if (b.X < -15.95f) continue;
            m.Cut(a, b, i % 2 == 0 ? .21f : .088f, i % 2 == 0 ? Red : Stock);
            m.Cut(p + d * 1.69f + Up * .029f, p + d * R(1.07f,1.51f) + Up * .029f, .057f, Ink);
        }
        // Carved fans bleed right to the left page edge.
        foreach (int side in new[] { -1, 1 })
        for (int j = 0; j < 7; j++)
        {
            var root = p + new Vector3(-.43f + j * .155f, -.036f, side * 1.89f);
            var tip = new Vector3(-14.74f + j * .46f, .075f, side * R(4.9f,6.4f));
            m.Cut(tip, root, .22f, j % 3 == 0 ? Red : Blue, .059f);
            m.Cut(tip + Up * .01f, root + Up * .01f, .026f, Stock);
        }
    }

    public static Vector3 Beacon(int side)
    {
        const float x = Siege.DangerLine;
        return new(x, .042f, Siege.Center(x) + side * (Siege.Width(x) + .49f));
    }

    private void WatchLine()
    {
        // Paired brass watch lamps mark the actual damage forecast threshold.
        foreach (int side in new[] { -1, 1 })
        {
            var foot = Beacon(side);
            m.Spire(foot, .31f, .24f, .18f, Ink, 6);
            m.Spire(foot + Up * .18f, .20f, .09f, .17f, "bc8952", 6);
            m.Spire(foot + Up * .35f, .09f, .085f, .41f, Ink, 6);
            m.Spire(foot + Up * .69f, .25f, .29f, .12f, "d7a155", 6);
            m.Spire(foot + Up * 1.45f, .33f, .065f, .16f, Ink, 6);
            m.Spire(foot + Up * 1.61f, .071f, 0, .15f, "d7a155", 6);
            for (int j = 0; j < 4; j++)
            {
                var offset = Right.Rotated(Down, Mathf.Pi * .5f * j + .78f) * .285f;
                m.Box(foot + Up * 1.12f + offset, new(.044f,.65f,.044f), Ink);
            }
        }
        var a = Beacon(-1) + Back * .54f + Up * .023f;
        var b = Beacon(1) - Back * .54f + Up * .023f;
        for (int i = 0; i < 12; i++)
            m.Cut(a.Lerp(b, i / 12f), a.Lerp(b, (i + .47f) / 12f), .043f, "b99668", .043f);
    }

    private void Quills()
    {
        var p = new Vector3(12.43f, .10f, Siege.Center(12));
        foreach (int side in new[] { -1, 1 })
        {
            var foot = p + Right * .04f;
            var tip = new Vector3(14.09f, 1.32f, side * 6.55f);
            Vector3 axis = tip - foot, n = axis.Cross(Up).Normalized();
            m.Cut(foot, tip, .22f, "d1a053");
            for (int i = 0; i < 17; i++)
            {
                float t = .15f + .043f * i;
                var a = foot + axis * t;
                var b = a + axis * .046f;
                foreach (int sign in new[] { -1, 1 })
                {
                    float width = Mathf.Sin(Mathf.Pi * (t - .11f) / .84f) * R(.84f,1.18f);
                    var offset = n * (width * sign) + axis * .102f - Up * .16f;
                    var outer = a + offset;
                    var end = b + offset * (i is 5 or 12 ? .42f : 1);
                    m.Quad(a, b, end, outer, (side == sign) ? Stock : "cc9e66");
                    m.Cut(a + Up * .018f, outer + Up * .018f, .051f, Ink);
                }
            }
            m.Cut(foot + Up * .04f, tip + Up * .04f, .13f, Ink);
            m.Cut(foot + Up * .052f, tip + Up * .052f, .045f, Stock);
            for (int i = 0; i < 10; i++)
            {
                var a = p + Back * (side * (.5f + i * .25f)) + Left * .42f;
                m.Cut(a, a + Right * .37f, .12f, Red, .12f);
            }
        }
        // A faceted inkwell holds the last word.
        m.Spire(p, 1.18f, 1.03f, .44f, Ink, 8, .39f);
        m.Spire(p + Up * .44f, 1.03f, .83f, .56f, Blue, 8, .39f);
        m.Spire(p + Up, .86f, .85f, .16f, "e3ad56", 8, .39f);
        m.Spire(p + Up * 1.16f, .79f, .74f, .18f, Ink, 8, .39f);
        m.Disc(p + Up * 1.36f, .57f, Red);
        m.Ring(.49f, .04f, 1.37f, Stock, 32, p);
        m.Cut(p + Up * 1.39f + Right * .19f, p + Up * 1.39f + Left * .41f, .47f, Stock);
        m.Disc(p + Up * 1.4f, .093f, Ink, 12);
    }
}
