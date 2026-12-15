using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace PiggyBar
{
    public sealed class UpdateReleaseInfo
    {
        public string TagName = "";
        public string Version = "";
        public string Title = "";
        public string HtmlUrl = "";
        public string WinZipUrl = "";
        public string WinZipName = "";
        public string Notes = "";
        public bool IsNewer = false;
    }

    public static class UpdateChecker
    {
        public const string CurrentVersion = "1.2.0";
        public const string RepoSlug = "artemka121212/PiggyBar";
        public const string LatestApiUrl = "https://api.github.com/repos/artemka121212/PiggyBar/releases/latest";
        public const string ReleasesPageUrl = "https://github.com/artemka121212/PiggyBar/releases";
        private const string AllowedRepoPrefix = "https://github.com/artemka121212/PiggyBar/";
        private const string AllowedDownloadPrefix = "https://github.com/artemka121212/PiggyBar/releases/download/";

        public static bool IsAllowedReleaseUrl(string url)
        {
            return !string.IsNullOrEmpty(url) &&
                   url.StartsWith(AllowedRepoPrefix, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsAllowedDownloadUrl(string url)
        {
            return !string.IsNullOrEmpty(url) &&
                   url.StartsWith(AllowedDownloadPrefix, StringComparison.OrdinalIgnoreCase);
        }

        public static string NormalizeVersion(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string s = raw.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            int dash = s.IndexOf('-');
            if (dash > 0) s = s.Substring(0, dash);
            return s.Trim();
        }

        public static bool IsVersionNewer(string latestRaw, string currentRaw)
        {
            Version latest;
            Version current;
            if (!TryParseVersion(latestRaw, out latest)) return false;
            if (!TryParseVersion(currentRaw, out current)) return false;
            return latest > current;
        }

        private static bool TryParseVersion(string raw, out Version ver)
        {
            ver = null;
            string clean = NormalizeVersion(raw);
            if (string.IsNullOrEmpty(clean)) return false;
            string[] parts = clean.Split('.');
            int maj = 0, min = 0, pat = 0, rev = 0;
            if (parts.Length < 2) return false;
            if (!int.TryParse(parts[0], out maj) || maj < 0) return false;
            if (!int.TryParse(parts[1], out min) || min < 0) return false;
            if (parts.Length >= 3 && !int.TryParse(parts[2], out pat)) pat = 0;
            if (parts.Length >= 4 && !int.TryParse(parts[3], out rev)) rev = 0;
            if (pat < 0) pat = 0;
            if (rev < 0) rev = 0;
            ver = new Version(maj, min, pat, rev);
            return true;
        }

        private static void EnsureTls12()
        {
            try
            {
                // 3072 = SecurityProtocolType.Tls12 (safe on .NET 4.x even with older compiler target)
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            }
            catch { }
        }

        public static UpdateReleaseInfo FetchLatestRelease(out string error)
        {
            error = null;
            EnsureTls12();
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(LatestApiUrl);
                req.Method = "GET";
                req.UserAgent = "PiggyBar/" + CurrentVersion;
                req.Accept = "application/vnd.github+json";
                req.Timeout = 6000;
                req.ReadWriteTimeout = 6000;
                req.AllowAutoRedirect = true;

                string json;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream st = resp.GetResponseStream())
                using (StreamReader sr = new StreamReader(st, Encoding.UTF8))
                {
                    json = sr.ReadToEnd();
                }

                if (string.IsNullOrEmpty(json))
                {
                    error = "Empty response";
                    return null;
                }

                JavaScriptSerializer ser = new JavaScriptSerializer();
                Dictionary<string, object> root = ser.DeserializeObject(json) as Dictionary<string, object>;
                if (root == null)
                {
                    error = "Invalid JSON response";
                    return null;
                }

                if (ReadBool(root, "draft") || ReadBool(root, "prerelease"))
                {
                    return null;
                }

                UpdateReleaseInfo info = new UpdateReleaseInfo();
                info.TagName = ReadString(root, "tag_name");
                info.Version = NormalizeVersion(info.TagName);
                info.Title = ReadString(root, "name");
                string htmlUrl = ReadString(root, "html_url");
                info.HtmlUrl = IsAllowedReleaseUrl(htmlUrl) ? htmlUrl : ReleasesPageUrl;
                info.Notes = CleanReleaseNotes(ReadString(root, "body"));
                info.IsNewer = IsVersionNewer(info.Version, CurrentVersion);

                object assetsObj;
                if (root.TryGetValue("assets", out assetsObj) && assetsObj is object[])
                {
                    object[] assets = (object[])assetsObj;
                    for (int i = 0; i < assets.Length; i++)
                    {
                        Dictionary<string, object> a = assets[i] as Dictionary<string, object>;
                        if (a == null) continue;
                        string name = ReadString(a, "name");
                        string dl = ReadString(a, "browser_download_url");
                        if (string.IsNullOrEmpty(name) || !IsAllowedDownloadUrl(dl)) continue;
                        string lower = name.ToLowerInvariant();
                        if (lower.EndsWith(".zip") && lower.IndexOf("win64", StringComparison.OrdinalIgnoreCase) >= 0 &&
                            lower.IndexOf("portable", StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            info.WinZipUrl = dl;
                            info.WinZipName = name;
                            break;
                        }
                    }
                    if (string.IsNullOrEmpty(info.WinZipUrl))
                    {
                        for (int i = 0; i < assets.Length; i++)
                        {
                            Dictionary<string, object> a = assets[i] as Dictionary<string, object>;
                            if (a == null) continue;
                            string name = ReadString(a, "name");
                            string dl = ReadString(a, "browser_download_url");
                            if (!string.IsNullOrEmpty(name) && name.ToLowerInvariant().EndsWith(".zip") &&
                                name.ToLowerInvariant().IndexOf("win64", StringComparison.OrdinalIgnoreCase) >= 0 &&
                                IsAllowedDownloadUrl(dl))
                            {
                                info.WinZipUrl = dl;
                                info.WinZipName = name;
                                break;
                            }
                        }
                    }
                }

                return info;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return null;
            }
        }

        public static bool CanWriteInstallDir(string exePath)
        {
            try
            {
                string dir = Path.GetDirectoryName(exePath);
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return false;
                string probe = Path.Combine(dir, ".piggybar_write_probe_" + Process.GetCurrentProcess().Id + ".tmp");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool DownloadAndStageUpdate(UpdateReleaseInfo info, string currentExePath, Action<string> onProgress, out string error)
        {
            error = null;
            if (info == null || !IsAllowedDownloadUrl(info.WinZipUrl))
            {
                error = "No verified Windows download asset found.";
                return false;
            }
            if (!CanWriteInstallDir(currentExePath))
            {
                error = "Install folder is read-only. Please download manually from GitHub.";
                return false;
            }

            EnsureTls12();
            string installDir = Path.GetDirectoryName(currentExePath);
            string tempRoot = Path.Combine(Path.GetTempPath(), "PiggyBarUpdate_" + info.Version + "_" + DateTime.UtcNow.Ticks);
            string zipPath = Path.Combine(tempRoot, "update.zip");
            string extractDir = Path.Combine(tempRoot, "extracted");

            try
            {
                Directory.CreateDirectory(tempRoot);
                if (onProgress != null) onProgress("Downloading " + (string.IsNullOrEmpty(info.WinZipName) ? "release archive" : info.WinZipName) + "...");

                using (WebClient wc = new WebClient())
                {
                    wc.Headers.Add("User-Agent", "PiggyBar/" + CurrentVersion);
                    wc.DownloadFile(info.WinZipUrl, zipPath);
                }

                if (!File.Exists(zipPath) || new FileInfo(zipPath).Length < 32768)
                {
                    error = "Downloaded archive is incomplete.";
                    return false;
                }

                if (onProgress != null) onProgress("Extracting & verifying PiggyBar.exe...");
                ZipFile.ExtractToDirectory(zipPath, extractDir);

                string newExe = FindFileRecursive(extractDir, "PiggyBar.exe");
                if (string.IsNullOrEmpty(newExe) || !IsValidPeExecutable(newExe))
                {
                    error = "Archive does not contain a valid PiggyBar.exe.";
                    return false;
                }

                string newSrcDir = Path.Combine(Path.GetDirectoryName(newExe), "src");
                string localSrcDir = Path.Combine(installDir, "src");
                bool updateSources = Directory.Exists(newSrcDir) && Directory.Exists(localSrcDir);

                // Mandatory pre-change backup before replacing executable
                if (onProgress != null) onProgress("Creating pre-update backup...");
                string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string backupDir = Path.Combine(installDir, Path.Combine("backups", "Update_" + ts));
                Directory.CreateDirectory(backupDir);
                if (File.Exists(currentExePath))
                {
                    File.Copy(currentExePath, Path.Combine(backupDir, "PiggyBar.exe"), true);
                }
                if (updateSources)
                {
                    string srcBk = Path.Combine(backupDir, "src");
                    Directory.CreateDirectory(srcBk);
                    string[] oldCs = Directory.GetFiles(localSrcDir, "*.cs");
                    for (int i = 0; i < oldCs.Length; i++)
                    {
                        File.Copy(oldCs[i], Path.Combine(srcBk, Path.GetFileName(oldCs[i])), true);
                    }
                }

                // Write clean ASCII updater cmd helper
                string cmdPath = Path.Combine(tempRoot, "apply_update.cmd");
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("@echo off");
                sb.AppendLine("setlocal");
                sb.AppendLine("set \"SRC_EXE=" + newExe + "\"");
                sb.AppendLine("set \"DST_EXE=" + currentExePath + "\"");
                sb.AppendLine("for /L %%i in (1,1,15) do (");
                sb.AppendLine("  copy /y \"%SRC_EXE%\" \"%DST_EXE%\" >nul 2>&1");
                sb.AppendLine("  if not errorlevel 1 goto :copied");
                sb.AppendLine("  ping -n 2 127.0.0.1 >nul");
                sb.AppendLine(")");
                sb.AppendLine(":copied");
                if (updateSources)
                {
                    sb.AppendLine("xcopy /y /q \"" + newSrcDir + "\\*.cs\" \"" + localSrcDir + "\\\" >nul 2>&1");
                }
                sb.AppendLine("start \"\" \"%DST_EXE%\"");
                sb.AppendLine("ping -n 3 127.0.0.1 >nul");
                sb.AppendLine("rmdir /s /q \"" + tempRoot + "\" >nul 2>&1");
                File.WriteAllText(cmdPath, sb.ToString(), Encoding.Default);

                if (onProgress != null) onProgress("Applying update and restarting...");
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + cmdPath + "\"");
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                Process.Start(psi);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                try { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true); } catch { }
                return false;
            }
        }

        private static string FindFileRecursive(string dir, string targetFileName)
        {
            string[] files = Directory.GetFiles(dir, targetFileName, SearchOption.AllDirectories);
            return (files != null && files.Length > 0) ? files[0] : null;
        }

        private static bool IsValidPeExecutable(string path)
        {
            try
            {
                FileInfo fi = new FileInfo(path);
                if (!fi.Exists || fi.Length < 40960) return false;
                byte[] hdr = new byte[2];
                using (FileStream fs = File.OpenRead(path))
                {
                    if (fs.Read(hdr, 0, 2) != 2) return false;
                }
                return hdr[0] == 0x4D && hdr[1] == 0x5A; // 'MZ'
            }
            catch
            {
                return false;
            }
        }

        private static string CleanReleaseNotes(string body)
        {
            if (string.IsNullOrEmpty(body)) return "";
            string[] rawLines = body.Replace("\r\n", "\n").Split('\n');
            List<string> kept = new List<string>();
            for (int i = 0; i < rawLines.Length; i++)
            {
                string line = rawLines[i].Trim();
                if (string.IsNullOrEmpty(line)) continue;
                if (line.StartsWith("### Downloads", StringComparison.OrdinalIgnoreCase)) break;
                if (line.StartsWith("## ")) continue;
                if (line.StartsWith("### "))
                {
                    line = line.Substring(4).Trim() + ":";
                }
                else if (line.StartsWith("- ") || line.StartsWith("* "))
                {
                    line = "• " + line.Substring(2).Trim();
                }
                line = line.Replace("**", "").Replace("`", "");
                if (line.Length > 92) line = line.Substring(0, 89) + "...";
                kept.Add(line);
                if (kept.Count >= 7) break;
            }
            return string.Join("\n", kept.ToArray());
        }

        private static string ReadString(Dictionary<string, object> dict, string key)
        {
            object v;
            if (dict != null && dict.TryGetValue(key, out v) && v != null) return v.ToString();
            return "";
        }

        private static bool ReadBool(Dictionary<string, object> dict, string key)
        {
            object v;
            if (dict != null && dict.TryGetValue(key, out v) && v is bool) return (bool)v;
            return false;
        }
    }

    public sealed class UpdatePromptForm : Form
    {
        private const int BaseW = 436;
        private const int BaseH = 342;
        private const int CompactH = 196;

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
            public bool Enabled;
            public Action OnClick;
        }

        private readonly AppSettings _settings;
        private readonly UpdateReleaseInfo _info;
        private readonly string _currentExePath;
        private readonly Action _onRequestExit;
        private readonly bool _isInfoOnly;
        private readonly string _infoTitle;
        private readonly string _infoMessage;

        private readonly List<HitItem> _hits = new List<HitItem>();
        private string _hoverId = null;
        private bool _busy = false;
        private string _statusLine = "";
        private int _dpi = 96;

        public UpdatePromptForm(AppSettings settings, UpdateReleaseInfo info, string currentExePath, Action onRequestExit)
        {
            _settings = settings;
            _info = info;
            _currentExePath = currentExePath;
            _onRequestExit = onRequestExit;
            _isInfoOnly = false;

            InitForm(BaseW, BaseH);
        }

        public UpdatePromptForm(AppSettings settings, string title, string message)
        {
            _settings = settings;
            _infoTitle = title;
            _infoMessage = message;
            _isInfoOnly = true;

            InitForm(BaseW, CompactH);
        }

        private void InitForm(int baseW, int baseH)
        {
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(18, 22, 32);
            ClientSize = new Size(baseW, baseH);
            KeyPreview = true;
        }

        private int Px(int v) { return (int)Math.Round(v * _dpi / 96.0); }
        private float Pxf(float v) { return v * _dpi / 96.0f; }

        private bool IsRuLike()
        {
            string c = _settings != null ? _settings.Language : "en";
            return c == "ru" || c == "be" || c == "uk";
        }

        private string T(string ru, string en) { return IsRuLike() ? ru : en; }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
                int round = DWMWCP_ROUND;
                DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref round, sizeof(int));
                int borderColor = 0x00483A30;
                DwmSetWindowAttribute(Handle, DWMWA_BORDER_COLOR, ref borderColor, sizeof(int));
                uint d = GetDpiForWindow(Handle);
                if (d >= 96) _dpi = (int)d;
            }
            catch { }

            int targetW = Px(BaseW);
            int targetH = Px(_isInfoOnly ? CompactH : BaseH);
            if (ClientSize.Width != targetW || ClientSize.Height != targetH)
            {
                ClientSize = new Size(targetW, targetH);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape && !_busy)
            {
                Close();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            string found = null;
            for (int i = 0; i < _hits.Count; i++)
            {
                if (_hits[i].Enabled && _hits[i].Rect.Contains(e.Location))
                {
                    found = _hits[i].Id;
                    break;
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
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < _hits.Count; i++)
            {
                if (_hits[i].Enabled && _hits[i].Rect.Contains(e.Location))
                {
                    _hits[i].OnClick();
                    return;
                }
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverId != null)
            {
                _hoverId = null;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        private void AddHit(Rectangle rc, string id, bool enabled, Action onClick)
        {
            _hits.Add(new HitItem { Rect = rc, Id = id, Enabled = enabled, OnClick = onClick });
        }

        private void StartAutoUpdate()
        {
            if (_busy || _info == null) return;
            if (!UpdateChecker.IsAllowedDownloadUrl(_info.WinZipUrl))
            {
                SystemAudioPower.OpenWindowsSettings(_info.HtmlUrl);
                Close();
                return;
            }

            _busy = true;
            _statusLine = T("Загрузка обновления...", "Downloading update...");
            Invalidate();

            ThreadPool.QueueUserWorkItem(delegate
            {
                string err;
                bool ok = UpdateChecker.DownloadAndStageUpdate(_info, _currentExePath, delegate(string msg)
                {
                    try
                    {
                        if (!IsDisposed && IsHandleCreated)
                        {
                            BeginInvoke((Action)delegate
                            {
                                _statusLine = msg;
                                Invalidate();
                            });
                        }
                    }
                    catch { }
                }, out err);

                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((Action)delegate
                        {
                            if (ok)
                            {
                                Close();
                                if (_onRequestExit != null) _onRequestExit();
                            }
                            else
                            {
                                _busy = false;
                                _statusLine = T("Ошибка: ", "Error: ") + (err ?? "unknown");
                                Invalidate();
                            }
                        });
                    }
                }
                catch { }
            });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            _hits.Clear();
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            ThemePalette pal = Themes.Get(_settings != null ? _settings.Theme : ColorTheme.Classic);
            int W = ClientSize.Width;
            int H = ClientSize.Height;
            int pad = Px(16);

            using (LinearGradientBrush bg = new LinearGradientBrush(
                new Rectangle(0, 0, W, H), pal.StudioBgTop, pal.StudioBgBot, LinearGradientMode.Vertical))
            {
                g.FillRectangle(bg, 0, 0, W, H);
            }
            using (Pen borderPen = new Pen(Color.FromArgb(72, pal.StudioAccent.R, pal.StudioAccent.G, pal.StudioAccent.B), 1f))
            {
                g.DrawRectangle(borderPen, 0, 0, W - 1, H - 1);
            }

            Color fg = Color.FromArgb(245, 248, 255);
            Color subFg = Color.FromArgb(166, 178, 204);

            using (Font titleFont = new Font("Segoe UI", Pxf(15.5f), FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font subFont = new Font("Segoe UI", Pxf(11.6f), FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font notesFont = new Font("Segoe UI", Pxf(11.2f), FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font btnFont = new Font("Segoe UI Semibold", Pxf(11.8f), FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font pillFont = new Font("Segoe UI Semibold", Pxf(11.0f), FontStyle.Bold, GraphicsUnit.Pixel))
            {
                // Pet sprite icon top-left
                int petScale = Math.Max(2, Px(2));
                PigCharacter pet = _settings != null ? _settings.Pig : PigCharacter.Pinky;
                g.SmoothingMode = SmoothingMode.None;
                PixelPigs.DrawPig(delegate(int px, int py, int pw, int ph, RgbColor c, int a)
                {
                    using (SolidBrush br = new SolidBrush(Color.FromArgb(a, c.R, c.G, c.B)))
                        g.FillRectangle(br, px, py, pw, ph);
                }, pad, Px(12), petScale, pet, PigMood.Happy, 0, true, 1, _settings != null && _settings.NewYearMode);
                g.SmoothingMode = SmoothingMode.AntiAlias;

                int textLeft = pad + PixelPigs.GetLogicalWidth(pet) * petScale + Px(10);

                if (_isInfoOnly)
                {
                    DrawText(g, _infoTitle ?? "PiggyBar", titleFont, fg, new Rectangle(textLeft, Px(14), W - textLeft - pad, Px(26)), StringAlignment.Near, true);
                    DrawText(g, "v" + UpdateChecker.CurrentVersion, pillFont, pal.StudioAccent, new Rectangle(textLeft, Px(40), W - textLeft - pad, Px(18)), StringAlignment.Near, false);

                    Rectangle msgCard = new Rectangle(pad, Px(68), W - pad * 2, Px(68));
                    FillRound(g, msgCard, Px(10), pal.StudioCardBg);
                    DrawRound(g, msgCard, Px(10), Color.FromArgb(34, 255, 255, 255));
                    TextRenderer.DrawText(g, _infoMessage ?? "", subFont,
                        new Rectangle(msgCard.X + Px(12), msgCard.Y + Px(8), msgCard.Width - Px(24), msgCard.Height - Px(16)),
                        fg, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

                    int btnY = H - Px(44);
                    int btnGap = Px(8);
                    int bW = (W - pad * 2 - btnGap) / 2;
                    Rectangle relRc = new Rectangle(pad, btnY, bW, Px(30));
                    Rectangle okRc = new Rectangle(pad + bW + btnGap, btnY, bW, Px(30));

                    DrawBtn(g, relRc, T("Открыть Releases", "Open Releases"), "info_rel", false, pal.StudioAccent, true, btnFont);
                    AddHit(relRc, "info_rel", true, delegate { SystemAudioPower.OpenWindowsSettings(UpdateChecker.ReleasesPageUrl); Close(); });

                    DrawBtn(g, okRc, "OK", "info_ok", true, pal.StudioAccent, true, btnFont);
                    AddHit(okRc, "info_ok", true, delegate { Close(); });
                    return;
                }

                // Update available layout
                string hdrTitle = T("Доступно обновление!", "Update Available!");
                int verPillW = Px(130);
                Rectangle verPill = new Rectangle(W - pad - verPillW, Px(15), verPillW, Px(24));
                DrawText(g, hdrTitle, titleFont, fg, new Rectangle(textLeft, Px(14), verPill.X - textLeft - Px(6), Px(26)), StringAlignment.Near, true);

                FillRound(g, verPill, Px(12), Color.FromArgb(42, pal.Vpn.R, pal.Vpn.G, pal.Vpn.B));
                DrawRound(g, verPill, Px(12), Color.FromArgb(165, pal.Vpn.R, pal.Vpn.G, pal.Vpn.B));
                string verBadge = "v" + UpdateChecker.CurrentVersion + " -> v" + (_info != null ? _info.Version : "");
                DrawText(g, verBadge, pillFont, pal.Vpn, verPill, StringAlignment.Center, true);

                string sub = (_info != null && !string.IsNullOrEmpty(_info.Title))
                    ? _info.Title
                    : T("Новая версия PiggyBar готова к установке.", "A new version of PiggyBar is ready to install.");
                DrawText(g, sub, subFont, subFg, new Rectangle(pad, Px(52), W - pad * 2, Px(20)), StringAlignment.Near, true);

                // Release notes card
                Rectangle notesRc = new Rectangle(pad, Px(78), W - pad * 2, Px(144));
                FillRound(g, notesRc, Px(10), pal.StudioCardBg);
                DrawRound(g, notesRc, Px(10), Color.FromArgb(34, 255, 255, 255));
                string notes = (_info != null && !string.IsNullOrEmpty(_info.Notes))
                    ? _info.Notes
                    : T("• Улучшения стабильности и новые функции.\n• Подробности на странице релиза GitHub.", "• Stability improvements and new features.\n• See full changelog on GitHub Releases.");
                TextRenderer.DrawText(g, notes, notesFont,
                    new Rectangle(notesRc.X + Px(12), notesRc.Y + Px(10), notesRc.Width - Px(24), notesRc.Height - Px(20)),
                    Color.FromArgb(224, 232, 248),
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                // Status / progress strip
                string statusTxt = !string.IsNullOrEmpty(_statusLine)
                    ? _statusLine
                    : T("Перед обновлением автоматически создаётся бэкап.", "Automatic backup is created before replacing PiggyBar.exe.");
                Color statusCol = _statusLine.StartsWith("Error:") || _statusLine.StartsWith("Ошибка:") ? pal.Hot : subFg;
                DrawText(g, statusTxt, notesFont, statusCol, new Rectangle(pad, Px(230), W - pad * 2, Px(20)), StringAlignment.Near, true);

                // Primary buttons row
                int row1Y = Px(256);
                int gap = Px(8);
                int innerW = W - pad * 2;
                int updW = (int)(innerW * 0.56);
                int relW = innerW - updW - gap;

                Rectangle updRc = new Rectangle(pad, row1Y, updW, Px(32));
                string updLabel = _busy
                    ? T("Обновление...", "Updating...")
                    : (UpdateChecker.IsAllowedDownloadUrl(_info != null ? _info.WinZipUrl : "")
                        ? T("Обновить сейчас", "Update Now")
                        : T("Скачать релиз", "Download Release"));
                DrawBtn(g, updRc, updLabel, "btn_update", true, pal.Vpn, !_busy, btnFont);
                AddHit(updRc, "btn_update", !_busy, StartAutoUpdate);

                Rectangle pageRc = new Rectangle(pad + updW + gap, row1Y, relW, Px(32));
                DrawBtn(g, pageRc, T("Страница релиза", "Release Page"), "btn_page", false, pal.StudioAccent, !_busy, btnFont);
                AddHit(pageRc, "btn_page", !_busy, delegate
                {
                    SystemAudioPower.OpenWindowsSettings(_info != null ? _info.HtmlUrl : UpdateChecker.ReleasesPageUrl);
                    Close();
                });

                // Secondary buttons row
                int row2Y = Px(296);
                int halfW = (innerW - gap) / 2;

                Rectangle skipRc = new Rectangle(pad, row2Y, halfW, Px(28));
                string skipLbl = T("Пропустить v", "Skip v") + (_info != null ? _info.Version : "");
                DrawBtn(g, skipRc, skipLbl, "btn_skip", false, Color.FromArgb(148, 160, 186), !_busy, pillFont);
                AddHit(skipRc, "btn_skip", !_busy, delegate
                {
                    if (_settings != null && _info != null)
                    {
                        _settings.SkippedVersion = _info.Version;
                        _settings.Save();
                    }
                    Close();
                });

                Rectangle laterRc = new Rectangle(pad + halfW + gap, row2Y, halfW, Px(28));
                DrawBtn(g, laterRc, T("Позже", "Later"), "btn_later", false, Color.FromArgb(148, 160, 186), !_busy, pillFont);
                AddHit(laterRc, "btn_later", !_busy, delegate { Close(); });
            }
        }

        private void DrawBtn(Graphics g, Rectangle rc, string text, string id, bool primary, Color accent, bool enabled, Font font)
        {
            bool hov = enabled && (_hoverId == id);
            Color bg = primary
                ? Color.FromArgb(enabled ? (hov ? 110 : 78) : 34, accent.R, accent.G, accent.B)
                : Color.FromArgb(hov ? 52 : 28, 255, 255, 255);
            Color bd = primary
                ? Color.FromArgb(enabled ? 205 : 80, accent.R, accent.G, accent.B)
                : Color.FromArgb(hov ? 82 : 36, 255, 255, 255);
            Color fg = !enabled ? Color.FromArgb(128, 138, 158)
                : (primary ? Color.White : Color.FromArgb(224, 232, 248));

            FillRound(g, rc, Px(8), bg);
            DrawRound(g, rc, Px(8), bd);
            DrawText(g, text, font, fg, rc, StringAlignment.Center, true);
        }

        private static void DrawText(Graphics g, string text, Font f, Color c, Rectangle rc, StringAlignment align, bool ellipsis)
        {
            if (string.IsNullOrEmpty(text) || rc.Width <= 0 || rc.Height <= 0) return;
            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            if (ellipsis) flags |= TextFormatFlags.EndEllipsis;
            if (align == StringAlignment.Center) flags |= TextFormatFlags.HorizontalCenter;
            else if (align == StringAlignment.Far) flags |= TextFormatFlags.Right;
            else flags |= TextFormatFlags.Left;
            TextRenderer.DrawText(g, text, f, rc, c, flags);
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
