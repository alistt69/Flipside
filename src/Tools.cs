using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Flipside;

/// <summary>Extra menus for the apps people build games and programs with.</summary>
public static class Tools
{
    public record Kit(string Name, string Menu, (string say, string key, int[] vk)[] Keys, Func<List<(string name, string path)>> Recent, Action<string> Open, string What);
    const int Ctrl = 0x11, Shift = 0x10, Alt = 0x12;
    static readonly Kit Studio = new("Roblox Studio", "Test", new[] { ("Play or Pause", "F5", new[] { 0x74 }), ("Run", "F8", new[] { 0x77 }), ("Stop", "Shift+F5", new[] { Shift, 0x74 }), (null, null, null), ("Server and Clients", "F7", new[] { 0x76 }), (null, null, null), ("Find in All Scripts", "Ctrl+Shift+F", new[] { Ctrl, Shift, 0x46 }) }, Places, p => N.Open(p), "Recent places");
    static readonly Kit Unity = new("Unity", "Play", new[] { ("Play or Stop", "Ctrl+P", new[] { Ctrl, 0x50 }), ("Pause", "Ctrl+Shift+P", new[] { Ctrl, Shift, 0x50 }), ("Next Frame", "Ctrl+Alt+P", new[] { Ctrl, Alt, 0x50 }), (null, null, null), ("Build Settings…", "Ctrl+Shift+B", new[] { Ctrl, Shift, 0x42 }), ("Build and Run", "Ctrl+B", new[] { Ctrl, 0x42 }) }, Projects, OpenProject, "Recent projects");
    static readonly Kit Code = new("Code", "Run", new[] { ("Start Debugging", "F5", new[] { 0x74 }), ("Run Without Debugging", "Ctrl+F5", new[] { Ctrl, 0x74 }), ("Stop", "Shift+F5", new[] { Shift, 0x74 }), (null, null, null), ("Command Palette…", "Ctrl+Shift+P", new[] { Ctrl, Shift, 0x50 }), ("Go to File…", "Ctrl+P", new[] { Ctrl, 0x50 }), ("Find in All Files", "Ctrl+Shift+F", new[] { Ctrl, Shift, 0x46 }) }, null, null, null);
    static readonly Kit Blender = new("Blender", "Render", new[] { ("Render Image", "F12", new[] { 0x7B }), ("Render Animation", "Ctrl+F12", new[] { Ctrl, 0x7B }), (null, null, null), ("Play Animation", "Space", new[] { 0x20 }) }, Blends, p => N.Open(p), "Recent files");

    /// <summary>The kit for a program, or null for any ordinary one.</summary>
    public static Kit For(string exe) => exe == null ? null : Path.GetFileNameWithoutExtension(exe).ToLowerInvariant() switch { "robloxstudiobeta" or "robloxstudio" => Studio, "unity" or "unity hub" => Unity, "code" or "cursor" or "windsurf" or "vscodium" or "code - insiders" => Code, "blender" or "blender-launcher" => Blender, _ => null };
    public static Kit Now { get { var it = Apps.ActiveApp; return For(it?.Exe) is { } k && !(k == Unity && it.Exe.EndsWith("Hub.exe", StringComparison.OrdinalIgnoreCase)) ? k : null; } }
    public static Kit Of(AppItem it) => For(it.Exe) ?? (it.Name == "Unity Hub" || it.Aumid?.StartsWith("UnityTechnologies.UnityHub") == true ? Unity : it.Name == "Roblox Studio" ? Studio : it.Name.StartsWith("Blender") ? Blender : null);
    /// <summary>The last few things opened in it, newest first.</summary>
    public static List<MenuItem> Recent(Kit k, int most)
    {
        if (k?.Recent == null) return new(); try { return k.Recent().Take(most).Select(r => new MenuItem(r.name.Length > 38 ? r.name[..37] + "…" : r.name, () => k.Open(r.path))).ToList(); } catch (Exception e) { Log.Write("recent in " + k.Name + ": " + e.Message); return new(); }
    }

