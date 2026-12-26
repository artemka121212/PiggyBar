using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Win32;

namespace PiggyBar
{
    public enum BarStyle
    {
        Wave = 0,
        Led = 1,
        Bars = 2,
        Digits = 3,
        Pixel = 4,
        Gauge = 5,
        Matrix = 6,
        Rings = 7,
        Dual = 8,
        Pulse = 9,
        Speedo = 10
    }

    public enum BarPosition
    {
        Taskbar = 0,
        AboveTaskbar = 1,
        Top = 2,
        Right = 3
    }

    public enum WorkshopSkin
    {
        Toybox = 0,
        Comic = 1,
        Pixel = 2,
        Dark = 3
    }

    public enum PigCharacter
    {
        Pinky = 0,
        Boar = 1,
        Cyber = 2,
        Goldie = 3,
        Family = 4,
        Ginger = 5,
        Tuxedo = 6,
        Corgi = 7,
        Husky = 8,
        Fox = 9,
        Bunny = 10,
        Duck = 11
    }

    public sealed class AppSettings
    {
        private const string RegPath = @"Software\PiggyBar";
        private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunName = "PiggyBar";

        public const int StyleCount = 11;
        public const string DefaultModuleOrder = "tree,pet,cpu,ram,gpu,temp,net,ping,vpn,devices,battery,volume,tray";
        public static readonly string[] AllModuleIds = new string[]
        {
            "tree", "pet", "cpu", "ram", "gpu", "temp", "net", "ping", "vpn", "devices", "battery", "volume", "tray"
        };

        public BarStyle Style = BarStyle.Speedo;
        public ColorTheme Theme = ColorTheme.Classic;
        public WorkshopSkin Skin = WorkshopSkin.Toybox;
        public PigCharacter Pig = PigCharacter.Pinky;
        public bool ShowPig = true;
        public bool ShowCpu = true;
        public bool ShowRam = true;
        public bool ShowGpu = true;
        public bool ShowTemps = true;
        public bool ShowNet = false;
        public bool ShowPing = false;
        public bool ShowVpn = true;
        public bool ShowDevices = true;
        public bool ShowBattery = true;
        public bool ShowVolume = true;
        public bool FullTrayMode = true;
        public BarPosition Position = BarPosition.Taskbar;
        public bool AboveTaskbar
        {
            get { return Position == BarPosition.AboveTaskbar; }
            set { Position = value ? BarPosition.AboveTaskbar : BarPosition.Taskbar; }
        }
        public bool ShowPillBg = false;
        public bool NewYearMode = true;
        public string Language = "en";
        public string ModuleOrder = DefaultModuleOrder;
        public int ModuleGap = 13;
        public int TaskbarOffset = 0;
        public int FloatStretch = 0;
        public int BarScalePct = 100;
        public int OinkCount = 0;
        public bool AutoCheckUpdates = true;
        public string SkippedVersion = "";
        public long LastUpdateCheckUtcTicks = 0;

