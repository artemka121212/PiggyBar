using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace PiggyBar
{
    public sealed class HardwareSensorData
    {
        public float CpuTempC = -1f;
        public float CpuPowerW = -1f;
        public float CpuClockMhz = -1f;
        public float GpuTempC = -1f;
        public float GpuPowerW = -1f;
        public float GpuCoreClockMhz = -1f;
        public float GpuMemClockMhz = -1f;
        public int GpuFanPct = -1;
        public int GpuFanRpm = -1;
        public float GpuVramUsedMb = -1f;
        public float GpuVramTotalMb = -1f;
        public float DiskCFreeGb = -1f;
        public string Disk2Label = "";
        public float Disk2FreeGb = -1f;
        public string Source = "";
    }

    public sealed class HardwareSensors : IDisposable
    {
        private const uint FILE_MAP_READ = 0x0004;
        private const uint MAHM_SIGNATURE = 0x4D41484D; // 'MAHM'
        private const uint HWINFO_SIGNATURE = 0x53695748; // 'HWiS'
        private const uint PDH_FMT_DOUBLE = 0x00000200;

        // AMD ADL_PMLOG_SENSORS indices (from official AMD ADL SDK adl_defines.h)
        private const int ADL_PMLOG_CLK_GFXCLK = 1;
        private const int ADL_PMLOG_CLK_MEMCLK = 2;
        private const int ADL_PMLOG_TEMPERATURE_EDGE = 8;
        private const int ADL_PMLOG_FAN_RPM = 14;
        private const int ADL_PMLOG_FAN_PERCENTAGE = 15;
        private const int ADL_PMLOG_ASIC_POWER = 23;
        private const int ADL_PMLOG_TEMPERATURE_HOTSPOT = 27;
        private const int ADL_PMLOG_TEMPERATURE_GFX = 28;
        private const int ADL_PMLOG_GFX_POWER = 30;
        private const int ADL_PMLOG_TEMPERATURE_CPU = 32;
        private const int ADL_PMLOG_CPU_POWER = 33;
        private const int ADL_PMLOG_CLK_CPUCLK = 34;
        private const int ADL_PMLOG_BOARD_POWER = 73;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr OpenFileMappingW(uint dwDesiredAccess, bool bInheritHandle, string lpName);

        [DllImport("kernel32.dll")]
        private static extern IntPtr MapViewOfFile(IntPtr hFileMappingObject, uint dwDesiredAccess, uint dwFileOffsetHigh, uint dwFileOffsetLow, UIntPtr dwNumberOfBytesToMap);

        [DllImport("kernel32.dll")]
        private static extern bool UnmapViewOfFile(IntPtr lpBaseAddress);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadLibraryW(string lpFileName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string procName);

        [DllImport("kernel32.dll")]
        private static extern bool FreeLibrary(IntPtr hModule);

        [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
        private static extern uint PdhOpenQueryW(string dataSource, IntPtr userData, out IntPtr query);

        [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
        private static extern uint PdhAddEnglishCounterW(IntPtr query, string fullCounterPath, IntPtr userData, out IntPtr counter);

        [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
        private static extern uint PdhExpandWildCardPathW(string dataSource, string wildCardPath, IntPtr expandedPathList, ref uint pathListLength, uint flags);

        [DllImport("pdh.dll")]
        private static extern uint PdhCollectQueryData(IntPtr query);

        [DllImport("pdh.dll")]
        private static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint format, out uint type, out PDH_FMT_COUNTERVALUE value);

        [DllImport("pdh.dll")]
        private static extern uint PdhCloseQuery(IntPtr query);

        [StructLayout(LayoutKind.Sequential)]
        private struct PDH_FMT_COUNTERVALUE
        {
            public uint CStatus;
            public double DoubleValue;
        }

        // --- NVIDIA NVML ---
        [StructLayout(LayoutKind.Sequential)]
        private struct NvmlMemory
        {
            public ulong Total;
            public ulong Free;
            public ulong Used;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvmlInitFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvmlShutdownFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvmlDeviceGetHandleByIndexFn(uint index, out IntPtr device);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvmlDeviceGetTemperatureFn(IntPtr device, uint sensorType, out uint temp);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvmlDeviceGetFanSpeedFn(IntPtr device, out uint speed);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvmlDeviceGetPowerUsageFn(IntPtr device, out uint powerMw);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvmlDeviceGetClockInfoFn(IntPtr device, uint clockType, out uint clockMhz);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvmlDeviceGetMemoryInfoFn(IntPtr device, out NvmlMemory memory);

        private IntPtr _nvmlLib = IntPtr.Zero;
        private bool _nvmlReady = false;
        private IntPtr _nvmlDevice = IntPtr.Zero;
        private NvmlShutdownFn _nvmlShutdown;
        private NvmlDeviceGetTemperatureFn _nvmlGetTemp;
        private NvmlDeviceGetFanSpeedFn _nvmlGetFan;
        private NvmlDeviceGetPowerUsageFn _nvmlGetPower;
        private NvmlDeviceGetClockInfoFn _nvmlGetClock;
        private NvmlDeviceGetMemoryInfoFn _nvmlGetMem;

        // --- AMD ADL2 (atiadlxx.dll) ---
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr AdlAllocFn(int size);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int Adl2CreateFn(AdlAllocFn cb, int enumConnected, out IntPtr ctx);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int Adl2DestroyFn(IntPtr ctx);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int Adl2NumAdaptersFn(IntPtr ctx, out int num);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int Adl2AdapterInfoFn(IntPtr ctx, IntPtr info, int size);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int Adl2PmLogGetFn(IntPtr ctx, int adapterIndex, out AdlPmLogDataOutput pmData);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int Adl2OdnTempGetFn(IntPtr ctx, int adapterIndex, int tempType, out int temp);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int Adl2Od5TempGetFn(IntPtr ctx, int adapterIndex, int thermalIndex, ref AdlTemperature temp);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int Adl2MemInfoGetFn(IntPtr ctx, int adapterIndex, out AdlMemoryInfo mem);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int Adl2DedicatedVramUsageFn(IntPtr ctx, int adapterIndex, out int vramMb);

        [StructLayout(LayoutKind.Sequential)]
        private struct AdlTemperature
        {
            public int Size;
            public int Temperature;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct AdlSingleSensorData
        {
            public int Supported;
            public int Value;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct AdlPmLogDataOutput
        {
            public int Size;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
            public AdlSingleSensorData[] Sensors;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct AdlMemoryInfo
        {
            public long MemorySize;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string MemoryType;
            public long MemoryBandwidth;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct AdlAdapterInfo
        {
            public int Size;
            public int AdapterIndex;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string UDID;
            public int BusNumber;
            public int DeviceNumber;
            public int FunctionNumber;
            public int VendorID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string AdapterName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string DisplayName;
            public int Present;
            public int Exist;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string DriverPath;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string DriverPathExt;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string PNPString;
            public int OSDisplayIndex;
        }

        private IntPtr _adlLib = IntPtr.Zero;
        private IntPtr _adlCtx = IntPtr.Zero;
        private bool _adlReady = false;
        private AdlAllocFn _adlAllocCb;
        private Adl2DestroyFn _adlDestroy;
        private Adl2PmLogGetFn _adlPmLogGet;
        private Adl2OdnTempGetFn _adlOdnTempGet;
        private Adl2Od5TempGetFn _adlOd5TempGet;
        private Adl2MemInfoGetFn _adlMemInfoGet;
        private Adl2DedicatedVramUsageFn _adlVramUsageGet;
        private readonly List<int> _adlAdapters = new List<int>();
        private readonly Dictionary<int, float> _adlVramTotalMb = new Dictionary<int, float>();

        // --- Windows PDH (CPU Freq, ACPI Thermal Zones, GPU Dedicated VRAM) ---
        private IntPtr _cpuFreqQuery = IntPtr.Zero;
        private IntPtr _cpuFreqCounter = IntPtr.Zero;
        private float _cpuBaseMhz = 3500f;

        private IntPtr _thermalQuery = IntPtr.Zero;
        private readonly List<IntPtr> _thermalHiCounters = new List<IntPtr>();
        private readonly List<IntPtr> _thermalStdCounters = new List<IntPtr>();

        private IntPtr _vramQuery = IntPtr.Zero;
        private readonly List<IntPtr> _vramCounters = new List<IntPtr>();

        private int _diskTick = 999;
        private float _cachedDiskC = -1f;
        private string _cachedDisk2Label = "";
        private float _cachedDisk2 = -1f;

        // ACPI static BIOS stub detection (e.g., hardcoded 3010 dK = 27.85 C on desktop boards)
        private float _acpiFirstVal = -1f;
        private bool _acpiSawChange = false;

        // Lazy LibreHardwareMonitor / OpenHardwareMonitor WMI cache (0ms overhead when absent)
        private string _lhmNamespace = null;
        private DateTime _lastLhmProbeUtc = DateTime.MinValue;
        private DateTime _lastWmiAcpiProbeUtc = DateTime.MinValue;
        private bool _wmiAcpiSupported = true;

        public HardwareSensors()
        {
            InitNvml();
            InitAdl();
            InitCpuFreqPdh();
            InitAcpiThermalPdh();
            InitGpuVramPdh();
        }

        private static T GetProc<T>(IntPtr lib, string name) where T : class
        {
            if (lib == IntPtr.Zero) return null;
            IntPtr p = GetProcAddress(lib, name);
            if (p == IntPtr.Zero) return null;
            return Marshal.GetDelegateForFunctionPointer(p, typeof(T)) as T;
        }

        private void InitNvml()
        {
            try
            {
                string[] paths = new string[]
                {
                    Path.Combine(Environment.SystemDirectory, "nvml.dll"),
                    @"C:\Program Files\NVIDIA Corporation\NVSMI\nvml.dll"
                };
                for (int i = 0; i < paths.Length; i++)
                {
                    if (File.Exists(paths[i]))
                    {
                        _nvmlLib = LoadLibraryW(paths[i]);
                        if (_nvmlLib != IntPtr.Zero) break;
                    }
                }
                if (_nvmlLib == IntPtr.Zero) return;

                NvmlInitFn initFn = GetProc<NvmlInitFn>(_nvmlLib, "nvmlInit_v2") ?? GetProc<NvmlInitFn>(_nvmlLib, "nvmlInit");
                _nvmlShutdown = GetProc<NvmlShutdownFn>(_nvmlLib, "nvmlShutdown");
                NvmlDeviceGetHandleByIndexFn getHandle = GetProc<NvmlDeviceGetHandleByIndexFn>(_nvmlLib, "nvmlDeviceGetHandleByIndex_v2")
                    ?? GetProc<NvmlDeviceGetHandleByIndexFn>(_nvmlLib, "nvmlDeviceGetHandleByIndex");
                _nvmlGetTemp = GetProc<NvmlDeviceGetTemperatureFn>(_nvmlLib, "nvmlDeviceGetTemperature");
                _nvmlGetFan = GetProc<NvmlDeviceGetFanSpeedFn>(_nvmlLib, "nvmlDeviceGetFanSpeed");
                _nvmlGetPower = GetProc<NvmlDeviceGetPowerUsageFn>(_nvmlLib, "nvmlDeviceGetPowerUsage");
                _nvmlGetClock = GetProc<NvmlDeviceGetClockInfoFn>(_nvmlLib, "nvmlDeviceGetClockInfo");
                _nvmlGetMem = GetProc<NvmlDeviceGetMemoryInfoFn>(_nvmlLib, "nvmlDeviceGetMemoryInfo");

                if (initFn != null && getHandle != null && initFn() == 0)
                {
                    if (getHandle(0, out _nvmlDevice) == 0 && _nvmlDevice != IntPtr.Zero)
                    {
                        _nvmlReady = true;
                    }
                }
            }
            catch
            {
                _nvmlReady = false;
            }
        }

        private static IntPtr AdlAllocMemory(int size)
        {
            return Marshal.AllocHGlobal(size > 0 ? size : 1);
        }

        private void InitAdl()
        {
            try
            {
                string[] names = new string[]
                {
                    Path.Combine(Environment.SystemDirectory, "atiadlxx.dll"),
                    "atiadlxx.dll",
                    "atiadlxy.dll"
                };
                for (int i = 0; i < names.Length; i++)
                {
                    _adlLib = LoadLibraryW(names[i]);
                    if (_adlLib != IntPtr.Zero) break;
                }
                if (_adlLib == IntPtr.Zero) return;

                Adl2CreateFn createFn = GetProc<Adl2CreateFn>(_adlLib, "ADL2_Main_Control_Create");
                _adlDestroy = GetProc<Adl2DestroyFn>(_adlLib, "ADL2_Main_Control_Destroy");
                Adl2NumAdaptersFn numFn = GetProc<Adl2NumAdaptersFn>(_adlLib, "ADL2_Adapter_NumberOfAdapters_Get");
                Adl2AdapterInfoFn infoFn = GetProc<Adl2AdapterInfoFn>(_adlLib, "ADL2_Adapter_AdapterInfo_Get");
                _adlPmLogGet = GetProc<Adl2PmLogGetFn>(_adlLib, "ADL2_New_QueryPMLogData_Get");
                _adlOdnTempGet = GetProc<Adl2OdnTempGetFn>(_adlLib, "ADL2_OverdriveN_Temperature_Get");
                _adlOd5TempGet = GetProc<Adl2Od5TempGetFn>(_adlLib, "ADL2_Overdrive5_Temperature_Get");
                _adlMemInfoGet = GetProc<Adl2MemInfoGetFn>(_adlLib, "ADL2_Adapter_MemoryInfo_Get");
                _adlVramUsageGet = GetProc<Adl2DedicatedVramUsageFn>(_adlLib, "ADL2_Adapter_DedicatedVRAMUsage_Get");

                if (createFn == null || numFn == null || infoFn == null) return;

                // Keep delegate referenced in an instance field for the lifetime of _adlCtx
                _adlAllocCb = new AdlAllocFn(AdlAllocMemory);
                if (createFn(_adlAllocCb, 1, out _adlCtx) != 0 || _adlCtx == IntPtr.Zero) return;

                int count;
                if (numFn(_adlCtx, out count) != 0 || count <= 0 || count > 64) return;

                int structSize = Marshal.SizeOf(typeof(AdlAdapterInfo));
                int totalBytes = structSize * count;
                IntPtr buf = Marshal.AllocHGlobal(totalBytes);
                try
                {
                    if (infoFn(_adlCtx, buf, totalBytes) == 0)
                    {
                        HashSet<int> seenBus = new HashSet<int>();
                        for (int i = 0; i < count; i++)
                        {
                            AdlAdapterInfo ai = (AdlAdapterInfo)Marshal.PtrToStructure(
                                new IntPtr(buf.ToInt64() + (long)i * structSize), typeof(AdlAdapterInfo));
                            if (ai.VendorID != 0 && ai.VendorID != 0x1002 && ai.VendorID != 1002) continue;
                            if (!seenBus.Add(ai.BusNumber)) continue;

                            _adlAdapters.Add(ai.AdapterIndex);
                            if (_adlMemInfoGet != null)
                            {
                                AdlMemoryInfo mi;
                                if (_adlMemInfoGet(_adlCtx, ai.AdapterIndex, out mi) == 0 && mi.MemorySize > 0)
                                {
                                    _adlVramTotalMb[ai.AdapterIndex] = mi.MemorySize / (1024f * 1024f);
                                }
                            }
                        }
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(buf);
                }

                if (_adlAdapters.Count > 0)
                {
                    _adlReady = true;
                }
            }
            catch
            {
                _adlReady = false;
            }
        }

        private void InitCpuFreqPdh()
        {
            try
            {
                object mhzObj = Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "~MHz", null);
                if (mhzObj != null)
                {
                    int m = Convert.ToInt32(mhzObj);
                    if (m > 500 && m < 10000) _cpuBaseMhz = m;
                }
                if (PdhOpenQueryW(null, IntPtr.Zero, out _cpuFreqQuery) == 0 && _cpuFreqQuery != IntPtr.Zero)
                {
                    if (PdhAddEnglishCounterW(_cpuFreqQuery, @"\Processor Information(_Total)\% Processor Performance", IntPtr.Zero, out _cpuFreqCounter) == 0)
                    {
                        PdhCollectQueryData(_cpuFreqQuery);
                    }
                    else
                    {
                        PdhCloseQuery(_cpuFreqQuery);
                        _cpuFreqQuery = IntPtr.Zero;
                    }
                }
            }
            catch { }
        }

        private static List<string> ExpandPdhPaths(string wildcardPath)
        {
            List<string> paths = new List<string>();
            try
            {
                uint len = 0;
                PdhExpandWildCardPathW(null, wildcardPath, IntPtr.Zero, ref len, 0);
                if (len == 0 || len > 65536) return paths;
                IntPtr buf = Marshal.AllocHGlobal((int)(len * 2));
                try
                {
                    if (PdhExpandWildCardPathW(null, wildcardPath, buf, ref len, 0) == 0)
                    {
                        string raw = Marshal.PtrToStringUni(buf, (int)len);
                        string[] parts = raw.Split(new char[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);
                        for (int i = 0; i < parts.Length; i++) paths.Add(parts[i]);
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(buf);
                }
            }
            catch { }
            return paths;
        }

        private void InitAcpiThermalPdh()
        {
            try
            {
                List<string> hiPaths = ExpandPdhPaths(@"\Thermal Zone Information(*)\High Precision Temperature");
                List<string> stdPaths = ExpandPdhPaths(@"\Thermal Zone Information(*)\Temperature");
                if (hiPaths.Count == 0 && stdPaths.Count == 0) return;

                if (PdhOpenQueryW(null, IntPtr.Zero, out _thermalQuery) != 0 || _thermalQuery == IntPtr.Zero) return;

                for (int i = 0; i < hiPaths.Count; i++)
                {
                    IntPtr c;
                    if (PdhAddEnglishCounterW(_thermalQuery, hiPaths[i], IntPtr.Zero, out c) == 0)
                        _thermalHiCounters.Add(c);
                }
                for (int i = 0; i < stdPaths.Count; i++)
                {
                    IntPtr c;
                    if (PdhAddEnglishCounterW(_thermalQuery, stdPaths[i], IntPtr.Zero, out c) == 0)
                        _thermalStdCounters.Add(c);
                }
                if (_thermalHiCounters.Count == 0 && _thermalStdCounters.Count == 0)
                {
                    PdhCloseQuery(_thermalQuery);
                    _thermalQuery = IntPtr.Zero;
                }
                else
                {
                    PdhCollectQueryData(_thermalQuery);
                }
            }
            catch { }
        }

        private void InitGpuVramPdh()
        {
            try
            {
                List<string> paths = ExpandPdhPaths(@"\GPU Adapter Memory(*)\Dedicated Usage");
                if (paths.Count == 0) return;
                if (PdhOpenQueryW(null, IntPtr.Zero, out _vramQuery) != 0 || _vramQuery == IntPtr.Zero) return;

                for (int i = 0; i < paths.Count; i++)
                {
                    IntPtr c;
                    if (PdhAddEnglishCounterW(_vramQuery, paths[i], IntPtr.Zero, out c) == 0)
                        _vramCounters.Add(c);
                }
                if (_vramCounters.Count == 0)
                {
                    PdhCloseQuery(_vramQuery);
                    _vramQuery = IntPtr.Zero;
                }
                else
                {
                    PdhCollectQueryData(_vramQuery);
                }
            }
            catch { }
        }

        public HardwareSensorData Sample()
        {
            HardwareSensorData d = new HardwareSensorData();

            // 1. Primary: Native PC hardware driver & OS resources first (zero admin, zero third-party apps):
            //    NVIDIA NVML, AMD ADL2 (Radeon GPU + Ryzen APU), live Windows ACPI Thermal Zones, PDH VRAM/Clock
            bool hasNvml = ReadNvml(d);
            bool hasAdl = ReadAdl(d);
            bool hasAcpi = false;
            if (d.CpuTempC <= 0f)
            {
                hasAcpi = ReadAcpiThermalPdh(d);
                if (!hasAcpi) hasAcpi = ReadAcpiThermalWmi(d);
            }
            if (d.GpuVramUsedMb < 0f)
            {
                ReadGpuVramPdh(d);
            }

            // 2. Optional add-on enrichment ONLY for fields still missing (e.g. desktop boards where
            //    BIOS ACPI is a static placeholder and Windows has no user-mode CPU MSR temp API)
            bool hasMahm = false;
            bool hasHwinfo = false;
            bool hasCoreTemp = false;
            bool hasAida = false;
            bool hasLhm = false;

            if (NeedMoreHardwareData(d)) hasMahm = ReadMahmFillMissing(d);
            if (NeedMoreHardwareData(d)) hasHwinfo = ReadHwInfoFillMissing(d);
            if (d.CpuTempC <= 0f) hasCoreTemp = ReadCoreTempFillMissing(d);
            if (d.CpuTempC <= 0f || d.GpuTempC <= 0f) hasAida = ReadAida64FillMissing(d);
            if (d.CpuTempC <= 0f || d.CpuPowerW < 0f) hasLhm = ReadLibreHwMonWmiFillMissing(d);

            if (d.CpuClockMhz <= 0f)
            {
                d.CpuClockMhz = ReadFallbackCpuClockMhz();
            }

            _diskTick++;
            if (_diskTick >= 15)
            {
                _diskTick = 0;
                ReadPrimaryDrives(out _cachedDiskC, out _cachedDisk2Label, out _cachedDisk2);
            }
            d.DiskCFreeGb = _cachedDiskC;
            d.Disk2Label = _cachedDisk2Label;
            d.Disk2FreeGb = _cachedDisk2;

            List<string> src = new List<string>();
            if (hasAdl) src.Add("ADL");
            if (hasNvml) src.Add("NVML");
            if (hasAcpi) src.Add("ACPI");
            if (hasMahm) src.Add("MAHM");
            if (hasHwinfo) src.Add("HWiNFO");
            if (hasCoreTemp) src.Add("CoreTemp");
            if (hasAida) src.Add("AIDA64");
            if (hasLhm) src.Add("LHM");
            d.Source = src.Count > 0 ? string.Join("+", src.ToArray()) : "OS";

            return d;
        }

        private static bool NeedMoreHardwareData(HardwareSensorData d)
        {
            return d.CpuTempC <= 0f || d.GpuTempC <= 0f || d.CpuPowerW < 0f || d.GpuPowerW < 0f;
        }

        private bool ReadAdl(HardwareSensorData d)
        {
            if (!_adlReady || _adlCtx == IntPtr.Zero || _adlAdapters.Count == 0) return false;
            bool ok = false;
            try
            {
                for (int i = 0; i < _adlAdapters.Count; i++)
                {
                    int idx = _adlAdapters[i];
                    if (_adlPmLogGet != null)
                    {
                        AdlPmLogDataOutput pm;
                        if (_adlPmLogGet(_adlCtx, idx, out pm) == 0 && pm.Sensors != null && pm.Sensors.Length > ADL_PMLOG_BOARD_POWER)
                        {
                            // CPU sensors (present on AMD Ryzen APUs)
                            if (d.CpuTempC <= 0f && IsValidTemp(pm.Sensors[ADL_PMLOG_TEMPERATURE_CPU]))
                            {
                                d.CpuTempC = pm.Sensors[ADL_PMLOG_TEMPERATURE_CPU].Value;
                                ok = true;
                            }
                            if (d.CpuPowerW < 0f && pm.Sensors[ADL_PMLOG_CPU_POWER].Supported != 0 && pm.Sensors[ADL_PMLOG_CPU_POWER].Value >= 0)
                            {
                                d.CpuPowerW = pm.Sensors[ADL_PMLOG_CPU_POWER].Value;
                                ok = true;
                            }
                            if (d.CpuClockMhz <= 0f && pm.Sensors[ADL_PMLOG_CLK_CPUCLK].Supported != 0 && pm.Sensors[ADL_PMLOG_CLK_CPUCLK].Value > 200)
                            {
                                d.CpuClockMhz = pm.Sensors[ADL_PMLOG_CLK_CPUCLK].Value;
                                ok = true;
                            }

                            // GPU temperature: Edge -> GFX -> Hotspot
                            if (d.GpuTempC <= 0f)
                            {
                                if (IsValidTemp(pm.Sensors[ADL_PMLOG_TEMPERATURE_EDGE]))
                                {
                                    d.GpuTempC = pm.Sensors[ADL_PMLOG_TEMPERATURE_EDGE].Value;
                                    ok = true;
                                }
                                else if (IsValidTemp(pm.Sensors[ADL_PMLOG_TEMPERATURE_GFX]))
                                {
                                    d.GpuTempC = pm.Sensors[ADL_PMLOG_TEMPERATURE_GFX].Value;
                                    ok = true;
                                }
                                else if (IsValidTemp(pm.Sensors[ADL_PMLOG_TEMPERATURE_HOTSPOT]))
                                {
                                    d.GpuTempC = pm.Sensors[ADL_PMLOG_TEMPERATURE_HOTSPOT].Value;
                                    ok = true;
                                }
                            }

                            // GPU power: GFX -> Board -> ASIC
                            if (d.GpuPowerW < 0f)
                            {
                                if (pm.Sensors[ADL_PMLOG_GFX_POWER].Supported != 0 && pm.Sensors[ADL_PMLOG_GFX_POWER].Value >= 0)
                                {
                                    d.GpuPowerW = pm.Sensors[ADL_PMLOG_GFX_POWER].Value;
                                    ok = true;
                                }
                                else if (pm.Sensors[ADL_PMLOG_BOARD_POWER].Supported != 0 && pm.Sensors[ADL_PMLOG_BOARD_POWER].Value >= 0)
                                {
                                    d.GpuPowerW = pm.Sensors[ADL_PMLOG_BOARD_POWER].Value;
                                    ok = true;
                                }
                                else if (pm.Sensors[ADL_PMLOG_ASIC_POWER].Supported != 0 && pm.Sensors[ADL_PMLOG_ASIC_POWER].Value >= 0)
                                {
                                    d.GpuPowerW = pm.Sensors[ADL_PMLOG_ASIC_POWER].Value;
                                    ok = true;
                                }
                            }

                            if (d.GpuCoreClockMhz <= 0f && pm.Sensors[ADL_PMLOG_CLK_GFXCLK].Supported != 0 && pm.Sensors[ADL_PMLOG_CLK_GFXCLK].Value > 0)
                            {
                                d.GpuCoreClockMhz = pm.Sensors[ADL_PMLOG_CLK_GFXCLK].Value;
                                ok = true;
                            }
                            if (d.GpuMemClockMhz <= 0f && pm.Sensors[ADL_PMLOG_CLK_MEMCLK].Supported != 0 && pm.Sensors[ADL_PMLOG_CLK_MEMCLK].Value > 0)
                            {
                                d.GpuMemClockMhz = pm.Sensors[ADL_PMLOG_CLK_MEMCLK].Value;
                                ok = true;
                            }
                            if (d.GpuFanPct < 0 && pm.Sensors[ADL_PMLOG_FAN_PERCENTAGE].Supported != 0 && pm.Sensors[ADL_PMLOG_FAN_PERCENTAGE].Value >= 0)
                            {
                                d.GpuFanPct = pm.Sensors[ADL_PMLOG_FAN_PERCENTAGE].Value;
                                ok = true;
                            }
                            if (d.GpuFanRpm < 0 && pm.Sensors[ADL_PMLOG_FAN_RPM].Supported != 0 && pm.Sensors[ADL_PMLOG_FAN_RPM].Value >= 0)
                            {
                                d.GpuFanRpm = pm.Sensors[ADL_PMLOG_FAN_RPM].Value;
                                ok = true;
                            }
                        }
                    }

                    // Fallback for older AMD GPUs without PMLog
                    if (d.GpuTempC <= 0f && _adlOdnTempGet != null)
                    {
                        int t;
                        if (_adlOdnTempGet(_adlCtx, idx, 1, out t) == 0 && t > 1000 && t < 135000)
                        {
                            d.GpuTempC = t / 1000f;
                            ok = true;
                        }
                    }
                    if (d.GpuTempC <= 0f && _adlOd5TempGet != null)
                    {
                        AdlTemperature td = new AdlTemperature { Size = Marshal.SizeOf(typeof(AdlTemperature)) };
                        if (_adlOd5TempGet(_adlCtx, idx, 0, ref td) == 0 && td.Temperature > 1000 && td.Temperature < 135000)
                        {
                            d.GpuTempC = td.Temperature / 1000f;
                            ok = true;
                        }
                    }

                    // Dedicated VRAM total & live usage
                    if (d.GpuVramTotalMb <= 0f && _adlVramTotalMb.ContainsKey(idx))
                    {
                        d.GpuVramTotalMb = _adlVramTotalMb[idx];
                        ok = true;
                    }
                    if (d.GpuVramUsedMb < 0f && _adlVramUsageGet != null)
                    {
                        int usedMb;
                        if (_adlVramUsageGet(_adlCtx, idx, out usedMb) == 0 && usedMb >= 0)
                        {
                            d.GpuVramUsedMb = usedMb;
                            ok = true;
                        }
                    }
                }
            }
            catch { }
            return ok;
        }

        private static bool IsValidTemp(AdlSingleSensorData sensor)
        {
            return sensor.Supported != 0 && sensor.Value >= 10 && sensor.Value <= 135;
        }

        private bool ReadAcpiThermalPdh(HardwareSensorData d)
        {
            if (_thermalQuery == IntPtr.Zero) return false;
            try
            {
                if (PdhCollectQueryData(_thermalQuery) != 0) return false;
                float bestTemp = -1f;

                for (int i = 0; i < _thermalHiCounters.Count; i++)
                {
                    uint type;
                    PDH_FMT_COUNTERVALUE v;
                    if (PdhGetFormattedCounterValue(_thermalHiCounters[i], PDH_FMT_DOUBLE, out type, out v) == 0 && v.CStatus == 0)
                    {
                        // Standard Windows High Precision Temperature is in tenths of Kelvin (e.g., 3200 = 46.85 C)
                        double c = v.DoubleValue / 10.0 - 273.15;
                        if (c >= 15.0 && c <= 125.0 && AcceptLiveAcpiTemp((float)c) && (float)c > bestTemp)
                        {
                            bestTemp = (float)c;
                        }
                    }
                }

                if (bestTemp <= 0f)
                {
                    for (int i = 0; i < _thermalStdCounters.Count; i++)
                    {
                        uint type;
                        PDH_FMT_COUNTERVALUE v;
                        if (PdhGetFormattedCounterValue(_thermalStdCounters[i], PDH_FMT_DOUBLE, out type, out v) == 0 && v.CStatus == 0)
                        {
                            // Standard Windows Thermal Zone Temperature is in Kelvin (e.g., 320 = 46.85 C)
                            double c = v.DoubleValue - 273.15;
                            if (c >= 15.0 && c <= 125.0 && AcceptLiveAcpiTemp((float)c) && (float)c > bestTemp)
                            {
                                bestTemp = (float)c;
                            }
                        }
                    }
                }

                if (bestTemp > 0f)
                {
                    d.CpuTempC = bestTemp;
                    return true;
                }
            }
            catch { }
            return false;
        }

        private bool AcceptLiveAcpiTemp(float c)
        {
            if (_acpiFirstVal < 0f)
            {
                _acpiFirstVal = c;
            }
            else if (Math.Abs(c - _acpiFirstVal) >= 0.25f)
            {
                _acpiSawChange = true;
            }

            // Filter known hardcoded Intel/AMI desktop BIOS ACPI DSDT placeholder constants
            // (3010 dK = 27.85 C, 3030 dK = 29.85 C, 2990 dK = 25.85 C, 2900 dK = 16.85 C)
            // unless the thermal zone has actually demonstrated live temperature changes.
            if (!_acpiSawChange)
            {
                if (Math.Abs(c - 27.85f) < 0.08f || Math.Abs(c - 29.85f) < 0.08f ||
                    Math.Abs(c - 25.85f) < 0.08f || Math.Abs(c - 16.85f) < 0.08f)
                {
                    return false;
                }
            }
            return true;
        }

        private bool ReadAcpiThermalWmi(HardwareSensorData d)
        {
            if (!_wmiAcpiSupported) return false;
            if ((DateTime.UtcNow - _lastWmiAcpiProbeUtc).TotalSeconds < 2.0) return false;
            _lastWmiAcpiProbeUtc = DateTime.UtcNow;
            try
            {
                float bestTemp = -1f;
                using (ManagementObjectSearcher s = new ManagementObjectSearcher(@"root\wmi", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature"))
                using (ManagementObjectCollection col = s.Get())
                {
                    foreach (ManagementObject obj in col)
                    {
                        object v = obj["CurrentTemperature"];
                        if (v == null) continue;
                        double c = Convert.ToDouble(v) / 10.0 - 273.15;
                        if (c >= 15.0 && c <= 125.0 && (float)c > bestTemp)
                        {
                            bestTemp = (float)c;
                        }
                    }
                }
                if (bestTemp > 0f && AcceptLiveAcpiTemp(bestTemp))
                {
                    d.CpuTempC = bestTemp;
                    return true;
                }
            }
            catch
            {
                _wmiAcpiSupported = false;
            }
            return false;
        }

        private static bool ReadHwInfoFillMissing(HardwareSensorData d)
        {
            IntPtr h = OpenFileMappingW(FILE_MAP_READ, false, @"Global\HWiNFO_SENS_SM2");
            if (h == IntPtr.Zero) h = OpenFileMappingW(FILE_MAP_READ, false, "HWiNFO_SENS_SM2");
            if (h == IntPtr.Zero) return false;
            IntPtr p = IntPtr.Zero;
            try
            {
                p = MapViewOfFile(h, FILE_MAP_READ, 0, 0, UIntPtr.Zero);
                if (p == IntPtr.Zero) return false;

                uint sig = (uint)Marshal.ReadInt32(p, 0);
                if (sig != HWINFO_SIGNATURE) return false;

                uint readOff = (uint)Marshal.ReadInt32(p, 0x20);
                uint readElemSize = (uint)Marshal.ReadInt32(p, 0x24);
                uint readCount = (uint)Marshal.ReadInt32(p, 0x28);
                if (readOff < 40 || readElemSize < 316 || readCount == 0 || readCount > 4096) return false;

                byte[] lblBuf = new byte[128];
                byte[] dblBuf = new byte[8];
                float fallbackCpuTemp = -1f;
                bool filledAny = false;

                for (uint i = 0; i < readCount; i++)
                {
                    IntPtr ep = new IntPtr(p.ToInt64() + readOff + (long)i * readElemSize);
                    int rType = Marshal.ReadInt32(ep, 0); // 1=Temp, 5=Power, 6=Clock
                    if (rType != 1 && rType != 5 && rType != 6) continue;

                    Marshal.Copy(new IntPtr(ep.ToInt64() + 0x0C), lblBuf, 0, 128);
                    int nLen = 0;
                    while (nLen < 128 && lblBuf[nLen] != 0) nLen++;
                    if (nLen == 0) continue;
                    string label = Encoding.Default.GetString(lblBuf, 0, nLen);

                    Marshal.Copy(new IntPtr(ep.ToInt64() + 0x11C), dblBuf, 0, 8);
                    double val = BitConverter.ToDouble(dblBuf, 0);
                    if (double.IsNaN(val) || double.IsInfinity(val)) continue;

                    if (rType == 1 && val >= 10.0 && val <= 135.0)
                    {
                        if (d.CpuTempC <= 0f)
                        {
                            if (label.IndexOf("CPU Package", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                label.IndexOf("Tctl/Tdie", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                label.IndexOf("CPU (Tctl", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                label.IndexOf("Core Max", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                d.CpuTempC = (float)val;
                                filledAny = true;
                            }
                            else if ((label.IndexOf("CPU", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      label.IndexOf("Core #", StringComparison.OrdinalIgnoreCase) >= 0) &&
                                     label.IndexOf("Distance", StringComparison.OrdinalIgnoreCase) < 0 &&
                                     (float)val > fallbackCpuTemp)
                            {
                                fallbackCpuTemp = (float)val;
                            }
                        }
                        if (d.GpuTempC <= 0f && string.Equals(label, "GPU Temperature", StringComparison.OrdinalIgnoreCase))
                        {
                            d.GpuTempC = (float)val;
                            filledAny = true;
                        }
                    }
                    else if (rType == 5 && val >= 0.0 && val <= 1000.0)
                    {
                        if (d.CpuPowerW < 0f && label.IndexOf("CPU Package Power", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            d.CpuPowerW = (float)val;
                            filledAny = true;
                        }
                        else if (d.GpuPowerW < 0f && label.IndexOf("GPU Power", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            d.GpuPowerW = (float)val;
                            filledAny = true;
                        }
                    }
                    else if (rType == 6 && val >= 200.0 && val <= 10000.0)
                    {
                        if (d.CpuClockMhz <= 0f &&
                            (label.IndexOf("Core 0 Clock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                             label.IndexOf("P-core 0 Clock", StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            d.CpuClockMhz = (float)val;
                            filledAny = true;
                        }
                    }
                }

                if (d.CpuTempC <= 0f && fallbackCpuTemp > 0f)
                {
                    d.CpuTempC = fallbackCpuTemp;
                    filledAny = true;
                }
                return filledAny;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (p != IntPtr.Zero) UnmapViewOfFile(p);
                if (h != IntPtr.Zero) CloseHandle(h);
            }
        }

        private static bool ReadCoreTempFillMissing(HardwareSensorData d)
        {
            IntPtr h = OpenFileMappingW(FILE_MAP_READ, false, "CoreTempMappingObjectEx");
            if (h == IntPtr.Zero) h = OpenFileMappingW(FILE_MAP_READ, false, "CoreTempMappingObject");
            if (h == IntPtr.Zero) return false;
            IntPtr p = IntPtr.Zero;
            try
            {
                p = MapViewOfFile(h, FILE_MAP_READ, 0, 0, UIntPtr.Zero);
                if (p == IntPtr.Zero) return false;

                uint tjMax0 = (uint)Marshal.ReadInt32(p, 1024);
                uint coreCnt = (uint)Marshal.ReadInt32(p, 1536);
                if (coreCnt == 0 || coreCnt > 256) return false;

                byte isFahr = Marshal.ReadByte(p, 2684);
                byte isDelta = Marshal.ReadByte(p, 2685);
                byte[] fBuf = new byte[4];

                float maxTemp = -1f;
                for (uint i = 0; i < coreCnt; i++)
                {
                    Marshal.Copy(new IntPtr(p.ToInt64() + 1544 + (long)i * 4), fBuf, 0, 4);
                    float t = BitConverter.ToSingle(fBuf, 0);
                    if (float.IsNaN(t) || float.IsInfinity(t)) continue;
                    if (isDelta != 0 && tjMax0 >= 60 && tjMax0 <= 125) t = tjMax0 - t;
                    if (isFahr != 0) t = (t - 32f) * 5f / 9f;
                    if (t >= 10f && t <= 135f && t > maxTemp) maxTemp = t;
                }

                if (maxTemp > 0f)
                {
                    d.CpuTempC = maxTemp;
                    if (d.CpuClockMhz <= 0f)
                    {
                        Marshal.Copy(new IntPtr(p.ToInt64() + 2572), fBuf, 0, 4);
                        float spd = BitConverter.ToSingle(fBuf, 0);
                        if (spd > 200f && spd < 10000f) d.CpuClockMhz = spd;
                    }
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (p != IntPtr.Zero) UnmapViewOfFile(p);
                if (h != IntPtr.Zero) CloseHandle(h);
            }
        }

        private static bool ReadAida64FillMissing(HardwareSensorData d)
        {
            IntPtr h = OpenFileMappingW(FILE_MAP_READ, false, "AIDA64_SensorValues");
            if (h == IntPtr.Zero) return false;
            IntPtr p = IntPtr.Zero;
            try
            {
                p = MapViewOfFile(h, FILE_MAP_READ, 0, 0, UIntPtr.Zero);
                if (p == IntPtr.Zero) return false;
                string xml = Marshal.PtrToStringAnsi(p);
                if (string.IsNullOrEmpty(xml)) return false;

                bool filled = false;
                if (d.CpuTempC <= 0f)
                {
                    float t = ExtractAidaSensor(xml, "TCPUPKG");
                    if (t <= 0f) t = ExtractAidaSensor(xml, "TCPU");
                    if (t <= 0f) t = ExtractAidaSensor(xml, "TCPU1");
                    if (t >= 10f && t <= 135f) { d.CpuTempC = t; filled = true; }
                }
                if (d.GpuTempC <= 0f)
                {
                    float t = ExtractAidaSensor(xml, "TGPU1DIO");
                    if (t <= 0f) t = ExtractAidaSensor(xml, "TGPU1");
                    if (t >= 10f && t <= 135f) { d.GpuTempC = t; filled = true; }
                }
                return filled;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (p != IntPtr.Zero) UnmapViewOfFile(p);
                if (h != IntPtr.Zero) CloseHandle(h);
            }
        }

        private static float ExtractAidaSensor(string xml, string id)
        {
            string marker = "<id>" + id + "</id>";
            int idx = xml.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return -1f;
            int vStart = xml.IndexOf("<value>", idx, StringComparison.OrdinalIgnoreCase);
            if (vStart < 0 || vStart - idx > 220) return -1f;
            vStart += 7;
            int vEnd = xml.IndexOf("</value>", vStart, StringComparison.OrdinalIgnoreCase);
            if (vEnd <= vStart) return -1f;
            string raw = xml.Substring(vStart, vEnd - vStart).Trim().Replace(',', '.');
            float val;
            return float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out val) ? val : -1f;
        }

        private bool ReadLibreHwMonWmiFillMissing(HardwareSensorData d)
        {
            if (_lhmNamespace == null)
            {
                if ((DateTime.UtcNow - _lastLhmProbeUtc).TotalSeconds < 30.0) return false;
                _lastLhmProbeUtc = DateTime.UtcNow;
                string[] candidates = new string[] { @"root\LibreHardwareMonitor", @"root\OpenHardwareMonitor" };
                for (int i = 0; i < candidates.Length; i++)
                {
                    try
                    {
                        using (ManagementObjectSearcher probe = new ManagementObjectSearcher(candidates[i], "SELECT Name FROM Sensor WHERE SensorType='Temperature'"))
                        using (ManagementObjectCollection col = probe.Get())
                        {
                            if (col.Count > 0)
                            {
                                _lhmNamespace = candidates[i];
                                break;
                            }
                        }
                    }
                    catch { }
                }
                if (_lhmNamespace == null) return false;
            }

            try
            {
                bool filled = false;
                float fallbackCpuTemp = -1f;
                using (ManagementObjectSearcher s = new ManagementObjectSearcher(_lhmNamespace, "SELECT Name, SensorType, Value, Parent FROM Sensor WHERE SensorType='Temperature' OR SensorType='Power'"))
                using (ManagementObjectCollection col = s.Get())
                {
                    foreach (ManagementObject obj in col)
                    {
                        string name = obj["Name"] != null ? obj["Name"].ToString() : "";
                        string stype = obj["SensorType"] != null ? obj["SensorType"].ToString() : "";
                        string parent = obj["Parent"] != null ? obj["Parent"].ToString() : "";
                        object valObj = obj["Value"];
                        if (valObj == null) continue;
                        float val = Convert.ToSingle(valObj);
                        if (float.IsNaN(val) || float.IsInfinity(val)) continue;

                        bool isCpu = parent.IndexOf("cpu", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     name.IndexOf("CPU", StringComparison.OrdinalIgnoreCase) >= 0;

                        if (stype == "Temperature" && val >= 10f && val <= 135f && isCpu && d.CpuTempC <= 0f)
                        {
                            if (name.IndexOf("Package", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                name.IndexOf("Tctl", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                name.IndexOf("Core Max", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                name.IndexOf("Core Average", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                d.CpuTempC = val;
                                filled = true;
                            }
                            else if (val > fallbackCpuTemp)
                            {
                                fallbackCpuTemp = val;
                            }
                        }
                        else if (stype == "Power" && val >= 0f && val <= 1000f && isCpu && d.CpuPowerW < 0f)
                        {
                            if (name.IndexOf("Package", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                d.CpuPowerW = val;
                                filled = true;
                            }
                        }
                    }
                }
                if (d.CpuTempC <= 0f && fallbackCpuTemp > 0f)
                {
                    d.CpuTempC = fallbackCpuTemp;
                    filled = true;
                }
                return filled;
            }
            catch
            {
                _lhmNamespace = null;
                return false;
            }
        }

        private void ReadGpuVramPdh(HardwareSensorData d)
        {
            if (_vramQuery == IntPtr.Zero || _vramCounters.Count == 0) return;
            try
            {
                if (PdhCollectQueryData(_vramQuery) != 0) return;
                double maxBytes = 0;
                for (int i = 0; i < _vramCounters.Count; i++)
                {
                    uint type;
                    PDH_FMT_COUNTERVALUE v;
                    if (PdhGetFormattedCounterValue(_vramCounters[i], PDH_FMT_DOUBLE, out type, out v) == 0 && v.CStatus == 0)
                    {
                        if (v.DoubleValue > maxBytes) maxBytes = v.DoubleValue;
                    }
                }
                if (maxBytes > 0)
                {
                    d.GpuVramUsedMb = (float)(maxBytes / (1024.0 * 1024.0));
                }
            }
            catch { }
        }

        private static bool ReadMahmFillMissing(HardwareSensorData d)
        {
            IntPtr h = IntPtr.Zero;
            IntPtr p = IntPtr.Zero;
            try
            {
                h = OpenFileMappingW(FILE_MAP_READ, false, "MAHMSharedMemory");
                if (h == IntPtr.Zero) return false;
                p = MapViewOfFile(h, FILE_MAP_READ, 0, 0, UIntPtr.Zero);
                if (p == IntPtr.Zero) return false;

                uint sig = (uint)Marshal.ReadInt32(p, 0);
                if (sig != MAHM_SIGNATURE) return false;

                uint hdrSize = (uint)Marshal.ReadInt32(p, 8);
                uint numEntries = (uint)Marshal.ReadInt32(p, 12);
                uint entrySize = (uint)Marshal.ReadInt32(p, 16);
                if (hdrSize < 20 || entrySize < 1304 || numEntries == 0 || numEntries > 512) return false;

                float maxCoreTemp = -1f;
                byte[] nameBuf = new byte[260];
                byte[] floatBuf = new byte[4];
                bool filledAny = false;

                for (uint i = 0; i < numEntries; i++)
                {
                    IntPtr ep = new IntPtr(p.ToInt64() + hdrSize + i * entrySize);
                    Marshal.Copy(ep, nameBuf, 0, 260);
                    int nLen = 0;
                    while (nLen < 260 && nameBuf[nLen] != 0) nLen++;
                    if (nLen == 0) continue;
                    string srcName = Encoding.Default.GetString(nameBuf, 0, nLen);

                    Marshal.Copy(new IntPtr(ep.ToInt64() + 1300), floatBuf, 0, 4);
                    float val = BitConverter.ToSingle(floatBuf, 0);
                    if (float.IsNaN(val) || float.IsInfinity(val) || val < -50f || val > 1000000f) continue;

                    if (d.CpuTempC <= 0f && string.Equals(srcName, "CPU temperature", StringComparison.OrdinalIgnoreCase))
                    {
                        d.CpuTempC = val; filledAny = true;
                    }
                    else if (srcName.StartsWith("CPU", StringComparison.OrdinalIgnoreCase) &&
                             srcName.EndsWith("temperature", StringComparison.OrdinalIgnoreCase))
                    {
                        if (val > maxCoreTemp && val < 140f) maxCoreTemp = val;
                    }
                    else if (d.CpuPowerW < 0f && string.Equals(srcName, "CPU power", StringComparison.OrdinalIgnoreCase))
                    {
                        d.CpuPowerW = val; filledAny = true;
                    }
                    else if (d.CpuClockMhz <= 0f && string.Equals(srcName, "CPU clock", StringComparison.OrdinalIgnoreCase))
                    {
                        d.CpuClockMhz = val; filledAny = true;
                    }
                    else if (d.GpuTempC <= 0f && string.Equals(srcName, "GPU temperature", StringComparison.OrdinalIgnoreCase))
                    {
                        d.GpuTempC = val; filledAny = true;
                    }
                    else if (d.GpuPowerW < 0f && (string.Equals(srcName, "Power", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(srcName, "GPU power", StringComparison.OrdinalIgnoreCase)))
                    {
                        d.GpuPowerW = val; filledAny = true;
                    }
                    else if (d.GpuCoreClockMhz <= 0f && string.Equals(srcName, "Core clock", StringComparison.OrdinalIgnoreCase))
                    {
                        d.GpuCoreClockMhz = val; filledAny = true;
                    }
                    else if (d.GpuMemClockMhz <= 0f && string.Equals(srcName, "Memory clock", StringComparison.OrdinalIgnoreCase))
                    {
                        d.GpuMemClockMhz = val; filledAny = true;
                    }
                    else if (d.GpuFanPct < 0 && string.Equals(srcName, "Fan speed", StringComparison.OrdinalIgnoreCase))
                    {
                        d.GpuFanPct = (int)Math.Round(val); filledAny = true;
                    }
                    else if (d.GpuFanRpm < 0 && string.Equals(srcName, "Fan tachometer", StringComparison.OrdinalIgnoreCase))
                    {
                        d.GpuFanRpm = (int)Math.Round(val); filledAny = true;
                    }
                    else if (d.GpuVramUsedMb < 0f && string.Equals(srcName, "Memory usage", StringComparison.OrdinalIgnoreCase))
                    {
                        d.GpuVramUsedMb = val; filledAny = true;
                    }
                }

                if (d.CpuTempC <= 0f && maxCoreTemp > 0f)
                {
                    d.CpuTempC = maxCoreTemp;
                    filledAny = true;
                }
                return filledAny;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (p != IntPtr.Zero) UnmapViewOfFile(p);
                if (h != IntPtr.Zero) CloseHandle(h);
            }
        }

        private bool ReadNvml(HardwareSensorData d)
        {
            if (!_nvmlReady || _nvmlDevice == IntPtr.Zero) return false;
            bool ok = false;
            try
            {
                uint u;
                if (d.GpuTempC <= 0f && _nvmlGetTemp != null && _nvmlGetTemp(_nvmlDevice, 0, out u) == 0)
                {
                    d.GpuTempC = u;
                    ok = true;
                }
                if (d.GpuFanPct < 0 && _nvmlGetFan != null && _nvmlGetFan(_nvmlDevice, out u) == 0)
                {
                    d.GpuFanPct = (int)u;
                    ok = true;
                }
                if (d.GpuPowerW < 0f && _nvmlGetPower != null && _nvmlGetPower(_nvmlDevice, out u) == 0)
                {
                    d.GpuPowerW = u / 1000f;
                    ok = true;
                }
                if (d.GpuCoreClockMhz <= 0f && _nvmlGetClock != null && _nvmlGetClock(_nvmlDevice, 0, out u) == 0)
                {
                    d.GpuCoreClockMhz = u;
                    ok = true;
                }
                if (d.GpuMemClockMhz <= 0f && _nvmlGetClock != null && _nvmlGetClock(_nvmlDevice, 2, out u) == 0)
                {
                    d.GpuMemClockMhz = u;
                    ok = true;
                }
                if (_nvmlGetMem != null)
                {
                    NvmlMemory mem;
                    if (_nvmlGetMem(_nvmlDevice, out mem) == 0 && mem.Total > 0)
                    {
                        d.GpuVramTotalMb = mem.Total / (1024f * 1024f);
                        if (d.GpuVramUsedMb < 0f)
                        {
                            d.GpuVramUsedMb = mem.Used / (1024f * 1024f);
                        }
                        ok = true;
                    }
                }
            }
            catch { }
            return ok;
        }

        private float ReadFallbackCpuClockMhz()
        {
            if (_cpuFreqQuery == IntPtr.Zero || _cpuFreqCounter == IntPtr.Zero) return -1f;
            try
            {
                if (PdhCollectQueryData(_cpuFreqQuery) != 0) return -1f;
                uint type;
                PDH_FMT_COUNTERVALUE v;
                if (PdhGetFormattedCounterValue(_cpuFreqCounter, PDH_FMT_DOUBLE, out type, out v) == 0 && v.CStatus == 0 && v.DoubleValue > 5.0)
                {
                    return (float)(_cpuBaseMhz * (v.DoubleValue / 100.0));
                }
            }
            catch { }
            return -1f;
        }

        private static void ReadPrimaryDrives(out float cFree, out string d2Label, out float d2Free)
        {
            cFree = -1f;
            d2Label = "";
            d2Free = -1f;
            try
            {
                DriveInfo[] drives = DriveInfo.GetDrives();
                for (int i = 0; i < drives.Length; i++)
                {
                    DriveInfo di = drives[i];
                    if (di.DriveType != DriveType.Fixed) continue;
                    try
                    {
                        if (!di.IsReady) continue;
                        string letter = di.Name.Substring(0, 2).ToUpperInvariant();
                        float gb = (float)(di.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0));
                        if (letter == "C:")
                        {
                            cFree = gb;
                        }
                        else if (d2Free < 0f)
                        {
                            d2Label = letter;
                            d2Free = gb;
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        public void Dispose()
        {
            try
            {
                if (_nvmlReady && _nvmlShutdown != null) _nvmlShutdown();
            }
            catch { }
            _nvmlReady = false;
            _nvmlDevice = IntPtr.Zero;
            if (_nvmlLib != IntPtr.Zero)
            {
                try { FreeLibrary(_nvmlLib); } catch { }
                _nvmlLib = IntPtr.Zero;
            }

            try
            {
                if (_adlCtx != IntPtr.Zero && _adlDestroy != null) _adlDestroy(_adlCtx);
            }
            catch { }
            _adlReady = false;
            _adlCtx = IntPtr.Zero;
            if (_adlLib != IntPtr.Zero)
            {
                try { FreeLibrary(_adlLib); } catch { }
                _adlLib = IntPtr.Zero;
            }

            if (_cpuFreqQuery != IntPtr.Zero)
            {
                try { PdhCloseQuery(_cpuFreqQuery); } catch { }
                _cpuFreqQuery = IntPtr.Zero;
                _cpuFreqCounter = IntPtr.Zero;
            }
            if (_thermalQuery != IntPtr.Zero)
            {
                try { PdhCloseQuery(_thermalQuery); } catch { }
                _thermalQuery = IntPtr.Zero;
                _thermalHiCounters.Clear();
                _thermalStdCounters.Clear();
            }
            if (_vramQuery != IntPtr.Zero)
            {
                try { PdhCloseQuery(_vramQuery); } catch { }
                _vramQuery = IntPtr.Zero;
                _vramCounters.Clear();
            }
        }
    }
}
