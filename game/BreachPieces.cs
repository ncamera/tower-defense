using Defense;
using Godot;
using static Godot.Vector3;

internal static class BreachPieces
{
    private const string Ink = "112529", Gold = "+eeb256", Stock = "+fff2cb", Red = "ba4327", Blue = "27605d";

    public static ArrayMesh Eyes()
    {
        var m = new BreachMesh();
        foreach (int side in new[] { -1,1 })
        {
            var p = new Vector3(side*.56f,.035f,.015f);
            m.Face(p+new Vector3(side*.47f,0,-.3f),p+Back*.24f,p-Right*(side*.36f),"+ffb536");
            m.Disc(p+Up*.012f,.093f,Ink,10);
        }
        return m.Bake();
    }

    public static ArrayMesh Platform(int rank, bool vacant = false)
    {
        var m = new BreachMesh();
        m.Spire(Zero, .96f, .91f, .13f, "171c2a", 16);
        m.Spire(Up*.13f,.935f,.89f,.05f,"b97648",16);
        m.Disc(Up*.185f,.86f,"15253a",32);
        m.Ring(.90f,.049f,.19f,vacant ? "+dbab6a" : Gold,32);
        // Four enamel leaves frame the plus without competing with the selection halo.
        for (int i = 0; i < 4; i++)
        {
            var d = Right.Rotated(Down,Mathf.Tau*(i+.5f)/4);
            var edge = Up*.20f + d*.78f;
            var tangent = d.Cross(Up)*.14f;
            m.Quad(edge+d*.18f,edge+tangent,edge-d*.18f,edge-tangent,"df8759");
            m.Cut(edge+Up*.008f+d*.13f,edge+Up*.008f-d*.12f,.13f,"8b3242");
        }
        if (vacant)
        {
            m.Disc(Up*.19f,.60f,"264353",32);
            m.Ring(.63f,.037f,.205f,"+b88a56",32);
            for (int i = 0; i < 2; i++)
                m.Box(Up*(.224f+i*.009f),new(.76f,.05f,.132f),"+ffe2a3", i*Mathf.Pi/2);
            return m.Bake();
        }
        m.Spire(Up*.19f,.78f,.76f,.034f,Ink,24);
        m.Ring(.76f,.032f,.23f,"a38a73");
        for (int i = 0; i < rank; i++)
        {
            var p = Back.Rotated(Up, (i - (rank-1)*.5f)*.38f)*.91f + Up*.25f;
            m.Disc(p,.148f,Ink,8);
            m.Disc(p+Up*.012f,.092f,Gold,8);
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
        // The lantern bearer rides a folded crane.
        var m = new BreachMesh();
        m.Spire(Up * .14f, .32f, .42f, .47f, Ink, 6);
        var neck = new Vector3(.46f,.45f,0);
        m.Box(neck, new(.32f,.74f,.32f), Blue, 0, -.27f);
        m.Box(neck + Up * .41f, new(.47f,.33f,.39f), Ink);
        m.Cut(neck + Up * .51f, neck + new Vector3(.69f,.42f,0), .39f, Gold);
        m.Disc(neck + Up * .59f, .09f, Stock, 8);
        foreach (int side in new[] { -1,1 })
            m.Cut(new(-.48f,.3f,.18f * side), new(-1.06f,.49f,side * .25f), .21f, Ink);
        m.Spire(Up*.50f,.42f,.21f,.56f,"+d63719");
        m.Spire(Up,.23f,.20f,.29f,Ink);
        m.Spire(Up*1.25f,.46f,.48f,.052f,Ink,16);
        m.Spire(Up*1.30f,.465f,.061f,.25f,Gold,16);
        for (int j=0; j<12; j++)
            m.Cut(Up*1.313f+Right.Rotated(Up,j*Mathf.Tau/12)*.46f,Up*1.59f,.032f,"ab592c");
        var root = new Vector3(-.10f,1.11f,0);
        var tail = new Vector3(-1.13f,.75f,.17f);
        m.Cut(root,tail,.47f,"+df391d",.76f);
        m.Cut(tail,new(-1.76f,.91f,.57f),.76f,"b32b19");
        m.Cut(root+Up*.03f,new(-1.70f,1.05f,-.32f),.25f,"+fa5828",.066f);
        m.Cut(tail+Up*.02f,new(-.27f,1.07f,.17f),.039f,Gold);
        var lamp = new Vector3(.42f,.75f,.63f);
        m.Cut(Up*.88f,lamp+Up*.37f,.12f,Ink,.05f);
        m.Spire(lamp,.156f,.181f,.27f,"+fff29a",8);
        m.Spire(lamp+Up*.27f,.19f,.08f,.075f,Ink,8);
        return m.Bake();
    }

    public static ArrayMesh Wing(int side)
    {
        var m = new BreachMesh();
        var leading = new Vector3(.31f,0,0);
        var tip = new Vector3(-.92f,.31f, .72f * side);
        var rear = new Vector3(-.47f, -.145f, 0);
        var ridge = new Vector3(-.25f, .21f, .29f * side);
        m.Face(leading, tip, ridge, "+43746d");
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
        foreach (int sign in new[] { -1,1 })
        {
            m.Spire(new(-.085f,.31f,sign * .117f), .091f, 0, .25f, heavy ? Gold : Ink, 4);
            m.Disc(new(.059f,.377f,sign * .077f), .065f, Stock, 7);
            // Project the toes beyond the body so the shader can swing them independently.
            m.Cut(new(.084f,.14f,sign * .112f), new(.245f,.024f,sign * .17f),
                .11f, Ink, heavy ? .135f : .078f);
        }
        if (heavy)
        {
            m.Spire(Up * .18f, .25f, .235f, .075f, Red, 8);
            m.Box(new(-.097f,.39f,0), new(.10f,.076f,.43f), Red);
            var crown = new Vector3(-.095f,.44f,0);
            var peak = new Vector3(-.245f,.64f,0);
            foreach (int sign in new[] { -1,1 })
            {
                var corner = crown + Back * (sign * .19f);
                m.Face(crown, corner, peak, Red);
                m.Cut(corner, peak, .045f, Gold, .055f);
            }
        }
        else
        {
            var bend = new Vector3(-.305f,.19f,.058f);
            m.Cut(Up * .20f, bend, .18f, Ink, .073f);
            m.Cut(bend, new(-.455f,.34f,-.047f), .085f, Ink, .052f);
            m.Cut(new(-.38f,.28f,0), new(-.51f,.39f,-.09f), .15f, Red);
        }
        return m.Bake();
    }
}
