// 设置窗口：顶部实时预览 + 左侧导航 + 右侧内容。slate 中性色 + 单一绿色强调，深浅色跟随系统。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using Timer = System.Windows.Forms.Timer;

class Palette
{
    public Color Bg, Surface, SurfaceAlt, Border, BorderStrong, Text, Muted, Accent, AccentText, Track, Success, Warning, Danger;

    static Color H(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }

    public static readonly Palette Dark = new Palette
    {
        Bg = H(0x0B1120), Surface = H(0x131B2C), SurfaceAlt = H(0x1B2437), Border = H(0x243047), BorderStrong = H(0x334155),
        Text = H(0xF1F5F9), Muted = H(0x94A3B8), Accent = H(0x22C55E), AccentText = H(0x052E16), Track = H(0x2A3650),
        Success = H(0x4ADE80), Warning = H(0xFBBF24), Danger = H(0xF87171)
    };

    public static readonly Palette Light = new Palette
    {
        Bg = H(0xF1F5F9), Surface = H(0xFFFFFF), SurfaceAlt = H(0xF8FAFC), Border = H(0xE2E8F0), BorderStrong = H(0xCBD5E1),
        Text = H(0x0F172A), Muted = H(0x475569), Accent = H(0x15803D), AccentText = H(0xFFFFFF), Track = H(0xE2E8F0),
        Success = H(0x15803D), Warning = H(0xB45309), Danger = H(0xB91C1C)
    };
}

static class UI
{
    public static float K = 1f;
    public static bool Dark = true;
    public static Palette P = Palette.Dark;
    static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
    static string mono;

    public static int S(float v) { return (int)Math.Round(v * K); }
    public static float F(float v) { return v * K; }

    // mode: "" 跟随系统, "dark", "light"
    public static void ApplyTheme(string mode)
    {
        Dark = mode == "dark" || (mode != "light" && !RegFlag("AppsUseLightTheme"));
        P = Dark ? Palette.Dark : Palette.Light;
    }

    static bool RegFlag(string name)
    {
        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
        {
            object v = k == null ? null : k.GetValue(name);
            return !(v is int) || (int)v != 0;
        }
    }

    public static Font Font(float pt, FontStyle style = FontStyle.Regular) { return Get(L.UiFamily, pt, style); }

    // 等宽字体只用于代码和数值（币种代码、颜色值、刷新秒数）
    public static Font Mono(float pt, FontStyle style = FontStyle.Regular)
    {
        if (mono == null)
            using (var f = new Font("Cascadia Mono", 10))
                mono = f.Name == "Cascadia Mono" ? "Cascadia Mono" : "Consolas";
        return Get(mono, pt, style);
    }

    static Font Get(string family, float pt, FontStyle style)
    {
        string key = family + "|" + pt + "|" + (int)style;
        Font f;
        if (!fonts.TryGetValue(key, out f)) fonts[key] = f = new Font(family, pt, style, GraphicsUnit.Point);
        return f;
    }

    public static Color Mix(Color a, Color b, double t)
    {
        return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static void FillRound(Graphics g, RectangleF r, float radius, Color fill, Color border, float borderW)
    {
        using (var path = Round(r, radius))
        {
            using (var b = new SolidBrush(fill)) g.FillPath(b, path);
            if (borderW > 0) using (var pen = new Pen(border, borderW)) g.DrawPath(pen, path);
        }
    }

    public static void Text(Graphics g, string s, Font f, Color c, Rectangle r, TextFormatFlags flags)
    {
        TextRenderer.DrawText(g, s, f, r, c, flags | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }

    public static Label Label(string text, Font font, Color color)
    {
        return new Label { Text = text, Font = font, ForeColor = color, AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleLeft };
    }

    // 线性图标：统一 1.6px 圆头描边，坐标按 0..1 归一化
    public static void Icon(Graphics g, string name, RectangleF r, Color c, Color bg)
    {
        Func<float, float, PointF> p = (x, y) => new PointF(r.X + x * r.Width, r.Y + y * r.Height);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var pen = new Pen(c, F(1.6f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        using (var br = new SolidBrush(c))
        {
            float d = r.Width;
            switch (name)
            {
                case "data":
                    g.DrawLines(pen, new[] { p(0.08f, 0.78f), p(0.36f, 0.46f), p(0.58f, 0.64f), p(0.92f, 0.24f) });
                    g.DrawLines(pen, new[] { p(0.7f, 0.24f), p(0.92f, 0.24f), p(0.92f, 0.46f) });
                    break;
                case "look":
                    g.DrawEllipse(pen, r.X + d * 0.1f, r.Y + d * 0.1f, d * 0.8f, d * 0.8f);
                    foreach (var q in new[] { p(0.34f, 0.4f), p(0.58f, 0.3f), p(0.68f, 0.56f) })
                        g.FillEllipse(br, q.X - d * 0.07f, q.Y - d * 0.07f, d * 0.14f, d * 0.14f);
                    break;
                case "behavior":
                    g.DrawLine(pen, p(0.08f, 0.3f), p(0.92f, 0.3f));
                    g.DrawLine(pen, p(0.08f, 0.7f), p(0.92f, 0.7f));
                    foreach (var q in new[] { p(0.32f, 0.3f), p(0.66f, 0.7f) })
                        using (var b2 = new SolidBrush(bg))
                        {
                            g.FillEllipse(b2, q.X - d * 0.13f, q.Y - d * 0.13f, d * 0.26f, d * 0.26f);
                            g.DrawEllipse(pen, q.X - d * 0.13f, q.Y - d * 0.13f, d * 0.26f, d * 0.26f);
                        }
                    break;
                case "sun":
                    g.DrawEllipse(pen, r.X + d * 0.3f, r.Y + d * 0.3f, d * 0.4f, d * 0.4f);
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * Math.PI / 4;
                        float cx = (float)Math.Cos(a), cy = (float)Math.Sin(a);
                        g.DrawLine(pen, p(0.5f + cx * 0.32f, 0.5f + cy * 0.32f), p(0.5f + cx * 0.46f, 0.5f + cy * 0.46f));
                    }
                    break;
                case "moon":
                    using (var path = new GraphicsPath())
                    {
                        path.AddEllipse(r.X + d * 0.14f, r.Y + d * 0.14f, d * 0.72f, d * 0.72f);
                        using (var cut = new GraphicsPath())
                        {
                            cut.AddEllipse(r.X + d * 0.36f, r.Y + d * 0.02f, d * 0.62f, d * 0.62f);
                            var region = new Region(path);
                            region.Exclude(cut);
                            g.FillRegion(br, region);
                            region.Dispose();
                        }
                    }
                    break;
                case "close":
                    g.DrawLine(pen, p(0.28f, 0.28f), p(0.72f, 0.72f));
                    g.DrawLine(pen, p(0.72f, 0.28f), p(0.28f, 0.72f));
                    break;
                case "grip":
                    foreach (float y in new[] { 0.26f, 0.5f, 0.74f })
                        foreach (float x in new[] { 0.36f, 0.64f })
                            g.FillEllipse(br, p(x, y).X - d * 0.08f, p(x, y).Y - d * 0.08f, d * 0.16f, d * 0.16f);
                    break;
                case "status": // 脉搏线：连接状态
                    g.DrawLines(pen, new[] { p(0.04f, 0.52f), p(0.28f, 0.52f), p(0.4f, 0.2f), p(0.58f, 0.84f), p(0.7f, 0.52f), p(0.96f, 0.52f) });
                    break;
                case "link":
                    g.DrawLine(pen, p(0.28f, 0.72f), p(0.72f, 0.28f));
                    g.DrawLines(pen, new[] { p(0.36f, 0.28f), p(0.72f, 0.28f), p(0.72f, 0.64f) });
                    break;
            }
        }
    }
}

// ───────────────────────── 自绘控件 ─────────────────────────
abstract class ThemedControl : Control
{
    protected bool Hovered, Pressed;

    protected ThemedControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
    }

    protected static Palette P { get { return UI.P; } }

    protected override void OnMouseEnter(EventArgs e) { Hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { Hovered = false; Pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { Pressed = true; if (CanFocus) Focus(); Invalidate(); }
        base.OnMouseDown(e);
    }
    protected override void OnMouseUp(MouseEventArgs e) { Pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    protected Graphics Prepare(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        return g;
    }

    // 只在键盘操作时显示焦点环
    protected void DrawFocus(Graphics g, RectangleF r, float radius)
    {
        if (!Focused || !ShowFocusCues) return;
        using (var pen = new Pen(Color.FromArgb(200, P.Accent), UI.F(2)))
        using (var path = UI.Round(RectangleF.Inflate(r, -UI.F(1), -UI.F(1)), radius))
            g.DrawPath(pen, path);
    }
}

class Toggle : ThemedControl
{
    bool on;
    public event EventHandler CheckedChanged;

    public Toggle(bool value)
    {
        on = value;
        Size = new Size(UI.S(44), UI.S(26));
        SetStyle(ControlStyles.StandardDoubleClick, false);
    }

    public bool Checked
    {
        get { return on; }
        set { if (on == value) return; on = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); }
    }

    public void SetSilently(bool value) { on = value; Invalidate(); }

    protected override void OnClick(EventArgs e) { if (Enabled) Checked = !Checked; base.OnClick(e); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { Checked = !Checked; e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        float h = UI.F(20), w = UI.F(36);
        var track = new RectangleF((Width - w) / 2, (Height - h) / 2, w, h);
        Color fill = on ? P.Accent : Hovered ? UI.Mix(P.Track, P.Muted, 0.25) : P.Track;
        if (!Enabled) fill = UI.Mix(fill, BackColor, 0.55);
        UI.FillRound(g, track, h / 2, fill, fill, 0);
        float knob = h - UI.F(6);
        float x = on ? track.Right - knob - UI.F(3) : track.X + UI.F(3);
        using (var b = new SolidBrush(on ? Color.White : P.Surface)) g.FillEllipse(b, x, track.Y + UI.F(3), knob, knob);
        if (!on) using (var pen = new Pen(P.BorderStrong, UI.F(1))) g.DrawEllipse(pen, x, track.Y + UI.F(3), knob, knob);
        DrawFocus(g, new RectangleF(0, 0, Width, Height), h / 2);
    }
}

class Slider : ThemedControl
{
    readonly int min, max;
    int val;
    public event EventHandler ValueChanged;

    public Slider(int minimum, int maximum, int value)
    {
        min = minimum; max = maximum; val = Math.Max(min, Math.Min(max, value));
        Size = new Size(UI.S(180), UI.S(30));
    }

    public int Value
    {
        get { return val; }
        set
        {
            int c = Math.Max(min, Math.Min(max, value));
            if (c == val) return;
            val = c;
            Invalidate();
            if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }
    }

    protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Left: case Keys.Down: Value -= 1; e.Handled = true; break;
            case Keys.Right: case Keys.Up: Value += 1; e.Handled = true; break;
            case Keys.PageDown: Value -= 10; e.Handled = true; break;
            case Keys.PageUp: Value += 10; e.Handled = true; break;
        }
        base.OnKeyDown(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e) { Value += Math.Sign(e.Delta); base.OnMouseWheel(e); }

    RectangleF Track { get { return new RectangleF(UI.F(9), Height / 2f - UI.F(2), Width - UI.F(18), UI.F(4)); } }

    void SetFromMouse(int x)
    {
        var t = Track;
        double f = Math.Max(0, Math.Min(1, (x - t.X) / t.Width));
        Value = (int)Math.Round(min + f * (max - min));
    }

    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) SetFromMouse(e.X); }
    protected override void OnMouseMove(MouseEventArgs e) { if (Pressed) SetFromMouse(e.X); base.OnMouseMove(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        var track = Track;
        float t = max == min ? 0 : (val - min) / (float)(max - min);
        UI.FillRound(g, track, track.Height / 2, P.Track, P.Track, 0);
        UI.FillRound(g, new RectangleF(track.X, track.Y, Math.Max(track.Height, track.Width * t), track.Height), track.Height / 2, P.Accent, P.Accent, 0);
        float r = UI.F(Pressed ? 8 : Hovered ? 7.5f : 7);
        float cx = track.X + track.Width * t, cy = Height / 2f;
        using (var b = new SolidBrush(P.Surface)) g.FillEllipse(b, cx - r, cy - r, 2 * r, 2 * r);
        using (var pen = new Pen(P.Accent, UI.F(2.5f))) g.DrawEllipse(pen, cx - r, cy - r, 2 * r, 2 * r);
        if (Focused && ShowFocusCues)
            using (var pen = new Pen(Color.FromArgb(120, P.Accent), UI.F(2))) g.DrawEllipse(pen, cx - r - UI.F(3), cy - r - UI.F(3), 2 * r + UI.F(6), 2 * r + UI.F(6));
    }
}

class Segmented : ThemedControl
{
    readonly string[] items;
    int selected, hover = -1;
    public event EventHandler SelectedIndexChanged;

    public Segmented(string[] items, int selected)
    {
        this.items = items;
        this.selected = selected;
        Size = new Size(UI.S(160), UI.S(32));
    }

    public int SelectedIndex
    {
        get { return selected; }
        set
        {
            int c = Math.Max(0, Math.Min(items.Length - 1, value));
            if (c == selected) return;
            selected = c;
            Invalidate();
            if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
        }
    }

    protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Left) { SelectedIndex--; e.Handled = true; }
        else if (e.KeyCode == Keys.Right) { SelectedIndex++; e.Handled = true; }
        base.OnKeyDown(e);
    }

