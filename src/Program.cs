using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace FlipClockApp
{
    internal static class Startup
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "FlipClock";

        public static void Set(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    if (on)
                    {
                        string exe = Path.Combine(Settings.AppDir(), "FlipClock.exe");
                        k.SetValue(ValueName, "\"" + exe + "\"");
                    }
                    else
                    {
                        if (k.GetValue(ValueName) != null) k.DeleteValue(ValueName, false);
                    }
                }
            }
            catch { }
        }

        public static bool Get()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    if (k == null) return false;
                    return k.GetValue(ValueName) != null;
                }
            }
            catch { return false; }
        }
    }

    internal static class ScreenSaver
    {
        private const string DesktopKey = @"Control Panel\Desktop";

        public static string Current()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(DesktopKey, false))
                {
                    if (k == null) return "";
                    object v = k.GetValue("SCRNSAVE.EXE");
                    return v == null ? "" : v.ToString();
                }
            }
            catch { return ""; }
        }

        private static string BackupPath()
        {
            return Path.Combine(Settings.AppDir(), "screensaver-backup.txt");
        }

        public static bool Register(out string msg)
        {
            string scr = Path.Combine(Settings.AppDir(), "FlipClock.scr");
            if (!File.Exists(scr))
            {
                msg = "未找到 " + scr + "\r\n请先用 build.ps1 编译并生成 .scr 文件。";
                return false;
            }
            try
            {
                if (!File.Exists(BackupPath()))
                {
                    string old = Current();
                    File.WriteAllText(BackupPath(), old.Length == 0 ? "(none)\r\n" : old + "\r\n");
                }
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(DesktopKey, true))
                {
                    if (k == null) { msg = "无法打开注册表项 HKCU\\Control Panel\\Desktop。"; return false; }
                    k.SetValue("SCRNSAVE.EXE", scr);
                }
                msg = "已注册系统屏保：\r\n" + scr +
                    "\r\n\r\n可在 Windows「设置 → 个性化 → 锁屏界面 → 屏幕保护程序」中确认，并在那里设置等待时间。";
                return true;
            }
            catch (Exception ex)
            {
                msg = "写注册表失败：" + ex.Message;
                return false;
            }
        }

        public static bool Restore(out string msg)
        {
            try
            {
                string backup = BackupPath();
                string old = File.Exists(backup) ? File.ReadAllText(backup).Trim() : "";
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(DesktopKey, true))
                {
                    if (k == null) { msg = "无法打开注册表项。"; return false; }
                    if (old.Length == 0 || old == "(none)") k.DeleteValue("SCRNSAVE.EXE", false);
                    else k.SetValue("SCRNSAVE.EXE", old);
                }
                msg = (old.Length == 0 || old == "(none)")
                    ? "已清除系统屏保设置。"
                    : "已还原为原来的屏保：\r\n" + old;
                return true;
            }
            catch (Exception ex)
            {
                msg = "还原失败：" + ex.Message;
                return false;
            }
        }
    }

    internal static class SaverLauncher
    {
        /// <summary>软件内按钮「立即运行屏保」：另起一个本进程的 /s 实例来跑全屏屏保。</summary>
        public static void Launch()
        {
            try
            {
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                psi.FileName = System.Windows.Forms.Application.ExecutablePath;
                psi.Arguments = "/s";
                psi.UseShellExecute = false;
                System.Diagnostics.Process.Start(psi);
            }
            catch { }
        }
    }

    internal static class Program
    {
        public static bool DumpGeometry;

        private static void CrashLog(object ex)
        {
            try
            {
                System.IO.File.AppendAllText(System.IO.Path.Combine(Settings.AppDir(), "crash.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + ex + "\r\n\r\n",
                    new System.Text.UTF8Encoding(false));
            }
            catch { }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                CrashLog(e.ExceptionObject);
            };

            bool selftest = false;
            bool settingsMode = false;
            bool register = false;
            bool restore = false;
            bool saverRun = false;
            bool saverPreview = false;
            IntPtr previewParent = IntPtr.Zero;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i].Trim();
                string low = a.ToLowerInvariant();

                if (low == "/s" || low == "-s" || low == "--screensaver") saverRun = true;
                else if (low.StartsWith("/c") || low == "--settings" || low == "-c") settingsMode = true;
                else if (low.StartsWith("/p"))
                {
                    saverPreview = true;
                    string num = a.Length > 2 ? a.Substring(2).TrimStart(':').Trim() : "";
                    if (num.Length == 0 && i + 1 < args.Length) { num = args[i + 1]; i++; }
                    long h;
                    if (long.TryParse(num, out h)) previewParent = new IntPtr(h);
                }
                else if (low == "--selftest") selftest = true;
                else if (low == "--dump") DumpGeometry = true;
                else if (low == "--register") register = true;
                else if (low == "--restore-screensaver") restore = true;
            }

            // 屏保预览窗在旧式「屏幕保护程序设置」对话框里是子窗口；预览进程用未感知 DPI 的原生尺寸坐标。
            string aware = null;
            for (int i = 0; i < args.Length; i++)
            {
                string a0 = args[i].Trim();
                if (a0.ToLowerInvariant().StartsWith("--aware=")) aware = a0.Substring(8).Trim();
            }
            if (saverPreview && previewParent != IntPtr.Zero)
            {
                try { Native.SetProcessDpiAwareness(0); } catch { }
            }
            else if (aware == "0" || aware == "1" || aware == "2")
            {
                try { Native.SetProcessDpiAwareness(int.Parse(aware)); } catch { }
            }
            else
            {
                Native.EnableDpi();
            }

            Settings.Current = Settings.Load();
            try { Settings.LogPaths("startup"); } catch { }

            if (selftest) return SelfTest.Run();

            if (register)
            {
                string msg;
                ScreenSaver.Register(out msg);
                System.Windows.MessageBox.Show(msg, "FlipClock · 注册屏保");
                return 0;
            }
            if (restore)
            {
                string msg;
                ScreenSaver.Restore(out msg);
                System.Windows.MessageBox.Show(msg, "FlipClock · 还原屏保");
                return 0;
            }

            Application app = new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            app.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e)
            {
                CrashLog(e.Exception);
                e.Handled = true;
            };

            if (settingsMode)
            {
                SettingsWindow sw = new SettingsWindow(true);
                app.Run(sw);
                return 0;
            }

            if (saverRun)
            {
                double scale = 1.0;
                try
                {
                    double pxW = System.Windows.Forms.Screen.PrimaryScreen.Bounds.Width;
                    scale = pxW > 0 ? SystemParameters.PrimaryScreenWidth / pxW : 1.0;
                }
                catch { }
                System.Drawing.Rectangle px = System.Windows.Forms.SystemInformation.VirtualScreen;
                Rect dip = new Rect(px.X * scale, px.Y * scale, px.Width * scale, px.Height * scale);
                SaverWindow saver = new SaverWindow(dip, px, true, IntPtr.Zero);
                app.Run(saver);
                return 0;
            }

            if (saverPreview && previewParent != IntPtr.Zero)
            {
                Native.RECT rc;
                Native.GetClientRect(previewParent, out rc);
                SaverWindow preview = new SaverWindow(new Rect(0, 0, Math.Max(1, rc.Width), Math.Max(1, rc.Height)),
                    new System.Drawing.Rectangle(0, 0, 0, 0), false, previewParent);
                app.Run(preview);
                return 0;
            }

            // 单实例：同一时间只允许一个 FlipClock 时钟窗口（防止桌面快捷方式/安装版同时启动出两个窗口、两个快捷面板）
            // --dump 是诊断模式，不参与单实例限制
            if (!DumpGeometry)
            {
                bool createdNew;
                Mutex single = new Mutex(true, "Local\\FlipClock.SingleInstance", out createdNew);
                if (!createdNew)
                {
                    MessageBox.Show("FlipClock 已经在运行了。\n\n请看托盘图标。\n若刚安装了新版，请先从托盘退出旧版，再启动新版。", "FlipClock");
                    return 0;
                }
                app.Run(new ClockWindow());
                GC.KeepAlive(single);
                return 0;
            }

            app.Run(new ClockWindow());
            return 0;
        }
    }

    internal static class SelfTest
    {
        public static int Run()
        {
            string dir = Path.Combine(Settings.AppDir(), "selftest");
            try { Directory.CreateDirectory(dir); }
            catch { dir = Path.Combine(Path.GetTempPath(), "flipclock-selftest"); try { Directory.CreateDirectory(dir); } catch { } }

            List<string> log = new List<string>();
            int fails = 0;
            string date = "2026.11.29 · 星期日";

            // 1. static previews：4 配色 × (时分 / 时分秒)
            for (int ti = 0; ti < Settings.ThemeKeys.Length; ti++)
            {
                string themeKey = Settings.ThemeKeys[ti];
                Settings t1 = new Settings();
                t1.Theme = themeKey;
                Shot(Path.Combine(dir, "preview_" + themeKey + "_hhmm.png"), 1200, 420, Make(9, 41, 7), t1, date);
                Settings t2 = new Settings();
                t2.Theme = themeKey;
                t2.ShowSeconds = true;
                Shot(Path.Combine(dir, "preview_" + themeKey + "_hhmmss.png"), 1700, 420, Make(9, 41, 37), t2, date);
            }
            log.Add("[ok] 预览图已生成：" + dir);

            try
            {
                MakeLookbook(Path.Combine(dir, "lookbook.png"));
                log.Add("[ok] 配色 lookbook：" + Path.Combine(dir, "lookbook.png"));
            }
            catch (Exception ex) { log.Add("[warn] lookbook 失败：" + ex.Message); }

            // 2. flip strip
            try
            {
                string flipPath = Path.Combine(dir, "preview_flip_strip.png");
                double[] states = { 0.0, 0.15, 0.30, 0.45, 0.50, 0.62, 0.80, 1.0 };
                int fw = 440, fh = 190;
                Settings s = new Settings();
                s.Theme = "dark";
                PaintPng(flipPath, fw * states.Length, fh, delegate(DrawingContext dc)
                {
                    ClockTheme th = ClockTheme.Resolve(s);
                    for (int i = 0; i < states.Length; i++)
                    {
                        CardAnim[] c = Make(9, 41, 7);
                        c[3].Flip(1, 2, 0);
                        c[3].P = states[i];
                        Rect cell = new Rect(i * fw, 0, fw, fh);
                        dc.DrawRectangle(ThemeUtil.Brush(th.Back), null, cell);
                        ClockPainter.PaintContent(dc, cell, c, false, false, "", s, 0);
                        dc.DrawLine(new Pen(ThemeUtil.Brush(Color.FromRgb(70, 82, 96)), 1), new Point(i * fw, 0), new Point(i * fw, fh));
                    }
                });
                log.Add("[ok] 翻页动画序列已生成：" + flipPath);
            }
            catch (Exception ex) { log.Add("[warn] 翻页条失败：" + ex.Message); }

            // 2b. settings window screenshot
            try
            {
                SettingsWindow sw = new SettingsWindow(false);
                sw.WindowStartupLocation = WindowStartupLocation.Manual;
                sw.Left = -3000;
                sw.Top = -300;
                sw.Show();
                for (int k = 0; k < 40; k++) { DoEvents(); System.Threading.Thread.Sleep(10); }
                sw.UpdateLayout();
                RenderTargetBitmap rtb = new RenderTargetBitmap(Math.Max(1, (int)Math.Ceiling(sw.ActualWidth)),
                    Math.Max(1, (int)Math.Ceiling(sw.ActualHeight)), 96, 96, PixelFormats.Pbgra32);
                rtb.Render(sw);
                SavePng(rtb, Path.Combine(dir, "settings_ui.png"));
                sw.Close();
                DoEvents();
                log.Add("[ok] 设置窗截图：" + Path.Combine(dir, "settings_ui.png"));
            }
            catch (Exception ex) { log.Add("[warn] 设置窗截图失败：" + ex.Message); }

            // 2c. custom colour themes (from the 8x8 palette) + palette page screenshot
            try
            {
                Settings c1 = new Settings();
                c1.ThemeColor = "5A97D0";
                c1.ThemeDark = false;
                c1.ShowSeconds = true;
                Shot(Path.Combine(dir, "theme_custom_light.png"), 1700, 420, Make(9, 41, 37), c1, date);
                Settings c2 = new Settings();
                c2.ThemeColor = "5E379D";
                c2.ThemeDark = true;
                c2.ShowSeconds = true;
                Shot(Path.Combine(dir, "theme_custom_dark.png"), 1700, 420, Make(9, 41, 37), c2, date);
                log.Add("[ok] 自定义主题预览（#5A97D0 浅底 / #5E379D 深底）");
            }
            catch (Exception ex) { log.Add("[warn] 自定义主题预览失败：" + ex.Message); }

            try
            {
                string oldColor = Settings.Current.ThemeColor;
                bool oldDark = Settings.Current.ThemeDark;
                Settings.Current.ThemeColor = "5A97D0";
                Settings.Current.ThemeDark = false;
                try
                {
                    PaletteWindow pw = new PaletteWindow();
                    pw.WindowStartupLocation = WindowStartupLocation.Manual;
                    pw.Left = -3000;
                    pw.Top = -100;
                    pw.Show();
                    for (int k = 0; k < 40; k++) { DoEvents(); System.Threading.Thread.Sleep(10); }
                    pw.UpdateLayout();
                    RenderTargetBitmap prtb = new RenderTargetBitmap(Math.Max(1, (int)Math.Ceiling(pw.ActualWidth)),
                        Math.Max(1, (int)Math.Ceiling(pw.ActualHeight)), 96, 96, PixelFormats.Pbgra32);
                    prtb.Render(pw);
                    SavePng(prtb, Path.Combine(dir, "palette_ui.png"));
                    pw.Close();
                    DoEvents();
                }
                finally
                {
                    Settings.Current.ThemeColor = oldColor;
                    Settings.Current.ThemeDark = oldDark;
                }
                log.Add("[ok] 主题色模板页截图：" + Path.Combine(dir, "palette_ui.png"));
            }
            catch (Exception ex) { log.Add("[warn] 主题色模板页截图失败：" + ex.Message); }

            try
            {
                QuickPanel qp = new QuickPanel(null);
                qp.WindowStartupLocation = WindowStartupLocation.Manual;
                qp.Left = -3000;
                qp.Top = -100;
                qp.Show();
                for (int k = 0; k < 30; k++) { DoEvents(); System.Threading.Thread.Sleep(10); }
                qp.UpdateLayout();
                RenderTargetBitmap qrtb = new RenderTargetBitmap(Math.Max(1, (int)Math.Ceiling(qp.ActualWidth)),
                    Math.Max(1, (int)Math.Ceiling(qp.ActualHeight)), 96, 96, PixelFormats.Pbgra32);
                qrtb.Render(qp);
                SavePng(qrtb, Path.Combine(dir, "quickpanel_ui.png"));
                qp.Close();
                DoEvents();
                log.Add("[ok] 快捷面板截图：" + Path.Combine(dir, "quickpanel_ui.png"));
            }
            catch (Exception ex) { log.Add("[warn] 快捷面板截图失败：" + ex.Message); }

            bool colorsOk = PaletteWindow.Colors.Length == 64 && new HashSet<string>(PaletteWindow.Colors).Count == 64;
            log.Add((colorsOk ? "[pass]" : "[FAIL]") + " 主题色模板：8×8 = 64 个不重复色块（实际 " + PaletteWindow.Colors.Length + " 个 / 去重 " + new HashSet<string>(PaletteWindow.Colors).Count + "）");
            if (!colorsOk) fails++;

            // 3. flip maths
            CardAnim anim = new CardAnim();
            anim.Flip(1, 2, 1000);
            anim.Advance(1210);
            bool mid = Math.Abs(anim.P - 0.5) < 0.001;
            log.Add((mid ? "[pass]" : "[FAIL]") + " 翻页进度 210/420ms = 0.5（实际 " + anim.P.ToString("0.###") + "）");
            if (!mid) fails++;
            anim.Advance(1500);
            bool done = !anim.Active && anim.P == 1.0 && anim.From == 2;
            log.Add((done ? "[pass]" : "[FAIL]") + " 翻页结束后停在目标数字");
            if (!done) fails++;

            // 3b. 翻片角度：smoothstep → θ；0°/45°/90°/135°/180° 关于 p=.5 对称
            try
            {
                double a0 = ClockPainter.FlipAngleDegreesForTest(0);
                double a25 = ClockPainter.FlipAngleDegreesForTest(0.25);
                double a50 = ClockPainter.FlipAngleDegreesForTest(0.5);
                double a75 = ClockPainter.FlipAngleDegreesForTest(0.75);
                double a100 = ClockPainter.FlipAngleDegreesForTest(1.0);
                bool easeOk = Math.Abs(a0) < 0.001 && a25 > 1 && a25 < 90 && Math.Abs(a50 - 90) < 0.001
                    && a75 > 90 && a75 < 179 && Math.Abs(a100 - 180) < 0.001
                    && Math.Abs((a25 + a75) - 180.0) < 0.001;
                log.Add((easeOk ? "[pass]" : "[FAIL]") + " 翻片角度：p=.25→" + a25.ToString("0.0") + "° / .5→90° / .75→"
                    + a75.ToString("0.0") + "°（smoothstep，上下对称）");
                if (!easeOk) fails++;
            }
            catch (Exception ex) { log.Add("[warn] 翻片角度检查异常：" + ex.Message); }

            log.Add((!ClockPainter.FlipAnimationEnabled ? "[pass]" : "[FAIL]") + " 翻页动画已停用：数字直接切换（动画代码保留）");
            if (ClockPainter.FlipAnimationEnabled) fails++;

            // 3c. 配置路径：发布版 → %LOCALAPPDATA%\FlipClock\FlipClock.ini；预览版 → exe 同目录
            try
            {
                string appD = "C:\\Apps\\FlipClock";
                string localD = "C:\\Users\\Test\\AppData\\Local";
                string rel = Settings.ResolveConfigPath(appD, appD + "\\", localD, false);
                string pre = Settings.ResolveConfigPath(appD, "D:\\Elsewhere", localD, false);
                string rel2 = Settings.ResolveConfigPath(appD, null, localD, true);
                bool pathOk = string.Equals(rel, Path.Combine(localD, "FlipClock", "FlipClock.ini"), StringComparison.OrdinalIgnoreCase)
                    && string.Equals(pre, Path.Combine(appD, "FlipClock.ini"), StringComparison.OrdinalIgnoreCase)
                    && string.Equals(rel2, Path.Combine(localD, "FlipClock", "FlipClock.ini"), StringComparison.OrdinalIgnoreCase);
                log.Add((pathOk ? "[pass]" : "[FAIL]") + " 配置路径：发布版→%LOCALAPPDATA%\\FlipClock\\FlipClock.ini，预览版→exe 同目录");
                if (!pathOk) fails++;
            }
            catch (Exception ex) { log.Add("[warn] 配置路径检查异常：" + ex.Message); }

            // 3d. 备份：BackupFileTo 写入成功；保留最近 10 份
            try
            {
                string bdir = Path.Combine(Path.GetTempPath(), "flipclock-backup-test-" + System.Diagnostics.Process.GetCurrentProcess().Id);
                try { if (Directory.Exists(bdir)) Directory.Delete(bdir, true); } catch { }
                Directory.CreateDirectory(bdir);
                string src = Path.Combine(bdir, "src.ini");
                File.WriteAllText(src, "posx=0.5\r\nposy=0\r\n");
                string b1 = Settings.BackupFileTo(bdir, src);
                bool bOk = b1 != null && File.Exists(b1);
                for (int i = 0; i < 12; i++)
                    File.WriteAllText(Path.Combine(bdir, "FlipClock-2020010" + (i / 10) + "-0000" + (i % 10) + ".ini"), "x");
                Settings.PruneBackupsIn(bdir, 10);
                string[] left = Directory.GetFiles(bdir, "FlipClock-*.ini");
                bool pruneOk = left.Length == 10;
                log.Add(((bOk && pruneOk) ? "[pass]" : "[FAIL]") + " 配置备份：写入成功 + 只保留最近 10 份（剩 " + left.Length + "）");
                if (!(bOk && pruneOk)) fails++;
                try { Directory.Delete(bdir, true); } catch { }
            }
            catch (Exception ex) { log.Add("[warn] 备份检查异常：" + ex.Message); }

            // 4. placement clamps (DIP)
            Rect[] areas = new Rect[]
            {
                new Rect(0, 0, 1920, 1040),
                new Rect(0, 0, 3840, 2120),
                new Rect(0, 0, 3840, 2160),
                new Rect(0, 0, 1366, 728),
                new Rect(-1920, 0, 1920, 1040)
            };
            double[][] normals = new double[][]
            {
                new double[] { 0, 0 }, new double[] { 1, 1 }, new double[] { 0.5, 0.5 },
                new double[] { 1, 0 }, new double[] { 0, 1 }, new double[] { 0.9, 0.88 }
            };
            int placeFails = 0;
            foreach (Rect area in areas)
            {
                foreach (double[] n in normals)
                {
                    foreach (string size in Settings.SizeKeys)
                    {
                        foreach (bool sec in new bool[] { false, true })
                        {
                            Settings t = new Settings();
                            t.Size = size;
                            t.ShowSeconds = sec;
                            t.ShowDate = true;
                            double margin = Placement.SafeMargin(area, t.Margin);
                            Size sz = ClockPainter.Measure(t, area.Size, margin);
                            Rect r = Placement.Place(sz, n[0], n[1], area, margin);
                            bool inside = r.Left >= area.Left + margin - 1
                                && r.Top >= area.Top + margin - 1
                                && r.Right <= area.Right - margin + 1
                                && r.Bottom <= area.Bottom - margin + 1
                                && r.Width <= area.Width - margin * 2 + 1
                                && r.Height <= area.Height - margin * 2 + 1;
                            if (!inside)
                            {
                                placeFails++;
                                log.Add("  [FAIL] area=" + area.Width + "x" + area.Height + " n=(" + n[0] + "," + n[1]
                                    + ") size=" + size + " sec=" + sec + " -> " + r);
                            }
                        }
                    }
                }
            }
            log.Add((placeFails == 0 ? "[pass]" : "[FAIL]") + " 安全边距夹取：" + (areas.Length * normals.Length * Settings.SizeKeys.Length * 2) + " 组组合，越界 " + placeFails + " 组");
            if (placeFails != 0) fails++;

            // 4a. 锚点语义：0=贴安全边距、1=贴另一侧；margin 改大会真的把窗口往里推
            try
            {
                Rect anArea = new Rect(0, 0, 1920, 1040);
                Settings anS = new Settings();
                anS.Size = "xxs";
                anS.ShowDate = false;
                double m36 = 36.0;
                Size anSz = ClockPainter.Measure(anS, anArea.Size, m36);
                Rect an0 = Placement.Place(anSz, 0, 0, anArea, m36);
                Rect an1 = Placement.Place(anSz, 1, 1, anArea, m36);
                Rect anM = Placement.Place(anSz, 0, 0, anArea, 76.0);
                bool anOk = Math.Abs(an0.Left - 36) < 0.01 && Math.Abs(an0.Top - 36) < 0.01
                    && Math.Abs(an1.Right - (1920 - 36)) < 0.01 && Math.Abs(an1.Bottom - (1040 - 36)) < 0.01
                    && anM.Left > an0.Left + 39;
                log.Add((anOk ? "[pass]" : "[FAIL]") + " 锚点定位：0 贴 36 边距 / 1 贴另一侧 / margin 76 会推动窗口");
                if (!anOk) fails++;
            }
            catch (Exception ex) { log.Add("[warn] 锚点定位检查异常：" + ex.Message); }

            // 4b. 极简档
            Settings xxA = new Settings();
            xxA.Size = "xxs";
            xxA.ShowDate = true;
            Settings xxB = new Settings();
            xxB.Size = "xxs";
            xxB.ShowDate = false;
            bool miniMode = ClockPainter.Measure(xxA, new Size(1920, 1030), 24) == ClockPainter.Measure(xxB, new Size(1920, 1030), 24);
            log.Add((miniMode ? "[pass]" : "[FAIL]") + " 极简档（xxs）日期自动隐藏、尺寸同无日期版");
            if (!miniMode) fails++;
            try
            {
                Size mx = ClockPainter.Measure(xxA, new Size(1920, 1030), 24);
                double cardH = mx.Height / (ClockPainter.PadTopFactor + 1.0 + ClockPainter.MinimalPadBottomFactor);
                bool padOk = Math.Abs(cardH - ClockPainter.CardHeightFor(new Size(mx.Width, mx.Height), false, false, 0)) < 0.6;
                log.Add((padOk ? "[pass]" : "[FAIL]") + " 极简档上下边距对称（下边距 = MinimalPadBottomFactor 0.07）");
                if (!padOk) fails++;
            }
            catch (Exception ex) { log.Add("[warn] 极简档边距检查异常：" + ex.Message); }

            // 4c. 4 的笔画填充（WPF 几何默认 EvenOdd 会挖洞）
            try
            {
                Geometry g4 = ClockPainter.DigitGeometryForTest(4, 160, 220, Colors.White);
                bool nz = g4 != null && GeometryNonzero(g4);
                log.Add((nz ? "[pass]" : "[FAIL]") + " 数字 4 的几何填充规则 = Nonzero（无挖洞）");
                if (!nz) fails++;
            }
            catch (Exception ex) { log.Add("[warn] 4 填充检查异常：" + ex.Message); }

            // 5. settings round trip
            string tmpIni = Path.Combine(Path.GetTempPath(), "flipclock-roundtrip.ini");
            Settings a1 = new Settings();
            a1.Theme = "night";
            a1.Opacity = 61;
            a1.Size = "large";
            a1.SaverSize = "tiny";
            a1.ShowSeconds = true;
            a1.PosX = 0.1234;
            a1.PosY = 0.8766;
            a1.Margin = 48;
            a1.IdleFullscreenMinutes = 15;
            List<string> lines = new List<string>();
            lines.Add("theme=" + a1.Theme);
            lines.Add("opacity=61");
            lines.Add("size=large");
            lines.Add("saversize=tiny");
            lines.Add("showseconds=1");
            lines.Add("posx=0.1234");
            lines.Add("posy=0.8766");
            lines.Add("margin=48");
            lines.Add("idlefullscreen=15");
            lines.Add("themecolor=5A97D0");
            lines.Add("themedark=1");
            lines.Add("autohide=1");
            lines.Add("topmost=0");
            lines.Add("favcolors=5A97D0,D45959,zz");
            lines.Add("cfgver=2");
            File.WriteAllLines(tmpIni, lines.ToArray());
            Settings a2 = new Settings();
            a2.LoadFrom(tmpIni);
            bool rt = a2.Theme == "night" && a2.Opacity == 61 && a2.Size == "large" && a2.SaverSize == "tiny"
                && a2.ShowSeconds
                && Math.Abs(a2.PosX - 0.1234) < 0.0001 && Math.Abs(a2.PosY - 0.8766) < 0.0001
                && a2.Margin == 48 && a2.IdleFullscreenMinutes == 15
                && a2.ThemeColor == "5A97D0" && a2.ThemeDark && a2.AutoHide && !a2.Topmost
                && a2.FavoriteColors.Count == 2 && a2.FavoriteColors[0] == "5A97D0";
            log.Add((rt ? "[pass]" : "[FAIL]") + " 配置读写往返（含 theme=night / saversize=tiny / themecolor / autohide / favcolors）");
            if (!rt) fails++;

            // 5a. 旧配置 pos 迁移：没有 cfgver 的 .12/.88 → 0/1
            try
            {
                File.WriteAllLines(tmpIni, new string[] { "posx=0.88", "posy=0.12", "flip=0" });
                Settings a3 = new Settings();
                a3.LoadFrom(tmpIni);
                bool mig = a3.PosX == 1.0 && a3.PosY == 0.0 && a3.Flip == false;
                log.Add((mig ? "[pass]" : "[FAIL]") + " 旧版 pos 迁移：0.88/0.12 → 1/0（右上锚点）");
                if (!mig) fails++;
            }
            catch (Exception ex) { log.Add("[warn] 旧 pos 迁移检查异常：" + ex.Message); }

            // 5a2. 屏保主题蒙版：深/浅主题的 alpha 与颜色不同，自定义主题色会改颜色
            try
            {
                Settings vd = new Settings();
                vd.Theme = "dark";
                Settings vl = new Settings();
                vl.Theme = "light";
                Settings vc = new Settings();
                vc.ThemeColor = "FF6B78";
                vc.ThemeDark = false;
                bool veilOk = SaverWindow.ComputeVeilAlpha(vd) > SaverWindow.ComputeVeilAlpha(vl)
                    && SaverWindow.ComputeVeilColor(vd) != SaverWindow.ComputeVeilColor(vl)
                    && SaverWindow.ComputeVeilColor(vc) != SaverWindow.ComputeVeilColor(vl);
                log.Add((veilOk ? "[pass]" : "[FAIL]") + " 屏保主题蒙版：深色 alpha " + SaverWindow.ComputeVeilAlpha(vd).ToString("0.00")
                    + " > 浅色 " + SaverWindow.ComputeVeilAlpha(vl).ToString("0.00") + "，颜色随主题色变化");
                if (!veilOk) fails++;
            }
            catch (Exception ex) { log.Add("[warn] 屏保蒙版检查异常：" + ex.Message); }

            // 5b. theme resolve: custom colour vs named preset
            Settings cRes = new Settings();
            cRes.ThemeColor = "5A97D0";
            cRes.ThemeDark = false;
            ClockTheme thCustom = ClockTheme.Resolve(cRes);
            cRes.ThemeColor = "";
            ClockTheme thNamed = ClockTheme.Resolve(cRes);
            bool thOk = thCustom != null && thNamed != null && thCustom.Back != thNamed.Back
                && Settings.NormalizeHex("#5a97d0") == "5A97D0" && Settings.NormalizeHex("zz") == null;
            log.Add((thOk ? "[pass]" : "[FAIL]") + " 自定义主题色 → 生成整套主题；命名主题回退正常");
            if (!thOk) fails++;

            // 6. date string
            string ds = ClockPainter.FormatDate(new DateTime(2026, 11, 29, 9, 41, 0));
            bool dok = ds == "2026.11.29 · 星期日";
            log.Add((dok ? "[pass]" : "[FAIL]") + " 日期格式：" + ds);
            if (!dok) fails++;

            log.Add("");
            log.Add(fails == 0 ? "全部通过" : ("失败 " + fails + " 项"));
            File.WriteAllLines(Path.Combine(dir, "selftest.txt"), log.ToArray(), new System.Text.UTF8Encoding(true));
            return fails == 0 ? 0 : 1;
        }

        private static bool GeometryNonzero(Geometry g)
        {
            GeometryGroup gg = g as GeometryGroup;
            if (gg != null)
            {
                if (gg.FillRule != FillRule.Nonzero) return false;
                foreach (Geometry c in gg.Children) if (!GeometryNonzero(c)) return false;
                return true;
            }
            PathGeometry pg = g as PathGeometry;
            if (pg != null) return pg.FillRule == FillRule.Nonzero;
            return true;
        }

        private static void DoEvents()
        {
            DispatcherFrame f = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate { f.Continue = false; }));
            Dispatcher.PushFrame(f);
        }

        private static CardAnim[] Make(int hh, int mm, int ss)
        {
            CardAnim[] c = new CardAnim[6];
            for (int i = 0; i < 6; i++) c[i] = new CardAnim();
            c[0].Snap(hh / 10);
            c[1].Snap(hh % 10);
            c[2].Snap(mm / 10);
            c[3].Snap(mm % 10);
            c[4].Snap(ss / 10);
            c[5].Snap(ss % 10);
            return c;
        }

        private static void Shot(string path, int w, int h, CardAnim[] cards, Settings s, string date)
        {
            PaintPng(path, w, h, delegate(DrawingContext dc)
            {
                int pad = 14;
                dc.DrawRectangle(ThemeUtil.Brush(ClockTheme.Resolve(s).Back), null, new Rect(0, 0, w, h));
                ClockPainter.PaintContent(dc, new Rect(pad, pad, w - pad * 2, h - pad * 2),
                    cards, s.ShowSeconds, s.ShowDate, date, s, 0);
            });
        }

        private static void MakeLookbook(string path)
        {
            int cw = 700, ch = 360, gap = 18, labelH = 30;
            int W = cw * 2 + gap * 3;
            int H = (ch + labelH) * 2 + gap * 3;
            PaintPng(path, W, H, delegate(DrawingContext dc)
            {
                dc.DrawRectangle(ThemeUtil.Brush(Color.FromRgb(32, 36, 42)), null, new Rect(0, 0, W, H));
                for (int i = 0; i < Settings.ThemeKeys.Length; i++)
                {
                    int col = i % 2, row = i / 2;
                    Rect cell = new Rect(gap + col * (cw + gap), gap + row * (ch + labelH + gap), cw, ch);
                    Settings ts = new Settings();
                    ts.Theme = Settings.ThemeKeys[i];
                    dc.DrawRectangle(ThemeUtil.Brush(ClockTheme.Resolve(ts).Back), null, cell);
                    ClockPainter.PaintContent(dc, cell, Make(10, 8, 0), false, ts.ShowDate, "2026.11.29 · 星期日", ts, 0);
                    FormattedText ft = new FormattedText(Settings.ThemeLabels[i] + "  ·  " + Settings.ThemeKeys[i],
                        System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                        new Typeface(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 15.0,
                        ThemeUtil.Brush(Color.FromRgb(210, 222, 232)), 1.0);
                    dc.DrawText(ft, new Point(cell.X + 4, cell.Y + ch + 4));
                }
            });
        }

        private static void PaintPng(string path, int w, int h, Action<DrawingContext> draw)
        {
            DrawingVisual dv = new DrawingVisual();
            using (DrawingContext dc = dv.RenderOpen()) draw(dc);
            RenderTargetBitmap rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(dv);
            SavePng(rtb, path);
        }

        private static void SavePng(BitmapSource src, string path)
        {
            PngBitmapEncoder enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(src));
            using (FileStream fs = File.Create(path)) enc.Save(fs);
        }
    }
}
