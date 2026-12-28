using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using Vortice.Direct2D1;
using Vortice.Mathematics;

namespace Flipside;

/// <summary>The widgets that came with 1.2: music, focus, world clocks, a photo, and the ones people put together themselves.</summary>
public partial class Widget
{
    // ---------- colours ----------

    /// <summary>Ready-made pairs of text and background. -1 is the usual glass.</summary>
    public static readonly (string name, int ink, int back)[] Looks = { ("Glass", -1, -1), ("Ink", 0xF4F1EA, 0x101216), ("Paper", 0x1C1A17, 0xF4EFE4), ("Coral", 0x3A0E08, 0xFF8B73), ("Butter", 0x33270A, 0xFFD56A), ("Mint", 0x0A2E1D, 0x9FE6C0), ("Sky", 0x08243F, 0xA0CEFF), ("Lilac", 0x24143F, 0xCDB9FF), ("Rose", 0x40102A, 0xFFB5D1), ("Red", 0xFFF3EE, 0xC8372C), ("Forest", 0xE9F3E4, 0x1F4A36), ("Navy", 0xE6EEFF, 0x1B2E63) };
    WidgetLook Paint_ => Config.I.WidgetLooks.TryGetValue(peek != null ? "peek" : Id, out var l) ? l : null;
    new Color4 Fg => Paint_ is { Ink: >= 0 } l ? Rgb(l.Ink) : dark is { } d ? d ? new Color4(.08f, .08f, .1f, 1) : White() : Surface.Fg; new Color4 Fg2 => Paint_ is { Ink: >= 0 } l ? Rgb(l.Ink, .66f) : dark is { } d ? d ? new Color4(.1f, .1f, .12f, .70f) : White(.76f) : Surface.Fg2; Color4 Soft(float a) { var c = Fg; return new Color4(c.R, c.G, c.B, a); }
    Color4 Tone => Paint_ is { Ink: >= 0 } l ? Rgb(l.Ink) : Rgb(Config.I.MusicColour >= 0 ? Config.I.MusicColour : Media.Tone);
    public static string LookOf(string id) { var l = Config.I.WidgetLooks.GetValueOrDefault(id); if (l == null) return "Glass"; return Looks.FirstOrDefault(k => k.ink == l.Ink && k.back == l.Back).name ?? "Your own"; }
    public static void SetLook(string id, int ink, int back) { if (ink < 0 && back < 0) Config.I.WidgetLooks.Remove(id); else Config.I.WidgetLooks[id] = new WidgetLook { Ink = ink, Back = back }; Config.Changed(); }

    // ---------- which ones there are ----------

    public static readonly string[] Shapes = { "Square", "Wide", "Tall", "Big" };
    static (float w, float h) SizeOf(string shape) => shape switch { "Wide" => (336, 160), "Tall" => (160, 336), "Big" => (336, 336), _ => (160, 160) };
    public static (string name, float w, float h)? Find(string id)
    {
        if (id.StartsWith("mine:")) { var m = Config.I.MyWidgets.Find(x => "mine:" + x.Id == id); if (m == null) return null; var (w, h) = SizeOf(m.Shape); return (m.Name, w, h); } foreach (var k in Kinds) if (k.id == id) return (k.name, k.w, k.h); return null;
    }
    /// <summary>The first gap down the right-hand side of the screen, then the next column in.</summary>
    (float x, float y) Free()
    {
        float sw = D.Mon.W / S, sh = D.Mon.H / S; var taken = App.Widgets.Where(o => o != this && Config.I.Widgets.Contains(o.Id)).Select(o => (x: (o.X - D.Mon.L) / S + Pad, y: (o.Y - D.Mon.T) / S + Pad, w: o.ww, h: o.hh)).ToList(); if (Config.I.Island) taken.Add((sw / 2 - 215, 0, 430, 130)); // the Island opens there
        for (float right = sw - 24; right - ww > 20; right -= 176) for (float y = 54; y + hh < sh - 110; y += 8) { float x = right - ww; if (taken.All(t => x >= t.x + t.w + 15 || x + ww + 15 <= t.x || y >= t.y + t.h + 15 || y + hh + 15 <= t.y)) return (x, y); } return (24, 54);
    }

    // ---------- keeping up with what they show ----------

