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
        if (prefs.Contrast) DrawRect(new(0,0,470,720),new Color(Colors.Black,.88f));
        if (!prefs.Contrast && !prefs.LowFlash)
        {
            Vector2 flame = new(876,455);
            float pulse = .84f + .12f * Mathf.Sin(time*2.2f) + .04f * Mathf.Sin(time*4.8f);
            for (int i = 1; i <= 12; i++)
                DrawCircle(flame,10+i*3.9f,new Color(Gold,.032f*pulse),true,-1,true);
        }
        if (!prefs.Reduced)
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
            for (int i = 0; i < 6; i++)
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

        Text(79,67,T("menu.cover.tagline"),14,Gold,352,small);
        Line(78,83,332,83,new Color(Gold,.64f));
        Diamond(342,83,4,Gold);
        Text(74,144,T("menu.cover.first"),70,Pale,359,display);
        Text(69,232,T("menu.cover.second"),124,Pale,399,display);
        Text(79,272,subtitle,19,LightJade,374);
        Line(78,643,259,643,new Color(Jade,.48f));
        Text(79,672,T("menu.cover.keys"),15,LightJade,379);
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

    private void Lantern(float x,float y,Color glow,Color bars)
    {
        Line(x,y-21,x,y-12,glow,1.5f);
        Line(x,y+12,x,y+21,glow,1.5f);
        DrawCircle(new(x,y),11,glow,true,-1,true);
        for (int j=-1;j<=1;j++) Line(x-11,y+j*5,x+11,y+j*5,bars,1);
        for (int s=-1;s<=1;s+=2) Line(x-7,y+s*12,x+7,y+s*12,glow,3);
        Diamond(x,y+21,2.6f,glow);
    }

    private void CoverAction(Row row,int index,bool hot)
    {
        Rect2 r=row.Box;
        float x=r.Position.X, y=r.GetCenter().Y;
        if (index == 0)
        {
            Ticket(new(r.Position+new Vector2(0,4),r.Size),Red,Red);
            Ticket(r,hot ? Sun : Gold,hot ? Pale : Gold);
            Line(x+16,y-24,x+347,y-24,new Color(Ink,.48f));
            Line(x+16,y+24,x+347,y+24,new Color(Ink,.48f));
            DrawColoredPolygon([new(x+29,y-10),new(x+29,y+10),new(x+43,y)],Ink);
            Text(x+64,y+9,row.Label,27,Ink,245,strong);
            if (hot) Chev(r.End.X-29,y,1,Ink);
            return;
        }
        if (hot)
        {
            Ticket(r,Blue,Gold);
            Chev(r.End.X-29,y,1,Gold);
        }
        Color accent=hot ? Gold : Jade;
        DrawSetTransform(new(x+34,y));
        switch(index)
        {
            case 1:
                DrawRect(new(-11,-8,18,14),accent,false,2);
                Line(-7,10,11,10,accent,2);
                Line(11,10,11,-4,accent,2);
                Line(-7,-3,2,-3,accent,1.6f);
                Line(-7,1,0,1,accent,1.6f);
                break;
            case 2:
                for (int j=-1;j<=1;j++)
                {
                    Line(-11,j*8,11,j*8,accent,1.5f);
                    DrawCircle(new(j==0?5:-4,j*8),3.5f,accent,true,-1,true);
                }
                break;
            case 3:
                for (int s=-1;s<=1;s+=2)
                    DrawPolyline([new(0,10),new(11*s,7),new(11*s,-9),new(0,-6),new(0,10)],accent,1.7f,true);
                break;
            case 4:
                DrawPolyline([new(1,10),new(-9,10),new(-9,-10),new(1,-10)],accent,1.8f,true);
                Line(-3,0,10,0,accent,1.8f);
                Chev(7,0,1,accent);
                break;
        }
        DrawSetTransform(Vector2.Zero);
        Text(x+64,y+8,row.Label,22,hot ? Gold : Pale,257,hot?strong:body);
    }
}
