using System.Numerics;
using Vortice.Direct2D1;
using Vortice.Mathematics;

namespace Flipside;

/// <summary>How one part of Flipside looks: what it's made of, its colour (-1 for none) and how round it is (1 is the usual).</summary>
public class PartLook { public string Style { get; set; } = ""; public int Colour { get; set; } = -1; public float Round { get; set; } = 1; }

/// <summary>Every choice that can be made about how things look, and the parts they belong to.</summary>
public static class Styles
{
    public static readonly string[] Icons = { "Default", "Dark", "Transparent", "Tinted", "Dotted", "Outline", "Neon", "Pastel", "Bold", "Mono", "Pixel" };
    public static readonly string[] Shape = { "Glass tiles", "Circles", "Squares", "Hexagons", "Flowers", "Drops", "Leaves", "No tile" };
    public static readonly string[] Dock = { "Glass", "Frosted", "Clear", "Solid", "Outline", "None" }, Bar = { "Shade", "Glass", "Frosted", "Solid", "Pills", "None" }, Island = { "Dark", "Black", "Glass", "Cover" }, Widgets = { "Glass", "Frosted", "Clear", "Solid", "Outline", "None" }, Menus = { "Glass", "Frosted", "Solid" };
    public static readonly string[] Marks = { "Dots", "Lines", "Glow", "Frame" }, Clocks = { "Classic", "Minimal", "Roman", "Rings", "Digital", "Dotted" };
    public static readonly (string name, string font)[] Fonts = { ("Normal", Win.Text), ("Clean", "Bahnschrift"), ("Friendly", "Trebuchet MS"), ("Bookish", "Georgia"), ("Typewriter", Win.Code), ("Handwritten", "Segoe Print"), ("Comic", "Comic Sans MS") };
    public static string Font => Fonts.FirstOrDefault(f => f.name == Config.I.Font).font ?? Win.Text;
    /// <summary>These show an icon's own colours while the mouse is on it.</summary>
    public static bool Shy(string icons) => icons is "Dotted" or "Outline" or "Mono";

    static readonly PartLook plain = new();
    /// <summary>The look of one part: "dock", "bar", "island", "widgets" or "menus".</summary>
    public static PartLook Of(string part) => Config.I.Looks.TryGetValue(part, out var l) && l != null ? l : plain;
    public static string Style(string part) { var s = Of(part).Style; var all = All(part); return all.Contains(s) ? s : all[0]; }
    public static string[] All(string part) => part switch { "bar" => Bar, "island" => Island, "widgets" => Widgets, "menus" => Menus, _ => Dock };
    /// <summary>Changes one part. Makes a new list each time, as another thread may be drawing from the old one.</summary>
    public static void Set(string part, Action<PartLook> change) { var d = Copy(Config.I.Looks); if (!d.TryGetValue(part, out var l)) d[part] = l = new PartLook(); change(l); Config.I.Looks = d; }
    public static Dictionary<string, PartLook> Copy(Dictionary<string, PartLook> from) => (from ?? new()).Where(k => k.Value != null).ToDictionary(k => k.Key, k => new PartLook { Style = k.Value.Style, Colour = k.Value.Colour, Round = k.Value.Round });
    public static string Print(Dictionary<string, PartLook> d) => string.Join(";", (d ?? new()).Where(k => k.Value != null && (k.Value.Colour >= 0 || k.Value.Round != 1 || All(k.Key).Skip(1).Contains(k.Value.Style))).OrderBy(k => k.Key).Select(k => $"{k.Key} {(All(k.Key).Contains(k.Value.Style) ? k.Value.Style : All(k.Key)[0])} {k.Value.Colour} {k.Value.Round:0.00}"));

