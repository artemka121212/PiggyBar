using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PiggyBar
{
    public sealed class QuickFlyout : Form
    {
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

        private sealed class SliderBar
        {
            public string Id;
            public Rectangle TrackRect;
            public int Min;
            public int Max;
            public bool Enabled;
            public Action<int> OnChange;
        }

        private readonly AppSettings _settings;
        private readonly TelemetryService _telemetry;
        private readonly Action _onStateChanged;

        private readonly List<HitItem> _hits = new List<HitItem>();
        private readonly List<SliderBar> _sliders = new List<SliderBar>();

        private TelemetrySnapshot _snap = new TelemetrySnapshot();
        private string _contextKind = "volume";
        private string _hoverId = null;
        private string _dragSliderId = null;
        private DateTime _closedAt = DateTime.MinValue;
        private int _dpi = 96;

        private bool _brightnessSupported;
        private int _brightnessPct = 70;
        private bool _micAvailable;
        private bool _micMuted;
        private int _mouseSpeed = 10;

        public QuickFlyout(AppSettings settings, TelemetryService telemetry, Action onStateChanged)
        {
            _settings = settings;
            _telemetry = telemetry;
            _onStateChanged = onStateChanged;

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(20, 23, 32);
            ClientSize = new Size(388, 438);
            KeyPreview = true;
        }

        private int Px(int v)
        {
            return (int)Math.Round(v * _dpi / 96.0);
        }

        private float Pxf(float v)
        {
            return v * _dpi / 96.0f;
        }

        private void RefreshDpi(Point screenPt)
        {
            int detected = 96;
            try
            {
                if (IsHandleCreated)
                {
                    uint d = GetDpiForWindow(Handle);
                    if (d >= 96) detected = (int)d;
                }
            }
            catch { }
            if (detected <= 96)
            {
                try
                {
                    using (Graphics g = CreateGraphics())
                    {
                        if (g.DpiX >= 96f) detected = (int)Math.Round(g.DpiX);
                    }
                }
                catch { }
            }
            _dpi = Math.Max(96, detected);
        }

        public bool RecentlyClosed()
        {
            return (DateTime.UtcNow - _closedAt).TotalMilliseconds < 260;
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

        public void ShowAt(Rectangle anchorBounds, Point clickScreenPt, string contextKind)
        {
            _contextKind = string.IsNullOrEmpty(contextKind) ? "volume" : contextKind;
            IntPtr ensureHandle = Handle;
            RefreshDpi(clickScreenPt);

            int targetW = Px(388);
            int targetH = Px(438);
            if (ClientSize.Width != targetW || ClientSize.Height != targetH)
            {
                ClientSize = new Size(targetW, targetH);
            }

            RefreshLiveHardwareState();
            if (_telemetry != null)
            {
                _snap = _telemetry.GetSnapshot();
            }

            Rectangle wa = Screen.FromPoint(clickScreenPt).WorkingArea;
            int x;
            int y;
            if (anchorBounds.IsEmpty)
            {
                x = clickScreenPt.X - targetW / 2;
                y = wa.Bottom - targetH - Px(10);
            }
            else if (anchorBounds.Height > anchorBounds.Width && anchorBounds.Right >= wa.Right - Px(48))
            {
                x = anchorBounds.Left - targetW - Px(10);
                y = clickScreenPt.Y - targetH / 2;
            }
            else if (anchorBounds.Top < wa.Top + wa.Height / 3)
            {
                x = clickScreenPt.X - targetW / 2;
                y = anchorBounds.Bottom + Px(10);
            }
            else
            {
                x = clickScreenPt.X - targetW / 2;
                y = anchorBounds.Top - targetH - Px(10);
            }

            if (x + targetW > wa.Right - Px(8)) x = wa.Right - targetW - Px(8);
            if (x < wa.Left + Px(8)) x = wa.Left + Px(8);
            if (y + targetH > wa.Bottom - Px(8)) y = wa.Bottom - targetH - Px(8);
            if (y < wa.Top + Px(8)) y = wa.Top + Px(8);

            Location = new Point(x, y);
            Show();
            Activate();

            // Re-sync DPI if the window landed on a monitor with a different scale
            int prevDpi = _dpi;
            RefreshDpi(clickScreenPt);
            if (_dpi != prevDpi)
            {
                targetW = Px(388);
                targetH = Px(438);
                ClientSize = new Size(targetW, targetH);
            }
            Invalidate();
        }

        public void UpdateState(TelemetrySnapshot snap)
        {
            _snap = snap;
            if (Visible && _dragSliderId == null)
            {
                Invalidate();
            }
        }

        private void RefreshLiveHardwareState()
        {
            SystemAudioPower.ReadBrightness(out _brightnessSupported, out _brightnessPct);
            SystemAudioPower.ReadMicStatus(out _micAvailable, out _micMuted);
            _mouseSpeed = SystemAudioPower.ReadMouseSpeed();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            _dragSliderId = null;
            Capture = false;
            _closedAt = DateTime.UtcNow;
            Hide();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                _dragSliderId = null;
                Capture = false;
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

            int padX = Px(8);
            int padY = Px(12);
            for (int i = 0; i < _sliders.Count; i++)
            {
                SliderBar sb = _sliders[i];
                if (!sb.Enabled) continue;
                Rectangle hit = new Rectangle(sb.TrackRect.X - padX, sb.TrackRect.Y - padY, sb.TrackRect.Width + padX * 2, sb.TrackRect.Height + padY * 2);
                if (hit.Contains(e.Location))
                {
                    _dragSliderId = sb.Id;
                    Capture = true;
                    ApplySliderAtX(sb, e.X);
                    return;
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (_dragSliderId != null)
            {
                for (int i = 0; i < _sliders.Count; i++)
                {
                    if (_sliders[i].Id == _dragSliderId)
                    {
                        ApplySliderAtX(_sliders[i], e.X);
                        break;
                    }
                }
                return;
            }

            string found = null;
            int padX = Px(8);
            int padY = Px(12);
            for (int i = 0; i < _sliders.Count; i++)
            {
                SliderBar sb = _sliders[i];
                if (!sb.Enabled) continue;
                Rectangle hit = new Rectangle(sb.TrackRect.X - padX, sb.TrackRect.Y - padY, sb.TrackRect.Width + padX * 2, sb.TrackRect.Height + padY * 2);
                if (hit.Contains(e.Location))
                {
                    found = "slider_" + sb.Id;
                    break;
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
                Cursor = found != null ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (_dragSliderId != null)
            {
                for (int i = 0; i < _sliders.Count; i++)
                {
                    if (_sliders[i].Id == _dragSliderId)
                    {
                        ApplySliderAtX(_sliders[i], e.X);
                        break;
                    }
                }
                _dragSliderId = null;
                Capture = false;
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

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int dir = e.Delta > 0 ? 1 : -1;
            int padY = Px(14);
            for (int i = 0; i < _sliders.Count; i++)
            {
                SliderBar sb = _sliders[i];
                if (!sb.Enabled) continue;
                Rectangle area = new Rectangle(Px(12), sb.TrackRect.Y - padY, ClientSize.Width - Px(24), sb.TrackRect.Height + padY * 2);
                if (area.Contains(e.Location))
                {
                    if (sb.Id == "volume")
                    {
                        int next = Math.Max(0, Math.Min(100, _snap.VolumePct + dir * 4));
                        sb.OnChange(next);
                    }
                    else if (sb.Id == "brightness")
                    {
                        int next = Math.Max(0, Math.Min(100, _brightnessPct + dir * 5));
                        sb.OnChange(next);
                    }
                    else if (sb.Id == "mouse")
                    {
                        int next = Math.Max(1, Math.Min(20, _mouseSpeed + dir));
                        sb.OnChange(next);
                    }
                    Invalidate();
                    return;
                }
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_dragSliderId == null && _hoverId != null)
            {
                _hoverId = null;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        private void ApplySliderAtX(SliderBar sb, int mouseX)
        {
            int w = Math.Max(1, sb.TrackRect.Width);
            double ratio = (double)(mouseX - sb.TrackRect.X) / w;
            if (ratio < 0.0) ratio = 0.0;
            if (ratio > 1.0) ratio = 1.0;
            int val = sb.Min + (int)Math.Round(ratio * (sb.Max - sb.Min));
            sb.OnChange(val);
            Invalidate();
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

        private void AddHit(Rectangle rc, string id, Action action)
        {
            _hits.Add(new HitItem { Rect = rc, Id = id, OnClick = action });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            _hits.Clear();
            _sliders.Clear();

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            ThemePalette pal = Themes.Get(_settings.Theme);
            int W = ClientSize.Width;
            int H = ClientSize.Height;

            using (LinearGradientBrush bg = new LinearGradientBrush(
                new Rectangle(0, 0, W, H),
                pal.StudioBgTop,
                pal.StudioBgBot,
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(bg, 0, 0, W, H);
            }

            using (Pen borderPen = new Pen(Color.FromArgb(65, pal.StudioAccent.R, pal.StudioAccent.G, pal.StudioAccent.B), 1f))
            {
                g.DrawRectangle(borderPen, 0, 0, W - 1, H - 1);
            }

            Color cardBg = pal.StudioCardBg;
            Color tileBg = Color.FromArgb(Math.Min(255, cardBg.R + 7), Math.Min(255, cardBg.G + 8), Math.Min(255, cardBg.B + 12));
            Color fg = Color.FromArgb(244, 247, 255);
            Color subFg = Color.FromArgb(162, 174, 200);

            int pad = Px(14);

            using (Font titleFont = new Font("Segoe UI Semibold", Pxf(15f), FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font secFont = new Font("Segoe UI Semibold", Pxf(12.2f), FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font subFont = new Font("Segoe UI", Pxf(11.2f), FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font tinyFont = new Font("Segoe UI Semibold", Pxf(11.4f), FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font iconFont = MakeIconFont(Px(17)))
            using (Font tileIconFont = MakeIconFont(Px(18)))
            using (Font cfgIconFont = MakeIconFont(Px(14)))
            using (Font refIconFont = MakeIconFont(Px(13)))
            {
                // 1. Header
                string headerTitle = T("Быстрое управление", "Quick Controls");
                if (_contextKind == "battery") headerTitle = T("Питание, экран и звук", "Power, Display & Sound");
                else if (_contextKind != null && _contextKind.StartsWith("dev:")) headerTitle = T("Устройства, звук и экран", "Devices, Sound & Display");
                else if (_contextKind == "network") headerTitle = T("Сеть и управление", "Network & Controls");

                int hdrY = Px(12);
                int hdrH = Px(28);
                int winAW = Px(74);
                int cfgW = Px(28);
                Rectangle winARc = new Rectangle(W - pad - winAW, hdrY + Px(1), winAW, Px(26));
                Rectangle cfgRc = new Rectangle(winARc.X - Px(6) - cfgW, hdrY + Px(1), cfgW, Px(26));

                DrawText(g, headerTitle, titleFont, fg, new RectangleF(pad, hdrY, cfgRc.X - pad - Px(8), hdrH), StringAlignment.Near, true);

                DrawChip(g, winARc, "Win + A", "hdr_wina", false, pal.StudioAccent, tinyFont);
                AddHit(winARc, "hdr_wina", delegate
                {
                    Hide();
                    SystemAudioPower.OpenQuickSettings();
                });

                bool cfgHov = (_hoverId == "hdr_cfg");
                FillRound(g, cfgRc, Px(7), Color.FromArgb(cfgHov ? 52 : 28, 255, 255, 255));
                DrawRound(g, cfgRc, Px(7), Color.FromArgb(cfgHov ? 78 : 34, 255, 255, 255));
                DrawGlyph(g, "\uE713", cfgIconFont, subFg, cfgRc);
                AddHit(cfgRc, "hdr_cfg", delegate
                {
                    Hide();
                    SystemAudioPower.OpenWindowsSettings(GetContextSettingsUri());
                });

                // 2. Quick Toggle Tiles (3 x 2)
                int tileGap = Px(8);
                int tileW = (W - pad * 2 - tileGap * 2) / 3;
                int tileH = Px(56);
                int y = Px(48);

                bool audioMuted = _snap.VolumeMuted;
                string volState = audioMuted ? "MUTE" : (_snap.VolumePct >= 0 ? (_snap.VolumePct + "%") : "--");
                DrawQuickTile(g, new Rectangle(pad, y, tileW, tileH),
                    audioMuted ? "\uE74F" : "\uE995",
                    T("Звук", "Audio"),
                    volState,
                    !audioMuted,
                    audioMuted ? pal.Hot : pal.Vol,
                    "tile_mute", tileIconFont, secFont, subFont, tileBg, fg, subFg,
                    delegate
                    {
                        _telemetry.ToggleMute();
                        _snap = _telemetry.GetSnapshot();
                        if (_onStateChanged != null) _onStateChanged();
                    });

                string micSub = !_micAvailable ? T("Нет микр.", "No Mic") : (_micMuted ? T("Выкл", "Muted") : T("Вкл", "Live"));
                DrawQuickTile(g, new Rectangle(pad + tileW + tileGap, y, tileW, tileH),
                    _micMuted ? "\uF781" : "\uE720",
                    T("Микрофон", "Mic"),
                    micSub,
                    _micAvailable && !_micMuted,
                    _micMuted ? pal.Hot : pal.Cpu,
                    "tile_mic", tileIconFont, secFont, subFont, tileBg, fg, subFg,
                    delegate
                    {
                        if (!_micAvailable) return;
                        SystemAudioPower.ToggleMicMute();
                        SystemAudioPower.ReadMicStatus(out _micAvailable, out _micMuted);
                    });

                DrawQuickTile(g, new Rectangle(pad + (tileW + tileGap) * 2, y, tileW, tileH),
                    _snap.NetIsWifi ? "\uE701" : "\uE839",
                    T("Wi-Fi", "Wi-Fi"),
                    _snap.NetConnected ? "Win+A" : T("Нет сети", "Offline"),
                    _snap.NetConnected,
                    pal.Vpn,
                    "tile_net", tileIconFont, secFont, subFont, tileBg, fg, subFg,
                    delegate
                    {
                        Hide();
                        SystemAudioPower.OpenQuickSettings();
                    });

                y += tileH + tileGap;

                DrawQuickTile(g, new Rectangle(pad, y, tileW, tileH),
                    "\uE9E9",
                    T("Микшер", "Mixer"),
                    T("Прилож.", "App Vol"),
                    false,
                    pal.Vol,
                    "tile_mixer", tileIconFont, secFont, subFont, tileBg, fg, subFg,
                    delegate
                    {
                        Hide();
                        SystemAudioPower.OpenWindowsSettings("ms-settings:apps-volume");
                    });

                string btSub = (_snap.Devices != null && _snap.Devices.Count > 0)
                    ? (_snap.Devices.Count.ToString() + " " + T("устр.", "dev"))
                    : T("Устр.", "Devices");
                DrawQuickTile(g, new Rectangle(pad + tileW + tileGap, y, tileW, tileH),
                    "\uE702",
                    "Bluetooth",
                    btSub,
                    _snap.Devices != null && _snap.Devices.Count > 0,
                    pal.Gpu,
                    "tile_bt", tileIconFont, secFont, subFont, tileBg, fg, subFg,
                    delegate
                    {
                        Hide();
                        SystemAudioPower.OpenWindowsSettings("ms-settings:bluetooth");
                    });

                DrawQuickTile(g, new Rectangle(pad + (tileW + tileGap) * 2, y, tileW, tileH),
                    "\uE7F4",
                    T("Экран", "Display"),
                    _brightnessSupported ? (_brightnessPct + "%") : T("Парам.", "Setup"),
                    false,
                    pal.Warn,
                    "tile_disp", tileIconFont, secFont, subFont, tileBg, fg, subFg,
                    delegate
                    {
                        Hide();
                        SystemAudioPower.OpenWindowsSettings("ms-settings:display");
                    });

                // 3. Interactive Sliders Card
                y += tileH + Px(12);
                int sliderCardH = Px(156);
                Rectangle sliderCard = new Rectangle(pad, y, W - pad * 2, sliderCardH);
                FillRound(g, sliderCard, Px(12), cardBg);
                DrawRound(g, sliderCard, Px(12), Color.FromArgb(36, 255, 255, 255));

                int volVal = _snap.VolumePct >= 0 ? _snap.VolumePct : 0;
                string volGlyph = (_snap.VolumeMuted || volVal == 0) ? "\uE74F" : (volVal <= 33 ? "\uE993" : (volVal <= 66 ? "\uE994" : "\uE995"));
                DrawSliderRow(g, sliderCard.X + Px(12), sliderCard.Y + Px(12), sliderCard.Width - Px(24),
                    "volume",
                    volGlyph,
                    T("Громкость", "Volume"),
                    _snap.VolumeMuted ? "MUTE" : (volVal + "%"),
                    _snap.VolumeMuted ? 0 : volVal, 0, 100, true,
                    _snap.VolumeMuted ? pal.Hot : pal.Vol,
                    iconFont, secFont, secFont, fg, subFg,
                    delegate
                    {
                        _telemetry.ToggleMute();
                        _snap = _telemetry.GetSnapshot();
                        if (_onStateChanged != null) _onStateChanged();
                    },
                    delegate(int v)
                    {
                        if (_snap.VolumePct != v || _snap.VolumeMuted)
                        {
                            _telemetry.SetVolume(v);
                            _snap = _telemetry.GetSnapshot();
                            if (_onStateChanged != null) _onStateChanged();
                        }
                    });

                DrawSliderRow(g, sliderCard.X + Px(12), sliderCard.Y + Px(60), sliderCard.Width - Px(24),
                    "brightness",
                    "\uE706",
                    T("Яркость экрана", "Brightness"),
                    _brightnessSupported ? (_brightnessPct + "%") : "N/A",
                    _brightnessSupported ? _brightnessPct : 0, 0, 100, _brightnessSupported,
                    pal.Warn,
                    iconFont, secFont, secFont, fg, subFg,
                    null,
                    delegate(int v)
                    {
                        if (_brightnessPct != v)
                        {
                            _brightnessPct = v;
                            SystemAudioPower.SetBrightness(v);
                        }
                    });

                DrawSliderRow(g, sliderCard.X + Px(12), sliderCard.Y + Px(108), sliderCard.Width - Px(24),
                    "mouse",
                    "\uE962",
                    T("Скорость мыши", "Mouse speed"),
                    _mouseSpeed.ToString() + "/20",
                    _mouseSpeed, 1, 20, true,
                    pal.Ram,
                    iconFont, secFont, secFont, fg, subFg,
                    delegate
                    {
                        Hide();
                        SystemAudioPower.LaunchShell("control.exe", "main.cpl");
                    },
                    delegate(int v)
                    {
                        if (_mouseSpeed != v)
                        {
                            _mouseSpeed = v;
                            SystemAudioPower.SetMouseSpeed(v);
                        }
                    });

                // 4. Status strip (Battery + Peripherals + Refresh)
                y = sliderCard.Bottom + Px(10);
                Rectangle statusRc = new Rectangle(pad, y, W - pad * 2, Px(32));
                FillRound(g, statusRc, Px(8), cardBg);
                DrawRound(g, statusRc, Px(8), Color.FromArgb(28, 255, 255, 255));

                string statusLine = BuildDeviceStatusLine();
                DrawText(g, statusLine, subFont, subFg, new RectangleF(statusRc.X + Px(10), statusRc.Y, statusRc.Width - Px(46), statusRc.Height), StringAlignment.Near, true);

                Rectangle refRc = new Rectangle(statusRc.Right - Px(30), statusRc.Y + Px(4), Px(24), Px(24));
                bool refHov = (_hoverId == "dev_ref");
                FillRound(g, refRc, Px(6), Color.FromArgb(refHov ? 52 : 24, 255, 255, 255));
                DrawGlyph(g, "\uE72C", refIconFont, pal.StudioAccent, refRc);
                AddHit(refRc, "dev_ref", delegate
                {
                    if (_telemetry != null) _telemetry.RequestDevicesRefresh();
                    RefreshLiveHardwareState();
                });

                // 5. Bottom utility chips
                y = statusRc.Bottom + Px(10);
                int chipGap = Px(6);
                int chipW = (W - pad * 2 - chipGap * 3) / 4;
                int chipH = Px(28);

                Rectangle c1 = new Rectangle(pad, y, chipW, chipH);
                DrawChip(g, c1, T("Мышь", "Mouse"), "act_mouse", false, pal.Ram, tinyFont);
                AddHit(c1, "act_mouse", delegate { Hide(); SystemAudioPower.LaunchShell("control.exe", "main.cpl"); });

                Rectangle c2 = new Rectangle(pad + chipW + chipGap, y, chipW, chipH);
                DrawChip(g, c2, T("Питание", "Power"), "act_power", false, pal.Warn, tinyFont);
                AddHit(c2, "act_power", delegate { Hide(); SystemAudioPower.LaunchShell("control.exe", "powercfg.cpl"); });

                Rectangle c3 = new Rectangle(pad + (chipW + chipGap) * 2, y, chipW, chipH);
                DrawChip(g, c3, T("Звук", "Audio"), "act_audio", false, pal.Vol, tinyFont);
                AddHit(c3, "act_audio", delegate { Hide(); SystemAudioPower.LaunchShell("control.exe", "mmsys.cpl"); });

                Rectangle c4 = new Rectangle(pad + (chipW + chipGap) * 3, y, chipW, chipH);
                DrawChip(g, c4, "SndVol", "act_sndvol", false, pal.StudioAccent, tinyFont);
                AddHit(c4, "act_sndvol", delegate { Hide(); SystemAudioPower.LaunchShell("sndvol.exe", null); });
            }
        }

        private string GetContextSettingsUri()
        {
            if (_contextKind == "dev:Mouse") return "ms-settings:mousetouchpad";
            if (_contextKind == "dev:Keyboard") return "ms-settings:typing";
            if (_contextKind == "dev:Headset") return "ms-settings:sound";
            if (_contextKind != null && _contextKind.StartsWith("dev:")) return "ms-settings:bluetooth";
            if (_contextKind == "battery") return "ms-settings:powersleep";
            if (_contextKind == "network") return "ms-settings:network";
            return "ms-settings:sound";
        }

        private string BuildDeviceStatusLine()
        {
            List<string> parts = new List<string>();
            if (_snap.HasBattery && _snap.BatteryPct >= 0)
            {
                string bat = T("ПК: ", "PC: ") + _snap.BatteryPct + "%" + (_snap.BatteryCharging ? " CHG" : "");
                if (!_snap.BatteryCharging && _snap.BatteryMinutesLeft > 0)
                {
                    int h = _snap.BatteryMinutesLeft / 60;
                    int m = _snap.BatteryMinutesLeft % 60;
                    bat += string.Format(" ({0}h{1:00})", h, m);
                }
                parts.Add(bat);
            }
            if (_snap.Devices != null)
            {
                for (int i = 0; i < Math.Min(2, _snap.Devices.Count); i++)
                {
                    PeripheralBattery d = _snap.Devices[i];
                    string val = d.Percent >= 0 ? (d.Percent + "%") : (d.Charging ? "USB" : "?");
                    parts.Add(d.Kind + ": " + val);
                }
            }
            if (parts.Count == 0) return T("Периферия не обнаружена", "No peripherals detected");
            return string.Join("   |   ", parts.ToArray());
        }

        private void DrawQuickTile(
            Graphics g, Rectangle rc, string glyph, string title, string sub,
            bool active, Color accent, string hitId,
            Font iconFont, Font titleFont, Font subFont,
            Color baseBg, Color fg, Color subFg, Action onClick)
        {
            bool hov = (_hoverId == hitId);
            Color bg = active
                ? Color.FromArgb(hov ? 84 : 58, accent.R, accent.G, accent.B)
                : (hov ? Color.FromArgb(46, 52, 72) : baseBg);
            Color border = active
                ? Color.FromArgb(170, accent.R, accent.G, accent.B)
                : Color.FromArgb(hov ? 70 : 32, 255, 255, 255);

            FillRound(g, rc, Px(10), bg);
            DrawRound(g, rc, Px(10), border);

            Color icCol = active ? Color.FromArgb(245, 250, 255) : accent;
            Rectangle iconBox = new Rectangle(rc.X + Px(8), rc.Y + (rc.Height - Px(28)) / 2, Px(28), Px(28));
            DrawGlyph(g, glyph, iconFont, icCol, iconBox);

            int textX = rc.X + Px(38);
            int textW = rc.Width - Px(44);
            DrawText(g, title, titleFont, fg, new RectangleF(textX, rc.Y + Px(9), textW, Px(19)), StringAlignment.Near, true);
            DrawText(g, sub, subFont, active ? Color.FromArgb(225, 240, 255) : subFg, new RectangleF(textX, rc.Y + Px(29), textW, Px(18)), StringAlignment.Near, true);

            AddHit(rc, hitId, onClick);
        }

        private void DrawSliderRow(
            Graphics g, int x, int y, int w,
            string id, string glyph, string label, string valueText,
            int val, int min, int max, bool enabled, Color accent,
            Font iconFont, Font labelFont, Font valFont, Color fg, Color subFg,
            Action onIconClick, Action<int> onChange)
        {
            Rectangle iconRc = new Rectangle(x, y + Px(6), Px(30), Px(30));
            bool iconHov = (onIconClick != null && _hoverId == ("sicon_" + id));
            if (iconHov) FillRound(g, iconRc, Px(7), Color.FromArgb(36, 255, 255, 255));
            DrawGlyph(g, glyph, iconFont, enabled ? accent : subFg, iconRc);
            if (onIconClick != null) AddHit(iconRc, "sicon_" + id, onIconClick);

            int trackX = x + Px(38);
            int valW = Px(54);
            int trackW = w - Px(38) - valW - Px(10);

            DrawText(g, label, labelFont, enabled ? fg : subFg, new RectangleF(trackX, y, trackW, Px(19)), StringAlignment.Near, true);
            DrawText(g, valueText, valFont, enabled ? fg : subFg, new RectangleF(trackX + trackW + Px(6), y + Px(14), valW, Px(22)), StringAlignment.Far, false);

            int trackY = y + Px(25);
            int trackH = Math.Max(4, Px(6));
            Rectangle trackRc = new Rectangle(trackX, trackY, trackW, trackH);
            FillRound(g, trackRc, trackH / 2, Color.FromArgb(44, 255, 255, 255));

            double ratio = (max > min) ? ((double)(val - min) / (max - min)) : 0.0;
            if (ratio < 0.0) ratio = 0.0;
            if (ratio > 1.0) ratio = 1.0;

            int fillW = (int)Math.Round(trackW * ratio);
            if (enabled && fillW > 0)
            {
                FillRound(g, new Rectangle(trackX, trackY, Math.Max(trackH, fillW), trackH), trackH / 2, accent);
            }

            if (enabled)
            {
                bool activeThumb = (_dragSliderId == id || _hoverId == ("slider_" + id));
                int r = activeThumb ? Px(8) : Px(7);
                int cx = trackX + fillW;
                int cy = trackY + trackH / 2;
                using (SolidBrush outer = new SolidBrush(Color.FromArgb(245, 248, 255)))
                using (SolidBrush inner = new SolidBrush(accent))
                {
                    g.FillEllipse(outer, cx - r, cy - r, r * 2, r * 2);
                    g.FillEllipse(inner, cx - Math.Max(2, r - Px(3)), cy - Math.Max(2, r - Px(3)), Math.Max(4, (r - Px(3)) * 2), Math.Max(4, (r - Px(3)) * 2));
                }
            }

            _sliders.Add(new SliderBar
            {
                Id = id,
                TrackRect = trackRc,
                Min = min,
                Max = max,
                Enabled = enabled,
                OnChange = onChange
            });
        }

        private void DrawChip(Graphics g, Rectangle rc, string text, string hitId, bool active, Color accent, Font font)
        {
            bool hov = (_hoverId == hitId);
            Color bg = active
                ? Color.FromArgb(72, accent.R, accent.G, accent.B)
                : Color.FromArgb(hov ? 52 : 30, 255, 255, 255);
            Color bd = active
                ? Color.FromArgb(165, accent.R, accent.G, accent.B)
                : Color.FromArgb(hov ? 78 : 34, 255, 255, 255);
            FillRound(g, rc, Px(7), bg);
            DrawRound(g, rc, Px(7), bd);
            DrawText(g, text, font, active ? Color.White : Color.FromArgb(224, 232, 248), new RectangleF(rc.X + Px(2), rc.Y, rc.Width - Px(4), rc.Height), StringAlignment.Center, false);
        }

        private static Font MakeIconFont(int px)
        {
            try
            {
                Font f = new Font("Segoe Fluent Icons", px, FontStyle.Regular, GraphicsUnit.Pixel);
                if (string.Equals(f.Name, "Segoe Fluent Icons", StringComparison.OrdinalIgnoreCase)) return f;
                f.Dispose();
            }
            catch { }
            return new Font("Segoe MDL2 Assets", px, FontStyle.Regular, GraphicsUnit.Pixel);
        }

        private static void DrawGlyph(Graphics g, string glyph, Font font, Color col, Rectangle rc)
        {
            if (string.IsNullOrEmpty(glyph)) return;
            using (StringFormat sf = new StringFormat())
            using (SolidBrush br = new SolidBrush(col))
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(glyph, font, br, new RectangleF(rc.X, rc.Y, rc.Width, rc.Height), sf);
            }
        }

        private static void DrawText(Graphics g, string text, Font font, Color col, RectangleF rc, StringAlignment align, bool ellipsis)
        {
            if (string.IsNullOrEmpty(text)) return;
            Rectangle ir = Rectangle.Round(rc);
            if (ir.Width <= 0 || ir.Height <= 0) return;
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            if (ellipsis) flags |= TextFormatFlags.EndEllipsis;
            if (align == StringAlignment.Center) flags |= TextFormatFlags.HorizontalCenter;
            else if (align == StringAlignment.Far) flags |= TextFormatFlags.Right;
            else flags |= TextFormatFlags.Left;
            TextRenderer.DrawText(g, text, font, ir, col, flags);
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
