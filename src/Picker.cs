using System.Windows.Media;
using System.Windows.Media.Imaging;
using Vortice.Direct2D1;
using Vortice.Mathematics;

namespace Flipside;

/// <summary>Every wallpaper there is, one big picture at a time. It covers the whole screen and takes its colour from the picture in the middle.</summary>
public class Picker : Surface
{
    /// <summary>One wallpaper to choose. Get makes its picture and runs on another thread.</summary>
    sealed record Item(string Key, string Name, string Sort, Func<BitmapSource> Get, Live.SteamItem Steam = null);
    sealed class Pic { public ID2D1Bitmap1 Big, Tiny; public float Wide; public bool Small; public long At; public void Free() { Big?.Dispose(); Tiny?.Dispose(); } }
    readonly Spring open = new(0, 210, 27), pos = new(0, 190, 26), said = new(0, 300, 30); int tab, sel; long openedAt; string busy, problem; int answers; List<Item> steam; bool reading;
    readonly List<(string name, List<Item> items)> tabs = new(); readonly Dictionary<string, Pic> pics = new(); readonly List<Item> wanted = new(); Thread loader; int round;
    public Picker() : base("Flipside Wallpapers", Gpu.Main.Mon.L, Gpu.Main.Mon.T, Gpu.Main.Mon.W, Gpu.Main.Mon.H) { Ui.Every(70, Watch); }
    protected override bool TakesFocus => true; protected override bool ClosesSoftly => true; protected override bool Closed => open.V < .02f; protected override void BeginClose() => open.To = 0;
    /// <summary>It's nearly solid once it's open, so the glass can rest.</summary>
    public override bool UsesBackdrop => open.V < .97f;
    List<Item> Items => tabs.Count == 0 ? new() : tabs[tab].items; Item At_ => sel >= 0 && sel < Items.Count ? Items[sel] : null;

    // ---------- what there is to choose ----------

