using Godot;
using System;
using static Words;

internal partial class Studio
{
    // An original moving book jacket, built from the same ink marks as the board.
    private void Cover(float time)
    {
        var random = new Random(720);
        Color scarlet = new("d55735"), sky = new("193650"), water = new("305371"), peach = new("f5ba72");
        DrawRect(new(0,0,1280,720),sky);
        for (int i = 0; i < 155; i++)
        {
            float x = random.Next(520,1280), y = random.Next(0,510);
            float length = random.Next(8,90);
            Line(x,y,x+length,y-8,new Color(water,.45f),1.3f);
            if (i%6 == 0)
            {
                float size = 4 + 2*Mathf.Sin(i+time*.7f);
                DrawColoredPolygon([new(x,y-size*1.6f), new(x+size*.35f,y-1),new(x+size,y),new(x,y+size*1.6f),
                    new(x-size*.35f,y+1),new(x-size,y)],Paper);
            }
        }
        Vector2 sun = new(912,294);
        for (int i = 0; i < 94; i++)
        {
            Vector2 axis = Vector2.FromAngle(i * Mathf.Tau/94 + time*.009f);
            Vector2 point = sun + axis * 224;
            Vector2 notch = axis.Orthogonal() * (i%2 == 0 ? 5 : 2);
            DrawColoredPolygon([point-notch, sun + axis * random.Next(252,366),point+notch],i%3 == 0 ? Gold : scarlet);
        }
        DrawCircle(sun,218,peach);
        DrawCircle(sun,212,scarlet);
        for (int i = 0; i < 56; i++)
        {
            float y = -205 + i*7.32f;
            float edge = Mathf.Sqrt(210*210-y*y);
            Line(sun.X-edge,sun.Y+y,sun.X-edge+random.NextSingle()*.37f*edge,sun.Y+y-3,peach,2);
            Line(sun.X+edge,sun.Y+y,sun.X+edge-random.NextSingle()*.35f*edge,sun.Y+y+1,Red,3);
        }
        // The eye in the sun tracks the wandering ink.
        float blink = Mathf.Clamp(Mathf.Abs(time % 6 - 5.38f)*8,.08f,1);
        DrawSetTransform(sun + new Vector2(0,-44),-.06f,new(1,blink));
        DrawColoredPolygon([new(-177,0),new(-73,-64),new(1,-80),new(83,-55),new(177,0),
            new(57,74),new(-24,79),new(-106,45)],Deep);
        DrawColoredPolygon([new(-157,0),new(-66,-52),new(4,-65),new(79,-43),new(153,0),
            new(58,57),new(-25,62),new(-99,34)],Paper);
        var iris = new Vector2(-11+13*Mathf.Sin(time*.6f),-1);
        DrawCircle(iris,64,Deep);
        DrawCircle(iris,55,Gold,false,3,true);
        DrawCircle(iris+new Vector2(21,-20),14,Paper);
        DrawCircle(iris+new Vector2(1,-36),5,Paper);
        DrawSetTransform(Vector2.Zero);
        for (int i = 0; i < 7; i++)
        {
            float x = 566 + i*113;
            float top = random.Next(315,480);
            DrawColoredPolygon([new(x-110,580),new(x+44,top),new(x+200,580)],water);
            DrawColoredPolygon([new(x+43,top),new(x+64,550),new(x+200,580)],Blue);
            for (int k = 0; k < 9; k++) Line(x+40+k*6,top+8+k*9,x+4+k*5,top+53+k*10,sky,2);
        }
        DrawColoredPolygon([new(500,421),new(698,508),new(964,534),new(1280,384),new(1280,720),new(500,720)],Ink);
        DrawColoredPolygon([new(514,606),new(790,498),new(1051,472),new(1280,508),new(1280,720),new(514,720)],Deep);
        for (int i = 0; i < 88; i++)
        {
            float x = random.Next(516,1278), y = random.Next(520,717);
            Line(x,y,x+random.Next(15,88),y-12,sky,random.Next(1,4));
        }
        for (int i = 0; i < 9; i++)
        {
            float x = 534+93*i;
            Leaf(new(x,740),random.Next(90,208),-.55f+.13f*i+.028f*Mathf.Sin(time+i),i%3 == 0 ? Red : water);
        }
        Imp(new(726,521),.68f,time+2);
        Imp(new(1101,493),.6f,time+4);
        Imp(new(930,508),1.22f,time);
        Leaf(new(1242,750),277,.24f,Blue);
        Leaf(new(738,774),233,-.72f,Blue);
        // Torn, slightly misregistered page edge.
        DrawRect(new(0,0,526,720),Deep);
        DrawRect(new(0,0,518,720),Red);
        DrawRect(new(0,0,510,720),Sheet);
        for (int i=0;i<90;i++)
            DrawColoredPolygon([new(509,i*8),new(random.Next(512,521),i*8+2),new(509,i*8+10)],Sheet);
        for (int i=0;i<380;i++)
        {
            float x=random.Next(6,505),y=random.Next(720);
            Line(x,y,x+random.Next(1,8),y-.6f,new Color(Blue,.08f));
        }
        Line(38,31,38,690,Red,2);
        Line(43,31,43,690,Edge);
        Line(74,64,440,64,Red,1.4f);
        Text(76,50,T("menu.cover.tagline"),14,Red,379,small);
        Text(72,142,T("menu.cover.first"),78,Type,386,display);
        Text(68,225,T("menu.cover.second"),115,Type,394,display);
        Text(77,266,subtitle,17,Blue,380);
        Text(77,668,T("menu.cover.keys"),14,Smoke,373);
        Line(74,683,440,683,Red,1.4f);
    }

    private void Leaf(Vector2 foot,float length,float lean,Color color)
    {
        DrawSetTransform(foot,lean);
        Line(0,0,0,-length,Gold,2);
        for (int i=0;i<9;i++)
        {
            float y = -i*length*.1f, w = 36 - i*2.6f;
            for(int s=-1;s<=1;s+=2)
                DrawColoredPolygon([new(2*s,y),new(w*s,y-48),new(w*s*.82f,y-14),new(s*2,y+11)],color);
        }
        DrawSetTransform(Vector2.Zero);
    }

    private void Imp(Vector2 foot,float scale,float t)
    {
        DrawSetTransform(foot+Vector2.Up*3*Mathf.Sin(t*1.8f),-.06f+.02f*Mathf.Sin(t),Vector2.One*scale);
        DrawColoredPolygon([new(-80,57),new(-113,22),new(-74,-46),new(-88,-119),new(-32,-78),
            new(39,-82),new(94,-135),new(78,-43),new(113,10),new(81,59),new(9,77)],Deep);
        DrawColoredPolygon([new(-84,-106),new(-46,-70),new(-70,-49)],Blue);
        DrawColoredPolygon([new(88,-126),new(73,-64),new(51,-77)],Blue);
        for (int s=-1;s<=1;s+=2)
        {
            for (int i=0;i<7;i++) Line(s*(72+i*3),-38+i*10,s*(48+i*3),-50+i*10,Blue,3);
            DrawColoredPolygon([new(9*s,-26),new(54*s,-48),new(51*s,-13),new(24*s,6),new(12*s,3)],Paper);
            DrawCircle(new(26*s,-14),7,Gold);
            DrawColoredPolygon([new(47*s,45),new(56*s,16),new(68*s,38)],Paper);
        }
        DrawColoredPolygon([new(-75,29),new(47,41),new(78,29),new(61,58),new(-13,68),new(-83,49)],Red);
        Line(-68,37,27,47,Gold,3);
        DrawSetTransform(Vector2.Zero);
    }
}