    int IndexAt(int x) { return Math.Max(0, Math.Min(items.Length - 1, x * items.Length / Math.Max(1, Width))); }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int i = IndexAt(e.X);
        if (i != hover) { hover = i; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e) { hover = -1; base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) SelectedIndex = IndexAt(e.X); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        var outer = new RectangleF(UI.F(0.5f), UI.F(0.5f), Width - UI.F(1.5f), Height - UI.F(1.5f));
        UI.FillRound(g, outer, UI.F(8), P.SurfaceAlt, P.Border, UI.F(1));
        float w = outer.Width / items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            var cell = new RectangleF(outer.X + i * w, outer.Y, w, outer.Height);
            if (i == selected || i == hover)
            {
                var pill = RectangleF.Inflate(cell, -UI.F(3), -UI.F(3));
                Color c = i == selected ? P.Accent : P.Track;
                UI.FillRound(g, pill, UI.F(6), c, c, 0);
            }
            UI.Text(g, items[i], UI.Font(9f, i == selected ? FontStyle.Bold : FontStyle.Regular),
                i == selected ? P.AccentText : P.Text, Rectangle.Round(cell), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        DrawFocus(g, outer, UI.F(8));
    }
}

class FlatButton : ThemedControl
{
    public bool Primary, Danger;
    public string IconName; // 只有图标的按钮

    public FlatButton(string text)
    {
        Text = text;
        Font = UI.Font(9.5f);
        Size = new Size(TextRenderer.MeasureText(text, Font).Width + UI.S(28), UI.S(34));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        var r = new RectangleF(UI.F(0.5f), UI.F(0.5f), Width - UI.F(1.5f), Height - UI.F(1.5f));
        Color fill = Primary ? P.Accent : P.SurfaceAlt;
        if (Pressed) fill = UI.Mix(fill, P.Text, 0.12);
        else if (Hovered) fill = Primary ? UI.Mix(fill, P.Surface, 0.15) : Danger ? UI.Mix(P.SurfaceAlt, P.Danger, 0.15) : P.Track;
        Color text = Primary ? P.AccentText : Danger ? P.Danger : P.Text;
        UI.FillRound(g, r, UI.F(8), fill, Danger ? UI.Mix(P.Border, P.Danger, 0.45) : P.Border, Primary ? 0 : UI.F(1));
        if (IconName != null)
        {
            float d = UI.F(16);
            UI.Icon(g, IconName, new RectangleF((Width - d) / 2, (Height - d) / 2, d, d), text, fill);
        }
        else
            UI.Text(g, Text, Primary ? UI.Font(9.5f, FontStyle.Bold) : Font, text, Rectangle.Round(r), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        DrawFocus(g, r, UI.F(8));
    }
}

// 带圆角边框的单行输入框（原生占位提示 + 右侧计数）
class InputBox : Panel
{
    public readonly TextBox Box = new TextBox { BorderStyle = BorderStyle.None };
    public string Counter;
    readonly string cue;

