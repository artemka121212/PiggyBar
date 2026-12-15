using System;
using System.Diagnostics;
using System.Globalization;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;

namespace PiggyBar
{
    internal static class SystemAudioPower
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct PowerStatus
        {
            public byte AcLine;
            public byte Flag;
            public byte Percent;
            public byte SaverFlag;
            public int LifeSec;
            public int FullSec;
        }

        [DllImport("kernel32.dll")]
        private static extern bool GetSystemPowerStatus(out PowerStatus status);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

        [DllImport("user32.dll")]
        private static extern IntPtr GetKeyboardLayout(uint idThread);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfoW(uint uiAction, uint uiParam, ref int pvParam, uint fWinIni);

        [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
        private static extern bool SystemParametersInfoSetInt(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        private const uint SPI_GETMOUSESPEED = 0x0070;
        private const uint SPI_SETMOUSESPEED = 0x0071;
        private const uint SPIF_UPDATEINIFILE = 0x01;
        private const uint SPIF_SENDCHANGE = 0x02;

        private const byte VK_LWIN = 0x5B;
        private const byte VK_SPACE = 0x20;
        private const byte VK_RETURN = 0x0D;
        private const byte VK_A = 0x41;
        private const byte VK_B = 0x42;
        private const byte VK_N = 0x4E;
        private const uint KEYEVENTF_KEYUP = 0x0002;

        public static void ReadBattery(out bool present, out int percent, out bool charging, out int minutesLeft)
        {
            present = false;
            percent = -1;
            charging = false;
            minutesLeft = -1;
            try
            {
                PowerStatus ps;
                if (!GetSystemPowerStatus(out ps)) return;
                if ((ps.Flag & 128) != 0 || ps.Percent > 100) return;

                present = true;
                percent = (int)ps.Percent;
                charging = (ps.AcLine == 1) || ((ps.Flag & 8) != 0);
                if (!charging && ps.LifeSec > 0)
                {
                    minutesLeft = ps.LifeSec / 60;
                }
            }
            catch { }
        }

        public static string ReadInputLanguage()
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                uint pid;
                uint tid = (fg != IntPtr.Zero) ? GetWindowThreadProcessId(fg, out pid) : 0;
                IntPtr hkl = GetKeyboardLayout(tid);
                int langId = hkl.ToInt32() & 0xFFFF;
                if (langId == 0x0419) return "РУС";
                if (langId == 0x0409 || langId == 0x0809) return "ENG";
                if (langId == 0x0423) return "БЕЛ";
                if (langId == 0x0422) return "УКР";
                if (langId == 0x0415) return "POL";
                if (langId == 0x0C0A || langId == 0x040A) return "ESP";
                if (langId == 0x0804 || langId == 0x0404 || langId == 0x0C04) return "中文";
                if (langId == 0x0407) return "DEU";
                if (langId == 0x040C) return "FRA";
                if (langId == 0x0416 || langId == 0x0816) return "POR";
                if (langId == 0x0411) return "JPN";
                if (langId == 0x0412) return "KOR";
                if (langId > 0)
                {
                    CultureInfo ci = new CultureInfo(langId);
                    string code = ci.ThreeLetterWindowsLanguageName;
                    if (!string.IsNullOrEmpty(code)) return code.ToUpperInvariant();
                }
            }
            catch { }
            return "ENG";
        }