        public string[] GetOrderedModules()
        {
            System.Collections.Generic.List<string> result = new System.Collections.Generic.List<string>();
            System.Collections.Generic.HashSet<string> seen = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(ModuleOrder))
            {
                string[] parts = ModuleOrder.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < parts.Length; i++)
                {
                    string id = parts[i].Trim().ToLowerInvariant();
                    for (int j = 0; j < AllModuleIds.Length; j++)
                    {
                        if (AllModuleIds[j] == id && seen.Add(id))
                        {
                            result.Add(id);
                            break;
                        }
                    }
                }
            }
            for (int j = 0; j < AllModuleIds.Length; j++)
            {
                string missing = AllModuleIds[j];
                if (seen.Add(missing))
                {
                    if (missing == "temp")
                    {
                        int gpuIdx = result.IndexOf("gpu");
                        int trayIdx = result.IndexOf("tray");
                        if (gpuIdx >= 0) result.Insert(gpuIdx + 1, missing);
                        else if (trayIdx >= 0) result.Insert(trayIdx, missing);
                        else result.Add(missing);
                    }
                    else
                    {
                        result.Add(missing);
                    }
                }
            }
            return result.ToArray();
        }

        public bool IsModuleEnabled(string id)
        {
            switch (id)
            {
                case "tree": return NewYearMode;
                case "pet": return ShowPig;
                case "cpu": return ShowCpu;
                case "ram": return ShowRam;
                case "gpu": return ShowGpu;
                case "temp": return ShowTemps;
                case "net": return ShowNet;
                case "ping": return ShowPing;
                case "vpn": return ShowVpn;
                case "devices": return ShowDevices;
                case "battery": return ShowBattery;
                case "volume": return ShowVolume;
                case "tray": return FullTrayMode;
                default: return false;
            }
        }

        public void SetModuleEnabled(string id, bool enabled)
        {
            switch (id)
            {
                case "tree": NewYearMode = enabled; break;
                case "pet": ShowPig = enabled; break;
                case "cpu": ShowCpu = enabled; break;
                case "ram": ShowRam = enabled; break;
                case "gpu": ShowGpu = enabled; break;
                case "temp": ShowTemps = enabled; break;
                case "net": ShowNet = enabled; break;
                case "ping": ShowPing = enabled; break;
                case "vpn": ShowVpn = enabled; break;
                case "devices": ShowDevices = enabled; break;
                case "battery": ShowBattery = enabled; break;
                case "volume": ShowVolume = enabled; break;
                case "tray": FullTrayMode = enabled; break;
            }
        }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RegPath, false))
                {
                    if (k != null)
                    {
                        s.Style = (BarStyle)Clamp(ReadInt(k, "Style", (int)BarStyle.Speedo), 0, StyleCount - 1);
                        s.Theme = (ColorTheme)Clamp(ReadInt(k, "Theme", 0), 0, Themes.ThemeCount - 1);
                        s.Skin = (WorkshopSkin)Clamp(ReadInt(k, "WorkshopSkin", 0), 0, 3);
                        s.Pig = (PigCharacter)Clamp(ReadInt(k, "Pig", 0), 0, 11);
                        s.ShowPig = ReadInt(k, "ShowPig", 1) != 0;
                        s.ShowCpu = ReadInt(k, "ShowCpu", 1) != 0;
                        s.ShowRam = ReadInt(k, "ShowRam", 1) != 0;
                        s.ShowGpu = ReadInt(k, "ShowGpu", 1) != 0;
                        s.ShowTemps = ReadInt(k, "ShowTemps", 1) != 0;
                        s.ShowNet = ReadInt(k, "ShowNet", 0) != 0;
                        s.ShowPing = ReadInt(k, "ShowPing", 0) != 0;
                        s.ShowVpn = ReadInt(k, "ShowVpn", 1) != 0;
                        s.ShowDevices = ReadInt(k, "ShowDevices", 1) != 0;
                        s.ShowBattery = ReadInt(k, "ShowBattery", 1) != 0;
                        s.ShowVolume = ReadInt(k, "ShowVolume", 1) != 0;
                        s.FullTrayMode = ReadInt(k, "FullTrayMode", 1) != 0;
                        object posObj = k.GetValue("BarPosition");
                        if (posObj != null)
                        {
                            s.Position = (BarPosition)Clamp(ReadInt(k, "BarPosition", 0), 0, 3);
                        }
                        else
                        {
                            s.Position = (ReadInt(k, "AboveTaskbar", 0) != 0) ? BarPosition.AboveTaskbar : BarPosition.Taskbar;
                        }
                        s.ShowPillBg = ReadInt(k, "ShowPillBg", 0) != 0;
                        s.NewYearMode = ReadInt(k, "NewYearMode", 1) != 0;
                        object langObj = k.GetValue("Language");
                        if (langObj != null)
                        {
                            s.Language = Localization.NormalizeCode(langObj.ToString());
                        }
                        object ordObj = k.GetValue("ModuleOrder");
                        if (ordObj != null && !string.IsNullOrEmpty(ordObj.ToString()))
                        {
                            s.ModuleOrder = ordObj.ToString();
                        }
                        s.ModuleGap = Clamp(ReadInt(k, "ModuleGap", 13), 4, 28);
                        s.TaskbarOffset = Clamp(ReadInt(k, "TaskbarOffset", 0), -1200, 1200);
                        s.FloatStretch = Clamp(ReadInt(k, "FloatStretch", 0), 0, 2400);
                        s.BarScalePct = Clamp(ReadInt(k, "BarScalePct", 100), 80, 140);
                        s.OinkCount = ReadInt(k, "OinkCount", 0);
                        s.AutoCheckUpdates = ReadInt(k, "AutoCheckUpdates", 1) != 0;
                        object skipObj = k.GetValue("SkippedVersion");
                        if (skipObj != null) s.SkippedVersion = skipObj.ToString().Trim();
                        object chkObj = k.GetValue("LastUpdateCheckUtc");
                        if (chkObj != null)
                        {
                            long ticks;
                            if (long.TryParse(chkObj.ToString(), out ticks) && ticks > 0)
                                s.LastUpdateCheckUtcTicks = ticks;
                        }
                    }
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RegPath))
                {
                    if (k != null)
                    {
                        k.SetValue("Style", (int)Style, RegistryValueKind.DWord);
                        k.SetValue("Theme", (int)Theme, RegistryValueKind.DWord);
                        k.SetValue("WorkshopSkin", (int)Skin, RegistryValueKind.DWord);
                        k.SetValue("Pig", (int)Pig, RegistryValueKind.DWord);
                        k.SetValue("ShowPig", ShowPig ? 1 : 0, RegistryValueKind.DWord);
                        k.SetValue("ShowCpu", ShowCpu ? 1 : 0, RegistryValueKind.DWord);
                        k.SetValue("ShowRam", ShowRam ? 1 : 0, RegistryValueKind.DWord);
                        k.SetValue("ShowGpu", ShowGpu ? 1 : 0, RegistryValueKind.DWord);
                        k.SetValue("ShowTemps", ShowTemps ? 1 : 0, RegistryValueKind.DWord);
                        k.SetValue("ShowNet", ShowNet ? 1 : 0, RegistryValueKind.DWord);
                        k.SetValue("ShowPing", ShowPing ? 1 : 0, RegistryValueKind.DWord);
                        k.SetValue("ShowVpn", ShowVpn ? 1 : 0, RegistryValueKind.DWord);
                        k.SetValue("ShowDevices", ShowDevices ? 1 : 0, RegistryValueKind.DWord);
                        k.SetValue("ShowBattery", ShowBattery ? 1 : 0, RegistryValueKind.DWord);
                        k.SetValue("ShowVolume", ShowVolume ? 1 : 0, RegistryValueKind.DWord);
                        k.SetValue("FullTrayMode", FullTrayMode ? 1 : 0, RegistryValueKind.DWord);
                        k.SetValue("BarPosition", (int)Position, RegistryValueKind.DWord);
                        k.SetValue("AboveTaskbar", (Position == BarPosition.AboveTaskbar) ? 1 : 0, RegistryValueKind.DWord);
                        k.SetValue("ShowPillBg", ShowPillBg ? 1 : 0, RegistryValueKind.DWord);
                        k.SetValue("NewYearMode", NewYearMode ? 1 : 0, RegistryValueKind.DWord);
                        k.SetValue("Language", Localization.NormalizeCode(Language), RegistryValueKind.String);
                        k.SetValue("ModuleOrder", string.Join(",", GetOrderedModules()), RegistryValueKind.String);
                        k.SetValue("ModuleGap", ModuleGap, RegistryValueKind.DWord);
                        k.SetValue("TaskbarOffset", TaskbarOffset, RegistryValueKind.DWord);
                        k.SetValue("FloatStretch", FloatStretch, RegistryValueKind.DWord);
                        k.SetValue("BarScalePct", BarScalePct, RegistryValueKind.DWord);
                        k.SetValue("OinkCount", OinkCount, RegistryValueKind.DWord);
                        k.SetValue("AutoCheckUpdates", AutoCheckUpdates ? 1 : 0, RegistryValueKind.DWord);
                        k.SetValue("SkippedVersion", SkippedVersion ?? "", RegistryValueKind.String);
                        k.SetValue("LastUpdateCheckUtc", LastUpdateCheckUtcTicks.ToString(), RegistryValueKind.String);
                    }
                }
            }
            catch { }
        }

        public static bool IsAutostartEnabled()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunPath, false))
                {
                    if (k == null) return false;
                    object v = k.GetValue(RunName);
                    return v != null && !string.IsNullOrEmpty(v.ToString());
                }
            }
            catch { return false; }
        }

        public static void SetAutostart(bool enable, string exePath)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunPath))
                {
                    if (k == null) return;
                    if (enable)
                    {
                        k.SetValue(RunName, "\"" + exePath + "\"", RegistryValueKind.String);
                    }
                    else
                    {
                        if (k.GetValue(RunName) != null)
                            k.DeleteValue(RunName, false);
                    }
                }
            }
            catch { }
        }

        private static string DetectDefaultLanguage()
        {
            try
            {
                string iso = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                if (!string.IsNullOrEmpty(iso))
                {
                    return Localization.NormalizeCode(iso);
                }
            }
            catch { }
            return "en";
        }

        private static int ReadInt(RegistryKey k, string name, int def)
        {
            object v = k.GetValue(name);
            if (v is int) return (int)v;
            int parsed;
            if (v != null && int.TryParse(v.ToString(), out parsed)) return parsed;
            return def;
        }

        private static int Clamp(int v, int lo, int hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }
    }
}
