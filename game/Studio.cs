using Godot;
using System;
using System.Collections.Generic;
using static Words;

internal enum Page { Closed, Cover, Saves, Pause, Options, Help, Confirm, Display }
internal enum Emblem { None, Play, Files, Settings, Help, Quit, Home, Restart, Game, Mouse, Sound, Display, Render, Impact, Access }
internal enum RowStyle { Link, Primary, Slot, Tab, Option, Return, Danger }

internal partial class Studio : Control
{
    private sealed record Row(Rect2 Box, string Label, string Value, RowStyle Style, Action<int>? Act, int Bar,
        Action<float>? Slide, string Constraint, bool? Switch, Emblem Icon);
    private readonly List<Row> rows = new();
    private Page page;
    private int focused, hovered = -1, section;
    private bool pointer;
    private int dragging = -1;
    private float clock;
    private float swing = 1;
    private int swingingRow = -1;
    private int Hot => pointer ? hovered : focused;
    private bool Quiet => prefs.Reduced || prefs.LowFlash;
    internal float Entry { get; private set; } = 1;
    internal bool Settled => Entry == 1 && swing == 1;
    private Preferences prefs = null!;
    private string title = "", subtitle = "", status = "";
    private FontVariation display = null!, body = null!, strong = null!;
    private static readonly Color Ink = new("121932"), Deep = new("090e20"), Pale = new("f9ecd1"),
        Blue = new("294062"), Red = new("993629"), Gold = new("f2bc62"), Sun = new("ffd58a"),
        Jade = new("8cd1c7"), Vermilion = new("da5536");
    private Color Sheet => prefs.Contrast ? Colors.Black : new Color(Ink,.975f);
    private Color Type => prefs.Contrast ? Colors.White : Pale;
    private Color LightJade => prefs.Contrast ? Colors.White : new("b9dbcb");
    private Color Smoke => prefs.Contrast ? Colors.White : new("9bb9b2");
    private Color Edge => prefs.Contrast ? Jade : new("766a57");

    internal bool JacketBackground { get; set; }
    internal bool CanPreview { get; set; }
    internal bool ShowingBoard { get; private set; }
    private bool overPreview;
    internal static readonly Rect2 PreviewButton = new(837,68,310,49);
    public void Preview(bool show)
    {
        ShowingBoard = show;
        QueueRedraw();
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        jacket = GD.Load<Texture2D>("res://OrchardFlight.png");
        display = PrintFonts.Display();
        body = PrintFonts.Body();
        strong = PrintFonts.Body(700);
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
        CanPreview = ShowingBoard = overPreview = false;
        prefs = settings;
        if (page != next || section != tab || !Visible)
        {
            Entry = Quiet ? 1 : 0;
            swingingRow = -1;
        }
        if (Quiet) Entry = swing = 1;
        page = next;
        title = heading;
        subtitle = info;
        section = tab;
        rows.Clear();
        hovered = -1;
        pointer = false;
        Visible = next != Page.Closed;
    }

    public void Add(Rect2 box, string label, Action<int>? onPress, RowStyle style = RowStyle.Link,
        string value = "", int bar = -1, Action<float>? slide = null, string constraint = "", bool? toggle = null,
        Emblem icon = Emblem.None)
        => rows.Add(new(box, label, value, style, onPress, bar, slide, constraint, toggle, icon));

    public void End(int index, string note)
    {
        focused = Math.Clamp(index, 0, Math.Max(0,rows.Count - 1));
        if (rows.Count > 0 && rows[focused].Act == null) Move(1);
        status = note;
        QueueRedraw();
    }