    bool turning; readonly Spring sung = new(0, 150, 24), part = new(1, 60, 16); readonly float[] bars = new float[32];
    static bool Playing => Media.Any && Media.Playing; bool Hears => Id is "music" or "bars" || Mine?.Pieces.Any(p => p.What == "Music bars") == true;
    /// <summary>Quick redraws, only while there's music to follow and the widget can be seen.</summary>
    void Turn() { if (turning || !Visible || under || !Playing || !Hears && Id != "lyrics") return; turning = true; if (Hears) Flipside.Beat.Want(); Ui.After(Hears ? 33 : 60, () => { turning = false; if (!Visible || under) return; Dirty = true; Turn(); }); }
    MyWidget peek; MyWidget Mine => peek ?? (Id.StartsWith("mine:") ? Config.I.MyWidgets.Find(m => "mine:" + m.Id == Id) : null);
    string More() => Id switch
    {
        "music" => $"{Media.Title}|{Media.Artist}|{Media.Playing}|{(int)Media.Where().at}|{Media.Tone}", "bars" => $"{Media.Playing}{Media.Tone}", "lyrics" => $"{Lyrics.Now}{Media.Title}{Lyrics.At(Media.Where().at)}",
        "focus" => $"{Countdown.On}{Countdown.Ringing}{(Countdown.On ? Countdown.Text(Countdown.Left) : "")}{Config.I.FocusMinutes}", "world" => Now.ToString("HH:mm") + string.Join(",", Config.I.Cities), "photo" => Config.I.Photo, _ => Mine == null ? "" : string.Join("|", Mine.Pieces.Select(Value))
    };

    void DrawMore(float x, float y, float dt)
    {
        switch (Id) { case "music": Player(x, y, dt); break; case "bars": Hear(dt); Bars_(x + 20, y + 18, ww - 40, hh - 36, 28); break; case "lyrics": Words(x, y, dt); break; case "focus": Focus(x, y, dt); break; case "world": World(x, y); break; case "photo": Photo(x, y); break; default: if (Mine != null) Own(x, y, dt); break; }
    }

    // ---------- music ----------

    void Hear(float dt) { for (int i = 0; i < 32; i++) { float v = Playing ? Flipside.Beat.Bands[i] : 0; bars[i] += (v - bars[i]) * (1 - MathF.Exp(-dt * 24)); if (bars[i] > .004f) Animating |= !Playing; } }
    void Bars_(float x, float y, float w, float h, int n) { float step = w / n, bw = step * .56f; for (int i = 0; i < n; i++) { float u = MathF.Abs(i + .5f - n / 2f) / (n / 2f), v = bars[Math.Clamp((int)(u * 27), 0, 31)], bh = Math.Max(bw, h * Math.Clamp(v, 0, 1)); Fill(x + i * step + (step - bw) / 2, y + (h - bh) / 2, bw, bh, bw / 2, Tone); } }
    void Player(float x, float y, float dt)
    {
        Hear(dt); bool any = Media.Any && !string.IsNullOrEmpty(Media.Title); float s = 100; Fill(x + 18, y + 18, s, s, 18, Soft(.12f)); if (any && Media.Art != null) RoundImage(Media.Art, x + 18, y + 18, s, s, 18); else Sym("\uE8D6", x + 18 + s / 2, y + 18 + s / 2, 38, Soft(.6f)); float tx = x + 134, tw = ww - 134 - 18;
        Text(any ? Media.Title : "Nothing playing", tx, y + 18, tw, 24, 16, Fg, 650); Text(any ? Media.Artist ?? "" : "Play something in any app", tx, y + 41, tw, 20, 13, Fg2, 500); Bars_(tx, y + 70, tw, 48, 22);
        var (at, len) = any ? Media.Where() : (0, 0); float bx = x + 18, by = y + hh - 24, bw = ww - 36 - 104; if (len > 0) { Fill(bx, by, bw, 5, 2.5f, Soft(.18f)); Fill(bx, by, Math.Max(5, bw * (float)(at / len)), 5, 2.5f, Soft(.92f)); } if (Editing) return;
        void B(string id, string g, float cx, float size, Action act) { float cy = y + hh - 22; if (Hot == id) Dot(cx, cy, 15, Soft(.13f)); Sym(g, cx, cy, size, Fg); Area(id, cx - 16, cy - 16, 32, 32, act).Right = Menu; }
        B("prev", "\uEB9E", x + ww - 100, 14, Media.Prev); B("play", Media.Playing ? "\uF8AE" : "\uF5B0", x + ww - 66, 18, Media.Toggle); B("next", "\uEB9D", x + ww - 32, 14, Media.Next);
    }
    void Words(float x, float y, float dt)
    {
        Lyrics.Check(); var (at, len) = Media.Where(); if (Lyrics.Now == Lyrics.Step.Timed && len > 0) { int i = Lyrics.At(at); if (MathF.Abs(sung.V - i) > 4) sung.Snap(i); sung.To = i; Ease(sung, dt); LyricLines(x + 22, y + 16, ww - 44, hh - 32, sung.V, i, 34, 19, 0, Fg); return; }
        bool off = !Config.I.Lyrics && !Film.On; Sym("\uE8D6", x + ww / 2, y + hh / 2 - 34, 26, Soft(.6f)); Text(off ? "Lyrics are off" : !Media.Any ? "Nothing playing" : Lyrics.Now == Lyrics.Step.Timed ? "This player doesn't say where it is" : Lyrics.Say, x + 16, y + hh / 2 - 12, ww - 32, 24, 15, Fg, 600, 1); if (!off) return;
        Text("Asks lrclib.net for the words of each song", x + 16, y + hh / 2 + 10, ww - 32, 22, 12.5f, Fg2, 500, 1); Fill(x + ww / 2 - 50, y + hh / 2 + 42, 100, 30, 15, Hot == "on" ? Soft(.30f) : Soft(.16f)); Text("Turn on", x + ww / 2 - 50, y + hh / 2 + 41.5f, 100, 30, 13, Fg, 600, 1); if (!Editing) Area("on", x + ww / 2 - 50, y + hh / 2 + 42, 100, 30, () => Lyrics.Switch(true));
    }

