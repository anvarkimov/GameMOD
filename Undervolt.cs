using System.Runtime.InteropServices;

namespace GameMOD;

/// <summary>
/// NVIDIA видеокартада андервольт — Afterburner'даги "битта нуқтада текис график" билан бир хил натижа:
///  1) графикни частота бўйича суриш (+offset MHz) — NVAPI SetPstates20 (P0, графика домени);
///  2) максимал частотани қулфлаш — NVML SetGpuLockedClocks.
/// Шунда видеокарта макс частотага пастроқ кучланишда етади ва ундан юқорига чиқмайди.
/// </summary>
public sealed class Undervolt : IDisposable
{
    // ---- NVAPI ----
    private const uint ID_Initialize = 0x0150E828;
    private const uint ID_EnumPhysicalGPUs = 0xE5AC921F;
    private const uint ID_GetPstates20 = 0x6FF81213;
    private const uint ID_SetPstates20 = 0x0F4DAE6B;
    private const int PSTATES20_SIZE = 0x1CF8;              // NV_GPU_PERF_PSTATES20_INFO_V2
    private const int PSTATES20_VER = PSTATES20_SIZE | (2 << 16);
    private const int CLK0 = 20 + 8;                        // pstates[0].clocks[0]

    [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr NvQuery(uint id);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int NvInit();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int NvEnum([Out] IntPtr[] handles, out int count);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int NvPstates(IntPtr gpu, IntPtr info);

    // ---- NVML ----
    private const string Nvml = "nvml.dll";
    [DllImport(Nvml)] private static extern int nvmlInit_v2();
    [DllImport(Nvml)] private static extern int nvmlShutdown();
    [DllImport(Nvml)] private static extern IntPtr nvmlErrorString(int result);
    [DllImport(Nvml)] private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);
    [DllImport(Nvml)] private static extern int nvmlDeviceSetGpuLockedClocks(IntPtr device, uint minMHz, uint maxMHz);
    [DllImport(Nvml)] private static extern int nvmlDeviceResetGpuLockedClocks(IntPtr device);

    private readonly IntPtr _nvGpu;
    private readonly IntPtr _nvmlDev;
    private readonly NvPstates? _getP, _setP;
    private readonly bool _ok;

    public string? Error { get; private set; }
    public bool Available => _ok;

    public Undervolt()
    {
        try
        {
            NvCheck(Fn<NvInit>(ID_Initialize)(), "NvAPI_Initialize");
            var handles = new IntPtr[64];
            NvCheck(Fn<NvEnum>(ID_EnumPhysicalGPUs)(handles, out int n), "EnumPhysicalGPUs");
            if (n < 1) throw new InvalidOperationException("NVIDIA видеокарта топилмади");
            _nvGpu = handles[0];
            _getP = Fn<NvPstates>(ID_GetPstates20);
            _setP = Fn<NvPstates>(ID_SetPstates20);

            NvmlCheck(nvmlInit_v2(), "nvmlInit");
            NvmlCheck(nvmlDeviceGetHandleByIndex_v2(0, out _nvmlDev), "nvmlGetHandle");
            _ok = true;
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }

    /// <summary>Андервольтни қўяди: график +offsetMHz га сурилади, частота maxMHz дан ошмайди.</summary>
    public bool Apply(int offsetMHz, uint maxMHz)
    {
        if (!_ok) return false;
        try
        {
            SetOffset(offsetMHz);
            NvmlCheck(nvmlDeviceSetGpuLockedClocks(_nvmlDev, 210, maxMHz), "SetGpuLockedClocks");
            Error = null;
            return true;
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            return false;
        }
    }

    /// <summary>Видеокартани стандарт ҳолатига қайтаради.</summary>
    public void Reset()
    {
        if (!_ok) return;
        try { SetOffset(0); } catch { }
        nvmlDeviceResetGpuLockedClocks(_nvmlDev);
    }

    /// <summary>Ҳозирги P0 графика частота силжиши (MHz).</summary>
    public int? CurrentOffset()
    {
        if (!_ok) return null;
        IntPtr buf = NewInfo();
        try
        {
            if (_getP!(_nvGpu, buf) != 0) return null;
            return Marshal.ReadInt32(buf, CLK0 + 12) / 1000;
        }
        finally { Marshal.FreeHGlobal(buf); }
    }

    private void SetOffset(int offsetMHz)
    {
        IntPtr buf = NewInfo();
        try
        {
            Marshal.WriteInt32(buf, 8, 1);                    // numPstates
            Marshal.WriteInt32(buf, 12, 1);                   // numClocks
            Marshal.WriteInt32(buf, 16, 0);                   // numBaseVoltages
            Marshal.WriteInt32(buf, 20, 0);                   // pstates[0].pstateId = P0
            Marshal.WriteInt32(buf, CLK0 + 0, 0);             // domainId = графика
            Marshal.WriteInt32(buf, CLK0 + 4, 1);             // typeId (GetPstates20 қайтарган қиймат)
            Marshal.WriteInt32(buf, CLK0 + 12, offsetMHz * 1000); // freqDelta, кГц
            NvCheck(_setP!(_nvGpu, buf), "SetPstates20");
        }
        finally { Marshal.FreeHGlobal(buf); }
    }

    private static IntPtr NewInfo()
    {
        IntPtr buf = Marshal.AllocHGlobal(PSTATES20_SIZE);
        for (int i = 0; i < PSTATES20_SIZE; i += 4) Marshal.WriteInt32(buf, i, 0);
        Marshal.WriteInt32(buf, 0, PSTATES20_VER);
        return buf;
    }

    private static T Fn<T>(uint id) where T : Delegate
    {
        IntPtr p = NvQuery(id);
        if (p == IntPtr.Zero) throw new InvalidOperationException($"NVAPI функцияси топилмади (0x{id:X8})");
        return Marshal.GetDelegateForFunctionPointer<T>(p);
    }

    private static void NvCheck(int status, string what)
    {
        if (status != 0) throw new InvalidOperationException($"{what}: NVAPI хатоси {status}");
    }

    private static void NvmlCheck(int result, string what)
    {
        if (result != 0)
            throw new InvalidOperationException($"{what}: {Marshal.PtrToStringAnsi(nvmlErrorString(result))} (код {result})");
    }

    public void Dispose()
    {
        if (_ok) nvmlShutdown();
    }
}
