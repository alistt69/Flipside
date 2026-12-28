using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Flipside;

/// <summary>The Widgets and Setups pages.</summary>
public partial class SettingsWindow
{
    static MyWidget making; static string makingId;
    /// <summary>Opens the widget maker, for a new one or one that's already there.</summary>
    public static void Make(string id) { makingId = id; Open("Widgets"); }

    void Widgets_()
    {
        var c = Config.I; if (makingId != null) { making = c.MyWidgets.Find(m => "mine:" + m.Id == makingId); makingId = null; } if (making != null) { Maker(); return; } void Again() { var y = sv.VerticalOffset; Show_("Widgets"); sv.ScrollToVerticalOffset(y); }
        UIElement On(string id) => Toggle(c.Widgets.Contains(id), v => { c.Widgets.Remove(id); if (v) c.Widgets.Add(id); Config.Changed(); Dispatcher.BeginInvoke(Again); });
        Section(null, Row("Move them around", "They stay locked in place until you turn this on. Drag them where you like, then click the blue tick.", Toggle(Widget.Editing, v => Ui.Post(() => Widget.Edit(v)))));
        var made = c.MyWidgets.Select(m => Row(m.Name, m.Pieces.Count == 1 ? "1 line" : m.Pieces.Count + " lines", Side_(Push("Change", () => { making = m; Show_("Widgets"); }), On("mine:" + m.Id)))).ToList();
        made.Add(Row("Make your own", "Pick what it shows, how big and in which colours.", Push("New widget", () => { var m = new MyWidget { Id = Guid.NewGuid().ToString("N")[..8], Name = "My widget" + (c.MyWidgets.Count == 0 ? "" : " " + (c.MyWidgets.Count + 1)), Pieces = { new Piece { What = "Day", Size = "Medium" }, new Piece { What = "Time", Size = "Huge" }, new Piece { What = "Date", Size = "Small" } } }; c.MyWidgets.Add(m); c.Widgets.Add("mine:" + m.Id); Config.Changed(); making = m; Show_("Widgets"); }))); Section("Yours", made.ToArray());
        Section("Ready-made", Widget.Kinds.Select(k => Row(k.name, k.sub, On(k.id))).ToArray());
        var on = c.Widgets.Where(i => Widget.Find(i) != null && i != "photo").ToList(); if (on.Count > 0) { Section("Colours", on.Select(i => Row(Widget.Find(i)?.name, null, Paints(i, Again), true)).ToArray()); }
        if (c.Widgets.Contains("photo")) Section("Photo", Row(string.IsNullOrEmpty(c.Photo) ? "No photo yet" : Path.GetFileName(c.Photo), null, Push("Choose", Widget.ChoosePhoto)));
        if (c.Widgets.Contains("focus")) Section("Focus timer", Row("Minutes", null, Choice(new[] { "15", "20", "25", "30", "45", "60", "90" }, c.FocusMinutes.ToString(), v => { c.FocusMinutes = int.Parse(v); Config.Changed(); })));
        if (c.Widgets.Contains("world")) { while (c.Cities.Count < 3) c.Cities.Add("London"); Section("World clocks", Enumerable.Range(0, 3).Select(n => Row(n == 0 ? "Left" : n == 1 ? "Middle" : "Right", null, City(c.Cities[n], v => { c.Cities[n] = v; Config.Changed(); }))).ToArray()); }
        Note("Widgets lie on your wallpaper, behind your windows, on your main screen. Right-click one for more.");
    }
    static UIElement City(string now, Action<string> set) => Choice(Widget.Places.Select(p => p.name).OrderBy(n => n, StringComparer.CurrentCulture).ToArray(), now, set);
    static StackPanel Side_(params UIElement[] e) { var s = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var x in e) { if (x is FrameworkElement f) { f.Margin = new Thickness(s.Children.Count > 0 ? 10 : 0, 0, 0, 0); f.VerticalAlignment = VerticalAlignment.Center; } s.Children.Add(x); } return s; }

    /// <summary>A row of two-coloured dots, and two boxes for any colour at all.</summary>
    UIElement Paints(string id, Action again)
    {
        var w = new WrapPanel { Width = 330, HorizontalAlignment = HorizontalAlignment.Right }; var now = Widget.LookOf(id); foreach (var k in Widget.Looks) { var kk = k; w.Children.Add(Dot_(k.name, k.ink, k.back, now == k.name, () => { Widget.SetLook(id, kk.ink, kk.back); again(); })); }
        var l = Config.I.WidgetLooks.GetValueOrDefault(id); int ink = l?.Ink ?? -1, back = l?.Back ?? -1; var own = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Right };
        own.Children.Add(Hex("Text", ink, v => { ink = v; Widget.SetLook(id, ink, back); again(); })); own.Children.Add(Hex("Background", back, v => { back = v; Widget.SetLook(id, ink, back); again(); })); return Stack(w, own);
    }
    static UIElement Dot_(string name, int ink, int back, bool on, Action a)
    {
        var g = new Grid { Width = 27, Height = 27 }; if (on) g.Children.Add(new System.Windows.Shapes.Ellipse { Stroke = Blue, StrokeThickness = 2 }); Brush f = back < 0 ? new LinearGradientBrush(Color.FromRgb(150, 158, 172), Color.FromRgb(66, 72, 84), 60) : C($"#{back:X6}"); g.Children.Add(new System.Windows.Shapes.Ellipse { Width = 20, Height = 20, Fill = f }); g.Children.Add(new TextBlock { Text = "a", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = ink < 0 ? Brushes.White : C($"#{ink:X6}"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 2) }); var b = Flat(g, a); b.ToolTip = name; System.Windows.Automation.AutomationProperties.SetName(b, name); return b;
    }
    /// <summary>A small box for a colour as six letters and digits, like FF8800.</summary>
    static UIElement Hex(string name, int now, Action<int> set)
    {
        var t = Box(now < 0 ? "" : now.ToString("X6"), 78, 7); t.ToolTip = "Six letters and digits, like FF8800"; bool Good(out int v) { v = 0; var s = t.Text.Trim().TrimStart('#'); return s.Length == 6 && int.TryParse(s, System.Globalization.NumberStyles.HexNumber, null, out v); } t.TextChanged += (_, _) => { if (Good(out var v) && v != now) { now = v; t.Dispatcher.BeginInvoke(() => set(v)); } }; System.Windows.Automation.AutomationProperties.SetName(t, name + " colour");
        var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0) }; s.Children.Add(new TextBlock { Text = name, Foreground = Sub, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 7, 0) }); s.Children.Add(new Border { Background = Field, CornerRadius = new CornerRadius(7), Child = t }); return s;
    }
    static TextBox Box(string s, double w, int max) => new() { Text = s, Width = w, Height = 26, Background = Brushes.Transparent, Foreground = Txt, CaretBrush = Txt, BorderThickness = new Thickness(0), VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(6, 0, 6, 0), MaxLength = max };

    // ---------- the widget maker ----------

    DispatcherTimerLike peekSoon; sealed class DispatcherTimerLike { public int N; }
    void Maker()
    {
        var c = Config.I; var m = making; string id = "mine:" + m.Id; void Again() { var y = sv.VerticalOffset; Show_("Widgets"); sv.ScrollToVerticalOffset(y); } peekSoon ??= new(); int mine = ++peekSoon.N; void Saved(bool again = false) { Config.Changed(); Draw_(); if (again) Dispatcher.BeginInvoke(Again); }
        var pic = new Image { Height = m.Shape is "Tall" or "Big" ? 290 : 180, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center }; RenderOptions.SetBitmapScalingMode(pic, BitmapScalingMode.HighQuality); body.Children.Add(new Border { FlowDirection = FlowDirection.LeftToRight, Background = Wall(), CornerRadius = new CornerRadius(12), Padding = new Thickness(0, 14, 0, 14), Child = pic });
        void Draw_() => Widget.Picture(m, c.WidgetLooks.GetValueOrDefault(id), b => Dispatcher.BeginInvoke(() => { if (peekSoon.N == mine) pic.Source = b; })); Draw_(); void Tick() { if (page != "Widgets" || making != m || peekSoon.N != mine) return; Draw_(); After(1000, Tick); } After(1000, Tick);
        var name = Box(m.Name, 190, 40); name.TextChanged += (_, _) => { m.Name = name.Text.Trim().Length == 0 ? "My widget" : name.Text.Trim(); Config.Save(); };
        Section(null, Row("Name", null, new Border { Background = Field, CornerRadius = new CornerRadius(7), Child = name }), Row("Shape", null, Choice(Widget.Shapes, m.Shape, v => { m.Shape = v; Saved(true); })), Row("In the middle", "Or against the left side.", Toggle(m.Centre, v => { m.Centre = v; Saved(); })));
        var lines = new List<UIElement>(); for (int n = 0; n < m.Pieces.Count; n++)
        {
            var p = m.Pieces[n]; int k = n; var s = new StackPanel { Orientation = Orientation.Horizontal }; if (p.What == "Your own words") { var t = Box(p.Say, 150, 60); t.TextChanged += (_, _) => { p.Say = t.Text; Saved(); }; s.Children.Add(new Border { Background = Field, CornerRadius = new CornerRadius(7), Child = t, Margin = new Thickness(0, 0, 8, 0) }); }
            s.Children.Add(Choice(Widget.Whats, p.What, v => { p.What = v; if (v == "Your own words" && string.IsNullOrEmpty(p.Say)) p.Say = "Hello"; if (v == "Lyrics" && !c.Lyrics) Note("Turn lyrics on under Island to see the words."); Saved(true); })); if (p.What != "Line") { var z = Choice(Widget.Sizes, p.Size, v => { p.Size = v; Saved(); }); ((FrameworkElement)z).Margin = new Thickness(8, 0, 0, 0); s.Children.Add(z); }
            s.Children.Add(Small("\uE70E", "Up", k > 0, () => { (m.Pieces[k - 1], m.Pieces[k]) = (m.Pieces[k], m.Pieces[k - 1]); Saved(true); })); s.Children.Add(Small("\uE70D", "Down", k < m.Pieces.Count - 1, () => { (m.Pieces[k + 1], m.Pieces[k]) = (m.Pieces[k], m.Pieces[k + 1]); Saved(true); })); s.Children.Add(Small("\uE711", "Remove", true, () => { m.Pieces.RemoveAt(k); Saved(true); })); lines.Add(Row("Line " + (n + 1), null, s));
        }
        if (m.Pieces.Count < 8) lines.Add(Row("Add a line", null, Push("Add", () => { m.Pieces.Add(new Piece { What = "Your own words", Say = "Hello" }); Saved(true); }))); Section("What it shows", lines.ToArray()); Section("Colours", Row("Pick a pair", "Or type your own.", Paints(id, Again), true));
        Section(null, Row("Finished?", "It's already on your desktop.", Side_(Push("Delete", () => { c.MyWidgets.Remove(m); c.Widgets.Remove(id); c.WidgetLooks.Remove(id); c.WidgetSpots.Remove(id); making = null; Config.Changed(); Show_("Widgets"); }), Push("Done", () => { making = null; Show_("Widgets"); }))));
    }

    // ---------- setups ----------

    void Setups_()
    {
        var c = Config.I; void Again() { var y = sv.VerticalOffset; Show_("Setups"); sv.ScrollToVerticalOffset(y); }
        void Wear(Setup s) => Ui.Post(() => { Setups.Use(s); Dispatcher.BeginInvoke(() => { Build(); Again(); }); }); if (c.Before != null) Section(null, Row("Changed your mind?", "Puts everything back to how it was before the last setup.", Push("Go back", () => Ui.Post(() => { Setups.Back(); Dispatcher.BeginInvoke(() => { Build(); Again(); }); }))));
        WrapPanel Cards(IEnumerable<Setup> l, bool mine) { var w = new WrapPanel { Margin = new Thickness(9, 10, 0, 2) }; foreach (var s in l) { var o = s.Wallpaper?.StartsWith("own:") == true ? s.Wallpaper[4..] : null; w.Children.Add(Card(s.Name, Setups.Same(s), () => Wear(s), o != null ? (s.Wallpaper, () => Live.Still(o, TW * 2, TH * 2)) : null, Tiny(s, o == null), mine ? () => { c.Setups.Remove(s); Config.Save(); Again(); } : null)); } return w; }
        Section("Ready-made", Cards(Setups.Ready, false)); if (c.Setups.Count > 0) { Section("Yours", Cards(c.Setups, true)); Note("Right-click one of yours to remove it."); }
        var name = Box("My setup " + (c.Setups.Count + 1), 180, 30); Section("Keep the way it looks now", Row("Name", "Saves the wallpaper, colours, icons, dock and widgets.", Side_(new Border { Background = Field, CornerRadius = new CornerRadius(7), Child = name }, Push("Save", () => { var n = name.Text; Ui.Post(() => { Setups.Save(n); Dispatcher.BeginInvoke(Again); }); }))));
        Note("A setup changes the wallpaper, light or dark mode, icons, dock and widgets. Your apps and everything else stay as they are.");
    }
    /// <summary>A very small desktop: the bar, the widgets and the dock, on top of the wallpaper.</summary>
    static UIElement Tiny(Setup s, bool wall)
    {
        var c = new Canvas { Width = TW, Height = TH, Clip = new RectangleGeometry(new Rect(0, 0, TW, TH), 8, 8) }; if (wall) c.Children.Add(new Border { Width = TW, Height = TH, CornerRadius = new CornerRadius(8), Background = Wall() }); double sw = Gpu.Main.Mon.W / Gpu.Main.Scale, sh = Gpu.Main.Mon.H / Gpu.Main.Scale, k = TW / sw; bool light = s.Appearance == "Light";
        void R(double x, double y, double w, double h, double r, Color q) { var e = new System.Windows.Shapes.Rectangle { Width = Math.Max(1, w), Height = Math.Max(1, h), RadiusX = r, RadiusY = r, Fill = new SolidColorBrush(q) }; Canvas.SetLeft(e, x); Canvas.SetTop(e, y); c.Children.Add(e); } Color Of(int v) => Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v); var glass = light ? Color.FromArgb(190, 250, 250, 252) : Color.FromArgb(150, 30, 32, 38); PartLook Look_(string p) => s.Looks?.GetValueOrDefault(p) ?? new(); Color Glass_(string p) { var l = Look_(p); var q = l.Colour >= 0 ? Of(l.Colour) : Color.FromRgb(glass.R, glass.G, glass.B); q.A = l.Style switch { "Solid" => (byte)255, "Clear" or "Outline" => (byte)60, "None" => (byte)0, _ => glass.A }; return q; }
        foreach (var w in s.Widgets) if (Widget.Find(w) is { } f && s.WidgetSpots.TryGetValue(w, out var at) && at.Length == 2) { var l = s.WidgetLooks.GetValueOrDefault(w); var ink = l is { Ink: >= 0 } ? Of(l.Ink) : light ? Colors.Black : Colors.White; double x = at[0] * k, y = at[1] * TH / sh; R(x, y, f.w * k, f.h * k, 3, l is { Back: >= 0 } ? Of(l.Back) : Glass_("widgets")); ink.A = 170; R(x + 3, y + f.h * k * .5, f.w * k - 6, 1.6, .8, ink); R(x + 3, y + f.h * k * .5 + 3.4, (f.w * k - 6) * .6, 1.6, .8, ink); }
        const double i = 7, g = 2; int n = 7; double len = n * (i + g) + g + 1; bool side = s.DockSide is "Left" or "Right"; double dx = side ? s.DockSide == "Left" ? 3 : TW - i - 8 : (TW - len) / 2, dy = side ? (TH - len) / 2 : TH - i - 8; R(dx, dy, side ? i + 5 : len, side ? len : i + 5, Look_("dock").Round < .5f ? 1 : 4, Glass_("dock")); if (s.DockWide && !side) R(0, dy, TW, TH - dy, 0, Glass_("dock")); if (Look_("bar").Style is "Solid" or "Glass" or "Frosted") R(0, 0, TW, 5, 0, Glass_("bar")); int[] cols = { 0x3B82F6, 0xF4B740, 0x34C759, 0xF05A4F, 0x8B5CF6, 0x2BB3C0, 0xEC4F93 };
        for (int m = 0; m < n; m++) { var q = s.IconStyle switch { "Default" => Of(cols[m]), "Dark" => Color.FromRgb(24, 24, 27), "Tinted" => Of(s.IconColour), "Bold" or "Pixel" => Of(cols[m]), "Pastel" => Pale(cols[m], .42), "Neon" => Color.FromRgb(17, 17, 19), "Mono" => Color.FromRgb(236, 236, 238), _ => Color.FromArgb(200, 235, 236, 240) }; double x = dx + (side ? 2.5 : g + .5 + m * (i + g)), y = dy + (side ? g + .5 + m * (i + g) : 2.5), r = s.IconShape == "Circles" ? i / 2 : 2; if (s.IconStyle == "Dotted") for (int a = 0; a < 3; a++) for (int b = 0; b < 3; b++) R(x + a * 2.5, y + b * 2.5, 1.7, 1.7, .85, q); else { R(x, y, i, i, s.IconShape is "Squares" or "Hexagons" ? .8 : s.IconShape is "Circles" or "Flowers" ? i / 2 : r, q); if (s.IconStyle == "Neon") R(x + 2, y + 2, 3, 3, 1.5, Of(cols[m])); } } return c;
    }
    static UIElement Small(string s, string name, bool on, Action a) { var b = Flat(new Border { Width = 24, Height = 24, CornerRadius = new CornerRadius(6), Background = Brushes.Transparent, Child = new TextBlock { Text = s, FontFamily = Sym, FontSize = 10, Foreground = Sub, Opacity = on ? 1 : .3, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }, () => { if (on) a(); }); b.Margin = new Thickness(4, 0, 0, 0); b.ToolTip = name; System.Windows.Automation.AutomationProperties.SetName(b, name); return b; }
}
