using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace FlipClockApp
{
    /// <summary>FlipClock 安装向导（单文件 exe，内嵌 FlipClock.exe / scr / README / 卸载器）。</summary>
    public class InstallerWindow : Window
    {
        private const string VersionText = "1.0.4";
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string UninstallKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\FlipClock";
        private const string SetupKeyPath = @"Software\FlipClock\Setup";

        private readonly Settings cfg = new Settings();
        private readonly UiPalette p = UiPalette.From("mist");
        private TextBox pathBox;
        private CheckBox chkDesktop, chkStartMenu, chkStartup, chkSaver, chkRun;
        private Button installBtn;

        public InstallerWindow()
        {
            Settings.Current = cfg;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = true;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Width = 620;
            Height = 640;
            Title = "FlipClock 安装";
            FontFamily = Ui.Family;

            BuildUi();

            PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) Close();
            };
            Loaded += delegate
            {
                UIElement c = Content as UIElement;
                if (c != null) Ui.AnimateOpacity(c, 0, 1, 180, 0);
            };
        }

        private void BuildUi()
        {
            Border root = new Border();
            root.Margin = new Thickness(26);
            root.CornerRadius = new CornerRadius(22);
            root.Background = Ui.B(p.Page);
            root.BorderBrush = Ui.B(p.Stroke);
            root.BorderThickness = new Thickness(1);
            root.Effect = Ui.Shadow();
            root.SizeChanged += delegate
            {
                if (root.ActualWidth > 1 && root.ActualHeight > 1)
                    root.Clip = Squircle.Rect(new Rect(0, 0, root.ActualWidth, root.ActualHeight), 22);
            };

            StackPanel rootPanel = new StackPanel();

            // header with icon
            Grid header = new Grid();
            header.Margin = new Thickness(24, 18, 24, 10);
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ImageSource ic = LoadAppIcon();
            if (ic != null)
            {
                Image img = new Image();
                img.Source = ic;
                img.Width = 48;
                img.Height = 48;
                img.VerticalAlignment = VerticalAlignment.Center;
                img.Margin = new Thickness(0, 0, 14, 0);
                header.Children.Add(img);
            }
            StackPanel ht = new StackPanel();
            TextBlock h1 = Ui.Text("安装 FlipClock", 22, p.Text, true);
            ht.Children.Add(h1);
            TextBlock h2 = Ui.Text("翻页时钟 · WPF 桌面时钟 · v" + VersionText, 12, p.Muted, false);
            h2.Margin = new Thickness(0, 3, 0, 0);
            ht.Children.Add(h2);
            Grid.SetColumn(ht, 1);
            header.Children.Add(ht);
            header.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed) { try { DragMove(); } catch { } }
            };
            rootPanel.Children.Add(header);

            // install location
            StackPanel posBody;
            Border posSec = Ui.Section(p, "安装位置", out posBody);
            posSec.Margin = new Thickness(24, 0, 24, 12);
            Grid loc = new Grid();
            loc.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            loc.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            pathBox = new TextBox();
            pathBox.Text = DefaultInstallDir();
            pathBox.FontFamily = Ui.Family;
            pathBox.FontSize = 12.5;
            pathBox.Padding = new Thickness(8, 5, 8, 5);
            pathBox.Background = Ui.B(p.SurfaceAlt);
            pathBox.Foreground = Ui.B(p.Text);
            pathBox.BorderBrush = Ui.B(p.Stroke);
            pathBox.BorderThickness = new Thickness(1);
            pathBox.VerticalContentAlignment = VerticalAlignment.Center;
            pathBox.ToolTip = "可以直接改路径，或点「浏览…」选文件夹";
            loc.Children.Add(pathBox);
            Button browse = Ui.MakeButton("浏览…", p, "secondary", 12.5);
            browse.Margin = new Thickness(8, 0, 0, 0);
            browse.Padding = new Thickness(14, 6, 14, 6);
            browse.Click += delegate { BrowseFolder(); };
            Grid.SetColumn(browse, 1);
            loc.Children.Add(browse);
            posBody.Children.Add(loc);
            TextBlock hint = Ui.Text("默认装到当前用户目录（%LOCALAPPDATA%\\Programs\\FlipClock），不需要管理员权限。", 11.5, p.Muted, false);
            hint.Margin = new Thickness(0, 8, 0, 0);
            hint.TextWrapping = TextWrapping.Wrap;
            posBody.Children.Add(hint);
            rootPanel.Children.Add(posSec);

            // options
            StackPanel optBody;
            Border optSec = Ui.Section(p, "安装选项", out optBody);
            optSec.Margin = new Thickness(24, 0, 24, 12);
            // 上一次安装时选的选项（静默升级也沿用它；没有存档才用默认）
            chkDesktop = MakeCheck("创建桌面快捷方式", SavedFlag("DesktopShortcut", true));
            chkStartMenu = MakeCheck("创建开始菜单快捷方式", SavedFlag("StartMenuShortcut", true));
            chkStartup = MakeCheck("开机自动启动", SavedFlag("AutoStart", StartupRegistered()));
            chkSaver = MakeCheck("注册为系统屏保（FlipClock.scr）", SavedFlag("RegisterSaver", false));
            chkRun = MakeCheck("安装完成后运行 FlipClock", SavedFlag("RunAfter", true));
            optBody.Children.Add(chkDesktop);
            optBody.Children.Add(chkStartMenu);
            optBody.Children.Add(chkStartup);
            optBody.Children.Add(chkSaver);
            optBody.Children.Add(chkRun);
            TextBlock optHint = Ui.Text("设置与收藏保存在 %LOCALAPPDATA%\\FlipClock\\FlipClock.ini，安装 / 升级不会覆盖或删除它；本次只更新程序文件与卸载信息。", 11.5, p.Muted, false);
            optHint.Margin = new Thickness(0, 2, 0, 0);
            optHint.TextWrapping = TextWrapping.Wrap;
            optBody.Children.Add(optHint);
            rootPanel.Children.Add(optSec);

            // footer buttons
            Grid footer = new Grid();
            footer.Margin = new Thickness(24, 2, 24, 16);
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Button cancel = Ui.MakeButton("取消", p, "ghost", 13);
            cancel.VerticalAlignment = VerticalAlignment.Center;
            cancel.HorizontalAlignment = HorizontalAlignment.Right;
            cancel.Margin = new Thickness(0, 0, 8, 0);
            cancel.Click += delegate { Close(); };
            Grid.SetColumn(cancel, 1);
            footer.Children.Add(cancel);
            installBtn = Ui.MakeButton("安装", p, "primary", 13);
            installBtn.MinWidth = 110;
            installBtn.VerticalAlignment = VerticalAlignment.Center;
            installBtn.Click += InstallClick;
            Grid.SetColumn(installBtn, 2);
            footer.Children.Add(installBtn);
            rootPanel.Children.Add(footer);

            root.Child = rootPanel;
            Content = root;
        }

        private CheckBox MakeCheck(string text, bool value)
        {
            CheckBox cb = new CheckBox();
            cb.Content = text;
            cb.IsChecked = value;
            cb.FontSize = 13;
            cb.FontFamily = Ui.Family;
            cb.Foreground = Ui.B(p.Text);
            cb.Margin = new Thickness(0, 0, 0, 7);
            cb.Cursor = Cursors.Hand;
            return cb;
        }

        private static ImageSource LoadAppIcon()
        {
            try
            {
                using (System.Drawing.Icon ico = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location))
                {
                    ImageSource src = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                        ico.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    BitmapSource bs = src as BitmapSource;
                    if (bs != null) bs.Freeze();
                    return src;
                }
            }
            catch { return null; }
        }

        private static string DefaultInstallDir()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(UninstallKeyPath, false))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("InstallLocation");
                        if (v != null && v.ToString().Length > 0) return v.ToString();
                    }
                }
            }
            catch { }
            string saved = ReadSetupValue("InstallDir");
            if (!string.IsNullOrEmpty(saved)) return saved;
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "FlipClock");
        }

        private static string ReadSetupValue(string name)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(SetupKeyPath, false))
                {
                    if (k != null)
                    {
                        object v = k.GetValue(name);
                        if (v != null) return v.ToString();
                    }
                }
            }
            catch { }
            return null;
        }

        private static bool SavedFlag(string name, bool fallback)
        {
            string v = ReadSetupValue(name);
            if (v == null) return fallback;
            return v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>保存本次向导选项，下次（含静默升级）沿用。</summary>
        private void SaveSetupOptions(string target)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(SetupKeyPath))
                {
                    if (k == null) return;
                    k.SetValue("InstallDir", target);
                    k.SetValue("DesktopShortcut", chkDesktop.IsChecked == true ? "1" : "0");
                    k.SetValue("StartMenuShortcut", chkStartMenu.IsChecked == true ? "1" : "0");
                    k.SetValue("AutoStart", chkStartup.IsChecked == true ? "1" : "0");
                    k.SetValue("RegisterSaver", chkSaver.IsChecked == true ? "1" : "0");
                    k.SetValue("RunAfter", chkRun.IsChecked == true ? "1" : "0");
                }
            }
            catch { }
        }

        /// <summary>升级 / 换目录安装前，把旧的安装位置记下来，供发布版首次启动导入旧配置用。</summary>
        private static void RememberPrevInstallLocation()
        {
            try
            {
                using (RegistryKey u = Registry.CurrentUser.OpenSubKey(UninstallKeyPath, false))
                {
                    if (u == null) return;
                    object v = u.GetValue("InstallLocation");
                    if (v == null) return;
                    string prev = v.ToString();
                    if (string.IsNullOrEmpty(prev)) return;
                    using (RegistryKey s = Registry.CurrentUser.CreateSubKey(SetupKeyPath))
                    {
                        if (s != null) s.SetValue("PrevInstallLocation", prev);
                    }
                }
            }
            catch { }
        }

        private static bool StartupRegistered()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    return k != null && k.GetValue("FlipClock") != null;
                }
            }
            catch { return false; }
        }

        private void BrowseFolder()
        {
            try
            {
                using (System.Windows.Forms.FolderBrowserDialog dlg = new System.Windows.Forms.FolderBrowserDialog())
                {
                    dlg.Description = "选择 FlipClock 的安装文件夹";
                    dlg.ShowNewFolderButton = true;
                    string cur = (pathBox.Text ?? "").Trim();
                    if (cur.Length > 0) dlg.SelectedPath = cur;
                    if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                        pathBox.Text = dlg.SelectedPath;
                }
            }
            catch { }
        }

        private static void KillFlipClocks()
        {
            foreach (Process pr in Process.GetProcessesByName("FlipClock"))
            {
                try { pr.Kill(); pr.WaitForExit(1500); } catch { }
            }
        }

        private void InstallClick(object sender, RoutedEventArgs e)
        {
            string target = (pathBox.Text ?? "").Trim();
            if (target.Length == 0) { Dialogs.Info(this, "安装位置", "请选择一个安装文件夹。"); return; }
            try { target = Path.GetFullPath(Environment.ExpandEnvironmentVariables(target)); }
            catch (Exception ex) { Dialogs.Info(this, "安装位置", "路径无效：" + ex.Message); return; }

            if (Process.GetProcessesByName("FlipClock").Length > 0)
            {
                if (!Dialogs.Confirm(this, "FlipClock 正在运行",
                        "安装前需要先关闭正在运行的 FlipClock（托盘图标也会一并退出）。是否关闭并继续？",
                        "关闭并继续", "取消"))
                    return;
                KillFlipClocks();
            }

            installBtn.IsEnabled = false;
            try
            {
                DoInstall(target);
            }
            catch (Exception ex)
            {
                installBtn.IsEnabled = true;
                Dialogs.Info(this, "安装失败", "安装没有完成：\r\n" + ex.Message);
                return;
            }

            Dialogs.Info(this, "安装完成",
                "FlipClock 已安装到：\r\n" + target + "\r\n\r\n"
                + "桌面 / 开始菜单快捷方式已按选项创建。\r\n"
                + "以后可在 Windows「应用和功能」里卸载，或运行安装目录下的 uninstall.exe。");
            if (chkRun.IsChecked == true)
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo(Path.Combine(target, "FlipClock.exe"));
                    psi.WorkingDirectory = target;
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }
                catch { }
            }
            Close();
        }

        /// <summary>静默安装：/S | /VERYSILENT [ /DIR=目标文件夹 | /D=目标文件夹 ]；选项沿用上次保存的值。</summary>
        public int SilentInstall(string target)
        {
            try
            {
                if (string.IsNullOrEmpty(target)) target = DefaultInstallDir();
                target = Path.GetFullPath(Environment.ExpandEnvironmentVariables(target));
                KillFlipClocks();
                DoInstall(target);
                return 0;
            }
            catch (Exception ex)
            {
                try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "flipclock-setup-error.log"), ex.ToString()); } catch { }
                return 1;
            }
        }

        private void DoInstall(string target)
        {
            Directory.CreateDirectory(target);
            RememberPrevInstallLocation();   // 必须在 WriteUninstallEntry 改写 InstallLocation 之前
            // 升级时安装目录里的旧版 FlipClock.ini 原样保留；新版首次启动会把它导入 LocalAppData。

            SaveResource("FlipClock.exe", Path.Combine(target, "FlipClock.exe"));
            SaveResource("FlipClock.scr", Path.Combine(target, "FlipClock.scr"));
            SaveResource("README.md", Path.Combine(target, "README.md"));
            SaveResource("uninstaller.exe", Path.Combine(target, "uninstall.exe"));

            string exe = Path.Combine(target, "FlipClock.exe");

            if (chkDesktop.IsChecked == true)
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                CreateShortcut(Path.Combine(desktop, "翻页时钟.lnk"), exe, target, "翻页时钟 FlipClock");
            }
            if (chkStartMenu.IsChecked == true)
            {
                string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                CreateShortcut(Path.Combine(programs, "FlipClock.lnk"), exe, target, "FlipClock 翻页时钟");
            }

            if (chkStartup.IsChecked == true) SetStartup(exe);
            if (chkSaver.IsChecked == true) SetScreensaver(target);

            WriteUninstallEntry(target);
            SaveSetupOptions(target);
        }

        private static void SaveResource(string name, string path)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s == null) throw new Exception("安装包缺少内置资源：" + name);
                try
                {
                    using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
                        s.CopyTo(fs);
                }
                catch (Exception ex) { throw new Exception("写入 " + path + " 失败：" + ex.Message); }
            }
        }

        private static void CreateShortcut(string lnkPath, string targetExe, string workingDir, string description)
        {
            string dir = Path.GetDirectoryName(lnkPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            if (t == null) throw new Exception("无法创建快捷方式（WScript.Shell 不可用）。");
            object shell = Activator.CreateInstance(t);
            BindingFlags invoke = BindingFlags.InvokeMethod;
            BindingFlags setProp = BindingFlags.SetProperty;
            object lnk = t.InvokeMember("CreateShortcut", invoke, null, shell, new object[] { lnkPath });
            t.InvokeMember("TargetPath", setProp, null, lnk, new object[] { targetExe });
            t.InvokeMember("WorkingDirectory", setProp, null, lnk, new object[] { workingDir });
            t.InvokeMember("IconLocation", setProp, null, lnk, new object[] { targetExe + ",0" });
            t.InvokeMember("Description", setProp, null, lnk, new object[] { description });
            t.InvokeMember("Save", invoke, null, lnk, null);
        }

        private static void SetStartup(string exe)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKeyPath))
            {
                if (k == null) throw new Exception("无法写入开机启动项。");
                k.SetValue("FlipClock", "\"" + exe + "\" --mode=top");
            }
        }

        private static void SetScreensaver(string target)
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true))
            {
                if (k == null) throw new Exception("无法写入屏保设置。");
                k.SetValue("SCRNSAVE.EXE", Path.Combine(target, "FlipClock.scr"));
            }
        }

        private static void WriteUninstallEntry(string target)
        {
            long bytes = 0;
            try
            {
                foreach (string f in Directory.GetFiles(target)) bytes += new FileInfo(f).Length;
            }
            catch { }
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(UninstallKeyPath))
            {
                if (k == null) return;
                k.SetValue("DisplayName", "FlipClock 翻页时钟");
                k.SetValue("DisplayVersion", VersionText);
                k.SetValue("Publisher", "FlipClock");
                k.SetValue("InstallLocation", target);
                k.SetValue("DisplayIcon", Path.Combine(target, "FlipClock.exe"));
                k.SetValue("UninstallString", "\"" + Path.Combine(target, "uninstall.exe") + "\"");
                k.SetValue("QuietUninstallString", "\"" + Path.Combine(target, "uninstall.exe") + "\" /S");
                k.SetValue("EstimatedSize", (int)(bytes / 1024), RegistryValueKind.DWord);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }
    }

    internal static class InstallerProgram
    {
        [STAThread]
        private static int Main(string[] args)
        {
            bool silent = false;
            string target = null;
            foreach (string raw in args)
            {
                string a = (raw ?? "").Trim();
                string low = a.ToLowerInvariant();
                if (low == "/s" || low == "--silent" || low == "/silent" || low == "/verysilent" || low == "--verysilent") silent = true;
                else if (low == "/suppressmsgboxes" || low == "--suppressmsgboxes" || low == "/norestart" || low == "--norestart") { }
                else if (low.StartsWith("/d=")) target = a.Substring(3).Trim().Trim('"');
                else if (low.StartsWith("/dir=")) target = a.Substring(5).Trim().Trim('"');
                else if (low.StartsWith("--target=")) target = a.Substring(9).Trim().Trim('"');
            }

            if (silent)
            {
                try
                {
                    InstallerWindow w = new InstallerWindow();
                    return w.SilentInstall(target);
                }
                catch (Exception ex)
                {
                    try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "flipclock-setup-error.log"), ex.ToString()); } catch { }
                    return 1;
                }
            }

            Application app = new Application();
            app.Run(new InstallerWindow());
            return 0;
        }
    }
}
