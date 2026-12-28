using Vortice.Direct3D11;
using Vortice.DXGI;

namespace Flipside;

public partial class Widget
{
    // Desktop duplication includes ordinary windows. Save just this widget's
    // glass, before any text, charts, controls or album art are drawn.
    ID3D11Texture2D savedGlass;
    long resumeAt, copiedAt;
    int savedX, savedY;
    bool covered;

    protected override void BeforeRender()
    {
        if (Film.On || Id == "peek" || !Visible) return;
        var box = Box;
        bool overlaps = false, hidden = false;
        foreach (var f in Frames())
        {
            if (!f.Hits(box)) continue;
            overlaps = true;
            if (f.L <= box.L && f.T <= box.T && f.R >= box.R && f.B >= box.B)
            {
                hidden = true;
                break;
            }
        }
        if (covered && !overlaps)
        {
            // The desktop compositor can keep drawing a closing window for
            // several frames after it leaves the app list.
            resumeAt = Clock.Now + 200;
            Ui.After(210, () => { if (Visible && !covered) Dirty = true; });
        }
        covered = overlaps;
        bool hold = overlaps || Clock.Now < resumeAt;
        if (under && !hidden || touched && !hold) Dirty = true;
        if (touched && !hold && !D.Paused)
        {
            lock (Gpu.Lock) D.CatchUp();
        }
        (under, touched) = (hidden, hold);
    }

    bool StableGlass => !Closing && !here.Moving && here.V == 1 && held == null;

    protected override bool RestoreGlass()
    {
        // If Flipside started behind a maximized app there is no clean
        // sample yet. Never paint the covering window onto the desktop.
        if (savedGlass == null) return (under || !covered && touched) && !Closing;
        if (savedX != X || savedY != Y) { ReleaseGlass(); return false; }
        if (!touched || !StableGlass) return false;
        using var buffer = Buffer();
        Gpu.Ctx.CopyResource(buffer, savedGlass);
        return true;
    }

    protected override void RememberGlass()
    {
        if (touched || !StableGlass || savedGlass != null && Clock.Now - copiedAt < 80) return;
        savedGlass ??= Gpu.Dev.CreateTexture2D(new Texture2DDescription(
            Format.B8G8R8A8_UNorm, (uint)W, (uint)H, 1, 1, BindFlags.None));
        using var buffer = Buffer();
        Gpu.Ctx.CopyResource(savedGlass, buffer);
        (savedX, savedY, copiedAt) = (X, Y, Clock.Now);
    }

    protected override void ReleaseGlass()
    {
        savedGlass?.Dispose();
        savedGlass = null;
    }
}
