using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace FlipClockApp
{
    /// <summary>
    /// 主题色模板页：8×8 色块（取自用户色卡），点一格就用该色生成整套主题。
    /// </summary>
    public class PaletteWindow : Window
    {
        // 64 色，按色相从红→橙→黄→绿→青→蓝→紫→粉排序，排成 8 列 × 8 行。
        public static readonly string[] Colors = {
            "D45959", "C27B7B", "F0A0A0", "EEAAAA", "F5B7B7", "F6D6D6", "FBE6E6", "FDEEEE",
            "F8CBC8", "E2A479", "FBE3D2", "F2B382", "F8D0B0", "F9B43F", "F8D042", "C4C248",
            "E0EEB8", "889F4E", "8CB82C", "E8EEDC", "AAC576", "D7E9BC", "CFE5BB", "B2D990",
            "B0D295", "507D39", "D0E4CC", "B9DFB9", "C2E2C2", "CDE5CD", "36663E", "AFD1BF",
            "5DCE9C", "B9DDCF", "D0ECE9", "C1E9E9", "90BFCF", "B4DCEC", "8CC6ED", "79B0D7",
            "A1CDEC", "C6E0F2", "C0E0F8", "98C9F1", "A0C8E8", "E0EDF8", "5B8FBE", "60B0F4",
            "5A97D0", "82B6E8", "7EBCF5", "D0E8FF", "2F74B8", "86A5C4", "88AFD8", "C1D7EF",
            "3A79C0", "3F73B8", "B8BBE7", "9898DC", "897CD3", "5E379D", "E9D9E4", "FF6B78"
        };

        private readonly Settings cfg;
        private UiPalette p;

        public PaletteWindow()
        {
            cfg = Settings.Current;
            p = UiPalette.From(cfg);

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Width = 480;
            Height = 740;
            Title = "FlipClock 主题色模板";
            FontFamily = Ui.Family;
            Ui.Polish(this);
            Ui.HideFromAltTab(this);

            Rebuild();

            PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) { Close(); e.Handled = true; }
            };
            Loaded += delegate
            {
                UIElement c = Content as UIElement;
                if (c != null) Ui.AnimateOpacity(c, 0, 1, 180, 0);
            };
        }

        private void Rebuild()
        {
            p = UiPalette.From(cfg);

            Border root = new Border();
            root.Margin = new Thickness(26);
            root.CornerRadius = new CornerRadius(20);
            root.Background = Ui.B(p.Page);
            root.BorderBrush = Ui.B(p.Stroke);
            root.BorderThickness = new Thickness(1);
            root.Effect = Ui.Shadow();
            root.SizeChanged += delegate
            {
                if (root.ActualWidth > 1 && root.ActualHeight > 1)
                    root.Clip = Squircle.Rect(new Rect(0, 0, root.ActualWidth, root.ActualHeight), 20);
            };

            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(56) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(62) });

            // header
            Grid header = new Grid();
            header.Margin = new Thickness(24, 2, 14, 0);
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            TextBlock title = Ui.Text("主题色模板", 17, p.Text, true);
            titleRow.Children.Add(title);
            TextBlock sub = Ui.Text("8×8 · 64 色", 12, p.Muted, false);
            sub.VerticalAlignment = VerticalAlignment.Bottom;
            sub.Margin = new Thickness(10, 0, 0, 2);
            titleRow.Children.Add(sub);
            header.Children.Add(titleRow);

            Button closeBtn = Ui.MakeButton("✕", p, "ghost", 14);
            closeBtn.Padding = new Thickness(0);
            closeBtn.Width = 32;
            closeBtn.Height = 32;
            closeBtn.MinWidth = 0;
            closeBtn.VerticalAlignment = VerticalAlignment.Center;
            closeBtn.Click += delegate { Close(); };
            Grid.SetColumn(closeBtn, 1);
            header.Children.Add(closeBtn);
            header.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed) { try { DragMove(); } catch { } }
            };
            Grid.SetRow(header, 0);
            grid.Children.Add(header);

            // content
            StackPanel content = new StackPanel();
            content.Margin = new Thickness(22, 2, 22, 6);

            // base: light / dark
            StackPanel baseRow = Ui.Row();
            baseRow.Margin = new Thickness(0, 0, 0, 12);
            TextBlock bl = Ui.Text("底色", 13, p.Text, false);
            bl.Width = 52;
            bl.VerticalAlignment = VerticalAlignment.Center;
            baseRow.Children.Add(bl);
            Button lightBtn = Ui.MakeButton("浅色底", p, cfg.ThemeDark ? "secondary" : "primary", 13);
            lightBtn.Margin = new Thickness(0, 0, 6, 0);
            lightBtn.Padding = new Thickness(14, 6, 14, 6);
            lightBtn.Click += delegate
            {
                if (!cfg.ThemeDark) return;
                cfg.ThemeDark = false;
                cfg.NotifyChanged();
                Rebuild();
            };
            baseRow.Children.Add(lightBtn);
            Button darkBtn = Ui.MakeButton("深色底", p, cfg.ThemeDark ? "primary" : "secondary", 13);
            darkBtn.Padding = new Thickness(14, 6, 14, 6);
            darkBtn.Click += delegate
            {
                if (cfg.ThemeDark) return;
                cfg.ThemeDark = true;
                cfg.NotifyChanged();
                Rebuild();
            };
            baseRow.Children.Add(darkBtn);
            content.Children.Add(baseRow);

            // 8 x 8 swatches
            Grid sw = new Grid();
            for (int i = 0; i < 8; i++)
            {
                sw.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
                sw.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
            }
            for (int i = 0; i < Colors.Length; i++)
            {
                string hex = Colors[i];
                Color col = HexColor(hex);
                bool selected = string.Equals(cfg.ThemeColor, hex, StringComparison.OrdinalIgnoreCase);
                Border cell = new Border();
                cell.Width = 42;
                cell.Height = 42;
                cell.CornerRadius = new CornerRadius(9);
                cell.Background = Ui.B(col);
                cell.Cursor = Cursors.Hand;
                cell.Margin = new Thickness(0, 0, 6, 6);
                cell.ToolTip = "#" + hex;
                cell.Opacity = selected ? 1.0 : 0.85;
                if (selected)
                {
                    cell.BorderBrush = Ui.B(p.Text);
                    cell.BorderThickness = new Thickness(2);
                    TextBlock check = new TextBlock();
                    check.Text = "✓";
                    check.FontSize = 16;
                    check.FontWeight = FontWeights.Bold;
                    check.Foreground = Ui.B(ThemeUtil.ContrastText(col));
                    check.HorizontalAlignment = HorizontalAlignment.Center;
                    check.VerticalAlignment = VerticalAlignment.Center;
                    check.IsHitTestVisible = false;
                    cell.Child = check;
                }
                cell.MouseEnter += delegate { cell.Opacity = 1.0; };
                cell.MouseLeave += delegate { cell.Opacity = selected ? 1.0 : 0.85; };
                cell.MouseLeftButtonUp += delegate
                {
                    if (string.Equals(cfg.ThemeColor, hex, StringComparison.OrdinalIgnoreCase)) return;
                    cfg.ThemeColor = hex;
                    cfg.NotifyChanged();
                    Rebuild();
                };
                Grid.SetRow(cell, i / 8);
                Grid.SetColumn(cell, i % 8);
                sw.Children.Add(cell);
            }
            content.Children.Add(sw);

            // selection info
            string info;
            if (!string.IsNullOrEmpty(cfg.ThemeColor))
                info = "当前：#" + cfg.ThemeColor + " · " + (cfg.ThemeDark ? "深色底" : "浅色底");
            else
                info = "尚未选择自定义色 · 当前：" + ThemeName(cfg.Theme);
            TextBlock infoTb = Ui.Text(info, 13, p.Text, false);
            infoTb.Margin = new Thickness(0, 10, 0, 0);
            content.Children.Add(infoTb);
            TextBlock hintTb = Ui.Text("点一个色块即可换肤；「底色」决定整套主题按浅色还是深色生成。", 12, p.Muted, false);
            hintTb.Margin = new Thickness(0, 4, 0, 0);
            hintTb.TextWrapping = TextWrapping.Wrap;
            content.Children.Add(hintTb);

            bool hasSel = !string.IsNullOrEmpty(cfg.ThemeColor);
            bool isFav = hasSel && cfg.FavoriteColors.Contains(cfg.ThemeColor);
            Button favBtn = Ui.MakeButton(isFav ? "✓ 已在快捷选择（点击移除）" : "＋ 添加到快捷选择",
                p, isFav ? "secondary" : "primary", 13);
            favBtn.IsEnabled = hasSel;
            favBtn.Margin = new Thickness(0, 10, 0, 0);
            favBtn.HorizontalAlignment = HorizontalAlignment.Left;
            favBtn.Click += delegate
            {
                if (string.IsNullOrEmpty(cfg.ThemeColor)) return;
                if (cfg.FavoriteColors.Contains(cfg.ThemeColor)) cfg.FavoriteColors.Remove(cfg.ThemeColor);
                else
                {
                    if (cfg.FavoriteColors.Count >= 8)
                    {
                        Dialogs.Info(this, "快捷选择", "最多保存 8 个快捷色，请先在色盘里移除旧的收藏。");
                        return;
                    }
                    cfg.FavoriteColors.Add(cfg.ThemeColor);
                }
                cfg.NotifyChanged();
                Rebuild();
            };
            content.Children.Add(favBtn);

            Grid.SetRow(content, 1);
            grid.Children.Add(content);

            // footer
            Grid footer = new Grid();
            footer.Margin = new Thickness(24, 0, 24, 18);
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Button reset = Ui.MakeButton("恢复默认主题", p, "ghost", 13);
            reset.HorizontalAlignment = HorizontalAlignment.Left;
            reset.VerticalAlignment = VerticalAlignment.Center;
            reset.Click += delegate
            {
                if (string.IsNullOrEmpty(cfg.ThemeColor)) return;
                cfg.ThemeColor = "";
                cfg.NotifyChanged();
                Rebuild();
            };
            footer.Children.Add(reset);
            Button done = Ui.MakeButton("完成", p, "primary", 13);
            done.MinWidth = 100;
            done.VerticalAlignment = VerticalAlignment.Center;
            done.Click += delegate { Close(); };
            Grid.SetColumn(done, 1);
            footer.Children.Add(done);
            Grid.SetRow(footer, 2);
            grid.Children.Add(footer);

            root.Child = grid;
            Content = root;
        }

        private static Color HexColor(string hex)
        {
            return Color.FromRgb(Convert.ToByte(hex.Substring(0, 2), 16),
                Convert.ToByte(hex.Substring(2, 2), 16), Convert.ToByte(hex.Substring(4, 2), 16));
        }

        private static string ThemeName(string key)
        {
            int i = Array.IndexOf(Settings.ThemeKeys, key);
            return i >= 0 ? Settings.ThemeLabels[i] : key;
        }
    }
}
