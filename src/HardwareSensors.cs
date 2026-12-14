using System;
using System.IO;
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
        private const uint PDH_FMT_DOUBLE = 0x00000200;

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

        private IntPtr _cpuFreqQuery = IntPtr.Zero;
        private IntPtr _cpuFreqCounter = IntPtr.Zero;
        private float _cpuBaseMhz = 3500f;
        private int _diskTick = 999;
        private float _cachedDiskC = -1f;
        private string _cachedDisk2Label = "";
        private float _cachedDisk2 = -1f;

        public HardwareSensors()
        {
            InitNvml();
            InitCpuFreqPdh();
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

                NvmlInitFn initFn = GetFn<NvmlInitFn>("nvmlInit_v2") ?? GetFn<NvmlInitFn>("nvmlInit");
                _nvmlShutdown = GetFn<NvmlShutdownFn>("nvmlShutdown");
                NvmlDeviceGetHandleByIndexFn getHandle = GetFn<NvmlDeviceGetHandleByIndexFn>("nvmlDeviceGetHandleByIndex_v2")
                    ?? GetFn<NvmlDeviceGetHandleByIndexFn>("nvmlDeviceGetHandleByIndex");
                _nvmlGetTemp = GetFn<NvmlDeviceGetTemperatureFn>("nvmlDeviceGetTemperature");
                _nvmlGetFan = GetFn<NvmlDeviceGetFanSpeedFn>("nvmlDeviceGetFanSpeed");
                _nvmlGetPower = GetFn<NvmlDeviceGetPowerUsageFn>("nvmlDeviceGetPowerUsage");
                _nvmlGetClock = GetFn<NvmlDeviceGetClockInfoFn>("nvmlDeviceGetClockInfo");
                _nvmlGetMem = GetFn<NvmlDeviceGetMemoryInfoFn>("nvmlDeviceGetMemoryInfo");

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

        private T GetFn<T>(string name) where T : class
        {
            if (_nvmlLib == IntPtr.Zero) return null;
            IntPtr p = GetProcAddress(_nvmlLib, name);
            if (p == IntPtr.Zero) return null;
            return Marshal.GetDelegateForFunctionPointer(p, typeof(T)) as T;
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

        public HardwareSensorData Sample()
        {
            HardwareSensorData d = new HardwareSensorData();
            bool hasMahm = ReadMahm(d);
            bool hasNvml = ReadNvml(d);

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

            if (hasMahm && hasNvml) d.Source = "MAHM+NVML";
            else if (hasMahm) d.Source = "MAHM";
            else if (hasNvml) d.Source = "NVML";
            else d.Source = "OS";

            return d;
        }

        private static bool ReadMahm(HardwareSensorData d)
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

                    if (string.Equals(srcName, "CPU temperature", StringComparison.OrdinalIgnoreCase))
                    {
                        d.CpuTempC = val;
                    }
                    else if (srcName.StartsWith("CPU", StringComparison.OrdinalIgnoreCase) &&
                             srcName.EndsWith("temperature", StringComparison.OrdinalIgnoreCase))
                    {
                        if (val > maxCoreTemp && val < 140f) maxCoreTemp = val;
                    }
                    else if (string.Equals(srcName, "CPU power", StringComparison.OrdinalIgnoreCase))
                    {
                        d.CpuPowerW = val;
                    }
                    else if (string.Equals(srcName, "CPU clock", StringComparison.OrdinalIgnoreCase))
                    {
                        d.CpuClockMhz = val;
                    }
                    else if (string.Equals(srcName, "GPU temperature", StringComparison.OrdinalIgnoreCase))
                    {
                        d.GpuTempC = val;
                    }
                    else if (string.Equals(srcName, "Power", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(srcName, "GPU power", StringComparison.OrdinalIgnoreCase))
                    {
                        d.GpuPowerW = val;
                    }
                    else if (string.Equals(srcName, "Core clock", StringComparison.OrdinalIgnoreCase))
                    {
                        d.GpuCoreClockMhz = val;
                    }
                    else if (string.Equals(srcName, "Memory clock", StringComparison.OrdinalIgnoreCase))
                    {
                        d.GpuMemClockMhz = val;
                    }
                    else if (string.Equals(srcName, "Fan speed", StringComparison.OrdinalIgnoreCase))
                    {
                        d.GpuFanPct = (int)Math.Round(val);
                    }
                    else if (string.Equals(srcName, "Fan tachometer", StringComparison.OrdinalIgnoreCase))
                    {
                        d.GpuFanRpm = (int)Math.Round(val);
                    }
                    else if (string.Equals(srcName, "Memory usage", StringComparison.OrdinalIgnoreCase))
                    {
                        d.GpuVramUsedMb = val;
                    }
                }

                if (d.CpuTempC <= 0f && maxCoreTemp > 0f)
                {
                    d.CpuTempC = maxCoreTemp;
                }
                return true;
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
            if (_cpuFreqQuery != IntPtr.Zero)
            {
                try { PdhCloseQuery(_cpuFreqQuery); } catch { }
                _cpuFreqQuery = IntPtr.Zero;
                _cpuFreqCounter = IntPtr.Zero;
            }
        }
    }
}
