using System.Runtime.InteropServices.WindowsRuntime;
using Vortice.Mathematics;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Enumeration;

namespace Flipside;

/// <summary>One thing that has just connected: headphones, a phone, a controller. Battery is 0 to 100, or -1 when it isn't known.</summary>
public class Gadget
{
    public string Name, Kind; public int Battery = -1, Left = -1, Right = -1, Case = -1; public long At, Until;
    public bool Apple => Kind is "pods" or "max" or "iphone" or "ipad" or "watch" or "mac";
}

/// <summary>Notices when a paired Bluetooth device or an Apple device on a cable connects, and has the Island show it. All of it stays on this PC.</summary>
public static class Gadgets
{
    /// <summary>What the Island is showing, and the last thing it showed, for while that fades out.</summary>
    public static Gadget Now => last != null && Clock.Now < last.Until ? last : null; public static Gadget Last => last;
    static Gadget last; static readonly List<DeviceWatcher> watchers = new(); static readonly Dictionary<string, (string name, bool on, string box)> known = new(); static readonly Dictionary<string, long> shown = new(); static readonly object gate = new();
    const string On = "System.Devices.Aep.IsConnected", Box = "System.Devices.Aep.ContainerId", Power = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";

    public static void Start()
    {
        if (watchers.Count > 0 || Film.On || Config.I.Gadgets == "Off") return;
        try
        {
            foreach (var id in new[] { "{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}", "{bb7bb05e-5972-42b5-94fc-76eaa7084d49}" }) // ordinary Bluetooth, then low energy
            {
                var w = DeviceInformation.CreateWatcher($"System.Devices.Aep.ProtocolId:=\"{id}\" AND System.Devices.Aep.IsPaired:=System.StructuredQueryType.Boolean#True", new[] { On, Box }, DeviceInformationKind.AssociationEndpoint); bool ready = false;
                w.Added += (_, d) => { bool on = Is(d.Properties); lock (gate) known[d.Id] = (d.Name, on, Text(d.Properties, Box)); if (ready && on) Joined(d.Id); };
                w.Updated += (_, d) => { if (!d.Properties.ContainsKey(On)) return; bool on = Is(d.Properties), was; lock (gate) { if (!known.TryGetValue(d.Id, out var k)) return; was = k.on; known[d.Id] = (k.name, on, k.box); } if (on && !was && ready) Joined(d.Id); };
                w.Removed += (_, d) => { lock (gate) known.Remove(d.Id); }; w.EnumerationCompleted += (_, _) => ready = true; Go(w);
            }
            var usb = DeviceInformation.CreateWatcher("System.Devices.InterfaceClassGuid:=\"{A5DCBF10-6530-11D2-901F-00C04FB951ED}\" AND System.Devices.InterfaceEnabled:=System.StructuredQueryType.Boolean#True", null, DeviceInformationKind.DeviceInterface); bool all = false; // everything on a cable
            void Cable(string id) { if (all && Wired(id) is { } g) Ui.Post(() => Show(g, "usb " + g.Kind, 8000)); }
            usb.Added += (_, d) => Cable(d.Id); usb.Updated += (_, _) => { }; usb.Removed += (_, _) => { }; usb.EnumerationCompleted += (_, _) => all = true; Go(usb);
        }
        catch (Exception e) { Log.Write("devices: " + e.Message); }
    }
    static void Go(DeviceWatcher w) { watchers.Add(w); w.Start(); }
    public static void Stop() { foreach (var w in watchers) try { w.Stop(); } catch { } watchers.Clear(); lock (gate) known.Clear(); }
    /// <summary>For tests: what's being watched, without any names.</summary>
    public static void State()
    {
        List<(string name, bool on, string box)> l; lock (gate) l = known.Values.ToList(); Log.Write($"devices: {string.Join(" ", watchers.Select(w => w.Status))}, {l.Count} paired, {l.Count(k => k.on)} connected, kinds {string.Join(" ", l.Select(k => Sort(k.name)))}, {l.Count(k => k.box != null)} with a box");
        foreach (var k in l.Where(k => k.on)) { var g = new Gadget { Name = k.name, Kind = Sort(k.name) }; _ = Charge(g, k.box).ContinueWith(_ => Ui.Post(() => Log.Write($"battery of the {g.Kind}: {g.Battery}"))); }
    }
    /// <summary>After a change in Settings.</summary>
    public static void Apply() { if (Config.I.Gadgets == "Off") Stop(); else Start(); }
    static bool Is(IReadOnlyDictionary<string, object> p) => p.TryGetValue(On, out var v) && v is true; static string Text(IReadOnlyDictionary<string, object> p, string k) => p.TryGetValue(k, out var v) ? v?.ToString() : null;

