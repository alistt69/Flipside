using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Vortice.DXGI;
using Vortice.WIC;

namespace Flipside;

/// <summary>Keeps Flipside small and quiet: hands back memory it's done with, and rests while nobody is at the PC.</summary>
public static class Lean
{
    [StructLayout(LayoutKind.Sequential)] struct LASTINPUT { public uint Size, Time; }
    [DllImport("user32")] static extern bool GetLastInputInfo(ref LASTINPUT i);
    [DllImport("kernel32")] static extern IntPtr GetProcessHeap(); [DllImport("kernel32")] static extern nuint HeapCompact(IntPtr h, uint f);
    [DllImport("kernel32")] static extern bool SetProcessWorkingSetSize(IntPtr p, nint min, nint max);
    [DllImport("winmm")] static extern uint timeBeginPeriod(uint ms); [DllImport("winmm")] static extern uint timeEndPeriod(uint ms);

    const int After = 5 * 60_000; static long busy; static bool sharp; static int mine;
    /// <summary>Nobody has touched the mouse or keyboard for five minutes and nothing is playing.</summary>
    public static volatile bool Away; public static bool Pretend, Never; // Pretend: for the test script
    public static long Still { get { var i = new LASTINPUT { Size = 8 }; return GetLastInputInfo(ref i) ? unchecked((uint)Environment.TickCount - i.Time) : 0; } }

    /// <summary>A few times a second: is anyone there, and does the clock still need to be exact?</summary>
    public static void Look()
    {
        bool away = Pretend || !Never && Config.I.RestWhenAway && Still > After && !Media.Playing && !Countdown.On && !Config.I.ShowInScreenshots; if (away != Away) { Away = away; if (away) Soon(3000); else { Ui.Hurry(); App.RedrawAll(); } }
        if (sharp && Environment.TickCount64 - busy > 2000) { sharp = false; timeEndPeriod(1); }
    }
    /// <summary>Something is moving, so the clock has to be exact to the millisecond. While nothing moves Windows can use its slower, thriftier one.</summary>
    public static void Moving() { busy = Environment.TickCount64; if (!sharp) { sharp = true; timeBeginPeriod(1); } }

    /// <summary>Tidies up a little later, once, however often it's asked. Call after something big has closed.</summary>
    public static void Soon(int ms = 5000) { int me = ++mine; Ui.After(ms, () => { if (me != mine) return; if (Icons.Working && !Away) { Soon(1500); return; } Task.Run(Tidy); }); }
    /// <summary>Only ever compacts our own heap. The others belong to the graphics driver and to Windows, which may be using or removing them that very moment, and that ended Flipside without a word in 1.2.</summary>
    static void Tidy()
    {
        try
        {
            Icons.Forget(); GC.Collect(2, GCCollectionMode.Aggressive, true, true); GC.WaitForPendingFinalizers();
            lock (Gpu.Lock) { Gpu.D2D.ClearResources(0); Gpu.Ctx.Flush(); using var d = Gpu.Dev.QueryInterface<IDXGIDevice3>(); d.Trim(); } Live.Lighten();
            HeapCompact(GetProcessHeap(), 0); GC.Collect(2, GCCollectionMode.Aggressive, true, true);
            Shed();
        }
        catch (Exception e) { Log.Write("tidy: " + e.Message); }
    }
    /// <summary>Lets Windows have back every page that starting up needed and nothing has touched since.</summary>
    public static void Shed() => SetProcessWorkingSetSize(-1, -1, -1);
}

/// <summary>The graphics programs, made ready beforehand, so starting doesn't have to build them. One that's missing or changed is simply built on the spot.</summary>
public static class Ready
{
    static readonly Lazy<Dictionary<string, byte[]>> all = new(() =>
    {
        var d = new Dictionary<string, byte[]>(); try { using var s = typeof(Ready).Assembly.GetManifestResourceStream("Shaders.bin"); if (s == null) return d; using var z = new BrotliStream(s, CompressionMode.Decompress); using var r = new BinaryReader(z); for (int n = r.ReadInt32(); n > 0; n--) { var k = r.ReadString(); d[k] = r.ReadBytes(r.ReadInt32()); } } catch (Exception e) { Log.Write("ready-made shaders: " + e.Message); } return d;
    });
    static string Key(string code, string entry, string profile) => entry + "|" + profile + "|" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)))[..24];
    public static byte[] Get(string code, string entry, string profile) => all.Value.TryGetValue(Key(code, entry, profile), out var b) ? b : null;
    /// <summary>For building Flipside: writes them all to a file.</summary>
    public static int Make(string file)
    {
        var l = new List<(string code, string entry, string profile)>(); foreach (var e in new[] { "glass", "card", "half_" }) l.Add((Gpu.Hlsl, e, "ps_5_0")); foreach (var e in new[] { "vs", "full" }) l.Add((Gpu.Hlsl, e, "vs_5_0")); l.Add((Gpu.Hlsl + WinAnim.Code, "win", "ps_5_0"));
        l.Add((Gpu.Hlsl + Live.Art, "wallVs", "vs_5_0")); foreach (var e in Live.Own.Select(o => o.id).Concat(new[] { "blend_", "play" })) l.Add((Gpu.Hlsl + Live.Art, e, "ps_5_0"));
        var done = l.AsParallel().AsOrdered().Select(x => (Key(x.code, x.entry, x.profile), Gpu.Compile(x.code, x.entry, x.profile))).ToList();
        using var f = File.Create(file); using var z = new BrotliStream(f, CompressionLevel.SmallestSize); using var w = new BinaryWriter(z); w.Write(done.Count); foreach (var (k, b) in done) { w.Write(k); w.Write(b.Length); w.Write(b); } return 0;
    }
}

