using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace Flipside;

/// <summary>The Styles page: every part of Flipside and the ways it can look.</summary>
public partial class SettingsWindow
{
    static Color Tint_(int k, double m = 1, byte a = 255) => Color.FromArgb(a, (byte)Math.Min(255, (k >> 16 & 255) * m), (byte)Math.Min(255, (k >> 8 & 255) * m), (byte)Math.Min(255, (k & 255) * m));
    static Color Pale(int k, double by) => Color.FromRgb((byte)(255 - (255 - (k >> 16 & 255)) * by), (byte)(255 - (255 - (k >> 8 & 255)) * by), (byte)(255 - (255 - (k & 255)) * by));

    void Styles_()
    {
        var c = Config.I; void Again() { var y = sv.VerticalOffset; Show_("Styles"); sv.ScrollToVerticalOffset(y); } void Done() { Config.Changed(); Again(); } void Later(Action a) => Ui.Post(() => { a(); Dispatcher.BeginInvoke(Again); });
        UIElement Wide(string name, string sub, UIElement what) { var s = new StackPanel { Margin = new Thickness(14, 11, 14, 12) }; s.Children.Add(new TextBlock { Text = name, Foreground = Txt }); if (sub != null) s.Children.Add(new TextBlock { Text = sub, Foreground = Sub, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) }); s.Children.Add(what); return s; }
        WrapPanel Cards(IEnumerable<(string id, string name, FrameworkElement pic)> all, string now, Action<string> set, double w, double rad) { var p = new WrapPanel { Margin = new Thickness(-2, 7, -4, -4) }; foreach (var (id, name, pic) in all) { var k = (FrameworkElement)Pick(pic, name, id == now, () => { set(id); Done(); }, rad); k.Width = w; k.Margin = new Thickness(0, 4, 0, 5); if (k is Button b) { b.HorizontalContentAlignment = HorizontalAlignment.Center; ((StackPanel)b.Content).Margin = default; } System.Windows.Automation.AutomationProperties.SetName(k, name); p.Children.Add(k); } return p; }
        UIElement Colours(int now, string none, Action<int> set) { var p = new StackPanel { Orientation = Orientation.Horizontal }; var g = new Grid { Width = 26, Height = 26, Margin = new Thickness(6, 0, 0, 0), ToolTip = none }; if (now < 0) g.Children.Add(new Ellipse { Stroke = Blue, StrokeThickness = 2 }); g.Children.Add(new Ellipse { Width = 19, Height = 19, Stroke = Sub, StrokeThickness = 1.2 }); g.Children.Add(new Line { X1 = 7.5, Y1 = 18.5, X2 = 18.5, Y2 = 7.5, Stroke = Sub, StrokeThickness = 1.2 }); var b = Flat(g, () => { set(-1); Done(); }); System.Windows.Automation.AutomationProperties.SetName(b, none); p.Children.Add(b); foreach (var k in Styles.Colours) { int kk = k; p.Children.Add(Swatch(kk, now == kk, () => { set(kk); Done(); })); } return p; }
        UIElement Looks(string part, string sub) => Wide("Style", sub, Cards(Styles.All(part).Select(s => (s, s, PartSample(part, s, Styles.Of(part).Colour))), Styles.Style(part), s => Styles.Set(part, l => l.Style = s), 90, 9));
        UIElement Colour(string part, string sub) => Row("Colour", sub, Colours(Styles.Of(part).Colour, "No colour", k => Styles.Set(part, l => l.Colour = k)));
        UIElement Corner(string part) => Row("Corners", "Square to round.", SliderRow(null, null, 0, 1.6, Styles.Of(part).Round, v => { Styles.Set(part, l => l.Round = (float)Math.Round(v, 2)); Soft(); }));

