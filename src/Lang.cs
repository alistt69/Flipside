using System.Collections.Concurrent;
using System.Globalization;
using System.IO.Compression;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Flipside;

/// <summary>
/// The language Flipside speaks. The code is written in English, and words are swapped just before they're drawn, so nothing else has to know.
/// Each language is one file in Languages: an English line, then the same line translated. {0} stands for something that changes, like a number or a name.
/// "Flipside.exe --pack Languages Languages.bin" squeezes them into one file, each on its own, so only the language that was picked is ever unpacked.
/// </summary>
public static class L
{
    /// <summary>Every language in the file, English first. hello is only for the page where people choose.</summary>
    public static readonly (string id, string name, string culture, string hello)[] All; static readonly (long at, int size)[] parts;
    static Stream Packed() => Assembly.GetExecutingAssembly().GetManifestResourceStream("Languages.bin");
    static L()
    {
        try
        {
            using var r = new BinaryReader(Packed()); int n = r.ReadInt32(); var all = new (string, string, string, string)[n]; var size = new int[n]; for (int i = 0; i < n; i++) { all[i] = (r.ReadString(), r.ReadString(), r.ReadString(), r.ReadString()); size[i] = r.ReadInt32(); }
            long at = r.BaseStream.Position; var p = new (long, int)[n]; for (int i = 0; i < n; i++) { p[i] = (at, size[i]); at += size[i]; } All = all; parts = p;
        }
        catch (Exception e) { Log.Write("languages: " + e.Message); All = new[] { ("en", "English", "en-US", "Hello") }; parts = new (long, int)[1]; }
    }
    static string[] Unpack(string id)
    {
        int i = Array.FindIndex(All, a => a.id == id); using var s = Packed(); s.Position = parts[i].at; var b = new byte[parts[i].size]; s.ReadExactly(b); using var z = new BrotliStream(new MemoryStream(b), CompressionMode.Decompress); using var r = new StreamReader(z); return r.ReadToEnd().Split('\n');
    }
    /// <summary>Makes Languages.bin. English is stored once, and every other language only has its own words, in the same order.</summary>
    public static int Pack(string folder, string file)
    {
        var list = File.ReadAllLines(System.IO.Path.Combine(folder, "list.txt")).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split('|')).ToArray(); var books = new Dictionary<string, Dictionary<string, string>>(); var en = new List<string>(); var seen = new HashSet<string>();
        foreach (var l in list.Skip(1)) { var w = File.ReadAllLines(System.IO.Path.Combine(folder, l[0] + ".txt")).Where(x => x.Length > 0 && x[0] != '#').ToArray(); if (w.Length % 2 != 0) throw new Exception(l[0] + ".txt has a line without its translation"); var d = books[l[0]] = new(); for (int i = 0; i < w.Length; i += 2) { d[w[i]] = w[i + 1]; if (seen.Add(w[i])) en.Add(w[i]); } }
        var blobs = list.AsParallel().AsOrdered().Select(l => { var m = new MemoryStream(); using (var z = new BrotliStream(m, CompressionLevel.SmallestSize)) z.Write(new System.Text.UTF8Encoding(false).GetBytes(string.Join('\n', l[0] == "en" ? en : en.Select(e => books[l[0]].GetValueOrDefault(e, ""))))); return m.ToArray(); }).ToArray();
        using var f = new BinaryWriter(File.Create(file)); f.Write(list.Length); for (int i = 0; i < list.Length; i++) { foreach (var x in list[i]) f.Write(x); f.Write(blobs[i].Length); } foreach (var b in blobs) f.Write(b); return 0;
    }
    sealed class Book { public Dictionary<string, string> Words = new(); public List<(string first, Regex r, string to)> Shapes = new(); public ConcurrentDictionary<string, string> Got = new(); }
    static volatile Book book; public static string Id = "en";
    /// <summary>Arabic, Hebrew, Persian and Urdu are read from right to left, so windows are laid out the other way round.</summary>
    public static bool Rtl => Id is "ar" or "he" or "fa" or "ur"; public static System.Windows.FlowDirection Flow => Rtl ? System.Windows.FlowDirection.RightToLeft : System.Windows.FlowDirection.LeftToRight;
    /// <summary>Keeps something like "Srpski (latinica)" or "50 %" in one piece in between words that go the other way. It adds two marks nobody can see.</summary>
    public static string Whole(string s)
    {
        if (!Rtl || string.IsNullOrEmpty(s)) return s; bool own = false; foreach (var c in s) { if (c >= '\u0590' && c < '\u0900' || c >= '\uFB1D' && c < '\uFF00') return s; if (char.IsLetterOrDigit(c)) own = true; } return own ? "\u200E" + s + "\u200E" : s;
    }
    /// <summary>For the panels, which draw their own words: makes the dots or a Latin name at the end of an Arabic or Hebrew line land on the proper side.</summary>
    public static string Turned(string s) { if (!Rtl || string.IsNullOrEmpty(s)) return s; foreach (var c in s) if (c >= '\u0590' && c < '\u0900' || c >= '\uFB1D' && c < '\uFF00') return "\u202B" + s + "\u202C"; return s; }
    /// <summary>The same calendar everywhere. Some countries' own one would put its month next to our day.</summary>
    static CultureInfo Plain(CultureInfo c) { if (c.Calendar is GregorianCalendar) return c; var g = c.OptionalCalendars.OfType<GregorianCalendar>().FirstOrDefault(); if (g == null) return c; c = (CultureInfo)c.Clone(); c.DateTimeFormat.Calendar = g; return c; }
    /// <summary>For the names of days and months. The usual Windows one unless a language was picked.</summary>
    public static CultureInfo Culture = Plain(CultureInfo.CurrentCulture);
    /// <summary>Set around words that belong to somebody else, like the title of a song.</summary>
    [ThreadStatic] public static bool Raw;
    /// <summary>Only for the test script: collects words that have no translation yet.</summary>
    public static HashSet<string> Missing;

    /// <summary>The language Windows itself is in, or English if Flipside doesn't have it. Chinese goes by how it's written, the others by their first part.</summary>
    public static string Windows { get { for (var c = CultureInfo.CurrentUICulture; c.Name != ""; c = c.Parent) { var n = c.Name == "nn" || c.Name == "no" ? "nb" : c.Name; if (All.Any(a => a.id == n)) return n; } return "en"; } }
    static string Wanted => All.Any(a => a.id == Config.I.Language) ? Config.I.Language : Windows;
    /// <summary>Reads the language from the settings. True if that changed anything.</summary>
    public static bool Pick()
    {
        var id = Wanted; Culture = Plain(string.IsNullOrEmpty(Config.I.Language) ? CultureInfo.CurrentCulture : CultureInfo.GetCultureInfo(All.First(a => a.id == id).culture)); if (id == Id) return false; Id = id; book = id == "en" ? null : Read(id); return true;
    }
    // these are so short that somebody else's words could fit them too, so only numbers count
    static readonly string[] Numbers = { "{0} of {1}", "{0} lines", "{0} minutes", "Close {0} Windows" };
    static Book Read(string id)
    {
        try
        {
            var b = new Book(); var all = Unpack("en"); var own = Unpack(id);
            for (int i = 0; i < all.Length; i++) { string en = all[i], to = own[i]; if (to == "") continue; en = en.Replace("\\n", "\n"); to = to.Replace("\\n", "\n"); if (!en.Contains("{0}")) { b.Words[en] = to; continue; } b.Shapes.Add((en[..en.IndexOf('{')], new Regex("^" + Regex.Replace(Regex.Escape(en), @"\\\{\d}", Numbers.Contains(en) ? @"(\d+)" : "(.+?)") + "$", RegexOptions.CultureInvariant | RegexOptions.Singleline), to)); }
            return b;
        }
        catch (Exception e) { Log.Write("language " + id + ": " + e.Message); return null; }
    }
    /// <summary>These words in the language that was picked, or as they are if there's no translation.</summary>
    public static string T(string s)
    {
        var b = book; if (b == null || Raw || s == null || s.Length < 2 || s[0] >= '\uE000' && s[0] < '\uF900' || Film.On && !Film.Benching) return s;
        if (b.Words.TryGetValue(s, out var t) || b.Got.TryGetValue(s, out t)) return t; t = s;
        foreach (var (first, r, to) in b.Shapes) { if (first.Length > 0 && !s.StartsWith(first, StringComparison.Ordinal)) continue; var m = r.Match(s); if (!m.Success) continue; t = Regex.Replace(to, @"\{(\d)}", k => { var part = m.Groups[k.Groups[1].Value[0] - '0' + 1].Value; return b.Words.TryGetValue(part, out var q) ? q : part; }); break; }
        if (Missing != null && t == s) lock (Missing) Missing.Add(s); if (b.Got.Count > 3000) b.Got.Clear(); b.Got[s] = t; return t;
    }
    /// <summary>Day and month the way this language writes them.</summary>
    public static string Day(DateTime t) => t.ToString(Culture.TwoLetterISOLanguageName switch { "en" => "ddd MMM d", "ja" => "M月d日(ddd)", "zh" => "M月d日 ddd", "ko" => "M월 d일 (ddd)", "hu" => "MMM d'.,' ddd", "eu" or "mn" => "MMM d, ddd", _ => "ddd d MMM" }, Culture);
    /// <summary>The whole month's name with the day.</summary>
    public static string Date(DateTime t) => Culture.TwoLetterISOLanguageName == "en" ? t.ToString("d MMMM", Culture) : t.ToString("M", Culture);
}

/// <summary>Windows' own text, but in the language that was picked. Every "new TextBlock" in Flipside means this one.</summary>
public class TextBlock : System.Windows.Controls.TextBlock { public new string Text { get => base.Text; set => base.Text = L.Whole(L.T(value)); } }