    public static readonly int[] Colours = { 0x1C1C1F, 0xF4F1EA, 0x2F7CF6, 0x8B5CF6, 0xEC4F93, 0xEF4B4B, 0xF58A3C, 0xF2C12E, 0x3DB35F };
    /// <summary>Puts every style back to how Flipside comes, leaving the wallpaper, widgets and sizes alone.</summary>
    public static void Normal() { Keep(); var c = Config.I; c.Looks = new(); c.Mark = "Dots"; c.MarkColour = -1; c.DockWide = false; c.ClockFace = "Classic"; c.Font = "Normal"; c.IconStyle = "Transparent"; c.IconShape = "Glass tiles"; Config.Changed(); }
    static readonly Random dice = new();
    /// <summary>A new look out of nowhere, made of things that go together.</summary>
    public static void Surprise()
    {
        Keep(); var c = Config.I; T One<T>(params T[] a) => a[dice.Next(a.Length)]; int col = Colours[dice.Next(2, Colours.Length)];
        string icons; do icons = Icons[dice.Next(Icons.Length)]; while (icons == c.IconStyle); c.IconStyle = icons; c.IconColour = col; c.IconShape = Shape[dice.Next(Shape.Length)]; c.Mark = Marks[dice.Next(Marks.Length)]; c.MarkColour = One(-1, col); c.ClockFace = Clocks[dice.Next(Clocks.Length)]; c.Font = One("Normal", "Normal", "Clean", "Friendly", "Bookish", "Typewriter"); c.DockWide = dice.Next(5) == 0;
        float round = One(.35f, .7f, 1, 1, 1.4f); bool dye = dice.Next(3) == 0; string dock = Dock[dice.Next(Dock.Length)];
        c.Looks = new() { ["dock"] = new() { Style = dock, Colour = dye ? col : -1, Round = round }, ["widgets"] = new() { Style = One("Glass", "Frosted", dock), Colour = dye ? col : -1, Round = round }, ["bar"] = new() { Style = Bar[dice.Next(Bar.Length)] }, ["island"] = new() { Style = Island[dice.Next(Island.Length)] } }; Config.Changed();
    }
    static void Keep() => Config.I.Before = Setups.Now("Before");
}

/// <summary>The outlines an icon tile can have. Each is a line all the way around, given as how far it is from the middle in every direction.</summary>
public static class Shapes
{
    const int N = 720; static readonly Dictionary<string, float[]> made = new(); static readonly Dictionary<string, ID2D1PathGeometry> geo = new();
    public static bool Odd(string s) => s is "Squares" or "Hexagons" or "Flowers" or "Drops" or "Leaves";
    static float[] Table(string s) { lock (made) { if (made.TryGetValue(s, out var t)) return t; t = new float[N]; for (int i = 0; i < N; i++) t[i] = Far(s, i * MathF.Tau / N); float m = s is "Hexagons" or "Flowers" ? t.Max() : 1; for (int i = 0; i < N; i++) t[i] /= m; return made[s] = t; } }
    static float Far(string s, float a)
    {
        float c = MathF.Abs(MathF.Cos(a)), n = MathF.Abs(MathF.Sin(a)); float Round(float p) => 1 / MathF.Pow(MathF.Pow(c, p) + MathF.Pow(n, p), 1 / p); bool right = MathF.Cos(a) > 0, down = MathF.Sin(a) > 0;
        if (s == "Hexagons") { float t = 0; for (int i = 0; i < 3; i++) t += MathF.Pow(MathF.Abs(MathF.Cos(a - i * MathF.PI / 3)), 20); return 1 / MathF.Pow(t, 1 / 20f); }
        return s switch { "Flowers" => .87f + .13f * MathF.Pow(MathF.Abs(MathF.Cos(4 * a)), .7f), "Drops" => Round(right && down ? 9 : 2.05f), "Leaves" => Round(right == down ? 9 : 2.05f), _ => Round(10) };
    }
    /// <summary>How far the edge is from the middle this way, where 1 is half the width of the tile.</summary>
    public static float Reach(string s, float dx, float dy) { var t = Table(s); float a = MathF.Atan2(dy, dx) / MathF.Tau; a = (a < 0 ? a + 1 : a) * N; int i = (int)a % N; float f = a - (int)a; return t[i] * (1 - f) + t[(i + 1) % N] * f; }
    public static float Mask(string s, float x, float y, int O, float inset) { float dx = x - O / 2f, dy = y - O / 2f, d = MathF.Sqrt(dx * dx + dy * dy); return d < 1 ? 1 : Math.Clamp((O / 2f - inset) * Reach(s, dx, dy) - d + .5f, 0, 1); }
    /// <summary>The outline as points, for a tile one wide.</summary>
    public static IEnumerable<Vector2> Points(string s) { var t = Table(s); for (int i = 0; i < N; i += 3) { float a = i * MathF.Tau / N; yield return new(.5f + .5f * t[i] * MathF.Cos(a), .5f + .5f * t[i] * MathF.Sin(a)); } }
    /// <summary>For drawing on a panel, one wide. Call with Gpu.Lock held.</summary>
    public static ID2D1PathGeometry Geo(string s) { if (geo.TryGetValue(s, out var g)) return g; g = Gpu.D2F.CreatePathGeometry(); using var k = g.Open(); bool first = true; foreach (var p in Points(s)) { if (first) k.BeginFigure(p, FigureBegin.Filled); else k.AddLine(p); first = false; } k.EndFigure(FigureEnd.Closed); k.Close(); return geo[s] = g; }
}

