using Godot;
using System;

// All gameplay hit tests use the same logical point as this pen's hot spot.
internal partial class BoardPointer : Control
{
    private static readonly Vector2 LastPixel = new(1279,719);
    private static readonly Vector2[] Feather = [
        new(5,-5), new(9,-20), new(15,-25), new(29,-29), new(26,-17),
        new(18,-14), new(24,-14), new(18,-9)
    ];
    private static readonly Color Ink = new("0d1a29"), Gold = new("ffd062");
    private Preferences prefs = null!;
    private bool captured, precision;
    private MotionState pen;
    private FocusGate focus;

    private struct MotionState
    {
        public bool Requested;
        public Vector2 Point;
        public Vector2 Resolve(Vector2 native) => Requested ? Point : native;

        // ScreenRelative is already an unscaled displacement. Keep fractions
        // even when the renderer snaps a Control to the nearest screen pixel.
        public void Move(Vector2 delta, Preferences settings, bool precise)
        {
            if (!Requested) return;
            int y = settings.InvertY ? -settings.SensitivityY : settings.SensitivityY;
            float scale = (precise ? settings.Precision : 100) / 10000f;
            var gain = new Vector2(settings.SensitivityX,y) * scale;
            Point = (Point + delta * gain).Clamp(Vector2.Zero,LastPixel);
        }
    }

    // The OS may send the activating press just after the focus notification.
    private struct FocusGate
    {
        public bool Away { get; private set; }
        private ulong safeAfter;

        public void Leave() => Away = true;
        public void Return(ulong now)
        {
            if (Away) safeAfter = now + 180;
            Away = false;
        }
        public bool BlockPress(ulong now) => Away || now < safeAfter;
    }

    public override void _Ready()
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
        ZIndex = 100;
    }

    public void Configure(Preferences settings, bool playing)
    {
        prefs = settings;
        bool custom = playing && prefs.CustomPointer && DisplayServer.GetName() != "headless";
        if (custom && !pen.Requested)
            Position = pen.Point = GetViewport().GetMousePosition().Clamp(Vector2.Zero,LastPixel);
        pen.Requested = custom;
        if (pen.Requested)
        {
            Scale = Vector2.One * (prefs.CursorSize / 100f);
            Capture();
        }
        else Release();
    }

    private void Capture()
    {
        if (!pen.Requested || captured || focus.Away || !GetWindow().HasFocus()) return;
        Input.MouseMode = Input.MouseModeEnum.Captured;
        captured = Visible = true;
        precision = false;
        QueueRedraw();
    }

    private void Release()
    {
        if (!captured) return;
        captured = Visible = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut || what == NotificationWMWindowFocusOut)
        {
            focus.Leave();
            Release();
        }
        else if (what == NotificationApplicationFocusIn || what == NotificationWMWindowFocusIn)
        {
            focus.Return(Time.GetTicksMsec());
            Capture();
        }
    }

    public void Shutdown()
    {
        pen.Requested = false;
        Release();
    }

    public override void _ExitTree() => Shutdown();

    public Vector2 Resolve(Vector2 native) => pen.Resolve(native);

    public bool Consume(InputEvent input)
    {
        if (input is InputEventKey { Keycode: Key.Shift } key && captured)
        {
            precision = key.Pressed;
            QueueRedraw();
        }
        if (input is not InputEventMouse) return false;
        if (focus.Away || !GetWindow().HasFocus()) return true;
        if (input is InputEventMouseButton { Pressed: true } && focus.BlockPress(Time.GetTicksMsec()))
            return true;
        if (!pen.Requested) return false;
        if (!captured)
        {
            Capture();
            return true;
        }
        if (input is not InputEventMouseMotion motion) return false;
        if (precision != motion.ShiftPressed)
        {
            precision = motion.ShiftPressed;
            QueueRedraw();
        }
        pen.Move(motion.ScreenRelative,prefs,precision);
        Position = pen.Point;
        return true;
    }

    public override void _Draw()
    {
        if (captured) DrawPen(this,precision);
    }

    public static void DrawPen(CanvasItem canvas, bool precision)
    {
        // A split nib stays readable against both the paper lane and ink.
        if (!precision)
        {
            canvas.DrawColoredPolygon(Feather,Ink);
            canvas.DrawLine(new(7,-7),new(25,-25),Colors.White,3,true);
            canvas.DrawLine(new(11,-15),new(14,-21),Gold,2,true);
            canvas.DrawLine(new(11,-11),new(18,-12),Gold,2,true);
        }
        for (int i=0; i<4; i++)
        {
            Vector2 axis = Vector2.Right.Rotated(i * Mathf.Pi / 2);
            canvas.DrawLine(axis*4,axis*13,Ink,4,true);
            canvas.DrawLine(axis*5,axis*12,Colors.White,2,true);
        }
        canvas.DrawCircle(Vector2.Zero,3,Ink);
        canvas.DrawCircle(Vector2.Zero,1.6f,Gold);
    }

    public static void Verify()
    {
        Vector2 center = new(640,360), travel = new(100,100), native = new(103,271);
        var test = new Preferences { SensitivityX = 50, SensitivityY = 150, Precision = 40 };
        var cursor = new MotionState { Point = center };
        cursor.Move(travel,test,false);
        if (cursor.Resolve(native) != native || cursor.Point != center)
            throw new InvalidOperationException("Native cursor used virtual travel.");
        cursor.Requested = true;
        cursor.Move(travel,test,false);
        if (!cursor.Resolve(native).IsEqualApprox(new(690,510)))
            throw new InvalidOperationException("Board cursor gain failed.");
        test.InvertY = true;
        cursor.Move(travel,test,true);
        if (!cursor.Resolve(native).IsEqualApprox(new(710,450)))
            throw new InvalidOperationException("Board precision or inversion failed.");
        test.InvertY = false;
        cursor.Move(travel*20,test,false);
        if (cursor.Resolve(native) != LastPixel)
            throw new InvalidOperationException("Board cursor escaped the bottom edge.");
        cursor.Move(travel*-30,test,false);
        if (cursor.Resolve(native) != Vector2.Zero)
            throw new InvalidOperationException("Board cursor escaped the top edge.");
        test.SensitivityX = test.SensitivityY = 25;
        test.Precision = 50;
        for (int i=0; i<8; i++) cursor.Move(Vector2.One,test,true);
        if (cursor.Resolve(native) != Vector2.One)
            throw new InvalidOperationException("Small mouse movements lost fractional travel.");
        cursor.Requested = false;
        if (cursor.Resolve(native) != native)
            throw new InvalidOperationException("Menu did not regain the native cursor.");
        var gate = new FocusGate();
        gate.Leave();
        if (!gate.BlockPress(1)) throw new InvalidOperationException("Inactive input was accepted.");
        gate.Return(100);
        if (!gate.BlockPress(101) || gate.BlockPress(300))
            throw new InvalidOperationException("Pointer focus guard failed.");
    }
}