    public InputBox(string placeholder)
    {
        cue = placeholder;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        Box.Font = UI.Font(10f);
        Box.BackColor = UI.P.SurfaceAlt;
        Box.ForeColor = UI.P.Text;
        Box.GotFocus += delegate { Invalidate(); };
        Box.LostFocus += delegate { Invalidate(); };
        Box.HandleCreated += delegate { Native.SendMessage(Box.Handle, 0x1501 /*EM_SETCUEBANNER*/, new IntPtr(1), cue); };
        Controls.Add(Box);
        Cursor = Cursors.IBeam;
        Click += delegate { Box.Focus(); };
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int h = Box.PreferredHeight;
        Box.SetBounds(UI.S(12), (Height - h) / 2, Width - UI.S(70), h);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        bool f = Box.Focused;
        UI.FillRound(g, new RectangleF(UI.F(0.5f), UI.F(0.5f), Width - UI.F(1.5f), Height - UI.F(1.5f)), UI.F(8),
            UI.P.SurfaceAlt, f ? UI.P.Accent : UI.P.BorderStrong, UI.F(f ? 1.5f : 1));
        if (Counter != null)
            UI.Text(g, Counter, UI.Mono(9f), UI.P.Muted, new Rectangle(0, 0, Width - UI.S(12), Height), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }
}

class ColorSwatch : ThemedControl
{
    Color color;

    public ColorSwatch(Color c) { color = c; Size = new Size(UI.S(132), UI.S(32)); }

    public Color Value { get { return color; } set { color = value; Invalidate(); } }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        var r = new RectangleF(UI.F(0.5f), UI.F(0.5f), Width - UI.F(1.5f), Height - UI.F(1.5f));
        UI.FillRound(g, r, UI.F(8), Hovered ? P.Track : P.SurfaceAlt, P.Border, UI.F(1));
        float d = Height - UI.F(12);
        UI.FillRound(g, new RectangleF(UI.F(6), UI.F(6), d, d), UI.F(5), color, P.BorderStrong, UI.F(1));
        string hex = "#" + color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");
        UI.Text(g, hex, UI.Mono(9.5f), P.Text, new Rectangle((int)(d + UI.F(14)), 0, Width - (int)(d + UI.F(14)), Height),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        DrawFocus(g, r, UI.F(8));
    }
}

// 状态徽章：彩色圆点 + 文字
class Pill : ThemedControl
{
    int kind; // 0 中性, 1 正常, 2 警告, 3 错误

    public Pill() { Cursor = Cursors.Default; TabStop = false; Height = UI.S(26); }

