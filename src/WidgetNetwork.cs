namespace Flipside;

public partial class Widget
{
    static readonly string[] Countries = ["Финляндия", "Германия"];
    static readonly string[] Tabs = ["Rule", "Global", "Direct"];
    readonly ClashNetwork clash = new();
    ClashNetwork.State route;
    NetworkMeter meter;
    readonly Queue<NetworkMeter.Sample> speeds = new();
    readonly Queue<int?>[] delays = [new(), new()];
    NetworkMeter.Sample speed;
    bool metering, readingRoute, testing, changing;
    long nextRoute, nextTest, failureUntil;
    int epoch;
    string pending;

    void RefreshNetwork()
    {
        if (!Visible || Film.On) return;
        if (!metering)
        {
            metering = true;
            Task.Run(() =>
            {
                NetworkMeter.Sample sample = null;
                try { sample = (meter ??= new NetworkMeter(Config.Dir)).Read(); }
                catch (Exception) { meter = null; }
                Ui.Post(() =>
                {
                    metering = false;
                    speed = sample;
                    if (sample != null)
                    {
                        while (speeds.Count > 0 && sample.Time - speeds.Peek().Time > 60000) speeds.Dequeue();
                        speeds.Enqueue(sample);
                    }
                    if (Visible && !under) Dirty = true;
                });
            });
        }
        if (!changing && !readingRoute && Clock.Now >= nextRoute)
        {
            readingRoute = true;
            int current = epoch;
            nextRoute = Clock.Now + 3000;
            Task.Run(async () =>
            {
                ClashNetwork.State state = null;
                try { state = await clash.Read(); }
                catch (Exception) { }
                Ui.Post(() =>
                {
                    readingRoute = false;
                    if (current != epoch) return;
                    route = state;
                    if (state == null)
                    {
                        foreach (var values in delays) values.Clear();
                        nextTest = 0;
                    }
                    else if (Visible && Clock.Now >= nextTest) TestCountries(state);
                    if (Visible && !under) Dirty = true;
                });
            });
        }
    }

    void TestCountries(ClashNetwork.State state)
    {
        if (testing) return;
        testing = true;
        nextTest = Clock.Now + 15000;
        Task.Run(async () =>
        {
            var results = new int?[2];
            try { results = await Task.WhenAll(Countries.Select(name => clash.Test(ClashNetwork.Member(state.Tests, name)))); }
            catch (Exception) { }
            Ui.Post(() =>
            {
                testing = false;
                if (route == null) return;
                for (int i = 0; i < results.Length; i++)
                {
                    if (delays[i].Count >= 20) delays[i].Dequeue();
                    delays[i].Enqueue(results[i]);
                }
                if (Visible && !under) Dirty = true;
            });
        });
    }

    void SelectRoute(string control, string mode, string country = null)
    {
        if (Editing || changing || route == null || country == null && route.Mode == mode) return;
        var before = route;
        ++epoch;
        changing = true;
        pending = control;
        Dirty = true;
        Task.Run(async () =>
        {
            ClashNetwork.State after = null;
            try { after = await clash.Change(before, mode, country); }
            catch (Exception) { }
            Ui.Post(() =>
            {
                changing = false;
                pending = null;
                route = after;
                failureUntil = after == null ? Clock.Now + 4000 : 0;
                nextRoute = 0;
                Dirty = true;
            });
        });
    }

    static string Traffic(double bytes, bool rate)
    {
        if (!double.IsFinite(bytes)) return "—";
        string[] units = ["Б", "КБ", "МБ", "ГБ", "ТБ"];
        int i = 0;
        while (bytes >= 1000 && i < units.Length - 1) { bytes /= 1000; i++; }
        return $"{bytes:0.#} {units[i]}" + (rate ? "/с" : "");
    }

