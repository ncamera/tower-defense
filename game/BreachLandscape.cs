using System;
using Defense;
using Godot;
using static Godot.Vector3;

// A single static print block. All scenery is built once, including the little
// reflected cuts under the piers. The water and the two warning lamps are separate.
internal sealed class BreachLandscape
{
    private readonly BreachMesh m = new();
    private readonly Random random = new(404);
    private float R(float low, float high) => Mathf.Lerp(low, high, random.NextSingle());
    private const string Ink = "10272a", Slate = "26464a", Gold = "cd904e", Red = "b84629";
    private const float Water = -1.41f;
    public static readonly Vector3 Mask = new(-14.55f, .46f, Siege.Center(-13));

    public ArrayMesh Bake()
    {
        Causeway();
        Banks();
        Owl();
        Keep();
        WatchLine();
        return m.Bake();
    }

    private void Causeway()
    {
        // The two gold seams trace the exact simulation envelope, including its pinch.
        static Vector3 Edge(float x, float offset, float y) => new(x, y, Siege.Center(x) + offset);
        for (int i = 0; i < 128; i++)
        {
            float x = -13.5f + .2f * i, end = x + .2f;
            float w = Siege.Width(x), next = Siege.Width(end);
            m.Quad(Edge(x,-w,.04f), Edge(end,-next,.04f), Edge(end,next,.04f), Edge(x,w,.04f), "ebd3a5");
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 Rail(float at, float dx, float y) => Edge(at,side * (Siege.Width(at) + dx),y);
                void Band(float a, float ay, float b, float by, string color) =>
                    m.Quad(Rail(x,a,ay), Rail(end,a,ay), Rail(end,b,by), Rail(x,b,by), color);
                Band(-.03f,.046f,.10f,.09f, "b98048");
                Band(.10f,.09f,.30f,.085f, "654431");
                Band(.30f,.085f,.33f,-.25f, "793928");
                Band(.33f,-.25f,.37f,-.42f, Ink);
                Band(.15f,.095f,.21f,.098f, Gold);
                Band(-.245f,.047f,-.212f,.047f, "c59c66");
                if (i % 5 == 0)
                {
                    var q = Rail(x,.18f,.08f);
                    m.Spire(new(q.X,Water,q.Z),.125f,.098f,1.73f, "5c3928", 6);
                    m.Spire(q+Up*.235f,.116f,.08f,.078f,Gold,6);
                    m.Cut(Rail(x,-.28f,.05f),Edge(x,0,.05f),.032f,"cead7e");
                }
                if ((i % 15 == 3 && x < 6) || i == 122)
                {
                    var lamp = Rail(x,.18f,.36f);
                    m.Spire(lamp- Up*.45f,.091f,.085f,.45f,Ink,6);
                    m.Spire(lamp,.145f,.15f,.40f,"+ffca60",6);
                    m.Spire(lamp+Up*.4f,.163f,.10f,.05f,Gold,6);
                    m.Disc(lamp+Up*.458f,.089f,"+ffdda1",6);
                }
                var fiber = Edge(x,R(.22f,.91f)*w*side,.052f);
                m.Cut(fiber,fiber + new Vector3(R(.12f,.59f),0,R(-.08f,.09f)),R(.018f,.05f),"d7bb8d");
            }
        }
        for (int x = -10; x <= 10; x += 4)
        {
            var p = Edge(x,0,.053f);
            for (int side = -1; side <= 1; side += 2)
            {
                m.Cut(p + Right*.24f,p + new Vector3(-.20f,0,.26f*side),.105f,"bd8952");
                m.Cut(p,p + new Vector3(-.38f,0,.22f*side),.065f,"bd8952");
            }
        }
        foreach (var pad in Siege.Pads)
        {
            var p = new Vector3(pad.X,0,pad.Y);
            var bank = p + Back * (Mathf.Sign(pad.Y) * -1.1f);
            m.Box(bank + Down*.13f,new(1.18f,.18f,.68f),Slate);
            // Irregular slivers of reflected wood soften the edge of each pier.
            for (int j=0;j<7;j++)
            {
                var reflection = new Vector3(p.X+R(-.22f,.22f),Water+.014f,p.Z+.92f+j*.09f);
                float width = R(.13f,.56f);
                m.Cut(reflection+Left*width,reflection+Right*width,.055f,"40625b");
            }
            m.Spire(p + Down*1.54f,.77f,.72f,1.36f,Ink,10);
            m.Spire(p + Down*.26f,1f,1.03f,.24f,"674630",10);
            m.Disc(p + Down*.012f,.966f,Slate,10);
            m.Ring(.985f,.045f,-.007f,"92704a",10,p);
            for (int j = 0; j < 5; j++)
            {
                var d = Right.Rotated(Down, (j+.5f)*Mathf.Tau/5);
                m.Spire(p + d*.89f + Down*1.45f,.101f,.09f,1.24f,"5d4032",6);
            }
        }
    }

    // Irregular stepped shore, shaded stone facets and broken foam lines.
    private void Rock(float x, float z, float radius, float y, float depth = 1)
    {
        var center = new Vector3(x,y,z);
        float offset = R(0,6);
        Vector3 Edge(int j) => new Vector3(Mathf.Cos(offset+j*Mathf.Tau/8),0,depth*Mathf.Sin(offset+j*Mathf.Tau/8))
            * radius * R(.84f,1.12f);
        var first = Edge(0);
        var a = first;
        for (int j = 1; j <= 8; j++)
        {
            var b = j == 8 ? first : Edge(j);
            var baseA = new Vector3(x,Water-.09f,z) + a;
            var baseB = new Vector3(x,Water-.09f,z) + b;
            var topA = center + a*.72f;
            var topB = center + b*.72f;
            m.Quad(baseA,baseB,topB,topA,j%3 == 0 ? "2f5554" : "1b383a");
            m.Face(topA,topB,center + Up*radius*.083f,j%3 == 0 ? "42665b" : "355951");
            if (b.Z>0)
                m.Cut(baseA+Up*.105f+a*.15f,baseB+Up*.105f+b*.15f,.092f,"87afa0");
            a = b;
        }
    }

    private void Tree(float x, float z, float h, bool maple = false)
    {
        var root = new Vector3(x,-.36f,z);
        m.Spire(root,.14f,.041f,h,"342e27",5);
        int layers = maple ? 3 : 5;
        float angle = R(0,6);
        for (int j = 0; j < layers; j++)
        {
            var p = root + Up * (h*(.36f + .64f*j/layers));
            float r = h * (.345f-.041f*j);
            int count = maple ? 5 : 3;
            for (int i = 0; i < count; i++)
            {
                angle += 2.4f;
                var d = Right.Rotated(Down,angle);
                var twig = p+d*r*R(.44f,1.21f) + Up*R(-.04f,.19f);
                m.Cut(p- Up*.13f,twig,.11f,"503829",.035f);
                string shade = maple ? "791f1d" : "0a2225";
                string lit = maple ? i%2 == 0 ? "ba3822" : "e36628" : j%2==0 ? "24514a" : "32645b";
                float spread = R(.55f,.94f)*r;
                m.Spire(twig- Up*.07f,spread,spread*.52f,.18f,shade,6,angle);
                m.Spire(twig,spread*.89f,0,spread*(maple ? .49f : .92f),lit,6,angle);
                for (int k = 0; k < 5; k++)
                {
                    var axis = d.Rotated(Up,k*1.27f);
                    var tip = twig + axis*spread*R(1,1.42f);
                    m.Cut(twig+Up*(spread*.50f),tip,spread*.58f,k%3==0 ? shade : lit);
                }
            }
        }
    }

    private void Banks()
    {
        // Front banks climb into the frame. Leave wide stretches of open river.
        void Isle(float x,float z,float r,float height,bool maple = false)
        {
            Rock(x,z,r,-.30f);
            for (int i=0; i<7; i++)
            {
                float angle = i * 2.4f;
                Rock(x+Mathf.Cos(angle)*r,z+Mathf.Sin(angle)*r,R(.29f,.77f),R(-1.18f,-.55f));
            }
            Tree(x,z,height,maple);
            if (r>1.5f) Tree(x+r*.57f,z+.2f,height*.71f);
        }
        Isle(-15,-6.6f,3.1f,3.6f);
        Isle(-12.6f,-5.3f,1.53f,2.31f,true);
        Isle(-6.1f,-7.78f,1.98f,2.6f);
        Isle(-4.6f,-7.6f,1.31f,1.5f,true);
        Isle(1.85f,-7.42f,1.68f,2.45f);
        Isle(10.9f,-8.4f,1.6f,2.66f);
        Isle(14.2f,-6.37f,2.25f,3.6f,true);
        Isle(-15,7.09f,2.55f,3.28f);
        Isle(-12.36f,7.34f,1.64f,2.3f,true);
        Isle(-6.53f,9.05f,1.97f,2.3f);
        Isle(-2.67f,7.86f,1.89f,3.39f);
        Isle(-1.1f,8.51f,1.39f,2.61f,true);
        Isle(2.36f,8.89f,1.6f,2.59f);
        Isle(8.45f,9.42f,1.82f,3.1f);
        Isle(12.2f,7.43f,1.89f,2.23f,true);
        Isle(15.4f,7.25f,2.08f,3.99f);
        // Wind on the river pushes the oldest pines toward the crossing.
        Pine(new(-11.73f,-.19f,-5.33f),2.48f,1);
        Pine(new(-5.93f,-.18f,-7.74f),2.72f,1);
        Pine(new(1.9f,-.07f,-7.42f),2.77f,-1);
        Pine(new(11.27f,-.15f,-7.23f),2.56f,-1);
        Pine(new(-13.49f,-.12f,7.25f),3.67f,1);
        // Leave enough room above the near bank for the rider at full south travel.
        Pine(new(-2.9f,-.07f,8.17f),2.56f,1);
        Pine(new(8.9f,-.16f,8.62f),2.95f,-1);
        Pine(new(14.55f,-.24f,7.45f),3.53f,-1);
        for (int i = 0; i < 65; i++)
        {
            float x = R(-16,16);
            float z = (i%2 == 0 ? -1 : 1) * R(4.2f,8.7f);
            if (Mathf.Abs(z-Siege.Center(x)) < Siege.Width(x)+2.51f) continue;
            Rock(x,z,R(.08f,.37f),R(-1.38f,-1.12f));
        }
    }

    private void Pine(Vector3 root,float height, int sign)
    {
        // Bent trunks and horizontally spread, comb-cut needle clusters.
        var drift = new Vector3(sign*.33f,.68f,root.Z>0 ? -.48f : .18f)*height;
        var joint = root + drift*.52f + Left*(sign*.32f);
        var crown = joint + drift*.48f + Right*(sign*.32f);
        m.Cut(root,joint,.29f,"142626",.17f);
        m.Cut(joint,crown,.19f,"193632",.07f);
        m.Cut(joint+Up*.021f,crown+Up*.021f,.043f,"b78150");
        for (int i=0;i<5;i++)
        {
            var start = joint.Lerp(crown,i*.25f);
            var p = start + Right*(sign*(i%2==0 ? 1 : -1)*(4-i)*.22f) + Up*.11f;
            m.Cut(start,p+Right*.12f,.09f,"182828",.023f);
            float r = (1.0f-i*.11f)*height*.27f;
            for(int j=0;j<19;j++)
            {
                float u = (j-9)/9f;
                var tip = p + new Vector3(u*r,R(.12f,.33f),-.56f*r*(1-u*u)+R(-.12f,.06f));
                m.Cut(p+Back*.12f,tip,.236f,"0b2523");
                m.Cut(p+Up*.12f,tip+Up*.082f,.174f,j%2==0 ? "285952" : "396b5b");
                if (j%3==0) m.Cut(p+Up*.15f,tip+Up*.09f,.032f,"83a17b");
            }
        }
    }

    private void Owl()
    {
        var p = Mask;
        Rock(p.X,p.Z,2.27f,-.08f,1.5f);
        m.Spire(p + Down*.58f,1.77f,1.34f,.74f,Ink,12);
        m.Disc(p+Up*.17f,1.4f,"0c191d",24);
        m.Ring(1.34f,.05f,.18f,Red,24,p);
        // Paired cuts crown the breach. Each amber eye rides the same blinking mesh.
        foreach (int sign in new[] { -1,1 })
        {
            Vector3 V(float x,float z,float y) => p+new Vector3(x*sign,y,z);
            m.Face(V(0,-1.33f,.21f),V(1.34f,-1.86f,.43f),V(.83f,.61f,.22f),Ink);
            m.Face(V(1.33f,-1.63f,.49f),V(.91f,-.52f,.25f),V(0,-.02f,.24f),"385453");
            m.Cut(V(.05f,-.13f,.29f),V(1.31f,-1.74f,.56f),.24f,"779077");
            m.Cut(V(.17f,.57f,.26f),V(1.18f,-.03f,.24f),.17f,"304b4b");
            for (int i=0; i<8; i++)
            {
                var a = p + new Vector3(.75f-i*.24f,0,sign*1.12f);
                var b = p + new Vector3(1.45f-i*.30f,.25f,sign*(2.14f+Mathf.Sin(i*.34f)*1.1f));
                m.Cut(a,b,.74f,i%2==0 ? Slate : Ink);
                m.Cut(a+Up*.038f,b+Up*.038f,.064f,"576656");
                m.Cut(a+Up*.01f,b+Up*.012f-Right*.25f,.042f,Red);
            }
            m.Face(V(0,.24f,.54f),V(.19f,.13f,.23f),V(0,.88f,.26f),sign==1 ? Gold : "925129");
        }
    }

    // Swept corners, tiled ribs and lit screens. Each roof panel follows a
    // shallow quadratic curve, cut into horizontal strips like a folded print.
    private void Tier(Vector3 foot, float radius, float height)
    {
        var roof = foot + Up*height;
        m.Box(foot+Up*(height*.5f),new(radius*1.37f,height,radius*1.31f),"562b21");
        foreach (int side in new[] { -1,1 })
        {
            for (int j = -3; j <= 3; j++)
            {
                float t = radius*j*.174f;
                float pane = radius*.135f;
                string glow = j%2 == 0 ? "+ffd37b" : "+eba348";
                m.Box(foot+new Vector3(t,height*.51f,radius*.66f*side),new(pane,height*.73f,.04f),glow);
                m.Box(foot+new Vector3(radius*.69f*side,height*.51f,t),new(.04f,height*.73f,pane),glow);
            }
            m.Box(foot+new Vector3(0,.092f,radius*.72f*side),new(radius*1.6f,.13f,.11f),Red);
            m.Box(foot+new Vector3(radius*.72f*side,.092f,0),new(.11f,.13f,radius*1.6f),Red);
        }
        for (int side=0; side<4; side++)
        {
            var d = Right.Rotated(Down,side*Mathf.Pi*.5f);
            Vector3 Tile(float u, float v) => roof + (d + d.Cross(Up)*u)*radius*(1-v*.77f)
                + Up*(radius*(.48f*v*v+.16f*u*u*(1-v)));
            for (int i=-6; i<6; i++)
            {
                float u = i/6f, end = (i+1)/6f;
                var a = Tile(u,0);
                var b = Tile(end,0);
                m.Quad(a,b,b- Up*.10f,a-Up*.10f,Gold);
                for(int k=0;k<3;k++)
                {
                    float t=k/3f, next=(k+1)/3f;
                    m.Quad(Tile(u,t),Tile(end,t),Tile(end,next),Tile(u,next),side%2 == 0 ? "254042" : "152f33");
                    m.Cut(Tile(u,t)+Up*.013f,Tile(u,next)+Up*.013f,i==-6 ? .07f : .031f,
                        i==-6 ? Gold : "54706b",.021f);
                }
            }
            var corner = Tile(-1,0);
            m.Spire(corner,.061f,0,.26f,Gold,5);
        }
        m.Box(roof+Up*(radius*.48f),new(radius*.49f,.12f,radius*.49f),Ink);
    }

    private void Keep()
    {
        Rock(15,.45f,3.64f,-.15f,1.78f);
        var gate = new Vector3(13.91f,0,Siege.Center(12));
        m.Box(gate+Right*.85f,new(5.4f,.36f,8.67f),Slate);
        foreach (int side in new[] { -1,1 })
        {
            var tower = gate + Back*(4.07f*side) + Right*.52f;
            m.Box(tower+Up*.38f,new(2,.78f,1.97f),Ink);
            Tier(tower+Up*.75f,1.22f,1.04f);
            var pillar = gate + Back*(2.04f*side) + Left*1.54f;
            m.Box(pillar+Up*.8f,new(.26f,1.6f,.28f),Red);
            m.Spire(pillar,.34f,.22f,.44f,Ink,6);
            m.Spire(pillar+Up*1.55f,.25f,.27f,.46f,"+ffd974",6);
            m.Spire(pillar+Up*2,.35f,.04f,.21f,Ink,6);
        }
        m.Box(gate+Up*.43f,new(3.22f,.73f,5.56f),Ink);
        Tier(gate+Up*.79f,1.87f,1.63f);
        Tier(gate+Up*3.14f,1.30f,1.42f);
        var peak = gate+Up*5.17f;
        m.Spire(peak,.24f,0,.92f,Gold,8);
        m.Ring(.23f,.09f, .39f,Gold,12,peak);
        for (int j=-5;j<=5;j++)
        {
            m.Box(gate+new Vector3(-1.62f,.52f,j*.31f),new(.069f,.55f,.20f),
                Mathf.Abs(j)<=2 ? "+ffd778" : Red);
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
