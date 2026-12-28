using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Flipside;

/// <summary>
/// The words of the song that's playing, line by line in time with it. Off until someone switches it on, because it asks lrclib.net,
/// a free lyrics library, for them. Only the song's name, artist and length are sent. Nothing is kept once Flipside closes.
/// </summary>
public static class Lyrics
{
    public enum Step { Off, Looking, Timed, None }
    public static Step Now = Step.Off; public static List<(double at, string s)> Lines = new(); static string key; static int turn;
    static readonly HttpClient web = Make(); static HttpClient Make() { var h = new HttpClient { Timeout = TimeSpan.FromSeconds(12) }; h.DefaultRequestHeaders.UserAgent.ParseAdd("Flipside/" + App.Version.Split(' ')[0]); return h; }
    static readonly Dictionary<string, List<(double, string)>> had = new();

    /// <summary>Called now and then: looks for new words when the song has changed.</summary>
    public static void Check()
    {
        if (Film.On) return; if (!Config.I.Lyrics) { if (Now != Step.Off) { Now = Step.Off; key = null; Lines = new(); turn++; } return; }
        var k = Media.Any && !string.IsNullOrWhiteSpace(Media.Title) ? Media.Title + "\n" + Media.Artist : null; if (k == key) return; key = k; int mine = ++turn; Lines = new(); if (k == null) { Now = Step.None; return; }
        if (had.TryGetValue(k, out var l)) { Set(l); return; } Now = Step.Looking; string title = Media.Title, artist = Media.Artist ?? "";
        Ui.After(900, () => { if (mine != turn) return; double len = Media.Where().len; Task.Run(async () => { var got = await Find(title, artist, len); Ui.Post(() => { if (got != null) { if (had.Count > 60) had.Clear(); had[k] = got; } if (mine == turn) Set(got ?? new()); }); }); }); // a moment, as players say the name first and the length later
    }
    static void Set(List<(double, string)> l) { Lines = l; Now = l.Count > 0 ? Step.Timed : Step.None; App.RedrawAll(); }
    /// <summary>For the film and the test bench: words of our own.</summary>
    public static void Pretend(string lrc) { Lines = Read(lrc); Now = Lines.Count > 0 ? Step.Timed : Step.None; }

    /// <summary>Song names on video sites come with all sorts of extras that no library knows about.</summary>
    public static (string title, string artist) Clean(string title, string artist)
    {
        artist = Regex.Replace(artist ?? "", @"\s*-\s*Topic$|VEVO$", "", RegexOptions.IgnoreCase).Trim(); title = Regex.Replace(title ?? "", @"\s*[\(\[][^\)\]]*\b(official|video|audio|lyrics?|visuali[sz]er|remaster(ed)?|hd|4k|mv|m/v|explicit)\b[^\)\]]*[\)\]]", "", RegexOptions.IgnoreCase); title = Regex.Replace(title, @"\s*\|.*$", "").Trim();
        var m = Regex.Match(title, @"^(.+?)\s+[-–—]\s+(.+)$"); if (m.Success && (artist.Length == 0 || m.Groups[1].Value.Contains(artist, StringComparison.OrdinalIgnoreCase) || artist.Replace(" ", "").Contains(m.Groups[1].Value.Replace(" ", ""), StringComparison.OrdinalIgnoreCase))) return (m.Groups[2].Value.Trim(), m.Groups[1].Value.Trim()); return (title, artist);
    }
    /// <summary>Null if the library couldn't be reached, so it's tried again next time.</summary>
    static async Task<List<(double, string)>> Find(string title, string artist, double len)
    {
        (title, artist) = Clean(title, artist); if (title.Length == 0) return new(); string E(string s) => Uri.EscapeDataString(s);
        try
        {
            if (artist.Length > 0) { using var r = await web.GetAsync($"https://lrclib.net/api/get?track_name={E(title)}&artist_name={E(artist)}" + (len > 20 ? $"&duration={(int)Math.Round(len)}" : "")); if (r.IsSuccessStatusCode) { using var j = JsonDocument.Parse(await r.Content.ReadAsStringAsync()); if (Timed(j.RootElement) is { Count: > 0 } a) return a; } }
            using var q = await web.GetAsync($"https://lrclib.net/api/search?track_name={E(title)}" + (artist.Length > 0 ? $"&artist_name={E(artist)}" : "")); if (!q.IsSuccessStatusCode) return null; using var all = JsonDocument.Parse(await q.Content.ReadAsStringAsync()); if (all.RootElement.ValueKind != JsonValueKind.Array) return new();
            // another recording of the same song is only any good if it is just as long
            double Long(JsonElement e) => e.TryGetProperty("duration", out var d) && d.ValueKind == JsonValueKind.Number ? d.GetDouble() : 0; foreach (var e in all.RootElement.EnumerateArray().OrderBy(e => len > 20 ? Math.Abs(Long(e) - len) : 0)) { if (len > 20 && Math.Abs(Long(e) - len) > 4) break; if (artist.Length == 0 && len <= 20) break; if (Timed(e) is { Count: > 0 } a) return a; }
            return new();
        }
        catch (Exception e) { Log.Write("lyrics: " + e.GetType().Name); return null; }
    }
    static List<(double, string)> Timed(JsonElement e) => e.TryGetProperty("syncedLyrics", out var s) && s.ValueKind == JsonValueKind.String ? Read(s.GetString()) : null;
    public static List<(double, string)> Read(string lrc)
    {
        var l = new List<(double, string)>(); foreach (var line in (lrc ?? "").Split('\n')) { var m = Regex.Matches(line, @"\[(\d+):(\d+(?:\.\d+)?)\]"); if (m.Count == 0) continue; var t = line[(m[^1].Index + m[^1].Length)..].Trim(); foreach (Match k in m) l.Add((int.Parse(k.Groups[1].Value) * 60 + double.Parse(k.Groups[2].Value, CultureInfo.InvariantCulture), t)); }
        return l.OrderBy(x => x.Item1).ToList();
    }
    /// <summary>Which line is being sung, -1 before the first.</summary>
    public static int At(double sec) { int lo = -1; for (int i = 0; i < Lines.Count && Lines[i].at <= sec + .18; i++) lo = i; return lo; }
    /// <summary>The line being sung right now, or null in a pause.</summary>
    public static string Line { get { if (Now != Step.Timed) return null; var (at, len) = Media.Where(); if (len <= 0) return null; int i = At(at); return i < 0 || Lines[i].s.Length == 0 ? null : Lines[i].s; } }
    public static string Say => Now switch { Step.Looking => "Looking for the lyrics…", Step.None => "No timed lyrics for this one", _ => "" };
    public static void Switch(bool on) { Config.I.Lyrics = on; Config.Save(); Check(); App.RedrawAll(); }
}
