using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.Win32;

namespace FlipClockApp
{
    public class Settings
    {
        public string Theme = "dark";    // ThemeKeys 中的一个键
        public string ThemeColor = "";   // 自定义主题色 6 位 hex（留空 = 用上面的命名主题）
        public bool ThemeDark = false;   // 自定义主题的底色：true 深色底 / false 浅色底
        public bool Topmost = true;      // 窗口是否总在最前（置顶）
        public bool AutoHide = false;    // 鼠标悬停到时钟周围时自动隐藏
        public List<string> FavoriteColors = new List<string>(); // 收藏的主题色（快捷选择），6 位 hex，最多 8 个
        public int Opacity = 92;         // 30..100，普通窗口用
        public int SaverOpacity = 70;    // 5..100，屏保模式单独使用
        public string Size = "medium";   // SizeKeys 中的一个键，见下方表
        public string SaverSize = "large"; // 屏保单独的尺寸档（SizeKeys 中的一个键）
        public bool ShowSeconds = false;
        public bool ShowDate = true;
        public bool Flip = true;         // 翻页动画：关掉后数字直接切换
        public double PosX = 0.5;        // normalized centre inside the working area
        public double PosY = 0.5;
        public bool ClickThrough = false;
        public int IdleFullscreenMinutes = 0;
        public bool StartWithWindows = false;
        public bool AllScreens = false;
        public int Margin = 24;          // minimum safe margin in pixels

        // 尺寸档位：键 / 中文名 / 牌面高度占屏幕高度的比例（按此顺序出现在菜单与下拉框里）
        public static readonly string[] SizeKeys = { "xxs", "xs", "tiny", "small", "msmall", "medium", "large", "xl" };
        public static readonly string[] SizeLabels = { "极小", "迷你", "很小", "小", "中小", "中", "大", "特大" };
        public static readonly double[] SizeFractions = { 0.07, 0.10, 0.13, 0.18, 0.22, 0.26, 0.36, 0.46 };

        // 配色：键 / 菜单与下拉框里的中文名
        public static readonly string[] ThemeKeys = { "night", "dark", "light", "mist" };
        public static readonly string[] ThemeLabels = { "夜航（深）", "墨黑（深）", "纸白（浅）", "雾蓝（浅）" };

        public static Settings Current;
        private static string _path;
        private static bool _resolved;

        public static event EventHandler Changed;

        public static string AppDir()
        {
            string loc = typeof(Settings).Assembly.Location;
            if (!string.IsNullOrEmpty(loc)) return Path.GetDirectoryName(loc);
            return AppDomain.CurrentDomain.BaseDirectory;
        }

        public static string ConfigPath()
        {
            if (_resolved) return _path;
            _resolved = true;
            string dir = AppDir();
            if (IsReleaseInstall())
            {
                string root = StableDataDir();
                try { Directory.CreateDirectory(root); } catch { }
                _path = Path.Combine(root, "FlipClock.ini");
                if (!File.Exists(_path)) TryImportLegacyReleaseConfig();
                if (CanWrite(root)) return _path;
            }
            if (CanWrite(dir))
            {
                _path = Path.Combine(dir, "FlipClock.ini");
                return _path;
            }
            string alt = StableDataDir();
            try { Directory.CreateDirectory(alt); } catch { }
            _path = Path.Combine(alt, "FlipClock.ini");
            return _path;
        }

        /// <summary>发布版（安装版）的稳定数据目录：%LOCALAPPDATA%\FlipClock。预览版仍用 exe 同目录 ini。</summary>
        public static string StableDataDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FlipClock");
        }

