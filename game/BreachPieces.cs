using Defense;
using Godot;
using static Godot.Vector3;

internal static class BreachPieces
{
    private const string Ink = "172237", Gold = "+efb94f", Stock = "+fff2cb", Red = "bd4c34", Blue = "285571";

    public static ArrayMesh Eye()
    {
        var m = new BreachMesh();
        for (int i = -1; i <= 1; i += 2)
        {
            float height = i == 1 ? .7f : .83f;
            for (int j = -8; j < 8; j++)
            {
                Vector3 Arc(float x, float factor) =>
                    new(x * 1.58f * factor, 0, (1 - x*x) * height * i * factor);
                var a = Arc(j/8f, 1);
                var b = Arc((j+1)/8f, 1);
                m.Face(Zero, a, b, Ink);
                m.Face(Up * .016f, a * .83f + Up * .016f, b * .83f + Up * .016f, Stock);
                if (j % 2 == 0)
                    m.Cut(a * .96f, a * 1.18f + Back * (.28f * i), .13f, Ink);
            }
        }
        var p = Right * .16f;
        m.Disc(p + Up * .028f, .63f, Ink);
        m.Ring(.53f, .06f, .04f, Gold, 24, p);
        m.Disc(p + new Vector3(.18f,.05f,-.19f), .126f, Stock);
        return m.Bake();
    }

    public static ArrayMesh Platform(int rank, bool vacant = false)
    {
        var m = new BreachMesh();
        // Two offset impressions anchor the foot even without a shadow atlas.
        m.Disc(new(.105f,.036f,.082f), 1.095f, "1a3040", 24);
        m.Disc(new(.065f,.039f,.052f), 1.045f, "0d1826", 24);
        if (vacant)
        {
            m.Spire(Zero, .92f, .95f, .115f, Ink, 24);
            m.Spire(Up * .115f, .95f, .86f, .105f, "b9915c", 24);
            m.Disc(Up * .225f, .83f, Stock, 32);
            m.Ring(.78f, .023f, .23f, "bb9969");
            for (int i = 0; i < 2; i++)
                m.Box(Up * (.25f + i * .008f), new(.76f,.04f,.15f), Ink, i * Mathf.Pi / 2);
            return m.Bake();
        }
        m.Spire(Zero, 1.01f, .98f, .19f, Ink, 24);
        for (int i = 0; i < 16; i++)
        {
            var d = Right.Rotated(Down, Mathf.Tau * i / 16);
            m.Disc(d * .88f + Up * .20f, .16f, rank == 4 ? Gold : Stock, 8);
        }
        m.Disc(Up * .21f, .89f, Stock, 32);
        m.Disc(Up * .22f, .82f, Ink, 32);
        m.Ring(.73f, .027f, .23f, "a38a73");
        for (int i = 0; i < rank; i++)
        {
            var p = Back.Rotated(Up, (i - (rank-1)*.5f) * .38f) * .91f + Up * .25f;
            m.Disc(p, .148f, Ink, 8);
            m.Disc(p + Up * .012f, .092f, Gold, 8);
        }
        return m.Bake();
    }

    public static ArrayMesh Halo(float size)
    {
        var m = new BreachMesh();
        m.Ring(size + .055f, .15f, .29f, Ink);
        m.Ring(size, .077f, .30f, Gold);
        for (int i = 0; i < 8; i++)
        {
            var d = Right.Rotated(Down, Mathf.Tau * (i + .5f) / 8);
            m.Cut(d * size + Up * .31f, d * (size + .22f) + Up * .31f, .14f, Gold);
        }
        return m.Bake();
    }

