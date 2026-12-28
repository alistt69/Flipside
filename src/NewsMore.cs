using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Flipside;

/// <summary>The moving pictures for 1.2.</summary>
public static partial class News
{
    static Border Tile(double u, int rgb, bool round = false) => new() { Width = u, Height = u, CornerRadius = new CornerRadius(round ? u / 2 : u * .3), Background = new LinearGradientBrush(Stage.B(rgb).Color, Color.Multiply(Stage.B(rgb).Color, .86f), 90) };
    static Border Slab(double w, double h, int back, double a = .95) { var b = Stage.Glass(w, h, 18); b.Background = Stage.B(back, a); return b; }
    static StackPanel Lines(int ink, params double[] w) { var s = new StackPanel { Margin = new Thickness(16, 16, 0, 0) }; for (int i = 0; i < w.Length; i++) s.Children.Add(new Border { Width = w[i], Height = i == 0 ? 11 : 6, CornerRadius = new CornerRadius(3), Background = Stage.B(ink, i == 0 ? .85 : .4), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 10) }); return s; }
    static readonly int[] apps = { 0x4AA8FF, 0xFFB340, 0x6EE7A8, 0xE0607A, 0xA98BFF, 0x2BB3C0 };

    static Stage OneClick()
    {
        const double each = 2.5; var looks = new[] { ("blackhole", "After hours", 0x101216, 0xF4F1EA, 0x101216, 0xF4F1EA), ("paper", "Sunday paper", 0xF4EFE4, 0x1C1A17, 0xC8372C, 0xFFF3EE), ("fern", "Greenhouse", 0x1F4A36, 0xE9F3E4, 0x9FE6C0, 0x0A2E1D) }; var s = new Stage(null) { Long = each * looks.Length }; var mouse = Stage.Mouse();
        var all = looks.Select((l, n) =>
        {
            var c = new Canvas { Width = Stage.W, Height = Stage.H }; var r = new Rectangle { Width = Stage.W, Height = Stage.H }; Stage.Paper(l.Item1, r); c.Children.Add(r); void Add(UIElement e, double x, double y) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); c.Children.Add(e); }
            var a = Slab(190, 92, l.Item3); a.Child = Lines(l.Item4, 90, 150, 120); Add(a, 30, 42); var b = Slab(92, 92, l.Item5); b.Child = Lines(l.Item6, 40, 56, 48); Add(b, 232, 42); double x = (Stage.W - 268) / 2; Add(Stage.Glass(268, 54, 17), x, Stage.H - 64);
            for (int i = 0; i < 6; i++) { double px = x + 11 + i * 42; if (n == 0) for (int q = 0; q < 25; q++) { var d = new Ellipse { Width = 5.4, Height = 5.4, Fill = Stage.B(0xFFFFFF, (q * 7 + i * 5) % 4 == 0 ? .35 : .95) }; Add(d, px + q % 5 * 7.2, Stage.H - 55 + q / 5 * 7.2); } else Add(n == 1 ? Tile(36, apps[i]) : Tile(36, 0x3DB35F, true), px, Stage.H - 55); } return s.Put(c, 0, 0);
        }).ToArray(); var word = Stage.Say("", 14, .95, true); word.HorizontalAlignment = HorizontalAlignment.Center; var chip = s.Put(Stage.Glass(140, 34, 17, word), Stage.W - 172, 54); s.Children.Add(mouse);
        s.Step = t =>
        {
            int k = Math.Min((int)(t / each), looks.Length - 1); double q = t - k * each, grow = Stage.In(q, each - .75, .75), z = 1 - .1 * Math.Max(0, 1 - Math.Abs(q - each + .8) / .12); int next = (k + 1) % looks.Length; word.Text = grow > .4 ? looks[next].Item2 : looks[k].Item2; chip.RenderTransformOrigin = new Point(.5, .5); chip.RenderTransform = new ScaleTransform(z, z); Stage.At(mouse, Stage.W - 96, 74);
            for (int i = 0; i < all.Length; i++) { Panel.SetZIndex(all[i], i == k ? 1 : i == next ? 2 : 0); all[i].Visibility = i == k || i == next && grow > 0 ? Visibility.Visible : Visibility.Hidden; all[i].Clip = i == next ? new EllipseGeometry(new Point(Stage.W - 100, 70), 760 * grow, 760 * grow) : null; } Panel.SetZIndex(chip, 5); Panel.SetZIndex(mouse, 6);
        }; return s;
    }

    static Stage Browse()
    {
        var ids = new[] { ("tide", "Tide"), ("galaxy", "Galaxy"), ("petals", "Petals"), ("retro", "Retro print"), ("eclipse", "Eclipse") }; const double each = 1.6, w = 330, h = 186; var s = new Stage(null) { Long = each * ids.Length }; s.Background = Stage.B(0x0B0C10);
        var glow = ids.Select(i => { var r = new Rectangle { Width = Stage.W, Height = Stage.H, Opacity = 0, Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 60 } }; Stage.Paper(i.Item1, r); return s.Put(r, 0, 0); }).ToArray(); var cards = ids.Select(i => { var r = new Rectangle { Width = w, Height = h, RadiusX = 18, RadiusY = 18, Stroke = Stage.B(0xFFFFFF, .25) }; Stage.Paper(i.Item1, r); r.RenderTransformOrigin = new Point(.5, .5); return s.Put(r, 0, 0); }).ToArray(); var name = Stage.Say("", 16, 1, true); name.Width = Stage.W; name.TextAlignment = TextAlignment.Center; s.Put(name, 0, 248); int n = ids.Length;
        s.Step = t =>
        {
            int k = (int)(t / each) % n; double p = k + Stage.In(t - k * each, each - .6, .6); name.Text = ids[(int)Math.Round(p) % n].Item2; name.Opacity = 1 - 2 * Math.Abs(p - Math.Round(p));
            for (int i = 0; i < n; i++) { double d = i - p; while (d > n / 2.0) d -= n; while (d < -n / 2.0) d += n; double a = Math.Abs(d), z = 1 - .2 * Math.Min(1, a); cards[i].Opacity = Math.Clamp(1 - .62 * a, 0, 1) * (a > 1.6 ? 0 : 1); cards[i].RenderTransform = new ScaleTransform(z, z); Stage.At(cards[i], (Stage.W - w) / 2 + d * (w * .92), 42); Panel.SetZIndex(cards[i], 10 - (int)(a * 3)); glow[i].Opacity = .45 * Math.Max(0, 1 - a); }
        }; return s;
    }

    static Stage Song()
    {
        var s = new Stage("graphite") { Long = 8.4 }; s.Bar(); var words = new[] { "Headphones on", "Nowhere to go", "Turn it up", "Let the room glow" }; const int n = 48; var bars = Enumerable.Range(0, n).Select(i => s.Put(new Rectangle { Width = 7, RadiusX = 3.5, RadiusY = 3.5, Fill = new LinearGradientBrush(Color.FromRgb(255, 176, 130), Color.FromRgb(234, 98, 59), 90) }, 26 + i * 13.5, 0)).ToArray();
        var pill = Stage.Glass(360, 128, 26); pill.Background = Stage.B(0x08090C, .93); s.Put(pill, (Stage.W - 360) / 2, 36); var g = new Canvas { ClipToBounds = true, Margin = new Thickness(108, 10, 12, 10) }; var cover = new Border { Width = 76, Height = 76, CornerRadius = new CornerRadius(15), Background = Stage.B(0xF25C3B), Child = Stage.Sym("\uE8D6", 34), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(18, 0, 0, 0) }; var both = new Grid(); both.Children.Add(cover); both.Children.Add(g); pill.Child = both;
        var say = words.Select(w => { var t = Stage.Say(w, 18, 1, true); g.Children.Add(t); return t; }).ToArray();
        s.Step = t =>
        {
            double here = Stage.In(t, .1, .5) - Stage.In(t, 8, .35), line = 0; for (int i = 1; i < words.Length; i++) line += Stage.In(t, .6 + i * 1.8, .45); pill.Opacity = here; Canvas.SetTop(pill, 36 - 24 * (1 - here)); for (int i = 0; i < say.Length; i++) { double d = i - line; Canvas.SetTop(say[i], 40 + d * 34); say[i].Opacity = Math.Clamp(1 - .66 * Math.Abs(d), .0, 1); }
            for (int i = 0; i < n; i++) { double u = Math.Abs(i + .5 - n / 2.0) / (n / 2.0), v = (.25 + .75 * Math.Abs(Math.Sin(t * (2.2 + i % 5 * .5) + i * 1.7))) * (1 - .72 * u) * (.6 + .4 * Math.Abs(Math.Sin(t * 3.3))), h = 8 + 104 * v * here; bars[i].Height = h; Canvas.SetTop(bars[i], 286 - h); }
        }; return s;
    }

    static Stage Yours()
    {
        const double each = 1.9; var pairs = new[] { (0x101216, 0xF4F1EA), (0xFFD56A, 0x33270A), (0xCDB9FF, 0x24143F), (0xC8372C, 0xFFF3EE) }; var s = new Stage("dunes") { Long = each * pairs.Length }; var a = s.Put(new Border { Width = 188, Height = 188, CornerRadius = new CornerRadius(32) }, 150, 56); var day = Stage.Say(DateTime.Now.ToString("dddd"), 20, 1, true); var time = Stage.Say(DateTime.Now.ToString("HH:mm"), 56, 1, true); var date = Stage.Say(DateTime.Now.ToString("d MMMM"), 14, 1, true); var st = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; foreach (var x in new[] { day, time, date }) { x.HorizontalAlignment = HorizontalAlignment.Center; st.Children.Add(x); } a.Child = st;
        var box = Slab(212, 188, 0x1E1E20, .96); var rows = new StackPanel { Margin = new Thickness(16, 14, 16, 0) }; foreach (var (w, z) in new[] { ("Day", "Medium"), ("Time", "Huge"), ("Date", "Small") }) { var r = new Grid { Height = 32 }; r.Children.Add(Stage.Say(w, 13)); var q = Stage.Say(z, 12.5, .6); q.HorizontalAlignment = HorizontalAlignment.Right; r.Children.Add(q); rows.Children.Add(r); } var dots = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) }; var rings = pairs.Select(p => { var e = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(17), BorderThickness = new Thickness(2.5), Padding = new Thickness(3), Margin = new Thickness(0, 0, 10, 0), Child = new Ellipse { Fill = Stage.B(p.Item1), Stroke = Stage.B(0xFFFFFF, .3), StrokeThickness = 1 } }; dots.Children.Add(e); return e; }).ToArray(); rows.Children.Add(dots); box.Child = rows; s.Put(box, 356, 56); var mouse = s.Put(Stage.Mouse(), 0, 0);
        static Color Blend(int p, int q, double k) => Color.FromRgb((byte)Stage.Mix(p >> 16 & 255, q >> 16 & 255, k), (byte)Stage.Mix(p >> 8 & 255, q >> 8 & 255, k), (byte)Stage.Mix(p & 255, q & 255, k));
        s.Step = t => { int k = Math.Min((int)(t / each), pairs.Length - 1), n = (k + 1) % pairs.Length; double q = t - k * each, go = Stage.In(q, each - .75, .45), on = Stage.In(q, each - .3, .3); a.Background = new SolidColorBrush(Blend(pairs[k].Item1, pairs[n].Item1, on)); foreach (var x in new[] { day, time, date }) x.Foreground = new SolidColorBrush(Blend(pairs[k].Item2, pairs[n].Item2, on)); for (int i = 0; i < rings.Length; i++) rings[i].BorderBrush = i == (on > .3 ? n : k) ? Flipside.SettingsWindow.Blue : Brushes.Transparent; Stage.At(mouse, 390 + 44 * Stage.Mix(k, n, go), 206); }; return s;
    }

    /// <summary>The Island opening up for headphones that just connected.</summary>
    static Stage Hello()
    {
        var s = new Stage("tide") { Long = 7 }; const double W = 350, H = 86; var pill = new Border { Background = Stage.B(0x0A0B0E, .9), BorderBrush = Stage.B(0xFFFFFF, .22), BorderThickness = new Thickness(1), ClipToBounds = true }; s.Put(pill, 0, 0); var inside = new Canvas { Width = W, Height = H }; pill.Child = inside;
        T In<T>(T e, double x, double y) where T : UIElement { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); inside.Children.Add(e); return e; } var buds = new Canvas { Width = 48, Height = 48, RenderTransformOrigin = new Point(.5, .5) }; In(buds, 22, 19);
        for (int k = -1; k <= 1; k += 2) { var one = new Canvas { RenderTransform = new RotateTransform(k * -9, 24 + k * 11, 24) }; void E(double x, double y, double r, int c) { var e = new Ellipse { Width = r * 2, Height = r * 2, Fill = Stage.B(c) }; Canvas.SetLeft(e, 24 + x - r); Canvas.SetTop(e, 24 + y - r); one.Children.Add(e); } var stem = new Border { Width = 7, Height = 26, CornerRadius = new CornerRadius(3.5), Background = Stage.B(0xF6F6F8) }; Canvas.SetLeft(stem, 24 + k * 12.5 - 3.5); Canvas.SetTop(stem, 17); one.Children.Add(stem); E(k * 10, -9.5, 8.6, 0xF6F6F8); E(k * 5.2, -8.5, 4.6, 0xBDC2CC); E(k * 4.4, -8.4, 3, 0x292B33); buds.Children.Add(one); }
        In(Stage.Say("AirPods Pro", 17, 1, true), 90, 20); var sub = In(Stage.Say("Connected", 14, .62, false), 90, 45); var more = In(Stage.Say("L 80%   R 90%   Case 60%", 14, .62, false), 90, 45); In(new Ellipse { Width = 48, Height = 48, Stroke = Stage.B(0xFFFFFF, .15), StrokeThickness = 4.4 }, W - 70, 19); var arc = In(new System.Windows.Shapes.Path { Stroke = Stage.B(0x34D35C), StrokeThickness = 4.4, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round }, W - 70, 19); var n = Stage.Say("80", 16, 1, true); n.Width = 48; n.TextAlignment = TextAlignment.Center; In(n, W - 70, 32);
        s.Step = t =>
        {
            double open = Stage.In(t, .7, .5) - Stage.In(t, 5.9, .4), w = Stage.Mix(70, W, open), h = Stage.Mix(24, H, open); pill.Width = w; pill.Height = h; pill.CornerRadius = new CornerRadius(Math.Min(h / 2, 28)); pill.Opacity = Math.Clamp(Stage.In(t, .4, .3) - Stage.In(t, 6.2, .3), 0, 1); Stage.At(pill, (Stage.W - w) / 2, 96); inside.Opacity = Math.Clamp(open * 2 - 1, 0, 1); double z = .5 + .5 * Stage.In(t, .9, .5); buds.RenderTransform = new ScaleTransform(z, z);
            double part = Math.Max(.002, .8 * Stage.In(t, 1.3, 1.1)), a = part * 2 * Math.PI, m = 24, r = 21.8; var g = new StreamGeometry(); using (var k = g.Open()) { k.BeginFigure(new Point(m, m - r), false, false); k.ArcTo(new Point(m + r * Math.Sin(a), m - r * Math.Cos(a)), new Size(r, r), 0, part > .5, SweepDirection.Clockwise, true, false); } arc.Data = g; double swap = Stage.In(t, 2.9, .3); sub.Opacity = 1 - swap; more.Opacity = swap;
        }; return s;
    }
    /// <summary>A dock and a clock that keep changing what they're made of.</summary>
    static Stage Parts()
    {
        const double U = 52, G = 15; var s = new Stage("dunes") { Long = 9 }; double len = 5 * U + 4 * G + 30, x0 = (Stage.W - len) / 2, y0 = 224; (string icons, string shape, int back, double see, double round)[] looks = { ("Default", "Glass tiles", 0xFFFFFF, .20, 22), ("Neon", "Hexagons", 0x101114, .55, 40), ("Pastel", "Flowers", 0xFFFFFF, .72, 40), ("Pixel", "Squares", 0x232428, 1, 3), ("Outline", "Circles", 0xEC4F93, .85, 40), ("Bold", "Leaves", 0x000000, 0, 22) };
        var faces = new[] { "Classic", "Rings", "Minimal", "Dotted", "Digital", "Roman" }; var sets = new List<(FrameworkElement[] all, double x)>();
        for (int i = 0; i < looks.Length; i++)
        {
            var l = looks[i]; var all = new List<FrameworkElement>(); all.Add(s.Put(new Border { Width = len, Height = U + 30, CornerRadius = new CornerRadius(l.round), Background = Stage.B(l.back, l.see), BorderBrush = Stage.B(0xFFFFFF, l.see is > 0 and < .8 ? .45 : 0), BorderThickness = new Thickness(1) }, x0, y0));
            for (int k = 0; k < 5; k++) { var p = new Viewbox { Width = U, Height = U, Child = SettingsWindow.Sample(l.icons, l.shape, new[] { 0xF2B632, 0x5865F2, 0x1ED760, 0xEF4B4B, 0x2F9BF6 }[k]) }; all.Add(s.Put(p, x0 + 15 + k * (U + G), y0 + 15)); }
            all.Add(s.Put(new Viewbox { Width = 112, Height = 112, Child = SettingsWindow.Face(faces[i]) }, Stage.W / 2 - 56, 78)); foreach (var a in all) a.Opacity = 0; sets.Add((all.ToArray(), 0));
        }
        s.Step = t => { for (int i = 0; i < sets.Count; i++) { double a = i * 1.5, o = i == 0 ? 1 - Stage.In(t, 1.4, .25) + Stage.In(t, 8.75, .25) : Stage.In(t, a - .1, .25) - Stage.In(t, a + 1.4, .25), z = .94 + .06 * Math.Clamp(o, 0, 1); foreach (var e in sets[i].all) { e.Opacity = Math.Clamp(o, 0, 1); e.RenderTransformOrigin = new Point(.5, .5); e.RenderTransform = new ScaleTransform(z, z); } } };
        return s;
    }
    static Stage Tongues()
    {
        var say = new[] { ("Hello", "English"), ("Hallo", "Deutsch"), ("Hola", "Español"), ("Bonjour", "Français"), ("Olá", "Português") }; const double each = 1.5; var s = new Stage("silk") { Long = each * say.Length }; L.Raw = true;
        var big = say.Select(p => { var t = Stage.Say(p.Item1, 62, 1, true); t.Width = Stage.W; t.TextAlignment = TextAlignment.Center; return s.Put(t, 0, Stage.H / 2 - 74); }).ToArray(); var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(7, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center };
        var chips = say.Select(p => { var t = Stage.Say(p.Item2, 12.5, 1, true); t.HorizontalAlignment = HorizontalAlignment.Center; var b = new Border { Width = 82, Height = 28, CornerRadius = new CornerRadius(14), Child = t }; row.Children.Add(b); return b; }).ToArray(); L.Raw = false;
        double w = 82 * say.Length + 16; s.Put(Stage.Glass(w, 42, 21, row), (Stage.W - w) / 2, Stage.H / 2 + 26);
        s.Step = t =>
        {
            int k = Math.Min((int)(t / each), say.Length - 1); double q = t - k * each;
            for (int i = 0; i < say.Length; i++) { double p = i == k ? Stage.In(q, 0, .35) - Stage.In(q, each - .25, .25) : 0; big[i].Opacity = Math.Clamp(p, 0, 1); big[i].RenderTransform = new TranslateTransform(0, i == k && q < each / 2 ? (1 - p) * 14 : (1 - p) * -10); chips[i].Background = Stage.B(0xFFFFFF, i == k ? .30 : 0); }
        }; return s;
    }

    static Stage Dots()
    {
        const double U = 46, G = 14; string[][] art = { new[] { "..###..", ".#####.", "##...##", "##...##", "##...##", ".#####.", "..###.." }, new[] { "#######", "#.....#", "#.###.#", "#.###.#", "#.....#", "#######", "...#..." }, new[] { "...#...", "..###..", ".#####.", "#######", "..###..", "..###..", "..###.." }, new[] { "##...##", "##...##", ".##.##.", "..###..", ".##.##.", "##...##", "##...##" }, new[] { "#######", ".......", "#####..", ".......", "#######", ".......", "####..." } };
        var s = new Stage("tide") { Long = 8 }; double len = 5 * U + 4 * G + 28, x0 = (Stage.W - len) / 2, y0 = 206; s.Put(Stage.Glass(len, U + 28, 22), x0, y0); var set = new List<(Border full, Canvas dots)>();
        for (int i = 0; i < 5; i++) { double x = x0 + 14 + i * (U + G); s.Put(new Border { Width = U, Height = U, CornerRadius = new CornerRadius(14), Background = Stage.B(0xFFFFFF, .14) }, x, y0 + 14); Canvas Draw(int ink) { var c = new Canvas { Width = U, Height = U }; for (int j = 0; j < 7; j++) for (int k = 0; k < 7; k++) if (art[i][j][k] == '#') { var d = new Ellipse { Width = 3.8, Height = 3.8, Fill = Stage.B(ink) }; Canvas.SetLeft(d, 7 + k * 4.7); Canvas.SetTop(d, 7 + j * 4.7); c.Children.Add(d); } return c; } var dots = s.Put(Draw(0xFFFFFF), x, y0 + 14); var full = Tile(U, apps[i]); full.Child = Draw(0xFFFFFF); s.Put(full, x, y0 + 14); set.Add((full, dots)); }
        var fold = Stage.Glass(214, 112, 22); var inn = new StackPanel { Margin = new Thickness(0, 12, 0, 0) }; var tl = Stage.Say("Games", 13.5, 1, true); tl.HorizontalAlignment = HorizontalAlignment.Center; inn.Children.Add(tl); var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) }; for (int i = 2; i < 5; i++) { var q = Tile(44, apps[i]); q.Margin = new Thickness(8, 0, 8, 0); row.Children.Add(q); } inn.Children.Add(row); fold.Child = inn; double fx = x0 + 14 + 4 * (U + G) + U / 2; s.Put(fold, fx - 107, 80); var mouse = s.Put(Stage.Mouse(), 0, 0);
        s.Step = t =>
        {
            double go = Stage.In(t, .4, .7), run = Stage.In(t, 1.2, 3), open = Stage.In(t, 4.7, .35) - Stage.In(t, 7.4, .3), mx = Stage.Mix(Stage.Mix(120, x0 + 36, go), fx, run); Stage.At(mouse, mx, Stage.Mix(120, y0 + 40, go)); for (int i = 0; i < 5; i++) { double c = x0 + 14 + i * (U + G) + U / 2, near = go < .9 ? 0 : Math.Clamp(1.25 - Math.Abs(mx - c) / 34, 0, 1); set[i].full.Opacity = near; set[i].dots.Opacity = 1 - near; }
            fold.Opacity = Math.Clamp(open, 0, 1); fold.RenderTransformOrigin = new Point(.5, 1); double z = .86 + .14 * open; fold.RenderTransform = new ScaleTransform(z, z);
        }; return s;
    }

    static Stage Making()
    {
        var s = new Stage("fern") { Long = 7 }; var bar = new Border { Width = Stage.W, Height = 25, Background = Stage.B(0, .34) }; s.Put(bar, 0, 0); var l = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(14, 0, 0, 0) }; bar.Child = l; var im = new Image { Source = Logo.Picture, Width = 15, Height = 15, Margin = new Thickness(0, 0, 12, 0) }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); l.Children.Add(im); foreach (var w in new[] { "Roblox Studio", "File", "Edit", "View", "Test", "Go", "Window" }) { var t = Stage.Say(w, 11.5, .95, w is "Roblox Studio" or "Test"); t.Margin = new Thickness(0, 0, 14, 1); l.Children.Add(t); }
        StackPanel Menu((string a, string b)[] r) { var p = new StackPanel { Margin = new Thickness(6, 7, 6, 0) }; foreach (var (a, b) in r) { var g = new Grid(); var x = Stage.Say(a, 13); x.Margin = new Thickness(11, 0, 0, 1); g.Children.Add(x); var y = Stage.Say(b, 12.5, .55); y.HorizontalAlignment = HorizontalAlignment.Right; y.Margin = new Thickness(0, 0, 11, 1); g.Children.Add(y); p.Children.Add(new Border { Height = 27, CornerRadius = new CornerRadius(7), Child = g }); } return p; }
        var test = s.Put(Stage.Glass(230, 124, 14), 196, 31); var rows = Menu(new[] { ("Play or Pause", "F5"), ("Run", "F8"), ("Stop", "Shift+F5"), ("Server and Clients", "F7") }); test.Child = rows; var last = s.Put(Stage.Glass(230, 178, 14), 430, 90); last.Child = Menu(new[] { ("Recent places", ""), ("Obby v2", ""), ("Tycoon test", ""), ("Lobby", ""), ("New Window", ""), ("Dock Settings…", "") }); ((UIElement)((Border)((StackPanel)last.Child).Children[0]).Child).Opacity = .5; var mouse = s.Put(Stage.Mouse(), 0, 0);
        s.Step = t => { double a = Stage.In(t, .7, .3) - Stage.In(t, 6.5, .3), b = Stage.In(t, 3.4, .35) - Stage.In(t, 6.5, .3), mv = Stage.In(t, 1.2, .9), to = Stage.In(t, 3.9, .9); test.Opacity = Math.Clamp(a, 0, 1); last.Opacity = Math.Clamp(b, 0, 1); double x = Stage.Mix(Stage.Mix(222, 250, mv), 500, to), y = Stage.Mix(Stage.Mix(10, 52, mv), 140, to); Stage.At(mouse, x, y); ((Border)rows.Children[0]).Background = t > 1.7 && t < 4.1 ? Flipside.SettingsWindow.Blue : Brushes.Transparent; ((Border)((StackPanel)last.Child).Children[1]).Background = t > 4.6 && t < 6.5 ? Flipside.SettingsWindow.Blue : Brushes.Transparent; }; return s;
    }
}