        Section(null, Row("Surprise me", "Mixes up a new look. Your wallpaper and widgets stay where they are.", Side_(c.Before != null ? Push("Undo", () => Later(Setups.Back)) : new Border(), Push("Surprise me", () => Later(Styles.Surprise)))), Row("Back to normal", "Every style on this page, the way Flipside comes.", Push("Reset", () => Later(Styles.Normal))));
        Section("Icons", Wide("Style", "Dotted, Outline and Mono show their colours while the mouse is on them.", Cards(Styles.Icons.Select(s => (s, s, IconSample(s))), c.IconStyle, s => c.IconStyle = s, 84, 13)), Wide("Shape", null, Cards(Styles.Shape.Select(s => (s, s == "Glass tiles" ? "Rounded" : s, IconSample(c.IconStyle, s))), c.IconShape, s => c.IconShape = s, 84, 13)), Row("Colour", "For the Tinted style.", Swatches(c.IconColour, k => { c.IconColour = k; c.IconStyle = "Tinted"; Done(); })));
        Section("Dock", Looks("dock", null), Colour("dock", null), Corner("dock"), Row("Stretch across the screen", "From one side to the other, like a taskbar.", Toggle(c.DockWide, v => { c.DockWide = v; Config.Changed(); })));
        Section("Open apps", Wide("Mark", c.RunningDots ? null : "Turned off right now. Picking one turns them back on.", Cards(Styles.Marks.Select(s => (s, s, MarkSample(s, c.MarkColour))), c.RunningDots ? c.Mark : "", s => { c.Mark = s; c.RunningDots = true; }, 90, 9)), Row("Colour", null, Colours(c.MarkColour, "Black or white, whichever shows best", k => c.MarkColour = k)));
        Section("Top bar", Looks("bar", null), Colour("bar", "Not for Shade or None."));
        Section("Island", Looks("island", "Cover takes its colour from the song that's playing."), Colour("island", "Always dark enough to read."));
        Section("Widgets", Looks("widgets", "Widgets you've given their own colours keep them."), Colour("widgets", null), Corner("widgets"), Wide("Clock", null, Cards(Styles.Clocks.Select(s => (s, s, ClockSample(s))), c.ClockFace, s => c.ClockFace = s, 84, 15)));
        Section("Menus, search and control centre", Looks("menus", null)); Section("Letters", Wide("Font", null, Cards(Styles.Fonts.Select(f => (f.name, f.name, FontSample(f.font))), c.Font, s => c.Font = s, 90, 9))); Note("Light and dark mode and how clear the glass is are under Appearance. Save the whole look under Setups.");
    }
    static UIElement Swatches(int now, Action<int> set) { var p = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var k in new[] { 0x2F7CF6, 0x8B5CF6, 0xEC4F93, 0xEF4B4B, 0xF58A3C, 0xF2C12E, 0x3DB35F, 0x949497 }) { int kk = k; p.Children.Add(Swatch(kk, now == kk, () => set(kk))); } return p; }

    /// <summary>A folder icon in one of the styles, on a tile of any outline.</summary>
    internal static FrameworkElement IconSample(string style, string shape = "Glass tiles") => Sample(style, shape, 0xF2B632);
    internal static FrameworkElement Face(string face) => ClockSample(face);
    internal static FrameworkElement Sample(string style, string shape, int hue)
    {
        bool usual = hue == 0xF2B632; int own = Config.I.IconColour; Brush B(Color q) => new SolidColorBrush(q); Brush back = style switch { "Default" or "Mono" or "Pixel" => Brushes.White, "Transparent" => B(Color.FromRgb(140, 142, 146)), "Dotted" or "Outline" => B(Color.FromRgb(58, 60, 66)), "Pastel" => B(Pale(hue, .32)), "Bold" => new LinearGradientBrush(Tint_(hue, 1.08), Tint_(hue, .88), 90), "Neon" => B(Color.FromRgb(17, 17, 19)), _ => B(Color.FromRgb(28, 28, 30)) };
        var (f1, f2) = style switch { "Transparent" => (Color.FromRgb(196, 198, 202), Color.FromRgb(240, 240, 242)), "Tinted" => (Tint_(own, .7), Tint_(own)), "Pastel" => (Tint_(hue, .62), Tint_(hue, .45)), "Bold" => (Color.FromRgb(222, 222, 226), Colors.White), "Mono" => (Color.FromRgb(120, 120, 124), Color.FromRgb(36, 36, 40)), _ => usual ? (Color.FromRgb(236, 170, 40), Color.FromRgb(255, 206, 80)) : (Tint_(hue, .8), Tint_(hue)) };
        if (shape == "No tile" && Light && style is ("Transparent" or "Dotted" or "Outline")) (f1, f2) = (Color.FromRgb(150, 152, 158), Color.FromRgb(110, 112, 118)); var white = shape == "No tile" && Light ? f2 : Colors.White;
        var c = new Canvas { Width = 38, Height = 38 }; void R(double x, double y, double w, double h, double r, Color q) { var e = new Rectangle { Width = w, Height = h, RadiusX = r, RadiusY = r, Fill = B(q) }; Canvas.SetLeft(e, x); Canvas.SetTop(e, y); c.Children.Add(e); }
        if (style == "Dotted") { for (int j = 0; j < 7; j++) for (int i = 0; i < 9; i++) if (j > 0 || i < 4) R(5.8 + i * 3, 8.8 + j * 3, 2.4, 2.4, 1.2, white); }
        else if (style == "Pixel") { for (int j = 0; j < 7; j++) for (int i = 0; i < 9; i++) if (j > 0 || i < 4) R(7 + i * 2.7, 9.5 + j * 2.7, 2.8, 2.8, 0, j < 2 ? usual ? Tint_(0xDB9119) : Tint_(hue, .72) : i is > 2 and < 6 && j > 4 ? usual ? Tint_(0x2985ED) : Pale(hue, .5) : usual ? Tint_(0xFFC747) : Tint_(hue)); }
        else if (style is "Outline" or "Neon") { bool n = style == "Neon"; c.Children.Add(new Path { Data = Geometry.Parse("M8,14 L8,12.5 Q8,10.5 10,10.5 L15.5,10.5 Q16.8,10.5 17.4,11.6 L18.6,14 L28,14 Q30,14 30,16 L30,25.5 Q30,27.5 28,27.5 L10,27.5 Q8,27.5 8,25.5 Z"), Stroke = B(n ? Pale(hue, .55) : white), StrokeThickness = 1.7, Effect = n ? new DropShadowEffect { Color = Tint_(hue, 1.05), BlurRadius = 9, ShadowDepth = 0, Opacity = 1 } : null }); }
        else { R(8, 10, 12, 9, 2, f1); R(8, 12, 22, 14, 2.5, f1); R(8, 15, 22, 13, 2.5, f2); }
        if (Shapes.Odd(shape)) { var g = new StreamGeometry(); using (var k = g.Open()) { var pts = Shapes.Points(shape).Select(p => new Point(p.X * 38, p.Y * 38)).ToList(); k.BeginFigure(pts[0], true, true); k.PolyLineTo(pts.Skip(1).ToList(), false, false); } g.Freeze(); if (shape is "Hexagons" or "Flowers") { c.RenderTransformOrigin = new Point(.5, .5); c.RenderTransform = new ScaleTransform(.84, .84); } var all = new Grid { Width = 38, Height = 38 }; all.Children.Add(new Path { Data = g, Fill = back }); all.Children.Add(c); return all; }
        return new Border { Width = 38, Height = 38, CornerRadius = new CornerRadius(shape == "Circles" ? 19 : 11), Background = shape == "No tile" ? null : back, Child = c };
    }

    const double SW = 80, SH = 48;
    static Canvas Scene() { var c = new Canvas { Width = SW, Height = SH, ClipToBounds = true }; c.Children.Add(new Border { Width = SW, Height = SH, CornerRadius = new CornerRadius(7), Background = Wall() }); return c; }
    static T On_<T>(Canvas c, T e, double x, double y) where T : UIElement { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); c.Children.Add(e); return e; }
    static FrameworkElement PartSample(string part, string style, int colour)
    {
        var c = Scene(); bool light = Light, dyed = colour >= 0; var flat = dyed ? Tint_(colour) : light ? Color.FromRgb(244, 244, 247) : Color.FromRgb(29, 30, 34); SolidColorBrush A(double a) => new(Color.FromArgb((byte)(a * 255), flat.R, flat.G, flat.B)); var rim = new SolidColorBrush(Color.FromArgb(150, 255, 255, 255));
        Brush fill = style switch { "Glass" => A(dyed ? .55 : light ? .42 : .34), "Frosted" => A(.76), "Clear" => A(dyed ? .24 : .06), "Solid" or "Black" => style == "Black" && !dyed ? Brushes.Black : A(1), "Dark" => dyed ? A(.9) : new SolidColorBrush(Color.FromArgb(225, 10, 11, 14)), "Cover" => new LinearGradientBrush(Color.FromRgb(150, 52, 96), Color.FromRgb(98, 48, 120), 0), "Pills" => A(dyed ? .55 : light ? .55 : .42), "Shade" => new LinearGradientBrush(Color.FromArgb(120, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), 90), _ => null }; if (part == "island" && style == "Glass" && !dyed) fill = new SolidColorBrush(Color.FromArgb(105, 16, 17, 22));
        Brush line = style is "Glass" or "Clear" or "Pills" ? rim : style == "Outline" ? dyed ? A(1) : Brushes.White : null; double thick = style == "Outline" ? 1.6 : .8; bool dark = part != "island" && (dyed ? flat.R * .299 + flat.G * .587 + flat.B * .114 > 150 : light) && style is not ("Shade" or "None" or "Clear" or "Outline"); var ink = new SolidColorBrush(dark ? Color.FromArgb(210, 20, 20, 24) : Color.FromArgb(235, 255, 255, 255));
        Border Box(double x, double y, double w, double h, double r) => On_(c, new Border { Width = w, Height = h, CornerRadius = new CornerRadius(r), Background = fill, BorderBrush = line, BorderThickness = new Thickness(line == null ? 0 : thick) }, x, y); void Mark(double x, double y, double w, double h) => On_(c, new Border { Width = w, Height = h, CornerRadius = new CornerRadius(h / 2), Background = ink }, x, y);
        switch (part)
        {
            case "dock": double r = Math.Min(8, 5 * Styles.Of("dock").Round); Box(9, 29, 62, 15, r); int[] cols = { 0x3B82F6, 0xF4B740, 0x34C759, 0xF05A4F, 0x8B5CF6 }; for (int i = 0; i < 5; i++) On_(c, new Border { Width = 9, Height = 9, CornerRadius = new CornerRadius(2.8), Background = new SolidColorBrush(Tint_(cols[i])) }, 13 + i * 11.2, 32); break;
            case "bar": if (style == "Pills") { Box(3, 3, 33, 9, 4.5); Box(50, 3, 27, 9, 4.5); } else c.Children.Add(new Border { Width = SW, Height = style == "Shade" ? 13 : 10, CornerRadius = new CornerRadius(7, 7, 0, 0), Background = fill }); double at = style == "Pills" ? 6.2 : 4.2; Mark(7, at, 3, 3); Mark(12, at, 9, 2.6); Mark(24, at, 7, 2.6); Mark(54, at, 5, 2.6); Mark(62, at, 11, 2.6); break;
            case "island": Box(21, 7, 38, 12, 6); On_(c, new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(2), Background = new SolidColorBrush(Color.FromRgb(236, 110, 150)) }, 24, 9.5); Mark(34, 11.7, 13, 2.6); for (int i = 0; i < 3; i++) Mark(50 + i * 2.6, 10.5 - i % 2 * 1.2, 1.5, 5 + i % 2 * 2.4); break;
            case "widgets": Box(20, 7, 40, 34, Math.Min(16, 9 * Styles.Of("widgets").Round)); Mark(27, 16, 26, 4); Mark(27, 24, 18, 2.6); Mark(27, 30, 22, 2.6); break;
            default: Box(20, 5, 40, 38, 5); for (int i = 0; i < 4; i++) { if (i == 1) On_(c, new Border { Width = 36, Height = 8, CornerRadius = new CornerRadius(2.5), Background = Blue }, 22, 14.7); Mark(26, 10 + i * 8, i switch { 0 => 18, 1 => 24, 2 => 15, _ => 21 }, 2.4); } break;
        }
        return c;
    }
    static FrameworkElement MarkSample(string style, int colour)
    {
        var c = Scene(); On_(c, new Border { Width = SW + 20, Height = 40, Background = new SolidColorBrush(Color.FromArgb(120, 20, 21, 25)) }, -10, 8); int[] cols = { 0x3B82F6, 0x34C759 }; var ink = new SolidColorBrush(colour >= 0 ? Tint_(colour) : Colors.White);
        for (int i = 0; i < 2; i++)
        {
            double x = 14 + i * 29, m = x + 11.5; if (style == "Frame") On_(c, new Border { Width = 27, Height = 27, CornerRadius = new CornerRadius(8.5), BorderBrush = ink, BorderThickness = new Thickness(1.5), Opacity = i == 0 ? 1 : .55 }, x - 2, 12); On_(c, new Border { Width = 23, Height = 23, CornerRadius = new CornerRadius(7), Background = new SolidColorBrush(Tint_(cols[i])) }, x, 14); double w = style == "Lines" ? i == 0 ? 15 : 9 : i == 0 ? 7 : 3; if (style == "Frame") continue;
            On_(c, new Border { Width = w, Height = 3, CornerRadius = new CornerRadius(1.5), Background = ink, Effect = style == "Glow" ? new DropShadowEffect { Color = ink.Color, BlurRadius = 11, ShadowDepth = 0, Opacity = 1 } : null }, m - w / 2, 41);
        }
        return c;
    }
    static FrameworkElement ClockSample(string face)
    {
        var c = new Canvas { Width = 48, Height = 48 }; c.Children.Add(new Border { Width = 48, Height = 48, CornerRadius = new CornerRadius(13), Background = C(Light ? "#E3E5EA" : "#3A3B41") }); var ink = Txt; Brush hot = C("#FF9F0A"); const double m = 24;
        void L(double deg, double a, double b, double w, Brush q) { double r = deg * Math.PI / 180, s = Math.Sin(r), k = -Math.Cos(r); c.Children.Add(new Line { X1 = m + s * a, Y1 = m + k * a, X2 = m + s * b, Y2 = m + k * b, Stroke = q, StrokeThickness = w, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round }); } void T(string s, double x, double y, double size, Brush q, double o = 1) { var t = new TextBlock { Text = s, FontSize = size, FontWeight = FontWeights.SemiBold, Foreground = q, Opacity = o, Width = 40, TextAlignment = TextAlignment.Center }; On_(c, t, x - 20, y); }
        switch (face)
        {
            case "Digital": T("10", m, 3, 17, ink); T("24", m, 21, 17, ink, .55); break;
            case "Dotted": string[] ten = { "##..###", ".#..#.#", ".#..#.#", ".#..#.#", "###.###" }, four = { "###.#.#", "..#.#.#", "###.###", "#.....#", "###...#" }; for (int j = 0; j < 5; j++) for (int i = 0; i < 7; i++) { if (ten[j][i] == '#') On_(c, new Ellipse { Width = 3, Height = 3, Fill = ink }, 11.5 + i * 3.6, 5 + j * 3.6); if (four[j][i] == '#') On_(c, new Ellipse { Width = 3, Height = 3, Fill = hot }, 11.5 + i * 3.6, 26 + j * 3.6); } break;
            case "Rings": void Arc(double r, double part, Brush q) { double a = part * 2 * Math.PI; var g = new StreamGeometry(); using (var k = g.Open()) { k.BeginFigure(new Point(m, m - r), false, false); k.ArcTo(new Point(m + r * Math.Sin(a), m - r * Math.Cos(a)), new Size(r, r), 0, part > .5, SweepDirection.Clockwise, true, false); } c.Children.Add(new Path { Data = g, Stroke = q, StrokeThickness = 3, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round }); } Arc(18.5, .4, hot); Arc(13.5, .86, ink); T("10:24", m, 18.5, 8, ink); break;
            default: if (face == "Minimal") for (int i = 0; i < 4; i++) L(i * 90, 15, 18, 1.8, ink); else if (face == "Roman") { T("XII", m, 3, 8, ink); T("VI", m, 34, 8, ink); T("III", 41, 18.5, 8, ink); T("IX", 7.5, 18.5, 8, ink); } else for (int i = 0; i < 12; i++) L(i * 30, i % 3 == 0 ? 15.5 : 17, 19, i % 3 == 0 ? 1.6 : 1, ink); L(312, 0, 8.5, 2.4, ink); L(144, 0, 12.5, 1.8, ink); On_(c, new Ellipse { Width = 4.4, Height = 4.4, Fill = hot }, m - 2.2, m - 2.2); break;
        }
        return c;
    }
    static FrameworkElement FontSample(string font) => new Border { Width = SW, Height = SH, CornerRadius = new CornerRadius(7), Background = C(Light ? "#E3E5EA" : "#3A3B41"), Child = new TextBlock { Text = "Aa 24", FontFamily = new FontFamily(font + ", Segoe UI"), FontSize = 19, Foreground = Txt, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
}