    /// <summary>Apple's own things on a cable, told apart by their numbers. Phones and tablets only, not keyboards or adapters.</summary>
    public static Gadget Wired(string id)
    {
        id = id.ToLowerInvariant(); int v = id.IndexOf("vid_05ac&pid_"); if (v < 0 || !int.TryParse(id.AsSpan(v + 13, Math.Min(4, id.Length - v - 13)), System.Globalization.NumberStyles.HexNumber, null, out int pid)) return null;
        return pid switch { 0x129a or 0x129f or 0x12a2 or 0x12a3 or 0x12a4 or 0x12a5 or 0x12a6 or 0x12a9 or 0x12ab => new() { Name = "iPad", Kind = "ipad" }, 0x1290 or 0x1292 or 0x1294 or 0x1297 or 0x129c or 0x12a0 or 0x12a8 => new() { Name = "iPhone", Kind = "iphone" }, _ => null };
    }
    /// <summary>What sort of thing it is, going by its name.</summary>
    public static string Sort(string n)
    {
        n = (n ?? "").ToLowerInvariant(); bool H(params string[] w) => w.Any(n.Contains);
        return H("airpods max") ? "max" : H("airpod") ? "pods" : H("iphone") ? "iphone" : H("ipad") ? "ipad" : H("apple watch") ? "watch" : H("macbook", "imac", "mac mini", "mac studio") ? "mac" : H("magic mouse", "mouse") ? "mouse" : H("keyboard", "keys") ? "keyboard" : H("controller", "xbox", "dualsense", "dualshock", "gamepad", "joy-con") ? "pad" : H("buds", "earbud", "beats fit", "powerbeats") ? "buds" : H("head", "beats", "wh-", "wf-", "bose", "sony", "jbl", "airdopes", "soundcore", "studio pro") ? "phones" : H("speaker", "soundbar", "flip", "boom") ? "speaker" : H("phone", "galaxy", "pixel") ? "phone" : "other";
    }
    static void Joined(string id)
    {
        string name, box; lock (gate) { if (!known.TryGetValue(id, out var k)) return; (name, box) = (k.name, k.box); } if (string.IsNullOrWhiteSpace(name)) return; var g = new Gadget { Name = name, Kind = Sort(name) };
        bool phone = g.Kind is "iphone" or "ipad" or "phone" or "watch" or "mac"; // phones come and go on their own all day, so they aren't shown every time
        Ui.Post(() => { if (!Show(g, box ?? name, phone ? 600000 : 45000)) return; if (g.Kind is "pods" or "max") Listen(g); _ = Charge(g, box); });
    }
    /// <summary>Has the Island show it, unless it did so a moment ago. Call on the main thread.</summary>
    public static bool Show(Gadget g, string key, int quiet)
    {
        if (Config.I.Gadgets == "Off" || !Config.I.Island || Config.I.Gadgets == "Apple only" && !g.Apple) return false; long t = Clock.Now; if (shown.TryGetValue(key, out var was) && t - was < quiet) return false; shown[key] = t;
        g.At = t; g.Until = t + 5200; last = g; Log.Write("connected: " + g.Kind); App.Island?.Greet(); return true;
    }
    static void Better(Gadget g) { if (last != g) return; if (Clock.Now < g.Until) g.Until = Math.Max(g.Until, Clock.Now + 3200); App.Island?.Greet(); }

