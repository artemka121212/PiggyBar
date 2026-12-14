using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace PiggyBar
{
    public sealed class FlyoutStudio : Form
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;
        private const int DWMWCP_ROUND = 2;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private sealed class HitItem
        {
            public Rectangle Rect;
            public string Id;
            public Action OnClick;
        }

        private sealed class ModTile
        {
            public string Id;
            public Rectangle Rect;
            public int Index;
        }

        private readonly AppSettings _settings;
        private readonly TelemetryService _telemetry;
        private readonly Action _onSettingsChanged;
        private readonly Action _onPetPig;
        private readonly Action _onRequestExit;
        private readonly string _exePath;

        private readonly List<HitItem> _hits = new List<HitItem>();
        private readonly List<ModTile> _modTiles = new List<ModTile>();

        private string _hoverId = null;
        private TelemetrySnapshot _snap = new TelemetrySnapshot();
        private TaskbarState _tbState = new TaskbarState();
        private DateTime _lastTbRead = DateTime.MinValue;

        private int _activeTab = 0; // 0 = Style/Font/Pets, 1 = Win11 Taskbar & Modules
        private int _animTick = 0;
        private bool _isPetted = false;
        private int _petPhase = 0;
        private DateTime _closedAt = DateTime.MinValue;
        private string _toastText = "";
        private DateTime _toastUntil = DateTime.MinValue;

        // Drag-and-drop state for taskbar module chips (Tab 1)
        private string _dragModId = null;
        private int _dragOrigIdx = -1;
        private int _dragTargetIdx = -1;
        private Point _dragDownPt;
        private Point _dragCurPt;
        private bool _isDraggingMod = false;

        public FlyoutStudio(
            AppSettings settings,
            TelemetryService telemetry,
            string exePath,
            Action onSettingsChanged,
            Action onPetPig,
            Action onRequestExit)
        {
            _settings = settings;
            _telemetry = telemetry;
            _exePath = exePath;
            _onSettingsChanged = onSettingsChanged;
            _onPetPig = onPetPig;
            _onRequestExit = onRequestExit;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(18, 20, 28);
            ClientSize = new Size(404, 720);
            KeyPreview = true;
            _tbState = TaskbarManager.ReadState();
        }

        public bool RecentlyClosed()
        {
            return (DateTime.UtcNow - _closedAt).TotalMilliseconds < 280;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
                int round = DWMWCP_ROUND;
                DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
                int borderColor = 0x00443830;
                DwmSetWindowAttribute(Handle, DWMWA_BORDER_COLOR, ref borderColor, sizeof(int));
            }
            catch { }
        }

        public void ShowAbove(Rectangle anchorBounds, int initialTab)
        {
            if (initialTab == 0 || initialTab == 1) _activeTab = initialTab;
            _tbState = TaskbarManager.ReadState();
            _lastTbRead = DateTime.UtcNow;

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int x = anchorBounds.IsEmpty
                ? (wa.Right - Width - 16)
                : (anchorBounds.Left + (anchorBounds.Width - Width) / 2);
            int y = anchorBounds.IsEmpty
                ? (wa.Bottom - Height - 12)
                : (anchorBounds.Top - Height - 10);

            if (x + Width > wa.Right - 8) x = wa.Right - Width - 8;
            if (x < wa.Left + 8) x = wa.Left + 8;
            if (y < wa.Top + 8) y = wa.Top + 8;

            Location = new Point(x, y);
            Show();
            Activate();
            Invalidate();
        }

        public void ShowAbove(Rectangle anchorBounds)
        {
            ShowAbove(anchorBounds, -1);
        }

        public void UpdateState(TelemetrySnapshot snap, int animTick, bool isPetted, int petPhase)
        {
            _snap = snap;
            _animTick = animTick;
            _isPetted = isPetted;
            _petPhase = petPhase;
            if (Visible)
            {
                if (_activeTab == 1 && (DateTime.UtcNow - _lastTbRead).TotalSeconds >= 2.5)
                {
                    _lastTbRead = DateTime.UtcNow;
                    _tbState = TaskbarManager.ReadState();
                }
                Invalidate();
            }
        }

        private void ShowToast(string msg)
        {
            _toastText = msg;
            _toastUntil = DateTime.UtcNow.AddSeconds(2.6);
            Invalidate();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (_isDraggingMod)
            {
                _dragModId = null;
                _isDraggingMod = false;
                Capture = false;
            }
            _closedAt = DateTime.UtcNow;
            Hide();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                _closedAt = DateTime.UtcNow;
                Hide();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            if (_activeTab == 1)
            {
                for (int i = 0; i < _modTiles.Count; i++)
                {
                    if (_modTiles[i].Rect.Contains(e.Location))
                    {
                        _dragModId = _modTiles[i].Id;
                        _dragOrigIdx = _modTiles[i].Index;
                        _dragTargetIdx = _modTiles[i].Index;
                        _dragDownPt = e.Location;
                        _dragCurPt = e.Location;
                        _isDraggingMod = false;
                        Capture = true;
                        Invalidate();
                        return;
                    }
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (_dragModId != null)
            {
                _dragCurPt = e.Location;
                if (!_isDraggingMod && (Math.Abs(e.X - _dragDownPt.X) > 6 || Math.Abs(e.Y - _dragDownPt.Y) > 6))
                {
                    _isDraggingMod = true;
                    Cursor = Cursors.SizeAll;
                }
                if (_isDraggingMod && _modTiles.Count > 0)
                {
                    int bestIdx = _dragOrigIdx;
                    double bestDist = double.MaxValue;
                    for (int i = 0; i < _modTiles.Count; i++)
                    {
                        Rectangle r = _modTiles[i].Rect;
                        double cx = r.X + r.Width / 2.0;
                        double cy = r.Y + r.Height / 2.0;
                        double dx = e.X - cx;
                        double dy = e.Y - cy;
                        double dist = dx * dx + dy * dy;
                        if (dist < bestDist)
                        {
                            bestDist = dist;
                            bestIdx = _modTiles[i].Index;
                        }
                    }
                    _dragTargetIdx = bestIdx;
                    Invalidate();
                }
                return;
            }

            string found = null;
            if (_activeTab == 1)
            {
                for (int i = 0; i < _modTiles.Count; i++)
                {
                    if (_modTiles[i].Rect.Contains(e.Location))
                    {
                        found = "modtile_" + _modTiles[i].Id;
                        break;
                    }
                }
            }
            if (found == null)
            {
                for (int i = 0; i < _hits.Count; i++)
                {
                    if (_hits[i].Rect.Contains(e.Location))
                    {
                        found = _hits[i].Id;
                        break;
                    }
                }
            }
            if (found != _hoverId)
            {
                _hoverId = found;
                Cursor = found != null ? (found.StartsWith("modtile_") ? Cursors.SizeAll : Cursors.Hand) : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (_dragModId != null)
            {
                Capture = false;
                Cursor = Cursors.Default;
                string id = _dragModId;
                bool wasDrag = _isDraggingMod;
                int origIdx = _dragOrigIdx;
                int targetIdx = _dragTargetIdx;

                _dragModId = null;
                _isDraggingMod = false;
                _dragOrigIdx = -1;
                _dragTargetIdx = -1;

                if (wasDrag && origIdx >= 0 && targetIdx >= 0 && origIdx != targetIdx)
                {
                    List<string> ord = new List<string>(_settings.GetOrderedModules());
                    if (origIdx < ord.Count)
                    {
                        string moved = ord[origIdx];
                        ord.RemoveAt(origIdx);
                        if (targetIdx > ord.Count) targetIdx = ord.Count;
                        ord.Insert(targetIdx, moved);
                        _settings.ModuleOrder = string.Join(",", ord.ToArray());
                        SaveAndNotify();
                        ShowToast(T("Порядок модулей обновлён!", "Module order updated!"));
                    }
                }
                else if (!wasDrag)
                {
                    bool next = !_settings.IsModuleEnabled(id);
                    _settings.SetModuleEnabled(id, next);
                    SaveAndNotify();
                }
                Invalidate();
                return;
            }

            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < _hits.Count; i++)
            {
                if (_hits[i].Rect.Contains(e.Location))
                {
                    _hits[i].OnClick();
                    Invalidate();
                    return;
                }
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (!_isDraggingMod && _hoverId != null)
            {
                _hoverId = null;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        private void AddHit(Rectangle rc, string id, Action action)
        {
            _hits.Add(new HitItem { Rect = rc, Id = id, OnClick = action });
        }

        private bool IsRuLike()
        {
            string c = _settings.Language;
            return c == "ru" || c == "be" || c == "uk";
        }

        private string T(string ru, string en)
        {
            return IsRuLike() ? ru : en;
        }

        private string GetModShortLabel(string id, LangPack lp)
        {
            switch (id)
            {
                case "tree": return lp.BtnXmas;
                case "pet": return lp.ModPet;
                case "cpu": return "CPU";
                case "ram": return "RAM";
                case "gpu": return "GPU";
                case "temp": return "TEMP";
                case "net": return "NET";
                case "ping": return "PING";
                case "vpn": return "VPN";
                case "devices": return lp.ModDevices;
                case "battery": return "BAT";
                case "volume": return "VOL";
                case "tray": return lp.ModTray;
                default: return id.ToUpperInvariant();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            _hits.Clear();
            _modTiles.Clear();

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            int W = ClientSize.Width;
            int H = ClientSize.Height;

            ThemePalette pal = Themes.Get(_settings.Theme);

            using (LinearGradientBrush bg = new LinearGradientBrush(
                new Rectangle(0, 0, W, H),
                pal.StudioBgTop,
                pal.StudioBgBot,
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(bg, 0, 0, W, H);
            }

            PigMood mood = PixelPigs.ComputeMood(_snap.CpuPct, _snap.GpuPct, _isPetted);
            LangPack lp = Localization.Get(_settings.Language);
            string uiFont = Localization.GetUiFontFamily(_settings.Language);

            using (Font titleFont = new Font("Segoe UI", 11.8f, FontStyle.Bold))
            using (Font subFont = new Font(uiFont, 8.2f, FontStyle.Regular))
            using (Font bubbleFont = new Font(uiFont, 8.6f, FontStyle.Regular))
            using (Font secFont = new Font(uiFont, 7.8f, FontStyle.Bold))
            using (Font pillFont = new Font(uiFont, 8.1f, FontStyle.Bold))
            using (Font tinyFont = new Font("Segoe UI", 7.8f, FontStyle.Bold))
            using (Font bigValFont = new Font("Segoe UI", 13.4f, FontStyle.Bold))
            using (Font tempBadgeFont = new Font("Segoe UI", 8.6f, FontStyle.Bold))
            {
                // 1. Header
                DrawText(g, "PiggyBar", titleFont, Color.FromArgb(245, 248, 255), new RectangleF(16, 12, 98, 24), StringAlignment.Near);

                // Mood pill
                Color moodCol = mood == PigMood.Turbo ? pal.Hot
                    : (mood == PigMood.Happy ? Color.FromArgb(255, 118, 174)
                    : (mood == PigMood.Sprint ? pal.Warn : pal.Vpn));
                Rectangle moodRc = new Rectangle(116, 14, 84, 20);
                FillRound(g, moodRc, 10, Color.FromArgb(36, moodCol.R, moodCol.G, moodCol.B));
                DrawRound(g, moodRc, 10, Color.FromArgb(120, moodCol.R, moodCol.G, moodCol.B));
                DrawText(g, PixelPigs.GetMoodLabel(mood, lp), secFont, moodCol, moodRc, StringAlignment.Center);

                // New Year festive toggle button
                Rectangle nyBtn = new Rectangle(205, 12, 76, 24);
                bool nyHover = _hoverId == "ny_btn";
                Color nyAccent = _settings.NewYearMode ? pal.StudioAccent : Color.FromArgb(140, 152, 178);
                FillRound(g, nyBtn, 12, Color.FromArgb(_settings.NewYearMode ? (nyHover ? 86 : 56) : (nyHover ? 44 : 28), nyAccent.R, nyAccent.G, nyAccent.B));
                DrawRound(g, nyBtn, 12, Color.FromArgb(_settings.NewYearMode ? 185 : 54, nyAccent.R, nyAccent.G, nyAccent.B));
                DrawText(g, (_settings.NewYearMode ? "* " : "") + lp.BtnXmas, pillFont, _settings.NewYearMode ? Color.FromArgb(232, 248, 255) : Color.FromArgb(170, 182, 204), nyBtn, StringAlignment.Center);
                AddHit(nyBtn, "ny_btn", delegate
                {
                    _settings.NewYearMode = !_settings.NewYearMode;
                    SaveAndNotify();
                });

                // Pet button top-right
                Rectangle petBtn = new Rectangle(W - 116, 12, 100, 24);
                bool petHover = _hoverId == "pet_btn";
                FillRound(g, petBtn, 12, Color.FromArgb(petHover ? 95 : 58, 255, 114, 168));
                DrawRound(g, petBtn, 12, Color.FromArgb(170, 255, 132, 180));
                DrawText(g, string.Format(lp.BtnPetFmt, _settings.OinkCount), pillFont, Color.FromArgb(255, 214, 232), petBtn, StringAlignment.Center);
                AddHit(petBtn, "pet_btn", delegate { _onPetPig(); });

                // 2. Animated Pixel Pet Stage
                Rectangle stageRc = new Rectangle(16, 42, W - 32, 86);
                DrawPigStage(g, stageRc, mood, bubbleFont, lp);
                AddHit(stageRc, "stage", delegate { _onPetPig(); });

                // 3. Upgraded Hardware Telemetry Cards (CPU + Temp / RAM / GPU + Temp)
                int cardY = 135;
                int cardGap = 8;
                int cardW = (W - 32 - cardGap * 2) / 3;
                int cardH = 66;

                string cpuTempTxt = _snap.CpuTempC > 0f ? string.Format("{0:0}°C", Math.Round(_snap.CpuTempC)) : "";
                Color cpuTempCol = _snap.CpuTempC >= 80f ? pal.Hot : (_snap.CpuTempC >= 64f ? pal.Warn : Color.FromArgb(92, 224, 168));
                string cpuSub = (_snap.CpuClockMhz > 500f && _snap.CpuPowerW >= 0f)
                    ? string.Format("{0:0.0}GHz · {1:0}W", _snap.CpuClockMhz / 1000f, _snap.CpuPowerW)
                    : (_snap.CpuClockMhz > 500f ? string.Format("{0:0.0} GHz", _snap.CpuClockMhz / 1000f) : _snap.CpuModel);
                DrawMetricCard(g, new Rectangle(16, cardY, cardW, cardH), "CPU", string.Format("{0:0}%", _snap.CpuPct),
                    cpuTempTxt, cpuTempCol, cpuSub, pal.Cpu, pal.StudioCardBg, _snap.CpuHistory, secFont, bigValFont, tempBadgeFont, subFont);

                float ramFreeGb = Math.Max(0f, _snap.RamTotalGb - _snap.RamUsedGb);
                string ramBadge = _snap.RamTotalGb > 0f ? string.Format("{0:0}G free", Math.Round(ramFreeGb)) : "";
                DrawMetricCard(g, new Rectangle(16 + cardW + cardGap, cardY, cardW, cardH), "RAM", string.Format("{0:0}%", _snap.RamPct),
                    ramBadge, Color.FromArgb(148, 164, 192), string.Format("{0:0.0} / {1:0.0}G", _snap.RamUsedGb, _snap.RamTotalGb),
                    pal.Ram, pal.StudioCardBg, _snap.RamHistory, secFont, bigValFont, tinyFont, subFont);

                string gpuTempTxt = _snap.GpuTempC > 0f ? string.Format("{0:0}°C", Math.Round(_snap.GpuTempC)) : "";
                Color gpuTempCol = _snap.GpuTempC >= 76f ? pal.Hot : (_snap.GpuTempC >= 60f ? pal.Warn : Color.FromArgb(92, 224, 168));
                string gpuSub = (_snap.GpuPowerW >= 0f && _snap.GpuFanPct >= 0)
                    ? string.Format("{0:0}W · Fan {1}%", _snap.GpuPowerW, _snap.GpuFanPct)
                    : (_snap.GpuPowerW >= 0f ? string.Format("{0:0}W · {1:0}MHz", _snap.GpuPowerW, _snap.GpuCoreClockMhz) : _snap.GpuModel);
                DrawMetricCard(g, new Rectangle(16 + (cardW + cardGap) * 2, cardY, cardW, cardH), "GPU", string.Format("{0:0}%", _snap.GpuPct),
                    gpuTempTxt, gpuTempCol, gpuSub, pal.Gpu, pal.StudioCardBg, _snap.GpuHistory, secFont, bigValFont, tempBadgeFont, subFont);

                // 3b. Hardware Temperatures & Sensors Strip (replaces removed NET/PING/VPN + Top RAM block!)
                Rectangle sensorBar = new Rectangle(16, 206, W - 32, 42);
                DrawHardwareSensorsBar(g, sensorBar, secFont, subFont, pal);

                // 3c. Peripherals Battery Strip (Mouse & Keyboard)
                Rectangle devBar = new Rectangle(16, 254, W - 32, 40);
                DrawPeripheralsBar(g, devBar, secFont, subFont, lp, pal.StudioCardBg);

                // 4. Compact 2-Tab Switcher
                int tabY = 302;
                int tabW = (W - 32 - 6) / 2;
                Rectangle tab0Rc = new Rectangle(16, tabY, tabW, 28);
                Rectangle tab1Rc = new Rectangle(16 + tabW + 6, tabY, tabW, 28);
                DrawTabChip(g, tab0Rc, T("Вид и Питомцы", "Style & Pets"), "tab_0", _activeTab == 0, pal.StudioAccent, pillFont);
                DrawTabChip(g, tab1Rc, T("Панель Win11 и Кнопки", "Win11 Taskbar & Buttons"), "tab_1", _activeTab == 1, pal.StudioAccent, pillFont);
                AddHit(tab0Rc, "tab_0", delegate { _activeTab = 0; });
                AddHit(tab1Rc, "tab_1", delegate
                {
                    _activeTab = 1;
                    _tbState = TaskbarManager.ReadState();
                    _lastTbRead = DateTime.UtcNow;
                });

                // 5. Tab Content Area (y = 338..680)
                if (_activeTab == 0)
                {
                    DrawStyleTab(g, W, pal, lp, secFont, pillFont, tinyFont);
                }
                else
                {
                    DrawTaskbarTab(g, W, pal, lp, secFont, pillFont, tinyFont);
                }

                // 6. Footer Actions
                int fy = H - 36;
                int footW = (W - 32 - 12) / 3;
                Rectangle tmRc = new Rectangle(16, fy, footW, 26);
                DrawChip(g, tmRc, lp.BtnTaskMgr, "act_tm", false, Color.FromArgb(140, 160, 195), pillFont);
                AddHit(tmRc, "act_tm", delegate
                {
                    try { Process.Start("taskmgr.exe"); } catch { }
                    Hide();
                });

                bool autoOn = AppSettings.IsAutostartEnabled();
                Rectangle autoRc = new Rectangle(16 + footW + 6, fy, footW, 26);
                DrawChip(g, autoRc, autoOn ? lp.BtnAutoOn : lp.BtnAutoOff, "act_auto", autoOn, pal.Vpn, pillFont);
                AddHit(autoRc, "act_auto", delegate
                {
                    bool next = !AppSettings.IsAutostartEnabled();
                    AppSettings.SetAutostart(next, _exePath);
                    ShowToast(next ? T("Автозапуск включён", "Autostart enabled") : T("Автозапуск выключен", "Autostart disabled"));
                });

                Rectangle exitRc = new Rectangle(16 + (footW + 6) * 2, fy, footW, 26);
                DrawChip(g, exitRc, lp.BtnQuit, "act_quit", false, pal.Hot, pillFont);
                AddHit(exitRc, "act_quit", delegate { _onRequestExit(); });

                // Floating Toast Banner (on actions)
                if (!string.IsNullOrEmpty(_toastText) && DateTime.UtcNow < _toastUntil)
                {
                    Rectangle tr = new Rectangle(32, H - 72, W - 64, 26);
                    FillRound(g, tr, 9, Color.FromArgb(236, 22, 34, 48));
                    DrawRound(g, tr, 9, Color.FromArgb(200, pal.StudioAccent.R, pal.StudioAccent.G, pal.StudioAccent.B));
                    DrawText(g, _toastText, pillFont, Color.FromArgb(242, 250, 255), tr, StringAlignment.Center);
                }

                // Floating Dragged Module Chip (Tab 1)
                if (_isDraggingMod && _dragModId != null)
                {
                    int fw = 62;
                    int fh = 26;
                    Rectangle dr = new Rectangle(_dragCurPt.X - fw / 2, _dragCurPt.Y - fh / 2 - 4, fw, fh);
                    FillRound(g, dr, 8, Color.FromArgb(225, pal.StudioAccent.R, pal.StudioAccent.G, pal.StudioAccent.B));
                    DrawRound(g, dr, 8, Color.White);
                    DrawText(g, ":: " + GetModShortLabel(_dragModId, lp), tinyFont, Color.FromArgb(14, 18, 28), dr, StringAlignment.Center);
                }
            }
        }

        private void DrawHardwareSensorsBar(Graphics g, Rectangle rc, Font secFont, Font subFont, ThemePalette pal)
        {
            FillRound(g, rc, 10, pal.StudioCardBg);
            DrawRound(g, rc, 10, Color.FromArgb(32, 255, 255, 255));

            // Row 1: CPU & GPU Temperatures + Clocks + Watts
            string cpuLine = _snap.CpuTempC > 0f
                ? string.Format("CPU {0:0}°C{1}{2}",
                    Math.Round(_snap.CpuTempC),
                    _snap.CpuPowerW >= 0f ? string.Format(" · {0:0}W", _snap.CpuPowerW) : "",
                    _snap.CpuClockMhz > 500f ? string.Format(" · {0:0.0}G", _snap.CpuClockMhz / 1000f) : "")
                : (_snap.CpuClockMhz > 500f ? string.Format("CPU {0:0.0} GHz", _snap.CpuClockMhz / 1000f) : "CPU --°C");

            string gpuLine = _snap.GpuTempC > 0f
                ? string.Format("GPU {0:0}°C{1}{2}",
                    Math.Round(_snap.GpuTempC),
                    _snap.GpuPowerW >= 0f ? string.Format(" · {0:0}W", _snap.GpuPowerW) : "",
                    _snap.GpuCoreClockMhz > 0f ? string.Format(" · {0:0}MHz", _snap.GpuCoreClockMhz) : "")
                : "GPU --°C";

            Color cCol = _snap.CpuTempC >= 80f ? pal.Hot : (_snap.CpuTempC >= 64f ? pal.Warn : Color.FromArgb(212, 226, 246));
            Color gCol = _snap.GpuTempC >= 76f ? pal.Hot : (_snap.GpuTempC >= 60f ? pal.Warn : Color.FromArgb(212, 226, 246));

            int halfW = (rc.Width - 24) / 2;
            DrawText(g, cpuLine, secFont, cCol, new RectangleF(rc.X + 10, rc.Y + 4, halfW, 16), StringAlignment.Near);
            DrawText(g, gpuLine, secFont, gCol, new RectangleF(rc.X + 12 + halfW, rc.Y + 4, halfW, 16), StringAlignment.Far);

            // Row 2: VRAM + GPU Fan + Free Space on C:/D:
            List<string> extras = new List<string>();
            if (_snap.GpuVramUsedMb >= 0f && _snap.GpuVramTotalMb > 0f)
            {
                extras.Add(string.Format("VRAM {0:0.0}/{1:0}G", _snap.GpuVramUsedMb / 1024f, _snap.GpuVramTotalMb / 1024f));
            }
            else if (_snap.GpuVramUsedMb >= 0f)
            {
                extras.Add(string.Format("VRAM {0:0.0}G", _snap.GpuVramUsedMb / 1024f));
            }
            if (_snap.GpuFanPct >= 0)
            {
                string rpm = _snap.GpuFanRpm > 0 ? string.Format(" ({0})", _snap.GpuFanRpm) : (_snap.GpuFanPct == 0 ? " (0dB)" : "");
                extras.Add(string.Format("FAN {0}%{1}", _snap.GpuFanPct, rpm));
            }
            if (_snap.DiskCFreeGb >= 0f)
            {
                extras.Add(string.Format("C: {0:0}G", Math.Round(_snap.DiskCFreeGb)));
            }
            if (_snap.Disk2FreeGb >= 0f && !string.IsNullOrEmpty(_snap.Disk2Label))
            {
                extras.Add(string.Format("{0} {1:0}G", _snap.Disk2Label, Math.Round(_snap.Disk2FreeGb)));
            }
            string row2 = extras.Count > 0 ? string.Join("   ·   ", extras.ToArray()) : T("Датчики температур активны", "Hardware sensors active");
            DrawText(g, row2, subFont, Color.FromArgb(180, 194, 218), new RectangleF(rc.X + 10, rc.Y + 22, rc.Width - 20, 16), StringAlignment.Near);
        }

        private void DrawStyleTab(Graphics g, int W, ThemePalette pal, LangPack lp, Font secFont, Font pillFont, Font tinyFont)
        {
            int y = 340;

            // A. Visual Style Picker (11 styles: Row 0 = 6, Row 1 = 5 incl. Speedo)
            DrawText(g, lp.SecStyle, secFont, Color.FromArgb(148, 160, 186), new RectangleF(18, y, 260, 15), StringAlignment.Near);
            y += 18;
            int row0W = (W - 32 - 5 * 4) / 6;
            int row1W = (W - 32 - 4 * 5) / 5;
            for (int i = 0; i < AppSettings.StyleCount; i++)
            {
                int idx = i;
                Rectangle pr = (i < 6)
                    ? new Rectangle(16 + i * (row0W + 4), y, row0W, 26)
                    : new Rectangle(16 + (i - 6) * (row1W + 5), y + 31, row1W, 26);
                bool active = ((int)_settings.Style == idx);
                Color stAcc = (idx == (int)BarStyle.Speedo) ? pal.Warn : pal.StudioAccent;
                DrawChip(g, pr, lp.StyleShort[i], "style_" + idx, active, stAcc, pillFont);
                AddHit(pr, "style_" + idx, delegate
                {
                    _settings.Style = (BarStyle)idx;
                    SaveAndNotify();
                });
            }

            // B. Color Palette Picker (8 themes: 2 rows x 4 swatch chips)
            y += 69;
            DrawText(g, lp.SecTheme, secFont, Color.FromArgb(148, 160, 186), new RectangleF(18, y, 260, 15), StringAlignment.Near);
            y += 18;
            int thGap = 5;
            int thW = (W - 32 - 3 * thGap) / 4;
            for (int i = 0; i < Themes.ThemeCount; i++)
            {
                int idx = i;
                int row = i / 4;
                int colIdx = i % 4;
                Rectangle tr = new Rectangle(16 + colIdx * (thW + thGap), y + row * 31, thW, 26);
                bool active = ((int)_settings.Theme == idx);
                DrawThemeChip(g, tr, lp.ThemeNames[i], "theme_" + idx, active, Themes.Get((ColorTheme)idx), pillFont);
                AddHit(tr, "theme_" + idx, delegate
                {
                    _settings.Theme = (ColorTheme)idx;
                    SaveAndNotify();
                });
            }

            // C. Pet Crew Picker (12 companions: 2 rows x 6 chips)
            y += 69;
            DrawText(g, lp.SecPets, secFont, Color.FromArgb(148, 160, 186), new RectangleF(18, y, 368, 15), StringAlignment.Near);
            y += 18;
            int petGap = 4;
            int petW = (W - 32 - 5 * petGap) / 6;
            for (int i = 0; i < PixelPigs.PetCount; i++)
            {
                int idx = i;
                int row = i / 6;
                int colIdx = i % 6;
                Rectangle pr = new Rectangle(16 + colIdx * (petW + petGap), y + row * 31, petW, 26);
                bool active = ((int)_settings.Pig == idx);
                Color accent = (idx < 5) ? Color.FromArgb(255, 130, 176)
                    : ((idx < 7) ? Color.FromArgb(255, 176, 86)
                    : ((idx < 9) ? Color.FromArgb(96, 204, 255) : Color.FromArgb(162, 232, 128)));
                DrawChip(g, pr, lp.PetShort[i], "pig_" + idx, active, accent, pillFont);
                AddHit(pr, "pig_" + idx, delegate
                {
                    _settings.Pig = (PigCharacter)idx;
                    SaveAndNotify();
                });
            }

            // D. Language Selector Strip (12 languages)
            y += 69;
            DrawText(g, lp.SecLang + " — " + lp.NativeName, secFont, Color.FromArgb(148, 160, 186), new RectangleF(18, y, 360, 15), StringAlignment.Near);
            y += 18;
            int langGap = 3;
            int langW = (W - 32 - (Localization.All.Length - 1) * langGap) / Localization.All.Length;
            int langStartX = 16 + ((W - 32) - (Localization.All.Length * langW + (Localization.All.Length - 1) * langGap)) / 2;
            for (int i = 0; i < Localization.All.Length; i++)
            {
                LangPack item = Localization.All[i];
                Rectangle lr = new Rectangle(langStartX + i * (langW + langGap), y, langW, 25);
                bool active = string.Equals(_settings.Language, item.Code, StringComparison.OrdinalIgnoreCase);
                DrawChip(g, lr, item.ShortBadge, "lang_" + item.Code, active, pal.StudioAccent, tinyFont);
                AddHit(lr, "lang_" + item.Code, delegate
                {
                    _settings.Language = item.Code;
                    SaveAndNotify();
                });
            }
        }

        private void DrawTaskbarTab(Graphics g, int W, ThemePalette pal, LangPack lp, Font secFont, Font pillFont, Font tinyFont)
        {
            int y = 338;

            // 1. Start Button Position (Left / Center)
            DrawText(g, T("КНОПКА «ПУСК» И ИКОНКИ WINDOWS 11", "WINDOWS 11 START BUTTON ALIGNMENT"), secFont, Color.FromArgb(136, 148, 174), new RectangleF(18, y, 360, 14), StringAlignment.Near);
            y += 16;
            int halfW = (W - 32 - 6) / 2;
            Rectangle leftRc = new Rectangle(16, y, halfW, 27);
            Rectangle centRc = new Rectangle(16 + halfW + 6, y, halfW, 27);
            DrawChip(g, leftRc, T("◄  Слева (Left)", "◄  Left Aligned"), "tb_al_0", _tbState.Alignment == 0, pal.StudioAccent, pillFont);
            DrawChip(g, centRc, T("●  По центру (Center)", "●  Centered"), "tb_al_1", _tbState.Alignment == 1, pal.StudioAccent, pillFont);
            AddHit(leftRc, "tb_al_0", delegate
            {
                TaskbarManager.SetAlignment(0);
                _tbState = TaskbarManager.ReadState();
                ShowToast(T("«Пуск» сдвинут влево!", "Start button moved Left!"));
            });
            AddHit(centRc, "tb_al_1", delegate
            {
                TaskbarManager.SetAlignment(1);
                _tbState = TaskbarManager.ReadState();
                ShowToast(T("«Пуск» по центру!", "Start button Centered!"));
            });

            // 2. Search Bar Style (4 modes)
            y += 35;
            DrawText(g, T("ПОИСК НА ПАНЕЛИ ЗАДАЧ", "TASKBAR SEARCH STYLE"), secFont, Color.FromArgb(136, 148, 174), new RectangleF(18, y, 360, 14), StringAlignment.Near);
            y += 16;
            string[] srchLabels = new string[]
            {
                T("Скрыть", "Hidden"),
                T("Лупа", "Icon"),
                T("Поле", "Box"),
                T("Лупа+текст", "Icon+Text")
            };
            int sGap = 5;
            int sW = (W - 32 - 3 * sGap) / 4;
            for (int i = 0; i < 4; i++)
            {
                int mode = i;
                Rectangle sr = new Rectangle(16 + i * (sW + sGap), y, sW, 25);
                DrawChip(g, sr, srchLabels[i], "tb_srch_" + mode, _tbState.SearchMode == mode, pal.Vpn, pillFont);
                AddHit(sr, "tb_srch_" + mode, delegate
                {
                    TaskbarManager.SetSearchMode(mode);
                    _tbState = TaskbarManager.ReadState();
                    ShowToast(T("Поиск обновлён: ", "Search updated: ") + srchLabels[mode]);
                });
            }

            // 3. Windows 11 OS Buttons & Behavior
            y += 33;
            DrawText(g, T("КНОПКИ И ПОВЕДЕНИЕ ПАНЕЛИ", "TASKBAR BUTTONS & BEHAVIOR"), secFont, Color.FromArgb(136, 148, 174), new RectangleF(18, y, 360, 14), StringAlignment.Near);
            y += 16;

            Rectangle tvRc = new Rectangle(16, y, halfW, 25);
            DrawChip(g, tvRc, (_tbState.ShowTaskView ? "● " : "○ ") + T("Просмотр задач", "Task View"), "tb_tv", _tbState.ShowTaskView, pal.Vpn, pillFont);
            AddHit(tvRc, "tb_tv", delegate
            {
                TaskbarManager.SetTaskView(!_tbState.ShowTaskView);
                _tbState = TaskbarManager.ReadState();
                ShowToast(T("Просмотр задач обновлён", "Task View toggled"));
            });

            Rectangle wdgRc = new Rectangle(16 + halfW + 6, y, halfW, 25);
            DrawChip(g, wdgRc, (_tbState.ShowWidgets ? "● " : "○ ") + T("Виджеты (Погода)", "Widgets"), "tb_wdg", _tbState.ShowWidgets, pal.Vpn, pillFont);
            AddHit(wdgRc, "tb_wdg", delegate
            {
                bool ok = TaskbarManager.SetWidgets(!_tbState.ShowWidgets);
                _tbState = TaskbarManager.ReadState();
                if (ok)
                {
                    ShowToast(T("Виджеты обновлены", "Widgets toggled"));
                }
                else
                {
                    TaskbarManager.OpenWindowsTaskbarSettings();
                    ShowToast(T("Win11 24H2+: открыты Параметры панели", "Win11 24H2+: opened Taskbar Settings"));
                }
            });

            y += 29;
            Rectangle ahRc = new Rectangle(16, y, halfW, 25);
            DrawChip(g, ahRc, (_tbState.AutoHide ? "● " : "○ ") + T("Автоскрытие панели", "Auto-Hide Bar"), "tb_ah", _tbState.AutoHide, pal.Vpn, pillFont);
            AddHit(ahRc, "tb_ah", delegate
            {
                TaskbarManager.SetAutoHide(!_tbState.AutoHide);
                _tbState = TaskbarManager.ReadState();
                ShowToast(T("Автоскрытие переключено!", "Auto-Hide toggled!"));
            });

            Rectangle endRc = new Rectangle(16 + halfW + 6, y, halfW, 25);
            DrawChip(g, endRc, (_tbState.EndTaskMenu ? "● " : "○ ") + T("«Завершить» в ПКМ", "End Task in Menu"), "tb_end", _tbState.EndTaskMenu, pal.Vpn, pillFont);
            AddHit(endRc, "tb_end", delegate
            {
                TaskbarManager.SetEndTaskMenu(!_tbState.EndTaskMenu);
                _tbState = TaskbarManager.ReadState();
                ShowToast(T("«Завершить задачу» обновлено", "End Task updated"));
            });

            // Combine Taskbar Buttons row
            y += 29;
            DrawText(g, T("Групп.:", "Combine:"), secFont, Color.FromArgb(148, 160, 186), new RectangleF(16, y, 56, 24), StringAlignment.Near);
            string[] combLabels = new string[] { T("Всегда", "Always"), T("Когда полно", "When Full"), T("Никогда", "Never") };
            int cbW = (W - 32 - 58 - 10) / 3;
            for (int i = 0; i < 3; i++)
            {
                int m = i;
                Rectangle cr = new Rectangle(16 + 58 + i * (cbW + 5), y, cbW, 24);
                DrawChip(g, cr, combLabels[i], "tb_comb_" + m, _tbState.CombineMode == m, pal.StudioAccent, tinyFont);
                AddHit(cr, "tb_comb_" + m, delegate
                {
                    TaskbarManager.SetCombineMode(m);
                    _tbState = TaskbarManager.ReadState();
                    ShowToast(T("Группировка изменена!", "Combining updated!"));
                });
            }

            // 4. Interactive Drag-and-Drop Taskbar Modules (13 blocks: 7 + 6)
            y += 32;
            DrawText(g, T("МОДУЛИ ПАНЕЛИ (ТАЩИ МЫШКОЙ • КЛИК = ВКЛ/ВЫКЛ)", "MODULES (DRAG TO REORDER • CLICK = ON/OFF)"),
                secFont, Color.FromArgb(136, 148, 174), new RectangleF(18, y, 368, 14), StringAlignment.Near);
            y += 16;

            string[] mods = _settings.GetOrderedModules();
            int row0Cnt = 7;
            int row1Cnt = Math.Max(1, mods.Length - row0Cnt);
            int mGap = 4;
            int mW0 = (W - 32 - (row0Cnt - 1) * mGap) / row0Cnt;
            int mW1 = (W - 32 - (row1Cnt - 1) * mGap) / row1Cnt;

            for (int i = 0; i < mods.Length; i++)
            {
                string id = mods[i];
                Rectangle mr = (i < row0Cnt)
                    ? new Rectangle(16 + i * (mW0 + mGap), y, mW0, 26)
                    : new Rectangle(16 + (i - row0Cnt) * (mW1 + mGap), y + 30, mW1, 26);

                _modTiles.Add(new ModTile { Id = id, Rect = mr, Index = i });

                bool isDragged = (_isDraggingMod && _dragModId == id);
                bool isTarget = (_isDraggingMod && _dragTargetIdx == i && _dragOrigIdx != i);
                bool on = _settings.IsModuleEnabled(id);

                if (isDragged)
                {
                    using (GraphicsPath dp = RoundPath(mr, 7))
                    using (Pen pen = new Pen(Color.FromArgb(150, pal.StudioAccent.R, pal.StudioAccent.G, pal.StudioAccent.B), 1.5f))
                    {
                        pen.DashStyle = DashStyle.Dash;
                        g.DrawPath(pen, dp);
                    }
                    continue;
                }

                Color acc = (id == "temp") ? pal.Warn : pal.Vpn;
                DrawChip(g, mr, GetModShortLabel(id, lp), "modtile_" + id, on, acc, tinyFont);
                if (isTarget)
                {
                    using (GraphicsPath tp = RoundPath(new Rectangle(mr.X - 1, mr.Y - 1, mr.Width + 2, mr.Height + 2), 8))
                    using (Pen pen = new Pen(pal.Warn, 2.0f))
                    {
                        pen.DashStyle = DashStyle.Dash;
                        g.DrawPath(pen, tp);
                    }
                }
            }

            // Gap / Offset / Reset Order toolbar
            y += 61;
            DrawCompactStepper(g, 16, y, 132, T("Отст", "Gap"), _settings.ModuleGap.ToString(), "st_gap", pal.StudioAccent, tinyFont,
                delegate { _settings.ModuleGap = Math.Max(4, _settings.ModuleGap - 2); SaveAndNotify(); },
                delegate { _settings.ModuleGap = Math.Min(28, _settings.ModuleGap + 2); SaveAndNotify(); });

            int minOff = _settings.FullTrayMode ? 0 : -120;
            int shownOff = _settings.FullTrayMode ? Math.Max(0, _settings.TaskbarOffset) : _settings.TaskbarOffset;
            DrawCompactStepper(g, 154, y, 146, T("Сдвиг", "Shift"), shownOff.ToString(), "st_off", pal.StudioAccent, tinyFont,
                delegate
                {
                    _settings.TaskbarOffset = Math.Max(minOff, shownOff - 20);
                    SaveAndNotify();
                },
                delegate
                {
                    _settings.TaskbarOffset = Math.Min(800, shownOff + 20);
                    SaveAndNotify();
                });

            Rectangle rstOrdRc = new Rectangle(306, y, W - 16 - 306, 24);
            DrawChip(g, rstOrdRc, T("Сброс", "Reset"), "tb_rst_ord", false, pal.Warn, tinyFont);
            AddHit(rstOrdRc, "tb_rst_ord", delegate
            {
                _settings.ModuleOrder = AppSettings.DefaultModuleOrder;
                _settings.ModuleGap = 13;
                _settings.TaskbarOffset = 0;
                SaveAndNotify();
                ShowToast(T("Порядок и отступы сброшены", "Layout reset to default"));
            });

            // 5. Win11 Taskbar Safety Backup / Defaults / Restart UI
            y += 30;
            int safW = (W - 32 - 10) / 3;
            Rectangle bkRc = new Rectangle(16, y, safW, 25);
            DrawChip(g, bkRc, T("Вернуть бэкап", "Restore Reg"), "tb_restore", false, pal.Warn, tinyFont);
            AddHit(bkRc, "tb_restore", delegate
            {
                bool ok = TaskbarManager.RestoreLastBackup();
                _tbState = TaskbarManager.ReadState();
                ShowToast(ok ? T("Бэкап реестра восстановлен!", "Backup restored!") : T("Бэкап ещё не создавался", "No backup yet"));
            });

            Rectangle defRc = new Rectangle(16 + safW + 5, y, safW, 25);
            DrawChip(g, defRc, T("Сброс Win11", "Win11 Default"), "tb_win_def", false, Color.FromArgb(148, 166, 198), tinyFont);
            AddHit(defRc, "tb_win_def", delegate
            {
                TaskbarManager.ResetWindowsDefaults();
                _tbState = TaskbarManager.ReadState();
                ShowToast(T("Стандартные настройки Win11", "Win11 defaults applied"));
            });

            Rectangle expRc = new Rectangle(16 + (safW + 5) * 2, y, safW, 25);
            DrawChip(g, expRc, T("Перезапуск UI", "Restart Shell"), "tb_exp", false, pal.Hot, tinyFont);
            AddHit(expRc, "tb_exp", delegate
            {
                ShowToast(T("Перезапускаю explorer.exe...", "Restarting explorer.exe..."));
                ThreadPool.QueueUserWorkItem(delegate { TaskbarManager.RestartExplorer(); });
            });
        }

        private void DrawCompactStepper(Graphics g, int x, int y, int w, string label, string val, string idPrefix, Color accent, Font font, Action onMinus, Action onPlus)
        {
            Rectangle rc = new Rectangle(x, y, w, 24);
            FillRound(g, rc, 7, Color.FromArgb(26, 32, 46));
            DrawRound(g, rc, 7, Color.FromArgb(32, 255, 255, 255));

            Rectangle mRc = new Rectangle(x + 2, y + 2, 22, 20);
            Rectangle pRc = new Rectangle(x + w - 24, y + 2, 22, 20);
            DrawChip(g, mRc, "-", idPrefix + "_m", false, accent, font);
            DrawChip(g, pRc, "+", idPrefix + "_p", false, accent, font);
            DrawText(g, label + ":" + val, font, Color.FromArgb(204, 214, 234), new RectangleF(mRc.Right + 2, y, pRc.Left - mRc.Right - 4, 24), StringAlignment.Center);
            AddHit(mRc, idPrefix + "_m", onMinus);
            AddHit(pRc, idPrefix + "_p", onPlus);
        }

        private void DrawPeripheralsBar(Graphics g, Rectangle rc, Font secFont, Font subFont, LangPack lp, Color cardBg)
        {
            bool hov = (_hoverId == "dev_refresh");
            Color bg = hov
                ? Color.FromArgb(Math.Min(255, cardBg.R + 12), Math.Min(255, cardBg.G + 12), Math.Min(255, cardBg.B + 14))
                : cardBg;
            FillRound(g, rc, 10, bg);
            DrawRound(g, rc, 10, Color.FromArgb(hov ? 70 : 32, 255, 255, 255));
            AddHit(rc, "dev_refresh", delegate
            {
                if (_telemetry != null) _telemetry.RequestDevicesRefresh();
                ShowToast(T("Обновляю периферию...", "Refreshing peripherals..."));
            });

            if (_snap.Devices == null || _snap.Devices.Count == 0)
            {
                DrawText(g, lp.PeriphEmpty, subFont, Color.FromArgb(148, 158, 180), new RectangleF(rc.X + 10, rc.Y, rc.Width - 20, rc.Height), StringAlignment.Near);
                return;
            }

            int count = Math.Min(2, _snap.Devices.Count);
            int colW = (rc.Width - 20 - (count - 1) * 12) / count;
            for (int i = 0; i < count; i++)
            {
                PeripheralBattery d = _snap.Devices[i];
                int cx = rc.X + 10 + i * (colW + 12);
                string status = (!d.Asleep && !string.IsNullOrEmpty(d.LevelText))
                    ? (d.Charging ? (d.LevelText + " (CHG)") : d.LevelText)
                    : (d.Percent >= 0 ? (d.Percent.ToString() + "%" + (d.Charging ? " CHG" : "")) : "?");
                if (d.EstMinutesLeft > 60 && !d.Charging)
                {
                    status += string.Format(" ~{0}h", d.EstMinutesLeft / 60);
                }

                Color valCol = d.Charging ? Color.FromArgb(96, 208, 255)
                    : (d.Percent >= 0 && d.Percent <= 20 ? Color.FromArgb(255, 96, 102)
                    : (d.Percent >= 0 && d.Percent <= 30 ? Color.FromArgb(255, 182, 64) : Color.FromArgb(62, 220, 140)));
                if (d.Asleep) valCol = Color.FromArgb(165, valCol.R, valCol.G, valCol.B);

                Color nameCol = d.Asleep ? Color.FromArgb(165, 175, 195) : Color.FromArgb(215, 224, 240);
                DrawText(g, d.Name, secFont, nameCol, new RectangleF(cx, rc.Y + 5, colW - 62, 16), StringAlignment.Near);
                DrawText(g, status, secFont, valCol, new RectangleF(cx + colW - 68, rc.Y + 5, 68, 16), StringAlignment.Far);

                int by = rc.Y + 26;
                int bh = 5;
                FillRound(g, new Rectangle(cx, by, colW, bh), 2, Color.FromArgb(40, 255, 255, 255));
                int pct = d.Percent >= 0 ? Math.Max(0, Math.Min(100, d.Percent)) : (d.Charging ? 100 : 0);
                if (pct > 0)
                {
                    int fw = Math.Max(6, colW * pct / 100);
                    FillRound(g, new Rectangle(cx, by, fw, bh), 2, valCol);
                }
            }
        }

        private void DrawPigStage(Graphics g, Rectangle rc, PigMood mood, Font subFont, LangPack lp)
        {
            using (GraphicsPath clipPath = RoundPath(rc, 12))
            {
                Region oldClip = g.Clip;
                g.SetClip(clipPath);

                bool ny = _settings.NewYearMode;
                Color skyTop = ny ? Color.FromArgb(14, 24, 50)
                    : (_settings.Pig == PigCharacter.Cyber ? Color.FromArgb(24, 18, 48) : Color.FromArgb(28, 34, 54));
                Color skyBot = ny ? Color.FromArgb(28, 46, 82)
                    : (_settings.Pig == PigCharacter.Cyber ? Color.FromArgb(46, 22, 68) : Color.FromArgb(38, 48, 72));
                using (LinearGradientBrush sky = new LinearGradientBrush(rc, skyTop, skyBot, LinearGradientMode.Vertical))
                {
                    g.FillRectangle(sky, rc);
                }

                g.SmoothingMode = SmoothingMode.None;
                if (ny)
                {
                    for (int s = 0; s < 14; s++)
                    {
                        int sx = rc.X + ((s * 53 + 17) % (rc.Width - 12)) + 6;
                        int sy = rc.Y + 6 + ((s * 29) % 34);
                        int sa = (((_animTick / 3) + s) % 3 == 0) ? 210 : 95;
                        using (SolidBrush st = new SolidBrush(Color.FromArgb(sa, 232, 244, 255)))
                        {
                            g.FillRectangle(st, sx, sy, 2, 2);
                        }
                    }
                }
                else
                {
                    int cloudShift = (_animTick * 2) % rc.Width;
                    using (SolidBrush cloudBr = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
                    {
                        int cx1 = rc.X + ((rc.Width - cloudShift + 40) % rc.Width);
                        int cx2 = rc.X + ((rc.Width - cloudShift + 210) % rc.Width);
                        g.FillRectangle(cloudBr, cx1, rc.Y + 12, 28, 6);
                        g.FillRectangle(cloudBr, cx1 + 6, rc.Y + 8, 16, 4);
                        g.FillRectangle(cloudBr, cx2, rc.Y + 18, 22, 6);
                        g.FillRectangle(cloudBr, cx2 + 4, rc.Y + 14, 12, 4);
                    }
                }

                int groundY = rc.Bottom - 16;
                Color grassTop = ny ? Color.FromArgb(234, 244, 255)
                    : (_settings.Pig == PigCharacter.Cyber ? Color.FromArgb(72, 42, 128) : Color.FromArgb(48, 126, 78));
                Color grassBot = ny ? Color.FromArgb(172, 202, 236)
                    : (_settings.Pig == PigCharacter.Cyber ? Color.FromArgb(36, 22, 68) : Color.FromArgb(32, 78, 52));
                using (SolidBrush gt = new SolidBrush(grassTop))
                using (SolidBrush gb = new SolidBrush(grassBot))
                {
                    g.FillRectangle(gt, rc.X, groundY, rc.Width, 5);
                    g.FillRectangle(gb, rc.X, groundY + 5, rc.Width, 12);
                }

                int speed = mood == PigMood.Chill ? 1 : (mood == PigMood.Trot ? 3 : (mood == PigMood.Sprint ? 5 : 8));
                int tuftShift = (_animTick * speed * 2) % 32;
                Color tuftCol = ny ? Color.FromArgb(250, 252, 255)
                    : (_settings.Pig == PigCharacter.Cyber ? Color.FromArgb(0, 232, 255) : Color.FromArgb(88, 186, 114));
                using (SolidBrush tuft = new SolidBrush(tuftCol))
                {
                    for (int tx = rc.X - tuftShift; tx < rc.Right; tx += 32)
                    {
                        g.FillRectangle(tuft, tx, groundY - 3, ny ? 6 : 3, 3);
                        g.FillRectangle(tuft, tx + 14, groundY - 2, ny ? 4 : 2, 2);
                    }
                }

                int scale = 4;
                int pigLogicalW = PixelPigs.GetLogicalWidth(_settings.Pig);
                int pigX = ny
                    ? (rc.X + (_settings.Pig == PigCharacter.Family ? 46 : 56))
                    : (rc.X + (_settings.Pig == PigCharacter.Family ? 14 : 26));
                int pigY = groundY - PixelPigs.GetLogicalHeight() * scale + 5;

                PixelPigs.PlotRectFn plot = delegate(int px, int py, int pw, int ph, RgbColor c, int a)
                {
                    using (SolidBrush br = new SolidBrush(Color.FromArgb(a, c.R, c.G, c.B)))
                    {
                        g.FillRectangle(br, px, py, pw, ph);
                    }
                };
                if (ny)
                {
                    PixelPigs.DrawChristmasTree(plot, rc.X + 10, pigY, scale, _animTick);
                }
                PixelPigs.DrawPig(plot, pigX, pigY, scale, _settings.Pig, mood, _animTick, _isPetted, _petPhase, ny);

                if (ny)
                {
                    for (int f = 0; f < 24; f++)
                    {
                        int fSpeed = 1 + (f % 3);
                        int fx = rc.X + ((f * 37 + ((_animTick + f * 5) % 10) - 5 + rc.Width) % rc.Width);
                        int fy = rc.Y + ((f * 19 + _animTick * fSpeed * 2) % Math.Max(1, rc.Height - 10));
                        int fsz = (f % 3 == 0) ? 3 : 2;
                        using (SolidBrush sb = new SolidBrush(Color.FromArgb(150 + (f % 3) * 35, 238, 248, 255)))
                        {
                            g.FillRectangle(sb, fx, fy, fsz, fsz);
                        }
                    }
                }

                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clip = oldClip;

                int bubbleX = Math.Min(rc.Right - 146, pigX + pigLogicalW * scale + 8);
                int bubbleW = Math.Max(136, rc.Right - bubbleX - 8);
                Rectangle bubbleRc = new Rectangle(bubbleX, rc.Y + 13, bubbleW, 50);
                FillRound(g, bubbleRc, 10, Color.FromArgb(204, 16, 20, 30));
                DrawRound(g, bubbleRc, 10, Color.FromArgb(_isPetted ? 165 : (ny ? 78 : 54), _isPetted ? 255 : (ny ? 175 : 255), _isPetted ? 124 : (ny ? 228 : 255), _isPetted ? 176 : 255));
                string quip = PixelPigs.GetStatusQuip(_settings.Pig, mood, _snap, ny, lp, _settings.OinkCount);
                Rectangle tb = new Rectangle(bubbleRc.X + 8, bubbleRc.Y + 3, bubbleRc.Width - 14, bubbleRc.Height - 6);
                TextFormatFlags bFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
                TextRenderer.DrawText(g, quip, subFont, tb, Color.FromArgb(244, 248, 255), bFlags);
            }

            DrawRound(g, rc, 12, Color.FromArgb(_hoverId == "stage" ? 85 : 36, 255, 255, 255));
        }

        private void DrawMetricCard(Graphics g, Rectangle rc, string title, string bigVal, string topBadge, Color topBadgeCol,
            string sub, Color accent, Color cardBg, float[] hist, Font secFont, Font bigFont, Font badgeFont, Font subFont)
        {
            FillRound(g, rc, 10, cardBg);
            DrawRound(g, rc, 10, Color.FromArgb(30, 255, 255, 255));

            DrawText(g, title, secFont, Color.FromArgb(148, 158, 180), new RectangleF(rc.X + 9, rc.Y + 5, 42, 15), StringAlignment.Near);

            if (!string.IsNullOrEmpty(topBadge))
            {
                DrawText(g, topBadge, badgeFont, topBadgeCol, new RectangleF(rc.X + 46, rc.Y + 4, rc.Width - 54, 16), StringAlignment.Far);
            }

            DrawText(g, bigVal, bigFont, accent, new RectangleF(rc.X + 8, rc.Y + 21, 56, 24), StringAlignment.Near);
            DrawText(g, sub, subFont, Color.FromArgb(142, 154, 178), new RectangleF(rc.X + 9, rc.Y + 46, rc.Width - 14, 15), StringAlignment.Near);

            // Mini sparkline on middle-right beside big percentage
            int sx = rc.Right - 44;
            int sy = rc.Y + 26;
            int sw = 36;
            int sh = 14;
            int samples = Math.Min(12, hist.Length);
            int start = hist.Length - samples;
            PointF[] pts = new PointF[samples];
            for (int i = 0; i < samples; i++)
            {
                float v = Math.Max(2f, Math.Min(100f, hist[start + i]));
                pts[i] = new PointF(sx + (float)i * sw / (samples - 1), sy + sh - (v / 100f) * sh);
            }
            using (Pen pen = new Pen(Color.FromArgb(205, accent.R, accent.G, accent.B), 1.4f))
            {
                g.DrawLines(pen, pts);
            }
        }

        private void DrawTabChip(Graphics g, Rectangle rc, string text, string id, bool active, Color accent, Font font)
        {
            bool hov = (_hoverId == id);
            Color bg = active
                ? Color.FromArgb(hov ? 105 : 80, accent.R, accent.G, accent.B)
                : Color.FromArgb(hov ? 44 : 26, 34, 48);
            Color border = active
                ? Color.FromArgb(215, accent.R, accent.G, accent.B)
                : Color.FromArgb(hov ? 72 : 34, 255, 255, 255);
            Color fg = active ? Color.FromArgb(250, 252, 255) : Color.FromArgb(172, 184, 206);
            FillRound(g, rc, 9, bg);
            DrawRound(g, rc, 9, border);
            DrawText(g, text, font, fg, rc, StringAlignment.Center);
        }

        private void DrawThemeChip(Graphics g, Rectangle rc, string text, string id, bool active, ThemePalette th, Font font)
        {
            bool hov = (_hoverId == id);
            Color bg = active
                ? Color.FromArgb(hov ? 78 : 54, th.StudioAccent.R, th.StudioAccent.G, th.StudioAccent.B)
                : Color.FromArgb(hov ? 44 : 28, 34, 48);
            Color border = active
                ? Color.FromArgb(180, th.StudioAccent.R, th.StudioAccent.G, th.StudioAccent.B)
                : Color.FromArgb(hov ? 65 : 28, 255, 255, 255);
            Color fg = active ? Color.FromArgb(245, 250, 255) : Color.FromArgb(178, 188, 208);

            FillRound(g, rc, 8, bg);
            DrawRound(g, rc, 8, border);

            int dotY = rc.Y + (rc.Height - 5) / 2;
            int dx = rc.X + 6;
            using (SolidBrush b1 = new SolidBrush(th.Cpu))
            using (SolidBrush b2 = new SolidBrush(th.Ram))
            using (SolidBrush b3 = new SolidBrush(th.Gpu))
            {
                g.FillEllipse(b1, dx, dotY, 5, 5);
                g.FillEllipse(b2, dx + 6, dotY, 5, 5);
                g.FillEllipse(b3, dx + 12, dotY, 5, 5);
            }
            DrawText(g, text, font, fg, new RectangleF(dx + 20, rc.Y, rc.Width - 26, rc.Height), StringAlignment.Near);
        }

        private void DrawChip(Graphics g, Rectangle rc, string text, string id, bool active, Color accent, Font font)
        {
            bool hov = (_hoverId == id);
            Color bg = active
                ? Color.FromArgb(hov ? 78 : 54, accent.R, accent.G, accent.B)
                : Color.FromArgb(hov ? 44 : 28, 34, 48);
            Color border = active
                ? Color.FromArgb(165, accent.R, accent.G, accent.B)
                : Color.FromArgb(hov ? 65 : 28, 255, 255, 255);
            Color fg = active ? Color.FromArgb(245, 250, 255) : Color.FromArgb(172, 182, 202);

            FillRound(g, rc, 8, bg);
            DrawRound(g, rc, 8, border);
            DrawText(g, text, font, fg, rc, StringAlignment.Center);
        }

        private void SaveAndNotify()
        {
            _settings.Save();
            _onSettingsChanged();
        }

        private static void DrawText(Graphics g, string text, Font f, Color c, RectangleF rc, StringAlignment align)
        {
            if (string.IsNullOrEmpty(text)) return;
            Rectangle ir = Rectangle.Round(rc);
            if (ir.Width <= 0 || ir.Height <= 0) return;
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            if (align == StringAlignment.Center) flags |= TextFormatFlags.HorizontalCenter;
            else if (align == StringAlignment.Far) flags |= TextFormatFlags.Right;
            else flags |= TextFormatFlags.Left;
            TextRenderer.DrawText(g, text, f, ir, c, flags);
        }

        private static GraphicsPath RoundPath(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private static void FillRound(Graphics g, Rectangle r, int radius, Color c)
        {
            using (GraphicsPath p = RoundPath(r, radius))
            using (SolidBrush br = new SolidBrush(c))
            {
                g.FillPath(br, p);
            }
        }

        private static void DrawRound(Graphics g, Rectangle r, int radius, Color c)
        {
            using (GraphicsPath p = RoundPath(r, radius))
            using (Pen pen = new Pen(c, 1f))
            {
                g.DrawPath(pen, p);
            }
        }
    }
}