    // ---------- focus ----------

    void Focus(float x, float y, float dt)
    {
        bool on = Countdown.On; float cx = x + ww / 2, cy = y + hh / 2, r = ww / 2 - 16; part.To = on ? Countdown.Part : 1; Ease(part, dt); var c = Paint_ is { Ink: >= 0 } ? Fg : Rgb(0xFFB340); var dc = Gpu.Dc; var old = dc.Transform;
        for (int i = 0; i < 60; i++) { dc.Transform = System.Numerics.Matrix3x2.CreateRotation(i * 6 * MathF.PI / 180, new(cx, cy)) * old; bool lit = i < part.V * 60 - .01f; Fill(cx - 1.4f, cy - r, 2.8f, 10, 1.4f, lit ? new Color4(c.R, c.G, c.B, on ? 1 : .55f) : Soft(.16f)); } dc.Transform = old;
        Text(Countdown.Ringing ? "Done" : on ? Countdown.Text(Countdown.Left) : Config.I.FocusMinutes.ToString(), cx - 60, cy - 27, 120, 40, on ? 28 : 34, Fg, 650, 1); Text(Countdown.Ringing ? "Click to stop" : on ? "Click to stop" : "min focus", cx - 60, cy + 9, 120, 18, 11.5f, Fg2, 550, 1); if (!on) Sym("\uF5B0", cx, cy + 36, 12, c);
        if (Editing) return; var a = Area("focus", cx - r, cy - r, r * 2, r * 2, () => { if (Countdown.On) Countdown.Stop(); else Countdown.Start(TimeSpan.FromMinutes(Config.I.FocusMinutes)); Dirty = true; }); a.Right = Menu; a.Wheel = d => { if (Countdown.On) return; int m = Config.I.FocusMinutes; Config.I.FocusMinutes = Math.Clamp(d > 0 ? m / 5 * 5 + 5 : (m + 4) / 5 * 5 - 5, 5, 120); Config.Save(); };
    }

    // ---------- the world ----------

