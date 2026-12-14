using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace PiggyBar
{
    public sealed class TaskbarState
    {
        public int Alignment = 1;       // 0 = Left, 1 = Center
        public int SearchMode = 1;      // 0 = Hidden, 1 = Icon, 2 = Search Box, 3 = Icon + Label
        public bool ShowTaskView = true;
        public bool ShowWidgets = false;
        public bool AutoHide = false;
        public int CombineMode = 0;     // 0 = Always, 1 = When full, 2 = Never
        public bool EndTaskMenu = false;
    }

    public static class TaskbarManager
    {
        private const string AdvPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
        private const string DevAdvPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings";
        private const string SearchPath = @"Software\Microsoft\Windows\CurrentVersion\Search";

        private const uint ABM_GETSTATE = 0x00000004;
        private const uint ABM_SETSTATE = 0x0000000A;
        private const int ABS_AUTOHIDE = 0x0000001;
        private const uint WM_SETTINGCHANGE = 0x001A;
        private const uint SMTO_ABORTIFHUNG = 0x0002;

        private static bool _backedUpThisSession = false;
        private static string _lastBackupDir = "";
        private static bool _origAutoHide = false;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct APPBARDATA
        {
            public int cbSize;
            public IntPtr hWnd;
            public uint uCallbackMessage;
            public uint uEdge;
            public RECT rc;
            public IntPtr lParam;
        }

        [DllImport("shell32.dll")]
        private static extern UIntPtr SHAppBarMessage(uint dwMessage, ref APPBARDATA pData);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowW(string cls, string title);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SendMessageTimeoutW(
            IntPtr hWnd, uint msg, UIntPtr wParam, string lParam,
            uint fuFlags, uint uTimeout, out UIntPtr lpdwResult);

        public static string LastBackupDir { get { return _lastBackupDir; } }

        public static TaskbarState ReadState()
        {
            TaskbarState s = new TaskbarState();
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(AdvPath, false))
                {
                    if (k != null)
                    {
                        s.Alignment = ReadInt(k, "TaskbarAl", 1) == 0 ? 0 : 1;
                        s.ShowTaskView = ReadInt(k, "ShowTaskViewButton", 1) != 0;
                        s.ShowWidgets = ReadInt(k, "TaskbarDa", 0) != 0;
                        int glom = ReadInt(k, "TaskbarGlomLevel", 0);
                        s.CombineMode = (glom < 0 || glom > 2) ? 0 : glom;
                    }
                }
            }
            catch { }

            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(SearchPath, false))
                {
                    if (k != null)
                    {
                        int sm = ReadInt(k, "SearchboxTaskbarMode", 1);
                        s.SearchMode = (sm < 0 || sm > 3) ? 1 : sm;
                    }
                }
            }
            catch { }

            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(DevAdvPath, false))
                {
                    if (k != null)
                    {
                        s.EndTaskMenu = ReadInt(k, "TaskbarEndTask", 0) != 0;
                    }
                }
            }
            catch { }

            try
            {
                APPBARDATA abd = new APPBARDATA();
                abd.cbSize = Marshal.SizeOf(typeof(APPBARDATA));
                abd.hWnd = FindWindowW("Shell_TrayWnd", null);
                uint state = SHAppBarMessage(ABM_GETSTATE, ref abd).ToUInt32();
                s.AutoHide = (state & ABS_AUTOHIDE) != 0;
            }
            catch { }

            return s;
        }

        private static string ResolveBackupRoot()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
                string localBackups = Path.Combine(baseDir, "backups");
                Directory.CreateDirectory(localBackups);
                return localBackups;
            }
            catch
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(appData, "PiggyBar", "backups");
            }
        }

        public static void EnsureBackupOnce()
        {
            if (_backedUpThisSession) return;
            _backedUpThisSession = true;
            try
            {
                _origAutoHide = ReadState().AutoHide;
                string root = ResolveBackupRoot();
                string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string dir = Path.Combine(root, "TaskbarBackup_" + ts);
                Directory.CreateDirectory(dir);
                ExportRegKey(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", Path.Combine(dir, "HKCU_Explorer_Advanced.reg"));
                ExportRegKey(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Search", Path.Combine(dir, "HKCU_Search.reg"));
                try { File.WriteAllText(Path.Combine(dir, "autohide.txt"), _origAutoHide ? "1" : "0"); } catch { }
                _lastBackupDir = dir;
            }
            catch { }
        }

        private static void ExportRegKey(string key, string dst)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("reg.exe", string.Format("export \"{0}\" \"{1}\" /y", key, dst));
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                using (Process p = Process.Start(psi))
                {
                    if (p != null) p.WaitForExit(2500);
                }
            }
            catch { }
        }

        public static void BroadcastShellChange()
        {
            try
            {
                UIntPtr res;
                SendMessageTimeoutW(new IntPtr(0xFFFF), WM_SETTINGCHANGE, UIntPtr.Zero, "TraySettings", SMTO_ABORTIFHUNG, 800, out res);
                SendMessageTimeoutW(new IntPtr(0xFFFF), WM_SETTINGCHANGE, UIntPtr.Zero, "Policy", SMTO_ABORTIFHUNG, 500, out res);
            }
            catch { }
        }

        public static bool SetAlignment(int align)
        {
            EnsureBackupOnce();
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(AdvPath))
                {
                    if (k != null) k.SetValue("TaskbarAl", align == 0 ? 0 : 1, RegistryValueKind.DWord);
                }
                BroadcastShellChange();
                return true;
            }
            catch { return false; }
        }

        public static bool SetSearchMode(int mode)
        {
            EnsureBackupOnce();
            if (mode < 0 || mode > 3) mode = 1;
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(SearchPath))
                {
                    if (k != null) k.SetValue("SearchboxTaskbarMode", mode, RegistryValueKind.DWord);
                }
                BroadcastShellChange();
                return true;
            }
            catch { return false; }
        }

        public static bool SetTaskView(bool show)
        {
            EnsureBackupOnce();
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(AdvPath))
                {
                    if (k != null) k.SetValue("ShowTaskViewButton", show ? 1 : 0, RegistryValueKind.DWord);
                }
                BroadcastShellChange();
                return true;
            }
            catch { return false; }
        }

        public static bool SetWidgets(bool show)
        {
            EnsureBackupOnce();
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(AdvPath))
                {
                    if (k != null) k.SetValue("TaskbarDa", show ? 1 : 0, RegistryValueKind.DWord);
                }
                BroadcastShellChange();
                return true;
            }
            catch { return false; }
        }

        public static bool SetCombineMode(int mode)
        {
            EnsureBackupOnce();
            if (mode < 0 || mode > 2) mode = 0;
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(AdvPath))
                {
                    if (k != null) k.SetValue("TaskbarGlomLevel", mode, RegistryValueKind.DWord);
                }
                BroadcastShellChange();
                return true;
            }
            catch { return false; }
        }

        public static bool SetEndTaskMenu(bool enable)
        {
            EnsureBackupOnce();
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(DevAdvPath))
                {
                    if (k != null) k.SetValue("TaskbarEndTask", enable ? 1 : 0, RegistryValueKind.DWord);
                }
                BroadcastShellChange();
                return true;
            }
            catch { return false; }
        }

        public static bool SetAutoHide(bool autoHide)
        {
            EnsureBackupOnce();
            return SetAutoHideRaw(autoHide);
        }

        private static bool SetAutoHideRaw(bool autoHide)
        {
            try
            {
                APPBARDATA abd = new APPBARDATA();
                abd.cbSize = Marshal.SizeOf(typeof(APPBARDATA));
                abd.hWnd = FindWindowW("Shell_TrayWnd", null);
                abd.lParam = new IntPtr(autoHide ? ABS_AUTOHIDE : 0);
                SHAppBarMessage(ABM_SETSTATE, ref abd);
                return true;
            }
            catch { return false; }
        }

        public static bool RestoreLastBackup()
        {
            try
            {
                string dir = _lastBackupDir;
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                {
                    string root = ResolveBackupRoot();
                    if (!Directory.Exists(root)) return false;
                    string[] dirs = Directory.GetDirectories(root, "TaskbarBackup_*");
                    if (dirs == null || dirs.Length == 0)
                    {
                        dirs = Directory.GetDirectories(root, "TaskbarWorkshop_*");
                    }
                    if (dirs == null || dirs.Length == 0) return false;
                    Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
                    dir = dirs[dirs.Length - 1];
                }
                ImportRegIfExists(Path.Combine(dir, "HKCU_Explorer_Advanced.reg"));
                ImportRegIfExists(Path.Combine(dir, "HKCU_Search.reg"));
                string ahFile = Path.Combine(dir, "autohide.txt");
                if (File.Exists(ahFile))
                {
                    string ahVal = File.ReadAllText(ahFile).Trim();
                    SetAutoHideRaw(ahVal == "1");
                }
                BroadcastShellChange();
                return true;
            }
            catch { return false; }
        }

        private static void ImportRegIfExists(string path)
        {
            if (!File.Exists(path)) return;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("reg.exe", string.Format("import \"{0}\"", path));
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                using (Process p = Process.Start(psi))
                {
                    if (p != null) p.WaitForExit(3000);
                }
            }
            catch { }
        }

        public static void ResetWindowsDefaults()
        {
            EnsureBackupOnce();
            SetAlignment(1);
            SetSearchMode(2);
            SetTaskView(true);
            SetCombineMode(0);
            SetAutoHide(false);
        }

        public static void OpenWindowsTaskbarSettings()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("ms-settings:taskbar");
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch { }
        }

        public static void RestartExplorer()
        {
            try
            {
                Process[] exps = Process.GetProcessesByName("explorer");
                for (int i = 0; i < exps.Length; i++)
                {
                    try { exps[i].Kill(); } catch { }
                    try { exps[i].Dispose(); } catch { }
                }
                // Wait briefly — Windows Winlogon usually respawns explorer.exe automatically.
                // Only launch manually if it did not auto-restart, preventing an unwanted File Explorer window.
                System.Threading.Thread.Sleep(750);
                if (Process.GetProcessesByName("explorer").Length == 0)
                {
                    Process.Start("explorer.exe");
                }
            }
            catch { }
        }

        private static int ReadInt(RegistryKey k, string name, int def)
        {
            object v = k.GetValue(name);
            if (v is int) return (int)v;
            int parsed;
            if (v != null && int.TryParse(v.ToString(), out parsed)) return parsed;
            return def;
        }
    }
}
