using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace PiggyBar
{
    public sealed class FlyoutStudio : Form
    {
        private const int BaseW = 432;
        private const int BaseH = 682;

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;
        private const int DWMWCP_ROUND = 2;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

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
        private double _scale = 1.0;
        private UpdateReleaseInfo _availableUpdate = null;

        public Action OnUpdateBadgeClicked;

        public void SetAvailableUpdate(UpdateReleaseInfo info)
        {
            _availableUpdate = info;
            if (Visible) Invalidate();
        }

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

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(18, 20, 28);
            ClientSize = new Size(BaseW, BaseH);
            KeyPreview = true;
            _tbState = TaskbarManager.ReadState();
        }

        private int Px(int v)
        {
            return (int)Math.Round(v * _scale);
        }

        private float Pxf(float v)
        {
            return (float)(v * _scale);
        }

        private void ComputeLayoutScale(Rectangle wa)
        {
            int dpi = 96;
            try
            {
                if (IsHandleCreated)
                {
                    uint d = GetDpiForWindow(Handle);
                    if (d >= 96) dpi = (int)d;
                }
            }
            catch { }
            if (dpi <= 96)
            {
                try
                {
                    using (Graphics g = CreateGraphics())
                    {
                        if (g.DpiX >= 96f) dpi = (int)Math.Round(g.DpiX);
                    }
                }
                catch { }
            }

            double dpiScale = Math.Max(1.0, dpi / 96.0);
            double margin = 20.0 * dpiScale;
            double maxByH = (wa.Height - margin) / BaseH;
            double maxByW = (wa.Width - margin) / BaseW;
            _scale = Math.Max(0.72, Math.Min(dpiScale, Math.Min(maxByH, maxByW)));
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

            IntPtr ensureHandle = Handle;
            Screen scr = anchorBounds.IsEmpty
                ? Screen.PrimaryScreen
                : Screen.FromRectangle(anchorBounds);
            Rectangle wa = scr.WorkingArea;
            ComputeLayoutScale(wa);

            int targetW = Px(BaseW);
            int targetH = Px(BaseH);
            if (ClientSize.Width != targetW || ClientSize.Height != targetH)
            {
                ClientSize = new Size(targetW, targetH);
            }

            int x;
            int y;
            if (anchorBounds.IsEmpty)
            {
                x = wa.Right - targetW - Px(16);
                y = wa.Bottom - targetH - Px(12);
            }
            else if (anchorBounds.Height > anchorBounds.Width && anchorBounds.Right >= wa.Right - Px(48))
            {
                // Docked on Right side of screen -> open to the left
                x = anchorBounds.Left - targetW - Px(10);
                y = anchorBounds.Top + (anchorBounds.Height - targetH) / 2;
            }
            else if (anchorBounds.Top < wa.Top + wa.Height / 3)
            {
                // Docked at Top of screen -> open below
                x = anchorBounds.Left + (anchorBounds.Width - targetW) / 2;
                y = anchorBounds.Bottom + Px(10);
            }
            else
            {
                // Docked on or above bottom taskbar -> open above
                x = anchorBounds.Left + (anchorBounds.Width - targetW) / 2;
                y = anchorBounds.Top - targetH - Px(10);
            }

            if (x + targetW > wa.Right - Px(8)) x = wa.Right - targetW - Px(8);
            if (x < wa.Left + Px(8)) x = wa.Left + Px(8);
            if (y + targetH > wa.Bottom - Px(6)) y = wa.Bottom - targetH - Px(6);
            if (y < wa.Top + Px(8)) y = wa.Top + Px(8);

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
                int dragThresh = Math.Max(4, Px(6));
                if (!_isDraggingMod && (Math.Abs(e.X - _dragDownPt.X) > dragThresh || Math.Abs(e.Y - _dragDownPt.Y) > dragThresh))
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
            int pad = Px(15);

            ThemePalette pal = Themes.Get(_settings.Theme);

            using (LinearGradientBrush bg = new LinearGradientBrush(
                new Rectangle(0, 0, W, H),
                pal.StudioBgTop,
                pal.StudioBgBot,
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(bg, 0, 0, W, H);
            }

            using (Pen borderPen = new Pen(Color.FromArgb(62, pal.StudioAccent.R, pal.StudioAccent.G, pal.StudioAccent.B), 1f))
            {
                g.DrawRectangle(borderPen, 0, 0, W - 1, H - 1);
            }

            PigMood mood = PixelPigs.ComputeMood(_snap.CpuPct, _snap.GpuPct, _isPetted);
            LangPack lp = Localization.Get(_settings.Language);
            string uiFont = Localization.GetUiFontFamily(_settings.Language);

            using (Font titleFont = new Font("Segoe UI", Pxf(15.5f), FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font subFont = new Font(uiFont, Pxf(11.0f), FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font bubbleFont = new Font(uiFont, Pxf(11.4f), FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font secFont = new Font(uiFont, Pxf(10.6f), FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font pillFont = new Font(uiFont, Pxf(11.2f), FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font tinyFont = new Font("Segoe UI", Pxf(10.5f), FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font bigValFont = new Font("Segoe UI", Pxf(18.0f), FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font tempBadgeFont = new Font("Segoe UI", Pxf(11.6f), FontStyle.Bold, GraphicsUnit.Pixel))
            {
                // 1. Header (spacious, unclipped)
                int hdrY = Px(11);
                Rectangle petBtn = new Rectangle(W - pad - Px(108), hdrY, Px(108), Px(26));
                Rectangle nyBtn = new Rectangle(petBtn.X - Px(6) - Px(78), hdrY, Px(78), Px(26));
                int titleW = Px(84);
                DrawText(g, "PiggyBar", titleFont, Color.FromArgb(245, 248, 255), new RectangleF(pad, hdrY, titleW, Px(26)), StringAlignment.Near, false);

                Color moodCol = mood == PigMood.Turbo ? pal.Hot
                    : (mood == PigMood.Happy ? Color.FromArgb(255, 118, 174)
                    : (mood == PigMood.Sprint ? pal.Warn : pal.Vpn));
                int moodX = pad + titleW + Px(6);
                int moodW = Math.Max(Px(70), nyBtn.X - moodX - Px(6));
                Rectangle moodRc = new Rectangle(moodX, hdrY + Px(2), moodW, Px(22));
                if (_availableUpdate != null && _availableUpdate.IsNewer)
                {
                    bool updHov = (_hoverId == "upd_badge");
                    FillRound(g, moodRc, Px(11), Color.FromArgb(updHov ? 96 : 56, pal.Vpn.R, pal.Vpn.G, pal.Vpn.B));
                    DrawRound(g, moodRc, Px(11), Color.FromArgb(205, pal.Vpn.R, pal.Vpn.G, pal.Vpn.B));
                    DrawText(g, "\u2191 v" + _availableUpdate.Version, secFont, Color.FromArgb(236, 255, 244), moodRc, StringAlignment.Center, true);
                    AddHit(moodRc, "upd_badge", delegate
                    {
                        Hide();
                        if (OnUpdateBadgeClicked != null) OnUpdateBadgeClicked();
                    });
                }
                else
                {
                    FillRound(g, moodRc, Px(11), Color.FromArgb(36, moodCol.R, moodCol.G, moodCol.B));
                    DrawRound(g, moodRc, Px(11), Color.FromArgb(120, moodCol.R, moodCol.G, moodCol.B));
                    DrawText(g, PixelPigs.GetMoodLabel(mood, lp), secFont, moodCol, moodRc, StringAlignment.Center, true);
                }

                bool nyHover = _hoverId == "ny_btn";
                Color nyAccent = _settings.NewYearMode ? pal.StudioAccent : Color.FromArgb(140, 152, 178);
                FillRound(g, nyBtn, Px(12), Color.FromArgb(_settings.NewYearMode ? (nyHover ? 86 : 56) : (nyHover ? 44 : 28), nyAccent.R, nyAccent.G, nyAccent.B));
                DrawRound(g, nyBtn, Px(12), Color.FromArgb(_settings.NewYearMode ? 185 : 54, nyAccent.R, nyAccent.G, nyAccent.B));
                DrawText(g, (_settings.NewYearMode ? "* " : "") + lp.BtnXmas, pillFont, _settings.NewYearMode ? Color.FromArgb(232, 248, 255) : Color.FromArgb(170, 182, 204), nyBtn, StringAlignment.Center, false);
                AddHit(nyBtn, "ny_btn", delegate
                {
                    _settings.NewYearMode = !_settings.NewYearMode;
                    SaveAndNotify();
                });

                bool petHover = _hoverId == "pet_btn";
                FillRound(g, petBtn, Px(12), Color.FromArgb(petHover ? 95 : 58, 255, 114, 168));
                DrawRound(g, petBtn, Px(12), Color.FromArgb(170, 255, 132, 180));
                DrawText(g, string.Format(lp.BtnPetFmt, _settings.OinkCount), pillFont, Color.FromArgb(255, 214, 232), petBtn, StringAlignment.Center, true);
                AddHit(petBtn, "pet_btn", delegate { _onPetPig(); });

                // 2. Animated Pixel Pet Stage (roomier speech bubble)
                Rectangle stageRc = new Rectangle(pad, Px(44), W - pad * 2, Px(90));
                DrawPigStage(g, stageRc, mood, bubbleFont, lp);
                AddHit(stageRc, "stage", delegate { _onPetPig(); });

                // 3. Hardware Telemetry Cards (CPU / RAM / GPU)
                int cardY = Px(142);
                int cardGap = Px(8);
                int cardW = (W - pad * 2 - cardGap * 2) / 3;
                int cardH = Px(66);

                string cpuTempTxt = _snap.CpuTempC > 0f ? string.Format("{0:0}°C", Math.Round(_snap.CpuTempC)) : "";
                Color cpuTempCol = _snap.CpuTempC >= 80f ? pal.Hot : (_snap.CpuTempC >= 64f ? pal.Warn : Color.FromArgb(92, 224, 168));
                string cpuSub = (_snap.CpuClockMhz > 500f && _snap.CpuPowerW >= 0f)
                    ? string.Format("{0:0.0}GHz · {1:0}W", _snap.CpuClockMhz / 1000f, _snap.CpuPowerW)
                    : (_snap.CpuClockMhz > 500f ? string.Format("{0:0.0} GHz", _snap.CpuClockMhz / 1000f) : _snap.CpuModel);
                DrawMetricCard(g, new Rectangle(pad, cardY, cardW, cardH), "CPU", string.Format("{0:0}%", _snap.CpuPct),
                    cpuTempTxt, cpuTempCol, cpuSub, pal.Cpu, pal.StudioCardBg, _snap.CpuHistory, secFont, bigValFont, tempBadgeFont, subFont);

                float ramFreeGb = Math.Max(0f, _snap.RamTotalGb - _snap.RamUsedGb);
                string ramBadge = _snap.RamTotalGb > 0f ? string.Format("{0:0}G free", Math.Round(ramFreeGb)) : "";
                DrawMetricCard(g, new Rectangle(pad + cardW + cardGap, cardY, cardW, cardH), "RAM", string.Format("{0:0}%", _snap.RamPct),
                    ramBadge, Color.FromArgb(148, 164, 192), string.Format("{0:0.0} / {1:0.0}G", _snap.RamUsedGb, _snap.RamTotalGb),
                    pal.Ram, pal.StudioCardBg, _snap.RamHistory, secFont, bigValFont, tinyFont, subFont);

                string gpuTempTxt = _snap.GpuTempC > 0f ? string.Format("{0:0}°C", Math.Round(_snap.GpuTempC)) : "";
                Color gpuTempCol = _snap.GpuTempC >= 76f ? pal.Hot : (_snap.GpuTempC >= 60f ? pal.Warn : Color.FromArgb(92, 224, 168));
                string gpuSub = (_snap.GpuPowerW >= 0f && _snap.GpuFanPct >= 0)
                    ? string.Format("{0:0}W · Fan {1}%", _snap.GpuPowerW, _snap.GpuFanPct)
                    : (_snap.GpuPowerW >= 0f ? string.Format("{0:0}W · {1:0}MHz", _snap.GpuPowerW, _snap.GpuCoreClockMhz) : _snap.GpuModel);
                DrawMetricCard(g, new Rectangle(pad + (cardW + cardGap) * 2, cardY, cardW, cardH), "GPU", string.Format("{0:0}%", _snap.GpuPct),
                    gpuTempTxt, gpuTempCol, gpuSub, pal.Gpu, pal.StudioCardBg, _snap.GpuHistory, secFont, bigValFont, tempBadgeFont, subFont);

                // 3b. Unified Compact Info Strip (Disks/VRAM/Fan + Peripherals, zero duplicate CPU/GPU temps)
                Rectangle infoStrip = new Rectangle(pad, Px(216), W - pad * 2, Px(32));
                DrawUnifiedInfoStrip(g, infoStrip, subFont, secFont, lp, pal);

                // 4. Compact 2-Tab Switcher
                int tabY = Px(256);
                int tabW = (W - pad * 2 - Px(6)) / 2;
                Rectangle tab0Rc = new Rectangle(pad, tabY, tabW, Px(28));
                Rectangle tab1Rc = new Rectangle(pad + tabW + Px(6), tabY, tabW, Px(28));
                DrawTabChip(g, tab0Rc, T("Вид и Питомцы", "Style & Pets"), "tab_0", _activeTab == 0, pal.StudioAccent, pillFont);
                DrawTabChip(g, tab1Rc, T("Панель и Модули", "Taskbar & Modules"), "tab_1", _activeTab == 1, pal.StudioAccent, pillFont);
                AddHit(tab0Rc, "tab_0", delegate { _activeTab = 0; });
                AddHit(tab1Rc, "tab_1", delegate
                {
                    _activeTab = 1;
                    _tbState = TaskbarManager.ReadState();
                    _lastTbRead = DateTime.UtcNow;
                });

                // 5. Tab Content Area (y = 292..610)
                if (_activeTab == 0)
                {
                    DrawStyleTab(g, W, pad, pal, lp, secFont, pillFont, tinyFont);
                }
                else
                {
                    DrawTaskbarTab(g, W, pad, pal, lp, secFont, pillFont, tinyFont);
                }

                // 6. Footer Actions
                int fy = H - Px(38);
                int footW = (W - pad * 2 - Px(12)) / 3;
                Rectangle tmRc = new Rectangle(pad, fy, footW, Px(26));
                DrawChip(g, tmRc, lp.BtnTaskMgr, "act_tm", false, Color.FromArgb(140, 160, 195), pillFont);
                AddHit(tmRc, "act_tm", delegate
                {
                    try { Process.Start("taskmgr.exe"); } catch { }
                    Hide();
                });

                bool autoOn = AppSettings.IsAutostartEnabled();
                Rectangle autoRc = new Rectangle(pad + footW + Px(6), fy, footW, Px(26));
                DrawChip(g, autoRc, autoOn ? lp.BtnAutoOn : lp.BtnAutoOff, "act_auto", autoOn, pal.Vpn, pillFont);
                AddHit(autoRc, "act_auto", delegate
                {
                    bool next = !AppSettings.IsAutostartEnabled();
                    AppSettings.SetAutostart(next, _exePath);
                    ShowToast(next ? T("Автозапуск включён", "Autostart enabled") : T("Автозапуск выключен", "Autostart disabled"));
                });

                Rectangle exitRc = new Rectangle(pad + (footW + Px(6)) * 2, fy, footW, Px(26));
                DrawChip(g, exitRc, lp.BtnQuit, "act_quit", false, pal.Hot, pillFont);
                AddHit(exitRc, "act_quit", delegate { _onRequestExit(); });

                // Floating Toast Banner (on actions)
                if (!string.IsNullOrEmpty(_toastText) && DateTime.UtcNow < _toastUntil)
                {
                    Rectangle tr = new Rectangle(Px(32), H - Px(72), W - Px(64), Px(26));
                    FillRound(g, tr, Px(9), Color.FromArgb(238, 22, 34, 48));
                    DrawRound(g, tr, Px(9), Color.FromArgb(205, pal.StudioAccent.R, pal.StudioAccent.G, pal.StudioAccent.B));
                    DrawText(g, _toastText, pillFont, Color.FromArgb(242, 250, 255), tr, StringAlignment.Center, true);
                }

                // Floating Dragged Module Chip (Tab 1)
                if (_isDraggingMod && _dragModId != null)
                {
                    int fw = Px(68);
                    int fh = Px(26);
                    Rectangle dr = new Rectangle(_dragCurPt.X - fw / 2, _dragCurPt.Y - fh / 2 - Px(4), fw, fh);
                    FillRound(g, dr, Px(8), Color.FromArgb(228, pal.StudioAccent.R, pal.StudioAccent.G, pal.StudioAccent.B));
                    DrawRound(g, dr, Px(8), Color.White);
                    DrawText(g, ":: " + GetModShortLabel(_dragModId, lp), tinyFont, Color.FromArgb(14, 18, 28), dr, StringAlignment.Center, true);
                }
            }
        }

        private void DrawUnifiedInfoStrip(Graphics g, Rectangle rc, Font subFont, Font secFont, LangPack lp, ThemePalette pal)
        {
            bool hov = (_hoverId == "dev_refresh");
            Color bg = hov
                ? Color.FromArgb(Math.Min(255, pal.StudioCardBg.R + 10), Math.Min(255, pal.StudioCardBg.G + 10), Math.Min(255, pal.StudioCardBg.B + 14))
                : pal.StudioCardBg;
            FillRound(g, rc, Px(9), bg);
            DrawRound(g, rc, Px(9), Color.FromArgb(hov ? 68 : 30, 255, 255, 255));
            AddHit(rc, "dev_refresh", delegate
            {
                if (_telemetry != null) _telemetry.RequestDevicesRefresh();
                ShowToast(T("Обновляю периферию...", "Refreshing peripherals..."));
            });

            List<string> leftParts = new List<string>();
            if (_snap.DiskCFreeGb >= 0f)
            {
                leftParts.Add(string.Format("C: {0:0}G", Math.Round(_snap.DiskCFreeGb)));
            }
            if (_snap.Disk2FreeGb >= 0f && !string.IsNullOrEmpty(_snap.Disk2Label))
            {
                leftParts.Add(string.Format("{0} {1:0}G", _snap.Disk2Label, Math.Round(_snap.Disk2FreeGb)));
            }
            if (_snap.GpuVramTotalMb > 0f && _snap.GpuVramUsedMb >= 0f)
            {
                leftParts.Add(_snap.GpuVramTotalMb < 1024f
                    ? string.Format("VRAM {0:0}/{1:0}M", Math.Round(_snap.GpuVramUsedMb), Math.Round(_snap.GpuVramTotalMb))
                    : string.Format("VRAM {0:0.0}/{1:0}G", _snap.GpuVramUsedMb / 1024f, _snap.GpuVramTotalMb / 1024f));
            }
            if (_snap.GpuFanPct >= 0 && _snap.GpuPowerW < 0f)
            {
                leftParts.Add(string.Format("FAN {0}%", _snap.GpuFanPct));
            }
            string leftTxt = leftParts.Count > 0 ? string.Join(" · ", leftParts.ToArray()) : T("Система активна", "System active");

            string rightTxt = T("Устр.: нет (обновить)", "Devices: none");
            Color rightCol = Color.FromArgb(148, 160, 184);
            if (_snap.Devices != null && _snap.Devices.Count > 0)
            {
                List<string> devs = new List<string>();
                for (int i = 0; i < Math.Min(2, _snap.Devices.Count); i++)
                {
                    PeripheralBattery d = _snap.Devices[i];
                    string st = (!d.Asleep && !string.IsNullOrEmpty(d.LevelText))
                        ? d.LevelText
                        : (d.Percent >= 0 ? (d.Percent + "%" + (d.Charging ? "⚡" : "")) : (d.Charging ? "USB" : "?"));
                    devs.Add(d.Kind + ": " + st);
                }
                rightTxt = string.Join(" · ", devs.ToArray());
                PeripheralBattery first = _snap.Devices[0];
                rightCol = first.Charging ? Color.FromArgb(96, 208, 255)
                    : (first.Percent >= 0 && first.Percent <= 20 ? pal.Hot
                    : (first.Percent >= 0 && first.Percent <= 30 ? pal.Warn : pal.Ram));
            }

            int halfW = (rc.Width - Px(24)) / 2;
            DrawText(g, leftTxt, subFont, Color.FromArgb(172, 186, 212), new RectangleF(rc.X + Px(10), rc.Y, halfW, rc.Height), StringAlignment.Near, true);
            DrawText(g, rightTxt, secFont, rightCol, new RectangleF(rc.X + Px(12) + halfW, rc.Y, halfW, rc.Height), StringAlignment.Far, true);
        }

        private void DrawStyleTab(Graphics g, int W, int pad, ThemePalette pal, LangPack lp, Font secFont, Font pillFont, Font tinyFont)
        {
            int y = Px(294);
            int innerW = W - pad * 2;

            // A. Visual Style Picker (11 styles: Row 0 = 6, Row 1 = 5 incl. Speedo)
            DrawText(g, lp.SecStyle, secFont, Color.FromArgb(148, 160, 186), new RectangleF(pad + Px(2), y, innerW, Px(16)), StringAlignment.Near, true);
            y += Px(19);
            int row0W = (innerW - Px(5 * 4)) / 6;
            int row1W = (innerW - Px(4 * 5)) / 5;
            for (int i = 0; i < AppSettings.StyleCount; i++)
            {
                int idx = i;
                Rectangle pr = (i < 6)
                    ? new Rectangle(pad + i * (row0W + Px(4)), y, row0W, Px(27))
                    : new Rectangle(pad + (i - 6) * (row1W + Px(5)), y + Px(32), row1W, Px(27));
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
            y += Px(70);
            DrawText(g, lp.SecTheme, secFont, Color.FromArgb(148, 160, 186), new RectangleF(pad + Px(2), y, innerW, Px(16)), StringAlignment.Near, true);
            y += Px(19);
            int thGap = Px(5);
            int thW = (innerW - 3 * thGap) / 4;
            for (int i = 0; i < Themes.ThemeCount; i++)
            {
                int idx = i;
                int row = i / 4;
                int colIdx = i % 4;
                Rectangle tr = new Rectangle(pad + colIdx * (thW + thGap), y + row * Px(32), thW, Px(27));
                bool active = ((int)_settings.Theme == idx);
                DrawThemeChip(g, tr, lp.ThemeNames[i], "theme_" + idx, active, Themes.Get((ColorTheme)idx), pillFont);
                AddHit(tr, "theme_" + idx, delegate
                {
                    _settings.Theme = (ColorTheme)idx;
                    SaveAndNotify();
                });
            }

            // C. Pet Crew Picker (12 companions: 2 rows x 6 chips)
            y += Px(70);
            DrawText(g, lp.SecPets, secFont, Color.FromArgb(148, 160, 186), new RectangleF(pad + Px(2), y, innerW, Px(16)), StringAlignment.Near, true);
            y += Px(19);
            int petGap = Px(4);
            int petW = (innerW - 5 * petGap) / 6;
            for (int i = 0; i < PixelPigs.PetCount; i++)
            {
                int idx = i;
                int row = i / 6;
                int colIdx = i % 6;
                Rectangle pr = new Rectangle(pad + colIdx * (petW + petGap), y + row * Px(32), petW, Px(27));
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
            y += Px(70);
            DrawText(g, lp.SecLang + " — " + lp.NativeName, secFont, Color.FromArgb(148, 160, 186), new RectangleF(pad + Px(2), y, innerW, Px(16)), StringAlignment.Near, true);
            y += Px(19);
            int langGap = Px(3);
            int langW = (innerW - (Localization.All.Length - 1) * langGap) / Localization.All.Length;
            int langStartX = pad + (innerW - (Localization.All.Length * langW + (Localization.All.Length - 1) * langGap)) / 2;
            for (int i = 0; i < Localization.All.Length; i++)
            {
                LangPack item = Localization.All[i];
                Rectangle lr = new Rectangle(langStartX + i * (langW + langGap), y, langW, Px(26));
                bool active = string.Equals(_settings.Language, item.Code, StringComparison.OrdinalIgnoreCase);
                DrawChip(g, lr, item.ShortBadge, "lang_" + item.Code, active, pal.StudioAccent, tinyFont);
                AddHit(lr, "lang_" + item.Code, delegate
                {
                    _settings.Language = item.Code;
                    SaveAndNotify();
                });
            }
        }

        private void DrawTaskbarTab(Graphics g, int W, int pad, ThemePalette pal, LangPack lp, Font secFont, Font pillFont, Font tinyFont)
        {
            int y = Px(292);
            int innerW = W - pad * 2;
            int halfW = (innerW - Px(6)) / 2;

            // === SECTION A: PIGGYBAR POSITION & MODULES ===
            DrawText(g, T("ПОЛОСА PIGGYBAR (ГДЕ И КАК ОТОБРАЖАЕТСЯ)", "PIGGYBAR STRIP (POSITION & STYLE)"), secFont, pal.StudioAccent, new RectangleF(pad + Px(2), y, innerW, Px(15)), StringAlignment.Near, true);
            y += Px(17);

            int posGap = Px(4);
            int posW = (innerW - posGap * 3) / 4;
            string[] posLabels = new string[]
            {
                T("В панели", "Taskbar"),
                T("2-й ряд", "Above"),
                T("Сверху", "Top"),
                T("Справа", "Right")
            };
            string[] posToasts = new string[]
            {
                T("Полоса встроена в панель задач", "Docked inside taskbar"),
                T("Полоса вынесена над панелью!", "Floating above taskbar!"),
                T("Полоса закреплена сверху экрана!", "Docked at top of screen!"),
                T("Полоса закреплена справа экрана!", "Docked on right side of screen!")
            };
            for (int i = 0; i < 4; i++)
            {
                BarPosition targetPos = (BarPosition)i;
                int pw = (i == 3) ? (innerW - (posW + posGap) * 3) : posW;
                Rectangle pr = new Rectangle(pad + i * (posW + posGap), y, pw, Px(25));
                bool isSel = (_settings.Position == targetPos);
                DrawChip(g, pr, (isSel ? "● " : "○ ") + posLabels[i], "tb_pos_" + i, isSel, pal.StudioAccent, tinyFont);
                int toastIdx = i;
                AddHit(pr, "tb_pos_" + i, delegate
                {
                    if (_settings.Position != targetPos)
                    {
                        _settings.Position = targetPos;
                        _settings.TaskbarOffset = 0;
                        _settings.FloatStretch = 0;
                        SaveAndNotify();
                        ShowToast(posToasts[toastIdx]);
                    }
                });
            }

            y += Px(29);
            Rectangle ftrayRc = new Rectangle(pad, y, halfW, Px(24));
            Rectangle pillRc = new Rectangle(pad + halfW + Px(6), y, halfW, Px(24));
            bool trayActive = _settings.FullTrayMode && _settings.Position == BarPosition.Taskbar;
            DrawChip(g, ftrayRc, (trayActive ? "● " : "○ ") + T("Единый правый трей", "Unified Right Tray"), "tb_ftray", trayActive, pal.Vpn, pillFont);
            DrawChip(g, pillRc, (_settings.ShowPillBg ? "● " : "○ ") + T("Фон-подложка (Pill)", "Pill Background"), "tb_pill", _settings.ShowPillBg, pal.Vpn, pillFont);
            AddHit(ftrayRc, "tb_ftray", delegate
            {
                _settings.FullTrayMode = !_settings.FullTrayMode;
                if (_settings.FullTrayMode && _settings.Position != BarPosition.Taskbar) _settings.Position = BarPosition.Taskbar;
                SaveAndNotify();
                ShowToast(_settings.FullTrayMode ? T("Единый трей включён", "Unified tray ON") : T("Единый трей выключен", "Unified tray OFF"));
            });
            AddHit(pillRc, "tb_pill", delegate
            {
                _settings.ShowPillBg = !_settings.ShowPillBg;
                SaveAndNotify();
                ShowToast(_settings.ShowPillBg ? T("Фон-подложка включена", "Pill background ON") : T("Фон-подложка выключена", "Pill background OFF"));
            });

            y += Px(30);
            DrawText(g, T("МОДУЛИ PIGGYBAR (ТАЩИ МЫШКОЙ • КЛИК = ВКЛ/ВЫКЛ)", "PIGGYBAR MODULES (DRAG TO REORDER • CLICK = ON/OFF)"),
                secFont, Color.FromArgb(148, 160, 186), new RectangleF(pad + Px(2), y, innerW, Px(15)), StringAlignment.Near, true);
            y += Px(17);

            string[] mods = _settings.GetOrderedModules();
            int row0Cnt = 7;
            int row1Cnt = Math.Max(1, mods.Length - row0Cnt);
            int mGap = Px(4);
            int mW0 = (innerW - (row0Cnt - 1) * mGap) / row0Cnt;
            int mW1 = (innerW - (row1Cnt - 1) * mGap) / row1Cnt;

            for (int i = 0; i < mods.Length; i++)
            {
                string id = mods[i];
                Rectangle mr = (i < row0Cnt)
                    ? new Rectangle(pad + i * (mW0 + mGap), y, mW0, Px(24))
                    : new Rectangle(pad + (i - row0Cnt) * (mW1 + mGap), y + Px(28), mW1, Px(24));

                _modTiles.Add(new ModTile { Id = id, Rect = mr, Index = i });

                bool isDragged = (_isDraggingMod && _dragModId == id);
                bool isTarget = (_isDraggingMod && _dragTargetIdx == i && _dragOrigIdx != i);
                bool on = _settings.IsModuleEnabled(id);

                if (isDragged)
                {
                    using (GraphicsPath dp = RoundPath(mr, Px(7)))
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
                    using (GraphicsPath tp = RoundPath(new Rectangle(mr.X - 1, mr.Y - 1, mr.Width + 2, mr.Height + 2), Px(8)))
                    using (Pen pen = new Pen(pal.Warn, 2.0f))
                    {
                        pen.DashStyle = DashStyle.Dash;
                        g.DrawPath(pen, tp);
                    }
                }
            }

            // Gap / Offset / Reset Order toolbar
            y += Px(57);
            int stepW1 = Px(140);
            int stepW2 = Px(154);
            DrawCompactStepper(g, pad, y, stepW1, T("Отст", "Gap"), _settings.ModuleGap.ToString(), "st_gap", pal.StudioAccent, tinyFont,
                delegate { _settings.ModuleGap = Math.Max(4, _settings.ModuleGap - 2); SaveAndNotify(); },
                delegate { _settings.ModuleGap = Math.Min(28, _settings.ModuleGap + 2); SaveAndNotify(); });

            bool freeAxis = (_settings.Position == BarPosition.Top || _settings.Position == BarPosition.Right);
            int minOff = freeAxis ? -1200 : ((_settings.FullTrayMode || _settings.Position == BarPosition.AboveTaskbar) ? 0 : -120);
            int maxOff = freeAxis ? 1200 : 800;
            int shownOff = (!freeAxis && (_settings.FullTrayMode || _settings.Position == BarPosition.AboveTaskbar)) ? Math.Max(0, _settings.TaskbarOffset) : _settings.TaskbarOffset;
            DrawCompactStepper(g, pad + stepW1 + Px(6), y, stepW2, T("Сдвиг", "Shift"), shownOff.ToString(), "st_off", pal.StudioAccent, tinyFont,
                delegate
                {
                    _settings.TaskbarOffset = Math.Max(minOff, shownOff - 20);
                    SaveAndNotify();
                },
                delegate
                {
                    _settings.TaskbarOffset = Math.Min(maxOff, shownOff + 20);
                    SaveAndNotify();
                });

            int rstX = pad + stepW1 + stepW2 + Px(12);
            Rectangle rstOrdRc = new Rectangle(rstX, y, W - pad - rstX, Px(24));
            DrawChip(g, rstOrdRc, T("Сброс", "Reset"), "tb_rst_ord", false, pal.Warn, tinyFont);
            AddHit(rstOrdRc, "tb_rst_ord", delegate
            {
                _settings.ModuleOrder = AppSettings.DefaultModuleOrder;
                _settings.ModuleGap = 13;
                _settings.TaskbarOffset = 0;
                _settings.FloatStretch = 0;
                _settings.BarScalePct = 100;
                SaveAndNotify();
                ShowToast(T("Порядок, размер и позиция сброшены", "Layout, size & position reset"));
            });

            // === SECTION B: WINDOWS 11 OS TASKBAR SETTINGS ===
            y += Px(32);
            DrawText(g, T("ПАНЕЛЬ ЗАДАЧ WINDOWS 11 (СИСТЕМНАЯ)", "WINDOWS 11 OS TASKBAR"), secFont, Color.FromArgb(148, 160, 186), new RectangleF(pad + Px(2), y, innerW, Px(15)), StringAlignment.Near, true);
            y += Px(17);

            // Start alignment
            Rectangle leftRc = new Rectangle(pad, y, halfW, Px(24));
            Rectangle centRc = new Rectangle(pad + halfW + Px(6), y, halfW, Px(24));
            DrawChip(g, leftRc, T("◄  Пуск слева", "◄  Start Left"), "tb_al_0", _tbState.Alignment == 0, pal.StudioAccent, pillFont);
            DrawChip(g, centRc, T("●  Пуск по центру", "●  Start Center"), "tb_al_1", _tbState.Alignment == 1, pal.StudioAccent, pillFont);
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

            // Search style (4 modes)
            y += Px(28);
            int srchLblW = Px(56);
            DrawText(g, T("Поиск:", "Search:"), secFont, Color.FromArgb(148, 160, 186), new RectangleF(pad, y, srchLblW, Px(24)), StringAlignment.Near, true);
            string[] srchLabels = new string[]
            {
                T("Скрыть", "Hide"),
                T("Лупа", "Icon"),
                T("Поле", "Box"),
                T("Подпись", "Label")
            };
            int sGap = Px(4);
            int sW = (innerW - srchLblW - 3 * sGap) / 4;
            for (int i = 0; i < 4; i++)
            {
                int mode = i;
                Rectangle sr = new Rectangle(pad + srchLblW + i * (sW + sGap), y, sW, Px(24));
                DrawChip(g, sr, srchLabels[i], "tb_srch_" + mode, _tbState.SearchMode == mode, pal.Vpn, tinyFont);
                AddHit(sr, "tb_srch_" + mode, delegate
                {
                    TaskbarManager.SetSearchMode(mode);
                    _tbState = TaskbarManager.ReadState();
                    ShowToast(T("Поиск обновлён: ", "Search updated: ") + srchLabels[mode]);
                });
            }

            // 3 direct OS toggles (no external Settings windows!)
            y += Px(28);
            int osGap = Px(5);
            int osW = (innerW - osGap * 2) / 3;
            Rectangle tvRc = new Rectangle(pad, y, osW, Px(24));
            DrawChip(g, tvRc, (_tbState.ShowTaskView ? "● " : "○ ") + T("Окна (Win+Tab)", "Task View"), "tb_tv", _tbState.ShowTaskView, pal.Vpn, tinyFont);
            AddHit(tvRc, "tb_tv", delegate
            {
                TaskbarManager.SetTaskView(!_tbState.ShowTaskView);
                _tbState = TaskbarManager.ReadState();
                ShowToast(T("Кнопка «Представление задач» обновлена", "Task View toggled"));
            });

            Rectangle ahRc = new Rectangle(pad + osW + osGap, y, osW, Px(24));
            DrawChip(g, ahRc, (_tbState.AutoHide ? "● " : "○ ") + T("Автоскрытие", "Auto-Hide"), "tb_ah", _tbState.AutoHide, pal.Vpn, tinyFont);
            AddHit(ahRc, "tb_ah", delegate
            {
                TaskbarManager.SetAutoHide(!_tbState.AutoHide);
                _tbState = TaskbarManager.ReadState();
                ShowToast(T("Автоскрытие переключено!", "Auto-Hide toggled!"));
            });

            Rectangle endRc = new Rectangle(pad + (osW + osGap) * 2, y, osW, Px(24));
            DrawChip(g, endRc, (_tbState.EndTaskMenu ? "● " : "○ ") + T("«Снять» в ПКМ", "End Task"), "tb_end", _tbState.EndTaskMenu, pal.Vpn, tinyFont);
            AddHit(endRc, "tb_end", delegate
            {
                TaskbarManager.SetEndTaskMenu(!_tbState.EndTaskMenu);
                _tbState = TaskbarManager.ReadState();
                ShowToast(T("«Завершить задачу» обновлено", "End Task updated"));
            });

            // Combine Taskbar Buttons row
            y += Px(28);
            int combLblW = Px(64);
            DrawText(g, T("Групп.:", "Combine:"), secFont, Color.FromArgb(148, 160, 186), new RectangleF(pad, y, combLblW, Px(24)), StringAlignment.Near, true);
            string[] combLabels = new string[] { T("Всегда", "Always"), T("Когда полно", "When Full"), T("Никогда", "Never") };
            int cbW = (innerW - combLblW - Px(10)) / 3;
            for (int i = 0; i < 3; i++)
            {
                int m = i;
                Rectangle cr = new Rectangle(pad + combLblW + i * (cbW + Px(5)), y, cbW, Px(24));
                DrawChip(g, cr, combLabels[i], "tb_comb_" + m, _tbState.CombineMode == m, pal.StudioAccent, tinyFont);
                AddHit(cr, "tb_comb_" + m, delegate
                {
                    TaskbarManager.SetCombineMode(m);
                    _tbState = TaskbarManager.ReadState();
                    ShowToast(T("Группировка изменена!", "Combining updated!"));
                });
            }

            // Win11 Taskbar Safety Backup / Defaults / Restart UI
            y += Px(29);
            int safW = (innerW - Px(10)) / 3;
            Rectangle bkRc = new Rectangle(pad, y, safW, Px(24));
            DrawChip(g, bkRc, T("Вернуть бэкап", "Restore Reg"), "tb_restore", false, pal.Warn, tinyFont);
            AddHit(bkRc, "tb_restore", delegate
            {
                bool ok = TaskbarManager.RestoreLastBackup();
                _tbState = TaskbarManager.ReadState();
                ShowToast(ok ? T("Бэкап реестра восстановлен!", "Backup restored!") : T("Бэкап ещё не создавался", "No backup yet"));
            });

            Rectangle defRc = new Rectangle(pad + safW + Px(5), y, safW, Px(24));
            DrawChip(g, defRc, T("Сброс Win11", "Win11 Default"), "tb_win_def", false, Color.FromArgb(148, 166, 198), tinyFont);
            AddHit(defRc, "tb_win_def", delegate
            {
                TaskbarManager.ResetWindowsDefaults();
                _tbState = TaskbarManager.ReadState();
                ShowToast(T("Стандартные настройки Win11", "Win11 defaults applied"));
            });

            Rectangle expRc = new Rectangle(pad + (safW + Px(5)) * 2, y, safW, Px(24));
            DrawChip(g, expRc, T("Перезапуск UI", "Restart Shell"), "tb_exp", false, pal.Hot, tinyFont);
            AddHit(expRc, "tb_exp", delegate
            {
                ShowToast(T("Перезапускаю explorer.exe...", "Restarting explorer.exe..."));
                ThreadPool.QueueUserWorkItem(delegate { TaskbarManager.RestartExplorer(); });
            });
        }

        private void DrawCompactStepper(Graphics g, int x, int y, int w, string label, string val, string idPrefix, Color accent, Font font, Action onMinus, Action onPlus)
        {
            Rectangle rc = new Rectangle(x, y, w, Px(24));
            FillRound(g, rc, Px(7), Color.FromArgb(26, 32, 46));
            DrawRound(g, rc, Px(7), Color.FromArgb(32, 255, 255, 255));

            int btnW = Px(22);
            int btnH = Px(20);
            Rectangle mRc = new Rectangle(x + Px(2), y + Px(2), btnW, btnH);
            Rectangle pRc = new Rectangle(x + w - btnW - Px(2), y + Px(2), btnW, btnH);
            DrawChip(g, mRc, "-", idPrefix + "_m", false, accent, font);
            DrawChip(g, pRc, "+", idPrefix + "_p", false, accent, font);
            DrawText(g, label + ":" + val, font, Color.FromArgb(204, 214, 234), new RectangleF(mRc.Right + Px(2), y, pRc.Left - mRc.Right - Px(4), Px(24)), StringAlignment.Center, true);
            AddHit(mRc, idPrefix + "_m", onMinus);
            AddHit(pRc, idPrefix + "_p", onPlus);
        }

        private void DrawPigStage(Graphics g, Rectangle rc, PigMood mood, Font subFont, LangPack lp)
        {
            using (GraphicsPath clipPath = RoundPath(rc, Px(12)))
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
                        int sx = rc.X + ((s * 53 + 17) % Math.Max(1, rc.Width - Px(12))) + Px(6);
                        int sy = rc.Y + Px(6) + ((s * 29) % Px(36));
                        int sa = (((_animTick / 3) + s) % 3 == 0) ? 210 : 95;
                        using (SolidBrush st = new SolidBrush(Color.FromArgb(sa, 232, 244, 255)))
                        {
                            g.FillRectangle(st, sx, sy, Math.Max(2, Px(2)), Math.Max(2, Px(2)));
                        }
                    }
                }
                else
                {
                    int cloudShift = (_animTick * 2) % Math.Max(1, rc.Width);
                    using (SolidBrush cloudBr = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
                    {
                        int cx1 = rc.X + ((rc.Width - cloudShift + Px(40)) % Math.Max(1, rc.Width));
                        int cx2 = rc.X + ((rc.Width - cloudShift + Px(210)) % Math.Max(1, rc.Width));
                        g.FillRectangle(cloudBr, cx1, rc.Y + Px(12), Px(28), Px(6));
                        g.FillRectangle(cloudBr, cx1 + Px(6), rc.Y + Px(8), Px(16), Px(4));
                        g.FillRectangle(cloudBr, cx2, rc.Y + Px(18), Px(22), Px(6));
                        g.FillRectangle(cloudBr, cx2 + Px(4), rc.Y + Px(14), Px(12), Px(4));
                    }
                }

                int groundY = rc.Bottom - Px(16);
                Color grassTop = ny ? Color.FromArgb(234, 244, 255)
                    : (_settings.Pig == PigCharacter.Cyber ? Color.FromArgb(72, 42, 128) : Color.FromArgb(48, 126, 78));
                Color grassBot = ny ? Color.FromArgb(172, 202, 236)
                    : (_settings.Pig == PigCharacter.Cyber ? Color.FromArgb(36, 22, 68) : Color.FromArgb(32, 78, 52));
                using (SolidBrush gt = new SolidBrush(grassTop))
                using (SolidBrush gb = new SolidBrush(grassBot))
                {
                    g.FillRectangle(gt, rc.X, groundY, rc.Width, Px(5));
                    g.FillRectangle(gb, rc.X, groundY + Px(5), rc.Width, Px(12));
                }

                int speed = mood == PigMood.Chill ? 1 : (mood == PigMood.Trot ? 3 : (mood == PigMood.Sprint ? 5 : 8));
                int tuftStep = Math.Max(16, Px(32));
                int tuftShift = (_animTick * speed * 2) % tuftStep;
                Color tuftCol = ny ? Color.FromArgb(250, 252, 255)
                    : (_settings.Pig == PigCharacter.Cyber ? Color.FromArgb(0, 232, 255) : Color.FromArgb(88, 186, 114));
                using (SolidBrush tuft = new SolidBrush(tuftCol))
                {
                    for (int tx = rc.X - tuftShift; tx < rc.Right; tx += tuftStep)
                    {
                        g.FillRectangle(tuft, tx, groundY - Px(3), Px(ny ? 6 : 3), Px(3));
                        g.FillRectangle(tuft, tx + Px(14), groundY - Px(2), Px(ny ? 4 : 2), Px(2));
                    }
                }

                int scale = Math.Max(2, (int)Math.Round(4 * _scale));
                int pigLogicalW = PixelPigs.GetLogicalWidth(_settings.Pig);
                int pigX = ny
                    ? (rc.X + Px(_settings.Pig == PigCharacter.Family ? 42 : 52))
                    : (rc.X + Px(_settings.Pig == PigCharacter.Family ? 12 : 24));
                int pigY = groundY - PixelPigs.GetLogicalHeight() * scale + Px(5);

                PixelPigs.PlotRectFn plot = delegate(int px, int py, int pw, int ph, RgbColor c, int a)
                {
                    using (SolidBrush br = new SolidBrush(Color.FromArgb(a, c.R, c.G, c.B)))
                    {
                        g.FillRectangle(br, px, py, pw, ph);
                    }
                };
                if (ny)
                {
                    PixelPigs.DrawChristmasTree(plot, rc.X + Px(8), pigY, scale, _animTick);
                }
                PixelPigs.DrawPig(plot, pigX, pigY, scale, _settings.Pig, mood, _animTick, _isPetted, _petPhase, ny);

                if (ny)
                {
                    for (int f = 0; f < 24; f++)
                    {
                        int fSpeed = 1 + (f % 3);
                        int fx = rc.X + ((f * 37 + ((_animTick + f * 5) % 10) - 5 + rc.Width) % Math.Max(1, rc.Width));
                        int fy = rc.Y + ((f * 19 + _animTick * fSpeed * 2) % Math.Max(1, rc.Height - Px(10)));
                        int fsz = Math.Max(2, Px((f % 3 == 0) ? 3 : 2));
                        using (SolidBrush sb = new SolidBrush(Color.FromArgb(150 + (f % 3) * 35, 238, 248, 255)))
                        {
                            g.FillRectangle(sb, fx, fy, fsz, fsz);
                        }
                    }
                }

                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clip = oldClip;

                int bubbleX = Math.Min(rc.Right - Px(178), pigX + pigLogicalW * scale + Px(8));
                int bubbleW = Math.Max(Px(168), rc.Right - bubbleX - Px(8));
                Rectangle bubbleRc = new Rectangle(bubbleX, rc.Y + Px(8), bubbleW, rc.Height - Px(24));
                FillRound(g, bubbleRc, Px(10), Color.FromArgb(208, 16, 20, 30));
                DrawRound(g, bubbleRc, Px(10), Color.FromArgb(_isPetted ? 165 : (ny ? 78 : 54), _isPetted ? 255 : (ny ? 175 : 255), _isPetted ? 124 : (ny ? 228 : 255), _isPetted ? 176 : 255));
                string quip = PixelPigs.GetStatusQuip(_settings.Pig, mood, _snap, ny, lp, _settings.OinkCount);
                Rectangle tb = new Rectangle(bubbleRc.X + Px(9), bubbleRc.Y + Px(4), bubbleRc.Width - Px(16), bubbleRc.Height - Px(8));
                TextFormatFlags bFlags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
                TextRenderer.DrawText(g, quip, subFont, tb, Color.FromArgb(244, 248, 255), bFlags);
            }

            DrawRound(g, rc, Px(12), Color.FromArgb(_hoverId == "stage" ? 85 : 36, 255, 255, 255));
        }

        private void DrawMetricCard(Graphics g, Rectangle rc, string title, string bigVal, string topBadge, Color topBadgeCol,
            string sub, Color accent, Color cardBg, float[] hist, Font secFont, Font bigFont, Font badgeFont, Font subFont)
        {
            FillRound(g, rc, Px(10), cardBg);
            DrawRound(g, rc, Px(10), Color.FromArgb(30, 255, 255, 255));

            DrawText(g, title, secFont, Color.FromArgb(148, 158, 180), new RectangleF(rc.X + Px(9), rc.Y + Px(5), Px(44), Px(16)), StringAlignment.Near, false);

            if (!string.IsNullOrEmpty(topBadge))
            {
                DrawText(g, topBadge, badgeFont, topBadgeCol, new RectangleF(rc.X + Px(46), rc.Y + Px(4), rc.Width - Px(54), Px(17)), StringAlignment.Far, true);
            }

            DrawText(g, bigVal, bigFont, accent, new RectangleF(rc.X + Px(8), rc.Y + Px(21), Px(62), Px(25)), StringAlignment.Near, false);
            DrawText(g, sub, subFont, Color.FromArgb(142, 154, 178), new RectangleF(rc.X + Px(9), rc.Y + Px(47), rc.Width - Px(14), Px(16)), StringAlignment.Near, true);

            // Mini sparkline on middle-right beside big percentage
            int sx = rc.Right - Px(46);
            int sy = rc.Y + Px(27);
            int sw = Px(38);
            int sh = Px(14);
            int samples = Math.Min(12, hist.Length);
            int start = hist.Length - samples;
            PointF[] pts = new PointF[samples];
            for (int i = 0; i < samples; i++)
            {
                float v = Math.Max(2f, Math.Min(100f, hist[start + i]));
                pts[i] = new PointF(sx + (float)i * sw / (samples - 1), sy + sh - (v / 100f) * sh);
            }
            using (Pen pen = new Pen(Color.FromArgb(205, accent.R, accent.G, accent.B), Math.Max(1.2f, Pxf(1.4f))))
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
            FillRound(g, rc, Px(9), bg);
            DrawRound(g, rc, Px(9), border);
            DrawText(g, text, font, fg, rc, StringAlignment.Center, true);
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

            FillRound(g, rc, Px(8), bg);
            DrawRound(g, rc, Px(8), border);

            int dotSz = Math.Max(4, Px(5));
            int dotGap = Math.Max(1, Px(1));
            int dotY = rc.Y + (rc.Height - dotSz) / 2;
            int dx = rc.X + Px(6);
            using (SolidBrush b1 = new SolidBrush(th.Cpu))
            using (SolidBrush b2 = new SolidBrush(th.Ram))
            using (SolidBrush b3 = new SolidBrush(th.Gpu))
            {
                g.FillEllipse(b1, dx, dotY, dotSz, dotSz);
                g.FillEllipse(b2, dx + dotSz + dotGap, dotY, dotSz, dotSz);
                g.FillEllipse(b3, dx + (dotSz + dotGap) * 2, dotY, dotSz, dotSz);
            }
            int textLeft = dx + (dotSz + dotGap) * 3 + Px(4);
            DrawText(g, text, font, fg, new RectangleF(textLeft, rc.Y, rc.Right - textLeft - Px(4), rc.Height), StringAlignment.Near, true);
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

            FillRound(g, rc, Px(8), bg);
            DrawRound(g, rc, Px(8), border);
            DrawText(g, text, font, fg, rc, StringAlignment.Center, true);
        }

        private void SaveAndNotify()
        {
            _settings.Save();
            _onSettingsChanged();
        }

        private static void DrawText(Graphics g, string text, Font f, Color c, RectangleF rc, StringAlignment align, bool ellipsis)
        {
            if (string.IsNullOrEmpty(text)) return;
            Rectangle ir = Rectangle.Round(rc);
            if (ir.Width <= 0 || ir.Height <= 0) return;
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            if (ellipsis) flags |= TextFormatFlags.EndEllipsis;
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