        /// <summary>发布版判断：注册表 Uninstall\FlipClock\InstallLocation == 当前 exe 目录；或安装目录里存在 uninstall.exe。</summary>
        public static bool IsReleaseInstall()
        {
            try
            {
                string dir = Path.GetFullPath(AppDir()).TrimEnd('\\');
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Uninstall\FlipClock", false))
                {
                    if (k != null)
                    {
                        string loc = k.GetValue("InstallLocation") as string;
                        if (!string.IsNullOrEmpty(loc) &&
                            string.Equals(Path.GetFullPath(loc).TrimEnd('\\'), dir, StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
                return File.Exists(Path.Combine(dir, "uninstall.exe"));
            }
            catch { return false; }
        }

        /// <summary>纯函数版本（自检用）：按目录规则算出配置路径；不影响运行中的 ConfigPath 缓存。</summary>
        public static string ResolveConfigPath(string appDir, string installLocation, string localAppData, bool uninstallerExists)
        {
            bool release = uninstallerExists;
            if (!release && !string.IsNullOrEmpty(installLocation))
            {
                try
                {
                    release = string.Equals(Path.GetFullPath(appDir).TrimEnd('\\'), Path.GetFullPath(installLocation).TrimEnd('\\'),
                        StringComparison.OrdinalIgnoreCase);
                }
                catch { }
            }
            if (release) return Path.Combine(localAppData, "FlipClock", "FlipClock.ini");
            return Path.Combine(appDir, "FlipClock.ini");
        }

        private static void TryImportLegacyReleaseConfig()
        {
            List<string> candidates = new List<string>();
            candidates.Add(Path.Combine(AppDir(), "FlipClock.ini"));
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\FlipClock\Setup", false))
                {
                    if (k != null)
                    {
                        string prev = k.GetValue("PrevInstallLocation") as string;
                        if (!string.IsNullOrEmpty(prev)) candidates.Add(Path.Combine(prev, "FlipClock.ini"));
                    }
                }
            }
            catch { }
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Uninstall\FlipClock", false))
                {
                    if (k != null)
                    {
                        string loc = k.GetValue("InstallLocation") as string;
                        if (!string.IsNullOrEmpty(loc)) candidates.Add(Path.Combine(loc, "FlipClock.ini"));
                    }
                }
            }
            catch { }
            foreach (string c in candidates)
            {
                try
                {
                    if (!File.Exists(c)) continue;
                    if (string.Equals(Path.GetFullPath(c), Path.GetFullPath(_path), StringComparison.OrdinalIgnoreCase)) continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(_path));
                    File.Copy(c, _path, false);
                    LogPaths("imported from " + c);
                    BackupFile(_path);
                    return;
                }
                catch { }
            }
            LogPaths("no legacy config; defaults");
        }

        public static string BackupDir()
        {
            return Path.Combine(StableDataDir(), "backups");
        }

        /// <summary>把当前配置复制到 backups\FlipClock-yyyyMMdd-HHmmss.ini，返回新文件路径（失败返回 null）。</summary>
        public static string BackupFile(string source)
        {
            return BackupFileTo(BackupDir(), source);
        }

        /// <summary>备份到指定目录并按保留 10 份清理（自检用，生产走 BackupFile）。</summary>
        public static string BackupFileTo(string dir, string source)
        {
            try
            {
                if (string.IsNullOrEmpty(source) || !File.Exists(source)) return null;
                Directory.CreateDirectory(dir);
                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                string dest = Path.Combine(dir, "FlipClock-" + stamp + ".ini");
                int n = 1;
                while (File.Exists(dest)) { dest = Path.Combine(dir, "FlipClock-" + stamp + "-" + n + ".ini"); n++; }
                File.Copy(source, dest, false);
                PruneBackupsIn(dir, 10);
                return dest;
            }
            catch { return null; }
        }

        public static void PruneBackupsIn(string dir, int keep)
        {
            try
            {
                string[] files = Directory.GetFiles(dir, "FlipClock-*.ini");
                Array.Sort(files, StringComparer.Ordinal);
                for (int i = 0; i < files.Length - keep; i++)
                {
                    try { File.Delete(files[i]); } catch { }
                }
            }
            catch { }
        }

        /// <summary>发布版每天留一份快照（最多 10 份）。</summary>
        public static void EnsureDailyBackup()
        {
            try
            {
                if (!IsReleaseInstall()) return;
                string path = ConfigPath();
                if (!File.Exists(path)) return;
                Directory.CreateDirectory(BackupDir());
                string prefix = "FlipClock-" + DateTime.Now.ToString("yyyyMMdd");
                foreach (string f in Directory.GetFiles(BackupDir(), "FlipClock-*.ini"))
                {
                    if (Path.GetFileName(f).StartsWith(prefix)) return;
                }
                BackupFile(path);
            }
            catch { }
        }

        /// <summary>启动诊断：记录 mode / exe 目录 / 配置路径 / 来源。</summary>
        public static void LogPaths(string note)
        {
            try
            {
                string logDir = Path.Combine(StableDataDir(), "logs");
                Directory.CreateDirectory(logDir);
                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " mode=" + (IsReleaseInstall() ? "release" : "preview")
                    + " exe=" + AppDir() + " config=" + ConfigPath() + " " + (note ?? "") + "\r\n";
                File.AppendAllText(Path.Combine(logDir, "paths.log"), line, new System.Text.UTF8Encoding(false));
            }
            catch { }
        }

        private static bool CanWrite(string dir)
        {
            try
            {
                string probe = Path.Combine(dir, ".write-probe");
                File.WriteAllText(probe, "1");
                File.Delete(probe);
                return true;
            }
            catch { return false; }
        }

        public static Settings Load()
        {
            Settings s = new Settings();
            s.LoadFrom(ConfigPath());
            EnsureDailyBackup();
            return s;
        }

        public void LoadFrom(string path)
        {
            if (!File.Exists(path)) return;
            string[] lines;
            try { lines = File.ReadAllLines(path); }
            catch { return; }
            bool hasCfgVer = false;
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                string v = line.Substring(eq + 1).Trim();
                switch (k)
                {
                    case "theme": if (Array.IndexOf(ThemeKeys, v) >= 0) Theme = v; break;
                    case "themecolor":
                        if (v.Length == 0) ThemeColor = "";
                        else { string h = NormalizeHex(v); if (h != null) ThemeColor = h; }
                        break;
                    case "themedark": ThemeDark = ParseBool(v, ThemeDark); break;
                    case "autohide": AutoHide = ParseBool(v, AutoHide); break;
                    case "topmost": Topmost = ParseBool(v, Topmost); break;
                    case "favcolors":
                        FavoriteColors.Clear();
                        foreach (string part in v.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            string hx = NormalizeHex(part.Trim());
                            if (hx != null && !FavoriteColors.Contains(hx) && FavoriteColors.Count < 8) FavoriteColors.Add(hx);
                        }
                        break;
                    case "cfgver": hasCfgVer = true; break;
                    case "opacity": Opacity = ClampInt(ParseInt(v, Opacity), 30, 100); break;
                    case "saveropacity": SaverOpacity = ClampInt(ParseInt(v, SaverOpacity), 5, 100); break;
                    case "size": if (Array.IndexOf(SizeKeys, v) >= 0) Size = v; break;
                    case "saversize": if (Array.IndexOf(SizeKeys, v) >= 0) SaverSize = v; break;
                    case "showseconds": ShowSeconds = ParseBool(v, ShowSeconds); break;
                    case "showdate": ShowDate = ParseBool(v, ShowDate); break;
                    case "flip": Flip = ParseBool(v, Flip); break;
                    case "posx": PosX = ClampDouble(ParseDouble(v, PosX), 0, 1); break;
                    case "posy": PosY = ClampDouble(ParseDouble(v, PosY), 0, 1); break;
                    case "clickthrough": ClickThrough = ParseBool(v, ClickThrough); break;
                    case "idlefullscreen": IdleFullscreenMinutes = ClampInt(ParseInt(v, IdleFullscreenMinutes), 0, 240); break;
                    case "startwithwindows": StartWithWindows = ParseBool(v, StartWithWindows); break;
                    case "allscreens": AllScreens = ParseBool(v, AllScreens); break;
                    case "margin": Margin = ClampInt(ParseInt(v, Margin), 0, 400); break;
                }
            }
            // 旧版 pos 是「窗口中心占屏比」；v2 起改成锚点（0=贴边距 / .5=居中 / 1=贴另一侧）
            if (!hasCfgVer)
            {
                try { BackupFile(path); } catch { }   // 迁移前先留一份备份
                PosX = LegacyPosToAnchor(PosX);
                PosY = LegacyPosToAnchor(PosY);
            }
        }

