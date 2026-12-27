using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using Microsoft.Win32;

namespace FlipClockUninstaller
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            bool silent = false;
            foreach (string raw in args)
            {
                string a = (raw ?? "").Trim().ToLowerInvariant();
                if (a == "/s" || a == "--silent") silent = true;
            }

            string exePath = Assembly.GetExecutingAssembly().Location;
            string dir = Path.GetDirectoryName(exePath);

            // 发布版设置 / 备份 / 日志在 %LOCALAPPDATA%\FlipClock；卸载默认保留（与升级一样不碰它）
            string configDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FlipClock");
            bool deleteConfig = false;
            if (!silent)
            {
                MessageBoxResult r = MessageBox.Show(
                    "确定要卸载 FlipClock 吗？\n\n安装位置：" + dir,
                    "卸载 FlipClock", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (r != MessageBoxResult.Yes) return 0;

                MessageBoxResult r2 = MessageBox.Show(
                    "是否同时删除个人设置、收藏与备份？\n\n位置：" + configDir + "\n\n选「否」（默认）会保留，方便以后重装。",
                    "卸载 FlipClock", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.No);
                if (r2 == MessageBoxResult.Cancel) return 0;
                deleteConfig = (r2 == MessageBoxResult.Yes);
            }

            try
            {
                foreach (Process pr in Process.GetProcessesByName("FlipClock"))
                {
                    try { pr.Kill(); pr.WaitForExit(1500); } catch { }
                }
            }
            catch { }

            // 只删除指向本安装目录的快捷方式，避免误删其它地方的快捷方式
            try
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string lnk = Path.Combine(desktop, "翻页时钟.lnk");
                if (File.Exists(lnk) && ShortcutPointsHere(lnk, dir)) File.Delete(lnk);

                string start = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "FlipClock.lnk");
                if (File.Exists(start) && ShortcutPointsHere(start, dir)) File.Delete(start);
            }
            catch { }

            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("FlipClock");
                        if (v != null && v.ToString().IndexOf(dir, StringComparison.OrdinalIgnoreCase) >= 0)
                            k.DeleteValue("FlipClock", false);
                    }
                }
            }
            catch { }

            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop", true))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("SCRNSAVE.EXE");
                        if (v != null)
                        {
                            string s = v.ToString();
                            try { s = Path.GetFullPath(s); } catch { }
                            string saver = Path.Combine(dir, "FlipClock.scr");
                            if (string.Equals(s, saver, StringComparison.OrdinalIgnoreCase))
                                k.DeleteValue("SCRNSAVE.EXE", false);
                        }
                    }
                }
            }
            catch { }

            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(
                    @"Software\Microsoft\Windows\CurrentVersion\Uninstall\FlipClock", false);
                Registry.CurrentUser.DeleteSubKeyTree(@"Software\FlipClock", false);
            }
            catch { }

            string[] remove = { "FlipClock.exe", "FlipClock.scr", "README.md", "uninstall.exe" };
            foreach (string f in remove)
            {
                try
                {
                    string path = Path.Combine(dir, f);
                    if (File.Exists(path)) File.Delete(path);
                }
                catch { }
            }
            if (deleteConfig)
            {
                try
                {
                    if (Directory.Exists(configDir)) Directory.Delete(configDir, true);
                }
                catch { }
            }

            // 退出后让 cmd 删掉卸载器自身，并尝试删除空目录
            try
            {
                string cmdArgs = "/c ping 127.0.0.1 -n 3 > nul & del /f /q \"" + exePath
                    + "\" & rmdir \"" + dir + "\"";
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", cmdArgs);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
            }
            catch { }

            if (!silent)
            {
                MessageBox.Show("FlipClock 已卸载。" + (deleteConfig ? "\n\n个人设置已删除。" : "\n\n个人设置、收藏与备份已保留：" + configDir),
                    "卸载 FlipClock", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            return 0;
        }

        private static bool ShortcutPointsHere(string lnkPath, string dir)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return false;
                object sh = Activator.CreateInstance(t);
                object lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnkPath });
                object target = t.InvokeMember("TargetPath", BindingFlags.GetProperty, null, lnk, null);
                if (target == null) return false;
                string tp = target.ToString();
                try { tp = Path.GetFullPath(tp); } catch { }
                string prefix = dir.TrimEnd('\\') + "\\";
                return tp.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }
    }
}
