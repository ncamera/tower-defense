using Godot;
using static Words;

internal partial class Studio
{
    private Texture2D jacket = null!;
    private static readonly Rect2 Canvas = new(0,0,1280,720);

    // The registration marks, light and lettering stay separate from the print.
    private void Cover(float time)
    {
        DrawTextureRect(jacket,Canvas,false);
        if (prefs.Contrast)
        {
            // Keep the full backing behind the lettering, then fade into the print.
            Color backing = new(Colors.Black,.88f), clear = new(Colors.Black,0);
            DrawRect(new(0,0,454,720),backing);
            DrawPolygon([new(454,0),new(594,0),new(594,720),new(454,720)],
                [backing,clear,clear,backing]);
        }
        if (!prefs.Contrast && !prefs.LowFlash)
        {
            // Three light pools on the guide moths in the illustration.
            for (int moth = 0; moth < 3; moth++)
            {
                Vector2 flame = moth switch { 0 => new(712,277), 1 => new(793,249), _ => new(821,188) };
                float pulse = .7f + .25f * Mathf.Sin(time * 2.2f + moth * 1.6f);
                for (int i = 1; i <= 8; i++)
                    DrawCircle(flame, 4 + i * 3.2f, new Color(Gold,.056f * pulse), true,-1,true);
            }
        }
        if (!Quiet)
        {
            for (int i=0; i<32; i++)
            {
                float t = (time*(.024f + i%4*.007f) + i*.618f)%1;
                float x = 492 + i*131%775 + 16*Mathf.Sin(5*t+i) - 54*t;
                float y = 788 - t*422 - (i%4)*24;
                float strength = Mathf.Sin(t*Mathf.Pi);
                var p = new Vector2(x,y);
                DrawCircle(p,3.6f,new Color(Gold,.12f*strength),true,-1,true);
                DrawCircle(p,1+i%3*.38f,new Color(Gold,.87f*strength),true,-1,true);
            }
            for (int i = 0; i < 4; i++)
            {
                float t = (time*(.039f + .003f*i) + i*.161f)%1;
                float x = 560 + i*177%697 + 52*Mathf.Sin(i+t*11) - t*96;
                DrawSetTransform(new(x,-36 + t*805),.7f*Mathf.Sin(i+t*15)+t*4,Vector2.One*(.48f+i%3*.15f));
                DrawColoredPolygon([new(-12,-5),new(-3,-3),new(-4,-11),new(3,-4),
                    new(10,-9),new(6,0),new(11,4),new(1,5),new(-6,1)],Vermilion);
                Line(1,2,-5,9,Vermilion,1.5f);
            }
            DrawSetTransform(Vector2.Zero);
        }

        // A gilt seal held aloft by the same two sweeping tails as the swallow.
        float bloom = Quiet ? 1 : Mathf.SmoothStep(0, 1, Entry);
        for (int i = -1; i <= 1; i += 2)
        {
            float reach = 132 * bloom;
            Line(250 + 25*i, 59, 250 + (25+reach)*i, 59, Gold, 1);
            for (int j=0; j<3; j++)
            {
                float x = 250 + i * (31 + 16*j);
                DrawColoredPolygon([new(x,59),new(x+i*18,56-j),new(x+i*37,43-2*j)], Gold);
            }
            Diamond(250 + 169*i,59,3,Gold);
        }
        DrawCircle(new(250,54),15,Gold,true,-1,true);
        DrawCircle(new(256,49),14,Deep,true,-1,true);
        Diamond(258,47,5,Pale);
        Diamond(250,76,3,Gold);
        Text(77,147,T("menu.cover.first"),70,Type,359,display);
        Text(71,235,T("menu.cover.second"),124,new Color(Red,.85f),399,display);
        Text(69,232,T("menu.cover.second"),124,prefs.Contrast ? Type : Sun,399,display);
        if (subtitle.Length > 0) Text(79,272,subtitle,19,LightJade,374);
        if (!pointer) Text(79,672,T("menu.cover.keys"),15,Smoke,379);
    }