    void DrawNetwork(float x, float y)
    {
        if (speed == null && !metering && meter == null) RefreshNetwork();
        var blue = Rgb(Lit ? 0x005CAD : 0x95E4FF);
        var peach = Rgb(Lit ? 0x9D4500 : 0xFFCEA4);
        var green = Rgb(Lit ? 0x006854 : 0x94F3C3);
        float l = x + 18, r = x + ww - 18, span = r - l;
        Fill(l, y + 15, span, 34, 11, Black(.18f));
        for (int i = 0; i < 3; i++)
        {
            string mode = ClashNetwork.Modes[i], id = "mode-" + mode;
            float left = l + i * span / 3;
            bool selected = route?.Mode == mode;
            if (selected || Hot == id) Fill(left + 3, y + 18, span / 3 - 6, 28, 8, Soft(selected ? .23f : .11f));
            Text(pending == id ? "…" : Tabs[i], left, y + 15, span / 3, 34, 13,
                selected ? Fg : Soft(route == null ? .5f : .85f), selected ? 650 : 500, 1);
            if (!Editing && route != null) Area(id, left, y + 15, span / 3, 34, () => SelectRoute(id, mode)).Right = Menu;
        }
        for (int i = 0; i < 2; i++)
        {
            string country = Countries[i], id = "country-" + i;
            string member = ClashNetwork.Member(route?.Active, country);
            float cy = y + 76 + i * 39;
            if (Hot == id) Fill(l - 5, cy - 18, span + 10, 36, 9, Soft(.10f));
            if (i == 0)
            {
                Fill(l, cy - 7, 22, 14, 2, White());
                Fill(l + 6, cy - 7, 4, 14, 0, Rgb(0x174B8D));
                Fill(l, cy - 2, 22, 4, 0, Rgb(0x174B8D));
            }
            else
            {
                Fill(l, cy - 7, 22, 14, 2, Rgb(0x171517));
                Fill(l, cy + 1, 22, 6, 2, Rgb(0xFFCD52));
                Fill(l, cy - 2, 22, 4.5f, 0, Rgb(0xEA413B));
            }
            Text(country, l + 30, cy - 14, 98, 28, 14, member == null ? Fg2 : Fg, 550);
            var series = delays[i];
            int? ms = series.LastOrDefault();
            int max = Math.Max(100, series.Max() ?? 0);
            float px = 0, py = 0;
            int j = 20 - series.Count;
            foreach (var sample in series)
            {
                float sx = l + 130 + j++ * 4;
                if (sample == null) { px = 0; continue; }
                float sy = cy + 9 - 18f * sample.Value / max;
                var colour = i == 0 ? green : blue;
                if (px != 0) Line(px, py, sx, sy, colour, 1.5f);
                if (j == 20) Dot(sx, sy, 2, colour);
                (px, py) = (sx, sy);
            }
            Text(ms.HasValue ? $"{ms} мс" : testing ? "…" : "—", r - 90, cy - 13, 66, 26, 13, Fg, 550, 2);
            bool active = member != null && member == route?.Selected;
            if (pending == id) Text("…", r - 17, cy - 13, 18, 26, 13, Fg, 600, 1);
            else if (active) { Dot(r - 8, cy, 7.5f, green); Sym("\uE73E", r - 8, cy, 10, Lit ? White() : Black(), 700); }
            else Ring(r - 8, cy, 6.7f, Soft(.55f), 1.3f);
            if (!Editing && member != null) Area(id, l - 5, cy - 18, span + 10, 36,
                () => SelectRoute(id, route?.Mode == "global" ? "global" : "rule", country)).Right = Menu;
        }
        Line(l, y + 141, r, y + 141, Soft(.2f));
        Text(string.IsNullOrEmpty(speed?.Link) ? "Нет сети" : speed.Link, l, y + 149, 133, 22, 13, Fg, 600);
        string status = Clock.Now < failureUntil ? "Ошибка переключения" : route == null ? "Clash недоступен" :
            !route.Tun ? "TUN выключен" : route.Tests == null ? "Нет группы пинга" : "Весь трафик · 60 с";
        Text(status, r - 166, y + 149, 166, 22, 12, Fg2, 500, 2);
        long newest = speeds.LastOrDefault()?.Time ?? 0;
        double peak = Math.Max(1, speeds.Where(s => double.IsFinite(s.Down)).Select(s => Math.Max(s.Down, s.Up)).DefaultIfEmpty().Max());
        for (int i = 1; i <= 3; i++) Line(l, y + 206 + i * 19, r, y + 206 + i * 19, Soft(.12f));
        for (int i = 0; i < 2; i++)
        {
            var colour = i == 0 ? blue : peach;
            string arrow = i == 0 ? "↓ " : "↑ ";
            double rate = speed == null ? double.NaN : i == 0 ? speed.Down : speed.Up;
            Text(arrow + Traffic(rate, true), i == 0 ? l : r - 148, y + 172, 148, 29, 18, colour, 600, i == 0 ? 0 : 2);
            long prev = 0;
            float px = 0, py = 0;
            foreach (var sample in speeds)
            {
                double v = i == 0 ? sample.Down : sample.Up;
                if (!double.IsFinite(v)) { prev = 0; continue; }
                float sx = r - (newest - sample.Time) * span / 60000f;
                float sy = y + 263 - 55 * (float)(v / peak);
                if (prev != 0 && sample.Time - prev < 2200) Line(px, py, sx, sy, colour, 1.6f);
                if (sample == speed) Dot(sx, sy, 2.2f, colour);
                (prev, px, py) = (sample.Time, sx, sy);
            }
            double volume = speed == null ? double.NaN : i == 0 ? speed.Received : speed.Sent;
            Text(arrow + Traffic(volume, false), i == 0 ? l : r - 105, y + 270, 105, 21, 12, Fg2, 500, i == 0 ? 0 : 2);
        }
        Text("Сегодня", l, y + 270, span, 21, 11.5f, Fg2, 500, 1);
    }
}
