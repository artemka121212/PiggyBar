using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PiggyBar
{
    internal static class Program
    {
        private const string MutexName = @"Local\PiggyBar_SingleInstance_v1";
        private const string HostTitle = "PiggyBar_HiddenHost_Window";
        private const string OpenTaskbarTabMsgName = "PiggyBar_OpenTaskbarTab_v1";
        private const string QuitMsgName = "PiggyBar_Quit_v1";
        private const int WM_CLOSE = 0x0010;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowW(string cls, string title);

        [DllImport("user32.dll")]
        private static extern bool PostMessageW(IntPtr hWnd, int msg, IntPtr wp, IntPtr lp);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint RegisterWindowMessageW(string lpString);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

        [DllImport("user32.dll")]
        private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private const int VK_LBUTTON = 0x01;
        private const int VK_RBUTTON = 0x02;

        private static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);

        [STAThread]
        private static void Main(string[] args)
        {
            try { SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2); } catch { }

            uint wmOpenTaskbarTab = RegisterWindowMessageW(OpenTaskbarTabMsgName);
            uint wmQuit = RegisterWindowMessageW(QuitMsgName);

            bool openFlyoutOnStart = false;
            int startTab = 0;

            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "--quit", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(args[i], "/quit", StringComparison.OrdinalIgnoreCase))
                {
                    IntPtr existing = FindWindowW(null, HostTitle);
                    if (existing != IntPtr.Zero)
                    {
                        if (wmQuit != 0) PostMessageW(existing, (int)wmQuit, IntPtr.Zero, IntPtr.Zero);
                        PostMessageW(existing, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    }
                    return;
                }
                if (string.Equals(args[i], "--taskbar", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(args[i], "--workshop", StringComparison.OrdinalIgnoreCase))
                {
                    openFlyoutOnStart = true;
                    startTab = 1;
                }
                else if (string.Equals(args[i], "--studio", StringComparison.OrdinalIgnoreCase))
                {
                    openFlyoutOnStart = true;
                    startTab = 0;
                }
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    if (openFlyoutOnStart && wmOpenTaskbarTab != 0)
                    {
                        IntPtr existing = FindWindowW(null, HostTitle);
                        if (existing != IntPtr.Zero)
                        {
                            PostMessageW(existing, (int)wmOpenTaskbarTab, new IntPtr(startTab), IntPtr.Zero);
                        }
                    }
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (PiggyBarHost host = new PiggyBarHost(wmOpenTaskbarTab, wmQuit, openFlyoutOnStart, startTab))
                {
                    Application.Run(host);
                }
            }
        }

        private sealed class PiggyBarHost : Form
        {
            private readonly uint _wmTaskbarCreated;
            private readonly uint _wmOpenFlyout;
            private readonly uint _wmQuit;
            private readonly bool _openFlyoutOnStart;
            private readonly int _startTab;
            private readonly AppSettings _settings;
            private readonly TelemetryService _telemetry;
            private readonly TaskbarWidget _widget;
            private readonly FlyoutStudio _flyout;
            private readonly QuickFlyout _quickFlyout;
            private readonly NotifyIcon _trayIcon;
            private ContextMenuStrip _menu;
            private ContextMenuStrip _stdMenu;
            private ContextMenuStrip _activePopupMenu;
            private string _menuLang = "";
            private readonly System.Windows.Forms.Timer _animTimer;
            private readonly System.Windows.Forms.Timer _guardTimer;
            private readonly System.Windows.Forms.Timer _updateStartupTimer;

            private int _animTick = 0;
            private int _guardTicks = 0;
            private int _petTicksRemaining = 0;
            private int _petPhase = 0;
            private Icon _currentIcon;
            private DateTime _menuOpenedAt = DateTime.MinValue;
            private bool _updateCheckBusy = false;
            private UpdateReleaseInfo _availableUpdate = null;
            private UpdatePromptForm _updateDialog = null;

            public PiggyBarHost(uint wmOpenFlyout, uint wmQuit, bool openFlyoutOnStart, int startTab)
            {
                Text = HostTitle;
                ShowInTaskbar = false;
                FormBorderStyle = FormBorderStyle.FixedToolWindow;
                WindowState = FormWindowState.Minimized;
                Opacity = 0;
                Size = new Size(1, 1);

                _wmTaskbarCreated = RegisterWindowMessageW("TaskbarCreated");
                _wmOpenFlyout = wmOpenFlyout;
                _wmQuit = wmQuit;
                _openFlyoutOnStart = openFlyoutOnStart;
                _startTab = startTab;
                _settings = AppSettings.Load();
                _telemetry = new TelemetryService();
                _widget = new TaskbarWidget();

                string exePath = Application.ExecutablePath;
                _flyout = new FlyoutStudio(_settings, _telemetry, exePath, OnSettingsChanged, PetThePig, Close);
                _flyout.OnUpdateBadgeClicked = delegate
                {
                    if (_availableUpdate != null && _availableUpdate.IsNewer)
                    {
                        ShowUpdatePrompt(_availableUpdate);
                    }
                    else
                    {
                        CheckForUpdatesAsync(true);
                    }
                };
                _quickFlyout = new QuickFlyout(_settings, _telemetry, RenderFrame);

                _menu = BuildContextMenu();
                _currentIcon = PixelPigs.CreateTrayIcon(_settings.Pig);
                _trayIcon = new NotifyIcon();
                _trayIcon.Icon = _currentIcon;
                _trayIcon.Text = "PiggyBar";
                _trayIcon.Visible = true;
                _trayIcon.ContextMenuStrip = _menu;
                _trayIcon.MouseClick += delegate(object s, MouseEventArgs e)
                {
                    if (e.Button == MouseButtons.Left) ToggleFlyout(-1);
                };

                _widget.PigClicked += PetThePig;
                _widget.MetricsClicked += delegate { ToggleFlyout(-1); };
                _widget.VolumeClicked += ToggleVolumeMute;
                _widget.VolumeScrolled += AdjustVolume;
                _widget.TrayOverflowClicked += SystemAudioPower.OpenTrayOverflow;
                _widget.NetworkClicked += SystemAudioPower.OpenQuickSettings;
                _widget.LanguageClicked += SystemAudioPower.SwitchKeyboardLayout;
                _widget.ClockClicked += SystemAudioPower.OpenNotificationsCalendar;
                _widget.MiddleClicked += CycleStyle;
                _widget.MenuDismissRequested += DismissMenu;
                _widget.StandardRightClicked += HandleStandardRightClick;
                _widget.FloatingGeometryChanged += delegate(int newOffset, int newStretch, int newScale, bool commitSave)
                {
                    _settings.TaskbarOffset = Math.Max(-1200, Math.Min(1200, newOffset));
                    _settings.FloatStretch = Math.Max(0, Math.Min(2400, newStretch));
                    _settings.BarScalePct = Math.Max(80, Math.Min(140, newScale));
                    if (commitSave) _settings.Save();
                    RenderFrame();
                };
                _widget.RightClicked += delegate(Point pt)
                {
                    RefreshContextMenuChecks();
                    ShowPopupMenu(_menu, pt);
                };

                SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

                _animTimer = new System.Windows.Forms.Timer();
                _animTimer.Interval = 150;
                _animTimer.Tick += OnAnimTick;

                _guardTimer = new System.Windows.Forms.Timer();
                _guardTimer.Interval = 1000;
                _guardTimer.Tick += OnGuardTick;

                _updateStartupTimer = new System.Windows.Forms.Timer();
                _updateStartupTimer.Interval = 12000;
                _updateStartupTimer.Tick += delegate
                {
                    _updateStartupTimer.Stop();
                    MaybeAutoCheckUpdates();
                };

                Load += delegate
                {
                    Hide();
                    _widget.Attach(_settings.Position);
                    RenderFrame();
                    _animTimer.Start();
                    _guardTimer.Start();
                    _updateStartupTimer.Start();
                    if (_openFlyoutOnStart)
                    {
                        OpenFlyoutTab(_startTab);
                    }
                };
            }

            protected override void WndProc(ref Message m)
            {
                if (_wmTaskbarCreated != 0 && (uint)m.Msg == _wmTaskbarCreated)
                {
                    _widget.Attach(_settings.Position);
                    RenderFrame();
                }
                else if (_wmOpenFlyout != 0 && (uint)m.Msg == _wmOpenFlyout)
                {
                    OpenFlyoutTab(m.WParam.ToInt32());
                }
                else if (m.Msg == WM_CLOSE || (_wmQuit != 0 && (uint)m.Msg == _wmQuit))
                {
                    Application.ExitThread();
                    return;
                }
                base.WndProc(ref m);
            }

            private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
            {
                if (e.Category == UserPreferenceCategory.General)
                {
                    _widget.RefreshTheme();
                    RenderFrame();
                }
            }

            private void OnSettingsChanged()
            {
                UpdateTrayIcon();
                if (!string.Equals(_menuLang, _settings.Language, StringComparison.OrdinalIgnoreCase))
                {
                    if (IsHandleCreated)
                    {
                        try { BeginInvoke(new Action(RebuildContextMenu)); } catch { RebuildContextMenu(); }
                    }
                    else
                    {
                        RebuildContextMenu();
                    }
                }
                RenderFrame();
            }

            private void RebuildContextMenu()
            {
                ContextMenuStrip oldMenu = _menu;
                _menu = BuildContextMenu();
                _trayIcon.ContextMenuStrip = _menu;
                if (oldMenu != null)
                {
                    try { oldMenu.Dispose(); } catch { }
                }
            }

            private void UpdateTrayIcon()
            {
                try
                {
                    Icon next = PixelPigs.CreateTrayIcon(_settings.Pig);
                    _trayIcon.Icon = next;
                    if (_currentIcon != null) _currentIcon.Dispose();
                    _currentIcon = next;
                }
                catch { }
            }

            private void PetThePig()
            {
                _petTicksRemaining = 28;
                _petPhase = 0;
                _settings.OinkCount++;
                _settings.Save();
                RenderFrame();
            }

            private void ToggleVolumeMute()
            {
                _telemetry.ToggleMute();
                RenderFrame();
            }

            private void AdjustVolume(int delta)
            {
                _telemetry.AdjustVolume(delta);
                RenderFrame();
            }

            private void CycleStyle()
            {
                _settings.Style = (BarStyle)(((int)_settings.Style + 1) % AppSettings.StyleCount);
                _settings.Save();
                RenderFrame();
            }

            private void OpenFlyoutTab(int tab)
            {
                _flyout.ShowAbove(_widget.GetScreenBounds(), tab);
                RenderFrame();
            }

            private void DismissMenu()
            {
                if (_activePopupMenu != null && _activePopupMenu.Visible)
                {
                    _activePopupMenu.Close(ToolStripDropDownCloseReason.AppFocusChange);
                }
                if (_menu != null && _menu.Visible)
                {
                    _menu.Close(ToolStripDropDownCloseReason.AppFocusChange);
                }
                if (_stdMenu != null && _stdMenu.Visible)
                {
                    _stdMenu.Close(ToolStripDropDownCloseReason.AppFocusChange);
                }
                if (_quickFlyout != null && _quickFlyout.Visible)
                {
                    _quickFlyout.Hide();
                }
            }

            private void ShowPopupMenu(ContextMenuStrip cm, Point pt)
            {
                if (cm == null) return;
                DismissMenu();
                _activePopupMenu = cm;
                _menuOpenedAt = DateTime.UtcNow;
                cm.Show(pt);
                ForceMenuForeground(cm.Handle);
            }

            private static void ForceMenuForeground(IntPtr menuHandle)
            {
                if (menuHandle == IntPtr.Zero) return;
                if (SetForegroundWindow(menuHandle)) return;
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero) return;
                uint pid;
                uint fgTid = GetWindowThreadProcessId(fg, out pid);
                uint curTid = GetCurrentThreadId();
                if (fgTid != 0 && fgTid != curTid)
                {
                    try
                    {
                        AttachThreadInput(curTid, fgTid, true);
                        SetForegroundWindow(menuHandle);
                    }
                    catch { }
                    finally
                    {
                        try { AttachThreadInput(curTid, fgTid, false); } catch { }
                    }
                }
            }

            private static bool IsPointInsideMenuTree(ToolStripDropDown dd, Point screenPt)
            {
                if (dd == null || !dd.Visible) return false;
                if (dd.Bounds.Contains(screenPt)) return true;
                for (int i = 0; i < dd.Items.Count; i++)
                {
                    ToolStripMenuItem mi = dd.Items[i] as ToolStripMenuItem;
                    if (mi != null && mi.HasDropDownItems && mi.DropDown != null && mi.DropDown.Visible)
                    {
                        if (IsPointInsideMenuTree(mi.DropDown, screenPt)) return true;
                    }
                }
                return false;
            }

            private void HandleStandardRightClick(string kind, Point screenPt)
            {
                if (kind == "volume" || kind == "battery" || kind == "network" || (kind != null && kind.StartsWith("dev:")))
                {
                    DismissMenu();
                    if (_flyout != null && _flyout.Visible) _flyout.Hide();
                    _quickFlyout.ShowAt(_widget.GetScreenBounds(), screenPt, kind);
                    return;
                }

                ContextMenuStrip cm = BuildStandardContextMenu(kind);
                if (cm == null) return;
                if (_stdMenu != null)
                {
                    try { _stdMenu.Dispose(); } catch { }
                    _stdMenu = null;
                }
                _stdMenu = cm;
                ShowPopupMenu(cm, screenPt);
            }

            private ContextMenuStrip BuildStandardContextMenu(string kind)
            {
                if (string.IsNullOrEmpty(kind)) return null;
                LangPack lp = Localization.Get(_settings.Language);
                bool ru = lp.Code == "ru" || lp.Code == "be" || lp.Code == "uk";
                ContextMenuStrip cm = new ContextMenuStrip();

                if (kind == "volume")
                {
                    cm.Items.Add(ru ? "Параметры звука" : "Sound settings", null, delegate { SystemAudioPower.OpenWindowsSettings("ms-settings:sound"); });
                    cm.Items.Add(ru ? "Открыть микшер громкости" : "Open volume mixer", null, delegate { SystemAudioPower.OpenWindowsSettings("ms-settings:apps-volume"); });
                    cm.Items.Add(ru ? "Классический микшер (SndVol)" : "Classic volume mixer (SndVol)", null, delegate { SystemAudioPower.LaunchShell("sndvol.exe", null); });
                    cm.Items.Add(ru ? "Звуковые устройства (mmsys.cpl)" : "Sound devices (mmsys.cpl)", null, delegate { SystemAudioPower.LaunchShell("control.exe", "mmsys.cpl"); });
                    cm.Items.Add(new ToolStripSeparator());
                    cm.Items.Add(ru ? "Вкл / Выкл звук (Mute)" : "Mute / Unmute", null, delegate { ToggleVolumeMute(); });
                    return cm;
                }

                if (kind.StartsWith("dev:"))
                {
                    string devKind = kind.Substring(4);
                    if (string.Equals(devKind, "Mouse", StringComparison.OrdinalIgnoreCase))
                    {
                        cm.Items.Add(ru ? "Параметры мыши" : "Mouse settings", null, delegate { SystemAudioPower.OpenWindowsSettings("ms-settings:mousetouchpad"); });
                        cm.Items.Add(ru ? "Свойства мыши (main.cpl)" : "Mouse properties (main.cpl)", null, delegate { SystemAudioPower.LaunchShell("control.exe", "main.cpl"); });
                    }
                    else if (string.Equals(devKind, "Keyboard", StringComparison.OrdinalIgnoreCase))
                    {
                        cm.Items.Add(ru ? "Параметры ввода и клавиатуры" : "Typing & keyboard settings", null, delegate { SystemAudioPower.OpenWindowsSettings("ms-settings:typing"); });
                        cm.Items.Add(ru ? "Свойства клавиатуры" : "Keyboard properties", null, delegate { SystemAudioPower.LaunchShell("control.exe", "main.cpl keyboard"); });
                    }
                    else if (string.Equals(devKind, "Headset", StringComparison.OrdinalIgnoreCase))
                    {
                        cm.Items.Add(ru ? "Параметры звука" : "Sound settings", null, delegate { SystemAudioPower.OpenWindowsSettings("ms-settings:sound"); });
                        cm.Items.Add(ru ? "Звуковые устройства (mmsys.cpl)" : "Sound devices (mmsys.cpl)", null, delegate { SystemAudioPower.LaunchShell("control.exe", "mmsys.cpl"); });
                    }
                    else if (string.Equals(devKind, "Gamepad", StringComparison.OrdinalIgnoreCase))
                    {
                        cm.Items.Add(ru ? "Игровые контроллеры (joy.cpl)" : "Game controllers (joy.cpl)", null, delegate { SystemAudioPower.LaunchShell("control.exe", "joy.cpl"); });
                    }
                    cm.Items.Add(ru ? "Bluetooth и устройства" : "Bluetooth & devices", null, delegate { SystemAudioPower.OpenWindowsSettings("ms-settings:bluetooth"); });
                    cm.Items.Add(new ToolStripSeparator());
                    cm.Items.Add(ru ? "Обновить заряд устройств" : "Refresh peripherals", null, delegate { _telemetry.RequestDevicesRefresh(); });
                    return cm;
                }

                if (kind == "battery")
                {
                    cm.Items.Add(ru ? "Питание и батарея" : "Power & battery settings", null, delegate { SystemAudioPower.OpenWindowsSettings("ms-settings:powersleep"); });
                    cm.Items.Add(ru ? "Электропитание (powercfg.cpl)" : "Power Options (powercfg.cpl)", null, delegate { SystemAudioPower.LaunchShell("control.exe", "powercfg.cpl"); });
                    cm.Items.Add(ru ? "Центр мобильности Windows" : "Windows Mobility Center", null, delegate { SystemAudioPower.LaunchShell("mblctr.exe", null); });
                    cm.Items.Add(ru ? "Параметры экрана" : "Display settings", null, delegate { SystemAudioPower.OpenWindowsSettings("ms-settings:display"); });
                    return cm;
                }

                if (kind == "tray")
                {
                    cm.Items.Add(ru ? "Параметры панели задач" : "Taskbar settings", null, delegate { SystemAudioPower.OpenWindowsSettings("ms-settings:taskbar"); });
                    cm.Items.Add(ru ? "Диспетчер задач" : "Task Manager", null, delegate { SystemAudioPower.LaunchShell("taskmgr.exe", null); });
                    return cm;
                }

                if (kind == "network")
                {
                    cm.Items.Add(ru ? "Параметры сети и Интернета" : "Network & internet settings", null, delegate { SystemAudioPower.OpenWindowsSettings("ms-settings:network"); });
                    cm.Items.Add(ru ? "Сетевые подключения (ncpa.cpl)" : "Network Connections (ncpa.cpl)", null, delegate { SystemAudioPower.LaunchShell("control.exe", "ncpa.cpl"); });
                    return cm;
                }

                if (kind == "language")
                {
                    cm.Items.Add(ru ? "Параметры языка и региона" : "Language && region settings", null, delegate { SystemAudioPower.OpenWindowsSettings("ms-settings:regionlanguage"); });
                    cm.Items.Add(ru ? "Параметры ввода" : "Typing settings", null, delegate { SystemAudioPower.OpenWindowsSettings("ms-settings:typing"); });
                    cm.Items.Add(new ToolStripSeparator());
                    cm.Items.Add(ru ? "Сменить раскладку" : "Switch keyboard layout", null, delegate { SystemAudioPower.SwitchKeyboardLayout(); });
                    return cm;
                }

                if (kind == "clock")
                {
                    cm.Items.Add(ru ? "Настроить дату и время" : "Adjust date and time", null, delegate { SystemAudioPower.OpenWindowsSettings("ms-settings:dateandtime"); });
                    cm.Items.Add(ru ? "Дата и время (timedate.cpl)" : "Date and Time (timedate.cpl)", null, delegate { SystemAudioPower.LaunchShell("control.exe", "timedate.cpl"); });
                    cm.Items.Add(ru ? "Параметры уведомлений" : "Notification settings", null, delegate { SystemAudioPower.OpenWindowsSettings("ms-settings:notifications"); });
                    return cm;
                }

                cm.Dispose();
                return null;
            }

            private void ToggleFlyout(int tab)
            {
                if (_flyout.Visible)
                {
                    _flyout.Hide();
                    return;
                }
                if (_flyout.RecentlyClosed()) return;
                _flyout.ShowAbove(_widget.GetScreenBounds(), tab);
                RenderFrame();
            }

            private void OnAnimTick(object sender, EventArgs e)
            {
                if (_activePopupMenu != null && _activePopupMenu.Visible && (DateTime.UtcNow - _menuOpenedAt).TotalMilliseconds > 180)
                {
                    bool mouseDown = ((GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0) ||
                                     ((GetAsyncKeyState(VK_RBUTTON) & 0x8000) != 0);
                    if (mouseDown && !IsPointInsideMenuTree(_activePopupMenu, Cursor.Position))
                    {
                        DismissMenu();
                    }
                }
                _animTick++;
                if (_petTicksRemaining > 0)
                {
                    _petTicksRemaining--;
                    _petPhase++;
                }
                RenderFrame();
            }

            private void OnGuardTick(object sender, EventArgs e)
            {
                if (!_widget.IsAlive)
                {
                    _widget.Attach(_settings.Position);
                }
                else
                {
                    _widget.Reposition(_settings.TaskbarOffset);
                }

                TelemetrySnapshot snap = _telemetry.GetSnapshot();
                PigMood mood = PixelPigs.ComputeMood(snap.CpuPct, snap.GpuPct, _petTicksRemaining > 0);
                int targetMs = mood == PigMood.Turbo ? 95
                    : (mood == PigMood.Sprint || mood == PigMood.Happy ? 120
                    : (mood == PigMood.Trot ? 160 : 210));
                if (_animTimer.Interval != targetMs) _animTimer.Interval = targetMs;

                string tip;
                if (snap.CpuTempC > 0f || snap.GpuTempC > 0f)
                {
                    tip = string.Format("PiggyBar | CPU {0:0}% {1:0}° | GPU {2:0}% {3:0}° | RAM {4:0}%",
                        snap.CpuPct, snap.CpuTempC > 0f ? snap.CpuTempC : 0f,
                        snap.GpuPct, snap.GpuTempC > 0f ? snap.GpuTempC : 0f,
                        snap.RamPct);
                }
                else
                {
                    tip = string.Format("PiggyBar | CPU {0:0}% RAM {1:0}% GPU {2:0}%", snap.CpuPct, snap.RamPct, snap.GpuPct);
                }
                if (tip.Length > 63) tip = tip.Substring(0, 63);
                _trayIcon.Text = tip;

                _guardTicks++;
                if (_guardTicks >= 3600)
                {
                    _guardTicks = 0;
                    MaybeAutoCheckUpdates();
                }
            }

            private void MaybeAutoCheckUpdates()
            {
                if (!_settings.AutoCheckUpdates) return;
                long nowTicks = DateTime.UtcNow.Ticks;
                if (_settings.LastUpdateCheckUtcTicks > 0 &&
                    (nowTicks - _settings.LastUpdateCheckUtcTicks) < TimeSpan.FromHours(24).Ticks)
                {
                    return;
                }
                CheckForUpdatesAsync(false);
            }

            private void CheckForUpdatesAsync(bool manual)
            {
                if (_updateCheckBusy) return;
                _updateCheckBusy = true;

                System.Threading.ThreadPool.QueueUserWorkItem(delegate
                {
                    string err;
                    UpdateReleaseInfo info = UpdateChecker.FetchLatestRelease(out err);
                    try
                    {
                        if (!IsDisposed && IsHandleCreated)
                        {
                            BeginInvoke((Action)delegate
                            {
                                _updateCheckBusy = false;
                                if (info != null)
                                {
                                    _settings.LastUpdateCheckUtcTicks = DateTime.UtcNow.Ticks;
                                    _settings.Save();
                                }

                                bool ru = _settings.Language == "ru" || _settings.Language == "be" || _settings.Language == "uk";
                                if (info != null && info.IsNewer)
                                {
                                    _availableUpdate = info;
                                    if (_flyout != null) _flyout.SetAvailableUpdate(info);
                                    bool skipped = !manual && string.Equals(_settings.SkippedVersion, info.Version, StringComparison.OrdinalIgnoreCase);
                                    if (!skipped)
                                    {
                                        ShowUpdatePrompt(info);
                                    }
                                }
                                else if (manual)
                                {
                                    string title = (info == null && !string.IsNullOrEmpty(err))
                                        ? (ru ? "Ошибка проверки обновлений" : "Update Check Failed")
                                        : (ru ? "Обновлений нет" : "PiggyBar Is Up to Date");
                                    string msg = (info == null && !string.IsNullOrEmpty(err))
                                        ? (ru ? ("Не удалось связаться с GitHub: " + err) : ("Could not reach GitHub Releases: " + err))
                                        : (ru
                                            ? ("У вас установлена последняя версия PiggyBar v" + UpdateChecker.CurrentVersion + ".")
                                            : ("You are already running the latest version (v" + UpdateChecker.CurrentVersion + ")."));
                                    ShowUpdateInfoDialog(title, msg);
                                }
                            });
                        }
                        else
                        {
                            _updateCheckBusy = false;
                        }
                    }
                    catch
                    {
                        _updateCheckBusy = false;
                    }
                });
            }

            private void ShowUpdatePrompt(UpdateReleaseInfo info)
            {
                if (info == null) return;
                if (_updateDialog != null && !_updateDialog.IsDisposed)
                {
                    _updateDialog.Activate();
                    return;
                }
                _updateDialog = new UpdatePromptForm(_settings, info, Application.ExecutablePath, Close);
                _updateDialog.FormClosed += delegate { _updateDialog = null; };
                _updateDialog.Show();
                _updateDialog.Activate();
            }

            private void ShowUpdateInfoDialog(string title, string message)
            {
                if (_updateDialog != null && !_updateDialog.IsDisposed)
                {
                    _updateDialog.Close();
                }
                _updateDialog = new UpdatePromptForm(_settings, title, message);
                _updateDialog.FormClosed += delegate { _updateDialog = null; };
                _updateDialog.Show();
                _updateDialog.Activate();
            }

            private void RenderFrame()
            {
                TelemetrySnapshot snap = _telemetry.GetSnapshot();
                bool petted = _petTicksRemaining > 0;
                _widget.RenderAndPosition(_settings, snap, _animTick, petted, _petPhase);
                _flyout.UpdateState(snap, _animTick, petted, _petPhase);
                if (_quickFlyout != null) _quickFlyout.UpdateState(snap);
            }

            private ContextMenuStrip BuildContextMenu()
            {
                LangPack lp = Localization.Get(_settings.Language);
                _menuLang = lp.Code;
                bool ru = lp.Code == "ru" || lp.Code == "be" || lp.Code == "uk";
                ContextMenuStrip cm = new ContextMenuStrip();

                ToolStripMenuItem studioItem = new ToolStripMenuItem(lp.MenuOpenStudio, null, delegate { OpenFlyoutTab(0); });
                studioItem.Font = new Font(studioItem.Font, FontStyle.Bold);
                cm.Items.Add(studioItem);
                cm.Items.Add(ru ? "Панель Win11 и модули (Пуск / Поиск)" : "Win11 Taskbar && Modules (Start / Search)", null, delegate { OpenFlyoutTab(1); });
                cm.Items.Add(lp.MenuPetCompanion, null, delegate { PetThePig(); });
                cm.Items.Add(lp.MenuRefreshDevices, null, delegate { _telemetry.RequestDevicesRefresh(); });
                ToolStripMenuItem nyItem = new ToolStripMenuItem(EscMnemonic(lp.MenuNewYear), null, delegate
                {
                    _settings.NewYearMode = !_settings.NewYearMode;
                    _settings.Save();
                    RenderFrame();
                });
                nyItem.Tag = "opt_newyear";
                cm.Items.Add(nyItem);
                cm.Items.Add(new ToolStripSeparator());

                ToolStripMenuItem langMenu = new ToolStripMenuItem(lp.MenuLanguage);
                for (int i = 0; i < Localization.All.Length; i++)
                {
                    LangPack langItem = Localization.All[i];
                    ToolStripMenuItem it = new ToolStripMenuItem(langItem.NativeName + " (" + langItem.ShortBadge + ")", null, delegate
                    {
                        _settings.Language = langItem.Code;
                        _settings.Save();
                        OnSettingsChanged();
                    });
                    it.Tag = "lang_" + langItem.Code;
                    langMenu.DropDownItems.Add(it);
                }
                cm.Items.Add(langMenu);

                ToolStripMenuItem styleMenu = new ToolStripMenuItem(lp.MenuStyle);
                for (int i = 0; i < AppSettings.StyleCount; i++)
                {
                    int idx = i;
                    ToolStripMenuItem it = new ToolStripMenuItem(lp.StyleMenu[i], null, delegate
                    {
                        _settings.Style = (BarStyle)idx;
                        _settings.Save();
                        RenderFrame();
                    });
                    it.Tag = "style_" + idx;
                    styleMenu.DropDownItems.Add(it);
                }
                cm.Items.Add(styleMenu);

                ToolStripMenuItem themeMenu = new ToolStripMenuItem(lp.MenuTheme);
                for (int i = 0; i < Themes.ThemeCount; i++)
                {
                    int idx = i;
                    ToolStripMenuItem it = new ToolStripMenuItem(lp.ThemeNames[i], null, delegate
                    {
                        _settings.Theme = (ColorTheme)idx;
                        _settings.Save();
                        RenderFrame();
                    });
                    it.Tag = "theme_" + idx;
                    themeMenu.DropDownItems.Add(it);
                }
                cm.Items.Add(themeMenu);

                ToolStripMenuItem pigMenu = new ToolStripMenuItem(lp.MenuPetCrew);
                for (int i = 0; i < PixelPigs.PetCount; i++)
                {
                    int idx = i;
                    ToolStripMenuItem it = new ToolStripMenuItem(lp.PetMenu[i], null, delegate
                    {
                        _settings.Pig = (PigCharacter)idx;
                        _settings.Save();
                        OnSettingsChanged();
                    });
                    it.Tag = "pig_" + idx;
                    pigMenu.DropDownItems.Add(it);
                }
                cm.Items.Add(pigMenu);

                cm.Items.Add(new ToolStripSeparator());
                ToolStripMenuItem posMenu = new ToolStripMenuItem(ru ? "Позиция на экране" : "Screen Position");
                string[] posNames = new string[]
                {
                    ru ? "Внутри панели задач" : "On Taskbar",
                    ru ? "Над панелью задач (2-й ряд)" : "Above Taskbar (2nd Row)",
                    ru ? "Сверху экрана" : "Top of Screen",
                    ru ? "Справа экрана (вертикально)" : "Right Side of Screen (Vertical)"
                };
                for (int i = 0; i < 4; i++)
                {
                    BarPosition pVal = (BarPosition)i;
                    ToolStripMenuItem it = new ToolStripMenuItem(posNames[i], null, delegate
                    {
                        if (_settings.Position != pVal)
                        {
                            _settings.Position = pVal;
                            _settings.TaskbarOffset = 0;
                            _settings.FloatStretch = 0;
                            _settings.Save();
                            RenderFrame();
                        }
                    });
                    it.Tag = "pos_" + i;
                    posMenu.DropDownItems.Add(it);
                }
                posMenu.DropDownItems.Add(new ToolStripSeparator());
                ToolStripMenuItem fullStretchItem = new ToolStripMenuItem(ru ? "Растянуть на весь край" : "Stretch to Full Edge", null, delegate
                {
                    if (_settings.Position == BarPosition.Taskbar) _settings.Position = BarPosition.Top;
                    _settings.FloatStretch = (_settings.FloatStretch >= 1600) ? 0 : 2000;
                    _settings.TaskbarOffset = 0;
                    _settings.Save();
                    RenderFrame();
                });
                fullStretchItem.Tag = "pos_fullstretch";
                posMenu.DropDownItems.Add(fullStretchItem);

                int[] scalePresets = new int[] { 85, 100, 120 };
                string[] scaleLabels = new string[]
                {
                    ru ? "Размер: Компактный (85%)" : "Size: Compact (85%)",
                    ru ? "Размер: Обычный (100%)" : "Size: Normal (100%)",
                    ru ? "Размер: Крупный (120%)" : "Size: Large (120%)"
                };
                for (int i = 0; i < scalePresets.Length; i++)
                {
                    int pct = scalePresets[i];
                    ToolStripMenuItem scIt = new ToolStripMenuItem(scaleLabels[i], null, delegate
                    {
                        _settings.BarScalePct = pct;
                        _settings.Save();
                        RenderFrame();
                    });
                    scIt.Tag = "scale_" + pct;
                    posMenu.DropDownItems.Add(scIt);
                }
                posMenu.DropDownItems.Add(new ToolStripSeparator());
                posMenu.DropDownItems.Add(ru ? "Сбросить позицию и размер" : "Reset Position && Size", null, delegate
                {
                    _settings.TaskbarOffset = 0;
                    _settings.FloatStretch = 0;
                    _settings.BarScalePct = 100;
                    _settings.Save();
                    RenderFrame();
                });
                cm.Items.Add(posMenu);

                ToolStripMenuItem fullTrayItem = new ToolStripMenuItem(lp.MenuUnifiedTray, null, delegate
                {
                    _settings.FullTrayMode = !_settings.FullTrayMode;
                    if (_settings.FullTrayMode && _settings.Position != BarPosition.Taskbar) _settings.Position = BarPosition.Taskbar;
                    _settings.Save();
                    RenderFrame();
                });
                fullTrayItem.Tag = "opt_fulltray";
                cm.Items.Add(fullTrayItem);
                cm.Items.Add(lp.MenuQuickSettings, null, delegate { SystemAudioPower.OpenQuickSettings(); });
                cm.Items.Add(lp.MenuHiddenTray, null, delegate { SystemAudioPower.OpenTrayOverflow(); });
                cm.Items.Add(lp.MenuTaskMgr, null, delegate { try { Process.Start("taskmgr.exe"); } catch { } });
                cm.Items.Add(new ToolStripSeparator());
                cm.Items.Add(ru ? "Проверить обновления..." : "Check for Updates...", null, delegate { CheckForUpdatesAsync(true); });
                ToolStripMenuItem autoUpdItem = new ToolStripMenuItem(ru ? "Автопроверка обновлений" : "Auto-Check Updates", null, delegate
                {
                    _settings.AutoCheckUpdates = !_settings.AutoCheckUpdates;
                    _settings.Save();
                });
                autoUpdItem.Tag = "opt_autoupdate";
                cm.Items.Add(autoUpdItem);
                cm.Items.Add(new ToolStripSeparator());
                cm.Items.Add(lp.MenuQuit, null, delegate { Close(); });

                cm.Opening += delegate { RefreshContextMenuChecks(); };
                return cm;
            }

            private static string EscMnemonic(string text)
            {
                return string.IsNullOrEmpty(text) ? text : text.Replace("&", "&&");
            }

            private void RefreshContextMenuChecks()
            {
                for (int i = 0; i < _menu.Items.Count; i++)
                {
                    ToolStripMenuItem parent = _menu.Items[i] as ToolStripMenuItem;
                    if (parent == null) continue;
                    if (parent.Tag != null && parent.Tag.ToString() == "opt_above")
                    {
                        parent.Checked = _settings.AboveTaskbar;
                        continue;
                    }
                    if (parent.Tag != null && parent.Tag.ToString() == "opt_fulltray")
                    {
                        parent.Checked = _settings.FullTrayMode;
                        continue;
                    }
                    if (parent.Tag != null && parent.Tag.ToString() == "opt_newyear")
                    {
                        parent.Checked = _settings.NewYearMode;
                        continue;
                    }
                    if (parent.Tag != null && parent.Tag.ToString() == "opt_autoupdate")
                    {
                        parent.Checked = _settings.AutoCheckUpdates;
                        continue;
                    }
                    if (parent.DropDownItems.Count == 0) continue;
                    for (int j = 0; j < parent.DropDownItems.Count; j++)
                    {
                        ToolStripMenuItem child = parent.DropDownItems[j] as ToolStripMenuItem;
                        if (child == null || child.Tag == null) continue;
                        string tag = child.Tag.ToString();
                        if (tag.StartsWith("style_"))
                            child.Checked = (tag == "style_" + (int)_settings.Style);
                        else if (tag.StartsWith("theme_"))
                            child.Checked = (tag == "theme_" + (int)_settings.Theme);
                        else if (tag.StartsWith("pig_"))
                            child.Checked = (tag == "pig_" + (int)_settings.Pig);
                        else if (tag.StartsWith("lang_"))
                            child.Checked = string.Equals(tag, "lang_" + _settings.Language, StringComparison.OrdinalIgnoreCase);
                        else if (tag.StartsWith("pos_"))
                        {
                            if (tag == "pos_fullstretch")
                                child.Checked = (_settings.Position != BarPosition.Taskbar && _settings.FloatStretch >= 1600);
                            else
                                child.Checked = (tag == "pos_" + (int)_settings.Position);
                        }
                        else if (tag.StartsWith("scale_"))
                        {
                            child.Checked = (tag == "scale_" + _settings.BarScalePct);
                        }
                    }
                }
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    try { SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged; } catch { }
                    if (_animTimer != null) _animTimer.Dispose();
                    if (_guardTimer != null) _guardTimer.Dispose();
                    if (_updateStartupTimer != null) _updateStartupTimer.Dispose();
                    if (_updateDialog != null && !_updateDialog.IsDisposed) _updateDialog.Dispose();
                    if (_flyout != null) _flyout.Dispose();
                    if (_quickFlyout != null) _quickFlyout.Dispose();
                    if (_widget != null) _widget.Dispose();
                    if (_trayIcon != null)
                    {
                        _trayIcon.Visible = false;
                        _trayIcon.Dispose();
                    }
                    if (_currentIcon != null) _currentIcon.Dispose();
                    if (_stdMenu != null) _stdMenu.Dispose();
                    if (_menu != null) _menu.Dispose();
                    if (_telemetry != null) _telemetry.Dispose();
                }
                base.Dispose(disposing);
            }
        }
    }
}