        public void Save()
        {
            string dir = Path.GetDirectoryName(ConfigPath());
            try { if (!Directory.Exists(dir)) Directory.CreateDirectory(dir); } catch { }
            List<string> lines = new List<string>();
            lines.Add("# FlipClock 配置（预览版与 exe 同目录；发布版在 %LOCALAPPDATA%\\FlipClock）");
            lines.Add("theme=" + Theme);
            lines.Add("themecolor=" + ThemeColor);
            lines.Add("themedark=" + (ThemeDark ? "1" : "0"));
            lines.Add("autohide=" + (AutoHide ? "1" : "0"));
            lines.Add("topmost=" + (Topmost ? "1" : "0"));
            lines.Add("favcolors=" + string.Join(",", FavoriteColors.ToArray()));
            lines.Add("cfgver=2");
            lines.Add("opacity=" + Opacity.ToString(CultureInfo.InvariantCulture));
            lines.Add("saveropacity=" + SaverOpacity.ToString(CultureInfo.InvariantCulture));
            lines.Add("size=" + Size);
            lines.Add("saversize=" + SaverSize);
            lines.Add("showseconds=" + (ShowSeconds ? "1" : "0"));
            lines.Add("showdate=" + (ShowDate ? "1" : "0"));
            lines.Add("flip=" + (Flip ? "1" : "0"));
            lines.Add("posx=" + PosX.ToString("0.####", CultureInfo.InvariantCulture));
            lines.Add("posy=" + PosY.ToString("0.####", CultureInfo.InvariantCulture));
            lines.Add("clickthrough=" + (ClickThrough ? "1" : "0"));
            lines.Add("idlefullscreen=" + IdleFullscreenMinutes.ToString(CultureInfo.InvariantCulture));
            lines.Add("startwithwindows=" + (StartWithWindows ? "1" : "0"));
            lines.Add("allscreens=" + (AllScreens ? "1" : "0"));
            lines.Add("margin=" + Margin.ToString(CultureInfo.InvariantCulture));
            try { File.WriteAllLines(ConfigPath(), lines.ToArray(), new System.Text.UTF8Encoding(false)); }
            catch { }
        }