    void Fill()
    {
        var had = tabs.Count > 0 ? tabs[tab].name : null; tabs.Clear(); Item Own(string id, string name, string sort) => new("own:" + id, name, sort, () => Live.Still(id, 1280, 720));
        var own = Live.Own.Where(o => !Live.Music.Contains(o.id)).Select(o => Own(o.id, o.name, "Moving")).ToList(); own.Add(new("", "Your Windows wallpaper", "Picture", WindowsOne)); tabs.Add(("Flipside", own));
        tabs.Add(("Music", Live.Own.Where(o => Live.Music.Contains(o.id)).Select(o => Own(o.id, o.name, "Moves to your music")).ToList()));
        if (Config.I.Videos.Count > 0) tabs.Add(("Your videos", Config.I.Videos.Select(v => new Item("video:" + v, Path.GetFileNameWithoutExtension(v), "Video", () => Thumb(v))).ToList()));
        if (steam is { Count: > 0 }) tabs.Add(("Wallpaper Engine", steam)); tab = Math.Max(0, tabs.FindIndex(t => t.name == had));
    }
    static BitmapSource WindowsOne() { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop"); return k?.GetValue("WallPaper") is string f && File.Exists(f) ? Photo(f) : null; }
    static BitmapSource Photo(string f) { using var s = File.OpenRead(f); return BitmapDecoder.Create(s, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0]; }
    static BitmapSource Thumb(string f)
    {
        var id = typeof(IShellItemImageFactory).GUID; N.SHCreateItemFromParsingName(f, 0, ref id, out var x); if (x.GetImage(new SIZE { W = 1280, H = 720 }, 0, out var hb) != 0) return null;
        try { return System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(hb, 0, System.Windows.Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); } finally { N.DeleteObject(hb); }
    }
    /// <summary>A video's own first picture is much sharper than the small one Steam shows for it.</summary>
    static BitmapSource Look(Live.SteamItem s) { if (s.Film != null) try { if (Thumb(s.Film) is { } b) return b; } catch { } return s.Preview == null ? null : Photo(s.Preview); }
    void ReadSteam()
    {
        if (steam != null || reading || !Live.HasSteam) return; reading = true;
        Task.Run(() => { List<Item> l = new(); try { l = Live.SteamItems().Select(s => new Item("steam:" + s.Project, s.Title, s.Type, () => Look(s), s)).ToList(); } catch (Exception e) { Log.Write("wallpaper list: " + e.Message); } Ui.Post(() => { reading = false; steam = l; if (!Visible) return; var on = At_; bool first = Clock.Now - openedAt < 1500 && Config.I.Wallpaper?.StartsWith("steam:") == true; Fill(); if (first || jump != null) Find(jump); else sel = Math.Max(0, Items.FindIndex(i => i.Key == on?.Key)); Dirty = true; }); });
    }
    string jump;
    /// <summary>Goes to the wallpaper in use, or to a tab by name.</summary>
    void Find(string name)
    {
        jump = null; int t = name == null ? -1 : tabs.FindIndex(x => x.name.StartsWith(name, StringComparison.OrdinalIgnoreCase)); if (t < 0 && name != null) jump = name; var now = Config.I.Wallpaper ?? "";
        if (t < 0) t = Math.Max(0, tabs.FindIndex(x => x.items.Any(i => i.Key == now))); tab = t; sel = Math.Max(0, Items.FindIndex(i => i.Key == now)); pos.Snap(sel);
    }
    public void Open(string name = null, Display on = null)
    {
        if (Visible) { if (name == null) Hide(); else { Find(name); Dirty = true; } return; } if (App.Welcoming != 0 && !Film.On) return;
        App.ClosePopovers(); App.Preview.Hide(); App.Search.Hide(); Tips.Did("wallpapers"); if (OnScreen) HideNow();
        if (!Film.On) { N.GetCursorPos(out var p); D = on ?? (Config.I.AllScreens ? Gpu.At(p.X, p.Y) : Gpu.Main); Place(D.Mon.L, D.Mon.T, D.Mon.W, D.Mon.H); }
        steam = null; busy = problem = null; Fill(); Find(name); open.Snap(0); open.To = 1; openedAt = Clock.Now; App.OpenedAt = Environment.TickCount64; ReadSteam(); Show();
    }
    protected override void AfterClose() { round++; lock (wanted) wanted.Clear(); lock (Gpu.Lock) { foreach (var p in pics.Values) p.Free(); pics.Clear(); } }

    // ---------- pictures ----------

    /// <summary>The picture of one wallpaper, or null while it's still being made.</summary>
    Pic For(Item i)
    {
        if (pics.TryGetValue(i.Key, out var p)) return p; if (Film.On) { Make(i, round); return pics.GetValueOrDefault(i.Key); }
        lock (wanted) { wanted.Remove(i); wanted.Add(i); Monitor.Pulse(wanted); }
        if (loader == null) { loader = new Thread(Loader) { IsBackground = true, Name = "wallpaper pictures", Priority = ThreadPriority.BelowNormal }; loader.SetApartmentState(ApartmentState.STA); loader.Start(); } return null;
    }
    void Loader()
    {
        while (true)
        {
            Item i; int mine; lock (wanted) { while (wanted.Count == 0) Monitor.Wait(wanted); mine = round; i = wanted[^1]; wanted.RemoveAt(wanted.Count - 1); if (wanted.Count > 8) wanted.RemoveRange(0, wanted.Count - 8); }
            if (!pics.ContainsKey(i.Key)) Make(i, mine); Ui.Post(() => { if (Visible) Dirty = true; });
        }
    }
    void Make(Item i, int mine)
    {
        BitmapSource s = null; try { s = i.Get(); } catch (Exception e) { Log.Write("wallpaper picture " + i.Name + ": " + e.Message); }
        byte[] a = null, b = null; int w = 0, h = 0, tw = 28, th = 16; bool small = false;
        if (s != null)
        {
            small = Math.Min(s.PixelWidth, s.PixelHeight) < 420 && i.Steam != null; double r = 16.0 / 9; int cw = s.PixelWidth, ch = s.PixelHeight; if (cw > ch * r) cw = (int)(ch * r); else ch = (int)(cw / r);
            BitmapSource wide = new CroppedBitmap(s, new System.Windows.Int32Rect((s.PixelWidth - cw) / 2, (s.PixelHeight - ch) / 2, cw, ch)), big = small ? s : wide; if (big.PixelWidth > 1280) big = new TransformedBitmap(big, new ScaleTransform(1280.0 / big.PixelWidth, 1280.0 / big.PixelWidth));
            (a, w, h) = Dots(big); (b, tw, th) = Dots(new TransformedBitmap(wide, new ScaleTransform(28.0 / cw, 16.0 / ch)));
        }
        lock (Gpu.Lock)
        {
            if (mine != round || pics.ContainsKey(i.Key)) return; if (pics.Count > 26) foreach (var old in pics.OrderBy(p => p.Value.At).Take(8).ToList()) { old.Value.Free(); pics.Remove(old.Key); }
            pics[i.Key] = new Pic { Big = a == null ? null : Icons.Upload(a, w, h), Tiny = b == null ? null : Icons.Upload(b, tw, th), Wide = h == 0 ? 1 : w / (float)h, Small = small, At = Clock.Now };
        }
        static (byte[], int, int) Dots(BitmapSource s) { s = new FormatConvertedBitmap(s, PixelFormats.Pbgra32, null, 0); var px = new byte[s.PixelWidth * s.PixelHeight * 4]; s.CopyPixels(px, s.PixelWidth * 4, 0); return (px, s.PixelWidth, s.PixelHeight); }
    }

    // ---------- keys ----------

    protected override bool Message(uint m, IntPtr w, IntPtr l, ref IntPtr r)
    {
        switch (m)
        {
            case 0x06: if (((long)w & 0xFFFF) == 0 && Visible && busy == null && !App.Hold && Clock.Now - openedAt > 400) Hide(); return false;
            case 0x10: Hide(); return true;
            case 0x100 or 0x102 or 0x104 when !Visible: return true;
            case 0x100: Key((int)w); return true;
        }
        return false;
    }
    public void Key(int k)
    {
        switch (k)
        {
            case 0x1B: Hide(); break; case 0x0D or 0x20: Use(); break; case 0x25: Go(sel - 1); break; case 0x27: Go(sel + 1); break; case 0x21: Go(sel - 6); break; case 0x22: Go(sel + 6); break; case 0x24: Go(0); break; case 0x23: Go(Items.Count - 1); break;
            case 0x09 or 0x28 or 0x26: Tab((tab + (k == 0x26 || k == 0x09 && N.GetKeyState(0x10) < 0 ? tabs.Count - 1 : 1)) % tabs.Count); break;
        }
    }
    void Go(int i) { if (busy != null) return; i = Math.Clamp(i, 0, Math.Max(0, Items.Count - 1)); if (i == sel) return; sel = i; problem = null; Dirty = true; }
    void Tab(int t) { if (busy != null || t == tab || t < 0 || t >= tabs.Count) return; tab = t; jump = problem = null; sel = Math.Max(0, Items.FindIndex(i => i.Key == (Config.I.Wallpaper ?? ""))); pos.Snap(sel + .35f); Dirty = true; }
    void Use()
    {
        var i = At_; if (i == null || busy != null) return; problem = null;
        if (i.Steam != null) { busy = i.Key; answers = Live.Answers; Live.OpenSteam(i.Steam); Dirty = true; return; } // Wallpaper Engine needs a moment, and may say no
        Hide(); if (i.Key != (Config.I.Wallpaper ?? "")) Ui.After(Film.On ? 0 : 230, () => Live.Choose(i.Key)); // so the change can be seen once this has faded away
    }
    void Watch() { if (busy == null) return; if (Live.Answers == answers) { Dirty = true; return; } busy = null; problem = Live.Problem; if (problem == null) Hide(); Dirty = true; }

    // ---------- drawing ----------

    static string Spaced(string s) => string.Join("\u2009", s.ToCharArray());
    protected override void Draw(float dt)
    {
        float w = W / S, h = H / S; pos.To = sel; Ease(open, dt); Ease(pos, dt); var list = Items; float o = Math.Clamp(open.V, 0, 1); A = o;
        var g = MakeGlass(-40, -40, w + 80, h + 80, 2, 0); g.Rim = 0; g.ShadowA = 0; g.Bevel = 1; g.Bend = 0; g.Fringe = 0; g.Blur = 26; g.Auto = 0; g.Lift = 0; g.Sat = 1.2f; g.Tint = new Color4(.022f, .024f, .032f, .84f); Add(g); NextLayer();
        // the whole screen takes on the colours of the picture in the middle
        int lo = (int)MathF.Floor(pos.V); float part = pos.V - lo; void Glow(int k, float a) { if (k < 0 || k >= list.Count || a < .01f || !pics.TryGetValue(list[k].Key, out var p) || p.Tiny == null) return; Image(p.Tiny, -w * .08f, -h * .08f, w * 1.16f, h * 1.16f, a * .46f * Math.Min(1, (Clock.Now - p.At) / 260f)); }
        Glow(lo, 1 - part); Glow(lo + 1, part); Fill(0, 0, w, h, 0, Black(.34f));
        if (!Closing) { var bg = Area("bg", 0, 0, w, h, Hide); bg.Wheel = Spin; }

        float ch = Math.Min(h * .50f, w * .50f * 9 / 16), cw = ch * 16 / 9, cx = w / 2, cy = h * .475f, gap = w * .022f; const float less = .74f; float side = cw * less, first = (cw + side) / 2 + gap, grow = .955f + .045f * open.V;
        for (int n = 0; n < 9; n++)
        {
            int k = lo + new[] { -4, 5, -3, 4, -2, 3, -1, 2, 0 }[n]; if (n == 8) { Card(part < .5f ? lo + 1 : lo); k = part < .5f ? lo : lo + 1; } Card(k); // the middle one last, so it lies on top
        }
        void Card(int k)
        {
            if (k < 0 || k >= list.Count) return; float d = k - pos.V, ad = MathF.Abs(d), near = Math.Clamp(1 - ad, 0, 1); near = near * near * (3 - 2 * near); float s = (less + (1 - less) * near) * grow, x = cx + MathF.Sign(d) * (Math.Min(ad, 1) * first + Math.Max(0, ad - 1) * (side + gap)), ww = cw * s, hh = ch * s; if (x + ww / 2 < -20 || x - ww / 2 > w + 20) return;
            var it = list[k]; x -= ww / 2; float y = cy - hh / 2, r = 20 * s; if (near > .3f) for (int q = 5; q >= 1; q--) Fill(x - q * 5, y - q * 5 + 14, ww + q * 10, hh + q * 10, r + q * 5, Black(.045f * near)); Fill(x, y, ww, hh, r, Rgb(0x17191F)); var p = For(it);
            if (p == null) Animating |= Film.On; else if (p.Big == null) Sym("\uE91B", x + ww / 2, cy, 34 * s, White(.28f));
            else
            {
                float was = A, f = Film.On ? 1 : Math.Min(1, (Clock.Now - p.At) / 240f); if (f < 1) Animating = true; A = was * f;
                if (p.Small) { RoundImage(p.Tiny, x, y, ww, hh, r); Fill(x, y, ww, hh, r, Black(.30f)); float ih = hh * .80f, iw = Math.Min(ih * p.Wide, ww * .9f); RoundImage(p.Big, x + (ww - iw) / 2, y + (hh - ih) / 2, iw, ih, 14 * s); } else RoundImage(p.Big, x, y, ww, hh, r); A = was;
            }
            Fill(x, y, ww, hh, r, new Color4(.02f, .022f, .03f, .52f * (1 - near))); bool hot = Hot == "c" + it.Key; Stroke(x + .5f, y + .5f, ww - 1, hh - 1, r, White(.10f + .16f * near + (hot ? .22f : 0)), 1);
            if (!Closing) { int me = k; var a = Area("c" + it.Key, x, y, ww, hh, () => { if (me == sel) Use(); else Go(me); }); a.Wheel = Spin; }
        }

        // where you are, and the kinds of wallpaper
        float top = cy - ch / 2 - 68; string count = list.Count == 0 ? "0" : $"{sel + 1:00}\u2009/\u2009{list.Count:00}"; Text(Spaced("WALLPAPER"), cx - cw / 2 + 4, top, 160, 34, 11.5f, White(.62f), 650); Text(count, cx - cw / 2 + 112, top, 110, 34, 12, White(.92f), 650);
        float tx = cx + cw / 2 - 4; for (int k = tabs.Count - 1; k >= 0; k--) { float pw = Measure(tabs[k].name, 13, 600) + 28; tx -= pw; Pill("t" + k, tabs[k].name, tx, top, pw, k == tab, k); tx -= 6; }
        void Pill(string id, string s, float x, float y, float pw, bool on, int k) { Fill(x, y, pw, 34, 17, on ? White(.95f) : Hot == id ? White(.20f) : White(.09f)); Text(s, x, y - .5f, pw, 34, 13, on ? Rgb(0x111216) : White(.86f), 600, 1); if (!Closing) Area(id, x, y, pw, 34, () => { if (id[0] == 't') Tab(k); else { Config.I.Transition = s; Config.Save(); Dirty = true; } }).Wheel = Spin; }

        // its name, and how it should arrive
        var now = At_; float ty = cy + ch / 2 + 26; if (now != null)
        {
            bool on = now.Key == (Config.I.Wallpaper ?? ""); string extra = busy != null ? "Asking Wallpaper Engine…" : on ? now.Sort + " · In use" : now.Sort; float tw = Math.Min(Measure(now.Name, 22, 650), cw * .8f), ew = Measure(extra, 14.5f, 500), x = cx - (tw + 16 + ew) / 2;
            Text(now.Name, x, ty, tw + 3, 34, 22, White(.97f), 650); Text(extra, x + tw + 16, ty + 3, ew + 4, 32, 14.5f, on ? Rgb(0x86E0A6) : White(.60f), 500);
            if (problem != null) Text(problem, cx - 360, ty + 34, 720, 24, 13.5f, Rgb(0xFFB4A8), 500, 1);
            else if (now.Steam != null) Text("Fades in, as Wallpaper Engine shows this one itself", cx - 300, ty + 46, 600, 24, 12.5f, White(.46f), 500, 1);
            else
            {
                var ways = new[] { "Circle", "Wipe", "Slide", "Fade", "None" }; float all = ways.Sum(v => Measure(v, 13, 600) + 28) + 6 * 4, wx = cx - all / 2; for (int k = 0; k < ways.Length; k++) { float pw = Measure(ways[k], 13, 600) + 28; Pill("w" + k, ways[k], wx, ty + 44, pw, Config.I.Transition == ways[k], k); wx += pw + 6; }
            }
        }
        // the keys, drawn as little caps
        var keys = new[] { ("‹ ›", "Browse"), ("Tab", "Next kind"), ("Enter", "Use it"), ("Esc", "Close") }; float kw = keys.Sum(q => Measure(q.Item1, 11.5f, 600) + 16 + 7 + Measure(q.Item2, 12.5f, 500)) + 22 * (keys.Length - 1), kx = cx - kw / 2, ky = Math.Min(h - 46, ty + 122);
        foreach (var (a, b) in keys) { float c = Measure(a, 11.5f, 600) + 16, e = Measure(b, 12.5f, 500); Fill(kx, ky, c, 22, 6, White(.13f)); Text(a, kx, ky - .5f, c, 22, 11.5f, White(.85f), 600, 1); Text(b, kx + c + 7, ky - .5f, e + 3, 22, 12.5f, White(.55f), 500); kx += c + 7 + e + 22; }
        // the next ones are made ready before they're needed
        if (!Film.On && !Closing) for (int k = 4; k >= 0; k--) foreach (var q in new[] { sel - k, sel + k }) if (q >= 0 && q < list.Count) For(list[q]);
        if (pics.Count > 0) foreach (var q in list.Skip(Math.Max(0, sel - 4)).Take(9)) if (pics.TryGetValue(q.Key, out var p) && Clock.Now - p.At > 1000) p.At = Clock.Now - 1000; // still in use, so the last to go
    }
    void Spin(int d) => Go(sel - Math.Sign(d));
    public string State => $"visible {Visible} tab {(tabs.Count > 0 ? tabs[tab].name : "-")} {sel + 1}/{Items.Count} [{At_?.Name}] {At_?.Sort} busy {busy != null} problem [{problem}] pictures {pics.Count} tabs {string.Join(", ", tabs.Select(t => t.name + " " + t.items.Count))}";
}
