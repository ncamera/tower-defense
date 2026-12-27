using System;
using Defense;
using Godot;
using static Godot.Vector3;

// One static mesh for the crossing, including the open tracery below the deck.
internal sealed class BreachLandscape
{
    private readonly BreachMesh m = new();
    private const string Ink = "141925", Slate = "314051", Gold = "dca55c", Brass = "996037";
    private const string Velvet = "702339", Coral = "d45644";
    public static readonly Vector3 Mask = new(-14.55f, .46f, Siege.Center(-13));

    public ArrayMesh Bake()
    {
        Causeway();
        Arcade();
        Owl();
        Keep();
        WatchLine();
        return m.Bake();
    }

    private static Vector3 Edge(float x, int side, float margin, float y) =>
        new(x, y, Siege.Center(x) + side * (Siege.Width(x) + margin));

    private void Causeway()
    {
        var random = new Random(404);
        for (int i = 0; i < 128; i++)
        {
            float x = -13.5f + .2f * i, end = x + .2f;
            m.Quad(Edge(x,-1,0,.04f), Edge(end,-1,0,.04f), Edge(end,1,0,.04f), Edge(x,1,0,.04f), "f3dcb2");
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Rail(float margin, float y) => Edge(x,side,margin,y);
                void Band(float a, float ay, float b, float by, string color) =>
                    m.Quad(Rail(a,ay), Edge(end,side,a,ay), Edge(end,side,b,by), Rail(b,by), color);

                // Gilt seams follow the playable envelope even through the pinch.
                Band(-.245f,.045f,-.205f,.045f,"ba804c");
                Band(-.198f,.048f,-.133f,.048f,"ffedc1");
                Band(-.065f,.046f,.045f,.08f,Brass);
                Band(.045f,.08f,.115f,.115f,Gold);
                Band(.115f,.115f,.30f,.115f,Ink);
                Band(.30f,.115f,.35f,.065f,Gold);
                Band(.35f,.065f,.34f,-.17f,Velvet);
                Band(.34f,-.17f,.40f,-.24f,Brass);
                Band(.40f,-.24f,.25f,-.55f,Ink);
                Band(.25f,-.55f,.20f,-.60f,Brass);
                if (i % 5 == 0)
                {
                    // Emboss paired leaves and a spine into the paper margin.
                    var inset = Rail(-.22f,.055f);
                    var stem = Forward * (side * (.24f + .17f * (Siege.Width(x)-1.25f)));
                    m.Cut(inset,inset+stem,.122f,"bb8253");
                    m.Cut(inset+Up*.004f,inset+stem*.88f+Up*.004f,.055f,"ffefca");
                    foreach (int dir in new[] { -1,1 })
                    {
                        float tip = x + .38f*dir;
                        if (tip < -13.5f || tip > 12) continue;
                        var leaf = Edge(tip,side,-.31f,.055f);
                        m.Cut(inset + stem*.33f,leaf,.101f,"cf9a60");
                        m.Cut(inset + stem*.54f,leaf + stem*.23f,.071f,"e0b173");
                    }
                    m.Spire(Rail(.215f,.10f),.11f,.06f,.13f,Brass,6);
                    m.Spire(Rail(.215f,.23f),.073f,0,.081f,Gold,6);
                }
                if ((i % 15 == 3 && x < 6) || i == 122)
                {
                    var lamp = Rail(.18f,.36f);
                    m.Spire(lamp- Up*.31f,.091f,.085f,.31f,Ink,6);
                    m.Spire(lamp,.14f,.17f,.36f,"+ffbf65",6);
                    m.Spire(lamp+Up*.36f,.21f,.053f,.12f,Ink,6);
                    m.Disc(lamp+Up*.485f,.066f,"+ffdda1",6);
                }
                var fiber = Rail(-Siege.Width(x) * random.NextSingle() * .83f - .16f,.052f);
                m.Cut(fiber, fiber + Right * (.14f + .39f * random.NextSingle()), .032f,"dfc296");
            }
        }
        foreach (int side in new[] { -1,1 })
        {
            // The two illuminated corners open like the feathers on the mask.
            var root = Edge(-13.3f,side,-.25f,.063f);
            for (int i = 0; i < 5; i++)
            {
                var tip = Edge(-13.12f+i*.28f,side,-1.73f+i*.23f,.063f);
                m.Cut(root,tip,.19f,"c08952");
                m.Cut(root+Up*.004f,tip+Up*.004f,.093f,"ffe7ab");
            }
        }
        for (int x = -10; x <= 10; x += 4)
        {
            var p = new Vector3(x,.053f,Siege.Center(x));
            foreach (int side in new[] { -1, 1 })
            {
                m.Cut(p + Right*.24f,p + new Vector3(-.2f,0,.26f*side),.105f,"bd8952");
                m.Cut(p,p + new Vector3(-.38f,0,.22f*side),.065f,"bd8952");
            }
        }
    }

    private void Arcade()
    {
        foreach (var pad in Siege.Pads)
        {
            var p = new Vector3(pad.X,0,pad.Y);
            var neck = p + Forward * Mathf.Sign(pad.Y) * 1.03f;
            m.Box(neck + Down*.27f,new(1.16f,.47f,.86f),Ink);
            m.Spire(p + Down*1.64f,.26f,.67f,1.11f,Slate,10);
            m.Spire(p + Down*.56f,.65f,1.07f,.34f,Ink,10);
            m.Spire(p + Down*.23f,1.07f,1.02f,.092f,Gold,10);
            m.Spire(p + Down*.14f,1.02f,.99f,.123f,Velvet,10);
            m.Ring(1.01f,.072f,-.012f,Gold,10,p);
            // Empty sockets close at night, leaving a flush engraved rosette.
            m.Disc(p - Up*.011f,.86f,Ink,20);
            m.Ring(.77f,.04f,-.009f,Brass,20,p);
            for (int j = 0; j < 10; j++)
            {
                var d = Right.Rotated(Down, j*Mathf.Tau/10);
                m.Cut(p + d*.18f - Up*.008f,p + d*.66f - Up*.008f,.174f,"845340");
                m.Cut(p + d*.99f - Up*.22f,p + d*.28f - Up*1.69f,.135f,Brass,.04f);
            }
            Pier(p);
        }
        // The near arcade opens toward the gorge. Its apex follows the paper,
        // while the feet spring from the sockets projecting beyond the deck.
        for (int i = 0; i < 6; i++)
        {
            float mid = -11.25f + i * 4.5f;
            var peak = Edge(mid,1,.37f,-.46f);
            foreach (int side in new[] { -1,1 })
            {
                float x = mid + side*2.25f;
                var post = x > 12 ? GateTower(1) : Edge(x,1,1.35f,0);
                if (x < -12)
                {
                    Pier(post);
                    m.Spire(post - Up*1.52f,.33f,.54f,1.48f,Ink);
                    m.Box(post + Forward*.69f - Up*.18f,new(.75f,.38f,1.68f),Slate);
                    m.Box(post + Forward*.68f + Up*.024f,new(.47f,.05f,1.46f),Velvet);
                    foreach (int dir in new[] { -1,1 })
                        m.Box(post + Forward*.65f + Right*(.32f*dir) + Up*.049f,new(.077f,.082f,1.41f),Gold);
                    m.Spire(post - Up*.14f,.55f,.48f,.16f,Brass);
                    m.Spire(post + Up*.02f,.47f,.41f,.12f,Ink);
                    m.Spire(post + Up*.14f,.34f,.27f,.44f,"+ffae53");
                    m.Spire(post + Up*.58f,.43f,.084f,.31f,Slate);
                    m.Spire(post + Up*.89f,.085f,0,.29f,Gold);
                }
                HalfArch(peak, post);
            }
            m.Spire(peak - Up*.48f,.048f,.18f,.47f,Gold,6);
            m.Spire(peak - Up*.88f,.16f,.052f,.4f,Coral,6);
            m.Spire(peak - Up*.99f,.042f,.078f,.12f,Gold,6);
        }
    }

    private void Pier(Vector3 p)
    {
        m.Spire(p - Up*5,.034f,.31f,3.57f,Ink,8);
        m.Spire(p - Up*1.73f,.28f,.44f,.19f,Brass,8);
        m.Spire(p - Up*1.54f,.45f,.36f,.16f,Ink,8);
        m.Spire(p - Up*2.62f,.24f,.24f,.11f,Brass,8);
        m.Cut(p + new Vector3(.01f,-1.62f,.36f),p + new Vector3(.01f,-4.86f,.068f),.11f,Brass);
    }

    private void HalfArch(Vector3 peak, Vector3 post)
    {
        // Sweep a stepped moulding around a quadratic lancet. Width flares
        // toward the vertical spring so it reads from the elevated camera.
        var elbow = post - Up*1.32f;
        var foot = post - Up*3.2f;
        Vector3 Rib(float t, float offset, float depth)
        {
            var a = peak.Lerp(elbow,t);
            var b = elbow.Lerp(foot,t);
            var normal = new Vector3((b.Y-a.Y) * Mathf.Sign(post.X-peak.X), -Mathf.Abs(b.X-a.X), 0).Normalized();
            return a.Lerp(b,t) + normal * offset + Back * depth;
        }
        for (int j = 0; j < 12; j++)
        {
            float u = j/12f, v = (j+1)/12f;
            void Step(float a,float z,float b,float w,string color) =>
                m.Quad(Rib(u,a,z),Rib(v,a,z),Rib(v,b,w),Rib(u,b,w),color);
            Step(-.25f,0,-.16f,.16f,Slate);
            Step(-.16f,.16f,.10f,.16f,Ink);
            Step(.10f,.16f,.16f,.19f,Gold);
            Step(.16f,.19f,.22f,.04f,Brass);
            Step(-.44f,.10f,-.375f,.10f,Brass);
            if (j % 3 == 1)
                Step(-.39f,.10f,-.23f,.08f,Gold);
        }
    }

    private void Owl()
    {
        var p = Mask;
        m.Spire(p - Up*4.85f,.21f,1.55f,4.30f,Ink,12);
        m.Spire(p - Up*.58f,1.77f,1.34f,.74f,Velvet,12);
        foreach (int sign in new[] { -1,1 })
        {
            // Layer the folded flight feathers behind the separate blinking eyes.
            for (int i = 0; i < 8; i++)
            {
                var root = p + new Vector3(1.03f-i*.32f,-.42f,sign*.79f);
                var tip = p + new Vector3(1.61f-i*.39f,.14f-i*.025f,sign*(2.58f+i*.23f));
                var spine = root.Lerp(tip,.53f) + Up*.29f;
                var left = spine-Right*.29f-Up*.12f;
                var right = spine+Right*.29f-Up*.12f;
                m.Quad(root-Right*.44f,left,spine,root,Slate);
                m.Quad(root,spine,right,root+Right*.44f,Ink);
                m.Face(left,tip,spine,i%2 == 0 ? Slate : Velvet);
                m.Face(spine,tip,right,Ink);
                m.Cut(root+Up*.04f,spine+Up*.018f,.13f,Brass,.045f);
                m.Cut(spine+Up*.018f,tip,.052f,Gold);
                m.Face(left,tip,spine.Lerp(left,.55f)+Up*.018f,Coral);
            }
            Vector3 V(float x,float z,float y) => p+new Vector3(x*sign,y,z);
            m.Face(V(0,-1.2f,.21f),V(1.37f,-1.98f,.64f),V(.94f,.43f,.23f),Slate);
            m.Cut(V(.05f,-.1f,.29f),V(1.37f,-1.98f,.66f),.27f,Gold);
            m.Cut(V(.17f,.57f,.26f),V(1.18f,-.03f,.24f),.17f,Brass);
            m.Face(V(0,.24f,.54f),V(.19f,.13f,.23f),V(0,.88f,.26f),sign==1 ? Gold : Brass);
        }
        m.Disc(p+Up*.17f,1.4f,Ink,24);
        m.Ring(1.34f,.065f,.18f,Gold,24,p);
        m.Ring(1.21f,.04f,.19f,Coral,24,p);
        m.Spire(p+Forward*.91f+Up*.19f,.24f,0,.41f,Coral,4);
    }

    private void Belfry(Vector3 foot, float size)
    {
        var roof = foot + Up*(1.65f*size);
        m.Spire(foot,.97f*size,.86f*size,1.65f*size,Ink,8);
        m.Spire(foot,.99f*size,.99f*size,.16f*size,Brass,8);
        m.Spire(roof - Up*(.22f*size),.95f*size,1.19f*size,.18f*size,Velvet,8);
        for (int i = 0; i < 8; i++)
        {
            var d = Right.Rotated(Down,i*Mathf.Tau/8);
            var e = Right.Rotated(Down,(i+1)*Mathf.Tau/8);
            var axis = (e+d).Normalized();
            var cross = (e-d).Normalized();
            Vector3 Pane(float x,float h) => foot + (axis*(.93f-.06f*h)+cross*x+Up*h)*size;
            m.Quad(Pane(-.20f,.24f),Pane(.20f,.24f),Pane(.20f,1),Pane(-.20f,1),"+ffbc62");
            m.Face(Pane(-.20f,1),Pane(.20f,1),Pane(0,1.38f),"+ffe89a");
            m.Cut(Pane(0,.22f)+axis*.015f,Pane(0,1.04f)+axis*.015f,.047f,Brass,.036f);
            m.Spire(foot+d*(.91f*size),.093f*size,.064f*size,1.77f*size,Gold,5);

            // Concave slate roof facets rise to a long needle, with gilded hips.
            Vector3 Tile(Vector3 dir, float t) =>
                roof + (dir * (1.3f*(1-t)*(1-t)+.055f) + Up*(2.19f*t)) * size;
            m.Quad(Tile(d,0),Tile(e,0),Tile(e,0)-Up*.112f,Tile(d,0)-Up*.112f,Gold);
            for (int j = 0; j < 6; j++)
            {
                float a = j/6f, b = (j+1)/6f;
                m.Quad(Tile(d,a),Tile(e,a),Tile(e,b),Tile(d,b),i%2==0 ? Slate : Ink);
                m.Cut(Tile(d,a)+Up*.014f,Tile(d,b)+Up*.014f,.057f,Gold,.045f);
                if (j == 0 || j == 2)
                {
                    var ridge = Tile(d,b).Lerp(Tile(e,b),.5f) + Up*.021f;
                    m.Cut(Tile(d,a)+Up*.02f,ridge,.053f,Brass,.042f);
                    m.Cut(Tile(e,a)+Up*.02f,ridge,.053f,Brass,.042f);
                    m.Cut(Tile(d,a).Lerp(Tile(e,a),.5f)+Up*.02f,ridge,.10f,Gold);
                }
            }
            m.Spire(Tile(d,0),.072f*size,0,.43f*size,Gold,5);
        }
        var peak = roof+Up*(2.17f*size);
        m.Spire(peak,.144f*size,0,.69f*size,Gold,8);
        m.Spire(peak,.16f*size,.12f*size,.14f*size,Coral,8);
    }

    private static readonly Vector3 Gate = new(13.91f,0,Siege.Center(12));
    private static Vector3 GateTower(int side) => Gate + Back*(3.69f*side) + Right*.12f;

    private void Keep()
    {
        // Seat the entire final paper strip on the threshold, out to each rail.
        var sill = Gate + Left*1.12f;
        m.Box(sill - Up*.24f,new(1.57f,.52f,6.49f),Slate);
        m.Box(sill - Up*.13f,new(1.59f,.085f,6.54f),Brass);
        m.Box(sill + Left*.65f + Up*.047f,new(.072f,.036f,6.36f),Gold);
        // The central lantern sits on a fluted drum. Short vaulted galleries
        // connect its shoulders to the two smaller octagonal watchtowers.
        m.Spire(Gate - Up*4.97f,.28f,1.96f,4.89f,Ink,12);
        m.Spire(Gate - Up*.10f,1.96f,1.84f,.22f,Brass,12);
        m.Spire(Gate + Up*.12f,1.84f,1.74f,.69f,Velvet,12);
        m.Spire(Gate + Up*.81f,1.76f,1.92f,.14f,Gold,12);
        m.Spire(Gate + Up*.95f,1.92f,1.87f,.08f,Slate,12);
        m.Ring(1.78f,.049f,1.044f,Gold,24,Gate);
        for (int i = 0; i < 12; i++)
        {
            var axis = Right.Rotated(Down,i*Mathf.Tau/12);
            m.Spire(Gate+axis*1.77f+Up*.10f,.125f,.094f,.76f,Brass,6);
            m.Cut(Gate+axis*1.69f+Up*1.05f,Gate+axis*.94f+Up*1.05f,.17f,Gold);
        }
        Belfry(Gate+Up*1.03f,1.36f);
        foreach (int side in new[] { -1,1 })
        {
            var tower = GateTower(side);
            m.Spire(tower- Up*5,.23f,1.38f,5,Slate,8);
            m.Spire(tower- Up*.16f,1.42f,1.40f,.20f,Brass,8);
            m.Spire(tower+Up*.04f,1.39f,1.22f,.32f,Velvet,8);
            m.Ring(1.21f,.087f,.37f,Gold,8,tower);
            Belfry(tower+Up*.36f,.84f);
            var gallery = Gate + Back*(2.23f*side);
            m.Box(gallery+Up*.17f,new(2.95f,.58f,1.29f),Velvet);
            foreach (int dir in new[] { -1,1 })
            {
                var eave = gallery + Right*(1.55f*dir) + Up*.48f;
                var ridge = gallery + Up*1.14f;
                var span = Back*.72f;
                m.Quad(eave-span,eave+span,ridge+span,ridge-span,Slate);
                for (int j = -3; j <= 3; j++)
                {
                    var offset = span*(j/3f) + Up*.024f;
                    m.Cut(eave+offset,ridge+offset,.068f,Mathf.Abs(j)==3 ? Gold : Brass,.036f);
                }
            }
            var pillar = gallery + Left*1.49f;
            m.Spire(pillar,.24f,.16f,1.58f,Velvet,8);
            m.Spire(pillar,.34f,.22f,.44f,Brass,6);
            m.Spire(pillar+Up*1.55f,.25f,.27f,.46f,"+ffd974",6);
            m.Spire(pillar+Up*2,.35f,.04f,.39f,Ink,6);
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

}