    /// <summary>Windows knows the battery of many headphones, mice and controllers a moment after they connect.</summary>
    static async Task Charge(Gadget g, string box)
    {
        if (box == null) return; foreach (int wait in new[] { 500, 1200, 2000 })
        {
            await Task.Delay(wait); if (g.Battery >= 0) return;
            try { foreach (var d in await DeviceInformation.FindAllAsync($"System.Devices.ContainerId:=\"{{{box.Trim('{', '}')}}}\"", new[] { Power }, DeviceInformationKind.Device)) if (d.Properties.TryGetValue(Power, out var v) && v is byte b && b <= 100) { Ui.Post(() => { if (g.Battery < 0) g.Battery = b; Better(g); }); return; } }
            catch (Exception e) { Log.Write("battery: " + e.Message); return; }
        }
    }
    /// <summary>AirPods say out loud how full they are. Listens for that for a few seconds after yours connect, and only to ones right by the PC.</summary>
    static void Listen(Gadget g)
    {
        try
        {
            var w = new BluetoothLEAdvertisementWatcher(); w.AdvertisementFilter.Advertisement.ManufacturerData.Add(new BluetoothLEManufacturerData { CompanyId = 0x004C }); w.SignalStrengthFilter.InRangeThresholdInDBm = -68; int best = -200;
            w.Received += (_, a) => { foreach (var m in a.Advertisement.ManufacturerData) if (m.CompanyId == 0x004C && Pods(m.Data.ToArray()) is { } p && a.RawSignalStrengthInDBm >= best - 4) { best = Math.Max(best, a.RawSignalStrengthInDBm); Ui.Post(() => { bool same = (g.Left, g.Right, g.Case) == (p.l, p.r, p.box); (g.Left, g.Right) = (p.l, p.r); if (p.box >= 0) g.Case = p.box; g.Battery = p.l >= 0 && p.r >= 0 ? Math.Min(p.l, p.r) : Math.Max(p.l, p.r) is >= 0 and var one ? one : g.Battery; if (!same) Better(g); }); } };
            w.Start(); Ui.After(9000, () => { try { w.Stop(); } catch { } });
        }
        catch (Exception e) { Log.Write("AirPods: " + e.Message); }
    }
    /// <summary>Reads the battery of both sides and the case from what AirPods send out. In steps of ten, -1 for one that's put away.</summary>
    public static (int l, int r, int box)? Pods(byte[] d)
    {
        if (d == null || d.Length < 8 || d[0] != 0x07 || d[1] != 0x19) return null; int V(int n) => n <= 10 ? n * 10 : -1; bool flip = (d[5] >> 4 & 2) == 0; int a = V(d[6] >> 4), b = V(d[6] & 15); var r = flip ? (a, b, V(d[7] & 15)) : (b, a, V(d[7] & 15)); return a < 0 && b < 0 ? null : r;
    }
}

public partial class Island
{
    readonly Spring gad = new(0, 300, 32), pop = new(0, 190, 15), juice = new(0, 45, 13);
    /// <summary>Comes out, or takes in what's new about the thing it's already showing.</summary>
    public void Greet() { if (Gadgets.Now is { } g && gad.To < .5f) { pop.Snap(0); juice.Snap(0); Ui.After(1750, () => Dirty = true); } volUntil = 0; Dirty = true; Watch(); }

