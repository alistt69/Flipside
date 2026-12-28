using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace Flipside;

// Sample off the render thread. NVML is optional and comes with the NVIDIA driver.
internal sealed class Telemetry : IDisposable
{
    [DllImport("kernel32")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [StructLayout(LayoutKind.Sequential)]
    struct Memory { public uint Size, Load; public ulong Total, Available, Page, FreePage, Virtual, FreeVirtual, Extended; }
    [DllImport("kernel32")] static extern bool GlobalMemoryStatusEx(ref Memory status);

    [StructLayout(LayoutKind.Sequential)] struct Usage { public uint Gpu, Memory; }
    [StructLayout(LayoutKind.Sequential)] struct VideoMemory { public ulong Total, Free, Used; }
    const string Lib = "nvml.dll";
    [DllImport(Lib), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlInit_v2();
    [DllImport(Lib), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlShutdown();
    [DllImport(Lib), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);
    [DllImport(Lib), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetName(IntPtr device, StringBuilder name, uint size);
    [DllImport(Lib), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetUtilizationRates(IntPtr device, out Usage usage);
    [DllImport(Lib), DefaultDllImportSearchPaths(DllImportSearchPath.System32)] static extern int nvmlDeviceGetMemoryInfo(IntPtr device, out VideoMemory memory);

    long idleBefore, totalBefore;
    bool initialized, attempted;
    IntPtr gpu;
    string processor, graphics = "—";
    static string CpuName()
    {
        try
        {
            string name = Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", "") as string;
            var model = System.Text.RegularExpressions.Regex.Match(name ?? "", @"\bi[3579]-\w+");
            if (model.Success) return model.Value;
            return name?.Replace("AMD ", "").Replace("(R)", "").Replace("(TM)", "").Trim() ?? "—";
        }
        catch { return "—"; }
    }

    static string Capacity(ulong used, ulong total) =>
        $"{used / 1073741824d:0.0} / {total / 1073741824d:0} GB";

    internal sealed record Sample(float[] Values, string[] Labels, long Time);

    public Sample Read()
    {
        float cpu = float.NaN, load = float.NaN, ram = float.NaN, vram = float.NaN;
        string physical = "—", video = "—";
        processor ??= CpuName();
        if (GetSystemTimes(out var idle, out var kernel, out var user))
        {
            long total = kernel + user;
            if (totalBefore > 0 && total > totalBefore)
                cpu = Math.Clamp(1 - (idle - idleBefore) / (float)(total - totalBefore), 0, 1);
            (idleBefore, totalBefore) = (idle, total);
        }
        var m = new Memory { Size = (uint)Marshal.SizeOf<Memory>() };
        if (GlobalMemoryStatusEx(ref m) && m.Total > 0 && m.Available <= m.Total)
        {
            ram = (m.Total - m.Available) / (float)m.Total;
            physical = Capacity(m.Total - m.Available, m.Total);
        }
        try
        {
            if (!attempted)
            {
                attempted = true;
                initialized = nvmlInit_v2() == 0;
                if (initialized && nvmlDeviceGetHandleByIndex_v2(0, out var device) == 0)
                {
                    gpu = device;
                    var name = new StringBuilder(128);
                    if (nvmlDeviceGetName(gpu, name, 128) == 0)
                        graphics = name.ToString().Replace("NVIDIA ", "").Replace("GeForce ", "");
                }
            }
            if (gpu != IntPtr.Zero)
            {
                if (nvmlDeviceGetUtilizationRates(gpu, out var rates) == 0 && rates.Gpu <= 100)
                    load = rates.Gpu / 100f;
                if (nvmlDeviceGetMemoryInfo(gpu, out var v) == 0 && v.Total > 0 && v.Used <= v.Total)
                {
                    vram = v.Used / (float)v.Total;
                    video = Capacity(v.Used, v.Total);
                }
            }
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        { gpu = IntPtr.Zero; }
        return new([cpu, load, ram, vram], [processor, graphics, physical, video], Environment.TickCount64);
    }

    public void Dispose()
    {
        if (!initialized) return;
        initialized = false;
        nvmlShutdown();
    }
}