    private void Stroke(float x, float y, float length)
    {
        float t = Quiet ? 1 : 1 - (1-Entry)*(1-Entry)*(1-Entry);
        if (t < .02f) return;
        float tip = x + length*t;
        DrawColoredPolygon([new(x,y-2),new(tip,y-1),new(x,y+2)],Gold);
        Line(x,y+4,x+.68f*length*t,y+2,new Color(Gold,.7f));
    }

    private void Corner(float x, float y, int dx, int dy)
    {
        Vector2 P(float u, float v) => new(x+u*dx,y+v*dy);
        DrawPolyline([P(2,54),P(2,13),P(13,2),P(65,2)],Gold,1.2f,true);
        DrawPolyline([P(7,29),P(7,14),P(14,7),P(29,7)],Edge,1,true);
        DrawColoredPolygon([P(10,13),P(16,10),P(23,20),P(15,16)],Gold);
    }

    private void Brush(Rect2 box, Color fill)
    {
        float x = box.Position.X, u = box.End.X, y = box.Position.Y, v = box.End.Y;
        float mid = (y + v) * .5f;
        bool bright = fill == Gold || fill == Sun;
        Color edge = bright ? Ink : Gold;
        Vector2[] shape = [new(x,mid),new(x+9,y+9),new(x+21,y+2),new(u-21,y+2),new(u-9,y+9),
            new(u,mid),new(u-9,v-9),new(u-21,v-2),new(x+21,v-2),new(x+9,v-9)];
        DrawColoredPolygon(shape,fill);
        DrawPolyline([..shape,shape[0]],bright ? Pale : Edge,1,true);
        Line(x+20,y+6,u-20,y+6,new Color(edge,.42f));
        Line(x+20,v-6,u-20,v-6,new Color(edge,.42f));
        Diamond(u-14,mid,4,edge);
        if (bright)
        {
            for (int i = -1; i <= 1; i+=2)
                DrawColoredPolygon([new(u-22,mid),new(u-34,mid+i*5),new(u-51,mid+i*8)],edge);
        }
    }

    private void Diamond(float x,float y,float r,Color tint) =>
        DrawColoredPolygon([new(x-r,y),new(x,y-r),new(x+r,y),new(x,y+r)],tint);

    // Clipped tips and a second, slightly offset impression echo the printed roofs.
    private void Ticket(Rect2 box,Color fill,Color rim)
    {
        float x=box.Position.X,y=box.Position.Y,u=box.End.X,v=box.End.Y;
        Vector2[] points = [new(x,y+6),new(x+8,y),new(u-7,y),new(u,y+7),
            new(u,v-7),new(u-8,v),new(x+7,v),new(x,v-7)];
        DrawColoredPolygon(points,fill);
        DrawPolyline(points,rim,1.4f,true);
        DrawLine(points[^1],points[0],rim,1.4f,true);
    }

    private void FocusLantern(Row target)
    {
        // Hang from the new target immediately, then settle around the pin.
        float angle = Quiet || Hot != swingingRow ? 0 : (1-swing)*.39f*Mathf.Sin(swing*Mathf.Tau);
        // The new-run action sits alongside a file. Keep its marker inside its own margin.
        float gap = page == Page.Saves && target.Icon == Emblem.Restart ? 8 : 18;
        DrawSetTransform(new(target.Box.Position.X-gap,target.Box.GetCenter().Y-16),angle);
        Line(0,0,0,9,Sun,1.5f);
        Line(0,23,0,31,Gold,1.5f);
        DrawCircle(new(0,16),8,Sun,true,-1,true);
        for (int j=-1;j<=1;j++) Line(-7,16+j*4,7,16+j*4,Red,1);
        for (int s=-1;s<=1;s+=2) Line(-5,16+s*9,5,16+s*9,Gold,2);
        Diamond(0,31,2.6f,Gold);
        DrawSetTransform(Vector2.Zero);
    }

