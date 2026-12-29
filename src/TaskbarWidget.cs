using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PiggyBar
{
    public sealed class TaskbarWidget : IDisposable
    {
        private const string WindowClassName = "PiggyBarWidget";

        private const int WS_CHILD = 0x40000000;
        private const int WS_POPUP = unchecked((int)0x80000000);
        private const int WS_CLIPSIBLINGS = 0x04000000;
        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WS_EX_LAYOUTRTL = 0x00400000;
        private const int GWL_EXSTYLE = -20;

        private const int WM_SETCURSOR = 0x0020;
        private const int WM_CAPTURECHANGED = 0x0215;
        private const int WM_MOUSEMOVE = 0x0200;
        private const int WM_MOUSELEAVE = 0x02A3;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_RBUTTONDOWN = 0x0204;
        private const int WM_RBUTTONUP = 0x0205;
        private const int WM_MBUTTONDOWN = 0x0207;
        private const int WM_MBUTTONUP = 0x0208;
        private const int WM_MOUSEWHEEL = 0x020A;
        private const int WM_MOUSEACTIVATE = 0x0021;
        private const int MA_NOACTIVATE = 3;

        private const uint TME_LEAVE = 0x00000002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private const int SW_SHOWNOACTIVATE = 4;
        private const uint ULW_ALPHA = 0x00000002;
        private const byte AC_SRC_OVER = 0x00;
        private const byte AC_SRC_ALPHA = 0x01;
        private const uint GW_HWNDPREV = 3;
        private const int IDC_ARROW = 32512;
        private const int IDC_SIZEWE = 32644;
        private const int IDC_SIZENS = 32645;
        private const int IDC_SIZEALL = 32646;

        private static readonly IntPtr HWND_TOP = IntPtr.Zero;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WNDCLASSEXW
        {
            public uint cbSize;
            public uint style;
            public WndProcDelegate lpfnWndProc;
            public int cbClsExtra;
            public int cbWndExtra;
            public IntPtr hInstance;
            public IntPtr hIcon;
            public IntPtr hCursor;
            public IntPtr hbrBackground;
            public string lpszMenuName;
            public string lpszClassName;
            public IntPtr hIconSm;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIZE { public int CX, CY; }

        [StructLayout(LayoutKind.Sequential)]
        private struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TRACKMOUSEEVENT
        {
            public uint cbSize;
            public uint dwFlags;
            public IntPtr hwndTrack;
            public uint dwHoverTime;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandleW(string lpModuleName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern ushort RegisterClassExW(ref WNDCLASSEXW lpwcx);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateWindowExW(
            int dwExStyle, string lpClassName, string lpWindowName, int dwStyle,
            int x, int y, int nWidth, int nHeight,
            IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);

        [DllImport("user32.dll")]
        private static extern bool DestroyWindow(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr DefWindowProcW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr LoadCursorW(IntPtr hInstance, IntPtr lpCursorName);

        [DllImport("user32.dll")]
        private static extern IntPtr SetCursor(IntPtr hCursor);

        [DllImport("user32.dll")]
        private static extern IntPtr SetCapture(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowW(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowExW(IntPtr parent, IntPtr after, string cls, string title);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern bool ScreenToClient(IntPtr hWnd, ref POINT pt);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int GetWindowLongW(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool TrackMouseEvent(ref TRACKMOUSEEVENT lpEventTrack);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, IntPtr pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, uint crKey, ref BLENDFUNCTION pblend, uint dwFlags);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern uint GetPixel(IntPtr hdc, int nXPos, int nYPos);

        private static bool _classRegistered;
        private static WndProcDelegate _staticWndProc;
        private static TaskbarWidget _activeInstance;

        private IntPtr _hwnd = IntPtr.Zero;
        private IntPtr _taskbar = IntPtr.Zero;
        private bool _hover;
        private int _hoverX = -1;
        private int _hoverY = -1;
        private bool _lightTheme;
        private bool _lastFullTrayMode = true;
        private BarPosition _attachedPosition = BarPosition.Taskbar;
        private bool _attachedPopup = false;
        private Color _sampledBg = Color.FromArgb(255, 25, 29, 38);
        private DateTime _lastBgSample = DateTime.MinValue;
        private int _width = 180;
        private int _height = 48;
        private int _lastLeft = -9999;
        private int _lastTop = -9999;
        private int _lastWidth = -1;
        private int _lastHeight = -1;
        private Rectangle _pigZone = Rectangle.Empty;
        private Rectangle _treeZone = Rectangle.Empty;
        private Rectangle _volZone = Rectangle.Empty;
        private Rectangle _trayZone = Rectangle.Empty;
        private Rectangle _netZone = Rectangle.Empty;
        private Rectangle _langZone = Rectangle.Empty;
        private Rectangle _clockZone = Rectangle.Empty;
        private int _overflowSeenOpenTick = 0;
        private bool _overflowWasOpenOnDown = false;

        private sealed class ZoneRect
        {
            public Rectangle Bounds;
            public string Kind;
        }

        private enum DragKind
        {
            None = 0,
            PendingMove = 1,
            Move = 2,
            ResizeStart = 3,
            ResizeEnd = 4,
            ResizeScale = 5
        }

        private DragKind _dragKind = DragKind.None;
        private Point _dragStartScreen;
        private int _dragStartOffsetDp;
        private int _dragStartStretchDp;
        private int _dragStartScalePct = 100;
        private int _curOffsetDp;
        private int _curStretchDp;
        private int _curScalePct = 100;
        private int _curNaturalLenPx;
        private int _curMaxLenPx;
        private float _uiScale = 1.0f;

        private readonly List<ZoneRect> _standardRightZones = new List<ZoneRect>();
        private readonly List<ZoneRect> _piggyMenuZones = new List<ZoneRect>();

        public event Action PigClicked;
        public event Action MetricsClicked;
        public event Action VolumeClicked;
        public event Action<int> VolumeScrolled;
        public event Action TrayOverflowClicked;
        public event Action NetworkClicked;
        public event Action LanguageClicked;
        public event Action ClockClicked;
        public event Action MiddleClicked;
        public event Action<Point> RightClicked;
        public event Action<string, Point> StandardRightClicked;
        public event Action MenuDismissRequested;
        public event Action<int, int, int, bool> FloatingGeometryChanged;

        public IntPtr Handle { get { return _hwnd; } }

        public bool IsAlive
        {
            get
            {
                if (_hwnd == IntPtr.Zero || !IsWindow(_hwnd)) return false;
                if (_attachedPopup) return true;
                return _taskbar != IntPtr.Zero && IsWindow(_taskbar);
            }
        }

        public Rectangle GetScreenBounds()
        {
            RECT r;
            if (IsAlive && GetWindowRect(_hwnd, out r))
            {
                return new Rectangle(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
            }
            return Rectangle.Empty;
        }

        public int Dpi
        {
            get
            {
                if (_taskbar != IntPtr.Zero)
                {
                    try
                    {
                        uint d = GetDpiForWindow(_taskbar);
                        if (d > 0) return (int)d;
                    }
                    catch { }
                }
                return 96;
            }
        }

        private int Dpx(int v) { return (int)Math.Round(v * Dpi / 96.0); }
        private int Px(int v) { return (int)Math.Round(v * Dpi / 96.0 * _uiScale); }
        private float Fpt(float pt) { return Math.Max(5.5f, pt * _uiScale); }

        public bool Attach()
        {
            return Attach(_attachedPosition);
        }

        public bool Attach(bool aboveTaskbar)
        {
            return Attach(aboveTaskbar ? BarPosition.AboveTaskbar : BarPosition.Taskbar);
        }

        public bool Attach(BarPosition position)
        {
            Detach();
            bool popup = (position != BarPosition.Taskbar);
            _attachedPosition = position;
            _attachedPopup = popup;
            _taskbar = FindWindowW("Shell_TrayWnd", null);

            RECT tb = new RECT();
            if (!popup)
            {
                if (_taskbar == IntPtr.Zero || FindWindowExW(_taskbar, IntPtr.Zero, "TrayNotifyWnd", null) == IntPtr.Zero)
                {
                    _taskbar = IntPtr.Zero;
                    return false;
                }

                GetWindowRect(_taskbar, out tb);
                if (tb.Bottom - tb.Top > tb.Right - tb.Left)
                {
                    _taskbar = IntPtr.Zero;
                    return false;
                }
            }
            else if (_taskbar != IntPtr.Zero)
            {
                GetWindowRect(_taskbar, out tb);
            }

            RefreshTheme();
            IntPtr hInst = GetModuleHandleW(null);
            _activeInstance = this;

            if (!_classRegistered)
            {
                _staticWndProc = new WndProcDelegate(StaticWndProc);
                WNDCLASSEXW wc = new WNDCLASSEXW();
                wc.cbSize = (uint)Marshal.SizeOf(typeof(WNDCLASSEXW));
                wc.lpfnWndProc = _staticWndProc;
                wc.hInstance = hInst;
                wc.hCursor = LoadCursorW(IntPtr.Zero, new IntPtr(IDC_ARROW));
                wc.lpszClassName = WindowClassName;
                ushort atom = RegisterClassExW(ref wc);
                int err = Marshal.GetLastWin32Error();
                _classRegistered = (atom != 0 || err == 1410);
                if (!_classRegistered) return false;
            }

            if (popup)
            {
                _hwnd = CreateWindowExW(
                    WS_EX_LAYERED | WS_EX_NOACTIVATE | WS_EX_TOPMOST | WS_EX_TOOLWINDOW,
                    WindowClassName,
                    "PiggyBarWidget",
                    WS_POPUP,
                    0, 0, 1, Dpx(44),
                    IntPtr.Zero, IntPtr.Zero, hInst, IntPtr.Zero);
            }
            else
            {
                _hwnd = CreateWindowExW(
                    WS_EX_LAYERED | WS_EX_NOACTIVATE,
                    WindowClassName,
                    "PiggyBarWidget",
                    WS_CHILD | WS_CLIPSIBLINGS,
                    0, 0, 1, tb.Bottom - tb.Top,
                    _taskbar, IntPtr.Zero, hInst, IntPtr.Zero);
            }

            if (_hwnd == IntPtr.Zero)
            {
                _taskbar = IntPtr.Zero;
                return false;
            }

            ShowWindow(_hwnd, SW_SHOWNOACTIVATE);
            return true;
        }

        public void Detach()
        {
            if (_hwnd != IntPtr.Zero)
            {
                try { DestroyWindow(_hwnd); } catch { }
                _hwnd = IntPtr.Zero;
            }
            _taskbar = IntPtr.Zero;
            _hover = false;
            _lastLeft = -9999;
            _lastTop = -9999;
            _lastWidth = -1;
            _lastHeight = -1;
        }

        public void RefreshTheme()
        {
            try
            {
                object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0);
                _lightTheme = (v is int && (int)v != 0);
            }
            catch { _lightTheme = false; }
        }

        private static IntPtr StaticWndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            TaskbarWidget inst = _activeInstance;
            if (inst != null && hWnd == inst._hwnd)
            {
                return inst.HandleWndProc(hWnd, msg, wParam, lParam);
            }
            return DefWindowProcW(hWnd, msg, wParam, lParam);
        }

        private DragKind HitTestEdge(int x, int y)
        {
            if (!_attachedPopup) return DragKind.None;
            int grip = Math.Max(6, Dpx(7));
            if (_attachedPosition == BarPosition.Right)
            {
                if (y <= grip) return DragKind.ResizeStart;
                if (y >= _height - grip) return DragKind.ResizeEnd;
                if (x <= grip) return DragKind.ResizeScale;
                return DragKind.None;
            }
            if (x <= grip) return DragKind.ResizeStart;
            if (x >= _width - grip) return DragKind.ResizeEnd;
            if (_attachedPosition == BarPosition.Top && y >= _height - grip) return DragKind.ResizeScale;
            if (_attachedPosition == BarPosition.AboveTaskbar && y <= grip) return DragKind.ResizeScale;
            return DragKind.None;
        }

        private int GetCursorIdForKind(DragKind kind)
        {
            if (kind == DragKind.Move) return IDC_SIZEALL;
            if (kind == DragKind.ResizeStart || kind == DragKind.ResizeEnd)
            {
                return (_attachedPosition == BarPosition.Right) ? IDC_SIZENS : IDC_SIZEWE;
            }
            if (kind == DragKind.ResizeScale)
            {
                return (_attachedPosition == BarPosition.Right) ? IDC_SIZEWE : IDC_SIZENS;
            }
            return IDC_ARROW;
        }

        private IntPtr HandleWndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            switch (msg)
            {
                case WM_SETCURSOR:
                {
                    DragKind effective = (_dragKind != DragKind.None && _dragKind != DragKind.PendingMove)
                        ? _dragKind
                        : HitTestEdge(_hoverX, _hoverY);
                    SetCursor(LoadCursorW(IntPtr.Zero, new IntPtr(GetCursorIdForKind(effective))));
                    return new IntPtr(1);
                }

                case WM_MOUSEMOVE:
                {
                    _hoverX = (short)(lParam.ToInt32() & 0xFFFF);
                    _hoverY = (short)((lParam.ToInt32() >> 16) & 0xFFFF);
                    if (!_trayZone.IsEmpty && _trayZone.Contains(_hoverX, _hoverY))
                    {
                        _overflowSeenOpenTick = SystemAudioPower.IsTrayOverflowOpen() ? Environment.TickCount : 0;
                    }
                    if (!_hover)
                    {
                        _hover = true;
                        TRACKMOUSEEVENT tme = new TRACKMOUSEEVENT();
                        tme.cbSize = (uint)Marshal.SizeOf(typeof(TRACKMOUSEEVENT));
                        tme.dwFlags = TME_LEAVE;
                        tme.hwndTrack = hWnd;
                        TrackMouseEvent(ref tme);
                    }

                    if (_dragKind != DragKind.None)
                    {
                        Point cur = Cursor.Position;
                        int dxPx = cur.X - _dragStartScreen.X;
                        int dyPx = cur.Y - _dragStartScreen.Y;
                        double dpiScale = Dpi / 96.0;
                        int dxDp = (int)Math.Round(dxPx / dpiScale);
                        int dyDp = (int)Math.Round(dyPx / dpiScale);

                        if (_dragKind == DragKind.PendingMove)
                        {
                            if (Math.Abs(dxPx) >= 5 || Math.Abs(dyPx) >= 5)
                            {
                                _dragKind = DragKind.Move;
                                SetCursor(LoadCursorW(IntPtr.Zero, new IntPtr(IDC_SIZEALL)));
                            }
                            else
                            {
                                return IntPtr.Zero;
                            }
                        }

                        if (_dragKind == DragKind.Move)
                        {
                            int newOff;
                            if (_attachedPosition == BarPosition.Right) newOff = _dragStartOffsetDp + dyDp;
                            else if (_attachedPosition == BarPosition.Top) newOff = _dragStartOffsetDp + dxDp;
                            else newOff = Math.Max(0, _dragStartOffsetDp - dxDp);

                            if (FloatingGeometryChanged != null)
                            {
                                FloatingGeometryChanged(newOff, _curStretchDp, _curScalePct, false);
                            }
                        }
                        else if (_dragKind == DragKind.ResizeStart || _dragKind == DragKind.ResizeEnd)
                        {
                            int maxStretchDp = Math.Max(0, (int)Math.Round((_curMaxLenPx - _curNaturalLenPx) / dpiScale));
                            int deltaAlong = (_attachedPosition == BarPosition.Right) ? dyDp : dxDp;
                            int rawStretch = (_dragKind == DragKind.ResizeEnd)
                                ? (_dragStartStretchDp + deltaAlong)
                                : (_dragStartStretchDp - deltaAlong);
                            int clampedStretch = Math.Max(0, Math.Min(maxStretchDp, rawStretch));
                            int actualDelta = clampedStretch - _dragStartStretchDp;

                            int newOff;
                            if (_attachedPosition == BarPosition.Top || _attachedPosition == BarPosition.Right)
                            {
                                newOff = (_dragKind == DragKind.ResizeEnd)
                                    ? (_dragStartOffsetDp + actualDelta / 2)
                                    : (_dragStartOffsetDp - actualDelta / 2);
                            }
                            else
                            {
                                newOff = (_dragKind == DragKind.ResizeEnd)
                                    ? Math.Max(0, _dragStartOffsetDp - actualDelta)
                                    : _dragStartOffsetDp;
                            }

                            if (FloatingGeometryChanged != null)
                            {
                                FloatingGeometryChanged(newOff, clampedStretch, _curScalePct, false);
                            }
                        }
                        else if (_dragKind == DragKind.ResizeScale)
                        {
                            int deltaThick = (_attachedPosition == BarPosition.Right)
                                ? -dxDp
                                : ((_attachedPosition == BarPosition.Top) ? dyDp : -dyDp);
                            int newScale = Math.Max(80, Math.Min(140, _dragStartScalePct + deltaThick * 2));
                            if (FloatingGeometryChanged != null)
                            {
                                FloatingGeometryChanged(_curOffsetDp, _curStretchDp, newScale, false);
                            }
                        }
                    }
                    return IntPtr.Zero;
                }

                case WM_MOUSELEAVE:
                    _hover = false;
                    _hoverX = -1;
                    _hoverY = -1;
                    _overflowSeenOpenTick = 0;
                    return IntPtr.Zero;

                case WM_CAPTURECHANGED:
                    if (_dragKind != DragKind.None)
                    {
                        bool wasActive = (_dragKind != DragKind.PendingMove);
                        _dragKind = DragKind.None;
                        if (wasActive && FloatingGeometryChanged != null)
                        {
                            FloatingGeometryChanged(_curOffsetDp, _curStretchDp, _curScalePct, true);
                        }
                    }
                    return IntPtr.Zero;

                case WM_LBUTTONDOWN:
                {
                    if (MenuDismissRequested != null) MenuDismissRequested();
                    int downX = (short)(lParam.ToInt32() & 0xFFFF);
                    int downY = (short)((lParam.ToInt32() >> 16) & 0xFFFF);
                    bool onTrayDown = !_trayZone.IsEmpty && _trayZone.Contains(downX, downY);
                    _overflowWasOpenOnDown = onTrayDown &&
                        (SystemAudioPower.IsTrayOverflowOpen() ||
                         (_overflowSeenOpenTick != 0 && unchecked(Environment.TickCount - _overflowSeenOpenTick) <= 350));
                    if (_attachedPopup)
                    {
                        int x = (short)(lParam.ToInt32() & 0xFFFF);
                        int y = (short)((lParam.ToInt32() >> 16) & 0xFFFF);
                        DragKind edge = HitTestEdge(x, y);
                        _dragStartScreen = Cursor.Position;
                        _dragStartOffsetDp = _curOffsetDp;
                        _dragStartStretchDp = _curStretchDp;
                        _dragStartScalePct = _curScalePct;
                        _dragKind = (edge != DragKind.None) ? edge : DragKind.PendingMove;
                        SetCapture(hWnd);
                    }
                    return IntPtr.Zero;
                }

                case WM_MBUTTONDOWN:
                case WM_RBUTTONDOWN:
                    if (MenuDismissRequested != null) MenuDismissRequested();
                    return IntPtr.Zero;

                case WM_LBUTTONUP:
                {
                    DragKind ended = _dragKind;
                    _dragKind = DragKind.None;
                    if (ended != DragKind.None)
                    {
                        ReleaseCapture();
                    }
                    if (ended == DragKind.Move || ended == DragKind.ResizeStart || ended == DragKind.ResizeEnd || ended == DragKind.ResizeScale)
                    {
                        if (FloatingGeometryChanged != null)
                        {
                            FloatingGeometryChanged(_curOffsetDp, _curStretchDp, _curScalePct, true);
                        }
                        return IntPtr.Zero;
                    }

                    int x = (short)(lParam.ToInt32() & 0xFFFF);
                    int y = (short)((lParam.ToInt32() >> 16) & 0xFFFF);
                    if ((!_pigZone.IsEmpty && _pigZone.Contains(x, y)) ||
                        (!_treeZone.IsEmpty && _treeZone.Contains(x, y)))
                    {
                        if (PigClicked != null) PigClicked();
                    }
                    else if (!_volZone.IsEmpty && _volZone.Contains(x, y))
                    {
                        if (VolumeClicked != null) VolumeClicked();
                    }
                    else if (!_trayZone.IsEmpty && _trayZone.Contains(x, y))
                    {
                        bool wasOpen = _overflowWasOpenOnDown;
                        _overflowWasOpenOnDown = false;
                        _overflowSeenOpenTick = 0;
                        if (!wasOpen || SystemAudioPower.IsTrayOverflowOpen())
                        {
                            if (TrayOverflowClicked != null) TrayOverflowClicked();
                        }
                    }
                    else if (!_netZone.IsEmpty && _netZone.Contains(x, y))
                    {
                        if (NetworkClicked != null) NetworkClicked();
                    }
                    else if (!_langZone.IsEmpty && _langZone.Contains(x, y))
                    {
                        if (LanguageClicked != null) LanguageClicked();
                    }
                    else if (!_clockZone.IsEmpty && _clockZone.Contains(x, y))
                    {
                        if (ClockClicked != null) ClockClicked();
                    }
                    else
                    {
                        if (MetricsClicked != null) MetricsClicked();
                    }
                    return IntPtr.Zero;
                }

                case WM_MOUSEWHEEL:
                {
                    if (!_volZone.IsEmpty)
                    {
                        int delta = (short)((wParam.ToInt64() >> 16) & 0xFFFF);
                        if (delta != 0 && VolumeScrolled != null)
                        {
                            VolumeScrolled(delta > 0 ? 4 : -4);
                        }
                    }
                    return IntPtr.Zero;
                }

                case WM_MBUTTONUP:
                    if (MiddleClicked != null) MiddleClicked();
                    return IntPtr.Zero;

                case WM_RBUTTONUP:
                {
                    int x = (short)(lParam.ToInt32() & 0xFFFF);
                    int y = (short)((lParam.ToInt32() >> 16) & 0xFFFF);
                    Point screenPt = Cursor.Position;
                    for (int i = 0; i < _standardRightZones.Count; i++)
                    {
                        ZoneRect z = _standardRightZones[i];
                        if (z.Bounds.Contains(x, y))
                        {
                            if (StandardRightClicked != null) StandardRightClicked(z.Kind, screenPt);
                            return IntPtr.Zero;
                        }
                    }
                    for (int i = 0; i < _piggyMenuZones.Count; i++)
                    {
                        ZoneRect z = _piggyMenuZones[i];
                        if (z.Bounds.Contains(x, y))
                        {
                            if (RightClicked != null) RightClicked(screenPt);
                            return IntPtr.Zero;
                        }
                    }
                    if (RightClicked != null) RightClicked(screenPt);
                    return IntPtr.Zero;
                }

                case WM_MOUSEACTIVATE:
                    if (SystemAudioPower.IsTrayOverflowOpen())
                    {
                        _overflowSeenOpenTick = Environment.TickCount;
                    }
                    return new IntPtr(MA_NOACTIVATE);
            }
            return DefWindowProcW(hWnd, msg, wParam, lParam);
        }

        public void RenderAndPosition(AppSettings settings, TelemetrySnapshot snap, int animTick, bool isPetted, int petPhase)
        {
            bool wantPopup = (settings.Position != BarPosition.Taskbar);
            if (wantPopup != _attachedPopup)
            {
                Attach(settings.Position);
            }
            else if (settings.Position != _attachedPosition)
            {
                _attachedPosition = settings.Position;
                _lastLeft = -9999;
                _lastTop = -9999;
            }
            if (!IsAlive) return;

            _curOffsetDp = settings.TaskbarOffset;
            _curStretchDp = settings.FloatStretch;
            _curScalePct = Math.Max(80, Math.Min(140, settings.BarScalePct));
            _uiScale = wantPopup ? (_curScalePct / 100.0f) : 1.0f;

            if (settings.Position == BarPosition.Right)
            {
                RenderVerticalSidebar(settings, snap, animTick, isPetted, petPhase);
                return;
            }

            RECT barClient = new RECT();
            if (_taskbar != IntPtr.Zero) GetClientRect(_taskbar, out barClient);
            bool floating = _attachedPopup;
            int H = floating ? Px(44) : Math.Max(32, barClient.Bottom - barClient.Top);
            _height = H;
            bool fullTray = !floating && settings.FullTrayMode;
            _lastFullTrayMode = fullTray;

            int fadeW = fullTray ? Px(18) : 0;
            int padX = Px(10);
            int rightPad = fullTray ? Px(10) : ((floating || settings.ShowPillBg) ? Px(10) : Px(12));
            int gap = Px(Math.Max(4, Math.Min(28, settings.ModuleGap)));
            int metricW = (settings.Style == BarStyle.Speedo) ? Px(52) : Px(48);
            int tempW = Px(38);
            int netW = Px(56);
            int pingW = Px(46);
            int vpnW = Px(42);
            int pigScale = Math.Max(2, (H - Px(3)) / PixelPigs.GetLogicalHeight());
            int treeW = settings.NewYearMode ? (PixelPigs.GetTreeLogicalWidth() * pigScale) : 0;
            int pigW = settings.ShowPig ? (PixelPigs.GetLogicalWidth(settings.Pig) * pigScale) : 0;
            int treeGap = Px(4);

            bool hasDevices = settings.ShowDevices && snap.Devices != null && snap.Devices.Count > 0;
            bool hasBat = settings.ShowBattery && snap.HasBattery && snap.BatteryPct >= 0;
            bool hasVol = settings.ShowVolume && snap.HasAudio && snap.VolumePct >= 0;
            int devDividerW = Px(10);
            int devGap = Px(8);
            int[] devWidths = null;
            int devicesBlockW = 0;
            if (hasDevices)
            {
                devWidths = new int[snap.Devices.Count];
                for (int i = 0; i < snap.Devices.Count; i++)
                {
                    if (i > 0) devicesBlockW += devGap;
                    devWidths[i] = MeasureDeviceWidth(snap.Devices[i]);
                    devicesBlockW += devWidths[i];
                }
            }
            int batW = hasBat ? MeasureStatusWidth(snap.BatteryPct.ToString() + "%", snap.BatteryCharging) : 0;
            int volW = hasVol ? MeasureStatusWidth(snap.VolumeMuted ? "MUTE" : (snap.VolumePct.ToString() + "%"), false) : 0;

            int sysDivW = Px(14);
            int chevW = Px(26);
            int netIconW = Px(28);
            int langW = Px(30);
            int clockW = Px(88);
            int sysGap = Px(7);
            int trayBlockW = chevW + sysGap + netIconW + sysGap + langW + sysGap + clockW;

            string[] orderedIds = settings.GetOrderedModules();
            List<string> visMods = new List<string>();
            List<int> visWidths = new List<int>();
            for (int i = 0; i < orderedIds.Length; i++)
            {
                string id = orderedIds[i];
                int mw = 0;
                if (id == "tree" && settings.NewYearMode) mw = treeW;
                else if (id == "pet" && settings.ShowPig) mw = pigW;
                else if (id == "cpu" && settings.ShowCpu) mw = metricW;
                else if (id == "ram" && settings.ShowRam) mw = metricW;
                else if (id == "gpu" && settings.ShowGpu) mw = metricW;
                else if (id == "temp" && settings.ShowTemps && (snap.CpuTempC > 0f || snap.GpuTempC > 0f)) mw = tempW;
                else if (id == "net" && settings.ShowNet) mw = netW;
                else if (id == "ping" && settings.ShowPing) mw = pingW;
                else if (id == "vpn" && settings.ShowVpn) mw = vpnW;
                else if (id == "devices" && hasDevices) mw = devicesBlockW;
                else if (id == "battery" && hasBat) mw = batW;
                else if (id == "volume" && hasVol) mw = volW;
                else if (id == "tray" && fullTray) mw = trayBlockW;

                if (mw > 0)
                {
                    visMods.Add(id);
                    visWidths.Add(mw);
                }
            }

            int barW = Math.Max(Dpx(640), barClient.Right - barClient.Left);
            Rectangle waH = GetWorkingArea();
            int maxAllowedW = floating ? Math.Max(Dpx(200), waH.Width - Dpx(8)) : Math.Max(Dpx(200), barW - Dpx(140));
            int reqShiftPx = (fullTray && settings.TaskbarOffset > 0) ? Dpx(settings.TaskbarOffset) : 0;
            bool trayIsLast = fullTray && visMods.Count >= 2 && visMods[visMods.Count - 1] == "tray";
            int trayGapShiftPx = trayIsLast ? reqShiftPx : 0;
            int extraRightShiftPx = (!trayIsLast) ? reqShiftPx : 0;

            int contentW = padX + rightPad + extraRightShiftPx;
            for (int i = 0; i < visMods.Count; i++)
            {
                if (i > 0) contentW += GetBetweenGap(visMods[i - 1], visMods[i], gap, treeGap, devDividerW, sysDivW);
                if (trayIsLast && i == visMods.Count - 1) contentW += trayGapShiftPx;
                contentW += visWidths[i];
            }

            if (visMods.Count == 0) contentW = Px(52);
            int totalW = fadeW + contentW;
            if (totalW > maxAllowedW)
            {
                int excess = totalW - maxAllowedW;
                if (trayGapShiftPx > 0)
                {
                    int cut = Math.Min(trayGapShiftPx, excess);
                    trayGapShiftPx -= cut;
                    totalW -= cut;
                }
                else if (extraRightShiftPx > 0)
                {
                    int cut = Math.Min(extraRightShiftPx, excess);
                    extraRightShiftPx -= cut;
                    totalW -= cut;
                }
            }
            int extraLeftPad = 0;
            int extraStretchW = 0;
            if (fullTray)
            {
                int nativeTrayW = GetNativeTrayWidth();
                int minCoverW = nativeTrayW + fadeW + Dpx(12);
                if (totalW < minCoverW)
                {
                    extraLeftPad = minCoverW - totalW;
                    totalW = minCoverW;
                }
            }
            else if (floating)
            {
                _curNaturalLenPx = totalW;
                _curMaxLenPx = maxAllowedW;
                if (settings.FloatStretch > 0)
                {
                    int targetW = Math.Min(maxAllowedW, totalW + Dpx(settings.FloatStretch));
                    extraStretchW = Math.Max(0, targetW - totalW);
                    totalW = targetW;
                }
            }
            _width = totalW;

            using (Bitmap bmp = new Bitmap(_width, _height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.FromArgb(0, 0, 0, 0));
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                    int pillInsetY = settings.ShowPillBg ? Px(2) : Px(3);
                    int pillH = H - pillInsetY * 2;
                    Rectangle pillRect = new Rectangle(Px(1), pillInsetY, _width - Px(2), pillH);
                    int radius = Math.Min(Px(10), pillH / 2);

                    ThemePalette pal = Themes.Get(settings.Theme);

                    if (fullTray)
                    {
                        Color bgCol = GetTaskbarBgColor();
                        if (fadeW > 0)
                        {
                            using (LinearGradientBrush fgBrush = new LinearGradientBrush(
                                new Rectangle(0, 0, fadeW + 1, H),
                                Color.FromArgb(0, bgCol.R, bgCol.G, bgCol.B),
                                Color.FromArgb(255, bgCol.R, bgCol.G, bgCol.B),
                                LinearGradientMode.Horizontal))
                            {
                                g.FillRectangle(fgBrush, 0, 0, fadeW, H);
                            }
                        }
                        using (SolidBrush solidBg = new SolidBrush(Color.FromArgb(255, bgCol.R, bgCol.G, bgCol.B)))
                        {
                            g.FillRectangle(solidBg, fadeW, 0, _width - fadeW, H);
                        }
                        Color topLine = settings.Theme != ColorTheme.Classic
                            ? pal.TopBorder
                            : (settings.NewYearMode
                                ? (_lightTheme ? Color.FromArgb(62, 110, 185, 255) : Color.FromArgb(72, 175, 228, 255))
                                : (_lightTheme ? Color.FromArgb(24, 0, 0, 0) : Color.FromArgb(28, 255, 255, 255)));
                        using (Pen topPen = new Pen(topLine, 1f))
                        {
                            g.DrawLine(topPen, fadeW, 0, _width, 0);
                        }
                    }
                    else if (floating || settings.ShowPillBg)
                    {
                        Color bg = _lightTheme
                            ? Color.FromArgb(_hover ? 248 : 238, 245, 247, 252)
                            : Color.FromArgb(_hover ? 246 : 236, pal.StudioBgTop.R, pal.StudioBgTop.G, pal.StudioBgTop.B);
                        Color border = _lightTheme
                            ? Color.FromArgb(_hover ? 58 : 34, 15, 23, 42)
                            : Color.FromArgb(_hover ? 120 : 72, pal.StudioAccent.R, pal.StudioAccent.G, pal.StudioAccent.B);
                        FillRoundRect(g, pillRect, radius, bg);
                        DrawRoundRect(g, pillRect, radius, border, 1f);
                    }
                    else
                    {
                        if (_hover)
                        {
                            Color hoverBg = _lightTheme
                                ? Color.FromArgb(22, 0, 0, 0)
                                : Color.FromArgb(24, 255, 255, 255);
                            FillRoundRect(g, new Rectangle(Px(1), pillInsetY, _width - Px(8), pillH), Px(6), hoverBg);
                        }
                        Color sepCol = _lightTheme ? Color.FromArgb(40, 0, 0, 0) : Color.FromArgb(46, 255, 255, 255);
                        using (Pen sep = new Pen(sepCol, 1f))
                        {
                            int sx = _width - Px(3);
                            g.DrawLine(sep, sx, Px(10), sx, H - Px(10));
                        }
                    }

                    if (settings.NewYearMode)
                    {
                        DrawTaskbarSnow(g, fadeW + Px(2), _width - Px(4), H, animTick, false);
                    }

                    int curX = fadeW + extraLeftPad + padX;
                    _pigZone = Rectangle.Empty;
                    _treeZone = Rectangle.Empty;
                    _volZone = Rectangle.Empty;
                    _trayZone = Rectangle.Empty;
                    _netZone = Rectangle.Empty;
                    _langZone = Rectangle.Empty;
                    _clockZone = Rectangle.Empty;
                    _standardRightZones.Clear();
                    _piggyMenuZones.Clear();

                    PigMood mood = PixelPigs.ComputeMood(snap.CpuPct, snap.GpuPct, isPetted);
                    int spriteH = PixelPigs.GetLogicalHeight() * pigScale;
                    int spriteY = settings.NewYearMode ? Math.Max(0, (H - spriteH) / 2 - Px(2)) : ((H - spriteH) / 2);

                    // Precompute module X positions for seamless snowbank across adjacent tree+pet
                    int[] modX = new int[visMods.Count];
                    int scanX = curX + ((visMods.Count == 1 && extraStretchW > 0) ? (extraStretchW / 2) : 0);
                    for (int i = 0; i < visMods.Count; i++)
                    {
                        if (i > 0) scanX += GetBetweenGap(visMods[i - 1], visMods[i], gap, treeGap, devDividerW, sysDivW);
                        if (trayIsLast && i == visMods.Count - 1) scanX += trayGapShiftPx;
                        int spreadShift = (extraStretchW > 0 && visMods.Count > 1)
                            ? (int)Math.Round((double)extraStretchW * i / (visMods.Count - 1))
                            : 0;
                        modX[i] = scanX + spreadShift;
                        scanX += visWidths[i];
                    }

                    // Background snowbanks under tree/pet groups
                    if (settings.NewYearMode)
                    {
                        for (int i = 0; i < visMods.Count; i++)
                        {
                            if (visMods[i] != "tree" && visMods[i] != "pet") continue;
                            int spanStart = modX[i];
                            int spanEnd = modX[i] + visWidths[i];
                            if (i + 1 < visMods.Count && (visMods[i + 1] == "tree" || visMods[i + 1] == "pet"))
                            {
                                spanEnd = modX[i + 1] + visWidths[i + 1];
                                i++;
                            }
                            DrawTaskbarSnowGround(g, spanStart - Px(4), (spanEnd - spanStart) + Px(8), H, animTick, false);
                        }
                    }

                    PixelPigs.PlotRectFn plot = delegate(int px, int py, int pw, int ph, RgbColor c, int a)
                    {
                        using (SolidBrush br = new SolidBrush(Color.FromArgb(a, c.R, c.G, c.B)))
                        {
                            g.FillRectangle(br, px, py, pw, ph);
                        }
                    };

                    LangPack lp = Localization.Get(settings.Language);
                    string uiFontName = Localization.GetUiFontFamily(settings.Language);

                    using (Font lblFont = new Font("Segoe UI", Fpt(8.0f), FontStyle.Bold, GraphicsUnit.Point))
                    using (Font valFont = new Font("Segoe UI Semibold", Fpt(10.2f), FontStyle.Bold, GraphicsUnit.Point))
                    using (Font badgeFont = new Font("Segoe UI", Fpt(8.2f), FontStyle.Bold, GraphicsUnit.Point))
                    using (Font devIconFont = MakeIconFont(Px(14)))
                    using (Font boltFont = MakeIconFont(Px(10)))
                    using (Font devValFont = new Font("Segoe UI Semibold", Fpt(8.8f), FontStyle.Bold, GraphicsUnit.Point))
                    using (Font sysIconFont = MakeIconFont(Px(16)))
                    using (Font chevFont = MakeIconFont(Px(11)))
                    using (Font langFont = new Font(uiFontName, Fpt(8.2f), FontStyle.Bold, GraphicsUnit.Point))
                    using (Font timeFont = new Font("Segoe UI Semibold", Fpt(10.6f), FontStyle.Bold, GraphicsUnit.Point))
                    using (Font dateFont = new Font(uiFontName, Fpt(7.6f), FontStyle.Bold, GraphicsUnit.Point))
                    {
                        Color lblCol = _lightTheme ? Color.FromArgb(190, 62, 70, 86) : Color.FromArgb(185, 168, 178, 198);
                        Color fg = _lightTheme ? Color.FromArgb(245, 20, 24, 34) : Color.FromArgb(245, 244, 247, 255);
                        Color subFg = _lightTheme ? Color.FromArgb(195, 58, 68, 86) : Color.FromArgb(205, 168, 184, 212);

                        for (int i = 0; i < visMods.Count; i++)
                        {
                            string id = visMods[i];
                            int mx = modX[i];
                            int mw = visWidths[i];

                            if (i > 0 && ShouldDrawDivider(visMods[i - 1], id))
                            {
                                int prevRight = modX[i - 1] + visWidths[i - 1];
                                int divX = (id == "tray" && trayGapShiftPx > 0)
                                    ? (mx - sysDivW / 2)
                                    : (prevRight + (mx - prevRight) / 2);
                                Color divCol = _lightTheme ? Color.FromArgb(38, 0, 0, 0) : Color.FromArgb(40, 255, 255, 255);
                                using (Pen dp = new Pen(divCol, 1f))
                                {
                                    g.DrawLine(dp, divX, Px(12), divX, H - Px(12));
                                }
                            }

                            if (id == "tree")
                            {
                                g.SmoothingMode = SmoothingMode.None;
                                PixelPigs.DrawChristmasTree(plot, mx, spriteY, pigScale, animTick);
                                g.SmoothingMode = SmoothingMode.AntiAlias;
                                _treeZone = new Rectangle(mx - Px(2), 0, mw + Px(4), H);
                                int zs = (i == 0 ? 0 : mx - Px(6));
                                _piggyMenuZones.Add(new ZoneRect { Bounds = new Rectangle(zs, 0, (mx + mw + Px(6)) - zs, H), Kind = "piggy" });
                            }
                            else if (id == "pet")
                            {
                                g.SmoothingMode = SmoothingMode.None;
                                PixelPigs.DrawPig(plot, mx, spriteY, pigScale, settings.Pig, mood, animTick, isPetted, petPhase, settings.NewYearMode);
                                g.SmoothingMode = SmoothingMode.AntiAlias;
                                int zs = (i == 0 ? 0 : mx - Px(6));
                                _piggyMenuZones.Add(new ZoneRect { Bounds = new Rectangle(zs, 0, (mx + mw + Px(6)) - zs, H), Kind = "piggy" });
                                _pigZone = new Rectangle(mx - Px(2), 0, mw + Px(4), H);
                            }
                            else if (id == "cpu")
                            {
                                DrawMetricColumn(g, mx, H, mw, "CPU", snap.CpuPct, snap.CpuHistory, settings.Style, lblFont, valFont, lblCol, pal.Cpu, pal, animTick);
                                int zs = (i == 0 ? 0 : mx - Px(6));
                                _piggyMenuZones.Add(new ZoneRect { Bounds = new Rectangle(zs, 0, (mx + mw + Px(6)) - zs, H), Kind = "piggy" });
                            }
                            else if (id == "ram")
                            {
                                DrawMetricColumn(g, mx, H, mw, "RAM", snap.RamPct, snap.RamHistory, settings.Style, lblFont, valFont, lblCol, pal.Ram, pal, animTick);
                                int zs = (i == 0 ? 0 : mx - Px(6));
                                _piggyMenuZones.Add(new ZoneRect { Bounds = new Rectangle(zs, 0, (mx + mw + Px(6)) - zs, H), Kind = "piggy" });
                            }
                            else if (id == "gpu")
                            {
                                DrawMetricColumn(g, mx, H, mw, "GPU", snap.GpuPct, snap.GpuHistory, settings.Style, lblFont, valFont, lblCol, pal.Gpu, pal, animTick);
                                int zs = (i == 0 ? 0 : mx - Px(6));
                                _piggyMenuZones.Add(new ZoneRect { Bounds = new Rectangle(zs, 0, (mx + mw + Px(6)) - zs, H), Kind = "piggy" });
                            }
                            else if (id == "temp")
                            {
                                DrawTempColumn(g, mx, H, mw, snap.CpuTempC, snap.GpuTempC, lblFont, badgeFont, lblCol, pal);
                                int zs = (i == 0 ? 0 : mx - Px(6));
                                _piggyMenuZones.Add(new ZoneRect { Bounds = new Rectangle(zs, 0, (mx + mw + Px(6)) - zs, H), Kind = "piggy" });
                            }
                            else if (id == "net")
                            {
                                DrawTextColumn(g, mx, H, mw, "NET", TelemetryService.FormatSpeed(snap.NetDownBps + snap.NetUpBps), lblFont, valFont, lblCol, pal.Net);
                                int zs = (i == 0 ? 0 : mx - Px(6));
                                _piggyMenuZones.Add(new ZoneRect { Bounds = new Rectangle(zs, 0, (mx + mw + Px(6)) - zs, H), Kind = "piggy" });
                            }
                            else if (id == "ping")
                            {
                                string pText = snap.PingMs >= 0 ? (snap.PingMs.ToString() + "ms") : "--";
                                Color pCol = snap.PingMs < 0 ? Color.FromArgb(150, 155, 168)
                                    : (snap.PingMs <= 50 ? pal.Vpn
                                    : (snap.PingMs <= 110 ? pal.Warn : pal.Hot));
                                DrawTextColumn(g, mx, H, mw, "PING", pText, lblFont, valFont, lblCol, pCol);
                                int zs = (i == 0 ? 0 : mx - Px(6));
                                _piggyMenuZones.Add(new ZoneRect { Bounds = new Rectangle(zs, 0, (mx + mw + Px(6)) - zs, H), Kind = "piggy" });
                            }
                            else if (id == "vpn")
                            {
                                DrawVpnBadge(g, mx, H, mw, snap.VpnUp, snap.VpnCountry, badgeFont, lblFont, pal);
                                int zs = (i == 0 ? 0 : mx - Px(6));
                                _piggyMenuZones.Add(new ZoneRect { Bounds = new Rectangle(zs, 0, (mx + mw + Px(6)) - zs, H), Kind = "piggy" });
                            }
                            else if (id == "devices" && devWidths != null)
                            {
                                int dx = mx;
                                for (int d = 0; d < snap.Devices.Count; d++)
                                {
                                    if (d > 0) dx += devGap;
                                    int dw = devWidths[d];
                                    Rectangle devHit = new Rectangle(dx, 0, dw, H);
                                    DrawZoneHover(g, new Rectangle(dx - Px(3), Px(4), dw + Px(6), H - Px(8)), devHit);
                                    DrawDeviceItem(g, dx, H, dw, snap.Devices[d], devIconFont, boltFont, devValFont);
                                    _standardRightZones.Add(new ZoneRect
                                    {
                                        Bounds = new Rectangle(dx - Px(4), 0, dw + Px(8), H),
                                        Kind = "dev:" + (snap.Devices[d].Kind ?? "")
                                    });
                                    dx += dw;
                                }
                            }
                            else if (id == "battery")
                            {
                                Rectangle batHit = new Rectangle(mx, 0, mw, H);
                                DrawZoneHover(g, new Rectangle(mx - Px(3), Px(4), mw + Px(6), H - Px(8)), batHit);
                                DrawLaptopBatteryItem(g, mx, H, mw, snap.BatteryPct, snap.BatteryCharging, devIconFont, boltFont, devValFont);
                                _standardRightZones.Add(new ZoneRect { Bounds = new Rectangle(mx - Px(4), 0, mw + Px(8), H), Kind = "battery" });
                            }
                            else if (id == "volume")
                            {
                                _volZone = new Rectangle(mx, 0, mw, H);
                                DrawZoneHover(g, new Rectangle(mx - Px(3), Px(4), mw + Px(6), H - Px(8)), _volZone);
                                DrawVolumeItem(g, mx, H, mw, snap.VolumePct, snap.VolumeMuted, devIconFont, devValFont, pal);
                                _standardRightZones.Add(new ZoneRect { Bounds = new Rectangle(mx - Px(4), 0, mw + Px(8), H), Kind = "volume" });
                            }
                            else if (id == "tray")
                            {
                                int tx = mx;
                                // 1. Hidden tray overflow chevron (^)
                                _trayZone = new Rectangle(tx - Px(3), 0, chevW + Px(6), H);
                                _standardRightZones.Add(new ZoneRect { Bounds = new Rectangle(tx - Px(3), 0, chevW + Px(6), H), Kind = "tray" });
                                bool chevHov = (_hover && _trayZone.Contains(_hoverX, _hoverY));
                                int bh = Px(22);
                                int by = (H - bh) / 2;
                                Rectangle chevRc = new Rectangle(tx, by, chevW, bh);
                                Color chevBg = _lightTheme
                                    ? Color.FromArgb(chevHov ? 36 : 18, 0, 0, 0)
                                    : Color.FromArgb(chevHov ? 46 : 22, 255, 255, 255);
                                Color chevBd = _lightTheme
                                    ? Color.FromArgb(chevHov ? 64 : 36, 0, 0, 0)
                                    : Color.FromArgb(chevHov ? 88 : 42, 255, 255, 255);
                                FillRoundRect(g, chevRc, Px(6), chevBg);
                                DrawRoundRect(g, chevRc, Px(6), chevBd, 1f);
                                DrawCenteredText(g, "\uE70E", chevFont, fg, new RectangleF(tx, by, chevW, bh));
                                tx += chevW + sysGap;

                                // 2. Network icon
                                _netZone = new Rectangle(tx, 0, netIconW, H);
                                _standardRightZones.Add(new ZoneRect { Bounds = new Rectangle(tx - Px(2), 0, netIconW + Px(4), H), Kind = "network" });
                                DrawZoneHover(g, new Rectangle(tx - Px(2), Px(4), netIconW + Px(4), H - Px(8)), _netZone);
                                string netGlyph = !snap.NetConnected ? "\uF384" : (snap.NetIsWifi ? "\uE701" : "\uE839");
                                Color netAccent = snap.NetConnected
                                    ? (_lightTheme ? Color.FromArgb(245, 22, 152, 74) : Color.FromArgb(245, 62, 218, 138))
                                    : (_lightTheme ? Color.FromArgb(245, 196, 30, 40) : Color.FromArgb(245, 255, 96, 102));
                                DrawCenteredText(g, netGlyph, sysIconFont, snap.NetConnected ? fg : netAccent, new RectangleF(tx, Px(7), netIconW, Px(24)));
                                int netBarH = Math.Max(3, Px(3));
                                int netBarY = H - Px(11);
                                FillRoundRect(g, new Rectangle(tx + Px(3), netBarY, netIconW - Px(6), netBarH), 1, netAccent);
                                tx += netIconW + sysGap;

                                // 3. Keyboard input language (clean text, hover-only highlight)
                                _langZone = new Rectangle(tx, 0, langW, H);
                                _standardRightZones.Add(new ZoneRect { Bounds = new Rectangle(tx - Px(2), 0, langW + Px(4), H), Kind = "language" });
                                DrawZoneHover(g, new Rectangle(tx - Px(2), Px(4), langW + Px(4), H - Px(8)), _langZone);
                                string langText = SystemAudioPower.ReadInputLanguage();
                                DrawCenteredText(g, langText, langFont, fg, new RectangleF(tx, Px(6), langW, H - Px(12)));
                                tx += langW + sysGap;

                                // 4. Clean Clock & Date with ISO week number (no box, hover-only highlight)
                                _clockZone = new Rectangle(tx, 0, clockW, H);
                                _standardRightZones.Add(new ZoneRect { Bounds = new Rectangle(tx - Px(2), 0, clockW + Px(4), H), Kind = "clock" });
                                DrawZoneHover(g, new Rectangle(tx - Px(2), Px(4), clockW + Px(4), H - Px(8)), _clockZone);

                                DateTime now = DateTime.Now;
                                string dow = (lp != null && lp.DaysOfWeek != null && lp.DaysOfWeek.Length == 7)
                                    ? lp.DaysOfWeek[(int)now.DayOfWeek]
                                    : GetShortEnDayOfWeek(now.DayOfWeek);
                                int isoWeek = GetIsoWeekNumber(now);
                                DrawCenteredText(g, now.ToString("HH:mm"), timeFont, fg, new RectangleF(tx, Px(5), clockW, Px(20)));
                                DrawCenteredText(g, dow + " " + now.ToString("dd.MM") + " W" + isoWeek.ToString(), dateFont, subFg, new RectangleF(tx, Px(24), clockW, Px(15)));
                            }
                        }

                        // Foreground snow rim & sparkles over tree/pet
                        if (settings.NewYearMode)
                        {
                            for (int i = 0; i < visMods.Count; i++)
                            {
                                if (visMods[i] != "tree" && visMods[i] != "pet") continue;
                                int spanStart = modX[i];
                                int spanEnd = modX[i] + visWidths[i];
                                if (i + 1 < visMods.Count && (visMods[i + 1] == "tree" || visMods[i + 1] == "pet"))
                                {
                                    spanEnd = modX[i + 1] + visWidths[i + 1];
                                    i++;
                                }
                                DrawTaskbarSnowGround(g, spanStart - Px(4), (spanEnd - spanStart) + Px(8), H, animTick, true);
                                DrawTaskbarSnow(g, spanStart, Math.Max(Px(24), spanEnd - spanStart), H, animTick, true);
                            }
                        }

                        if (floating && (_hover || _dragKind != DragKind.None))
                        {
                            DragKind hovEdge = (_dragKind != DragKind.None && _dragKind != DragKind.PendingMove) ? _dragKind : HitTestEdge(_hoverX, _hoverY);
                            int gh = Math.Max(Dpx(12), H / 3);
                            int gy = (H - gh) / 2;
                            Color gripNormal = _lightTheme ? Color.FromArgb(72, 30, 41, 59) : Color.FromArgb(85, 226, 232, 240);
                            Color gripHot = pal.StudioAccent;
                            FillRoundRect(g, new Rectangle(Dpx(3), gy, Dpx(2), gh), 1, (hovEdge == DragKind.ResizeStart) ? gripHot : gripNormal);
                            FillRoundRect(g, new Rectangle(_width - Dpx(5), gy, Dpx(2), gh), 1, (hovEdge == DragKind.ResizeEnd) ? gripHot : gripNormal);
                        }
                    }
                }

                BlitLayeredBitmap(bmp);
            }

            Reposition(settings.TaskbarOffset);
        }

        private void RenderVerticalSidebar(AppSettings settings, TelemetrySnapshot snap, int animTick, bool isPetted, int petPhase)
        {
            _lastFullTrayMode = false;
            Rectangle wa = GetWorkingArea();
            int W = Px(68);
            int padX = Px(4);
            int padY = Px(8);
            int innerW = W - padX * 2;
            int vGap = Px(Math.Max(4, Math.Min(14, settings.ModuleGap - 5)));
            int divGap = Px(10);
            int devItemH = Px(32);
            int devItemGap = Px(4);

            bool hasDevices = settings.ShowDevices && snap.Devices != null && snap.Devices.Count > 0;
            bool hasBat = settings.ShowBattery && snap.HasBattery && snap.BatteryPct >= 0;
            bool hasVol = settings.ShowVolume && snap.HasAudio && snap.VolumePct >= 0;

            int pigLogicalH = PixelPigs.GetLogicalHeight();
            int treeScale = Math.Max(2, Math.Min(3, innerW / Math.Max(1, PixelPigs.GetTreeLogicalWidth())));
            int pigScale = Math.Max(2, Math.Min(3, innerW / Math.Max(1, PixelPigs.GetLogicalWidth(settings.Pig))));

            string[] orderedIds = settings.GetOrderedModules();
            List<string> visMods = new List<string>();
            List<int> visHeights = new List<int>();

            for (int i = 0; i < orderedIds.Length; i++)
            {
                string id = orderedIds[i];
                int mh = 0;
                if (id == "tree" && settings.NewYearMode) mh = pigLogicalH * treeScale + Px(4);
                else if (id == "pet" && settings.ShowPig) mh = pigLogicalH * pigScale + Px(4);
                else if (id == "cpu" && settings.ShowCpu) mh = Px(42);
                else if (id == "ram" && settings.ShowRam) mh = Px(42);
                else if (id == "gpu" && settings.ShowGpu) mh = Px(42);
                else if (id == "temp" && settings.ShowTemps && (snap.CpuTempC > 0f || snap.GpuTempC > 0f)) mh = Px(40);
                else if (id == "net" && settings.ShowNet) mh = Px(40);
                else if (id == "ping" && settings.ShowPing) mh = Px(40);
                else if (id == "vpn" && settings.ShowVpn) mh = snap.VpnUp ? Px(40) : Px(28);
                else if (id == "devices" && hasDevices) mh = snap.Devices.Count * devItemH + Math.Max(0, snap.Devices.Count - 1) * devItemGap;
                else if (id == "battery" && hasBat) mh = devItemH;
                else if (id == "volume" && hasVol) mh = devItemH;

                if (mh > 0)
                {
                    visMods.Add(id);
                    visHeights.Add(mh);
                }
            }

            int totalH = padY * 2;
            for (int i = 0; i < visMods.Count; i++)
            {
                if (i > 0) totalH += ShouldDrawDivider(visMods[i - 1], visMods[i]) ? divGap : vGap;
                totalH += visHeights[i];
            }
            if (visMods.Count == 0) totalH = Px(52);

            int maxAllowedH = Math.Max(Dpx(200), wa.Height - Dpx(8));
            if (totalH > maxAllowedH && visMods.Count > 1)
            {
                vGap = Px(2);
                divGap = Px(6);
                totalH = padY * 2;
                for (int i = 0; i < visMods.Count; i++)
                {
                    if (i > 0) totalH += ShouldDrawDivider(visMods[i - 1], visMods[i]) ? divGap : vGap;
                    totalH += visHeights[i];
                }
            }

            int naturalH = Math.Min(totalH, maxAllowedH);
            _curNaturalLenPx = naturalH;
            _curMaxLenPx = maxAllowedH;
            int targetH = naturalH;
            if (settings.FloatStretch > 0)
            {
                targetH = Math.Min(maxAllowedH, naturalH + Dpx(settings.FloatStretch));
            }
            int extraStretchH = Math.Max(0, targetH - naturalH);

            _width = W;
            _height = targetH;

            using (Bitmap bmp = new Bitmap(_width, _height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.FromArgb(0, 0, 0, 0));
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                    ThemePalette pal = Themes.Get(settings.Theme);
                    Rectangle pillRect = new Rectangle(Px(1), Px(1), _width - Px(2), _height - Px(2));
                    int radius = Px(10);
                    Color bg = _lightTheme
                        ? Color.FromArgb(_hover ? 248 : 238, 245, 247, 252)
                        : Color.FromArgb(_hover ? 246 : 236, pal.StudioBgTop.R, pal.StudioBgTop.G, pal.StudioBgTop.B);
                    Color border = _lightTheme
                        ? Color.FromArgb(_hover ? 58 : 34, 15, 23, 42)
                        : Color.FromArgb(_hover ? 120 : 72, pal.StudioAccent.R, pal.StudioAccent.G, pal.StudioAccent.B);
                    FillRoundRect(g, pillRect, radius, bg);
                    DrawRoundRect(g, pillRect, radius, border, 1f);

                    if (settings.NewYearMode)
                    {
                        DrawTaskbarSnow(g, Px(2), _width - Px(4), _height, animTick, false);
                    }

                    _pigZone = Rectangle.Empty;
                    _treeZone = Rectangle.Empty;
                    _volZone = Rectangle.Empty;
                    _trayZone = Rectangle.Empty;
                    _netZone = Rectangle.Empty;
                    _langZone = Rectangle.Empty;
                    _clockZone = Rectangle.Empty;
                    _standardRightZones.Clear();
                    _piggyMenuZones.Clear();

                    PigMood mood = PixelPigs.ComputeMood(snap.CpuPct, snap.GpuPct, isPetted);
                    PixelPigs.PlotRectFn plot = delegate(int px, int py, int pw, int ph, RgbColor c, int a)
                    {
                        using (SolidBrush br = new SolidBrush(Color.FromArgb(a, c.R, c.G, c.B)))
                        {
                            g.FillRectangle(br, px, py, pw, ph);
                        }
                    };

                    using (Font lblFont = new Font("Segoe UI", Fpt(7.8f), FontStyle.Bold, GraphicsUnit.Point))
                    using (Font valFont = new Font("Segoe UI Semibold", Fpt(9.6f), FontStyle.Bold, GraphicsUnit.Point))
                    using (Font badgeFont = new Font("Segoe UI", Fpt(8.0f), FontStyle.Bold, GraphicsUnit.Point))
                    using (Font devIconFont = MakeIconFont(Px(14)))
                    using (Font boltFont = MakeIconFont(Px(10)))
                    using (Font devValFont = new Font("Segoe UI Semibold", Fpt(8.6f), FontStyle.Bold, GraphicsUnit.Point))
                    {
                        Color lblCol = _lightTheme ? Color.FromArgb(190, 62, 70, 86) : Color.FromArgb(185, 168, 178, 198);
                        Color divCol = _lightTheme ? Color.FromArgb(38, 0, 0, 0) : Color.FromArgb(42, 255, 255, 255);

                        int[] modY = new int[visMods.Count];
                        int scanY = padY + ((visMods.Count == 1 && extraStretchH > 0) ? (extraStretchH / 2) : 0);
                        for (int i = 0; i < visMods.Count; i++)
                        {
                            if (i > 0) scanY += ShouldDrawDivider(visMods[i - 1], visMods[i]) ? divGap : vGap;
                            int spreadShift = (extraStretchH > 0 && visMods.Count > 1)
                                ? (int)Math.Round((double)extraStretchH * i / (visMods.Count - 1))
                                : 0;
                            modY[i] = scanY + spreadShift;
                            scanY += visHeights[i];
                        }

                        for (int i = 0; i < visMods.Count; i++)
                        {
                            string id = visMods[i];
                            int mh = visHeights[i];
                            int curY = modY[i];

                            if (i > 0 && ShouldDrawDivider(visMods[i - 1], id))
                            {
                                int prevBot = modY[i - 1] + visHeights[i - 1];
                                int divY = prevBot + (curY - prevBot) / 2;
                                using (Pen dp = new Pen(divCol, 1f))
                                {
                                    g.DrawLine(dp, padX + Px(4), divY, _width - padX - Px(4), divY);
                                }
                            }

                            if (curY + mh > _height - Px(2)) break;

                            if (id == "tree")
                            {
                                int tw = PixelPigs.GetTreeLogicalWidth() * treeScale;
                                int tx = padX + (innerW - tw) / 2;
                                int ty = curY + Px(2);
                                g.SmoothingMode = SmoothingMode.None;
                                PixelPigs.DrawChristmasTree(plot, tx, ty, treeScale, animTick);
                                g.SmoothingMode = SmoothingMode.AntiAlias;
                                _treeZone = new Rectangle(0, curY - Px(2), _width, mh + Px(4));
                                _piggyMenuZones.Add(new ZoneRect { Bounds = _treeZone, Kind = "piggy" });
                            }
                            else if (id == "pet")
                            {
                                int pw = PixelPigs.GetLogicalWidth(settings.Pig) * pigScale;
                                int px = padX + (innerW - pw) / 2;
                                int py = curY + Px(2);
                                g.SmoothingMode = SmoothingMode.None;
                                PixelPigs.DrawPig(plot, px, py, pigScale, settings.Pig, mood, animTick, isPetted, petPhase, settings.NewYearMode);
                                g.SmoothingMode = SmoothingMode.AntiAlias;
                                _pigZone = new Rectangle(0, curY - Px(2), _width, mh + Px(4));
                                _piggyMenuZones.Add(new ZoneRect { Bounds = _pigZone, Kind = "piggy" });
                            }
                            else if (id == "cpu" || id == "ram" || id == "gpu")
                            {
                                int mw = (settings.Style == BarStyle.Speedo) ? Math.Min(innerW, Px(52)) : Math.Min(innerW, Px(48));
                                int mx = padX + (innerW - mw) / 2;
                                g.TranslateTransform(0, curY);
                                if (id == "cpu") DrawMetricColumn(g, mx, mh, mw, "CPU", snap.CpuPct, snap.CpuHistory, settings.Style, lblFont, valFont, lblCol, pal.Cpu, pal, animTick);
                                else if (id == "ram") DrawMetricColumn(g, mx, mh, mw, "RAM", snap.RamPct, snap.RamHistory, settings.Style, lblFont, valFont, lblCol, pal.Ram, pal, animTick);
                                else DrawMetricColumn(g, mx, mh, mw, "GPU", snap.GpuPct, snap.GpuHistory, settings.Style, lblFont, valFont, lblCol, pal.Gpu, pal, animTick);
                                g.ResetTransform();
                                _piggyMenuZones.Add(new ZoneRect { Bounds = new Rectangle(0, curY, _width, mh), Kind = "piggy" });
                            }
                            else if (id == "temp")
                            {
                                int mw = Math.Min(innerW, Px(42));
                                int mx = padX + (innerW - mw) / 2;
                                g.TranslateTransform(0, curY);
                                DrawTempColumn(g, mx, mh, mw, snap.CpuTempC, snap.GpuTempC, lblFont, badgeFont, lblCol, pal);
                                g.ResetTransform();
                                _piggyMenuZones.Add(new ZoneRect { Bounds = new Rectangle(0, curY, _width, mh), Kind = "piggy" });
                            }
                            else if (id == "net")
                            {
                                g.TranslateTransform(0, curY);
                                DrawTextColumn(g, padX, mh, innerW, "NET", TelemetryService.FormatSpeed(snap.NetDownBps + snap.NetUpBps), lblFont, valFont, lblCol, pal.Net);
                                g.ResetTransform();
                                _piggyMenuZones.Add(new ZoneRect { Bounds = new Rectangle(0, curY, _width, mh), Kind = "piggy" });
                            }
                            else if (id == "ping")
                            {
                                string pText = snap.PingMs >= 0 ? (snap.PingMs.ToString() + "ms") : "--";
                                Color pCol = snap.PingMs < 0 ? Color.FromArgb(150, 155, 168)
                                    : (snap.PingMs <= 50 ? pal.Vpn
                                    : (snap.PingMs <= 110 ? pal.Warn : pal.Hot));
                                g.TranslateTransform(0, curY);
                                DrawTextColumn(g, padX, mh, innerW, "PING", pText, lblFont, valFont, lblCol, pCol);
                                g.ResetTransform();
                                _piggyMenuZones.Add(new ZoneRect { Bounds = new Rectangle(0, curY, _width, mh), Kind = "piggy" });
                            }
                            else if (id == "vpn")
                            {
                                int mw = Math.Min(innerW, Px(46));
                                int mx = padX + (innerW - mw) / 2;
                                g.TranslateTransform(0, curY);
                                DrawVpnBadge(g, mx, mh, mw, snap.VpnUp, snap.VpnCountry, badgeFont, lblFont, pal);
                                g.ResetTransform();
                                _piggyMenuZones.Add(new ZoneRect { Bounds = new Rectangle(0, curY, _width, mh), Kind = "piggy" });
                            }
                            else if (id == "devices" && hasDevices)
                            {
                                int dy = curY;
                                for (int d = 0; d < snap.Devices.Count; d++)
                                {
                                    if (d > 0) dy += devItemGap;
                                    int dw = Math.Min(innerW, MeasureDeviceWidth(snap.Devices[d]));
                                    int dx = padX + (innerW - dw) / 2;
                                    Rectangle itemHit = new Rectangle(Px(2), dy, _width - Px(4), devItemH);
                                    DrawZoneHover(g, new Rectangle(Px(3), dy + Px(1), _width - Px(6), devItemH - Px(2)), itemHit);
                                    g.TranslateTransform(0, dy);
                                    DrawDeviceItem(g, dx, devItemH, dw, snap.Devices[d], devIconFont, boltFont, devValFont);
                                    g.ResetTransform();
                                    _standardRightZones.Add(new ZoneRect
                                    {
                                        Bounds = itemHit,
                                        Kind = "dev:" + (snap.Devices[d].Kind ?? "")
                                    });
                                    dy += devItemH;
                                }
                            }
                            else if (id == "battery" && hasBat)
                            {
                                int bw = Math.Min(innerW, MeasureStatusWidth(snap.BatteryPct.ToString() + "%", snap.BatteryCharging));
                                int bx = padX + (innerW - bw) / 2;
                                Rectangle batHit = new Rectangle(Px(2), curY, _width - Px(4), mh);
                                DrawZoneHover(g, new Rectangle(Px(3), curY + Px(1), _width - Px(6), mh - Px(2)), batHit);
                                g.TranslateTransform(0, curY);
                                DrawLaptopBatteryItem(g, bx, mh, bw, snap.BatteryPct, snap.BatteryCharging, devIconFont, boltFont, devValFont);
                                g.ResetTransform();
                                _standardRightZones.Add(new ZoneRect { Bounds = batHit, Kind = "battery" });
                            }
                            else if (id == "volume" && hasVol)
                            {
                                int vw = Math.Min(innerW, MeasureStatusWidth(snap.VolumeMuted ? "MUTE" : (snap.VolumePct.ToString() + "%"), false));
                                int vx = padX + (innerW - vw) / 2;
                                _volZone = new Rectangle(Px(2), curY, _width - Px(4), mh);
                                DrawZoneHover(g, new Rectangle(Px(3), curY + Px(1), _width - Px(6), mh - Px(2)), _volZone);
                                g.TranslateTransform(0, curY);
                                DrawVolumeItem(g, vx, mh, vw, snap.VolumePct, snap.VolumeMuted, devIconFont, devValFont, pal);
                                g.ResetTransform();
                                _standardRightZones.Add(new ZoneRect { Bounds = _volZone, Kind = "volume" });
                            }
                        }

                        if (_hover || _dragKind != DragKind.None)
                        {
                            DragKind hovEdge = (_dragKind != DragKind.None && _dragKind != DragKind.PendingMove) ? _dragKind : HitTestEdge(_hoverX, _hoverY);
                            int gw = Math.Max(Dpx(14), _width / 3);
                            int gx = (_width - gw) / 2;
                            Color gripNormal = _lightTheme ? Color.FromArgb(72, 30, 41, 59) : Color.FromArgb(85, 226, 232, 240);
                            Color gripHot = pal.StudioAccent;
                            FillRoundRect(g, new Rectangle(gx, Dpx(3), gw, Dpx(2)), 1, (hovEdge == DragKind.ResizeStart) ? gripHot : gripNormal);
                            FillRoundRect(g, new Rectangle(gx, _height - Dpx(5), gw, Dpx(2)), 1, (hovEdge == DragKind.ResizeEnd) ? gripHot : gripNormal);
                        }
                    }
                }

                BlitLayeredBitmap(bmp);
            }

            Reposition(settings.TaskbarOffset);
        }

        private static int GetIsoWeekNumber(DateTime dt)
        {
            DayOfWeek day = System.Globalization.CultureInfo.InvariantCulture.Calendar.GetDayOfWeek(dt);
            if (day >= DayOfWeek.Monday && day <= DayOfWeek.Wednesday)
            {
                dt = dt.AddDays(3);
            }
            return System.Globalization.CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(
                dt, System.Globalization.CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
        }

        private void DrawTempColumn(Graphics g, int x, int H, int w, float cpuC, float gpuC, Font lblFont, Font valFont, Color lblCol, ThemePalette pal)
        {
            int topY = Px(6);
            int rowH = Px(18);
            int labelW = Px(11);

            // Row 1: CPU Temp
            Color cCol = cpuC >= 80f ? pal.Hot : (cpuC >= 64f ? pal.Warn : pal.Cpu);
            string cTxt = cpuC > 0f ? string.Format("{0:0}°", Math.Round(cpuC)) : "--";
            DrawLeftText(g, "C", lblFont, lblCol, new RectangleF(x, topY, labelW, rowH));
            DrawLeftText(g, cTxt, valFont, cCol, new RectangleF(x + labelW + Px(1), topY, w - labelW - Px(1), rowH));

            // Row 2: GPU Temp
            int botY = topY + rowH - Px(1);
            Color gCol = gpuC >= 76f ? pal.Hot : (gpuC >= 60f ? pal.Warn : pal.Gpu);
            string gTxt = gpuC > 0f ? string.Format("{0:0}°", Math.Round(gpuC)) : "--";
            DrawLeftText(g, "G", lblFont, lblCol, new RectangleF(x, botY, labelW, rowH));
            DrawLeftText(g, gTxt, valFont, gCol, new RectangleF(x + labelW + Px(1), botY, w - labelW - Px(1), rowH));
        }

        private static void DrawLeftText(Graphics g, string text, Font f, Color c, RectangleF rc)
        {
            using (StringFormat sf = new StringFormat())
            using (SolidBrush br = new SolidBrush(c))
            {
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(text, f, br, rc, sf);
            }
        }

        private static int GetModuleGroup(string id)
        {
            if (id == "tree" || id == "pet") return 0;
            if (id == "devices" || id == "battery" || id == "volume") return 2;
            if (id == "tray") return 3;
            return 1;
        }

        private static bool ShouldDrawDivider(string prev, string cur)
        {
            int g1 = GetModuleGroup(prev);
            int g2 = GetModuleGroup(cur);
            if (g1 == g2) return false;
            if ((g1 == 0 && g2 == 1) || (g1 == 1 && g2 == 0)) return false;
            return true;
        }

        private static int GetBetweenGap(string prev, string cur, int gap, int treeGap, int devDivW, int sysDivW)
        {
            if ((prev == "tree" && cur == "pet") || (prev == "pet" && cur == "tree")) return treeGap;
            if (ShouldDrawDivider(prev, cur))
            {
                return (prev == "tray" || cur == "tray") ? sysDivW : devDivW;
            }
            return gap;
        }

        private void DrawTaskbarSnowGround(Graphics g, int x, int w, int H, int animTick, bool foregroundTufts)
        {
            if (w < 16 || H < 16) return;
            SmoothingMode prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            try
            {
                int unit = Math.Max(2, Px(2));
                int baseY = H - Px(7);
                int bottomH = H - baseY;

                if (!foregroundTufts)
                {
                    Color snowTop = _lightTheme ? Color.FromArgb(245, 248, 252, 255) : Color.FromArgb(238, 238, 248, 255);
                    Color snowMid = _lightTheme ? Color.FromArgb(230, 210, 232, 252) : Color.FromArgb(220, 188, 218, 248);
                    Color snowBot = _lightTheme ? Color.FromArgb(215, 168, 204, 238) : Color.FromArgb(195, 138, 178, 224);

                    // Soft stepped snowdrift silhouette under tree and pet
                    using (SolidBrush brTop = new SolidBrush(snowTop))
                    using (SolidBrush brMid = new SolidBrush(snowMid))
                    using (SolidBrush brBot = new SolidBrush(snowBot))
                    {
                        g.FillRectangle(brMid, x + unit, baseY, w - unit * 2, Math.Max(2, bottomH - unit));
                        g.FillRectangle(brBot, x, baseY + Math.Max(2, bottomH - unit * 2), w, unit * 2);

                        // Gentle snowdrift hills across the strip
                        for (int sx = x + unit; sx < x + w - unit * 2; sx += unit)
                        {
                            int rel = (sx - x) / unit;
                            int hill = ((rel % 9 == 2 || rel % 9 == 3 || rel % 9 == 4) || (rel % 13 == 7 || rel % 13 == 8)) ? unit : 0;
                            g.FillRectangle(brTop, sx, baseY - hill, unit, unit + hill);
                        }

                        // Rounded snow ends
                        g.FillRectangle(brTop, x + unit * 2, baseY - unit, Math.Max(unit, w / 4), unit);
                        g.FillRectangle(brTop, x + w - unit * 4 - Math.Max(unit, w / 5), baseY - unit, Math.Max(unit, w / 5), unit);
                    }
                }
                else
                {
                    // Foreground snow rim hugging the hooves/paws + sparkling frost glints
                    Color rimCol = Color.FromArgb(235, 244, 250, 255);
                    Color glintCol = Color.FromArgb(255, 255, 255, 255);
                    using (SolidBrush rim = new SolidBrush(rimCol))
                    using (SolidBrush glint = new SolidBrush(glintCol))
                    {
                        int rimY = H - unit * 2;
                        g.FillRectangle(rim, x + unit * 2, rimY, Math.Max(unit, w - unit * 4), unit);
                        // Animated scrolling snow tufts / glints
                        int shift = (animTick * unit) % Math.Max(unit * 4, w - unit * 4);
                        for (int k = 0; k < 4; k++)
                        {
                            int gx = x + unit * 2 + ((shift + k * (w / 4)) % Math.Max(unit, w - unit * 4));
                            g.FillRectangle(glint, gx, rimY - (((animTick / 2 + k) % 2 == 0) ? unit : 0), unit, unit);
                        }
                    }
                }
            }
            finally
            {
                g.SmoothingMode = prev;
            }
        }

        private void DrawTaskbarSnow(Graphics g, int startX, int spanW, int H, int animTick, bool foregroundAccent)
        {
            if (spanW < 8 || H < 8) return;
            SmoothingMode prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            try
            {
                int count = foregroundAccent ? 7 : Math.Max(14, Math.Min(34, spanW / Px(24)));
                int flakeUnit = Math.Max(1, Px(1));
                for (int i = 0; i < count; i++)
                {
                    int seed = (i + (foregroundAccent ? 41 : 7)) * 73;
                    int speed = 1 + (i % 3);
                    int baseX = (seed * 19 + i * 37) % spanW;
                    int sway = ((animTick / 2 + i * 3) % 8);
                    int dx = (sway < 4) ? sway : (8 - sway);
                    int fx = startX + ((baseX + dx - 2 + spanW) % spanW);
                    int fy = ((seed + animTick * speed * 2) % Math.Max(1, H - 2)) + 1;
                    int sz = (foregroundAccent || (i % 4 == 0)) ? (flakeUnit * 2) : flakeUnit;
                    int alpha = foregroundAccent ? (145 + (i % 3) * 32) : (68 + (i % 4) * 26);

                    Color col = _lightTheme
                        ? Color.FromArgb(alpha, 102, 168, 240)
                        : Color.FromArgb(alpha, 232, 246, 255);
                    using (SolidBrush br = new SolidBrush(col))
                    {
                        g.FillRectangle(br, fx, fy, sz, sz);
                    }
                }
            }
            finally
            {
                g.SmoothingMode = prev;
            }
        }

        private Color DynamicAccent(float pct, Color baseAccent, ThemePalette pal)
        {
            if (pct >= 88f) return pal.Hot;
            if (pct >= 68f) return pal.Warn;
            return baseAccent;
        }

        private void DrawMetricColumn(
            Graphics g, int x, int H, int w, string label, float pct, float[] hist,
            BarStyle style, Font lblFont, Font valFont, Color lblCol, Color baseAccent, ThemePalette pal, int animTick)
        {
            Color col = DynamicAccent(pct, baseAccent, pal);
            int topY = Px(5);
            int vizY = Px(22);
            int vizH = Px(19);
            float clamped = Math.Max(0f, Math.Min(100f, pct));
            Color track = _lightTheme ? Color.FromArgb(36, 0, 0, 0) : Color.FromArgb(46, 255, 255, 255);

            if (style == BarStyle.Speedo)
            {
                // Real analog cartoon tachometer/speedometer dial with ticks, redline & needle!
                using (Font microLbl = new Font("Segoe UI", Fpt(6.6f), FontStyle.Bold, GraphicsUnit.Point))
                using (Font microVal = new Font("Segoe UI", Fpt(7.0f), FontStyle.Bold, GraphicsUnit.Point))
                {
                    DrawCenteredText(g, label, microLbl, lblCol, new RectangleF(x, Px(1), w, Px(11)));
                    int d = Math.Min(w - Px(10), H - Px(14));
                    if (d < Px(24)) d = Px(24);
                    int dx = x + (w - d) / 2;
                    int dy = Px(12);
                    float cx = dx + d / 2f;
                    float cy = dy + d / 2f;
                    float r = d / 2f;

                    // Dial face & crisp bezel
                    Color dialBg = _lightTheme ? Color.FromArgb(235, 248, 250, 255) : Color.FromArgb(230, 18, 22, 32);
                    Color bezel = _lightTheme ? Color.FromArgb(145, 58, 66, 84) : Color.FromArgb(130, 178, 192, 220);
                    using (SolidBrush bgBr = new SolidBrush(dialBg))
                    using (Pen bzPen = new Pen(bezel, 1.3f))
                    {
                        g.FillEllipse(bgBr, dx, dy, d, d);
                        g.DrawEllipse(bzPen, dx, dy, d, d);
                    }

                    RectangleF arcRc = new RectangleF(dx + 2.5f, dy + 2.5f, d - 5f, d - 5f);
                    // Background track (150 deg .. +240 deg)
                    using (Pen trk = new Pen(track, 2.4f))
                    {
                        trk.StartCap = LineCap.Round;
                        trk.EndCap = LineCap.Round;
                        g.DrawArc(trk, arcRc, 150f, 240f);
                    }
                    // Redline zone (last 22% of dial)
                    using (Pen redZone = new Pen(Color.FromArgb(185, pal.Hot.R, pal.Hot.G, pal.Hot.B), 2.4f))
                    {
                        redZone.StartCap = LineCap.Round;
                        redZone.EndCap = LineCap.Round;
                        g.DrawArc(redZone, arcRc, 338f, 52f);
                    }
                    // Active filled sweep
                    float sweep = Math.Max(4f, 240f * clamped / 100f);
                    using (Pen actPen = new Pen(col, 2.5f))
                    {
                        actPen.StartCap = LineCap.Round;
                        actPen.EndCap = LineCap.Round;
                        g.DrawArc(actPen, arcRc, 150f, sweep);
                    }

                    // 7 crisp radial ticks
                    for (int t = 0; t <= 6; t++)
                    {
                        double rad = (150.0 + t * 40.0) * Math.PI / 180.0;
                        float rOut = r - 2.8f;
                        float rIn = r - 5.8f;
                        Color tc = (t >= 5) ? pal.Hot : (_lightTheme ? Color.FromArgb(170, 50, 56, 70) : Color.FromArgb(175, 220, 232, 248));
                        using (Pen tp = new Pen(tc, 1.1f))
                        {
                            g.DrawLine(tp,
                                cx + (float)Math.Cos(rad) * rIn, cy + (float)Math.Sin(rad) * rIn,
                                cx + (float)Math.Cos(rad) * rOut, cy + (float)Math.Sin(rad) * rOut);
                        }
                    }

                    // Rotating cartoon red needle
                    double nRad = (150.0 + 240.0 * clamped / 100.0) * Math.PI / 180.0;
                    float tipX = cx + (float)Math.Cos(nRad) * (r - 4.2f);
                    float tipY = cy + (float)Math.Sin(nRad) * (r - 4.2f);
                    float tailX = cx - (float)Math.Cos(nRad) * 3.0f;
                    float tailY = cy - (float)Math.Sin(nRad) * 3.0f;
                    using (Pen np = new Pen(Color.FromArgb(255, 255, 68, 78), 2.0f))
                    {
                        np.StartCap = LineCap.Round;
                        np.EndCap = LineCap.Round;
                        g.DrawLine(np, tailX, tailY, tipX, tipY);
                    }
                    // Center pivot cap
                    using (SolidBrush hub = new SolidBrush(_lightTheme ? Color.FromArgb(255, 42, 46, 58) : Color.FromArgb(255, 246, 250, 255)))
                    {
                        g.FillEllipse(hub, cx - 2.3f, cy - 2.3f, 4.6f, 4.6f);
                    }

                    // Digital readout nestled in bottom opening
                    string val = string.Format("{0:0}", Math.Round(pct));
                    DrawCenteredText(g, val, microVal, col, new RectangleF(x, dy + d - Px(11), w, Px(12)));
                }
                return;
            }

            DrawCenteredText(g, label, lblFont, lblCol, new RectangleF(x, topY, w, Px(15)));

            if (style == BarStyle.Digits)
            {
                string val = string.Format("{0:0}", Math.Round(pct));
                DrawCenteredText(g, val, valFont, col, new RectangleF(x, Px(20), w, Px(20)));
            }
            else if (style == BarStyle.Bars)
            {
                int barH = Px(7);
                int by = vizY + Px(6);
                int bw = w - Px(4);
                int bx = x + Px(2);
                FillRoundRect(g, new Rectangle(bx, by, bw, barH), barH / 2, track);
                int fillW = (int)Math.Round(bw * clamped / 100f);
                if (fillW < Px(5) && pct > 0.5f) fillW = Px(5);
                if (fillW > 0)
                {
                    FillRoundRect(g, new Rectangle(bx, by, fillW, barH), barH / 2, col);
                }
            }
            else if (style == BarStyle.Led)
            {
                g.SmoothingMode = SmoothingMode.None;
                int cols = 6;
                int colW = Px(5);
                int colGap = Px(2);
                int totalLedW = cols * colW + (cols - 1) * colGap;
                int sx = x + (w - totalLedW) / 2;
                int segH = Px(3);
                int segGap = Px(1);
                int maxSegs = 4;

                for (int c = 0; c < cols; c++)
                {
                    int hIdx = hist.Length - cols + c;
                    float v = (hIdx >= 0 && hIdx < hist.Length) ? hist[hIdx] : pct;
                    int lit = (int)Math.Ceiling(Math.Max(0f, Math.Min(100f, v)) / 25f);
                    if (lit < 1 && v > 1f) lit = 1;
                    for (int s = 0; s < maxSegs; s++)
                    {
                        int sy = vizY + vizH - (s + 1) * (segH + segGap);
                        Color sc;
                        if (s < lit)
                        {
                            if (s >= 3) sc = pal.Hot;
                            else if (s == 2) sc = pal.Warn;
                            else sc = col;
                        }
                        else
                        {
                            sc = _lightTheme ? Color.FromArgb(26, 0, 0, 0) : Color.FromArgb(30, 255, 255, 255);
                        }
                        using (SolidBrush br = new SolidBrush(sc))
                        {
                            g.FillRectangle(br, sx + c * (colW + colGap), sy, colW, segH);
                        }
                    }
                }
                g.SmoothingMode = SmoothingMode.AntiAlias;
            }
            else if (style == BarStyle.Pixel)
            {
                g.SmoothingMode = SmoothingMode.None;
                int pips = 5;
                int pipW = Px(6);
                int pipH = Px(8);
                int pipGap = Px(2);
                int totalPipW = pips * pipW + (pips - 1) * pipGap;
                int sx = x + (w - totalPipW) / 2;
                int py = vizY + Px(5);
                int lit = (int)Math.Ceiling(clamped / 20f);
                if (lit < 1 && pct > 1f) lit = 1;

                for (int i = 0; i < pips; i++)
                {
                    Color pc = i < lit ? col : (_lightTheme ? Color.FromArgb(30, 0, 0, 0) : Color.FromArgb(34, 255, 255, 255));
                    using (SolidBrush br = new SolidBrush(pc))
                    {
                        g.FillRectangle(br, sx + i * (pipW + pipGap), py, pipW, pipH);
                    }
                    if (i < lit)
                    {
                        using (SolidBrush hi = new SolidBrush(Color.FromArgb(110, 255, 255, 255)))
                        {
                            g.FillRectangle(hi, sx + i * (pipW + pipGap), py, pipW, Px(1));
                        }
                    }
                }
                g.SmoothingMode = SmoothingMode.AntiAlias;
            }
            else if (style == BarStyle.Gauge)
            {
                int d = Px(30);
                int ax = x + (w - d) / 2;
                int ay = vizY + Px(1);
                Rectangle arcRc = new Rectangle(ax, ay, d, d);
                float stroke = Math.Max(2.6f, Px(3));
                using (Pen tp = new Pen(track, stroke))
                {
                    tp.StartCap = LineCap.Round;
                    tp.EndCap = LineCap.Round;
                    g.DrawArc(tp, arcRc, 180f, 180f);
                }
                float sweep = Math.Max(6f, 180f * clamped / 100f);
                using (Pen ap = new Pen(col, stroke))
                {
                    ap.StartCap = LineCap.Round;
                    ap.EndCap = LineCap.Round;
                    g.DrawArc(ap, arcRc, 180f, sweep);
                }
                string val = string.Format("{0:0}", Math.Round(pct));
                DrawCenteredText(g, val, lblFont, col, new RectangleF(x, vizY + Px(7), w, Px(13)));
            }
            else if (style == BarStyle.Matrix)
            {
                g.SmoothingMode = SmoothingMode.None;
                int cols = 8;
                int colW = Px(4);
                int colGap = Px(1);
                int totalW = cols * colW + (cols - 1) * colGap;
                int sx = x + (w - totalW) / 2;
                int gy = vizY + Px(1);
                int gh = vizH - Px(2);

                for (int c = 0; c < cols; c++)
                {
                    int hIdx = hist.Length - cols + c;
                    float v = (hIdx >= 0 && hIdx < hist.Length) ? hist[hIdx] : pct;
                    int bh = Math.Max(Px(2), (int)Math.Round(gh * Math.Max(4f, Math.Min(100f, v)) / 100f));
                    int bx = sx + c * (colW + colGap);
                    int by = gy + gh - bh;
                    using (SolidBrush bgBr = new SolidBrush(_lightTheme ? Color.FromArgb(20, 0, 0, 0) : Color.FromArgb(22, 255, 255, 255)))
                    {
                        g.FillRectangle(bgBr, bx, gy, colW, gh);
                    }
                    using (SolidBrush br = new SolidBrush(Color.FromArgb(190, col.R, col.G, col.B)))
                    {
                        g.FillRectangle(br, bx, by, colW, bh);
                    }
                    using (SolidBrush cap = new SolidBrush(Color.FromArgb(255, Math.Min(255, col.R + 75), Math.Min(255, col.G + 75), Math.Min(255, col.B + 75))))
                    {
                        g.FillRectangle(cap, bx, by, colW, Math.Min(bh, Px(2)));
                    }
                }
                g.SmoothingMode = SmoothingMode.AntiAlias;
            }
            else if (style == BarStyle.Rings)
            {
                int d = Px(15);
                int rx = x + Px(2);
                int ry = vizY + Px(2);
                Rectangle ringRc = new Rectangle(rx, ry, d, d);
                float stroke = Math.Max(2.2f, Px(2));
                using (Pen tp = new Pen(track, stroke))
                {
                    g.DrawEllipse(tp, ringRc);
                }
                float sweep = Math.Max(14f, 360f * clamped / 100f);
                using (Pen ap = new Pen(col, stroke))
                {
                    ap.StartCap = LineCap.Round;
                    ap.EndCap = LineCap.Round;
                    g.DrawArc(ap, ringRc, -90f, sweep);
                }
                string val = string.Format("{0:0}", Math.Round(pct));
                DrawCenteredText(g, val, lblFont, col, new RectangleF(rx + d + Px(2), vizY + Px(1), w - d - Px(4), vizH - Px(2)));
            }
            else if (style == BarStyle.Pulse)
            {
                int gx = x + Px(2);
                int gw = w - Px(4);
                int midY = vizY + vizH - Px(5);
                using (Pen basePen = new Pen(track, 1f))
                {
                    g.DrawLine(basePen, gx, midY, gx + gw, midY);
                }
                int segs = 12;
                PointF[] pts = new PointF[segs];
                int peakPos = (animTick / 2) % 8 + 2;
                float amp = Math.Max(Px(3), (vizH - Px(6)) * Math.Max(18f, clamped) / 100f);
                for (int i = 0; i < segs; i++)
                {
                    float px = gx + (float)i * gw / (segs - 1);
                    float py = midY;
                    if (i == peakPos - 1) py = midY + Px(2);
                    else if (i == peakPos) py = midY - amp;
                    else if (i == peakPos + 1) py = midY + Math.Min(Px(4), amp * 0.35f);
                    else if (i == peakPos + 2) py = midY - amp * 0.45f;
                    pts[i] = new PointF(px, py);
                }
                using (Pen pen = new Pen(col, Math.Max(1.6f, Px(2) * 0.9f)))
                {
                    pen.LineJoin = LineJoin.Round;
                    g.DrawLines(pen, pts);
                }
                PointF pDot = pts[Math.Min(segs - 1, peakPos)];
                float r = Math.Max(2.2f, Px(2));
                using (SolidBrush db = new SolidBrush(Color.FromArgb(255, Math.Min(255, col.R + 60), Math.Min(255, col.G + 60), Math.Min(255, col.B + 60))))
                {
                    g.FillEllipse(db, pDot.X - r, pDot.Y - r, r * 2f, r * 2f);
                }
            }
            else
            {
                // Wave and Dual (Wave + Live Numeric %)
                bool isDual = (style == BarStyle.Dual);
                int samples = Math.Min(16, hist.Length);
                int start = hist.Length - samples;
                int gx = x + Px(2);
                int gw = w - Px(5);
                int gy = vizY + Px(1);
                int gh = vizH - Px(2);

                PointF[] pts = new PointF[samples];
                for (int i = 0; i < samples; i++)
                {
                    float v = Math.Max(2f, Math.Min(100f, hist[start + i]));
                    float px = gx + (float)i * gw / (samples - 1);
                    float py = gy + gh - (v / 100f) * gh;
                    pts[i] = new PointF(px, py);
                }

                using (GraphicsPath area = new GraphicsPath())
                {
                    area.AddLines(pts);
                    area.AddLine(pts[samples - 1].X, gy + gh + 1, pts[0].X, gy + gh + 1);
                    area.CloseFigure();
                    using (LinearGradientBrush lgb = new LinearGradientBrush(
                        new RectangleF(gx, gy, Math.Max(1, gw), Math.Max(1, gh + 2)),
                        Color.FromArgb(isDual ? 54 : 80, col.R, col.G, col.B),
                        Color.FromArgb(6, col.R, col.G, col.B),
                        LinearGradientMode.Vertical))
                    {
                        g.FillPath(lgb, area);
                    }
                }

                using (Pen pen = new Pen(Color.FromArgb(isDual ? 165 : 255, col.R, col.G, col.B), Math.Max(1.6f, Px(2) * (isDual ? 0.85f : 1.0f))))
                {
                    pen.LineJoin = LineJoin.Round;
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLines(pen, pts);
                }

                if (isDual)
                {
                    string val = string.Format("{0:0}%", Math.Round(pct));
                    Color shadow = _lightTheme ? Color.FromArgb(160, 255, 255, 255) : Color.FromArgb(190, 10, 12, 18);
                    DrawCenteredText(g, val, lblFont, shadow, new RectangleF(x + 1, vizY + Px(2) + 1, w, vizH - Px(2)));
                    DrawCenteredText(g, val, lblFont, Color.FromArgb(255, Math.Min(255, col.R + 40), Math.Min(255, col.G + 40), Math.Min(255, col.B + 40)), new RectangleF(x, vizY + Px(2), w, vizH - Px(2)));
                }
                else
                {
                    PointF last = pts[samples - 1];
                    float dotR = Math.Max(2.5f, Px(2) * 1.2f);
                    using (SolidBrush dotBr = new SolidBrush(Color.FromArgb(255, Math.Min(255, col.R + 40), Math.Min(255, col.G + 40), Math.Min(255, col.B + 40))))
                    {
                        g.FillEllipse(dotBr, last.X - dotR, last.Y - dotR, dotR * 2f, dotR * 2f);
                    }
                }
            }
        }

        private void DrawTextColumn(Graphics g, int x, int H, int w, string label, string value, Font lblFont, Font valFont, Color lblCol, Color valCol)
        {
            DrawCenteredText(g, label, lblFont, lblCol, new RectangleF(x, Px(5), w, Px(15)));
            DrawCenteredText(g, value, valFont, valCol, new RectangleF(x, Px(20), w, Px(20)));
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

        private static string GetDeviceGlyph(string kind)
        {
            if (string.Equals(kind, "Mouse", StringComparison.OrdinalIgnoreCase)) return "\uE962";
            if (string.Equals(kind, "Keyboard", StringComparison.OrdinalIgnoreCase)) return "\uE765";
            if (string.Equals(kind, "Headset", StringComparison.OrdinalIgnoreCase)) return "\uE7F6";
            if (string.Equals(kind, "Gamepad", StringComparison.OrdinalIgnoreCase)) return "\uE7FC";
            return "\uE772";
        }

        private static string GetDeviceLabel(PeripheralBattery d)
        {
            if (!d.Asleep && !string.IsNullOrEmpty(d.LevelText)) return d.LevelText;
            if (d.Percent >= 0) return d.Percent.ToString() + "%";
            return d.Charging ? "USB" : "?";
        }

        private int MeasureStatusWidth(string lbl, bool hasBolt)
        {
            int textW = lbl.Length <= 2 ? Px(20) : (lbl.Length == 3 ? Px(28) : Px(38));
            int boltW = hasBolt ? Px(10) : 0;
            return Px(17) + textW + boltW;
        }

        private int MeasureDeviceWidth(PeripheralBattery d)
        {
            return MeasureStatusWidth(GetDeviceLabel(d), d.Charging);
        }

        private void DrawDeviceItem(Graphics g, int x, int H, int w, PeripheralBattery d, Font iconFont, Font boltFont, Font valFont)
        {
            bool dim = d.Asleep || (!d.Charging && d.Percent < 0 && string.IsNullOrEmpty(d.LevelText));
            bool low = !d.Charging && d.Percent >= 0 && d.Percent <= 20;
            int alpha = dim ? 135 : 245;

            Color fg = _lightTheme ? Color.FromArgb(alpha, 20, 24, 34) : Color.FromArgb(alpha, 242, 246, 255);
            Color red = _lightTheme ? Color.FromArgb(alpha, 196, 30, 40) : Color.FromArgb(alpha, 255, 96, 102);
            Color charge = _lightTheme ? Color.FromArgb(alpha, 0, 120, 212) : Color.FromArgb(alpha, 96, 208, 255);
            Color green = _lightTheme ? Color.FromArgb(alpha, 22, 152, 74) : Color.FromArgb(alpha, 62, 218, 138);
            Color amber = _lightTheme ? Color.FromArgb(alpha, 204, 118, 0) : Color.FromArgb(alpha, 255, 182, 64);

            bool compactH = H < Px(40);
            int rowY = compactH ? Px(3) : Px(8);
            int rowH = compactH ? Px(18) : Px(21);
            int iconSlot = Px(17);
            int boltSlot = d.Charging ? Px(10) : 0;
            int curX = x;

            // Crisp icon glyph
            DrawTextLeft(g, GetDeviceGlyph(d.Kind), iconFont, fg, new RectangleF(curX, rowY + Px(1), Px(16), rowH));
            curX += iconSlot;

            // Text (% or USB)
            string lbl = GetDeviceLabel(d);
            int textW = Math.Max(Px(16), w - iconSlot - boltSlot);
            DrawTextLeft(g, lbl, valFont, low ? red : fg, new RectangleF(curX, rowY, textW + Px(4), rowH));
            curX += textW;

            // Charging lightning bolt
            if (d.Charging)
            {
                DrawTextLeft(g, "\uE945", boltFont, charge, new RectangleF(curX, rowY + Px(1), Px(10), rowH));
            }

            // Micro progress bar under device item
            int barH = Math.Max(2, Px(3));
            int barY = compactH ? (H - Px(7)) : (H - Px(11));
            int barW = Math.Max(Px(10), w - Px(2));
            Color track = _lightTheme ? Color.FromArgb(dim ? 28 : 44, 0, 0, 0) : Color.FromArgb(dim ? 28 : 48, 255, 255, 255);
            FillRoundRect(g, new Rectangle(x, barY, barW, barH), 1, track);

            int p = d.Percent >= 0 ? Math.Max(0, Math.Min(100, d.Percent)) : (d.Charging ? 100 : 0);
            if (p > 0)
            {
                int fillW = Math.Max(Px(3), barW * p / 100);
                Color fillCol = d.Charging ? charge : (low ? red : (d.Percent <= 30 ? amber : green));
                FillRoundRect(g, new Rectangle(x, barY, fillW, barH), 1, fillCol);
            }
        }

        private void DrawLaptopBatteryItem(Graphics g, int x, int H, int w, int pct, bool charging, Font iconFont, Font boltFont, Font valFont)
        {
            bool low = !charging && pct <= 20;
            Color fg = _lightTheme ? Color.FromArgb(245, 20, 24, 34) : Color.FromArgb(245, 242, 246, 255);
            Color red = _lightTheme ? Color.FromArgb(245, 196, 30, 40) : Color.FromArgb(245, 255, 96, 102);
            Color charge = _lightTheme ? Color.FromArgb(245, 0, 120, 212) : Color.FromArgb(245, 96, 208, 255);
            Color green = _lightTheme ? Color.FromArgb(245, 22, 152, 74) : Color.FromArgb(245, 62, 218, 138);
            Color amber = _lightTheme ? Color.FromArgb(245, 204, 118, 0) : Color.FromArgb(245, 255, 182, 64);

            bool compactH = H < Px(40);
            int rowY = compactH ? Px(3) : Px(8);
            int rowH = compactH ? Px(18) : Px(21);
            int iconSlot = Px(17);
            int boltSlot = charging ? Px(10) : 0;
            int curX = x;

            DrawTextLeft(g, "\uE7F8", iconFont, charging ? charge : fg, new RectangleF(curX, rowY + Px(1), Px(16), rowH));
            curX += iconSlot;

            string lbl = pct.ToString() + "%";
            int textW = Math.Max(Px(16), w - iconSlot - boltSlot);
            DrawTextLeft(g, lbl, valFont, low ? red : fg, new RectangleF(curX, rowY, textW + Px(4), rowH));
            curX += textW;

            if (charging)
            {
                DrawTextLeft(g, "\uE945", boltFont, charge, new RectangleF(curX, rowY + Px(1), Px(10), rowH));
            }

            int barH = Math.Max(2, Px(3));
            int barY = compactH ? (H - Px(7)) : (H - Px(11));
            int barW = Math.Max(Px(10), w - Px(2));
            Color track = _lightTheme ? Color.FromArgb(44, 0, 0, 0) : Color.FromArgb(48, 255, 255, 255);
            FillRoundRect(g, new Rectangle(x, barY, barW, barH), 1, track);

            int clamped = Math.Max(0, Math.Min(100, pct));
            if (clamped > 0)
            {
                int fillW = Math.Max(Px(3), barW * clamped / 100);
                Color fillCol = charging ? charge : (low ? red : (pct <= 30 ? amber : green));
                FillRoundRect(g, new Rectangle(x, barY, fillW, barH), 1, fillCol);
            }
        }

        private void DrawVolumeItem(Graphics g, int x, int H, int w, int pct, bool muted, Font iconFont, Font valFont, ThemePalette pal)
        {
            int alpha = muted ? 165 : 245;
            Color fg = _lightTheme ? Color.FromArgb(alpha, 20, 24, 34) : Color.FromArgb(alpha, 242, 246, 255);
            Color accent = _lightTheme
                ? Color.FromArgb(245, Math.Max(0, pal.Vol.R / 2), Math.Max(0, pal.Vol.G / 2), Math.Max(0, pal.Vol.B / 2))
                : Color.FromArgb(245, pal.Vol.R, pal.Vol.G, pal.Vol.B);
            Color muteCol = _lightTheme ? Color.FromArgb(200, 196, 30, 40) : Color.FromArgb(215, 255, 96, 102);

            bool compactH = H < Px(40);
            int rowY = compactH ? Px(3) : Px(8);
            int rowH = compactH ? Px(18) : Px(21);
            int iconSlot = Px(17);
            int curX = x;

            string glyph = (muted || pct == 0) ? "\uE74F" : (pct <= 33 ? "\uE993" : (pct <= 66 ? "\uE994" : "\uE995"));
            DrawTextLeft(g, glyph, iconFont, muted ? muteCol : fg, new RectangleF(curX, rowY + Px(1), Px(16), rowH));
            curX += iconSlot;

            string lbl = muted ? "MUTE" : (pct.ToString() + "%");
            int textW = Math.Max(Px(16), w - iconSlot);
            DrawTextLeft(g, lbl, valFont, muted ? muteCol : fg, new RectangleF(curX, rowY, textW + Px(6), rowH));

            int barH = Math.Max(2, Px(3));
            int barY = compactH ? (H - Px(7)) : (H - Px(11));
            int barW = Math.Max(Px(10), w - Px(2));
            Color track = _lightTheme ? Color.FromArgb(44, 0, 0, 0) : Color.FromArgb(48, 255, 255, 255);
            FillRoundRect(g, new Rectangle(x, barY, barW, barH), 1, track);

            int clamped = muted ? 0 : Math.Max(0, Math.Min(100, pct));
            if (clamped > 0)
            {
                int fillW = Math.Max(Px(3), barW * clamped / 100);
                FillRoundRect(g, new Rectangle(x, barY, fillW, barH), 1, accent);
            }
        }

        private static void DrawTextLeft(Graphics g, string text, Font f, Color c, RectangleF rc)
        {
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
            using (SolidBrush br = new SolidBrush(c))
            {
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(text, f, br, rc, sf);
            }
        }

        private void DrawVpnBadge(Graphics g, int x, int H, int w, bool vpnUp, string country, Font font, Font subFont, ThemePalette pal)
        {
            Color bg = vpnUp
                ? Color.FromArgb(46, pal.Vpn.R, pal.Vpn.G, pal.Vpn.B)
                : (_lightTheme ? Color.FromArgb(20, 0, 0, 0) : Color.FromArgb(24, 255, 255, 255));
            Color border = vpnUp
                ? Color.FromArgb(145, pal.Vpn.R, pal.Vpn.G, pal.Vpn.B)
                : (_lightTheme ? Color.FromArgb(40, 0, 0, 0) : Color.FromArgb(42, 255, 255, 255));
            Color fg = vpnUp
                ? (_lightTheme ? Color.FromArgb(245, Math.Max(0, pal.Vpn.R / 2), Math.Max(0, pal.Vpn.G / 2), Math.Max(0, pal.Vpn.B / 2)) : pal.Vpn)
                : (_lightTheme ? Color.FromArgb(120, 90, 96, 110) : Color.FromArgb(130, 155, 165, 185));

            if (vpnUp)
            {
                int bh = Px(19);
                int by = Px(5);
                Rectangle rc = new Rectangle(x, by, w, bh);
                FillRoundRect(g, rc, Px(5), bg);
                DrawRoundRect(g, rc, Px(5), border, 1f);
                DrawCenteredText(g, "VPN", font, fg, new RectangleF(x, by + Px(1), w, bh - Px(1)));

                string subText = !string.IsNullOrEmpty(country) ? country : "..";
                Color subCol = !string.IsNullOrEmpty(country)
                    ? fg
                    : (_lightTheme ? Color.FromArgb(130, 62, 70, 86) : Color.FromArgb(140, 168, 178, 198));
                DrawCenteredText(g, subText, subFont, subCol, new RectangleF(x, by + bh + Px(1), w, Px(16)));
            }
            else
            {
                int bh = Px(22);
                int by = (H - bh) / 2;
                Rectangle rc = new Rectangle(x, by, w, bh);
                FillRoundRect(g, rc, Px(6), bg);
                DrawRoundRect(g, rc, Px(6), border, 1f);
                DrawCenteredText(g, "OFF", font, fg, new RectangleF(x, by + Px(1), w, bh - Px(1)));
            }
        }

        private static void DrawCenteredText(Graphics g, string text, Font f, Color c, RectangleF rc)
        {
            using (StringFormat sf = new StringFormat())
            using (SolidBrush br = new SolidBrush(c))
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(text, f, br, rc, sf);
            }
        }

        private static GraphicsPath CreateRoundRectPath(Rectangle r, int radius)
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

        private static void FillRoundRect(Graphics g, Rectangle r, int radius, Color c)
        {
            using (GraphicsPath p = CreateRoundRectPath(r, radius))
            using (SolidBrush br = new SolidBrush(c))
            {
                g.FillPath(br, p);
            }
        }

        private static void DrawRoundRect(Graphics g, Rectangle r, int radius, Color c, float width)
        {
            using (GraphicsPath p = CreateRoundRectPath(r, radius))
            using (Pen pen = new Pen(c, width))
            {
                g.DrawPath(pen, p);
            }
        }

        private void BlitLayeredBitmap(Bitmap bmp)
        {
            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr memDc = CreateCompatibleDC(screenDc);
            IntPtr hBmp = bmp.GetHbitmap(Color.FromArgb(0));
            IntPtr oldBmp = SelectObject(memDc, hBmp);
            try
            {
                SIZE sz = new SIZE { CX = bmp.Width, CY = bmp.Height };
                POINT src = new POINT { X = 0, Y = 0 };
                BLENDFUNCTION bf = new BLENDFUNCTION
                {
                    BlendOp = AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = 255,
                    AlphaFormat = AC_SRC_ALPHA
                };
                UpdateLayeredWindow(_hwnd, screenDc, IntPtr.Zero, ref sz, memDc, ref src, 0, ref bf, ULW_ALPHA);
            }
            finally
            {
                SelectObject(memDc, oldBmp);
                DeleteObject(hBmp);
                DeleteDC(memDc);
                ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        private static string GetShortEnDayOfWeek(DayOfWeek dow)
        {
            switch (dow)
            {
                case DayOfWeek.Monday: return "MON";
                case DayOfWeek.Tuesday: return "TUE";
                case DayOfWeek.Wednesday: return "WED";
                case DayOfWeek.Thursday: return "THU";
                case DayOfWeek.Friday: return "FRI";
                case DayOfWeek.Saturday: return "SAT";
                default: return "SUN";
            }
        }

        private void DrawZoneHover(Graphics g, Rectangle drawRc, Rectangle hitRc)
        {
            if (!_hover || !hitRc.Contains(_hoverX, _hoverY)) return;
            Color hoverBg = _lightTheme ? Color.FromArgb(22, 0, 0, 0) : Color.FromArgb(26, 255, 255, 255);
            FillRoundRect(g, drawRc, Px(6), hoverBg);
        }

        private Rectangle GetWorkingArea()
        {
            try
            {
                if (_taskbar != IntPtr.Zero && IsWindow(_taskbar))
                {
                    return Screen.FromHandle(_taskbar).WorkingArea;
                }
            }
            catch { }
            return Screen.PrimaryScreen.WorkingArea;
        }

        private static void DrawRightText(Graphics g, string text, Font f, Color c, RectangleF rc)
        {
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
            using (SolidBrush br = new SolidBrush(c))
            {
                sf.Alignment = StringAlignment.Far;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(text, f, br, rc, sf);
            }
        }

        private int GetNativeTrayWidth()
        {
            try
            {
                IntPtr tray = FindWindowExW(_taskbar, IntPtr.Zero, "TrayNotifyWnd", null);
                if (tray == IntPtr.Zero) return 0;
                RECT tr, bar;
                if (GetWindowRect(tray, out tr) && GetWindowRect(_taskbar, out bar))
                {
                    int w = bar.Right - tr.Left;
                    if (w > 0 && w < (bar.Right - bar.Left) / 2) return w;
                }
            }
            catch { }
            return Px(280);
        }

        private Color GetTaskbarBgColor()
        {
            Color fallback = _lightTheme ? Color.FromArgb(255, 238, 242, 249) : Color.FromArgb(255, 25, 29, 38);
            if ((DateTime.UtcNow - _lastBgSample).TotalSeconds < 2.5)
            {
                return _sampledBg;
            }
            _lastBgSample = DateTime.UtcNow;
            try
            {
                RECT bar;
                if (_taskbar != IntPtr.Zero && GetWindowRect(_taskbar, out bar))
                {
                    int sampleX = (_lastLeft > Px(24)) ? (bar.Left + _lastLeft - Px(10)) : (bar.Left + (bar.Right - bar.Left) / 2);
                    int sampleY = bar.Top + Math.Max(4, (bar.Bottom - bar.Top) / 2);
                    IntPtr hdc = GetDC(IntPtr.Zero);
                    if (hdc != IntPtr.Zero)
                    {
                        try
                        {
                            uint cr = GetPixel(hdc, sampleX, sampleY);
                            if (cr != 0xFFFFFFFF)
                            {
                                int r = (int)(cr & 0xFF);
                                int g = (int)((cr >> 8) & 0xFF);
                                int b = (int)((cr >> 16) & 0xFF);
                                int sum = r + g + b;
                                if ((!_lightTheme && sum <= 185) || (_lightTheme && sum >= 480))
                                {
                                    _sampledBg = Color.FromArgb(255, r, g, b);
                                    return _sampledBg;
                                }
                            }
                        }
                        finally
                        {
                            ReleaseDC(IntPtr.Zero, hdc);
                        }
                    }
                }
            }
            catch { }
            if ((_lightTheme && (_sampledBg.R + _sampledBg.G + _sampledBg.B) < 480) ||
                (!_lightTheme && (_sampledBg.R + _sampledBg.G + _sampledBg.B) > 185))
            {
                _sampledBg = fallback;
            }
            return _sampledBg;
        }

        public void Reposition(int customOffsetDp)
        {
            if (!IsAlive) return;

            if (_attachedPosition == BarPosition.Right)
            {
                Rectangle wa = GetWorkingArea();
                int rx = wa.Right - _width - Dpx(4);
                int ry = wa.Top + (wa.Height - _height) / 2 + Dpx(customOffsetDp);
                int minY = wa.Top + Dpx(4);
                int maxY = Math.Max(minY, wa.Bottom - _height - Dpx(4));
                if (ry < minY) ry = minY;
                if (ry > maxY) ry = maxY;

                if (rx == _lastLeft && ry == _lastTop && _width == _lastWidth && _height == _lastHeight) return;
                _lastLeft = rx;
                _lastTop = ry;
                _lastWidth = _width;
                _lastHeight = _height;
                SetWindowPos(_hwnd, HWND_TOPMOST, rx, ry, _width, _height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
                return;
            }

            if (_attachedPosition == BarPosition.Top)
            {
                Rectangle wa = GetWorkingArea();
                int tx = wa.Left + (wa.Width - _width) / 2 + Dpx(customOffsetDp);
                int minX = wa.Left + Dpx(4);
                int maxX = Math.Max(minX, wa.Right - _width - Dpx(4));
                if (tx < minX) tx = minX;
                if (tx > maxX) tx = maxX;
                int ty = wa.Top + Dpx(4);

                if (tx == _lastLeft && ty == _lastTop && _width == _lastWidth && _height == _lastHeight) return;
                _lastLeft = tx;
                _lastTop = ty;
                _lastWidth = _width;
                _lastHeight = _height;
                SetWindowPos(_hwnd, HWND_TOPMOST, tx, ty, _width, _height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
                return;
            }

            IntPtr tray = (_taskbar != IntPtr.Zero) ? FindWindowExW(_taskbar, IntPtr.Zero, "TrayNotifyWnd", null) : IntPtr.Zero;
            if (tray == IntPtr.Zero) return;

            RECT tr, bar;
            GetWindowRect(tray, out tr);
            GetWindowRect(_taskbar, out bar);

            if (_attachedPosition == BarPosition.AboveTaskbar)
            {
                int shift = Math.Max(0, customOffsetDp);
                int topLeft = bar.Right - _width - Dpx(6) - Dpx(shift);
                if (topLeft < bar.Left + Dpx(4)) topLeft = bar.Left + Dpx(4);
                int topY = bar.Top - _height - Dpx(2);
                if (topY < 0) topY = 0;

                if (topLeft == _lastLeft && topY == _lastTop && _width == _lastWidth && _height == _lastHeight) return;
                _lastLeft = topLeft;
                _lastTop = topY;
                _lastWidth = _width;
                _lastHeight = _height;
                SetWindowPos(_hwnd, HWND_TOPMOST, topLeft, topY, _width, _height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
                return;
            }

            int left;
            if (_lastFullTrayMode)
            {
                int barW = bar.Right - bar.Left;
                left = barW - _width;
                if (left < Px(4)) left = Px(4);
            }
            else
            {
                bool rtl = (GetWindowLongW(_taskbar, GWL_EXSTYLE) & WS_EX_LAYOUTRTL) != 0;
                int edge = rtl ? tr.Right : tr.Left;

                // Sit neatly to the left of WirelessBatteryWidget when it is active
                IntPtr wb = FindWindowExW(_taskbar, IntPtr.Zero, "WirelessBatteryWidget", null);
                if (!rtl && wb != IntPtr.Zero && IsWindowVisible(wb))
                {
                    RECT wbr;
                    if (GetWindowRect(wb, out wbr) && wbr.Right > wbr.Left && wbr.Left < edge)
                    {
                        edge = wbr.Left;
                    }
                }

                IntPtr feeds = FindWindowExW(_taskbar, IntPtr.Zero, "ShellFeedsTaskbarViewWindow", null);
                if (!rtl && feeds != IntPtr.Zero && IsWindowVisible(feeds))
                {
                    RECT fr;
                    if (GetWindowRect(feeds, out fr) && fr.Right > fr.Left && fr.Left < edge)
                    {
                        edge = fr.Left;
                    }
                }

                POINT p = new POINT { X = edge, Y = bar.Top };
                ScreenToClient(_taskbar, ref p);
                left = p.X - _width - Px(2) - Px(customOffsetDp);
                if (left < Px(4)) left = Px(4);
            }

            bool covered = GetWindow(_hwnd, GW_HWNDPREV) != IntPtr.Zero;
            if (!covered && left == _lastLeft && _width == _lastWidth && _height == _lastHeight) return;

            _lastLeft = left;
            _lastTop = 0;
            _lastWidth = _width;
            _lastHeight = _height;
            SetWindowPos(_hwnd, HWND_TOP, left, 0, _width, _height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
        }

        public void Dispose()
        {
            Detach();
        }
    }
}