/// <summary>The icon styles that are made out of another one.</summary>
public static partial class Icons
{
    static byte B8(float v) => (byte)(Math.Clamp(v, 0, 1) * 255 + .5f);
    static bool Extra(string style) => style is "Outline" or "Neon" or "Pastel" or "Bold" or "Mono" or "Pixel";
    static byte[] BakeExtra(byte[] src, string style, string shape, int O)
    {
        if (style is "Mono" or "Pixel")
        {
            var d = Bake(src, "Default", 0, shape, O); if (d == null) return null; if (style == "Pixel") return Pixels(d, O);
            for (int i = 0; i < d.Length; i += 4) { float a = d[i + 3] / 255f; if (a <= 0) continue; float l = Lum(d[i + 2], d[i + 1], d[i]) / 255f / a; l = Math.Clamp((l - .5f) * 1.18f + .5f, 0, 1); d[i] = d[i + 1] = d[i + 2] = B8(l * a); } return d;
        }
        var m = Bake(src, "Transparent", 0, shape, O); if (m == null) return null; var (r, g, b, grey) = Hue(src); bool bare = shape == "No tile"; var o = new byte[O * O * 4];
        double cover = 0; for (int i = 3; i < m.Length; i += 4) cover += m[i]; bool picture = cover / (255.0 * O * O) > .72;
        if (style is "Outline" or "Neon")
        {
            var e = Edges(m, O); if (style == "Outline") { for (int i = 0; i < e.Length; i++) o[i * 4] = o[i * 4 + 1] = o[i * 4 + 2] = o[i * 4 + 3] = B8(e[i]); return o; }
            if (grey) (r, g, b) = (.55f, .85f, 1); float top = Math.Max(r, Math.Max(g, b)); (r, g, b) = (r / top, g / top, b / top); float low = Math.Min(r, Math.Min(g, b)); (r, g, b) = (Math.Max(.12f, r - low * .6f), Math.Max(.12f, g - low * .6f), Math.Max(.12f, b - low * .6f)); var glow = Soften(e, O, O / 14); var near = Soften(e, O, O / 48);
            Parallel.For(0, O, y => { for (int x = 0; x < O; x++) { int k = y * O + x, i = k * 4; float t = Math.Clamp(e[k], 0, 1), h = Math.Clamp(glow[k] * 1.5f + near[k] * .55f, 0, 1), q = bare ? 1 : Mask(x + .5f, y + .5f, O, shape), v = y / (float)O, bg = bare ? 0 : .085f - .035f * v; float C(float c) => Math.Min(1, bg + c * h * .75f + (c * .35f + .65f) * t); float a = bare ? Math.Clamp(Math.Max(t, h * .8f), 0, 1) : 1; o[i] = B8(Math.Min(a, C(b)) * q); o[i + 1] = B8(Math.Min(a, C(g)) * q); o[i + 2] = B8(Math.Min(a, C(r)) * q); o[i + 3] = B8(a * q); } }); return o;
        }
        var full = picture ? Bake(src, "Default", 0, shape, O) : null; bool bold = style == "Bold"; if (grey) (r, g, b) = bold ? (.23f, .25f, .29f) : (.50f, .54f, .60f);
        if (full != null) { if (bold) return full; for (int i = 0; i < full.Length; i += 4) { float a = full[i + 3]; for (int c = 0; c < 3; c++) full[i + c] = (byte)(full[i + c] * .62f + a * .38f); } return full; }
        Parallel.For(0, O, y =>
        {
            float v = y / (float)O; for (int x = 0; x < O; x++)
            {
                int i = (y * O + x) * 4; float a = m[i + 3] / 255f, q = bare ? 1 : Mask(x + .5f, y + .5f, O, shape), lit = a > 0 ? m[i + 2] / 255f / a : 0;
                float C(float c) { if (bare) return (bold ? (grey ? .80f : c) * (.42f + .62f * lit) : (c * .55f + .40f) * (.62f + .40f * lit)) * a; float back = bold ? Math.Min(1, c * (1.10f - .24f * v)) : 1 - (1 - c) * (.30f + .07f * v), ink = bold ? lit : c * .52f * (1.9f - 1.12f * lit); return back * (1 - a) + ink * a; }
                o[i] = B8(C(b) * q); o[i + 1] = B8(C(g) * q); o[i + 2] = B8(C(r) * q); o[i + 3] = B8(bare ? a : q);
            }
        }); return o;
    }
    /// <summary>Which of the sixteen squares in a row are on the tile, first and last.</summary>
    public static (int a, int b) PixelRow(string shape, int j) { int a = 16, b = -1; for (int i = 0; i < 16; i++) if (Mask(i * 12 + 6, j * 12 + 6, 192, shape) > .5f) { a = Math.Min(a, i); b = i; } return (a, b); }
    /// <summary>The colour an icon is mostly made of, and whether it hasn't really got one.</summary>
    static (float r, float g, float b, bool grey) Hue(byte[] s)
    {
        var sum = new double[24, 4]; double all = 0; for (int i = 0; i < s.Length; i += 16) { float a = s[i + 3] / 255f; if (a < .5f) continue; float b = s[i] / 255f, g = s[i + 1] / 255f, r = s[i + 2] / 255f, hi = Math.Max(r, Math.Max(g, b)), lo = Math.Min(r, Math.Min(g, b)), d = hi - lo; all++; if (d < .16f) continue; float h = hi == r ? ((g - b) / d + 6) % 6 : hi == g ? (b - r) / d + 2 : (r - g) / d + 4; int k = (int)(h * 4) % 24; float w = d * d; sum[k, 0] += r * w; sum[k, 1] += g * w; sum[k, 2] += b * w; sum[k, 3] += w; }
        int best = 0; double most = 0; for (int k = 0; k < 24; k++) { double w = sum[k, 3] + .6 * (sum[(k + 1) % 24, 3] + sum[(k + 23) % 24, 3]); if (w > most) { most = w; best = k; } } if (most < all * .012 || sum[best, 3] <= 0) return (.6f, .6f, .6f, true); double t = sum[best, 3]; return ((float)(sum[best, 0] / t), (float)(sum[best, 1] / t), (float)(sum[best, 2] / t), false);
    }
    /// <summary>A line of even width along every edge in the picture.</summary>
    static float[] Edges(byte[] m, int O)
    {
        float r = O * .017f; int R = (int)MathF.Ceiling(r); var near = new List<(int x, int y)>(); for (int y = -R; y <= R; y++) for (int x = -R; x <= R; x++) if (x * x + y * y <= r * r + .5f) near.Add((x, y)); var o = new float[O * O];
        Parallel.For(0, O, y => { for (int x = 0; x < O; x++) { int hi = 0, lo = 255; foreach (var (dx, dy) in near) { int u = x + dx, v = y + dy, q = u < 0 || v < 0 || u >= O || v >= O ? 0 : m[(v * O + u) * 4 + 2]; if (q > hi) hi = q; if (q < lo) lo = q; } o[y * O + x] = Smooth(.22f, .62f, (hi - lo) / 255f); } }); return o;
    }
    static float[] Soften(float[] a, int O, int r)
    {
        r = Math.Max(1, r); for (int pass = 0; pass < 2; pass++) { var b = new float[a.Length]; var c = new float[a.Length]; float n = 2 * r + 1; Parallel.For(0, O, y => { float s = 0; for (int x = -r; x < O; x++) { if (x + r < O) s += a[y * O + x + r]; if (x - r - 1 >= 0) s -= a[y * O + x - r - 1]; if (x >= 0) b[y * O + x] = s / n; } }); Parallel.For(0, O, x => { float s = 0; for (int y = -r; y < O; y++) { if (y + r < O) s += b[(y + r) * O + x]; if (y - r - 1 >= 0) s -= b[(y - r - 1) * O + x]; if (y >= 0) c[y * O + x] = s / n; } }); a = c; } return a;
    }
    /// <summary>Sixteen squares across, with few colours, like an old game.</summary>
    static byte[] Pixels(byte[] d, int O)
    {
        const int n = 16; var o = new byte[d.Length]; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
            {
                int x0 = i * O / n, x1 = (i + 1) * O / n, y0 = j * O / n, y1 = (j + 1) * O / n; double r = 0, g = 0, b = 0, a = 0; for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { int k = (y * O + x) * 4; b += d[k]; g += d[k + 1]; r += d[k + 2]; a += d[k + 3]; }
                if (a < 127.0 * (x1 - x0) * (y1 - y0)) continue; byte Q(double c) => (byte)(Math.Clamp(Math.Round(Math.Clamp((c / a - .5) * 1.12 + .5, 0, 1) * 6) / 6, 0, 1) * 255); byte R = Q(r), G = Q(g), B = Q(b); for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { int k = (y * O + x) * 4; o[k] = B; o[k + 1] = G; o[k + 2] = R; o[k + 3] = 255; }
            }
        return o;
    }
}