    private void Mark(Emblem icon, Vector2 center, Color accent)
    {
        DrawSetTransform(center);
        switch(icon)
        {
            case Emblem.Play:
                DrawColoredPolygon([new(-6,-10),new(-6,10),new(9,0)],accent);
                break;
            case Emblem.Home:
                DrawPolyline([new(-12,0),new(0,-10),new(12,0)],accent,2,true);
                DrawPolyline([new(-8,-2),new(-8,9),new(8,9),new(8,-2)],accent,2,true);
                Line(0,9,0,2,accent,4);
                break;
            case Emblem.Restart:
                DrawArc(Vector2.Zero,10,-2.9f,1.3f,22,accent,2,true);
                DrawPolyline([new(-5,-9),new(-10,-2),new(-15,-9)],accent,2,true);
                break;
            case Emblem.Game:
                DrawPolyline([new(-10,-10),new(-10,0),new(-7,6),new(0,11),new(7,6),
                    new(10,0),new(10,-10),new(0,-7),new(-10,-10)],accent,2,true);
                Diamond(0,0,4,accent);
                break;
            case Emblem.Mouse:
                DrawArc(new(0,-4),8,Mathf.Pi,Mathf.Tau,16,accent,2,true);
                DrawArc(new(0,4),8,0,Mathf.Pi,16,accent,2,true);
                for (int i=-8;i<=8;i+=16) Line(i,-4,i,4,accent,2);
                Line(0,-7,0,-2,accent,3);
                break;
            case Emblem.Sound:
                DrawColoredPolygon([new(-11,-4),new(-6,-4),new(1,-10),new(1,10),
                    new(-6,4),new(-11,4)],accent);
                for (int i=6;i<=11;i+=5) DrawArc(Vector2.Zero,i,-.85f,.85f,10,accent,2,true);
                break;
            case Emblem.Display:
                DrawRect(new(-11,-9,22,15),accent,false,2);
                Line(-6,10,6,10,accent,2);
                Line(0,6,0,10,accent,2);
                break;
            case Emblem.Render:
                DrawPolyline([new(-10,-6),new(0,-11),new(10,-6),new(10,5),new(0,11),
                    new(-10,5),new(-10,-6),new(0,0),new(10,-6)],accent,2,true);
                Line(0,0,0,11,accent,2);
                break;
            case Emblem.Impact:
                DrawColoredPolygon([new(-12,-1),new(-4,-4),new(-6,-11),new(1,-5),new(8,-12),
                    new(5,-2),new(13,0),new(5,3),new(6,10),new(0,5),new(-7,12),new(-4,3)],accent);
                break;
            case Emblem.Access:
                DrawCircle(new(0,-9),3,accent,true,-1,true);
                Line(-11,-5,11,-5,accent,2);
                Line(0,-5,0,2,accent,3);
                DrawPolyline([new(-7,11),new(0,1),new(7,11)],accent,2,true);
                break;
            case Emblem.Files:
                DrawRect(new(-11,-8,18,14),accent,false,2);
                Line(-7,10,11,10,accent,2);
                Line(11,10,11,-4,accent,2);
                Line(-7,-3,2,-3,accent,1.6f);
                Line(-7,1,0,1,accent,1.6f);
                break;
            case Emblem.Settings:
                for (int j=-1;j<=1;j++)
                {
                    Line(-11,j*8,11,j*8,accent,1.5f);
                    DrawCircle(new(j==0?5:-4,j*8),3.5f,accent,true,-1,true);
                }
                break;
            case Emblem.Help:
                for (int s=-1;s<=1;s+=2)
                    DrawPolyline([new(0,10),new(11*s,7),new(11*s,-9),new(0,-6),new(0,10)],accent,1.7f,true);
                break;
            case Emblem.Quit:
                DrawPolyline([new(1,10),new(-9,10),new(-9,-10),new(1,-10)],accent,1.8f,true);
                Line(-3,0,10,0,accent,1.8f);
                Chev(7,0,1,accent);
                break;
        }
        DrawSetTransform(Vector2.Zero);
    }
}
