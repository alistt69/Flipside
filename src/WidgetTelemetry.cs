namespace Flipside;

public partial class Widget
{
    static readonly string[] MetricNames = ["CPU", "GPU", "RAM", "VRAM"];
    static readonly int[] LightLines = [0x92D7FF, 0x8BEAD4, 0xC7B9FF, 0xFFCAA1];
    static readonly int[] DarkLines = [0x005CAD, 0x006854, 0x623EB4, 0x9D4500];
    Telemetry monitor;
    readonly Queue<Telemetry.Sample> history = new();
    Telemetry.Sample latest;
    bool sampling;

    void SampleTelemetry()
    {
        if (sampling) return;
        if (!Visible)
        {
            if (monitor != null)
            {
                var previous = monitor;
                monitor = null;
                history.Clear();
                latest = null;
                Task.Run(previous.Dispose);
            }
            return;
        }
        sampling = true;
        var source = monitor ??= new Telemetry();
        Task.Run(() =>
        {
            Telemetry.Sample reading = null;
            try { reading = source.Read(); }
            catch (Exception e) { Log.Write("Telemetry: " + e.Message); }
            Ui.Post(() =>
            {
                sampling = false;
                if (!Visible || reading == null) return;
                while (history.Count >= 61 || history.Count > 0 && reading.Time - history.Peek().Time > 60000)
                    history.Dequeue();
                history.Enqueue(reading);
                latest = reading;
                if (!under) Dirty = true;
            });
        });
    }

    void DrawTelemetry(float x, float y)
    {
        if (latest == null) SampleTelemetry();
        float progress = latest == null ? 1 : Math.Clamp((Environment.TickCount64 - latest.Time) / 180f, 0, 1);
        if (progress < 1 && history.Count > 1 && Moves && !under) Animating = true;
        else progress = 1;
        float shift = (1 - progress) * (1 - progress);
        for (int row = 0; row < 4; row++)
        {
            float cy = y + 34 + row * 42;
            string label = latest?.Labels[row] ?? "—";
            float value = latest?.Values[row] ?? float.NaN;
            Text(MetricNames[row], x + 19, cy - 17, 100, 17, 13, Fg, 650);
            Text(label, x + 19, cy, 100, 16, 11.5f, Soft(.82f), 500);
            Text(float.IsFinite(value) ? $"{value * 100:0}%" : "—",
                x + ww - 68, cy - 14, 49, 28, 17, Fg, 600, 2);

            var ink = Paint_ is { Ink: >= 0 } ? Fg : Rgb((Lit ? DarkLines : LightLines)[row]);
            float left = x + 123, right = x + ww - 77;
            float px = 0, py = 0;
            long lastTime = 0;
            foreach (var sample in history)
            {
                float v = sample.Values[row];
                if (!float.IsFinite(v)) { lastTime = 0; continue; }
                float age = (latest.Time - sample.Time) / 1000f;
                float sx = right - (right - left) * Math.Max(0, age - shift) / 60;
                float sy = cy + 14 - 28 * v;
                if (lastTime != 0 && sample.Time - lastTime < 2200)
                {
                    if (sample == latest) sy += (py - sy) * shift;
                    Line(px, py, sx, sy, ink, 1.65f);
                }
                if (sample == latest) Dot(sx, sy, 2.45f, ink);
                (px, py, lastTime) = (sx, sy, sample.Time);
            }
        }
    }
}
