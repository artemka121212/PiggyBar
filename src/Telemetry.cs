using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace PiggyBar
{
    public sealed class PeripheralBattery
    {
        public string Key = "";
        public string Name = "";
        public string Kind = "";
        public string Via = "";
        public int Percent = -1;
        public string LevelText = "";
        public bool Charging;
        public bool Asleep;
        public bool Connected;
        public int EstMinutesLeft = -1;
    }

    public sealed class TelemetrySnapshot
    {
        public float CpuPct;
        public float RamPct;
        public float RamUsedGb;
        public float RamTotalGb;
        public float GpuPct;
        public double NetDownBps;
        public double NetUpBps;
        public int PingMs = -1;
        public bool VpnUp;
        public string VpnName = "";
        public string VpnCountry = "";
        public string CpuModel = "CPU";
        public string GpuModel = "GPU 3D";
        public bool HasBattery;
        public int BatteryPct = -1;
        public bool BatteryCharging;
        public int BatteryMinutesLeft = -1;
        public bool HasAudio;
        public int VolumePct = -1;
        public bool VolumeMuted;
        public bool NetConnected;
        public bool NetIsWifi;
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
        public string SensorSource = "";
        public float[] CpuHistory = new float[24];
        public float[] RamHistory = new float[24];
        public float[] GpuHistory = new float[24];
        public float[] NetHistory = new float[24];
        public List<PeripheralBattery> Devices = new List<PeripheralBattery>();
    }

    public sealed class TelemetryService : IDisposable
    {
        private const int HistoryLen = 24;

        private readonly object _lock = new object();
        private readonly float[] _cpuHist = new float[HistoryLen];
        private readonly float[] _ramHist = new float[HistoryLen];
        private readonly float[] _gpuHist = new float[HistoryLen];
        private readonly float[] _netHist = new float[HistoryLen];
        private int _histHead = 0;

        private float _cpuPct;
        private float _ramPct;
        private float _ramUsedGb;
        private float _ramTotalGb;
        private float _gpuPct;
        private double _netDownBps;
        private double _netUpBps;
        private int _pingMs = -1;
        private bool _vpnUp;
        private string _vpnName = "";
        private string _vpnCountry = "";
        private bool _lastGeoVpnUp;
        private string _lastGeoVpnName = "";
        private int _geoTick = 999;
        private int _geoBusy = 0;
        private bool _hasBattery;
        private int _batteryPct = -1;
        private bool _batteryCharging;
        private int _batteryMinutesLeft = -1;
        private bool _hasAudio;
        private int _volumePct = -1;
        private bool _volumeMuted;
        private bool _netConnected;
        private bool _netIsWifi;
        private HardwareSensorData _hwData = new HardwareSensorData();
        private readonly HardwareSensors _hwSensors;

        private ulong _prevIdle, _prevKernel, _prevUser;
        private bool _hasCpuPrev;
        private long _prevRxBytes, _prevTxBytes;
        private DateTime _prevNetTime = DateTime.MinValue;

        private IntPtr _pdhQuery = IntPtr.Zero;
        private IntPtr _pdhGpuCounter = IntPtr.Zero;
        private int _gpuRefreshTick = 0;
        private int _pingTick = 0;
        private int _devTick = 999;
        private int _liveFileTick = 999;
        private volatile bool _forceDevRefresh = true;
        private readonly string _wbExePath;
        private readonly string _wbLiveJsonPath;
        private readonly string _wbHistoryPath;
        private DateTime _lastLiveWriteUtc = DateTime.MinValue;
        private readonly string _cpuModel;
        private readonly string _gpuModel;
        private sealed class CachedPeripheral
        {
            public PeripheralBattery Device;
            public DateTime LastSeenUtc;
        }

        private readonly Dictionary<string, int> _lastKnownPct = new Dictionary<string, int>();
        private readonly Dictionary<string, CachedPeripheral> _deviceCache = new Dictionary<string, CachedPeripheral>();
        private List<PeripheralBattery> _devices = new List<PeripheralBattery>();

        private volatile bool _running = true;
        private readonly Thread _worker;

        [StructLayout(LayoutKind.Sequential)]
        private struct FILETIME
        {
            public uint Low;
            public uint High;
            public ulong ToUInt64() { return ((ulong)High << 32) | Low; }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PDH_FMT_COUNTERVALUE
        {
            public uint CStatus;
            public double DoubleValue;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PDH_FMT_COUNTERVALUE_ITEM
        {
            public IntPtr SzName;
            public PDH_FMT_COUNTERVALUE FmtValue;
        }

        private const uint PDH_FMT_DOUBLE = 0x00000200;
        private const uint PDH_MORE_DATA = 0x800007D2;

        private const int DIGCF_PRESENT = 0x00000002;
        private const int ERROR_INSUFFICIENT_BUFFER = 122;
        private const uint DEVPROP_TYPE_BYTE = 0x00000003;
        private const uint DEVPROP_TYPE_BOOLEAN = 0x00000011;
        private const uint DEVPROP_TYPE_STRING = 0x00000012;
        private const uint DEVPROP_TYPE_STRING_LIST = 0x00002012;

        [StructLayout(LayoutKind.Sequential)]
        private struct DEVPROPKEY
        {
            public Guid fmtid;
            public uint pid;

            public DEVPROPKEY(Guid fmtid, uint pid)
            {
                this.fmtid = fmtid;
                this.pid = pid;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SP_DEVINFO_DATA
        {
            public uint cbSize;
            public Guid ClassGuid;
            public uint DevInst;
            public IntPtr Reserved;
        }

        private static readonly Guid GUID_DEVCLASS_BLUETOOTH = new Guid("e0cbf06c-cd8b-4647-bb8a-263b43f0f974");
        private static readonly Guid GUID_DEVCLASS_HIDCLASS = new Guid("745a17a0-74d3-11d0-b6fe-00a0c90f57da");
        private static readonly DEVPROPKEY DEVPKEY_Device_FriendlyName = new DEVPROPKEY(new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), 14);
        private static readonly DEVPROPKEY DEVPKEY_NAME = new DEVPROPKEY(new Guid("b725f130-47ef-101a-a5f1-02608c9eebac"), 10);
        private static readonly DEVPROPKEY DEVPKEY_Device_InstanceId = new DEVPROPKEY(new Guid("78c34fc8-104a-4aca-9ea4-524d52996e57"), 256);
        private static readonly DEVPROPKEY DEVPKEY_DeviceContainer_Category = new DEVPROPKEY(new Guid("78c34fc8-104a-4aca-9ea4-524d52996e57"), 90);
        private static readonly DEVPROPKEY DEVPKEY_Device_IsConnected = new DEVPROPKEY(new Guid("83da6326-97a6-4088-9453-a1923f573b29"), 15);
        private static readonly DEVPROPKEY DEVPKEY_Bluetooth_Battery = new DEVPROPKEY(new Guid("104ea319-6ee2-4701-bd47-8ddbf425bbe5"), 2);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
        private static extern uint PdhOpenQueryW(string dataSource, IntPtr userData, out IntPtr query);

        [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
        private static extern uint PdhAddEnglishCounterW(IntPtr query, string fullCounterPath, IntPtr userData, out IntPtr counter);

        [DllImport("pdh.dll")]
        private static extern uint PdhCollectQueryData(IntPtr query);

        [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
        private static extern uint PdhGetFormattedCounterArrayW(IntPtr counter, uint format, ref uint bufferSize, ref uint itemCount, IntPtr itemBuffer);

        [DllImport("pdh.dll")]
        private static extern uint PdhCloseQuery(IntPtr query);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SetupDiGetClassDevsW(ref Guid ClassGuid, string Enumerator, IntPtr hwndParent, uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetupDiEnumDeviceInfo(IntPtr DeviceInfoSet, uint MemberIndex, ref SP_DEVINFO_DATA DeviceInfoData);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetupDiGetDevicePropertyW(
            IntPtr DeviceInfoSet,
            ref SP_DEVINFO_DATA DeviceInfoData,
            ref DEVPROPKEY PropertyKey,
            out uint PropertyType,
            byte[] PropertyBuffer,
            uint PropertyBufferSize,
            out uint RequiredSize,
            uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

        public TelemetryService()
        {
            try { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; } catch { }
            _wbExePath = FindWirelessBatteryExe();
            if (!string.IsNullOrEmpty(_wbExePath))
            {
                string wbDir = Path.GetDirectoryName(_wbExePath);
                _wbLiveJsonPath = Path.Combine(wbDir, @"data\live_devices.json");
                _wbHistoryPath = Path.Combine(wbDir, @"data\battery_history.tsv");
            }
            else
            {
                _wbLiveJsonPath = "";
                _wbHistoryPath = "";
            }
            _cpuModel = DetectCpuModel();
            _gpuModel = DetectGpuModel();
            _hwSensors = new HardwareSensors();
            SeedPeripheralsFromHistory();
            SampleCpu();
            float initRam = SampleRam();
            SampleNetAndVpn();
            SampleBattery();
            SampleAudio();
            SampleNetStatus();
            InitGpuPdh();
            try { _hwData = _hwSensors.Sample(); } catch { }

            for (int i = 0; i < HistoryLen; i++)
            {
                _ramHist[i] = initRam;
                _cpuHist[i] = 4f;
                _gpuHist[i] = 2f;
            }
            _ramPct = initRam;

            _worker = new Thread(WorkerLoop);
            _worker.IsBackground = true;
            _worker.Name = "PiggyBarTelemetry";
            _worker.Start();
        }

        private static string FindWirelessBatteryExe()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string local = Path.Combine(baseDir, "WirelessBattery.exe");
                if (File.Exists(local)) return local;
                string sibling = Path.GetFullPath(Path.Combine(baseDir, @"..\WirelessBatteryPro\WirelessBattery.exe"));
                if (File.Exists(sibling)) return sibling;
            }
            catch { }

            try
            {
                object runVal = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run",
                    "WirelessBattery",
                    null);
                if (runVal != null)
                {
                    string raw = runVal.ToString().Trim();
                    if (raw.StartsWith("\""))
                    {
                        int endQuote = raw.IndexOf('"', 1);
                        if (endQuote > 1) raw = raw.Substring(1, endQuote - 1);
                    }
                    if (!string.IsNullOrEmpty(raw) && File.Exists(raw)) return raw;
                }
            }
            catch { }

            return "";
        }

        private static HashSet<string> LoadHiddenWirelessBatteryKeys()
        {
            HashSet<string> hidden = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\WirelessBattery", false))
                {
                    if (k != null)
                    {
                        string[] vals = k.GetValue("HiddenDevices") as string[];
                        if (vals != null)
                        {
                            for (int i = 0; i < vals.Length; i++)
                            {
                                if (!string.IsNullOrEmpty(vals[i])) hidden.Add(vals[i]);
                            }
                        }
                    }
                }
            }
            catch { }
            return hidden;
        }

        private static Dictionary<string, string> LoadCustomWirelessBatteryNames()
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\WirelessBattery\DeviceNames", false))
                {
                    if (k != null)
                    {
                        string[] names = k.GetValueNames();
                        for (int i = 0; i < names.Length; i++)
                        {
                            object v = k.GetValue(names[i]);
                            if (v != null && !string.IsNullOrEmpty(v.ToString().Trim()))
                            {
                                map[names[i]] = v.ToString().Trim();
                            }
                        }
                    }
                }
            }
            catch { }
            return map;
        }

        private static string DetectCpuModel()
        {
            try
            {
                object v = Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", null);
                if (v != null)
                {
                    string s = v.ToString().Trim();
                    s = s.Replace("AMD ", "").Replace("Intel(R) ", "").Replace("Core(TM) ", "Core ").Replace(" w/ Radeon 760M Graphics", "").Replace(" with Radeon Graphics", "");
                    int at = s.IndexOf(" @", StringComparison.Ordinal);
                    if (at > 0) s = s.Substring(0, at);
                    while (s.Contains("  ")) s = s.Replace("  ", " ");
                    if (s.Length > 18) s = s.Substring(0, 18).Trim();
                    if (!string.IsNullOrEmpty(s)) return s;
                }
            }
            catch { }
            return "CPU Load";
        }

        private static string DetectGpuModel()
        {
            try
            {
                string baseKey = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
                using (Microsoft.Win32.RegistryKey root = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(baseKey, false))
                {
                    if (root != null)
                    {
                        string best = "";
                        string[] subs = root.GetSubKeyNames();
                        for (int i = 0; i < subs.Length; i++)
                        {
                            if (subs[i].Length != 4) continue;
                            using (Microsoft.Win32.RegistryKey sub = root.OpenSubKey(subs[i], false))
                            {
                                if (sub == null) continue;
                                object descObj = sub.GetValue("DriverDesc");
                                if (descObj == null) continue;
                                string d = descObj.ToString().Trim();
                                if (string.IsNullOrEmpty(d) || d.IndexOf("Microsoft Basic", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                                // Prefer discrete NVIDIA/AMD/Arc over generic if multiple
                                if (string.IsNullOrEmpty(best) || d.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0 || d.IndexOf("RTX", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    best = d;
                                }
                            }
                        }
                        if (!string.IsNullOrEmpty(best))
                        {
                            best = best.Replace("NVIDIA GeForce ", "").Replace("AMD ", "").Replace(" Graphics", "").Trim();
                            if (best.Length > 18) best = best.Substring(0, 18).Trim();
                            return best;
                        }
                    }
                }
            }
            catch { }
            return "GPU 3D";
        }

        public void RequestDevicesRefresh()
        {
            try
            {
                using (EventWaitHandle ev = EventWaitHandle.OpenExisting(@"Local\WirelessBatteryRefresh"))
                {
                    ev.Set();
                }
            }
            catch { }
            _forceDevRefresh = true;
        }

        public void AdjustVolume(int deltaPercent)
        {
            SystemAudioPower.AdjustVolume(deltaPercent);
            SampleAudio();
        }

        public void SetVolume(int percent)
        {
            SystemAudioPower.SetVolume(percent);
            SampleAudio();
        }

        public void ToggleMute()
        {
            SystemAudioPower.ToggleMute();
            SampleAudio();
        }

        private void SampleBattery()
        {
            bool present;
            int pct;
            bool chg;
            int mins;
            SystemAudioPower.ReadBattery(out present, out pct, out chg, out mins);
            lock (_lock)
            {
                _hasBattery = present;
                _batteryPct = pct;
                _batteryCharging = chg;
                _batteryMinutesLeft = mins;
            }
        }

        private void SampleAudio()
        {
            bool ok;
            int pct;
            bool muted;
            SystemAudioPower.ReadVolume(out ok, out pct, out muted);
            lock (_lock)
            {
                _hasAudio = ok;
                _volumePct = pct;
                _volumeMuted = muted;
            }
        }

        private void SampleNetStatus()
        {
            bool conn;
            bool wifi;
            SystemAudioPower.ReadNetworkStatus(out conn, out wifi);
            lock (_lock)
            {
                _netConnected = conn;
                _netIsWifi = wifi;
            }
        }

        private void InitGpuPdh()
        {
            CloseGpuPdh();
            try
            {
                if (PdhOpenQueryW(null, IntPtr.Zero, out _pdhQuery) == 0 && _pdhQuery != IntPtr.Zero)
                {
                    if (PdhAddEnglishCounterW(_pdhQuery, @"\GPU Engine(*engtype_3D)\Utilization Percentage", IntPtr.Zero, out _pdhGpuCounter) == 0)
                    {
                        PdhCollectQueryData(_pdhQuery);
                    }
                    else
                    {
                        CloseGpuPdh();
                    }
                }
            }
            catch
            {
                CloseGpuPdh();
            }
        }

        private void CloseGpuPdh()
        {
            if (_pdhQuery != IntPtr.Zero)
            {
                try { PdhCloseQuery(_pdhQuery); } catch { }
                _pdhQuery = IntPtr.Zero;
                _pdhGpuCounter = IntPtr.Zero;
            }
        }

        private void WorkerLoop()
        {
            // Initial quick ping
            SamplePing();

            while (_running)
            {
                try
                {
                    float cpu = SampleCpu();
                    float ram = SampleRam();
                    float gpu = SampleGpu();
                    SampleNetAndVpn();
                    SampleBattery();
                    SampleAudio();
                    SampleNetStatus();
                    HardwareSensorData hw = _hwSensors.Sample();

                    _pingTick++;
                    if (_pingTick >= 5)
                    {
                        _pingTick = 0;
                        SamplePing();
                    }

                    UpdateVpnCountryIfNeeded();

                    _liveFileTick++;
                    _devTick++;
                    if (_forceDevRefresh)
                    {
                        _forceDevRefresh = false;
                        _liveFileTick = 0;
                        _devTick = 0;
                        if (!TrySamplePeripheralsFromLiveFile(true))
                        {
                            SamplePeripherals();
                        }
                    }
                    else if (_liveFileTick >= 5)
                    {
                        _liveFileTick = 0;
                        if (TrySamplePeripheralsFromLiveFile(false))
                        {
                            _devTick = 0;
                        }
                        else if (_devTick >= 30)
                        {
                            _devTick = 0;
                            SamplePeripherals();
                        }
                    }
                    else if (_devTick >= 30)
                    {
                        _devTick = 0;
                        if (!TrySamplePeripheralsFromLiveFile(false))
                        {
                            SamplePeripherals();
                        }
                    }

                    // Normalize network speed to 0..100 for sparkline (log-like up to ~20 MB/s)
                    double totalBps = _netDownBps + _netUpBps;
                    float netNorm = totalBps <= 1024 ? 0f : (float)Math.Min(100.0, Math.Log10(totalBps / 1024.0) * 23.0);

                    lock (_lock)
                    {
                        _cpuPct = cpu;
                        _ramPct = ram;
                        _gpuPct = gpu;
                        if (hw != null) _hwData = hw;
                        _cpuHist[_histHead] = cpu;
                        _ramHist[_histHead] = ram;
                        _gpuHist[_histHead] = gpu;
                        _netHist[_histHead] = netNorm;
                        _histHead = (_histHead + 1) % HistoryLen;
                    }
                }
                catch { }

                for (int i = 0; i < 10 && _running; i++)
                    Thread.Sleep(100);
            }
        }

        private float SampleCpu()
        {
            FILETIME idleFt, kernelFt, userFt;
            if (!GetSystemTimes(out idleFt, out kernelFt, out userFt)) return _cpuPct;
            ulong idle = idleFt.ToUInt64();
            ulong kernel = kernelFt.ToUInt64();
            ulong user = userFt.ToUInt64();

            if (!_hasCpuPrev)
            {
                _prevIdle = idle;
                _prevKernel = kernel;
                _prevUser = user;
                _hasCpuPrev = true;
                return 0f;
            }

            ulong dIdle = idle - _prevIdle;
            ulong dKernel = kernel - _prevKernel;
            ulong dUser = user - _prevUser;
            _prevIdle = idle;
            _prevKernel = kernel;
            _prevUser = user;

            ulong total = dKernel + dUser;
            if (total == 0) return 0f;
            double busy = (double)(total - dIdle) * 100.0 / (double)total;
            if (busy < 0.0) busy = 0.0;
            if (busy > 100.0) busy = 100.0;
            return (float)busy;
        }

        private float SampleRam()
        {
            MEMORYSTATUSEX ms = new MEMORYSTATUSEX();
            ms.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            if (!GlobalMemoryStatusEx(ref ms) || ms.ullTotalPhys == 0) return _ramPct;

            double totalGb = ms.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
            double usedGb = (ms.ullTotalPhys - ms.ullAvailPhys) / (1024.0 * 1024.0 * 1024.0);
            float pct = (float)(usedGb * 100.0 / totalGb);
            if (pct < 0f) pct = 0f;
            if (pct > 100f) pct = 100f;

            lock (_lock)
            {
                _ramTotalGb = (float)totalGb;
                _ramUsedGb = (float)usedGb;
            }
            return pct;
        }

        private float SampleGpu()
        {
            _gpuRefreshTick++;
            if (_pdhQuery == IntPtr.Zero || _gpuRefreshTick >= 18)
            {
                _gpuRefreshTick = 0;
                InitGpuPdh();
                return _gpuPct;
            }

            try
            {
                if (PdhCollectQueryData(_pdhQuery) != 0) return _gpuPct;
                uint bufSize = 0;
                uint count = 0;
                uint status = PdhGetFormattedCounterArrayW(_pdhGpuCounter, PDH_FMT_DOUBLE, ref bufSize, ref count, IntPtr.Zero);
                if (status != PDH_MORE_DATA || bufSize == 0 || count == 0) return 0f;

                IntPtr buf = Marshal.AllocHGlobal((int)bufSize);
                try
                {
                    status = PdhGetFormattedCounterArrayW(_pdhGpuCounter, PDH_FMT_DOUBLE, ref bufSize, ref count, buf);
                    if (status != 0) return _gpuPct;

                    int itemSize = Marshal.SizeOf(typeof(PDH_FMT_COUNTERVALUE_ITEM));
                    double sum = 0.0;
                    for (uint i = 0; i < count; i++)
                    {
                        IntPtr ptr = new IntPtr(buf.ToInt64() + i * itemSize);
                        PDH_FMT_COUNTERVALUE_ITEM item = (PDH_FMT_COUNTERVALUE_ITEM)Marshal.PtrToStructure(ptr, typeof(PDH_FMT_COUNTERVALUE_ITEM));
                        if (item.FmtValue.CStatus == 0 && item.FmtValue.DoubleValue > 0.0 && !double.IsNaN(item.FmtValue.DoubleValue))
                        {
                            sum += item.FmtValue.DoubleValue;
                        }
                    }
                    if (sum < 0.0) sum = 0.0;
                    if (sum > 100.0) sum = 100.0;
                    return (float)sum;
                }
                finally
                {
                    Marshal.FreeHGlobal(buf);
                }
            }
            catch
            {
                return _gpuPct;
            }
        }

        private void SampleNetAndVpn()
        {
            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                long rx = 0, tx = 0;
                bool vpnFound = false;
                string vpnName = "";

                for (int i = 0; i < nics.Length; i++)
                {
                    NetworkInterface nic = nics[i];
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

                    string name = nic.Name ?? "";
                    string desc = nic.Description ?? "";
                    string combined = (name + " " + desc).ToLowerInvariant();

                    bool isVpn = combined.Contains("wireguard")
                        || combined.Contains("wintun")
                        || combined.Contains("openvpn")
                        || combined.Contains("tap-windows")
                        || combined.Contains("amnezia")
                        || combined.Contains("tailscale")
                        || combined.Contains("mullvad")
                        || combined.Contains("nordlynx")
                        || combined.Contains("vpn")
                        || (nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel && combined.Contains("tunnel"));

                    if (isVpn && !combined.Contains("teredo") && !combined.Contains("isatap") && !combined.Contains("6to4"))
                    {
                        vpnFound = true;
                        vpnName = name;
                    }

                    // Sum physical / primary adapters (avoid double counting VPN + Wi-Fi)
                    if (!isVpn && (nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211
                        || nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet
                        || nic.NetworkInterfaceType == NetworkInterfaceType.GigabitEthernet))
                    {
                        IPv4InterfaceStatistics st = nic.GetIPv4Statistics();
                        rx += st.BytesReceived;
                        tx += st.BytesSent;
                    }
                }

                DateTime now = DateTime.UtcNow;
                double down = 0, up = 0;
                if (_prevNetTime != DateTime.MinValue)
                {
                    double dt = (now - _prevNetTime).TotalSeconds;
                    if (dt > 0.1)
                    {
                        long drx = rx - _prevRxBytes;
                        long dtx = tx - _prevTxBytes;
                        if (drx > 0) down = drx / dt;
                        if (dtx > 0) up = dtx / dt;
                    }
                }
                _prevRxBytes = rx;
                _prevTxBytes = tx;
                _prevNetTime = now;

                lock (_lock)
                {
                    _netDownBps = down;
                    _netUpBps = up;
                    _vpnUp = vpnFound;
                    _vpnName = vpnName;
                }
            }
            catch { }
        }

        private void UpdateVpnCountryIfNeeded()
        {
            bool up;
            string name;
            lock (_lock)
            {
                up = _vpnUp;
                name = _vpnName ?? "";
            }

            if (!up)
            {
                if (_lastGeoVpnUp)
                {
                    _lastGeoVpnUp = false;
                    _lastGeoVpnName = "";
                    _geoTick = 999;
                    lock (_lock) { _vpnCountry = ""; }
                }
                return;
            }

            bool changed = (!_lastGeoVpnUp) || !string.Equals(_lastGeoVpnName, name, StringComparison.OrdinalIgnoreCase);
            _geoTick++;
            if (changed || _geoTick >= 180)
            {
                _lastGeoVpnUp = true;
                _lastGeoVpnName = name;
                _geoTick = 0;
                if (changed)
                {
                    lock (_lock) { _vpnCountry = ""; }
                }
                TriggerVpnCountryLookupAsync();
            }
        }

        private void TriggerVpnCountryLookupAsync()
        {
            if (Interlocked.CompareExchange(ref _geoBusy, 1, 0) != 0) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string code = QueryExternalCountryCode();
                    if (!string.IsNullOrEmpty(code))
                    {
                        lock (_lock)
                        {
                            if (_vpnUp) _vpnCountry = code;
                        }
                    }
                }
                catch { }
                finally
                {
                    Interlocked.Exchange(ref _geoBusy, 0);
                }
            });
        }

        private static string QueryExternalCountryCode()
        {
            string[] urls = new string[]
            {
                "https://ifconfig.co/country-iso",
                "https://api.country.is/",
                "https://ipwho.is/?fields=country_code"
            };
            for (int i = 0; i < urls.Length; i++)
            {
                try
                {
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(urls[i]);
                    req.Method = "GET";
                    req.UserAgent = "PiggyBar/2.0";
                    req.Timeout = 2500;
                    req.ReadWriteTimeout = 2500;
                    req.Proxy = WebRequest.DefaultWebProxy;
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream st = resp.GetResponseStream())
                    using (StreamReader sr = new StreamReader(st, Encoding.UTF8))
                    {
                        string body = (sr.ReadToEnd() ?? "").Trim();
                        string code = ExtractCountryCode(body);
                        if (!string.IsNullOrEmpty(code)) return code;
                    }
                }
                catch { }
            }
            return "";
        }

        private static string ExtractCountryCode(string body)
        {
            if (string.IsNullOrEmpty(body)) return "";
            if (body.Length == 2 && IsAsciiLetter(body[0]) && IsAsciiLetter(body[1]))
            {
                return body.ToUpperInvariant();
            }
            try
            {
                JavaScriptSerializer ser = new JavaScriptSerializer();
                Dictionary<string, object> obj = ser.Deserialize<Dictionary<string, object>>(body);
                if (obj != null)
                {
                    string c = ReadStr(obj, "country");
                    if (string.IsNullOrEmpty(c)) c = ReadStr(obj, "country_code");
                    c = (c ?? "").Trim();
                    if (c.Length == 2 && IsAsciiLetter(c[0]) && IsAsciiLetter(c[1]))
                    {
                        return c.ToUpperInvariant();
                    }
                }
            }
            catch { }
            return "";
        }

        private static bool IsAsciiLetter(char c)
        {
            return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
        }

        private void SamplePing()
        {
            try
            {
                using (Ping p = new Ping())
                {
                    PingReply r = p.Send("1.1.1.1", 1200);
                    int ms = (r != null && r.Status == IPStatus.Success) ? (int)r.RoundtripTime : -1;
                    if (ms < 0)
                    {
                        PingReply r2 = p.Send("8.8.8.8", 1200);
                        ms = (r2 != null && r2.Status == IPStatus.Success) ? (int)r2.RoundtripTime : -1;
                    }
                    lock (_lock)
                    {
                        _pingMs = ms;
                    }
                }
            }
            catch
            {
                lock (_lock) { _pingMs = -1; }
            }
        }

        private void SeedPeripheralsFromHistory()
        {
            if (string.IsNullOrEmpty(_wbHistoryPath) || !File.Exists(_wbHistoryPath)) return;
            try
            {
                HashSet<string> hiddenKeys = LoadHiddenWirelessBatteryKeys();
                Dictionary<string, string> customNames = LoadCustomWirelessBatteryNames();
                string[] lines = File.ReadAllLines(_wbHistoryPath, Encoding.UTF8);
                DateTime nowUtc = DateTime.UtcNow;
                DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                Dictionary<string, CachedPeripheral> latest = new Dictionary<string, CachedPeripheral>(StringComparer.OrdinalIgnoreCase);

                int start = Math.Max(0, lines.Length - 200);
                for (int i = start; i < lines.Length; i++)
                {
                    string ln = lines[i];
                    if (string.IsNullOrEmpty(ln)) continue;
                    string[] parts = ln.Split('\t');
                    if (parts.Length < 4) continue;
                    long ts;
                    int pct;
                    if (!long.TryParse(parts[0], out ts)) continue;
                    if (!int.TryParse(parts[2], out pct) || pct < 0 || pct > 100) continue;
                    string key = parts[1].Trim();
                    if (string.IsNullOrEmpty(key) || hiddenKeys.Contains(key)) continue;

                    DateTime sampleUtc = epoch.AddSeconds(ts);
                    if ((nowUtc - sampleUtc).TotalSeconds > 7200.0 || sampleUtc > nowUtc.AddMinutes(5)) continue;

                    PeripheralBattery d = new PeripheralBattery();
                    d.Key = key;
                    string kl = key.ToLowerInvariant();
                    if (kl.StartsWith("kysona:") || kl.Contains("mouse"))
                    {
                        d.Kind = "Mouse";
                        d.Name = "Wireless Mouse";
                    }
                    else if (kl.Contains("kbd") || kl.Contains("keyboard"))
                    {
                        d.Kind = "Keyboard";
                        d.Name = "Wireless Keyboard";
                    }
                    else if (kl.Contains("headset") || kl.StartsWith("actions:") || kl.Contains("airpods") || kl.Contains("buds"))
                    {
                        d.Kind = "Headset";
                        d.Name = "Wireless Headset";
                    }
                    else
                    {
                        d.Kind = "Other";
                        d.Name = key;
                    }
                    if (customNames.ContainsKey(key)) d.Name = customNames[key];

                    d.Percent = pct;
                    d.Charging = false;
                    d.Asleep = true;
                    d.Connected = true;
                    d.EstMinutesLeft = -1;

                    latest[key] = new CachedPeripheral { Device = d, LastSeenUtc = nowUtc };
                    _lastKnownPct[key] = pct;
                }

                if (latest.Count > 0)
                {
                    List<PeripheralBattery> seeded = new List<PeripheralBattery>();
                    foreach (KeyValuePair<string, CachedPeripheral> kv in latest)
                    {
                        _deviceCache[kv.Key] = kv.Value;
                        seeded.Add(kv.Value.Device);
                    }
                    seeded.Sort(delegate(PeripheralBattery a, PeripheralBattery b)
                    {
                        int oa = KindOrder(a.Kind);
                        int ob = KindOrder(b.Kind);
                        if (oa != ob) return oa.CompareTo(ob);
                        return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                    });
                    lock (_lock) { _devices = seeded; }
                }
            }
            catch { }
        }

        private bool TrySamplePeripheralsFromLiveFile(bool waitBrieflyForDaemon)
        {
            if (string.IsNullOrEmpty(_wbLiveJsonPath)) return false;
            try
            {
                if (waitBrieflyForDaemon)
                {
                    DateTime prevWrite = File.Exists(_wbLiveJsonPath) ? File.GetLastWriteTimeUtc(_wbLiveJsonPath) : DateTime.MinValue;
                    for (int w = 0; w < 6 && _running; w++)
                    {
                        Thread.Sleep(250);
                        if (File.Exists(_wbLiveJsonPath) && File.GetLastWriteTimeUtc(_wbLiveJsonPath) > prevWrite)
                        {
                            break;
                        }
                    }
                }

                if (!File.Exists(_wbLiveJsonPath)) return false;
                DateTime mtimeUtc = File.GetLastWriteTimeUtc(_wbLiveJsonPath);
                if ((DateTime.UtcNow - mtimeUtc).TotalSeconds > 150.0) return false;
                if (!waitBrieflyForDaemon && mtimeUtc == _lastLiveWriteUtc) return true;

                string json = File.ReadAllText(_wbLiveJsonPath, Encoding.UTF8);
                if (string.IsNullOrEmpty(json)) return false;
                if (ApplyPeripheralsJson(json))
                {
                    _lastLiveWriteUtc = mtimeUtc;
                    return true;
                }
            }
            catch { }
            return false;
        }

        private void SamplePeripherals()
        {
            if (string.IsNullOrEmpty(_wbExePath) || !File.Exists(_wbExePath))
            {
                SampleBluetoothPnPPeripherals();
                return;
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = _wbExePath;
                psi.Arguments = "--json";
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                psi.CreateNoWindow = true;
                psi.WorkingDirectory = Path.GetDirectoryName(_wbExePath);

                StringBuilder sb = new StringBuilder();
                using (Process p = new Process())
                {
                    p.StartInfo = psi;
                    p.OutputDataReceived += delegate(object sender, DataReceivedEventArgs ev)
                    {
                        if (ev.Data != null)
                        {
                            lock (sb) { sb.AppendLine(ev.Data); }
                        }
                    };
                    if (!p.Start()) return;
                    p.BeginOutputReadLine();
                    if (!p.WaitForExit(5000))
                    {
                        try { p.Kill(); } catch { }
                        return;
                    }
                    p.WaitForExit();
                }

                string json;
                lock (sb) { json = sb.ToString(); }
                if (string.IsNullOrEmpty(json)) return;
                ApplyPeripheralsJson(json);
            }
            catch { }
        }

        private bool ApplyPeripheralsJson(string json)
        {
            try
            {
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ArrayList rawList = ser.Deserialize<ArrayList>(json);
                if (rawList == null) return false;

                HashSet<string> hiddenKeys = LoadHiddenWirelessBatteryKeys();
                DateTime nowUtc = DateTime.UtcNow;
                HashSet<string> seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                List<PeripheralBattery> parsed = new List<PeripheralBattery>();

                for (int i = 0; i < rawList.Count; i++)
                {
                    Dictionary<string, object> obj = rawList[i] as Dictionary<string, object>;
                    if (obj == null) continue;

                    PeripheralBattery d = new PeripheralBattery();
                    d.Key = ReadStr(obj, "key");
                    d.Name = ReadStr(obj, "name");
                    d.Kind = ReadStr(obj, "kind");
                    d.Via = ReadStr(obj, "via");
                    d.Percent = ReadInt(obj, "percent", -1);
                    d.LevelText = ReadStr(obj, "levelText");
                    d.Charging = ReadBool(obj, "charging");
                    d.Asleep = ReadBool(obj, "asleep");
                    d.Connected = ReadBool(obj, "connected");
                    d.EstMinutesLeft = ReadInt(obj, "estMinutesLeft", -1);

                    if (!string.IsNullOrEmpty(d.Key) && hiddenKeys.Contains(d.Key)) continue;
                    if (!d.Connected && d.Percent < 0 && !d.Charging) continue;

                    // Cache last real percent for sleeping wireless devices
                    if (d.Percent >= 0)
                    {
                        _lastKnownPct[d.Key] = d.Percent;
                    }
                    else if (d.Asleep && _lastKnownPct.ContainsKey(d.Key))
                    {
                        d.Percent = _lastKnownPct[d.Key];
                    }

                    // Match WirelessBatteryPro widget visibility: skip devices with no live telemetry (e.g. 2.4G dongle headset with no %)
                    bool hasLive = (d.Percent >= 0) || d.Charging;
                    if (!hasLive) continue;

                    seenKeys.Add(d.Key);
                    _deviceCache[d.Key] = new CachedPeripheral
                    {
                        Device = d,
                        LastSeenUtc = nowUtc
                    };
                    parsed.Add(d);
                }

                // Grace period (30 min, mirroring WirelessBatteryPro) so sleeping Bluetooth/2.4G devices don't flicker
                List<string> expired = new List<string>();
                foreach (KeyValuePair<string, CachedPeripheral> kv in _deviceCache)
                {
                    if (seenKeys.Contains(kv.Key)) continue;
                    if (hiddenKeys.Contains(kv.Key))
                    {
                        expired.Add(kv.Key);
                        continue;
                    }
                    if ((nowUtc - kv.Value.LastSeenUtc).TotalSeconds <= 1800.0)
                    {
                        PeripheralBattery src = kv.Value.Device;
                        PeripheralBattery ghost = new PeripheralBattery();
                        ghost.Key = src.Key;
                        ghost.Name = src.Name;
                        ghost.Kind = src.Kind;
                        ghost.Via = src.Via;
                        ghost.Percent = src.Percent;
                        ghost.LevelText = "";
                        ghost.Charging = false;
                        ghost.Asleep = true;
                        ghost.Connected = true;
                        ghost.EstMinutesLeft = src.EstMinutesLeft;
                        parsed.Add(ghost);
                    }
                    else
                    {
                        expired.Add(kv.Key);
                    }
                }
                for (int i = 0; i < expired.Count; i++) _deviceCache.Remove(expired[i]);

                parsed.Sort(delegate(PeripheralBattery a, PeripheralBattery b)
                {
                    int oa = KindOrder(a.Kind);
                    int ob = KindOrder(b.Kind);
                    if (oa != ob) return oa.CompareTo(ob);
                    return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                });

                lock (_lock)
                {
                    _devices = parsed;
                }
                return true;
            }
            catch { return false; }
        }

        private void SampleBluetoothPnPPeripherals()
        {
            List<PeripheralBattery> parsed = new List<PeripheralBattery>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            DateTime nowUtc = DateTime.UtcNow;

            Guid[] classes = new Guid[] { GUID_DEVCLASS_BLUETOOTH, GUID_DEVCLASS_HIDCLASS };
            for (int c = 0; c < classes.Length; c++)
            {
                Guid clsGuid = classes[c];
                IntPtr devInfoSet = SetupDiGetClassDevsW(ref clsGuid, null, IntPtr.Zero, (uint)DIGCF_PRESENT);
                if (devInfoSet == IntPtr.Zero || devInfoSet == new IntPtr(-1)) continue;
                try
                {
                    uint index = 0;
                    SP_DEVINFO_DATA devInfo = new SP_DEVINFO_DATA();
                    devInfo.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA));

                    while (SetupDiEnumDeviceInfo(devInfoSet, index, ref devInfo))
                    {
                        index++;

                        byte? battery = ReadBtByteProperty(devInfoSet, ref devInfo, DEVPKEY_Bluetooth_Battery);
                        if (!battery.HasValue) continue;

                        string instanceId = ReadBtStringProperty(devInfoSet, ref devInfo, DEVPKEY_Device_InstanceId);
                        if (instanceId == null) instanceId = "";

                        string name = ReadBtStringProperty(devInfoSet, ref devInfo, DEVPKEY_Device_FriendlyName);
                        if (string.IsNullOrEmpty(name) || name.Trim().Length == 0)
                        {
                            name = ReadBtStringProperty(devInfoSet, ref devInfo, DEVPKEY_NAME);
                        }
                        if (string.IsNullOrEmpty(name) || name.Trim().Length == 0)
                        {
                            name = instanceId;
                        }
                        if (string.IsNullOrEmpty(name)) continue;

                        string key = !string.IsNullOrEmpty(instanceId) ? instanceId : name;
                        if (!seen.Add(key)) continue;

                        bool? connVal = ReadBtBoolProperty(devInfoSet, ref devInfo, DEVPKEY_Device_IsConnected);
                        bool isConnected = connVal.HasValue ? connVal.Value : true;

                        string category = ReadBtStringListJoined(devInfoSet, ref devInfo, DEVPKEY_DeviceContainer_Category);
                        if (category == null) category = "";

                        PeripheralBattery d = new PeripheralBattery();
                        d.Key = key;
                        d.Name = name.Trim();
                        d.Kind = DetectBtDeviceKind(category, d.Name);
                        d.Via = instanceId.IndexOf("BTHLE", StringComparison.OrdinalIgnoreCase) >= 0 ? "BLE" : "BT";
                        d.Percent = Math.Min(100, (int)battery.Value);
                        d.Connected = isConnected;
                        d.Asleep = !isConnected;
                        d.Charging = false;
                        d.EstMinutesLeft = -1;

                        _lastKnownPct[d.Key] = d.Percent;
                        _deviceCache[d.Key] = new CachedPeripheral { Device = d, LastSeenUtc = nowUtc };
                        parsed.Add(d);
                    }
                }
                catch { }
                finally
                {
                    SetupDiDestroyDeviceInfoList(devInfoSet);
                }
            }

            // Preserve sleeping Bluetooth devices for up to 30 minutes
            List<string> expired = new List<string>();
            foreach (KeyValuePair<string, CachedPeripheral> kv in _deviceCache)
            {
                if (seen.Contains(kv.Key)) continue;
                if ((nowUtc - kv.Value.LastSeenUtc).TotalSeconds <= 1800.0)
                {
                    PeripheralBattery src = kv.Value.Device;
                    PeripheralBattery ghost = new PeripheralBattery();
                    ghost.Key = src.Key;
                    ghost.Name = src.Name;
                    ghost.Kind = src.Kind;
                    ghost.Via = src.Via;
                    ghost.Percent = src.Percent;
                    ghost.LevelText = "";
                    ghost.Charging = false;
                    ghost.Asleep = true;
                    ghost.Connected = true;
                    ghost.EstMinutesLeft = src.EstMinutesLeft;
                    parsed.Add(ghost);
                }
                else
                {
                    expired.Add(kv.Key);
                }
            }
            for (int i = 0; i < expired.Count; i++) _deviceCache.Remove(expired[i]);

            parsed.Sort(delegate(PeripheralBattery a, PeripheralBattery b)
            {
                int oa = KindOrder(a.Kind);
                int ob = KindOrder(b.Kind);
                if (oa != ob) return oa.CompareTo(ob);
                int cc = b.Connected.CompareTo(a.Connected);
                if (cc != 0) return cc;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });

            lock (_lock)
            {
                _devices = parsed;
            }
        }

        private static string DetectBtDeviceKind(string category, string name)
        {
            if (category.IndexOf("Input.Mouse", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Mouse", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("\u041C\u044B\u0448", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Mouse";
            }
            if (category.IndexOf("Input.Keyboard", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Keyboard", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("\u041A\u043B\u0430\u0432\u0438\u0430\u0442\u0443\u0440", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Keyboard";
            }
            if (category.IndexOf("Audio", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Headset", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Headphone", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Earbud", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("AirPods", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Buds", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Headset";
            }
            if (category.IndexOf("Gaming", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Gamepad", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Controller", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Xbox", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("DualSense", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Gamepad";
            }
            return "Other";
        }

        private static byte[] ReadBtRawProperty(IntPtr devInfoSet, ref SP_DEVINFO_DATA devInfo, DEVPROPKEY key, out uint propType)
        {
            propType = 0;
            uint requiredSize = 0;
            SetupDiGetDevicePropertyW(devInfoSet, ref devInfo, ref key, out propType, null, 0, out requiredSize, 0);

            int err = Marshal.GetLastWin32Error();
            if (requiredSize == 0 || err != ERROR_INSUFFICIENT_BUFFER) return null;

            byte[] buffer = new byte[requiredSize];
            if (!SetupDiGetDevicePropertyW(devInfoSet, ref devInfo, ref key, out propType, buffer, requiredSize, out requiredSize, 0))
            {
                return null;
            }
            return buffer;
        }

        private static byte? ReadBtByteProperty(IntPtr devInfoSet, ref SP_DEVINFO_DATA devInfo, DEVPROPKEY key)
        {
            uint propType;
            byte[] buf = ReadBtRawProperty(devInfoSet, ref devInfo, key, out propType);
            if (buf == null || buf.Length < 1 || propType != DEVPROP_TYPE_BYTE) return null;
            return buf[0];
        }

        private static bool? ReadBtBoolProperty(IntPtr devInfoSet, ref SP_DEVINFO_DATA devInfo, DEVPROPKEY key)
        {
            uint propType;
            byte[] buf = ReadBtRawProperty(devInfoSet, ref devInfo, key, out propType);
            if (buf == null || buf.Length < 1 || propType != DEVPROP_TYPE_BOOLEAN) return null;
            return buf[0] != 0;
        }

        private static string ReadBtStringProperty(IntPtr devInfoSet, ref SP_DEVINFO_DATA devInfo, DEVPROPKEY key)
        {
            uint propType;
            byte[] buf = ReadBtRawProperty(devInfoSet, ref devInfo, key, out propType);
            if (buf == null || buf.Length < 2 || propType != DEVPROP_TYPE_STRING) return null;
            return Encoding.Unicode.GetString(buf).TrimEnd('\0');
        }

        private static string ReadBtStringListJoined(IntPtr devInfoSet, ref SP_DEVINFO_DATA devInfo, DEVPROPKEY key)
        {
            uint propType;
            byte[] buf = ReadBtRawProperty(devInfoSet, ref devInfo, key, out propType);
            if (buf == null || buf.Length < 2 || propType != DEVPROP_TYPE_STRING_LIST) return null;
            string raw = Encoding.Unicode.GetString(buf);
            string[] parts = raw.Split(new char[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);
            return string.Join(", ", parts);
        }

        private static int KindOrder(string kind)
        {
            if (string.Equals(kind, "Mouse", StringComparison.OrdinalIgnoreCase)) return 0;
            if (string.Equals(kind, "Keyboard", StringComparison.OrdinalIgnoreCase)) return 1;
            if (string.Equals(kind, "Headset", StringComparison.OrdinalIgnoreCase)) return 2;
            return 3;
        }

        private static string ReadStr(Dictionary<string, object> d, string k)
        {
            object v;
            return (d.TryGetValue(k, out v) && v != null) ? v.ToString() : "";
        }

        private static int ReadInt(Dictionary<string, object> d, string k, int def)
        {
            object v;
            if (!d.TryGetValue(k, out v) || v == null) return def;
            try { return Convert.ToInt32(v); } catch { return def; }
        }

        private static bool ReadBool(Dictionary<string, object> d, string k)
        {
            object v;
            if (!d.TryGetValue(k, out v) || v == null) return false;
            try { return Convert.ToBoolean(v); } catch { return false; }
        }

        public TelemetrySnapshot GetSnapshot()
        {
            TelemetrySnapshot s = new TelemetrySnapshot();
            lock (_lock)
            {
                s.CpuPct = _cpuPct;
                s.RamPct = _ramPct;
                s.RamUsedGb = _ramUsedGb;
                s.RamTotalGb = _ramTotalGb;
                s.GpuPct = _gpuPct;
                s.NetDownBps = _netDownBps;
                s.NetUpBps = _netUpBps;
                s.PingMs = _pingMs;
                s.VpnUp = _vpnUp;
                s.VpnName = _vpnName;
                s.VpnCountry = _vpnCountry;
                s.CpuModel = _cpuModel;
                s.GpuModel = _gpuModel;
                s.HasBattery = _hasBattery;
                s.BatteryPct = _batteryPct;
                s.BatteryCharging = _batteryCharging;
                s.BatteryMinutesLeft = _batteryMinutesLeft;
                s.HasAudio = _hasAudio;
                s.VolumePct = _volumePct;
                s.VolumeMuted = _volumeMuted;
                s.NetConnected = _netConnected;
                s.NetIsWifi = _netIsWifi;
                if (_hwData != null)
                {
                    s.CpuTempC = _hwData.CpuTempC;
                    s.CpuPowerW = _hwData.CpuPowerW;
                    s.CpuClockMhz = _hwData.CpuClockMhz;
                    s.GpuTempC = _hwData.GpuTempC;
                    s.GpuPowerW = _hwData.GpuPowerW;
                    s.GpuCoreClockMhz = _hwData.GpuCoreClockMhz;
                    s.GpuMemClockMhz = _hwData.GpuMemClockMhz;
                    s.GpuFanPct = _hwData.GpuFanPct;
                    s.GpuFanRpm = _hwData.GpuFanRpm;
                    s.GpuVramUsedMb = _hwData.GpuVramUsedMb;
                    s.GpuVramTotalMb = _hwData.GpuVramTotalMb;
                    s.DiskCFreeGb = _hwData.DiskCFreeGb;
                    s.Disk2Label = _hwData.Disk2Label ?? "";
                    s.Disk2FreeGb = _hwData.Disk2FreeGb;
                    s.SensorSource = _hwData.Source ?? "";
                }

                for (int i = 0; i < HistoryLen; i++)
                {
                    int idx = (_histHead + i) % HistoryLen;
                    s.CpuHistory[i] = _cpuHist[idx];
                    s.RamHistory[i] = _ramHist[idx];
                    s.GpuHistory[i] = _gpuHist[idx];
                    s.NetHistory[i] = _netHist[idx];
                }

                for (int i = 0; i < _devices.Count; i++)
                {
                    s.Devices.Add(_devices[i]);
                }
            }
            return s;
        }

        public static string FormatSpeed(double bps)
        {
            if (bps < 1024.0) return "0K";
            if (bps < 1024.0 * 1024.0) return string.Format("{0:0}K", bps / 1024.0);
            if (bps < 10.0 * 1024.0 * 1024.0) return string.Format("{0:0.0}M", bps / (1024.0 * 1024.0));
            return string.Format("{0:0}M", bps / (1024.0 * 1024.0));
        }

        public static string GetTopRamSummary()
        {
            try
            {
                Process[] procs = Process.GetProcesses();
                List<KeyValuePair<string, long>> list = new List<KeyValuePair<string, long>>();
                for (int i = 0; i < procs.Length; i++)
                {
                    try
                    {
                        long ws = procs[i].WorkingSet64;
                        string n = procs[i].ProcessName;
                        list.Add(new KeyValuePair<string, long>(n, ws));
                    }
                    catch { }
                    finally
                    {
                        try { procs[i].Dispose(); } catch { }
                    }
                }
                list.Sort(delegate(KeyValuePair<string, long> a, KeyValuePair<string, long> b) { return b.Value.CompareTo(a.Value); });
                int take = Math.Min(3, list.Count);
                string[] parts = new string[take];
                for (int i = 0; i < take; i++)
                {
                    parts[i] = string.Format("{0} ({1:0.0}G)", list[i].Key, list[i].Value / (1024.0 * 1024.0 * 1024.0));
                }
                return string.Join("  |  ", parts);
            }
            catch
            {
                return "";
            }
        }

        public void Dispose()
        {
            _running = false;
            try { _worker.Join(800); } catch { }
            CloseGpuPdh();
            if (_hwSensors != null) _hwSensors.Dispose();
        }
    }
}