        public static void ReadNetworkStatus(out bool connected, out bool isWifi)
        {
            connected = false;
            isWifi = false;
            try
            {
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                bool foundEth = false;
                bool foundWifi = false;
                for (int i = 0; i < nics.Length; i++)
                {
                    NetworkInterface n = nics[i];
                    if (n.OperationalStatus != OperationalStatus.Up) continue;
                    NetworkInterfaceType t = n.NetworkInterfaceType;
                    if (t == NetworkInterfaceType.Loopback || t == NetworkInterfaceType.Tunnel) continue;
                    string desc = (n.Description ?? "") + " " + (n.Name ?? "");
                    if (desc.IndexOf("WireGuard", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("Wintun", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("TAP-", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("vEthernet", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("Virtual", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        desc.IndexOf("Bluetooth", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        continue;
                    }
                    if (t == NetworkInterfaceType.Wireless80211)
                    {
                        foundWifi = true;
                    }
                    else if (t == NetworkInterfaceType.Ethernet || t == NetworkInterfaceType.GigabitEthernet || t == NetworkInterfaceType.FastEthernetT)
                    {
                        foundEth = true;
                    }
                }
                if (foundEth)
                {
                    connected = true;
                    isWifi = false;
                }
                else if (foundWifi)
                {
                    connected = true;
                    isWifi = true;
                }
            }
            catch { }
        }

        private static void SendWinCombo(byte key)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    keybd_event(VK_LWIN, 0, 0, UIntPtr.Zero);
                    keybd_event(key, 0, 0, UIntPtr.Zero);
                    keybd_event(key, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                    keybd_event(VK_LWIN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                }
                catch { }
            });
        }

        public static void OpenQuickSettings()
        {
            SendWinCombo(VK_A);
        }

        public static void OpenWindowsSettings(string uri)
        {
            LaunchShell(uri, null);
        }

        public static void LaunchShell(string fileName, string arguments)
        {
            if (string.IsNullOrEmpty(fileName)) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo(fileName);
                    if (!string.IsNullOrEmpty(arguments)) psi.Arguments = arguments;
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }
                catch { }
            });
        }

        public static void OpenNotificationsCalendar()
        {
            SendWinCombo(VK_N);
        }

        public static void SwitchKeyboardLayout()
        {
            SendWinCombo(VK_SPACE);
        }

        public static void OpenTrayOverflow()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    keybd_event(VK_LWIN, 0, 0, UIntPtr.Zero);
                    keybd_event(VK_B, 0, 0, UIntPtr.Zero);
                    keybd_event(VK_B, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                    keybd_event(VK_LWIN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                    Thread.Sleep(80);
                    keybd_event(VK_RETURN, 0, 0, UIntPtr.Zero);
                    keybd_event(VK_RETURN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                }
                catch { }
            });
        }

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class AudioEnumeratorCoClass { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioDevEnum
        {
            [PreserveSig] int _Enum(int flow, int mask, out IntPtr list);
            [PreserveSig] int GetDefaultEndpoint(int flow, int role, out IAudioDev dev);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioDev
        {
            [PreserveSig] int OpenInterface(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        }

        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IEndpointVol
        {
            [PreserveSig] int _S3(IntPtr cb);
            [PreserveSig] int _S4(IntPtr cb);
            [PreserveSig] int _S5(out uint count);
            [PreserveSig] int _S6(float db, ref Guid ctx);
            [PreserveSig] int SetScalar(float level, ref Guid ctx);
            [PreserveSig] int _S8(out float db);
            [PreserveSig] int GetScalar(out float level);
            [PreserveSig] int _S10(uint ch, float db, ref Guid ctx);
            [PreserveSig] int _S11(uint ch, float lvl, ref Guid ctx);
            [PreserveSig] int _S12(uint ch, out float db);
            [PreserveSig] int _S13(uint ch, out float lvl);
            [PreserveSig] int SetMuted([MarshalAs(UnmanagedType.Bool)] bool muted, ref Guid ctx);
            [PreserveSig] int GetMuted([MarshalAs(UnmanagedType.Bool)] out bool muted);
        }

        private static readonly Guid EndpointVolGuid = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");

        private static bool RunOnEndpoint(int dataFlow, int role, Action<IEndpointVol> work)
        {
            IAudioDevEnum enumerator = null;
            IAudioDev dev = null;
            IEndpointVol vol = null;
            try
            {
                enumerator = (IAudioDevEnum)(new AudioEnumeratorCoClass());
                if (enumerator.GetDefaultEndpoint(dataFlow, role, out dev) != 0 || dev == null) return false;
                Guid iid = EndpointVolGuid;
                object raw;
                if (dev.OpenInterface(ref iid, 23, IntPtr.Zero, out raw) != 0 || raw == null) return false;
                vol = raw as IEndpointVol;
                if (vol == null) return false;
                work(vol);
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (vol != null) try { Marshal.ReleaseComObject(vol); } catch { }
                if (dev != null) try { Marshal.ReleaseComObject(dev); } catch { }
                if (enumerator != null) try { Marshal.ReleaseComObject(enumerator); } catch { }
            }
        }

        private static bool RunOnEndpoint(Action<IEndpointVol> work)
        {
            return RunOnEndpoint(0, 1, work);
        }

        public static void ReadVolume(out bool available, out int percent, out bool muted)
        {
            bool ok = false;
            int pct = -1;
            bool isMuted = false;

            RunOnEndpoint(delegate(IEndpointVol v)
            {
                float scalar;
                bool m;
                if (v.GetScalar(out scalar) == 0 && v.GetMuted(out m) == 0)
                {
                    pct = (int)Math.Round(Math.Max(0f, Math.Min(1f, scalar)) * 100f);
                    isMuted = m;
                    ok = true;
                }
            });

            available = ok;
            percent = pct;
            muted = isMuted;
        }

        public static void AdjustVolume(int deltaPercent)
        {
            RunOnEndpoint(delegate(IEndpointVol v)
            {
                float scalar;
                if (v.GetScalar(out scalar) != 0) return;
                float next = Math.Max(0f, Math.Min(1f, scalar + (deltaPercent / 100f)));
                Guid ctx = Guid.Empty;
                v.SetScalar(next, ref ctx);
                if (deltaPercent > 0)
                {
                    bool m;
                    if (v.GetMuted(out m) == 0 && m)
                    {
                        v.SetMuted(false, ref ctx);
                    }
                }
            });
        }

        public static void SetVolume(int percent)
        {
            int clamped = Math.Max(0, Math.Min(100, percent));
            RunOnEndpoint(delegate(IEndpointVol v)
            {
                float next = clamped / 100f;
                Guid ctx = Guid.Empty;
                v.SetScalar(next, ref ctx);
                if (clamped > 0)
                {
                    bool m;
                    if (v.GetMuted(out m) == 0 && m)
                    {
                        v.SetMuted(false, ref ctx);
                    }
                }
            });
        }

        public static void ToggleMute()
        {
            RunOnEndpoint(delegate(IEndpointVol v)
            {
                bool m;
                if (v.GetMuted(out m) != 0) return;
                Guid ctx = Guid.Empty;
                v.SetMuted(!m, ref ctx);
            });
        }

        public static void ReadMicStatus(out bool available, out bool muted)
        {
            bool ok = false;
            bool isMuted = false;
            RunOnEndpoint(1, 0, delegate(IEndpointVol v)
            {
                bool m;
                if (v.GetMuted(out m) == 0)
                {
                    isMuted = m;
                    ok = true;
                }
            });
            available = ok;
            muted = isMuted;
        }

        public static void ToggleMicMute()
        {
            RunOnEndpoint(1, 0, delegate(IEndpointVol v)
            {
                bool m;
                if (v.GetMuted(out m) != 0) return;
                Guid ctx = Guid.Empty;
                v.SetMuted(!m, ref ctx);
            });
        }

        public static void ReadBrightness(out bool supported, out int percent)
        {
            supported = false;
            percent = -1;
            try
            {
                using (ManagementObjectSearcher s = new ManagementObjectSearcher(@"root\wmi", "SELECT CurrentBrightness FROM WmiMonitorBrightness"))
                using (ManagementObjectCollection col = s.Get())
                {
                    foreach (ManagementObject obj in col)
                    {
                        object val = obj["CurrentBrightness"];
                        if (val != null)
                        {
                            percent = Math.Max(0, Math.Min(100, Convert.ToInt32(val)));
                            supported = true;
                            break;
                        }
                    }
                }
            }
            catch { }
        }

        public static void SetBrightness(int percent)
        {
            byte target = (byte)Math.Max(0, Math.Min(100, percent));
            try
            {
                using (ManagementObjectSearcher s = new ManagementObjectSearcher(@"root\wmi", "SELECT * FROM WmiMonitorBrightnessMethods"))
                using (ManagementObjectCollection col = s.Get())
                {
                    foreach (ManagementObject obj in col)
                    {
                        obj.InvokeMethod("WmiSetBrightness", new object[] { (uint)1, target });
                        break;
                    }
                }
            }
            catch { }
        }

        public static int ReadMouseSpeed()
        {
            int speed = 10;
            try
            {
                int val = 0;
                if (SystemParametersInfoW(SPI_GETMOUSESPEED, 0, ref val, 0) && val >= 1 && val <= 20)
                {
                    speed = val;
                }
            }
            catch { }
            return speed;
        }

        public static void SetMouseSpeed(int speed)
        {
            int clamped = Math.Max(1, Math.Min(20, speed));
            try
            {
                SystemParametersInfoSetInt(SPI_SETMOUSESPEED, 0, new IntPtr(clamped), SPIF_UPDATEINIFILE | SPIF_SENDCHANGE);
            }
            catch { }
        }
    }
}