    public static ArrayMesh Building(Gear gear)
    {
        var m = new BreachMesh();
        m.Spire(Up * .23f, .77f, .68f, .115f, "875135", 12);
        m.Spire(Up * .345f, .68f, .58f, .265f, Red, 12);
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.Pi / 4;
            m.Box(Right.Rotated(Up, angle) * .645f + Up * .495f, new(.055f,.225f,.065f), Gold, angle);
        }
        m.Spire(Up * .61f, .67f, .69f, .10f, Gold, 12);
        m.Spire(Up * .71f, .71f, .63f, .11f, Ink, 12);
        var head = Up * 1.03f;
        switch (gear)
        {
            case Gear.Mill:
                m.Spire(Up * .82f, .51f, .42f, .43f, Stock);
                m.Spire(Up * 1.24f, .58f, .57f, .09f, Ink);
                break;
            case Gear.Repeater:
                m.Box(head - Right * .19f, new(1.13f,.52f,.89f), Blue);
                m.Box(head + new Vector3(.35f,.05f,0), new(.38f,.36f,.45f), Ink);
                m.Box(head + new Vector3(-.15f,.32f,0), new(.84f,.17f,.82f), Stock);
                m.Box(head + new Vector3(-.15f,.42f,0), new(.57f,.04f,.13f), Ink);
                m.Box(head + new Vector3(.08f,.42f,0), new(.13f,.04f,.57f), Ink);
                break;
            case Gear.Lance:
                m.Spire(head + Up * .10f, .22f, .21f, .1f, Gold, 12);
                m.Disc(head + Up * .21f, .115f, Red, 12);
                break;
            case Gear.Flame:
                m.Cut(head, head + Right * 1.45f, .98f, Red);
                m.Cut(head + Up * .02f, head + Right * 1.21f + Up * .02f, .47f, Gold);
                break;
        }
        return m.Bake();
    }

    public static ArrayMesh Striker()
    {
        var m = new BreachMesh();
        m.Box(new(.52f,.05f,0), new(1.39f,.22f,.26f), Gold);
        m.Box(Right * 1.12f, new(.41f,.58f,.84f), Ink);
        m.Box(Right * 1.26f, new(.22f,.65f,.9f), Red);
        m.Box(new(1.26f,.34f,0), new(.14f,.05f,.72f), Gold);
        for (int i = 0; i < 3; i++)
            m.Box(new(.58f + .14f * i,.17f,0), new(.062f,.045f,.28f), Ink);
        return m.Bake();
    }

    public static ArrayMesh Candles()
    {
        var m = new BreachMesh();
        for (int i = -1; i <= 1; i++)
        {
            var p = new Vector3(i == 0 ? .17f : -.27f, 0, i * .39f);
            float h = i == 0 ? .63f : .93f;
            m.Spire(p, .24f, .22f, h, Red);
            m.Spire(p + Up * (h-.1f), .25f, .24f, .14f, Stock);
            m.Spire(p + Up * (h+.04f), .15f, .18f, .16f, Gold);
            m.Spire(p + Up * (h+.2f), .18f, 0, .43f, "+ef8933");
            m.Disc(p + Up * (h+.54f), .073f, Stock, 6);
        }
        return m.Bake();
    }

    public static ArrayMesh Blade(int sign)
    {
        var m = new BreachMesh();
        var grip = new Vector3(-.57f, 1.03f + .013f * sign, .39f * sign);
        m.Disc(grip, .425f, Ink);
        m.Ring(.37f, .149f, .02f, Gold, 24, grip);
        var a = Up * (1.10f + sign * .018f);
        var tip = a + new Vector3(1.82f,0,-.37f * sign);
        m.Cut(grip + Up * .04f, a, .21f, Gold, .23f);
        var spine = a + Up * .065f;
        m.Cut(a - Up * .01f, tip, .49f, Ink);
        m.Face(a + Back * .18f, spine, tip, "+ffefc4");
        m.Face(spine, a - Back * .18f, tip, "+98b2ba");
        m.Cut(spine + Up * .004f, tip + Up * .003f, .055f, Blue);
        return m.Bake();
    }

    public static ArrayMesh Sails()
    {
        var m = new BreachMesh();
        for (int i = 0; i < 8; i++)
        {
            var d = Right.Rotated(Down, Mathf.Tau * i / 8);
            var side = d.Cross(Up);
            var a = d * .95f;
            var b = d * .68f + side * .42f + Up * .14f;
            m.Face(Zero, a, b, i % 2 == 0 ? Stock : Red);
            m.Face(Zero, b, d * .36f + side * .37f, i % 2 == 0 ? Gold : Blue);
        }
        m.Spire(Zero, .24f, .2f, .18f, Ink, 12);
        m.Disc(Up * .19f, .15f, Gold, 10);
        return m.Bake();
    }

    public static ArrayMesh Mount()
    {
        // A folded cobalt bird carries the printer.
        var m = new BreachMesh();
        m.Spire(Up * .14f, .32f, .42f, .47f, Ink, 6);
        var neck = new Vector3(.46f,.45f,0);
        m.Box(neck, new(.32f,.74f,.32f), Blue, 0, -.27f);
        m.Box(neck + Up * .41f, new(.47f,.33f,.39f), Ink);
        m.Cut(neck + Up * .51f, neck + new Vector3(.69f,.42f,0), .39f, Gold);
        m.Disc(neck + Up * .59f, .09f, Stock, 8);
        foreach (int side in new[] { -1,1 })
            m.Cut(new(-.48f,.3f,.18f * side), new(-1.06f,.49f,side * .25f), .21f, Ink);
        m.Spire(Up * .53f, .31f, .20f, .5f, Red);
        m.Spire(Up, .23f, .20f, .29f, Ink);
        m.Spire(Up * 1.25f, .43f, .26f, .12f, Gold, 12);
        m.Spire(Up * 1.37f, .24f, .13f, .2f, Stock);
        m.Cut(Up * 1.48f, new(-.9f,1.6f,-.14f), .23f, Red);
        return m.Bake();
    }

    public static ArrayMesh Wing(int side)
    {
        var m = new BreachMesh();
        var leading = new Vector3(.31f,0,0);
        var tip = new Vector3(-.92f,.31f, .72f * side);
        var rear = new Vector3(-.47f, -.145f, 0);
        var ridge = new Vector3(-.25f, .21f, .29f * side);
        m.Face(leading, tip, ridge, "+48779a");
        m.Face(leading, rear, ridge, Blue);
        m.Face(ridge, rear, tip, Ink);
        m.Cut(leading + Up * .014f, tip + Up * .014f, .12f, Stock);
        m.Cut(ridge + Up * .012f, tip + Up * .012f, .073f, Gold);
        return m.Bake();
    }

    public static ArrayMesh Lamps(bool warning)
    {
        var m = new BreachMesh();
        foreach (int side in new[] { -1, 1 })
        {
            var bulb = BreachLandscape.Beacon(side) + Up * .81f;
            m.Spire(bulb, .215f, .275f, .32f, warning ? "+fc5535" : "+ffc35a", 8);
            m.Spire(bulb + Up * .32f, .275f, .225f, .32f, warning ? "+dc3126" : "+ffe387", 8);
            m.Box(bulb + Up * .3f + Back * .246f, new(.082f,.38f,.042f), Stock);
        }
        return m.Bake();
    }

    public static ArrayMesh Orc(bool heavy)
    {
        var m = new BreachMesh();
        m.Spire(Up * .018f, .18f, .206f, .21f, Ink, 7);
        m.Spire(Up * .22f, .21f, .165f, .15f, Ink, 8);
        m.Cut(Up * .22f, new(-.38f,.28f,0), .25f, Ink);
        foreach (int sign in new[] { -1,1 })
        {
            m.Spire(new(-.085f,.31f,sign * .117f), .091f, 0, .25f, heavy ? Gold : Ink, 4);
            m.Disc(new(.059f,.377f,sign * .077f), .065f, Stock, 7);
            m.Cut(new(.084f,.14f,sign * .112f), new(.19f,.05f,sign * .18f), .1f, Ink);
        }
        if (heavy)
        {
            m.Spire(Up * .18f, .25f, .235f, .075f, Red, 8);
            m.Box(new(-.097f,.39f,0), new(.10f,.076f,.43f), Red);
            m.Spire(new(-.101f,.41f,0), .082f, 0, .20f, Gold, 4);
        }
        return m.Bake();
    }
}