/// <summary>Reads picture files with the part of Windows made for it. The settings window's own reader would bring in all of its toolkit.</summary>
public static class Pictures
{
    /// <summary>Colours already multiplied by how see-through they are. With square, the middle is cut out; most is the longest side allowed.</summary>
    public static (byte[] px, int w, int h) Read(Stream s, bool square = false, int most = 0)
    {
        using var f = new IWICImagingFactory(); using var d = f.CreateDecoderFromStream(s, DecodeOptions.CacheOnLoad); using var frame = d.GetFrame(0); IWICBitmapSource p = frame; var bin = new List<IDisposable>();
        try
        {
            int w = (int)p.Size.Width, h = (int)p.Size.Height;
            if (square && w != h) { int q = Math.Min(w, h); var c = f.CreateBitmapClipper(); bin.Add(c); c.Initialize(p, new Vortice.Mathematics.RectI((w - q) / 2, (h - q) / 2, q, q)); p = c; w = h = q; }
            if (most > 0 && Math.Max(w, h) > most) { double k = most / (double)Math.Max(w, h); w = Math.Max(1, (int)Math.Round(w * k)); h = Math.Max(1, (int)Math.Round(h * k)); var z = f.CreateBitmapScaler(); bin.Add(z); z.Initialize(p, (uint)w, (uint)h, BitmapInterpolationMode.Fant); p = z; }
            var v = f.CreateFormatConverter(); bin.Add(v); v.Initialize(p, PixelFormat.Format32bppPBGRA); var px = new byte[w * h * 4]; v.CopyPixels((uint)(w * 4), px); return (px, w, h);
        }
        finally { bin.Reverse(); foreach (var b in bin) b.Dispose(); }
    }
}

/// <summary>
/// Fetches app icons in a second, short-lived copy of Flipside. Windows keeps every icon it has ever handed to a program, about 50 MB
/// for all of a PC's apps, and only lets go when that program ends. So that program isn't this one.
/// </summary>
public static class Fetcher
{
    const int Bytes = 256 * 256 * 4; static Process p; static readonly object gate = new(); static long used; static int failed;
    /// <summary>The plain 256 pixel icon, or null if there is none. Throws when the helper can't be used.</summary>
    public static byte[] Get(string path)
    {
        lock (gate)
        {
            if (failed > 2) throw new Exception("no helper");
            try
            {
                if (p == null || p.HasExited) { p?.Dispose(); p = Process.Start(new ProcessStartInfo(Environment.ProcessPath, "--fetch") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, StandardInputEncoding = new UTF8Encoding(false) }); try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch { } Ui.After(3000, Check); }
                used = Environment.TickCount64; p.StandardInput.WriteLine(path); p.StandardInput.Flush(); var s = p.StandardOutput.BaseStream; int ok = s.ReadByte(); if (ok < 0) throw new Exception("it stopped"); if (ok == 0) return null; var b = new byte[Bytes]; s.ReadExactly(b); used = Environment.TickCount64; return b;
            }
            catch (Exception e) { failed++; Log.Write("icon helper: " + e.Message); End(); throw; }
        }
    }
    static void Check() { if (!Monitor.TryEnter(gate)) { Ui.After(3000, Check); return; } try { if (p == null) return; if (Environment.TickCount64 - used > 2500) End(); else Ui.After(3000, Check); } finally { Monitor.Exit(gate); } }
    static void End() { try { p?.StandardInput.Close(); if (p != null && !p.WaitForExit(300)) p.Kill(); } catch { } p?.Dispose(); p = null; }
    /// <summary>The helper itself: a path in, a picture out, until the other side hangs up.</summary>
    public static int Serve()
    {
        using var i = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false)); using var o = Console.OpenStandardOutput();
        while (i.ReadLine() is { } path) { byte[] b = null; try { b = Icons.Load(path); } catch { } if (b == null || b.Length != Bytes) o.WriteByte(0); else { o.WriteByte(1); o.Write(b); } o.Flush(); } return 0;
    }
}