    public static readonly (string name, string zone)[] Places = { ("Honolulu", "Pacific/Honolulu"), ("Los Angeles", "America/Los_Angeles"), ("Denver", "America/Denver"), ("Chicago", "America/Chicago"), ("Mexico City", "America/Mexico_City"), ("New York", "America/New_York"), ("Toronto", "America/Toronto"), ("São Paulo", "America/Sao_Paulo"), ("Buenos Aires", "America/Argentina/Buenos_Aires"), ("London", "Europe/London"), ("Lisbon", "Europe/Lisbon"), ("Paris", "Europe/Paris"), ("Madrid", "Europe/Madrid"), ("Berlin", "Europe/Berlin"), ("Rome", "Europe/Rome"), ("Stockholm", "Europe/Stockholm"), ("Warsaw", "Europe/Warsaw"), ("Athens", "Europe/Athens"), ("Lagos", "Africa/Lagos"), ("Cairo", "Africa/Cairo"), ("Johannesburg", "Africa/Johannesburg"), ("Nairobi", "Africa/Nairobi"), ("Istanbul", "Europe/Istanbul"), ("Moscow", "Europe/Moscow"), ("Dubai", "Asia/Dubai"), ("Karachi", "Asia/Karachi"), ("Delhi", "Asia/Kolkata"), ("Dhaka", "Asia/Dhaka"), ("Bangkok", "Asia/Bangkok"), ("Singapore", "Asia/Singapore"), ("Hong Kong", "Asia/Hong_Kong"), ("Shanghai", "Asia/Shanghai"), ("Tokyo", "Asia/Tokyo"), ("Seoul", "Asia/Seoul"), ("Sydney", "Australia/Sydney"), ("Auckland", "Pacific/Auckland") };
    static DateTime There(string city, DateTime here) { try { var z = Places.FirstOrDefault(p => p.name == city).zone; return z == null ? here : TimeZoneInfo.ConvertTime(DateTime.SpecifyKind(here, DateTimeKind.Unspecified), TimeZoneInfo.Local, TimeZoneInfo.FindSystemTimeZoneById(z)); } catch { return here; } }
    void World(float x, float y)
    {
        var l = Config.I.Cities.Take(3).ToList(); float cw = (ww - 24) / Math.Max(1, l.Count), r = 38; var here = Now; for (int i = 0; i < l.Count; i++)
        {
            var t = There(l[i], here); float cx = x + 12 + cw * i + cw / 2, cy = y + 56; bool day = t.Hour is >= 7 and < 19; var face = Paint_ is { Ink: >= 0 } ? Soft(day ? .92f : .22f) : day ? White(.94f) : Black(.42f); var hand = Paint_ is { Ink: >= 0 } ? day ? Rgb(Math.Max(0, Paint_.Back)) : Fg : day ? Rgb(0x15171C) : White(.95f); Dot(cx, cy, r, face); var dc = Gpu.Dc; var old = dc.Transform;
            void Hand(float deg, float len, float w) { dc.Transform = System.Numerics.Matrix3x2.CreateRotation(deg * MathF.PI / 180, new(cx, cy)) * old; Fill(cx - w / 2, cy - len, w, len + 4, w / 2, hand); dc.Transform = old; }
            for (int k = 0; k < 12; k++) { dc.Transform = System.Numerics.Matrix3x2.CreateRotation(k * 30 * MathF.PI / 180, new(cx, cy)) * old; Fill(cx - .7f, cy - r + 4, 1.4f, k % 3 == 0 ? 5 : 3, .7f, new Color4(hand.R, hand.G, hand.B, .55f)); } dc.Transform = old; Hand((t.Hour % 12 + t.Minute / 60f) * 30, r * .48f, 3.4f); Hand(t.Minute * 6, r * .74f, 2.4f); Dot(cx, cy, 2.6f, Rgb(0xFF9F0A));
            int days = (t.Date - here.Date).Days; double diff = Math.Round((t - here).TotalHours * 2) / 2; Text(l[i], cx - cw / 2, y + 101, cw, 20, 13, Fg, 650, 1); Text(t.ToString(Config.I.Clock24 ? "HH:mm" : "h:mm tt", CultureInfo.InvariantCulture), cx - cw / 2, y + 118, cw, 18, 12.5f, Fg, 500, 1); Text((days > 0 ? "Tomorrow" : days < 0 ? "Yesterday" : "Today") + (diff == 0 ? "" : $", {(diff > 0 ? "+" : "−")}{Math.Abs(diff).ToString("0.#", CultureInfo.InvariantCulture)} h"), cx - cw / 2, y + 134, cw, 18, 10.5f, Fg2, 500, 1);
        }
    }

    // ---------- a photo ----------

    static ID2D1Bitmap1 photo; static string photoOf;
    void Photo(float x, float y)
    {
        var f = Config.I.Photo; if (f != photoOf) { photoOf = f; photo?.Dispose(); photo = null; if (!string.IsNullOrEmpty(f)) { if (Film.On) Load(f); else Task.Run(() => Load(f)); } } if (photo != null) { RoundImage(photo, x, y, ww, hh, Round_); Stroke(x + .5f, y + .5f, ww - 1, hh - 1, Round_, White(.16f)); return; }
        Sym("\uE91B", x + ww / 2, y + hh / 2 - 16, 34, Soft(.7f)); Text(string.IsNullOrEmpty(f) ? "Click to choose a photo" : "That photo isn't there any more", x, y + hh / 2 + 12, ww, 22, 13.5f, Fg2, 550, 1);
    }
    void Load(string f)
    {
        try
        {
            using var st = File.OpenRead(f); BitmapSource b = BitmapDecoder.Create(st, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0]; double r = ww / hh; int cw = b.PixelWidth, ch = b.PixelHeight; if (cw > ch * r) cw = (int)(ch * r); else ch = (int)(cw / r);
            b = new CroppedBitmap(b, new System.Windows.Int32Rect((b.PixelWidth - cw) / 2, (b.PixelHeight - ch) / 2, cw, ch)); double k = ww * S * 1.0 / cw; if (k < 1) b = new TransformedBitmap(b, new System.Windows.Media.ScaleTransform(k, k)); b = new FormatConvertedBitmap(b, System.Windows.Media.PixelFormats.Pbgra32, null, 0); var px = new byte[b.PixelWidth * b.PixelHeight * 4]; b.CopyPixels(px, b.PixelWidth * 4, 0);
            lock (Gpu.Lock) { if (photoOf == f) photo = Icons.Upload(px, b.PixelWidth, b.PixelHeight); } Ui.Post(() => Dirty = true);
        }
        catch (Exception e) { Log.Write("photo widget: " + e.Message); }
    }
    public static void ChoosePhoto()
    {
        var t = new Thread(() => { try { var d = new Microsoft.Win32.OpenFileDialog { Title = "Choose a photo", Filter = "Pictures|*.jpg;*.jpeg;*.png;*.bmp;*.webp;*.heic;*.gif" }; if (d.ShowDialog() == true) { Config.I.Photo = d.FileName; if (!Config.I.Widgets.Contains("photo")) Config.I.Widgets.Add("photo"); Config.Changed(); } } catch (Exception e) { Log.Write("photo: " + e.Message); } }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start();
    }

    // ---------- the ones people make ----------

    /// <summary>Everything a line of a home-made widget can show.</summary>
    public static readonly string[] Whats = { "Time", "Time with seconds", "Day", "Date", "Your own words", "Greeting", "Processor", "Memory", "Storage", "Battery", "Song", "Artist", "Lyrics", "Music bars", "Timer", "Line", "Space" };
    public static readonly string[] Sizes = { "Small", "Medium", "Large", "Huge" };
    static float Point(string size) => size switch { "Small" => 13, "Large" => 34, "Huge" => 58, _ => 19 };
    [StructLayout(LayoutKind.Sequential)] struct POWER { public byte ac, flag, percent, saver; public int left, full; } [DllImport("kernel32")] static extern bool GetSystemPowerStatus(out POWER p);
    static string Value(Piece p)
    {
        var t = Now; var cu = L.Culture; bool h24 = Config.I.Clock24; switch (p.What)
        {
            case "Time": return t.ToString(h24 ? "HH:mm" : "h:mm"); case "Time with seconds": return t.ToString(h24 ? "HH:mm:ss" : "h:mm:ss"); case "Day": return t.ToString("dddd", cu); case "Date": return L.Date(t); case "Your own words": return p.Say ?? "";
            case "Greeting": return t.Hour switch { < 5 => "Good night", < 12 => "Good morning", < 18 => "Good afternoon", _ => "Good evening" };
            case "Processor": Read(); return $"Processor {cpu * 100:0}%"; case "Memory": Read(); return $"Memory {mem * 100:0}%"; case "Storage": Read(); return $"Storage {disk * 100:0}%"; case "Battery": return Film.On ? "Battery 82%" : GetSystemPowerStatus(out var b) && b.percent <= 100 && (b.flag & 128) == 0 ? $"Battery {b.percent}%" : "Plugged in";
            case "Song": return Media.Any ? Media.Title ?? "" : "Nothing playing"; case "Artist": return Media.Any ? Media.Artist ?? "" : ""; case "Lyrics": Lyrics.Check(); return Lyrics.Line ?? (Config.I.Lyrics ? "♪" : "Lyrics are off"); case "Timer": return Countdown.On ? Countdown.Text(Countdown.Left) : "No timer"; default: return "";
        }
    }
    void Own(float x, float y, float dt)
    {
        var m = Mine; if (m.Pieces.Count == 0) { Text("Empty", x, y + hh / 2 - 12, ww, 24, 14, Fg2, 500, 1); return; } if (Hears) Hear(dt);
        float High(Piece p) => p.What switch { "Line" => 17, "Space" => Point(p.Size) * .8f, "Music bars" => Point(p.Size) * 1.9f, _ => Point(p.Size) * 1.30f }; float all = m.Pieces.Sum(High), room = hh - 32, k = Math.Min(1, room / all), at = y + 16 + (room - all * k) / 2, left = x + 18, w = ww - 36;
        foreach (var p in m.Pieces)
        {
            float h = High(p) * k; if (p.What == "Line") Fill(left, at + h / 2 - .75f, w, 1.5f, .75f, Soft(.24f)); else if (p.What == "Music bars") Bars_(left, at + 2, w, h - 4, ww > 200 ? 28 : 14);
            else if (p.What != "Space") { var s = Value(p); float size = Point(p.Size) * k, wide = Measure(s, MathF.Round(size * 2) / 2, Weight(p)); if (wide > w) size = Math.Max(size * w / wide * .985f, Math.Min(size, 11)); size = MathF.Floor(size * 2) / 2; Text(s, left, at - h * .1f, w + 2, h * 1.2f, size, p.Size == "Small" ? Fg2 : Fg, Weight(p), m.Centre ? 1 : 0); }
            at += h;
        }
        static int Weight(Piece p) => p.Size switch { "Huge" => 600, "Small" => 550, _ => 650 };
    }
    static Widget shown_;
    /// <summary>What a home-made widget looks like, drawn by the real thing, for the maker in Settings.</summary>
    public static void Picture(MyWidget m, WidgetLook look, Action<BitmapSource> then) => Ui.Post(() =>
    {
        var w = shown_ ??= new Widget("peek"); w.peek = m; if (look == null) Config.I.WidgetLooks.Remove("peek"); else Config.I.WidgetLooks["peek"] = look; (w.ww, w.hh) = SizeOf(m.Shape); w.Place(w.D.Mon.L + (int)(40 * w.S), w.D.Mon.T + (int)(80 * w.S), (int)((w.ww + Pad * 2) * w.S), (int)((w.hh + Pad * 2) * w.S)); (byte[] px, int w, int h) q; lock (Gpu.Lock) q = w.Snapshot();
        Config.I.WidgetLooks.Remove("peek"); var b = BitmapSource.Create(q.w, q.h, 96 * w.S, 96 * w.S, System.Windows.Media.PixelFormats.Pbgra32, null, q.px, q.w * 4); b.Freeze(); then(b);
    });

    // ---------- more in the menu ----------

    void MoreMenu(List<MenuItem> m)
    {
        if (Id == "photo") m.Add(new("Choose a photo…", ChoosePhoto)); if (Id == "music") m.Add(new("Lyrics", () => Lyrics.Switch(!Config.I.Lyrics)) { Check = Config.I.Lyrics });
        if (Id == "focus") foreach (var n in new[] { 15, 25, 45, 60 }) { int k = n; m.Add(new($"{k} minutes", () => { Config.I.FocusMinutes = k; Config.Save(); Dirty = true; }) { Check = Config.I.FocusMinutes == k }); }
        if (Mine != null) m.Add(new("Change this widget…", () => SettingsWindow.Make(Id))); if (m.Count > 0) m.Add(MenuItem.Line);
        m.Add(new("Colour…", () => { N.GetCursorPos(out var p); Ui.After(60, () => App.Popup.Open(this, Looks.Select(k => new MenuItem(k.name, () => SetLook(Id, k.ink, k.back)) { Check = LookOf(Id) == k.name }).Append(MenuItem.Line).Append(new MenuItem("Your own…", () => App.OpenSettings("Widgets"))).ToList(), p.X, p.Y, false)); }));
    }
}