    public void Set(string text, int k)
    {
        Text = text;
        kind = k;
        Width = TextRenderer.MeasureText(text, UI.Font(9f, FontStyle.Bold)).Width + UI.S(34);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        Color c = kind == 1 ? P.Success : kind == 2 ? P.Warning : kind == 3 ? P.Danger : P.Muted;
        var r = new RectangleF(0, 0, Width - 1, Height - 1);
        UI.FillRound(g, r, r.Height / 2, UI.Mix(BackColor, c, UI.Dark ? 0.16 : 0.1), UI.Mix(BackColor, c, 0.4), UI.F(1));
        float d = UI.F(7);
        using (var b = new SolidBrush(c)) g.FillEllipse(b, UI.F(11), (Height - d) / 2, d, d);
        UI.Text(g, Text, UI.Font(9f, FontStyle.Bold), kind == 0 ? P.Muted : P.Text,
            new Rectangle(UI.S(24), 0, Width - UI.S(28), Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }
}

// 预览：一段模拟任务栏，把小窗当前的样子按真实大小画上去
class PreviewBox : ThemedControl
{
    public Func<Bitmap> Source;

    public PreviewBox() { Cursor = Cursors.Default; TabStop = false; }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        var r = new RectangleF(UI.F(0.5f), UI.F(0.5f), Width - UI.F(1.5f), Height - UI.F(1.5f));
        // 底色跟随设置窗口的深浅色
        bool light = !UI.Dark;
        Color bar = light ? Color.FromArgb(226, 232, 240) : Color.FromArgb(28, 28, 28);
        using (var path = UI.Round(r, UI.F(12)))
        {
            using (var b = new SolidBrush(bar)) g.FillPath(b, path);
            var bmp = Source == null ? null : Source();
            if (bmp != null)
                using (bmp)
                {
                    g.SetClip(path);
                    g.DrawImageUnscaled(bmp, UI.S(14), (Height - bmp.Height) / 2);
                    g.ResetClip();
                }
            using (var pen = new Pen(P.Border, UI.F(1))) g.DrawPath(pen, path);
        }
        UI.Text(g, L.T("preview"), UI.Font(8.5f), light ? Color.FromArgb(100, 100, 100) : Color.FromArgb(140, 140, 140),
            new Rectangle(0, 0, Width - UI.S(16), Height), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }
}

// 左侧导航
class NavList : ThemedControl
{
    readonly string[] icons, texts;
    int selected, hover = -1;
    public event EventHandler SelectedIndexChanged;

    public NavList(string[] icons, string[] texts) { this.icons = icons; this.texts = texts; }

    public int SelectedIndex
    {
        get { return selected; }
        set
        {
            int c = Math.Max(0, Math.Min(texts.Length - 1, value));
            if (c == selected) return;
            selected = c;
            Invalidate();
            if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
        }
    }

    int ItemH { get { return UI.S(42); } }
    int IndexAt(int y) { int i = y / (ItemH + UI.S(4)); return i < texts.Length ? i : -1; }

    protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Up) { SelectedIndex--; e.Handled = true; }
        else if (e.KeyCode == Keys.Down) { SelectedIndex++; e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int i = IndexAt(e.Y);
        if (i != hover) { hover = i; Cursor = i >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e) { hover = -1; base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        int i = IndexAt(e.Y);
        if (e.Button == MouseButtons.Left && i >= 0) SelectedIndex = i;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        for (int i = 0; i < texts.Length; i++)
        {
            var r = new RectangleF(UI.F(0.5f), i * (ItemH + UI.S(4)) + UI.F(0.5f), Width - UI.F(1.5f), ItemH - UI.F(1));
            bool sel = i == selected, hov = i == hover;
            // 每一项都有底和边框，一眼能看出可以点；悬停加深，选中用强调色
            Color fill = sel ? UI.Mix(BackColor, P.Accent, UI.Dark ? 0.16 : 0.12) : hov ? P.SurfaceAlt : UI.Mix(BackColor, P.Surface, 0.55);
            Color border = sel ? UI.Mix(P.Border, P.Accent, 0.55) : hov ? P.BorderStrong : P.Border;
            UI.FillRound(g, r, UI.F(8), fill, border, UI.F(1));
            Color c = sel ? P.Accent : hov ? P.Text : P.Muted;
            float d = UI.F(18);
            UI.Icon(g, icons[i], new RectangleF(r.X + UI.F(14), r.Y + (r.Height - d) / 2, d, d), c, fill);
            UI.Text(g, texts[i], UI.Font(10f, sel ? FontStyle.Bold : FontStyle.Regular), sel || hov ? P.Text : P.Muted,
                new Rectangle((int)(r.X + UI.F(44)), (int)r.Y, (int)(r.Width - UI.F(48)), (int)r.Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }
        if (Focused && ShowFocusCues) DrawFocus(g, new RectangleF(0, selected * (ItemH + UI.S(4)), Width, ItemH), UI.F(8));
    }
}

// 底部署名链接
class LinkText : ThemedControl
{
    readonly string url;

    public LinkText(string text, string url)
    {
        this.url = url;
        Text = text;
        TabStop = true;
        Size = new Size(TextRenderer.MeasureText(text, UI.Font(9f)).Width + UI.S(22), UI.S(24));
    }

    protected override void OnClick(EventArgs e)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        base.OnClick(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        Color c = Hovered ? P.Accent : P.Muted;
        var f = UI.Font(9f, Hovered ? FontStyle.Underline : FontStyle.Regular);
        int tw = TextRenderer.MeasureText(Text, f).Width;
        UI.Text(g, Text, f, c, new Rectangle(0, 0, tw + UI.S(4), Height), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        float d = UI.F(12);
        UI.Icon(g, "link", new RectangleF(tw + UI.F(6), (Height - d) / 2, d, d), c, BackColor);
        DrawFocus(g, new RectangleF(0, 0, Width, Height), UI.F(4));
    }
}

// 币对标签板：一个币对一个标签。按住约 150ms 后可拖动排序；点「合约/现货」切换；点 × 删除。
// 键盘：←/→ 选中，Ctrl+←/→ 移动，空格切换市场，Delete 删除。
class SymbolBoard : ThemedControl
{
    const int HoldMs = 150;
    public readonly List<Pair> Items;
    public bool PerpAvailable = true;
    public Func<string, int> StateOf;
    public Func<string, string> TipOf;
    public event EventHandler Changed;
    readonly ToolTip tip = new ToolTip();

    struct Chip { public RectangleF Body, Badge, Close; }
    Chip[] chips = new Chip[0];
    int hoverIdx = -1, hoverPart = -1, focusIdx;
    int pressIdx = -1, pressPart = -1, insertAt = -1;
    bool dragging;
    Point pressPt, dragPt;
    readonly Timer hold = new Timer { Interval = HoldMs };

    public SymbolBoard(List<Pair> items)
    {
        Items = items;
        Cursor = Cursors.Default;
        SetStyle(ControlStyles.StandardDoubleClick, false);
        hold.Tick += delegate
        {
            hold.Stop();
            if (pressIdx < 0) return;
            dragging = true;
            dragPt = PointToClient(MousePosition);
            Capture = true;
            Cursor = Cursors.SizeAll;
            Invalidate();
        };
    }

    void Raise() { if (Changed != null) Changed(this, EventArgs.Empty); }

    float ChipH { get { return UI.F(32); } }

    // 按给定顺序把标签排成自动换行的流式布局
    Chip[] LayoutChips(IList<Pair> order)
    {
        var res = new Chip[order.Count];
        float x = 0, y = 0, gap = UI.F(8), h = ChipH;
        for (int i = 0; i < order.Count; i++)
        {
            var p = order[i];
            float name = TextRenderer.MeasureText(p.Base, UI.Mono(9.5f, FontStyle.Bold)).Width;
            float badge = TextRenderer.MeasureText(L.T(p.Perp && PerpAvailable ? "perp" : "spot"), UI.Font(8f)).Width + UI.F(14);
            float w = UI.F(8) + UI.F(10) + UI.F(18) + name + UI.F(8) + badge + UI.F(4) + UI.F(22) + UI.F(4);
            if (x > 0 && x + w > Width) { x = 0; y += h + gap; }
            var body = new RectangleF(x, y, w, h);
            float bx = x + UI.F(8) + UI.F(10) + UI.F(18) + name + UI.F(8);
            res[i] = new Chip
            {
                Body = body,
                Badge = new RectangleF(bx, y + (h - UI.F(20)) / 2, badge, UI.F(20)),
                Close = new RectangleF(body.Right - UI.F(4) - UI.F(22), y + (h - UI.F(22)) / 2, UI.F(22), UI.F(22))
            };
            x += w + gap;
        }
        return res;
    }

    void HitTest(Point pt, out int idx, out int part)
    {
        idx = -1; part = -1;
        for (int i = 0; i < chips.Length; i++)
        {
            if (!chips[i].Body.Contains(pt)) continue;
            idx = i;
            part = chips[i].Close.Contains(pt) ? 2 : chips[i].Badge.Contains(pt) && PerpAvailable ? 1 : 0;
            return;
        }
    }

    // 拖动时：被拖的标签放到哪个位置
    int InsertIndex(Point pt)
    {
        var rest = Items.Where((p, i) => i != pressIdx).ToList();
        var lay = LayoutChips(rest);
        int at = 0;
        for (int i = 0; i < lay.Length; i++)
        {
            var b = lay[i].Body;
            bool before = pt.Y > b.Bottom || (pt.Y >= b.Top && pt.X > b.X + b.Width / 2);
            if (before) at = i + 1;
        }
        return at;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (dragging)
        {
            dragPt = e.Location;
            insertAt = InsertIndex(e.Location);
            Invalidate();
        }
        else
        {
            if (pressIdx >= 0 && (Math.Abs(e.X - pressPt.X) > 6 || Math.Abs(e.Y - pressPt.Y) > 6)) { hold.Stop(); pressIdx = -1; }
            int i, part;
            HitTest(e.Location, out i, out part);
            if (i != hoverIdx || part != hoverPart)
            {
                if (i != hoverIdx) tip.SetToolTip(this, i >= 0 && TipOf != null ? TipOf(Items[i].Base) : null);
                hoverIdx = i; hoverPart = part;
                Cursor = part == 1 || part == 2 ? Cursors.Hand : i >= 0 ? Cursors.SizeAll : Cursors.Default;
                Invalidate();
            }
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e) { hoverIdx = -1; hoverPart = -1; base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        HitTest(e.Location, out pressIdx, out pressPart);
        pressPt = e.Location;
        if (pressIdx >= 0) focusIdx = pressIdx;
        if (pressIdx >= 0 && pressPart == 0) hold.Start();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        hold.Stop();
        if (dragging)
        {
            dragging = false;
            Capture = false;
            Cursor = Cursors.Default;
            if (insertAt >= 0 && pressIdx >= 0)
            {
                var p = Items[pressIdx];
                Items.RemoveAt(pressIdx);
                Items.Insert(Math.Min(insertAt, Items.Count), p);
                focusIdx = Items.IndexOf(p);
                Raise();
            }
        }
        else if (pressIdx >= 0)
        {
            int i, part;
            HitTest(e.Location, out i, out part);
            if (i == pressIdx && part == pressPart)
            {
                if (part == 1) { Items[i].Perp = !Items[i].Perp; Raise(); }
                else if (part == 2) { Items.RemoveAt(i); focusIdx = Math.Min(focusIdx, Items.Count - 1); Raise(); }
            }
        }
        pressIdx = -1; insertAt = -1;
        Invalidate();
    }

    protected override bool IsInputKey(Keys k)
    {
        Keys code = k & Keys.KeyCode;
        return code == Keys.Left || code == Keys.Right || base.IsInputKey(k);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (Items.Count > 0)
        {
            focusIdx = Math.Max(0, Math.Min(Items.Count - 1, focusIdx));
            int dir = e.KeyCode == Keys.Left ? -1 : e.KeyCode == Keys.Right ? 1 : 0;
            if (dir != 0 && e.Control)
            {
                int to = focusIdx + dir;
                if (to >= 0 && to < Items.Count)
                {
                    var p = Items[focusIdx]; Items[focusIdx] = Items[to]; Items[to] = p;
                    focusIdx = to; Raise();
                }
                e.Handled = true;
            }
            else if (dir != 0) { focusIdx = Math.Max(0, Math.Min(Items.Count - 1, focusIdx + dir)); e.Handled = true; }
            else if (e.KeyCode == Keys.Space && PerpAvailable) { Items[focusIdx].Perp = !Items[focusIdx].Perp; Raise(); e.Handled = true; }
            else if (e.KeyCode == Keys.Delete || e.KeyCode == Keys.Back) { Items.RemoveAt(focusIdx); focusIdx = Math.Max(0, focusIdx - 1); Raise(); e.Handled = true; }
            Invalidate();
        }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        if (Items.Count == 0)
        {
            UI.Text(g, L.T("pairEmpty"), UI.Font(9f), P.Muted, new Rectangle(0, 0, Width, (int)ChipH), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            chips = new Chip[0];
            return;
        }
        chips = LayoutChips(Items);
        if (dragging && pressIdx >= 0)
        {
            // 预览重排：其余标签让出位置，被拖的标签跟着鼠标走
            var order = Items.Where((p, i) => i != pressIdx).ToList();
            var dragged = Items[pressIdx];
            order.Insert(Math.Min(Math.Max(0, insertAt), order.Count), dragged);
            var lay = LayoutChips(order);
            for (int i = 0; i < order.Count; i++)
            {
                if (order[i] == dragged)
                {
                    using (var pen = new Pen(P.BorderStrong, UI.F(1.2f)) { DashStyle = DashStyle.Dash })
                    using (var path = UI.Round(lay[i].Body, UI.F(8)))
                        g.DrawPath(pen, path);
                }
                else DrawChip(g, order[i], lay[i], false, false, -1);
            }
            var c = chips[pressIdx];
            float dx = dragPt.X - pressPt.X, dy = dragPt.Y - pressPt.Y;
            var lifted = new Chip
            {
                Body = Shift(c.Body, dx, dy), Badge = Shift(c.Badge, dx, dy), Close = Shift(c.Close, dx, dy)
            };
            UI.FillRound(g, Shift(lifted.Body, 0, UI.F(4)), UI.F(8), Color.FromArgb(UI.Dark ? 90 : 40, 0, 0, 0), Color.Empty, 0);
            DrawChip(g, dragged, lifted, true, false, -1);
            return;
        }
        for (int i = 0; i < Items.Count; i++)
            DrawChip(g, Items[i], chips[i], false, Focused && ShowFocusCues && i == focusIdx, i == hoverIdx ? hoverPart : -1);
    }

    static RectangleF Shift(RectangleF r, float dx, float dy) { r.Offset(dx, dy); return r; }

    void DrawChip(Graphics g, Pair p, Chip c, bool lifted, bool focused, int hoverPart)
    {
        Color border = lifted || focused ? P.Accent : hoverPart >= 0 ? UI.Mix(P.BorderStrong, P.Muted, 0.4) : P.BorderStrong;
        UI.FillRound(g, c.Body, UI.F(8), lifted ? P.Surface : P.SurfaceAlt, border, UI.F(lifted || focused ? 1.5f : 1));
        float x = c.Body.X + UI.F(8), cy = c.Body.Y + c.Body.Height / 2;
        UI.Icon(g, "grip", new RectangleF(x, cy - UI.F(7), UI.F(10), UI.F(14)), P.Muted, P.SurfaceAlt);
        x += UI.F(14);
        int st = StateOf == null ? 0 : StateOf(p.Base);
        float dot = UI.F(7);
        using (var b = new SolidBrush(st == 1 ? P.Success : st == 3 ? P.Danger : P.BorderStrong)) g.FillEllipse(b, x, cy - dot / 2, dot, dot);
        x += UI.F(14);
        UI.Text(g, p.Base, UI.Mono(9.5f, FontStyle.Bold), P.Text, new Rectangle((int)x, (int)c.Body.Y, (int)(c.Badge.X - x), (int)c.Body.Height),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        bool perp = p.Perp && PerpAvailable;
        Color badgeFill = perp ? UI.Mix(P.SurfaceAlt, P.Accent, hoverPart == 1 ? 0.3 : 0.18) : hoverPart == 1 ? P.BorderStrong : P.Track;
        UI.FillRound(g, c.Badge, c.Badge.Height / 2, badgeFill, badgeFill, 0);
        UI.Text(g, L.T(perp ? "perp" : "spot"), UI.Font(8f, FontStyle.Bold), perp ? P.Accent : PerpAvailable ? P.Text : P.Muted,
            Rectangle.Round(c.Badge), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        if (hoverPart == 2) UI.FillRound(g, c.Close, UI.F(6), UI.Mix(P.SurfaceAlt, P.Danger, 0.18), Color.Empty, 0);
        float d = UI.F(14);
        UI.Icon(g, "close", new RectangleF(c.Close.X + (c.Close.Width - d) / 2, c.Close.Y + (c.Close.Height - d) / 2, d, d),
            hoverPart == 2 ? P.Danger : P.Muted, P.SurfaceAlt);
    }

    protected override void Dispose(bool disposing) { if (disposing) { hold.Dispose(); tip.Dispose(); } base.Dispose(disposing); }
}

// 取色区：色相/明暗方块 + 色相条 + 两排常用色
class ColorPicker : ThemedControl
{
    static readonly int[] Presets =
    {
        0xFFFFFF, 0xD7D7D7, 0x94A3B8, 0x64748B, 0x334155, 0x202020, 0x0B1120, 0x000000, 0xFBBF24,
        0x22C55E, 0x2DD4BF, 0x22D3EE, 0x3B82F6, 0xA78BFA, 0xF472B6, 0xF6465D, 0xFB923C, 0xA3E635
    };
    double hue, sat, val;
    int drag; // 1 = 方块，2 = 色相条
    public event EventHandler ColorChanged;

    public ColorPicker(Color c)
    {
        Cursor = Cursors.Cross;
        TabStop = false;
        Size = new Size(UI.S(236) + 2 * Inset, UI.S(228) + 2 * Inset);
        SetColor(c, false);
    }

    public Color Value { get { return FromHsv(hue, sat, val); } }

    public void SetColor(Color c, bool raise)
    {
        double max = Math.Max(c.R, Math.Max(c.G, c.B)) / 255.0, min = Math.Min(c.R, Math.Min(c.G, c.B)) / 255.0, d = max - min;
        if (d > 0) hue = c.GetHue(); // 灰色没有色相，保留原来的，滑块不会乱跳
        sat = max == 0 ? 0 : d / max;
        val = max;
        Invalidate();
        if (raise && ColorChanged != null) ColorChanged(this, EventArgs.Empty);
    }

    static Color FromHsv(double h, double s, double v)
    {
        double c = v * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = v - c, r = 0, g = 0, b = 0;
        int seg = (int)(h / 60) % 6;
        if (seg == 0) { r = c; g = x; } else if (seg == 1) { r = x; g = c; } else if (seg == 2) { g = c; b = x; }
        else if (seg == 3) { g = x; b = c; } else if (seg == 4) { r = x; b = c; } else { r = c; b = x; }
        return Color.FromArgb(255, (int)Math.Round((r + m) * 255), (int)Math.Round((g + m) * 255), (int)Math.Round((b + m) * 255));
    }

    // 四周留出旋钮半径的空白，旋钮拖到边缘时不会被控件边界裁掉
    static int Inset { get { return UI.S(9); } }
    float Inner { get { return Width - 2 * Inset; } }
    RectangleF Sv { get { return new RectangleF(Inset, Inset, Inner, UI.F(140)); } }
    RectangleF HueBar { get { return new RectangleF(Inset, Inset + UI.F(152), Inner, UI.F(14)); } }
    RectangleF Preset(int i)
    {
        float size = UI.F(20), gap = (Inner - 9 * size) / 8f;
        return new RectangleF(Inset + (i % 9) * (size + gap), Inset + UI.F(180) + (i / 9) * (size + UI.F(8)), size, size);
    }

    void Pick(Point p)
    {
        if (drag == 1)
        {
            sat = Math.Max(0, Math.Min(1, (p.X - Sv.X) / Sv.Width));
            val = Math.Max(0, Math.Min(1, 1 - (p.Y - Sv.Y) / Sv.Height));
        }
        else if (drag == 2) hue = Math.Max(0, Math.Min(359.9, (p.X - HueBar.X) / HueBar.Width * 360));
        Invalidate();
        if (ColorChanged != null) ColorChanged(this, EventArgs.Empty);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        drag = Sv.Contains(e.Location) ? 1 : RectangleF.Inflate(HueBar, 0, UI.F(4)).Contains(e.Location) ? 2 : 0;
        if (drag != 0) { Pick(e.Location); return; }
        for (int i = 0; i < Presets.Length; i++)
            if (RectangleF.Inflate(Preset(i), UI.F(3), UI.F(3)).Contains(e.Location))
                SetColor(Color.FromArgb(255, Color.FromArgb(Presets[i])), true);
    }

    protected override void OnMouseMove(MouseEventArgs e) { if (drag != 0) Pick(e.Location); base.OnMouseMove(e); }
    protected override void OnMouseUp(MouseEventArgs e) { drag = 0; base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = Prepare(e);
        // 色相/明暗方块：纯色打底，叠一层"白→透明"的横向渐变和一层"透明→黑"的纵向渐变
        var sv = Sv;
        var wide = RectangleF.Inflate(sv, 1, 1); // 渐变刷比区域大 1px，避免边缘回绕出一条线
        using (var path = UI.Round(sv, UI.F(8)))
        {
            g.SetClip(path);
            using (var b = new SolidBrush(FromHsv(hue, 1, 1))) g.FillRectangle(b, sv);
            using (var b = new LinearGradientBrush(wide, Color.White, Color.FromArgb(0, 255, 255, 255), 0f)) g.FillRectangle(b, sv);
            using (var b = new LinearGradientBrush(wide, Color.FromArgb(0, 0, 0, 0), Color.Black, 90f)) g.FillRectangle(b, sv);
            g.ResetClip();
            using (var pen = new Pen(P.Border, UI.F(1))) g.DrawPath(pen, path);
        }
        Knob(g, sv.X + (float)sat * sv.Width, sv.Y + (float)(1 - val) * sv.Height, Value);

        var hb = HueBar;
        using (var path = UI.Round(hb, hb.Height / 2))
        using (var b = new LinearGradientBrush(RectangleF.Inflate(hb, 1, 1), Color.Red, Color.Red, 0f))
        {
            b.InterpolationColors = new ColorBlend
            {
                Colors = new[] { Color.Red, Color.Yellow, Color.Lime, Color.Cyan, Color.Blue, Color.Magenta, Color.Red },
                Positions = new[] { 0f, 1 / 6f, 2 / 6f, 3 / 6f, 4 / 6f, 5 / 6f, 1f }
            };
            g.FillPath(b, path);
        }
        Knob(g, hb.X + (float)(hue / 360) * hb.Width, hb.Y + hb.Height / 2, FromHsv(hue, 1, 1));

        Color current = Value;
        for (int i = 0; i < Presets.Length; i++)
        {
            Color c = Color.FromArgb(255, Color.FromArgb(Presets[i]));
            var r = Preset(i);
            UI.FillRound(g, r, UI.F(6), c, P.BorderStrong, UI.F(1));
            if (c.ToArgb() == current.ToArgb())
                using (var pen = new Pen(P.Accent, UI.F(2)))
                using (var path = UI.Round(RectangleF.Inflate(r, UI.F(3), UI.F(3)), UI.F(8)))
                    g.DrawPath(pen, path);
        }
    }

    static void Knob(Graphics g, float x, float y, Color fill)
    {
        float r = UI.F(7);
        using (var b = new SolidBrush(fill)) g.FillEllipse(b, x - r, y - r, 2 * r, 2 * r);
        using (var pen = new Pen(Color.FromArgb(120, 0, 0, 0), UI.F(1))) g.DrawEllipse(pen, x - r - UI.F(1), y - r - UI.F(1), 2 * r + UI.F(2), 2 * r + UI.F(2));
        using (var pen = new Pen(Color.White, UI.F(2))) g.DrawEllipse(pen, x - r, y - r, 2 * r, 2 * r);
    }
}

// 取色浮层：点色块弹出，拖动即时生效；点别处或按 Esc 关闭
class ColorPopup : Form
{
    public ColorPopup(Color initial, Action<Color> changed)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = UI.P.Surface;
        KeyPreview = true;
        int pad = UI.S(14), edge = UI.S(5); // 取色区自带 9px 留白，外面再留 5px，合起来和输入框的 14px 对齐
        var picker = new ColorPicker(initial) { Location = new Point(edge, edge), BackColor = UI.P.Surface };
        var hex = new InputBox("#RRGGBB") { BackColor = UI.P.Surface, Bounds = new Rectangle(pad, picker.Bottom + UI.S(3), picker.Width + 2 * edge - 2 * pad, UI.S(34)) };
        hex.Box.Font = UI.Mono(10f);
        hex.Box.MaxLength = 7;
        ClientSize = new Size(picker.Width + 2 * edge, hex.Bottom + pad);
        Controls.Add(picker);
        Controls.Add(hex);

        Action showHex = delegate { Color c = picker.Value; hex.Box.Text = "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); };
        showHex();
        picker.ColorChanged += delegate { showHex(); changed(picker.Value); };
        Action applyHex = delegate
        {
            string t = hex.Box.Text.Trim().TrimStart('#');
            int rgb;
            if (t.Length == 6 && int.TryParse(t, System.Globalization.NumberStyles.HexNumber, null, out rgb))
                picker.SetColor(Color.FromArgb(255, Color.FromArgb(rgb)), true);
            else showHex(); // 不是合法的颜色值，恢复成当前颜色
        };
        hex.Box.KeyDown += (o, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; applyHex(); } };
        hex.Box.Leave += delegate { applyHex(); };
        KeyDown += (o, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        Deactivate += delegate { Close(); };
        Shown += delegate { ActiveControl = null; };
    }

    protected override CreateParams CreateParams
    {
        get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; /* CS_DROPSHADOW */ return cp; }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int round = 2; // Win11 圆角
        Native.DwmSetWindowAttribute(Handle, 33, ref round, 4);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using (var pen = new Pen(UI.P.BorderStrong)) e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }
}

// 内容面板 / 分组底板
class Sheet : Panel
{
    public Sheet()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = UI.P.Surface;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(UI.P.Bg);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        UI.FillRound(g, new RectangleF(UI.F(0.5f), UI.F(0.5f), Width - UI.F(1.5f), Height - UI.F(1.5f)), UI.F(12), UI.P.Surface, UI.P.Border, UI.F(1));
    }

    // 坐标/尺寸都是 96 DPI 设计单位；w/h 为 0 表示保留控件自身尺寸
    public T Add<T>(T c, int x, int y, int w = 0, int h = 0) where T : Control
    {
        c.Location = new Point(UI.S(x), UI.S(y));
        if (w > 0) c.Width = UI.S(w);
        if (h > 0) c.Height = UI.S(h);
        c.BackColor = UI.P.Surface;
        Controls.Add(c);
        return c;
    }

    public Label AddText(string text, int x, int y, int w, int h, Font font, Color color, bool wrap = false)
    {
        var l = UI.Label(text, font, color);
        if (wrap) l.TextAlign = ContentAlignment.TopLeft;
        return Add(l, x, y, w, h);
    }
}

// ───────────────────────── 设置窗口 ─────────────────────────
class SettingsForm : Form
{
    const int LabelW = 112, Col = 132, ColW = 476; // 内容区：标签列 + 控件列
    readonly TickerForm app;
    readonly Settings st;
    readonly Pill status;
    readonly PreviewBox preview;
    readonly SymbolBoard board;
    readonly ToolTip tips = new ToolTip();
    Action refreshHint;

    static Palette P { get { return UI.P; } }

    public SettingsForm(TickerForm app)
    {
        this.app = app;
        st = app.St;
        UI.ApplyTheme(st.Theme);

        Text = L.T("settingsTitle");
        Icon = app.AppIcon;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = P.Bg;
        ForeColor = P.Text;
        Font = UI.Font(9.5f);
        ClientSize = new Size(UI.S(860), UI.S(680));
        DoubleBuffered = true;

        // ── 头部：名称 · 版本 · 状态 ……… 语言 · 主题 ──
        var title = Head(UI.Label(L.T("app"), UI.Font(15f, FontStyle.Bold), P.Text), 24, 16);
        title.AutoSize = true;
        var ver = Head(UI.Label("v" + TickerForm.Version, UI.Mono(9f), P.Muted), 0, 0);
        ver.AutoSize = true;
        ver.Location = new Point(title.Right + UI.S(8), title.Top + title.Height - ver.Height - UI.S(3));
        status = Head(new Pill(), 0, 0);
        status.Location = new Point(ver.Right + UI.S(12), title.Top + (title.Height - status.Height) / 2);
        var sub = Head(UI.Label(L.T("subtitle"), UI.Font(9f), P.Muted), 24, 50);
        sub.AutoSize = true;

        var theme = Head(new FlatButton("") { IconName = UI.Dark ? "sun" : "moon" }, 0, 20);
        theme.Size = new Size(UI.S(34), UI.S(34));
        theme.Left = ClientSize.Width - UI.S(24) - theme.Width;
        theme.AccessibleName = L.T("themeTip");
        tips.SetToolTip(theme, L.T("themeTip"));
        theme.Click += delegate { st.Theme = UI.Dark ? "light" : "dark"; st.Save(); Reopen(); };
        var lang = Head(new Segmented(L.MenuNames, Array.IndexOf(L.MenuCodes, L.Current)), 0, 21);
        lang.Width = UI.S(186);
        lang.Left = theme.Left - UI.S(10) - lang.Width;
        lang.SelectedIndexChanged += delegate { st.Lang = L.MenuCodes[lang.SelectedIndex]; L.Set(st.Lang); st.Save(); app.OnLanguageChanged(); Reopen(); };

        // 主题跟随系统时，设置窗口开着也能实时跟着系统切换深浅色
        if (st.Theme == "")
        {
            UserPreferenceChangedEventHandler onPref = (o, e) =>
            {
                if (e.Category != UserPreferenceCategory.General) return;
                // SystemEvents 可能在别的线程触发，切回界面线程再处理
                app.BeginInvoke((Action)delegate
                {
                    if (IsDisposed || st.Theme != "") return;
                    bool was = UI.Dark;
                    UI.ApplyTheme("");
                    if (UI.Dark != was) Reopen();
                });
            };
            SystemEvents.UserPreferenceChanged += onPref;
            FormClosed += delegate { SystemEvents.UserPreferenceChanged -= onPref; };
        }

        // ── 实时预览 ──
        preview = Head(new PreviewBox(), 24, 84);
        preview.Size = new Size(UI.S(812), UI.S(72));
        preview.Source = app.Snapshot;

        // ── 导航 + 内容 ──
        var nav = Head(new NavList(new[] { "data", "look", "behavior", "status" },
            new[] { L.T("navData"), L.T("navLook"), L.T("navBehavior"), L.T("navStatus") }), 24, 172);
        nav.Size = new Size(UI.S(168), UI.S(180));
        var pages = new[] { NewPage(), NewPage(), NewPage(), NewPage() };
        nav.SelectedIndexChanged += delegate
        {
            for (int i = 0; i < pages.Length; i++) pages[i].Visible = i == nav.SelectedIndex;
            if (nav.SelectedIndex == 3) RunProbes(); // 打开状态页就检测一次
        };

        board = BuildData(pages[0]);
        BuildLook(pages[1]);
        BuildBehavior(pages[2]);
        BuildStatus(pages[3]);

        // ── 底部：署名 ……… 退出 · 完成 ──
        var credit = Head(new LinkText(L.T("credit"), "https://github.com/shigure230/"), 26, 634);
        var done = Head(new FlatButton(L.T("done")) { Primary = true }, 0, 628);
        done.Left = ClientSize.Width - UI.S(24) - done.Width;
        done.Click += delegate { Close(); };
        var quit = Head(new FlatButton(L.T("quit")) { Danger = true }, 0, 628);
        quit.Left = done.Left - UI.S(8) - quit.Width;
        quit.Click += delegate { Application.Exit(); };

        UpdateLive();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int dark = UI.Dark ? 1 : 0;
        Native.DwmSetWindowAttribute(Handle, 20, ref dark, 4); // 标题栏跟随深浅色
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        app.LockChanged = null;
        tips.Dispose();
        base.OnFormClosed(e);
    }

    // 行情刷新后由小窗调用：更新状态徽章、预览、币对状态点
    public void UpdateLive()
    {
        string text;
        int kind;
        app.GetStatus(out text, out kind);
        status.Set(text, kind);
        preview.Invalidate();
        if (board != null) board.Invalidate();
        if (refreshHint != null) refreshHint();
    }

    void Reopen() { app.BeginInvoke((Action)app.ReopenSettings); }

    Sheet NewPage()
    {
        var s = new Sheet { Bounds = new Rectangle(UI.S(208), UI.S(172), UI.S(628), UI.S(436)), Visible = false };
        Controls.Add(s);
        if (Controls.OfType<Sheet>().Count() == 1) s.Visible = true;
        return s;
    }

    T Head<T>(T c, int x, int y) where T : Control
    {
        c.Location = new Point(UI.S(x), UI.S(y));
        c.BackColor = P.Bg;
        Controls.Add(c);
        return c;
    }

    static void Row(Sheet s, string label, int y) { s.AddText(label, 20, y, LabelW, 32, UI.Font(9.5f), P.Text); }

    // ── 行情数据页 ──
    SymbolBoard BuildData(Sheet s)
    {
        var ex = app.Source;
        Row(s, L.T("source"), 20);
        var source = s.Add(new Segmented(Exchange.All.Select(x => x.Name).ToArray(), Array.IndexOf(Exchange.All, ex)), Col, 20, ColW, 32);

        Row(s, L.T("pairs"), 68);
        var input = s.Add(new InputBox(L.T("pairInput")), Col, 66, ColW, 36);
        var items = Pair.ParseList(st.Pairs);
        var hint = s.AddText("", Col + 2, 106, ColW - 2, 34, UI.Font(8.5f), P.Muted, true);
        var b = s.Add(new SymbolBoard(items) { PerpAvailable = ex.HasPerp, StateOf = app.PairState, TipOf = app.PairTip }, Col, 142, ColW, 112);
        bool inputError = false;
        // 提示行优先级：输入错误 > 取数问题（没有这个币对 / 地区受限 / 连不上）> 使用说明
        Action showHint = delegate
        {
            inputError = false;
            string issue = app.IssueSummary();
            hint.ForeColor = issue != null ? P.Danger : P.Muted;
            hint.Text = issue ?? (app.Source.HasPerp ? L.T("pairHint") : L.F("spotOnly", app.Source.Name));
            input.Counter = b.Items.Count + "/" + Pair.Max;
            input.Invalidate();
        };
        Action<string> showError = msg => { inputError = true; hint.ForeColor = P.Danger; hint.Text = msg; };
        refreshHint = delegate { if (!inputError) showHint(); };
        Action commit = delegate { st.Pairs = Pair.Join(b.Items); app.ApplySettings(false); showHint(); b.Invalidate(); };
        showHint();

        input.Box.KeyDown += (o, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            // 支持一次输入多个：btc, eth sol
            foreach (var part in input.Box.Text.Split(new[] { ',', '，', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (b.Items.Count >= Pair.Max) { showError(L.T("pairFull")); return; }
                var p = Pair.Parse(part, true);
                if (p == null) { showError(L.T("pairBad")); return; }
                if (b.Items.Any(x => x.Base == p.Base)) { showError(L.F("pairDup", p.Base)); return; }
                b.Items.Add(p);
                commit();
            }
            input.Box.Clear();
        };
        input.Box.TextChanged += delegate { if (inputError) showHint(); };
        b.Changed += delegate { commit(); };
        source.SelectedIndexChanged += delegate
        {
            st.Source = Exchange.All[source.SelectedIndex].Id;
            b.PerpAvailable = app.Source.HasPerp;
            app.ApplySettings(true);
            showHint();
            b.Invalidate();
        };

        Row(s, L.T("period"), 270);
        var period = s.Add(new Segmented(L.List("periods"), Periods.IndexOf(st.Period)), Col, 270, ColW, 32);
        period.SelectedIndexChanged += delegate { st.Period = Periods.Codes[period.SelectedIndex]; app.ApplySettings(true); };
        s.AddText(L.T("periodHint"), Col, 308, ColW, 36, UI.Font(8.5f), P.Muted, true);

        Row(s, L.T("refresh"), 360);
        var refresh = s.Add(new Slider(5, 180, st.RefreshSec), Col - 6, 361, ColW - 84, 30);
        var rv = s.AddText(L.F("seconds", st.RefreshSec), Col + ColW - 76, 360, 76, 32, UI.Mono(9.5f, FontStyle.Bold), P.Text);
        rv.TextAlign = ContentAlignment.MiddleRight;
        refresh.ValueChanged += delegate { rv.Text = L.F("seconds", refresh.Value); st.RefreshSec = refresh.Value; app.ApplySettings(false); };
        return b;
    }

    // ── 外观页 ──
    void BuildLook(Sheet s)
    {
        int y = 20;
        Row(s, L.T("colors"), y);
        var colors = s.Add(new Segmented(L.List("colorModes"), st.RedUp ? 1 : 0), Col, y, 300, 32);
        colors.SelectedIndexChanged += delegate { st.RedUp = colors.SelectedIndex == 1; app.ApplySettings(false); };

        ColorRow(s, L.T("textColor"), y += 46, () => st.TextColor, v => st.TextColor = v);
        s.AddText(L.T("textColorHint"), Col + 144, y, ColW - 144, 32, UI.Font(8.5f), P.Muted, false);

        Row(s, L.T("fontWeight"), y += 46);
        var fw = s.Add(new Segmented(L.List("weights"), st.FontWeight), Col, y, ColW, 32);
        fw.SelectedIndexChanged += delegate { st.FontWeight = fw.SelectedIndex; app.ApplySettings(false); };

        SliderRow(s, L.T("fontSize"), y += 46, 80, 140, st.FontScale, v => st.FontScale = v);
        SliderRow(s, L.T("textOpacity"), y += 46, 10, 100, st.TextOpacity, v => st.TextOpacity = v);
        ColorRow(s, L.T("bgColor"), y += 46, () => st.BgColor, v => st.BgColor = v);
        SliderRow(s, L.T("bgOpacity"), y += 46, 0, 100, st.BgOpacity, v => st.BgOpacity = v);

        var reset = s.Add(new FlatButton(L.T("resetLook")), Col, y + 48);
        reset.Click += delegate
        {
            var d = new Settings();
            st.BgColor = d.BgColor; st.BgOpacity = d.BgOpacity; st.TextColor = d.TextColor; st.TextOpacity = d.TextOpacity;
            st.FontScale = d.FontScale; st.FontWeight = d.FontWeight; st.RedUp = d.RedUp;
            app.ApplySettings(false);
            Reopen();
        };
    }

    void ColorRow(Sheet s, string label, int y, Func<int> get, Action<int> set)
    {
        Row(s, label, y);
        var sw = s.Add(new ColorSwatch(Color.FromArgb(get())), Col, y);
        sw.Click += delegate
        {
            var popup = new ColorPopup(Color.FromArgb(255, Color.FromArgb(get())), c =>
            {
                set(c.ToArgb());
                sw.Value = c;
                app.ApplySettings(false);
            });
            // 贴在色块下方弹出，放不下就往上
            var at = sw.PointToScreen(new Point(0, sw.Height + UI.S(6)));
            var area = Screen.FromControl(this).WorkingArea;
            if (at.Y + popup.Height > area.Bottom) at.Y = sw.PointToScreen(Point.Empty).Y - popup.Height - UI.S(6);
            at.X = Math.Min(at.X, area.Right - popup.Width);
            popup.Location = at;
            popup.Show(this);
        };
    }

    void SliderRow(Sheet s, string label, int y, int min, int max, int value, Action<int> set)
    {
        Row(s, label, y);
        var sl = s.Add(new Slider(min, max, value), Col - 6, y + 1, ColW - 84, 30);
        var v = s.AddText(value + "%", Col + ColW - 76, y, 76, 32, UI.Mono(9.5f, FontStyle.Bold), P.Text);
        v.TextAlign = ContentAlignment.MiddleRight;
        sl.ValueChanged += delegate { v.Text = sl.Value + "%"; set(sl.Value); app.ApplySettings(false); };
    }

    // ── 行为页 ──
    void BuildBehavior(Sheet s)
    {
        var topT = ToggleRow(s, L.T("top"), L.T("topDesc"), 12, st.AlwaysOnTop);
        var fsT = ToggleRow(s, L.T("hideFs"), L.T("hideFsDesc"), 64, st.HideFullscreen);
        fsT.CheckedChanged += delegate { st.HideFullscreen = fsT.Checked; app.ApplySettings(false); };
        var lockT = ToggleRow(s, L.T("lock"), L.T("lockDesc"), 116, st.Locked);
        var alertT = ToggleRow(s, L.T("alerts"), L.T("alertsDesc"), 168, st.Alerts);
        alertT.CheckedChanged += delegate { st.Alerts = alertT.Checked; st.Save(); };
        bool admin = AutoStart.IsElevated;
        var autoT = ToggleRow(s, L.T("autostart"), admin ? L.T("autoDescAdmin") : L.T("autoDescUser"), 220, AutoStart.IsEnabled());
        autoT.Enabled = admin;

        topT.CheckedChanged += delegate { st.AlwaysOnTop = topT.Checked; app.ApplySettings(false); };
        lockT.CheckedChanged += delegate { st.Locked = lockT.Checked; app.ApplySettings(false); };
        autoT.CheckedChanged += delegate
        {
            try { AutoStart.Set(autoT.Checked); }
            catch (Exception ex)
            {
                MessageBox.Show(this, L.T("autoFail") + ex.Message, L.T("app"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            autoT.SetSilently(AutoStart.IsEnabled());
        };
        app.LockChanged = delegate { lockT.SetSilently(st.Locked); };

        var role = s.Add(new Pill(), 20, 284);
        role.Set(admin ? L.T("admin") : L.T("notAdmin"), admin ? 1 : 2);
        if (!admin)
        {
            var elevate = s.Add(new FlatButton(L.T("restartAdmin")) { Primary = true }, 0, 280);
            elevate.Left = s.Width - UI.S(20) - elevate.Width;
            elevate.Click += delegate { app.RestartAsAdmin(); };
        }
        s.AddText(L.T("lockHint"), 20, 330, 588, 40, UI.Font(8.5f), P.Muted, true);
        var reset = s.Add(new FlatButton(L.T("resetPos")), 20, 382);
        reset.Click += delegate { app.ResetPosition(); };
    }

    // ── 状态页：每家交易所的连通性和延迟（用 BTC 当前 K 线接口测） ──
    Pill[] probePill;
    Label[] probeLatency, probeDetail;
    Label probeTime;
    bool probing;

    void BuildStatus(Sheet s)
    {
        s.AddText(L.T("statusTitle"), 20, 14, 588, 24, UI.Font(10.5f, FontStyle.Bold), P.Text);
        s.AddText(L.T("statusHint"), 20, 38, 588, 20, UI.Font(8.5f), P.Muted);
        var head = UI.Font(8.5f, FontStyle.Bold);
        s.AddText(L.T("colExchange"), 20, 68, 160, 20, head, P.Muted);
        s.AddText(L.T("colStatus"), 196, 68, 140, 20, head, P.Muted);
        s.AddText(L.T("colLatency"), 352, 68, 90, 20, head, P.Muted);

        int n = Exchange.All.Length;
        probePill = new Pill[n];
        probeLatency = new Label[n];
        probeDetail = new Label[n];
        for (int i = 0; i < n; i++)
        {
            var ex = Exchange.All[i];
            int y = 92 + i * 40;
            string name = ex.Name + (ex.Id == app.Source.Id ? "  · " + L.T("inUse") : "");
            s.AddText(name, 20, y, 170, 32, UI.Font(10f, ex.Id == app.Source.Id ? FontStyle.Bold : FontStyle.Regular), P.Text);
            probePill[i] = s.Add(new Pill(), 196, y + 3);
            probePill[i].Set(L.T("stIdle"), 0);
            probeLatency[i] = s.AddText("—", 352, y, 90, 32, UI.Mono(9.5f, FontStyle.Bold), P.Text);
            probeDetail[i] = s.AddText("", 448, y, 160, 32, UI.Mono(8.5f), P.Muted);
            if (i > 0) s.Add(new Label(), 20, y - 4, 588, 1).BackColor = P.Border; // 行分隔线
        }
        int by = 92 + n * 40 + 8;
        var again = s.Add(new FlatButton(L.T("recheck")), 20, by);
        again.Click += delegate { RunProbes(); };
        probeTime = s.AddText("", 0, by, 300, 34, UI.Font(8.5f), P.Muted);
        probeTime.Left = again.Right + UI.S(14);
    }

    async void RunProbes()
    {
        if (probing || probePill == null) return;
        probing = true;
        for (int i = 0; i < probePill.Length; i++)
        {
            probePill[i].Set(L.T("stChecking"), 0);
            probeLatency[i].Text = "…";
            probeDetail[i].Text = "";
        }
        await Task.WhenAll(Exchange.All.Select((ex, i) => ProbeOne(ex, i)));
        probing = false;
        if (!IsDisposed) probeTime.Text = L.F("checkedAt", DateTime.Now.ToString("HH:mm:ss"));
    }

    async Task ProbeOne(Exchange ex, int i)
    {
        var q = new Quote { Base = "BTC", Perp = ex.HasPerp };
        var sw = Stopwatch.StartNew();
        await Market.Fetch(q, ex, 0);
        sw.Stop();
        if (IsDisposed) return;
        string label;
        int kind;
        switch (q.Error)
        {
            case Err.None: label = L.T("stOk"); kind = 1; break;
            case Err.Restricted: label = L.T("stRestricted"); kind = 3; break;
            case Err.RateLimit: label = L.T("stRate"); kind = 2; break;
            case Err.Server: label = L.T("stServer"); kind = 2; break;
            case Err.NotListed: label = L.T("stNoData"); kind = 2; break;
            default: label = L.T("stNetwork"); kind = 3; break;
        }
        probePill[i].Set(label, kind);
        tips.SetToolTip(probePill[i], q.Status);
        probeLatency[i].Text = q.Error == Err.Network ? "—" : sw.ElapsedMilliseconds + " ms";
        probeLatency[i].ForeColor = q.Ok ? (sw.ElapsedMilliseconds > 1500 ? P.Warning : P.Text) : P.Muted;
        probeDetail[i].Text = q.Http > 0 && !q.Ok ? "HTTP " + q.Http : "";
    }

    Toggle ToggleRow(Sheet s, string title, string desc, int y, bool value)
    {
        s.AddText(title, 20, y + 4, 480, 22, UI.Font(10f), P.Text);
        s.AddText(desc, 20, y + 26, 500, 20, UI.Font(8.5f), P.Muted);
        return s.Add(new Toggle(value), 628 - 20 - 44, y + 12);
    }
}