    public void Update(float dt, bool activeMotion)
    {
        bool animate = activeMotion && !Quiet;
        if (swingingRow != Hot)
        {
            swingingRow = Hot;
            swing = animate && Hot >= 0 ? 0 : 1;
        }
        if (!Settled || animate && page == Page.Cover)
        {
            Entry = animate ? Mathf.MoveToward(Entry,1,dt/.27f) : 1;
            swing = animate ? Mathf.MoveToward(swing,1,dt/.36f) : 1;
            if (animate && page == Page.Cover) clock += dt;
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
        bool wasOver = overPreview;
        overPreview = CanPreview && PreviewButton.HasPoint(pos);
        int id = Hit(pos);
        bool changed = wasOver != overPreview || id != hovered || !pointer;
        pointer = true;
        hovered = id;
        if (changed) QueueRedraw();
        return changed && (id >= 0 || overPreview);
    }
    // Labels focus the row for keyboard editing. Only controls have a hand cursor.
    private static bool LabelAt(Row row, float x) =>
        row.Style == RowStyle.Option && x < row.Box.End.X - 292;

    public bool ActiveAt(Vector2 pos)
    {
        if (ShowingBoard || CanPreview && PreviewButton.HasPoint(pos)) return true;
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
        overPreview = false;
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

    private void DrawRow(Row r, bool hot, bool tab)
    {
        Rect2 box = r.Box;
        float x = box.Position.X, y = box.GetCenter().Y, right = box.End.X, w = box.Size.X;
        bool active = r.Act != null;
        if (r.Style == RowStyle.Option)
        {
            if (hot)
            {
                DrawRect(box,Blue);
                DrawRect(new(x,box.Position.Y,3,box.Size.Y),Gold);
            }
            if (!active)
            {
                Text(x+16,y-2,r.Label,17,Smoke,w-308);
                Text(x+16,y+17,r.Constraint,14,Smoke,w-308);
                Text(right-292,y+7,r.Value,17,Smoke,280,body,HorizontalAlignment.Center);
                return;
            }
            Text(x+16,y+7,r.Label,19,Type,w-308);
            if (r.Switch is bool enabled)
            {
                Ticket(new(right-220,y-11,53,22),enabled ? Jade : Deep,enabled ? Jade : Smoke);
                Diamond(right-(enabled ? 179 : 208),y,8,enabled ? Ink : Pale);
                Text(right-148,y+7,r.Value,18,enabled ? Sun : LightJade,140,strong);
                return;
            }
            if (r.Bar >= 0)
            {
                float handle = right-234 + 1.16f*r.Bar;
                DrawRect(new(right-234,y-2,116,4),Edge);
                DrawRect(new(right-234,y-2,1.16f*r.Bar,4),Jade);
                Diamond(handle,y,10,Deep);
                Diamond(handle,y,8,hot ? Sun : Gold);
            }
            float left = right - (r.Bar >= 0 ? 106 : 248);
            Text(left,y+7,r.Value,18,hot ? Sun : LightJade,right-44-left,strong,HorizontalAlignment.Center);
            if (hot || prefs.Contrast)
            {
                Chev(right-272,y,-1,Gold);
                Chev(right-18,y,1,Gold);
            }
            return;
        }

        bool main = r.Style == RowStyle.Primary, slot = r.Style == RowStyle.Slot;
        bool danger = r.Style == RowStyle.Danger, back = r.Style == RowStyle.Return;
        Color text = main ? Ink : danger ? Pale : hot || tab ? Sun : Type;
        if (main) Brush(box, hot ? Sun : Gold);
        else if (slot || danger || back && page is (Page.Confirm or Page.Display))
            Ticket(box,danger ? Red : hot ? Blue : Deep,hot ? Gold : Edge);
        else if (hot || tab)
            Brush(box,hot ? Blue : Deep);

        if (tab) DrawRect(new(x+4,y-12,3,24),Gold);
        if (back) Chev(x+22,y,-1,hot ? Sun : LightJade);
        if (r.Icon != Emblem.None)
            Mark(r.Icon,new(x+32,y),main ? Ink : hot || tab ? Sun : prefs.Contrast ? Type : Jade);
        int inset = back ? 46 : r.Icon != Emblem.None ? 59 : 19;
        Text(x+inset,y+(slot ? -5 : 8),r.Label,main || slot ? 24 : 21,text,w-inset-20,
            main || hot || slot || tab ? strong : body);
        if (slot) Text(x+19,y+23,r.Value,16,LightJade,w-53);
    }

    private void Chev(float x,float y,int d,Color c)
    {
        Line(x-4*d,y-7,x+3*d,y,c,2.5f);
        Line(x+3*d,y,x-4*d,y+7,c,2.5f);
    }

    public override void _Draw()
    {
        if (page == Page.Closed) return;
        if (ShowingBoard)
        {
            Ticket(new(335,625,610,56),Deep,Gold);
            Text(350,660,T("menu.preview.release",Percent(prefs.Brightness),Percent(prefs.EffectiveScale())),
                18,Pale,580,strong,HorizontalAlignment.Center);
            return;
        }

        if (page == Page.Cover)
        {
            Cover(Quiet ? 0 : clock);
        }
        else
        {
            if (JacketBackground) DrawTextureRect(jacket,Canvas,false);
            DrawRect(Canvas,new Color(Deep,.46f));
            bool wide = page is Page.Options or Page.Help or Page.Saves;
            float x = wide ? 94 : 333;
            float top = page is Page.Confirm or Page.Display ? 173 : 44;
            float w = 1280 - 2*x;
            float height = 720-2*top;
            var panel = new Rect2(x,top,w,height);
            DrawRect(new(x+4,top+10,w,height),new Color(Colors.Black,.34f));
            Ticket(panel,Sheet,Edge);
            for (int i = -1; i <= 1; i += 2)
            {
                float at = i < 0 ? panel.Position.X : panel.End.X;
                Corner(at, panel.Position.Y, -i, 1);
                Corner(at, panel.End.Y, -i, -1);
            }
            Text(x+40,top+66,title,46,Type,wide ? w-380 : w-80,display);
            Stroke(x+40,top+88,180);
            if (page == Page.Options && PreviewPen)
            {
                DrawRect(new(912,top+6,100,84),Pale);
                DrawRect(new(1012,top+6,126,84),Blue);
                var scale = Vector2.One * (prefs.CursorSize / 100f);
                DrawSetTransform(new(949,top+48+8*scale.Y),0,scale);
                BoardPointer.DrawPen(this,false);
                DrawSetTransform(new(1075,top+48),0,scale);
                BoardPointer.DrawPen(this,true);
                DrawSetTransform(Vector2.Zero);
            }
            if (CanPreview)
            {
                Ticket(PreviewButton,overPreview ? Blue : Deep,overPreview ? Gold : Jade);
                Text(PreviewButton.Position.X+9,PreviewButton.GetCenter().Y+7,T("menu.preview.hold"),
                    17,overPreview ? Gold : LightJade,PreviewButton.Size.X-18,strong,HorizontalAlignment.Center);
            }
            if (page is Page.Confirm or Page.Display)
                DrawMultilineString(body,new(x+40,top+142),subtitle,HorizontalAlignment.Left,w-80,
                    prefs.Large ? 22 : 19,4,Type);
            else if (subtitle.Length > 0) Text(x+39,top+126,subtitle,17,LightJade,w-76);
            if (page == Page.Help) Guide();
            if (!pointer && page is (Page.Saves or Page.Options or Page.Help))
                Text(452,641,T("menu.nav.keys"),15,Smoke,690,body,HorizontalAlignment.Right);
        }
        for (int i = 0; i < rows.Count; i++)
            DrawRow(rows[i],i == Hot,rows[i].Style == RowStyle.Tab && i == section);
        if ((uint)Hot < rows.Count) FocusLantern(rows[Hot]);
        if (status.Length > 0)
        {
            DrawRect(new(0,675,1280,45),Deep);
            Text(40,705,status,17,Pale,1200,strong,HorizontalAlignment.Center);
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
            Text(x,y,entries[i].Title,23,Gold,480,strong);
            DrawMultilineString(body,new(x,y+27),entries[i].Body,HorizontalAlignment.Left,ColumnWidth,
                prefs.Large ? LargeGuideSize : 17,GuideLines,Type);
        }
    }
}
