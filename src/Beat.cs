using System.Runtime.InteropServices;

namespace Flipside;

[ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioClient
{
    [PreserveSig] int Initialize(int share, int flags, long length, long period, IntPtr format, IntPtr session); [PreserveSig] int GetBufferSize(out uint n); [PreserveSig] int GetStreamLatency(out long t); [PreserveSig] int GetCurrentPadding(out uint n); [PreserveSig] int IsFormatSupported(int share, IntPtr f, out IntPtr near);
    [PreserveSig] int GetMixFormat(out IntPtr f); [PreserveSig] int GetDevicePeriod(out long a, out long b); [PreserveSig] int Start(); [PreserveSig] int Stop(); [PreserveSig] int Reset(); [PreserveSig] int SetEventHandle(IntPtr h); [PreserveSig] int GetService(ref Guid id, [MarshalAs(UnmanagedType.IUnknown)] out object o);
}
[ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioCaptureClient { [PreserveSig] int GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong at, out ulong time); [PreserveSig] int ReleaseBuffer(uint frames); [PreserveSig] int GetNextPacketSize(out uint n); }

/// <summary>
/// Hears what the PC is playing and turns it into 32 levels, from bass to treble. It only runs while something on the screen moves to the music.
/// The sound is measured and thrown away at once: nothing is kept, saved or sent. It never uses the microphone.
/// </summary>
public static class Beat
{
    public static readonly float[] Bands = new float[32]; public static float Level, Bass, Middle, Treble, Travel;
    const int Size = 2048; static readonly float[] ring = new float[Size]; static int at; static long wanted = -99999; static Thread thread; static readonly object gate = new(); static float top = .2f; static float rate = 48000;
    /// <summary>Call this again and again while the levels are needed. It stops listening two seconds after the last call.</summary>
    public static void Want()
    {
        wanted = Environment.TickCount64; if (Film.On || thread != null) return; lock (gate) { if (thread != null) return; thread = new Thread(Listen) { IsBackground = true, Name = "music levels" }; thread.SetApartmentState(ApartmentState.MTA); thread.Start(); }
    }
    static bool Needed => Environment.TickCount64 - wanted < 2000;

    static void Listen()
    {
        while (Needed) { try { Hear(); } catch (Exception e) { Log.Write("music levels: " + e.Message); for (int i = 0; i < 30 && Needed; i++) Thread.Sleep(100); } }
        Array.Clear(Bands); Level = Bass = Middle = Treble = 0; lock (gate) thread = null;
    }
    static unsafe void Hear()
    {
        var en = (IMMDeviceEnumerator)new MMDeviceEnumerator(); if (en.GetDefaultAudioEndpoint(0, 1, out var d) != 0) { Thread.Sleep(500); return; } d.GetId(out var id); IAudioClient c = null; IntPtr f = 0;
        try
        {
            var g = typeof(IAudioClient).GUID; Marshal.ThrowExceptionForHR(d.Activate(ref g, 23, 0, out var o)); c = (IAudioClient)o; Marshal.ThrowExceptionForHR(c.GetMixFormat(out f));
            int ch = Marshal.ReadInt16(f, 2), bits = Marshal.ReadInt16(f, 14); rate = Marshal.ReadInt32(f, 4); if (bits != 32 || ch < 1) throw new Exception($"sound comes as {bits} bits"); Marshal.ThrowExceptionForHR(c.Initialize(0, 0x20000, 2_000_000, 0, f, 0)); // 0x20000: what is being played, not the microphone
            var g2 = typeof(IAudioCaptureClient).GUID; Marshal.ThrowExceptionForHR(c.GetService(ref g2, out var o2)); var cap = (IAudioCaptureClient)o2; Marshal.ThrowExceptionForHR(c.Start()); long heard = Environment.TickCount64, look = heard, last = System.Diagnostics.Stopwatch.GetTimestamp();
            while (Needed)
            {
                bool any = false; int hr = cap.GetNextPacketSize(out uint n); if (hr < 0) return;
                while (n > 0)
                {
                    if (cap.GetBuffer(out var p, out uint fr, out uint fl, out _, out _) != 0) return; var s = (float*)p; bool quiet = (fl & 2) != 0;
                    for (int i = 0; i < fr; i++) { float v = 0; if (!quiet) for (int k = 0; k < Math.Min(ch, 2); k++) v += s[i * ch + k]; ring[at] = v / Math.Min(ch, 2); at = (at + 1) % Size; } any |= !quiet; cap.ReleaseBuffer(fr); if (cap.GetNextPacketSize(out n) != 0) return;
                }
                long now = Environment.TickCount64; if (any) heard = now; else if (now - heard > 90) for (int i = 0; i < 800; i++) { ring[at] = 0; at = (at + 1) % Size; } // nothing is playing, so nothing arrives
                long t = System.Diagnostics.Stopwatch.GetTimestamp(); Work((t - last) / (float)System.Diagnostics.Stopwatch.Frequency); last = t;
                if (now - look > 2000) { look = now; if (en.GetDefaultAudioEndpoint(0, 1, out var d2) == 0) { d2.GetId(out var id2); Marshal.ReleaseComObject(d2); if (id2 != id) return; } } // headphones plugged in, for example
                Thread.Sleep(Level < .003f ? 40 : 14);
            }
            c.Stop();
        }
        finally { if (f != 0) Marshal.FreeCoTaskMem(f); if (c != null) Marshal.ReleaseComObject(c); Marshal.ReleaseComObject(d); Marshal.ReleaseComObject(en); }
    }

    static readonly float[] re = new float[Size], im = new float[Size], raw = new float[32];
    static void Work(float dt)
    {
        dt = Math.Clamp(dt, .001f, .1f); int from = at; for (int i = 0; i < Size; i++) { re[i] = ring[(from + i) % Size] * (.5f - .5f * MathF.Cos(2 * MathF.PI * i / (Size - 1))); im[i] = 0; }
        Fourier(re, im); float peak = 0;
        for (int b = 0; b < 32; b++)
        {
            float lo = 42 * MathF.Pow(330, b / 32f), hi = 42 * MathF.Pow(330, (b + 1) / 32f); int a = Math.Max(1, (int)(lo * Size / rate)), z = Math.Max(a + 1, (int)MathF.Ceiling(hi * Size / rate)); float m = 0; for (int i = a; i < z && i < Size / 2; i++) m = Math.Max(m, re[i] * re[i] + im[i] * im[i]);
            m = MathF.Sqrt(m) * 4 / Size; float db = 20 * MathF.Log10(m + 1e-6f) + b * .55f; raw[b] = Math.Clamp((db + 58) / 52, 0, 1); peak = Math.Max(peak, raw[b]); // treble is always much softer than bass, so it gets a lift
        }
        top = peak > top ? peak : Math.Max(.30f, top - dt * .05f); float up = 1 - MathF.Exp(-dt * 34), down = 1 - MathF.Exp(-dt * 7.5f); float all = 0;
        for (int b = 0; b < 32; b++) { float v = raw[b] / top; v = v * v * (1.6f - .6f * v); Bands[b] += (v - Bands[b]) * (v > Bands[b] ? up : down); if (Bands[b] < .0005f) Bands[b] = 0; all += Bands[b]; }
        Level = Math.Min(1, all / 32 * 2); Bass = Avg(0, 6); Middle = Avg(8, 19); Treble = Avg(20, 31); Travel += dt * (.25f + 2.6f * Level + 1.4f * Bass) * Math.Min(1, Level * 30);
    }
    static float Avg(int a, int b) { float s = 0; for (int i = a; i <= b; i++) s += Bands[i]; return s / (b - a + 1); }
    static void Fourier(float[] a, float[] b)
    {
        int n = a.Length; for (int i = 1, j = 0; i < n; i++) { int k = n >> 1; for (; (j & k) != 0; k >>= 1) j ^= k; j ^= k; if (i < j) { (a[i], a[j]) = (a[j], a[i]); (b[i], b[j]) = (b[j], b[i]); } }
        for (int len = 2; len <= n; len <<= 1)
        {
            float an = -2 * MathF.PI / len, wr = MathF.Cos(an), wi = MathF.Sin(an); for (int i = 0; i < n; i += len) { float cr = 1, ci = 0; for (int k = 0; k < len / 2; k++) { int u = i + k, v = u + len / 2; float xr = a[v] * cr - b[v] * ci, xi = a[v] * ci + b[v] * cr; a[v] = a[u] - xr; b[v] = b[u] - xi; a[u] += xr; b[u] += xi; float nr = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = nr; } }
        }
    }

    // ---------- for the film: the same sums, but over a sound file and one frame at a time ----------
    static float[] song;
    /// <summary>Loads a plain 48,000 Hz, 16-bit, one-channel WAV.</summary>
    public static void Load(string wav) { var b = File.ReadAllBytes(wav); song = new float[(b.Length - 44) / 2]; for (int i = 0; i < song.Length; i++) song[i] = BitConverter.ToInt16(b, 44 + i * 2) / 32768f; rate = 48000; }
    public static void Play(double sec, float dt) { if (song == null) return; int end = (int)(sec * 48000) + Size / 2; for (int i = 0; i < Size; i++) { int k = end - Size + i; ring[i] = k >= 0 && k < song.Length ? song[k] : 0; } at = 0; Work(dt); }
}
