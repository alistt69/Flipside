using System.Net.NetworkInformation;

namespace Flipside;

internal sealed class NetworkMeter
{
    internal sealed record Sample(long Time, string Link, double Down, double Up, long Received, long Sent);
    NetworkInterface[] links = [];
    readonly Dictionary<string, (long rx, long tx)> last = new();
    long refresh, previous, received, sent;
    DateTime date;
    readonly string file;
    long saved;
    public NetworkMeter(string directory)
    {
        file = Path.Combine(directory, "network-day.txt");
        try
        {
            var data = File.ReadAllLines(file);
            if (data.Length == 3 && data[0] == DateTime.Today.ToString("yyyyMMdd") &&
                long.TryParse(data[1], out var rx) && long.TryParse(data[2], out var tx))
                (date, received, sent) = (DateTime.Today, rx, tx);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public Sample Read()
    {
        long now = Environment.TickCount64;
        if (now >= refresh)
        {
            links = NetworkInterface.GetAllNetworkInterfaces().Where(n =>
                n.OperationalStatus == OperationalStatus.Up &&
                n.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211 &&
                n.GetIPProperties().GatewayAddresses.Count > 0).ToArray();
            refresh = now + 8000;
            foreach (var id in last.Keys.Except(links.Select(n => n.Id)).ToList()) last.Remove(id);
        }
        if (date != DateTime.Today) (date, received, sent) = (DateTime.Today, 0, 0);
        long down = 0, up = 0;
        foreach (var n in links)
        {
            var stats = n.GetIPStatistics();
            long rx = stats.BytesReceived, tx = stats.BytesSent;
            if (last.TryGetValue(n.Id, out var old))
            {
                down += Math.Max(0, rx - old.rx);
                up += Math.Max(0, tx - old.tx);
            }
            last[n.Id] = (rx, tx);
        }
        double elapsed = (now - previous) / 1000d;
        previous = now;
        received += down;
        sent += up;
        if (now - saved >= 30000)
        {
            saved = now;
            try { File.WriteAllLines(file, [date.ToString("yyyyMMdd"), received.ToString(), sent.ToString()]); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        string link = string.Join(" + ", links.Select(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211
            ? "Wi-Fi" : "Ethernet").Distinct());
        bool valid = elapsed is > 0 and < 4 && links.Length > 0;
        return new(now, link, valid ? down / elapsed : double.NaN, valid ? up / elapsed : double.NaN, received, sent);
    }
}