    void DrawGadget(Gadget g, float x, float y, float ww, float hh, float dt)
    {
        pop.To = 1; Ease(pop, dt); juice.To = Math.Max(0, g.Battery) / 100f; if (g.Battery >= 0 && pop.V > .6f) Ease(juice, dt); float a0 = A, cy = y + hh / 2, z = .55f + .45f * pop.V; var c = White(.97f); bool more = Clock.Now - g.At > 1700;
        var dc = Gpu.Dc; var old = dc.Transform; dc.Transform = System.Numerics.Matrix3x2.CreateScale(z) * System.Numerics.Matrix3x2.CreateTranslation(x + 41, cy) * old; Portrait(g.Kind); dc.Transform = old;
        float right = g.Battery >= 0 ? 66 : 20; string sub = "Connected"; if (more) { if (g.Kind == "pods" && (g.Left >= 0 || g.Right >= 0)) { var l = new List<string>(); if (g.Left >= 0) l.Add("L " + g.Left + "%"); if (g.Right >= 0) l.Add("R " + g.Right + "%"); if (g.Case >= 0) l.Add(L.T("Case") + " " + g.Case + "%"); sub = string.Join("   ", l); } }
        Text(g.Name, x + 80, cy - 21, ww - 80 - right, 22, 14.5f, c, 650); Text(sub, x + 80, cy, ww - 80 - right, 20, 12.5f, White(.62f), 500);
        if (g.Battery < 0) return; var ink = g.Battery <= 20 ? Rgb(0xFF5A52) : Rgb(0x34D35C); const float r = 19; float bx = x + ww - 38; const int n = 76; int lit = (int)MathF.Round(n * Math.Clamp(juice.V, 0, 1));
        for (int i = 0; i < n; i++) { float an = i * MathF.Tau / n; Dot(bx + r * MathF.Sin(an), cy - r * MathF.Cos(an), 1.75f, i < lit ? ink : White(.13f)); } Text(g.Battery.ToString(), bx - 20, cy - 11, 40, 21, g.Battery == 100 ? 11.5f : 13, c, 650, 1); A = a0;
    }
    /// <summary>A drawing of the thing, about 46 across, around the middle.</summary>
    void Portrait(string kind)
    {
        var shell = White(.97f); var shade = new Color4(.74f, .76f, .80f, 1); var dark = new Color4(.16f, .17f, .20f, 1); var dc = Gpu.Dc;
        void Tilted(float deg, float cx, float cy, Action a) { var o = dc.Transform; dc.Transform = System.Numerics.Matrix3x2.CreateRotation(deg * MathF.PI / 180, new(cx, cy)) * o; a(); dc.Transform = o; }
        void Slab(float w, float h, float r) { Fill(-w / 2, -h / 2, w, h, r, shade); Fill(-w / 2 + 1.4f, -h / 2 + 1.4f, w - 2.8f, h - 2.8f, r - 1.4f, new Color4(.03f, .03f, .04f, 1)); Fill(-w / 2 + 3, -h / 2 + 3, w - 6, h - 6, r - 3, new Color4(.20f, .38f, .86f, 1)); Dot(w * .12f, h * .20f, w * .26f, new Color4(.58f, .36f, .90f, .75f)); Dot(-w * .12f, -h * .12f, w * .22f, new Color4(.30f, .68f, .98f, .75f)); }
        switch (kind)
        {
            case "pods" or "buds":
                for (int s = -1; s <= 1; s += 2) { int k = s; Tilted(k * -9, k * 11, 0, () => { Fill(k * 11 - 3.4f + k * 1.5f, -7, 6.8f, 25, 3.4f, shell); Fill(k * 11 + k * 1.5f + (k > 0 ? 1.2f : -3.4f), -4, 2.2f, 20, 1.1f, shade); Dot(k * 10, -9.5f, 8.6f, shell); Dot(k * 5.2f, -8.5f, 4.6f, shade); Dot(k * 4.4f, -8.4f, 3, dark); Fill(k * 11 + k * 1.5f - 2, 15.6f, 4, 1.7f, .85f, shade); }); } break;
            case "max" or "phones":
                for (int i = 0; i <= 40; i++) { float an = MathF.PI + i * MathF.PI / 40; Dot(16 * MathF.Cos(an), 1 + 18 * MathF.Sin(an), 1.9f, shade); } for (int k = -1; k <= 1; k += 2) { Fill(k * 16 - 6.5f, -2, 13, 21, 6.2f, shell); Fill(k * 10.2f - 2.2f, 1, 4.4f, 15, 2.2f, dark); } break;
            case "iphone" or "phone": Slab(23, 44, 6.5f); Fill(-4, -18, 8, 2.6f, 1.3f, new Color4(0, 0, 0, 1)); break;
            case "ipad": Slab(33, 43, 5.5f); break;
            case "watch": Fill(-7, -22, 14, 44, 5, dark); Slab(23, 27, 8); break;
            case "mac": Fill(-18, -14, 36, 24, 3, shade); Fill(-16.4f, -12.4f, 32.8f, 20.8f, 2, new Color4(.20f, .38f, .86f, 1)); Fill(-23, 10, 46, 4, 2, shell); break;
            case "mouse": Fill(-11, -18, 22, 36, 11, shell); Line(0, -17, 0, -5, shade, 1.4f); break;
            case "keyboard": Fill(-23, -11, 46, 22, 4, shell); for (int j = 0; j < 3; j++) for (int i = 0; i < 8; i++) Fill(-19.6f + i * 5, -7.6f + j * 5.2f, 3.8f, 3.8f, 1, shade); break;
            default: Dot(0, 0, 20, White(.14f)); Sym(kind switch { "pad" => "\uE7FC", "speaker" => "\uE7F5", _ => "\uE702" }, 0, 0, 20, shell); break;
        }
    }
}
