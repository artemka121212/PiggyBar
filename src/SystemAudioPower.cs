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

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

        [DllImport("user32.dll")]
        private static extern IntPtr GetKeyboardLayout(uint idThread);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowW(string cls, string title);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowExW(IntPtr parent, IntPtr after, string cls, string title);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SystemParametersInfoW(uint uiAction, uint uiParam, ref int pvParam, uint fWinIni);

        [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
        private static extern bool SystemParametersInfoSetInt(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);

        private const uint SPI_GETMOUSESPEED = 0x0070;
        private const uint SPI_SETMOUSESPEED = 0x0071;
        private const uint SPIF_UPDATEINIFILE = 0x01;
        private const uint SPIF_SENDCHANGE = 0x02;
        private const uint BM_CLICK = 0x00F5;
        private const int DWMWA_CLOAKED = 14;

        private const byte VK_LWIN = 0x5B;
        private const byte VK_SPACE = 0x20;
        private const byte VK_RETURN = 0x0D;
        private const byte VK_A = 0x41;
        private const byte VK_B = 0x42;
        private const byte VK_N = 0x4E;
        private const uint KEYEVENTF_KEYUP = 0x0002;

        private static int _trayOverflowBusy = 0;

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

        public static bool IsTrayOverflowOpen()
        {
            try
            {
                string[] classes = new string[] { "TopLevelWindowForOverflowXamlIsland", "NotifyIconOverflowWindow" };
                for (int i = 0; i < classes.Length; i++)
                {
                    IntPtr h = FindWindowW(classes[i], null);
                    if (h != IntPtr.Zero && IsWindowVisible(h))
                    {
                        int cloaked = 0;
                        bool uncloaked = true;
                        try
                        {
                            if (DwmGetWindowAttribute(h, DWMWA_CLOAKED, out cloaked, 4) == 0 && cloaked != 0)
                            {
                                uncloaked = false;
                            }
                        }
                        catch { }
                        if (uncloaked) return true;
                    }
                }
            }
            catch { }
            return false;
        }

        public static void OpenTrayOverflow()
        {
            if (Interlocked.CompareExchange(ref _trayOverflowBusy, 1, 0) != 0) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (TryInvokeTrayChevronViaUia()) return;
                    if (TryClickClassicTrayChevron()) return;
                    TryOpenTrayOverflowViaKeyboard();
                }
                catch { }
                finally
                {
                    Interlocked.Exchange(ref _trayOverflowBusy, 0);
                }
            });
        }

        [ComImport, Guid("FF48DBA4-60EF-4201-AA87-54103EEF594E")]
        private class CUIAutomationCoClass { }

        [ComImport, Guid("352FFBA8-0973-437C-A61F-F64CAFD81DF9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IUiaCondition { }

        [ComImport, Guid("FB377FBE-8EA6-46D5-9C73-6499642D3059"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IUiaInvokePattern
        {
            [PreserveSig] int Invoke();
        }

        [ComImport, Guid("14314595-B4BC-4055-95F2-58F2E42C9855"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IUiaElementArray
        {
            [PreserveSig] int get_Length(out int length);
            [PreserveSig] int GetElement(int index, out IUiaElement element);
        }

        [ComImport, Guid("4042C624-389C-4AFC-A630-9DF854A541FC"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IUiaTreeWalker
        {
            [PreserveSig] int GetParentElement(IUiaElement element, out IUiaElement parent);
            [PreserveSig] int GetFirstChildElement(IUiaElement element, out IUiaElement first);
            [PreserveSig] int GetLastChildElement(IUiaElement element, out IUiaElement last);
            [PreserveSig] int GetNextSiblingElement(IUiaElement element, out IUiaElement next);
        }

        [ComImport, Guid("D22108AA-8AC5-49A5-837B-37BBB3D7591E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IUiaElement
        {
            [PreserveSig] int SetFocus();
            [PreserveSig] int GetRuntimeId(out IntPtr runtimeId);
            [PreserveSig] int FindFirst(int scope, IUiaCondition condition, out IUiaElement found);
            [PreserveSig] int FindAll(int scope, IUiaCondition condition, out IUiaElementArray found);
            [PreserveSig] int _S7(int scope, IUiaCondition c, IntPtr cr, out IUiaElement f);
            [PreserveSig] int _S8(int scope, IUiaCondition c, IntPtr cr, out IUiaElementArray f);
            [PreserveSig] int _S9(IntPtr cr, out IUiaElement u);
            [PreserveSig] int _S10(int pid, out object val);
            [PreserveSig] int _S11(int pid, int ign, out object val);
            [PreserveSig] int _S12(int pid, out object val);
            [PreserveSig] int _S13(int pid, int ign, out object val);
            [PreserveSig] int _S14(int patId, ref Guid riid, out IntPtr obj);
            [PreserveSig] int _S15(int patId, ref Guid riid, out IntPtr obj);
            [PreserveSig] int GetCurrentPattern(int patternId, [MarshalAs(UnmanagedType.IUnknown)] out object patternObj);
            [PreserveSig] int _S17(int patId, [MarshalAs(UnmanagedType.IUnknown)] out object patternObj);
            [PreserveSig] int _S18(out IUiaElement parent);
            [PreserveSig] int _S19(out IUiaElementArray children);
            [PreserveSig] int _S20(out int pid);
            [PreserveSig] int get_CurrentControlType(out int controlType);
            [PreserveSig] int _S22([MarshalAs(UnmanagedType.BStr)] out string lct);
            [PreserveSig] int get_CurrentName([MarshalAs(UnmanagedType.BStr)] out string name);
            [PreserveSig] int _S24([MarshalAs(UnmanagedType.BStr)] out string acc);
            [PreserveSig] int _S25([MarshalAs(UnmanagedType.BStr)] out string ak);
            [PreserveSig] int _S26(out int focus);
            [PreserveSig] int _S27(out int focusable);
            [PreserveSig] int _S28(out int enabled);
            [PreserveSig] int get_CurrentAutomationId([MarshalAs(UnmanagedType.BStr)] out string aid);
            [PreserveSig] int get_CurrentClassName([MarshalAs(UnmanagedType.BStr)] out string cls);
            [PreserveSig] int _S31([MarshalAs(UnmanagedType.BStr)] out string ht);
            [PreserveSig] int _S32(out int cult);
            [PreserveSig] int _S33(out int ctrl);
            [PreserveSig] int _S34(out int cont);
            [PreserveSig] int _S35(out int pwd);
            [PreserveSig] int _S36(out IntPtr hwnd);
            [PreserveSig] int _S37([MarshalAs(UnmanagedType.BStr)] out string it);
            [PreserveSig] int _S38(out int off);
            [PreserveSig] int _S39(out int ori);
            [PreserveSig] int _S40([MarshalAs(UnmanagedType.BStr)] out string fw);
            [PreserveSig] int _S41(out int req);
            [PreserveSig] int _S42([MarshalAs(UnmanagedType.BStr)] out string st);
            [PreserveSig] int get_CurrentBoundingRectangle(out RECT rect);
        }

        [ComImport, Guid("30CBE57D-D9D0-452A-AB13-7AC5AC4825EE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IUiaAutomation
        {
            [PreserveSig] int _S3(IUiaElement a, IUiaElement b, out int same);
            [PreserveSig] int _S4(IntPtr a, IntPtr b, out int same);
            [PreserveSig] int _S5(out IUiaElement root);
            [PreserveSig] int ElementFromHandle(IntPtr hwnd, out IUiaElement element);
            [PreserveSig] int _S7(long pt, out IUiaElement el);
            [PreserveSig] int _S8(out IUiaElement el);
            [PreserveSig] int _S9(IntPtr cr, out IUiaElement el);
            [PreserveSig] int _S10(IntPtr h, IntPtr cr, out IUiaElement el);
            [PreserveSig] int _S11(long pt, IntPtr cr, out IUiaElement el);
            [PreserveSig] int _S12(IntPtr cr, out IUiaElement el);
            [PreserveSig] int _S13(IUiaCondition c, out IUiaTreeWalker w);
            [PreserveSig] int _S14(out IUiaTreeWalker w);
            [PreserveSig] int _S15(out IUiaTreeWalker w);
            [PreserveSig] int get_RawViewWalker(out IUiaTreeWalker walker);
            [PreserveSig] int _S17(out IUiaCondition c);
            [PreserveSig] int _S18(out IUiaCondition c);
            [PreserveSig] int _S19(out IUiaCondition c);
            [PreserveSig] int _S20(out IntPtr cr);
            [PreserveSig] int CreateTrueCondition(out IUiaCondition cond);
            [PreserveSig] int _S22(out IUiaCondition cond);
            [PreserveSig] int CreatePropertyCondition(int propertyId, [MarshalAs(UnmanagedType.Struct)] object value, out IUiaCondition cond);
            [PreserveSig] int _S24(int pid, [MarshalAs(UnmanagedType.Struct)] object val, int flags, out IUiaCondition cond);
            [PreserveSig] int CreateAndCondition(IUiaCondition c1, IUiaCondition c2, out IUiaCondition cond);
        }

        private static void SafeReleaseCom(object obj)
        {
            if (obj != null)
            {
                try { Marshal.ReleaseComObject(obj); } catch { }
            }
        }

        private static bool IsChevronGlyph(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                int c = (int)text[i];
                if (c == 0xE971 || c == 0xE972 || c == 0xE973 || c == 0xE974 ||
                    c == 0xE70E || c == 0xE70D || c == 0xE010 || c == 0xE011 ||
                    c == 0xF08D || c == 0xF08E)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsChevronName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string[] tokens = new string[]
            {
                "hidden icons", "скрытые значки", "приховані значки", "схаваныя значкі",
                "ausgeblendete", "icônes cachées", "iconos ocultos", "ícones ocultos",
                "ukryte ikony", "隐藏的图标", "隱藏的圖示", "隠れている", "숨겨진 아이콘"
            };
            for (int i = 0; i < tokens.Length; i++)
            {
                if (name.IndexOf(tokens[i], StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        private static bool ContainsChevronGlyph(IUiaTreeWalker walker, IUiaElement parent, int depth, ref int visited)
        {
            if (walker == null || parent == null || depth > 4 || visited >= 24) return false;
            IUiaElement ch = null;
            if (walker.GetFirstChildElement(parent, out ch) != 0 || ch == null) return false;
            while (ch != null && visited < 24)
            {
                visited++;
                bool hit = false;
                try
                {
                    string cn;
                    if (ch.get_CurrentName(out cn) == 0 && IsChevronGlyph(cn))
                    {
                        hit = true;
                    }
                    else if (depth < 4 && ContainsChevronGlyph(walker, ch, depth + 1, ref visited))
                    {
                        hit = true;
                    }
                }
                catch { }

                IUiaElement next = null;
                if (!hit)
                {
                    try { walker.GetNextSiblingElement(ch, out next); } catch { next = null; }
                }
                SafeReleaseCom(ch);
                ch = next;
                if (hit)
                {
                    SafeReleaseCom(ch);
                    return true;
                }
            }
            SafeReleaseCom(ch);
            return false;
        }

        private static int SafeGetWindowDpi(IntPtr hwnd)
        {
            try
            {
                uint d = GetDpiForWindow(hwnd);
                if (d >= 96) return (int)d;
            }
            catch { }
            return 96;
        }

        private static bool TryInvokeTrayChevronViaUia()
        {
            IntPtr tb = FindWindowW("Shell_TrayWnd", null);
            if (tb == IntPtr.Zero) return false;

            IUiaAutomation uia = null;
            IUiaElement root = null;
            IUiaCondition btnCond = null;
            IUiaElementArray arr = null;
            IUiaTreeWalker walker = null;
            IUiaElement bestByGlyph = null;
            IUiaElement bestByName = null;
            IUiaElement bestByPos = null;
            try
            {
                uia = (IUiaAutomation)(new CUIAutomationCoClass());
                if (uia.ElementFromHandle(tb, out root) != 0 || root == null) return false;
                if (uia.CreatePropertyCondition(30003, 50000, out btnCond) != 0 || btnCond == null) return false;
                if (root.FindAll(4, btnCond, out arr) != 0 || arr == null) return false;
                uia.get_RawViewWalker(out walker);

                int len = 0;
                arr.get_Length(out len);

                int dpi = SafeGetWindowDpi(tb);
                int maxChevronW = Math.Max(56, (int)Math.Round(52.0 * dpi / 96.0));
                int edgeTol = Math.Max(24, (int)Math.Round(24.0 * dpi / 96.0));

                RECT trayRect = new RECT();
                IntPtr trayNotify = FindWindowExW(tb, IntPtr.Zero, "TrayNotifyWnd", null);
                bool hasTrayRect = (trayNotify != IntPtr.Zero && GetWindowRect(trayNotify, out trayRect));
                int bestPosDelta = int.MaxValue;

                for (int i = 0; i < len; i++)
                {
                    IUiaElement el = null;
                    if (arr.GetElement(i, out el) != 0 || el == null) continue;
                    bool keep = false;
                    try
                    {
                        string aid = null;
                        string cls = null;
                        string name = null;
                        el.get_CurrentAutomationId(out aid);
                        el.get_CurrentClassName(out cls);
                        el.get_CurrentName(out name);

                        bool isClassicChevron = string.Equals(aid, "1502", StringComparison.OrdinalIgnoreCase);
                        bool isSysTray = string.Equals(aid, "SystemTrayIcon", StringComparison.OrdinalIgnoreCase);
                        if (!isSysTray && !isClassicChevron) continue;

                        if (isClassicChevron)
                        {
                            if (bestByGlyph == null)
                            {
                                bestByGlyph = el;
                                keep = true;
                            }
                            continue;
                        }

                        int visited = 0;
                        if (bestByGlyph == null && (IsChevronGlyph(name) || ContainsChevronGlyph(walker, el, 0, ref visited)))
                        {
                            bestByGlyph = el;
                            keep = true;
                            continue;
                        }

                        if (bestByName == null && IsChevronName(name))
                        {
                            bestByName = el;
                            keep = true;
                            continue;
                        }

                        if (string.Equals(cls, "SystemTray.NormalButton", StringComparison.OrdinalIgnoreCase))
                        {
                            RECT rc;
                            if (el.get_CurrentBoundingRectangle(out rc) == 0)
                            {
                                int w = rc.Right - rc.Left;
                                if (w > 0 && w <= maxChevronW)
                                {
                                    int delta = hasTrayRect
                                        ? Math.Min(Math.Abs(rc.Left - trayRect.Left), Math.Abs(rc.Right - trayRect.Right))
                                        : rc.Left;
                                    if ((!hasTrayRect || delta <= edgeTol) && delta < bestPosDelta)
                                    {
                                        SafeReleaseCom(bestByPos);
                                        bestByPos = el;
                                        bestPosDelta = delta;
                                        keep = true;
                                    }
                                }
                            }
                        }
                    }
                    finally
                    {
                        if (!keep) SafeReleaseCom(el);
                    }
                }

                IUiaElement target = bestByGlyph ?? bestByName ?? bestByPos;
                if (target == null) return false;

                object patObj;
                if (target.GetCurrentPattern(10000, out patObj) == 0 && patObj != null)
                {
                    try
                    {
                        IUiaInvokePattern inv = patObj as IUiaInvokePattern;
                        if (inv != null && inv.Invoke() == 0)
                        {
                            return true;
                        }
                    }
                    finally
                    {
                        SafeReleaseCom(patObj);
                    }
                }
                return false;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (bestByPos != null && !object.ReferenceEquals(bestByPos, bestByGlyph) && !object.ReferenceEquals(bestByPos, bestByName))
                    SafeReleaseCom(bestByPos);
                if (bestByName != null && !object.ReferenceEquals(bestByName, bestByGlyph))
                    SafeReleaseCom(bestByName);
                SafeReleaseCom(bestByGlyph);
                SafeReleaseCom(walker);
                SafeReleaseCom(arr);
                SafeReleaseCom(btnCond);
                SafeReleaseCom(root);
                SafeReleaseCom(uia);
            }
        }

        private static bool TryClickClassicTrayChevron()
        {
            try
            {
                IntPtr tb = FindWindowW("Shell_TrayWnd", null);
                if (tb == IntPtr.Zero) return false;
                IntPtr tray = FindWindowExW(tb, IntPtr.Zero, "TrayNotifyWnd", null);
                if (tray == IntPtr.Zero) return false;
                IntPtr btn = FindWindowExW(tray, IntPtr.Zero, "Button", null);
                if (btn == IntPtr.Zero) return false;
                return PostMessageW(btn, BM_CLICK, IntPtr.Zero, IntPtr.Zero);
            }
            catch
            {
                return false;
            }
        }

        private static void TryOpenTrayOverflowViaKeyboard()
        {
            try
            {
                IntPtr tb = FindWindowW("Shell_TrayWnd", null);
                keybd_event(VK_LWIN, 0, 0, UIntPtr.Zero);
                keybd_event(VK_B, 0, 0, UIntPtr.Zero);
                keybd_event(VK_B, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                keybd_event(VK_LWIN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);

                bool trayFocused = false;
                for (int i = 0; i < 10; i++)
                {
                    Thread.Sleep(25);
                    if (tb != IntPtr.Zero && GetForegroundWindow() == tb)
                    {
                        trayFocused = true;
                        if (i >= 3) break;
                    }
                }
                if (!trayFocused) return;

                keybd_event(VK_RETURN, 0, 0, UIntPtr.Zero);
                keybd_event(VK_RETURN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            }
            catch { }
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