    static List<(string, string)> Places()
    {
        var l = new List<(long when, string path)>(); using var root = Registry.CurrentUser.OpenSubKey(@"Software\Roblox\RobloxStudio"); if (root == null) return new();
        foreach (var n in root.GetSubKeyNames().Where(n => n.Contains("rbxRecentFiles"))) { using var k = root.OpenSubKey(n); foreach (var v in k.GetValueNames()) { var m = Regex.Match(v, @"^(\d+)name$"); if (m.Success && k.GetValue(v) is string p && File.Exists(p)) l.Add((long.TryParse(k.GetValue(m.Groups[1].Value + "lastReadTime")?.ToString(), out var t) ? t : -int.Parse(m.Groups[1].Value), Path.GetFullPath(p))); } }
        return l.OrderByDescending(x => x.when).DistinctBy(x => x.path.ToLowerInvariant()).Select(x => (Path.GetFileNameWithoutExtension(x.path), x.path)).ToList();
    }
    static List<(string, string)> Projects()
    {
        var l = new List<(long when, string path)>(); var hub = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "UnityHub", "projects-v1.json"); if (Environment.GetEnvironmentVariable("FLIPSIDE_UNITY_TEST") is { } t) hub = t;
        if (File.Exists(hub)) { using var j = JsonDocument.Parse(File.ReadAllText(hub)); if (j.RootElement.TryGetProperty("data", out var d) && d.ValueKind == JsonValueKind.Object) foreach (var p in d.EnumerateObject()) l.Add((p.Value.TryGetProperty("lastModified", out var m) && m.TryGetInt64(out var ms) ? ms : 0, p.Value.TryGetProperty("path", out var q) ? q.GetString() : p.Name)); }
        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Unity Technologies\Unity Editor 5.x")) if (k != null) foreach (var v in k.GetValueNames().Where(v => v.StartsWith("RecentlyUsedProjectPaths-"))) if (k.GetValue(v) is byte[] b) l.Add((0, Encoding.UTF8.GetString(b).TrimEnd('\0')));
        return l.Where(x => !string.IsNullOrEmpty(x.path) && Directory.Exists(x.path)).Select(x => (x.when, path: Path.GetFullPath(x.path))).OrderByDescending(x => x.when).DistinctBy(x => x.path.ToLowerInvariant()).Select(x => (Path.GetFileName(x.path.TrimEnd('\\')), x.path)).ToList();
    }
    static void OpenProject(string path)
    {
        try
        {
            var f = Path.Combine(path, "ProjectSettings", "ProjectVersion.txt"); var v = File.Exists(f) ? Regex.Match(File.ReadAllText(f), @"m_EditorVersion:\s*(\S+)").Groups[1].Value : ""; var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Unity", "Hub", "Editor", v, "Editor", "Unity.exe");
            if (v != "" && File.Exists(exe)) { N.Open(exe, $"-projectPath \"{path}\""); return; } var hub = Apps.Known.FirstOrDefault(p => p.Value == "Unity Hub").Key; if (hub != null) N.Open(@"shell:AppsFolder\" + hub); else N.Open("explorer.exe", $"\"{path}\""); // a version that isn't installed here: the Hub can sort that out
        }
        catch (Exception e) { Log.Write("unity project: " + e.Message); }
    }
    static List<(string, string)> Blends()
    {
        var home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Blender Foundation", "Blender"); if (!Directory.Exists(home)) return new();
        return Directory.GetDirectories(home).Select(d => Path.Combine(d, "config", "recent-files.txt")).Where(File.Exists).OrderByDescending(File.GetLastWriteTime).SelectMany(File.ReadAllLines).Where(File.Exists).Distinct(StringComparer.OrdinalIgnoreCase).Select(p => (Path.GetFileNameWithoutExtension(p), p)).ToList();
    }
}
