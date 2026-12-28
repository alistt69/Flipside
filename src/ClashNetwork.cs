using System.IO.Pipes;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Principal;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Flipside;

internal sealed class ClashNetwork
{
    const string Country = "Выбор страны", Ping = "📡 Пинг (только проверка)";
    internal static readonly string[] Modes = ["rule", "global", "direct"];
    internal sealed record Group(string Now, string[] All);
    internal sealed record State(string Mode, bool Tun, Group Rule, Group Global, Group Tests)
    {
        public Group Active => Mode == "global" ? Global : Rule;
        public string Selected => Mode == "direct" ? null : Active?.Now;
    }
    record Tunnel(bool Enable);
    record Settings(string Mode, Tunnel Tun);
    record Delay
    {
        [JsonPropertyName("delay")] public int? Milliseconds { get; init; }
    }

    // The local Verge pipe uses HTTP framing, not a TCP listener.
    static readonly HttpClient Pipe = new(new SocketsHttpHandler
    {
        UseProxy = false, AllowAutoRedirect = false, UseCookies = false,
        ConnectCallback = async (_, ct) =>
        {
            var pipe = new NamedPipeClientStream(".", "verge-mihomo", PipeDirection.InOut,
                PipeOptions.Asynchronous, TokenImpersonationLevel.Identification);
            try { await pipe.ConnectAsync(900, ct); return pipe; }
            catch { pipe.Dispose(); throw; }
        }
    }) { BaseAddress = new Uri("http://localhost/"), Timeout = TimeSpan.FromSeconds(12) };
    readonly HttpClient api;
    public ClashNetwork(HttpClient client = null) => api = client ?? Pipe;
    static string PathFor(string name) => "proxies/" + Uri.EscapeDataString(name);

    public async Task<State> Read()
    {
        using var limit = new CancellationTokenSource(3000);
        var config = await api.GetFromJsonAsync<Settings>("configs", limit.Token);
        if (!Modes.Contains(config?.Mode)) throw new InvalidDataException("Unknown mode");
        using var doc = await api.GetFromJsonAsync<JsonDocument>("proxies", limit.Token);
        var proxies = doc.RootElement.GetProperty("proxies");
        Group Find(string name) => proxies.TryGetProperty(name, out var item)
            ? item.Deserialize<Group>(JsonSerializerOptions.Web) : null;
        return new(config.Mode, config.Tun?.Enable == true, Find(Country), Find("GLOBAL"), Find(Ping));
    }

    // The probe groups use NBSP, the routing groups use regular spaces.
    // Match for display only. Always send back the exact selector member.
    public static string Member(Group group, string country) =>
        group?.All?.FirstOrDefault(s => s.Replace('\u00a0', ' ').Trim().EndsWith(" " + country, StringComparison.Ordinal)
            || s == country);

    public async Task<int?> Test(string member)
    {
        if (member == null) return null;
        try
        {
            const string url = "http://cp.cloudflare.com/generate_204";
            var reply = await api.GetFromJsonAsync<Delay>(PathFor(member) + "/delay?timeout=10000&url=" + Uri.EscapeDataString(url));
            return reply?.Milliseconds is > 0 and < 65535 ? reply.Milliseconds : null;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException) { return null; }
    }

    public async Task<State> Change(State before, string mode, string country)
    {
        if (before == null || !Modes.Contains(mode)) throw new InvalidOperationException();
        using var limit = new CancellationTokenSource(5000);
        var live = await Read();
        if (live.Mode != before.Mode) throw new InvalidOperationException("Mode changed in Verge");
        string target = null;
        if (country != null)
        {
            if (mode == "direct") throw new InvalidOperationException();
            var group = mode == "global" ? live.Global : live.Rule;
            target = Member(group, country) ?? throw new InvalidOperationException("Missing country");
            if (target != group.Now)
            {
                using var result = await api.PutAsJsonAsync(PathFor(mode == "global" ? "GLOBAL" : Country),
                    new { name = target }, limit.Token);
                result.EnsureSuccessStatusCode();
            }
        }
        if (mode != live.Mode)
        {
            using var result = await api.PatchAsJsonAsync("configs", new { mode }, limit.Token);
            result.EnsureSuccessStatusCode();
        }
        var check = await Read();
        if (check.Mode != mode || target != null && target != check.Selected)
            throw new InvalidOperationException("Clash did not confirm the change");
        return check;
    }
}
