using Godot;
using System;
using System.Collections.Generic;
using static Words;

internal enum Page { Closed, Cover, Saves, Pause, Options, Help, Confirm, Display }
internal enum RowStyle { Link, Primary, Slot, Tab, Option, Return, Danger }

internal partial class Studio : Control
{
    private sealed record Row(Rect2 Box, string Label, string Value, RowStyle Style, Action<int>? Act, int Bar,
        Action<float>? Slide, string Constraint);
    private readonly List<Row> rows = new();
    private Page page;
    private int focused, hovered = -1, section;
    private bool pointer;
    private int dragging = -1;
    private float clock;
    private Preferences prefs = null!;
    private string title = "", subtitle = "", status = "";
    private FontVariation display = null!, body = null!, strong = null!, small = null!;
    private static readonly Color Ink = new("162535"), Deep = new("0d1a29"), Paper = new("f4ead4"),
        Cream = new("fff7e6"), Blue = new("284d70"), Red = new("ad452e"), Gold = new("edb74e"),
        Smoke = new("52606a"), Edge = new("c6b99f");
    private Color Sheet => prefs.Contrast ? Colors.White : Paper;
    private Color Type => prefs.Contrast ? Colors.Black : Ink;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        display = PrintFonts.Display();
        body = PrintFonts.Body();
        strong = PrintFonts.Body(700);
        small = new FontVariation { BaseFont = strong, SpacingGlyph = 2 };
    }

    public int Focus => focused;
    internal bool HasStatus => status.Length != 0;
    public bool PreviewPen { get; set; }
    public bool Dragging => dragging >= 0;

    public void UpdateCountdown(string text)
    {
        subtitle = text;
        QueueRedraw();
    }

    public void Begin(Page next, Preferences settings, string heading, string info, int tab)
    {
        page = next;
        prefs = settings;
        title = heading;
        subtitle = info;
        section = tab;
        rows.Clear();
        hovered = -1;
        pointer = false;
        Visible = next != Page.Closed;
    }

    public void Add(Rect2 box, string label, Action<int>? onPress, RowStyle style = RowStyle.Link,
        string value = "", int bar = -1, Action<float>? slide = null, string constraint = "")
        => rows.Add(new(box, label, value, style, onPress, bar, slide, constraint));

    public void End(int index, string note)
    {
        focused = Math.Clamp(index, 0, Math.Max(0,rows.Count - 1));
        if (rows.Count > 0 && rows[focused].Act == null) Move(1);
        status = note;
        QueueRedraw();
    }

    public void Update(float dt, bool activeMotion)
    {
        if (activeMotion && page == Page.Cover)
        {
            clock += dt;
            QueueRedraw();
        }
        MouseDefaultCursorShape = CursorShape.Arrow;
    }

    private int Hit(Vector2 pos) => rows.FindIndex(r => r.Act != null && r.Box.HasPoint(pos));

    public bool Hover(Vector2 pos)
    {
        if (dragging >= 0)
        {
            if (Input.IsMouseButtonPressed(MouseButton.Left)) { Drag(pos.X); return false; }
            EndDrag();
        }
        int id = Hit(pos);
        bool changed = id != hovered || !pointer;
        pointer = true;
        hovered = id;
        if (changed) QueueRedraw();
        return changed && id >= 0;
    }
    // Labels focus the row for keyboard editing. Only controls have a hand cursor.
    private static bool LabelAt(Row row, float x) =>
        row.Style == RowStyle.Option && x < row.Box.End.X - 292;

    public bool ActiveAt(Vector2 pos)
    {
        int id = Hit(pos);
        return id >= 0 && !LabelAt(rows[id],pos.X);
    }

    public void EndDrag() => dragging = -1;
    private void Drag(float x)
    {
        if ((uint)dragging >= rows.Count) { EndDrag(); return; }
        Row row = rows[dragging];
        float ratio = Math.Clamp((x - row.Box.End.X + 234) / 116f,0,1);
        row.Slide?.Invoke(ratio);
    }

    private void Move(int step)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            focused = (focused + step + rows.Count) % rows.Count;
            if (rows[focused].Act != null) break;
        }
        QueueRedraw();
    }

    public bool Press(Vector2 pos)
    {
        EndDrag();
        int id = Hit(pos);
        if (id < 0) return false;
        focused = id;
        Row row = rows[id];
        if (LabelAt(row,pos.X))
        {
            pointer = false;
            hovered = -1;
            QueueRedraw();
            return false;
        }
        if (row.Slide != null && pos.X >= row.Box.End.X - 245 && pos.X <= row.Box.End.X - 107)
        {
            dragging = id;
            Drag(pos.X);
            return true;
        }
        // The left chevron alone steps backward. A value click advances.
        int step = row.Style == RowStyle.Option && pos.X < row.Box.End.X - 248 ? -1 : 1;
        row.Act!(step);
        return true;
    }

    public bool Navigate(Key key, bool reverse)
    {
        if (key is not (Key.Up or Key.Down or Key.Left or Key.Right or Key.Tab or
            Key.Enter or Key.KpEnter or Key.Space)) return false;
        EndDrag();
        bool restoreFocus = pointer && key is Key.Enter or Key.KpEnter or Key.Space;
        pointer = false;
        hovered = -1;
        if (restoreFocus)
        {
            if (page is Page.Confirm or Page.Display) focused = 0;
            QueueRedraw();
            return true;
        }
        switch (key)
        {
            case Key.Up: Move(-1); break;
            case Key.Down: Move(1); break;
            case Key.Tab: Move(reverse ? -1 : 1); break;
            case Key.Left:
            case Key.Right:
                if (rows[focused].Style == RowStyle.Option) rows[focused].Act?.Invoke(key == Key.Left ? -1 : 1);
                else Move(key == Key.Left ? -1 : 1);
                break;
            case Key.Enter:
            case Key.KpEnter:
            case Key.Space: rows[focused].Act?.Invoke(1); break;
            default: return false;
        }
        return true;
    }

    private void Text(float x, float y, string text, int size, Color color, float width,
        Font? face = null, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        face ??= body;
        if (prefs.Large && size <= 25) size += 3;
        while (size > 13 && face.GetStringSize(text, fontSize:size).X > width) size--;
        DrawString(face,new(x,y),text,align,width,size,color);
    }

    private void Line(float x, float y, float x2, float y2, Color color, float width = 1) =>
        DrawLine(new(x,y),new(x2,y2),color,width,true);

    private void Panel(Rect2 rect, Color fill, int lift = 6)
    {
        DrawRect(new(rect.Position + new Vector2(3,lift), rect.Size),new Color(Deep,.58f));
        DrawRect(rect,fill);
        DrawRect(rect,Type,false,2);
    }

    private void DrawRow(Row r, bool hot, bool tab)
    {
        Rect2 box = r.Box;
        float x = box.Position.X, y = box.GetCenter().Y, right = box.End.X, w = box.Size.X;
        bool active = r.Act != null;
        bool main = r.Style == RowStyle.Primary;
        bool dark = tab || r.Style == RowStyle.Danger;
        bool simple = r.Style is RowStyle.Link or RowStyle.Return or RowStyle.Tab;
        Color text = !active ? Smoke : dark ? Cream : Type;
        Color fill = main ? Gold : dark ? r.Style == RowStyle.Danger ? Red : Blue : hot ? Cream : Sheet;
        if (simple && !dark && !hot)
        {
            Line(x,box.End.Y,right,box.End.Y,Edge);
        }
        else if (r.Style == RowStyle.Option)
        {
            if (hot) DrawRect(box,Cream);
            Line(x,box.End.Y,right,box.End.Y,Edge);
        }
        else Panel(box,fill,main ? 5 : 3);
        if (hot && active)
        {
            DrawRect(box.Grow(3),prefs.Contrast ? Colors.Black : Blue,false,2);
            DrawRect(new(x-8,box.Position.Y-2,5,box.Size.Y+4),Red);
        }
        if (r.Style == RowStyle.Option)
        {
            if (!active)
            {
                Text(x+16,y-2,r.Label,17,text,w-308);
                Text(x+16,y+17,r.Constraint,14,text,w-308);
                Text(right-292,y+7,r.Value,17,text,280,strong,HorizontalAlignment.Center);
                return;
            }
            Text(x+16,y+7,r.Label,19,text,w-308);
            if (r.Bar >= 0)
            {
                float handle = right-234 + 1.16f*r.Bar;
                DrawRect(new(right-234,y-3,116,6),Edge);
                DrawRect(new(right-234,y-3,1.16f*r.Bar,6),Blue);
                DrawRect(new(handle-5,y-10,10,20),Type);
                DrawRect(new(handle-3,y-8,6,16),hot ? Gold : Cream);
            }
            float left = right - (r.Bar >= 0 ? 106 : 248);
            Text(left,y+7,r.Value,18,active ? Blue : Smoke,right-44-left,strong,HorizontalAlignment.Center);
            if (active)
            {
                Chev(right-272,y,-1,Blue);
                Chev(right-18,y,1,Blue);
            }
            return;
        }
        bool slot = r.Style == RowStyle.Slot;
        Text(x+18,y+(slot ? -5 : 7),r.Label,main || slot ? 24 : 21,text,w-65,main || hot || slot || tab ? strong : body);
        if (slot) Text(x+18,y+22,r.Value,16,Smoke,w-60);
        if (active) Chev(right-24,y,r.Style == RowStyle.Return ? -1 : 1,text);
    }

    private void Chev(float x,float y,int d,Color c)
    {
        Line(x-4*d,y-7,x+3*d,y,c,2.5f);
        Line(x+3*d,y,x-4*d,y+7,c,2.5f);
    }

    public override void _Draw()
    {
        if (page == Page.Closed) return;
        if (page == Page.Cover) Cover(prefs.Reduced ? 0 : clock);
        else
        {
            DrawRect(new(0,0,1280,720),new Color(Deep,.81f));
            bool wide = page is Page.Options or Page.Help or Page.Saves;
            float x = wide ? 94 : 333;
            float top = page is Page.Confirm or Page.Display ? 173 : 44;
            float w = 1280 - 2*x;
            Panel(new(x-5,top+2,w,720-2*top),Red,10);
            Panel(new(x,top,w,720-2*top),Sheet);
            Line(x+34,top+99,x+w-34,top+99,Edge,2);
            Text(x+38,top+66,title,48,Type,w-95,display);
            if (page == Page.Options && PreviewPen)
            {
                DrawRect(new(912,top+6,100,88),Cream);
                DrawRect(new(1012,top+6,126,88),Blue);
                var scale = Vector2.One * (prefs.CursorSize / 100f);
                DrawSetTransform(new(949,top+50+8*scale.Y),0,scale);
                BoardPointer.DrawPen(this,false);
                DrawSetTransform(new(1075,top+50),0,scale);
                BoardPointer.DrawPen(this,true);
                DrawSetTransform(Vector2.Zero);
            }
            if (page is Page.Confirm or Page.Display)
                DrawMultilineString(body,new(x+40,top+142),subtitle,HorizontalAlignment.Left,w-80,
                    prefs.Large ? 22 : 19,4,Type);
            else Text(x+39,top+131,subtitle,17,Blue,w-76);
            if (page == Page.Help) Guide();
            if (page == Page.Options) Line(413,201,413,590,Edge,2);
            if (page is Page.Saves or Page.Options or Page.Help)
                Text(452,641,T("menu.nav.keys"),15,Smoke,690);
        }
        for (int i = 0; i < rows.Count; i++) DrawRow(rows[i],i == (pointer ? hovered : focused),
            rows[i].Style == RowStyle.Tab && i == section);
        if (status.Length > 0)
        {
            DrawRect(new(0,675,1280,45),Deep);
            Text(40,705,status,17,Cream,1200,strong,HorizontalAlignment.Center);
        }
    }

    private static (string Title,string Body)[] Instructions() => [
        (T("menu.help.build"), T("menu.help.build_body")),
        (T("menu.help.trap"), T("menu.help.trap_body")),
        (T("menu.help.guard"), T("menu.help.guard_body",MovementKeys)),
        (T("menu.help.seal"), T("menu.help.seal_body")),
        (T("menu.help.ink"), T("menu.help.ink_body")),
        (T("menu.help.pause"), T("menu.help.pause_body"))
    ];

    private const int ColumnWidth = 495, GuideLines = 4, LargeGuideSize = 19;

    internal void VerifyGuideLayout()
    {
        foreach (var (heading,paragraph) in Instructions())
        {
            float height = body.GetMultilineStringSize(paragraph,HorizontalAlignment.Left,ColumnWidth,LargeGuideSize).Y;
            if (height > body.GetHeight(LargeGuideSize) * GuideLines + 1)
                throw new InvalidOperationException($"Guide text exceeds four lines under {heading}");
        }
    }

    private void Guide()
    {
        var entries = Instructions();
        for (int i = 0; i < entries.Length; i++)
        {
            int x = 134 + 525*(i%2), y = 215 + 136*(i/2);
            Text(x,y,entries[i].Title,23,Red,480,strong);
            DrawMultilineString(body,new(x,y+27),entries[i].Body,HorizontalAlignment.Left,ColumnWidth,
                prefs.Large ? LargeGuideSize : 17,GuideLines,Type);
        }
    }
}