        public void NotifyChanged()
        {
            Save();
            NotifyLive();
        }

        /// <summary>Pushes the change to listeners without touching the ini file (used while dragging).</summary>
        public void NotifyLive()
        {
            EventHandler h = Changed;
            if (h != null) h(this, EventArgs.Empty);
        }

        public void ResetToDefaults()
        {
            Theme = "dark";
            ThemeColor = "";
            ThemeDark = false;
            Topmost = true;
            AutoHide = false;
            FavoriteColors.Clear();
            Opacity = 92;
            SaverOpacity = 70;
            Size = "medium";
            SaverSize = "large";
            ShowSeconds = false;
            ShowDate = true;
            Flip = true;
            PosX = 0.5;
            PosY = 0.5;
            ClickThrough = false;
            IdleFullscreenMinutes = 0;
            StartWithWindows = false;
            AllScreens = false;
            Margin = 24;
        }

        private static int ParseInt(string v, int fallback)
        {
            int n;
            if (int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return n;
            return fallback;
        }

        private static double ParseDouble(string v, double fallback)
        {
            v = v.Replace(',', '.');
            double d;
            if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return d;
            return fallback;
        }

        private static bool ParseBool(string v, bool fallback)
        {
            v = v.ToLowerInvariant();
            if (v == "1" || v == "true" || v == "yes" || v == "on") return true;
            if (v == "0" || v == "false" || v == "no" || v == "off") return false;
            return fallback;
        }

        /// <summary>Accepts "5A97D0" / "#5A97D0"; returns upper-case hex or null.</summary>
        public static string NormalizeHex(string v)
        {
            if (string.IsNullOrEmpty(v)) return null;
            string s = v.Trim();
            if (s.StartsWith("#")) s = s.Substring(1);
            if (s.Length != 6) return null;
            for (int i = 0; i < 6; i++)
            {
                char c = s[i];
                bool ok = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!ok) return null;
            }
            return s.ToUpperInvariant();
        }

        private static double LegacyPosToAnchor(double v)
        {
            if (v < 0.25) return 0.0;
            if (v > 0.75) return 1.0;
            if (Math.Abs(v - 0.5) < 0.1) return 0.5;
            return v;
        }

        public static int ClampInt(int v, int lo, int hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        public static double ClampDouble(double v, double lo, double hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }
    }
}
