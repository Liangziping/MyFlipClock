using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace FlipClockApp
{
    /// <summary>Mini colour swatch used by the settings page theme picker.</summary>
    public class ThemeSwatch : FrameworkElement
    {
        public ClockTheme Theme;
        public bool Selected;

        public ThemeSwatch(ClockTheme theme)
        {
            Theme = theme;
            Width = 100;
            Height = 50;
            Cursor = Cursors.Hand;
            Focusable = false;
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            Rect r = new Rect(0, 0, w, h);
            Geometry shape = Squircle.Rect(r, 12);
            dc.DrawGeometry(Ui.B(Theme.Back), null, shape);
            double cw = (w - 26) / 2.0;
            double ch = h - 18;
            Rect c1 = new Rect(10, 9, cw, ch);
            Rect c2 = new Rect(10 + cw + 6, 9, cw, ch);
            dc.DrawRoundedRectangle(Ui.B(Theme.Card), null, c1, 5, 5);
            dc.DrawRoundedRectangle(Ui.B(Theme.Card), null, c2, 5, 5);
            dc.DrawLine(new Pen(Ui.B(Theme.Seam), Math.Max(1, h / 30.0)),
                new Point(10, 9 + ch / 2), new Point(10 + cw, 9 + ch / 2));
            dc.DrawLine(new Pen(Ui.B(Theme.Seam), Math.Max(1, h / 30.0)),
                new Point(16 + cw, 9 + ch / 2), new Point(16 + cw + cw, 9 + ch / 2));
            double dot = Math.Max(2, h * 0.07);
            dc.DrawEllipse(Ui.B(Theme.Colon), null, new Point(10 + cw / 2, 9 + ch * 0.32), dot, dot);
            dc.DrawEllipse(Ui.B(Theme.Colon), null, new Point(10 + cw / 2, 9 + ch * 0.68), dot, dot);
            if (Selected)
            {
                Pen ring = new Pen(Ui.B(Theme.Colon), 2.0);
                dc.DrawGeometry(null, ring, shape);
            }
            else
            {
                dc.DrawGeometry(null, new Pen(Ui.B(Theme.Line), 1.0), shape);
            }
        }
    }

    public class SettingsWindow : Window
    {
        private readonly Settings cfg;
        private readonly bool standalone;
        private UiPalette p;
        private StackPanel content;
        private ScrollViewer scroll;
        private bool firstShow = true;

        /// <summary>「拖动以调节位置…」被点击时触发；由 ClockWindow 订阅后关闭本窗并进入调整模式。</summary>
        public event EventHandler AdjustPositionRequested;

        private static readonly double[] GridX = { 0.0, 0.50, 1.0, 0.0, 0.50, 1.0, 0.0, 0.50, 1.0 };
        private static readonly double[] GridY = { 0.0, 0.0, 0.0, 0.50, 0.50, 0.50, 1.0, 1.0, 1.0 };

        public SettingsWindow(bool standalone)
        {
            this.standalone = standalone;
            this.cfg = Settings.Current;
            this.p = UiPalette.From(cfg);

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Width = 560;
            Height = 776;
            Title = "FlipClock 设置";
            FontFamily = Ui.Family;
            Ui.Polish(this);
            Ui.HideFromAltTab(this);

            Rebuild();
            PositionDefault();

            PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape) { Close(); e.Handled = true; }
            };
            Loaded += delegate
            {
                if (firstShow)
                {
                    firstShow = false;
                    StartEntrance();
                }
            };
            DpiChanged += delegate { PositionDefault(); };
        }

        private void PositionDefault()
        {
            Rect wa = SystemParameters.WorkArea;
            // 默认位置：屏幕左 1/4 处，垂直居中；样式/尺寸不变
            Left = wa.Left + wa.Width * 0.25;
            Top = wa.Top + (wa.Height - Height) / 2.0;
        }

        private void StartEntrance()
        {
            if (content != null)
            {
                for (int i = 0; i < content.Children.Count; i++)
                {
                    UIElement el = content.Children[i] as UIElement;
                    if (el == null) continue;
                    if (el.RenderTransform == null || el.RenderTransform == Transform.Identity)
                        el.RenderTransform = new TranslateTransform(0, 0);
                    TranslateTransform tt = el.RenderTransform as TranslateTransform;
                    if (tt != null) Ui.AnimateDoubleY(tt, 10, 0, 200, i * 40);
                    Ui.AnimateOpacity(el, 0, 1, 200, i * 40);
                }
            }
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

            // ----- header -----
            Grid header = new Grid();
            header.Background = Brushes.Transparent;
            header.Margin = new Thickness(24, 2, 14, 0);
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel titleRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            TextBlock title = Ui.Text("FlipClock", 17, p.Text, true);
            title.Margin = new Thickness(0, 0, 8, 0);
            titleRow.Children.Add(title);
            TextBlock sub = Ui.Text("设置", 12, p.Muted, false);
            sub.VerticalAlignment = VerticalAlignment.Bottom;
            sub.Margin = new Thickness(0, 0, 0, 2);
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

            // ----- content -----
            scroll = new ScrollViewer();
            scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
            scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            scroll.Background = Brushes.Transparent;
            scroll.Padding = new Thickness(0);
            content = new StackPanel();
            content.Margin = new Thickness(22, 2, 22, 6);
            content.Children.Add(BuildAppearance());
            content.Children.Add(BuildPosition());
            content.Children.Add(BuildBehavior());
            content.Children.Add(BuildSaver());
            scroll.Content = content;
            Grid scrollArea = new Grid();
            scrollArea.Children.Add(scroll);
            SlimScrollIndicator indicator = new SlimScrollIndicator(scroll, p);
            indicator.Margin = new Thickness(0, 0, 2, 0);
            scrollArea.Children.Add(indicator);
            Grid.SetRow(scrollArea, 1);
            grid.Children.Add(scrollArea);

            // ----- footer -----
            Grid footer = new Grid();
            footer.Margin = new Thickness(24, 0, 24, 18);
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Button reset = Ui.MakeButton("恢复默认", p, "ghost", 13);
            reset.HorizontalAlignment = HorizontalAlignment.Left;
            reset.VerticalAlignment = VerticalAlignment.Center;
            reset.Click += ResetClick;
            footer.Children.Add(reset);
            Button close = Ui.MakeButton("关闭", p, "primary", 13);
            close.MinWidth = 100;
            close.VerticalAlignment = VerticalAlignment.Center;
            close.Click += delegate { Close(); };
            Grid.SetColumn(close, 1);
            footer.Children.Add(close);
            Grid.SetRow(footer, 2);
            grid.Children.Add(footer);

            root.Child = grid;
            Content = root;
        }

        // ---------- helpers ----------

        private static string SizeText(string key)
        {
            int i = Array.IndexOf(Settings.SizeKeys, key);
            if (i < 0) i = 5;
            return Settings.SizeLabels[i] + " " + (Settings.SizeFractions[i] * 100).ToString("0") + "%";
        }

        private Grid LabelRow(string label, FrameworkElement control)
        {
            Grid g = new Grid();
            g.Margin = new Thickness(0, 0, 0, 8);
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBlock t = Ui.Text(label, 13, p.Text, false);
            t.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(t);
            control.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(control, 1);
            g.Children.Add(control);
            return g;
        }

        private Grid SliderRow(string label, UiSlider slider, TextBlock valueText)
        {
            Grid g = new Grid();
            g.Margin = new Thickness(0, 0, 0, 8);
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(74) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
            TextBlock t = Ui.Text(label, 13, p.Text, false);
            t.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(t);
            slider.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(slider, 1);
            g.Children.Add(slider);
            valueText.TextAlignment = TextAlignment.Right;
            valueText.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(valueText, 2);
            g.Children.Add(valueText);
            return g;
        }

        private FrameworkElement MakeStepper(double cur, double min, double max, double step, Action<double> onChange, string suffix)
        {
            StackPanel sp = Ui.Row();
            double v = cur;
            TextBlock val = Ui.Text(v.ToString("0") + suffix, 13, p.Text, true);
            val.Width = 52;
            val.TextAlignment = TextAlignment.Center;
            val.VerticalAlignment = VerticalAlignment.Center;
            Button minus = Ui.MakeButton("−", p, "secondary", 14);
            minus.Padding = new Thickness(0);
            minus.Width = 30;
            minus.Height = 26;
            minus.MinWidth = 0;
            Button plus = Ui.MakeButton("+", p, "secondary", 14);
            plus.Padding = new Thickness(0);
            plus.Width = 30;
            plus.Height = 26;
            plus.MinWidth = 0;
            minus.Click += delegate
            {
                v = Math.Max(min, v - step);
                val.Text = v.ToString("0") + suffix;
                onChange(v);
            };
            plus.Click += delegate
            {
                v = Math.Min(max, v + step);
                val.Text = v.ToString("0") + suffix;
                onChange(v);
            };
            sp.Children.Add(minus);
            sp.Children.Add(val);
            sp.Children.Add(plus);
            return sp;
        }

        private void AddToggleRow(StackPanel body, string label, bool value, Action<bool> set)
        {
            Grid g = LabelRow(label, new Border());
            g.Children.RemoveAt(1);
            ToggleSwitch ts = new ToggleSwitch(value, p);
            ts.Toggled += delegate { set(ts.IsChecked); };
            Grid.SetColumn(ts, 1);
            g.Children.Add(ts);
            body.Children.Add(g);
        }

        private void ShowOptionPopup(FrameworkElement anchor, string[] labels, int selected, Action<int> pick)
        {
            Popup pop = new Popup();
            pop.PlacementTarget = anchor;
            pop.Placement = PlacementMode.Bottom;
            pop.StaysOpen = false;
            pop.AllowsTransparency = true;
            pop.VerticalOffset = 4;
            Border frame = new Border();
            frame.Background = Ui.B(p.Surface);
            frame.BorderBrush = Ui.B(p.Stroke);
            frame.BorderThickness = new Thickness(1);
            frame.CornerRadius = new CornerRadius(12);
            frame.Padding = new Thickness(4);
            frame.Effect = Ui.Shadow();
            StackPanel list = new StackPanel();
            for (int i = 0; i < labels.Length; i++)
            {
                int idx = i;
                Border row = new Border();
                row.Padding = new Thickness(10, 6, 20, 6);
                row.CornerRadius = new CornerRadius(8);
                row.Background = i == selected ? Ui.B(p.Hover) : Brushes.Transparent;
                row.Cursor = Cursors.Hand;
                TextBlock tx = Ui.Text(labels[i], 13, i == selected ? p.Text : p.Muted, i == selected);
                row.Child = tx;
                row.MouseEnter += delegate { if (idx != selected) row.Background = Ui.B(p.Hover); };
                row.MouseLeave += delegate { if (idx != selected) row.Background = Brushes.Transparent; };
                row.MouseLeftButtonUp += delegate
                {
                    pop.IsOpen = false;
                    pick(idx);
                };
                list.Children.Add(row);
            }
            frame.Child = list;
            pop.Child = frame;
            pop.IsOpen = true;
        }

        private Button MakeChooser(string currentText, string[] labels, Func<int> current, Action<int> pick)
        {
            Button b = Ui.MakeButton(currentText + "  ▾", p, "secondary", 13);
            b.Padding = new Thickness(12, 6, 12, 6);
            b.MinWidth = 130;
            b.Click += delegate { ShowOptionPopup(b, labels, current(), pick); };
            return b;
        }

        // ---------- sections ----------

        private FrameworkElement BuildAppearance()
        {
            StackPanel body;
            Border sec = Ui.Section(p, "外观", out body);

            UniformGrid sw = new UniformGrid();
            sw.Columns = 4;   // 4 个命名色卡固定同一行
            for (int i = 0; i < Settings.ThemeKeys.Length; i++)
            {
                string key = Settings.ThemeKeys[i];
                ClockTheme ct = ClockTheme.Get(key);
                ThemeSwatch swatch = new ThemeSwatch(ct);
                swatch.Selected = (string.IsNullOrEmpty(cfg.ThemeColor) && cfg.Theme == key);
                swatch.Height = 50;
                swatch.HorizontalAlignment = HorizontalAlignment.Stretch;
                swatch.Margin = new Thickness(0, 0, 6, 0);
                swatch.MouseLeftButtonUp += delegate
                {
                    if (cfg.Theme == key && string.IsNullOrEmpty(cfg.ThemeColor)) return;
                    cfg.Theme = key;
                    cfg.ThemeColor = "";
                    cfg.NotifyChanged();
                    Rebuild();
                };
                StackPanel cell = new StackPanel();
                cell.Margin = new Thickness(0, 0, 0, 10);
                cell.Children.Add(swatch);
                TextBlock nm = Ui.Text(Settings.ThemeLabels[i], 12, p.Text, false);
                nm.HorizontalAlignment = HorizontalAlignment.Center;
                nm.Margin = new Thickness(0, 4, 0, 0);
                cell.Children.Add(nm);
                sw.Children.Add(cell);
            }
            body.Children.Add(sw);

            bool custom = !string.IsNullOrEmpty(cfg.ThemeColor);
            Grid themeBar = new Grid();
            themeBar.Margin = new Thickness(0, 0, 0, 10);
            themeBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            themeBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            string themeInfo = custom
                ? "自定义色：#" + cfg.ThemeColor + (cfg.ThemeDark ? " · 深色底" : " · 浅色底")
                : "当前：命名主题";
            TextBlock themeTxt = Ui.Text(themeInfo, 12, p.Muted, false);
            themeTxt.VerticalAlignment = VerticalAlignment.Center;
            themeBar.Children.Add(themeTxt);
            Button more = Ui.MakeButton("主题色模板…", p, "secondary", 13);
            more.Click += delegate
            {
                PaletteWindow pw = new PaletteWindow();
                pw.Owner = this;
                pw.ShowDialog();
                Rebuild();
            };
            Grid.SetColumn(more, 1);
            themeBar.Children.Add(more);
            body.Children.Add(themeBar);

            if (cfg.FavoriteColors.Count > 0)
            {
                TextBlock favLabel = Ui.Text("快捷色（从主题色模板收藏）", 12, p.Muted, false);
                favLabel.Margin = new Thickness(0, 2, 0, 6);
                body.Children.Add(favLabel);
                UniformGrid favWrap = new UniformGrid();
                favWrap.Columns = 4;   // 收藏色 4 个一行，多了再换行
                foreach (string hx0 in cfg.FavoriteColors)
                {
                    string hx = hx0;
                    ThemeSwatch fsw = new ThemeSwatch(ClockTheme.Build(hx, cfg.ThemeDark));
                    fsw.Selected = string.Equals(cfg.ThemeColor, hx, StringComparison.OrdinalIgnoreCase);
                    fsw.Height = 50;
                    fsw.HorizontalAlignment = HorizontalAlignment.Stretch;
                    fsw.Margin = new Thickness(0, 0, 6, 0);
                    fsw.ToolTip = "#" + hx;
                    fsw.MouseLeftButtonUp += delegate
                    {
                        if (string.Equals(cfg.ThemeColor, hx, StringComparison.OrdinalIgnoreCase)) return;
                        cfg.ThemeColor = hx;
                        cfg.NotifyChanged();
                        Rebuild();
                    };
                    StackPanel cell = new StackPanel();
                    cell.Margin = new Thickness(0, 0, 0, 10);
                    cell.Children.Add(fsw);
                    TextBlock nm = Ui.Text("#" + hx, 12, p.Text, false);
                    nm.HorizontalAlignment = HorizontalAlignment.Center;
                    nm.Margin = new Thickness(0, 4, 0, 0);
                    cell.Children.Add(nm);
                    favWrap.Children.Add(cell);
                }
                body.Children.Add(favWrap);
            }

            int si = Math.Max(0, Array.IndexOf(Settings.SizeKeys, cfg.Size));
            UiSlider sizeSlider = new UiSlider(p, 0, Settings.SizeKeys.Length - 1, si);
            sizeSlider.Step = 1;
            TextBlock sizeVal = Ui.Text(Settings.SizeLabels[si] + " " + (Settings.SizeFractions[si] * 100).ToString("0") + "%", 12, p.Text, true);
            sizeSlider.ValueChanged += delegate
            {
                int idx = (int)Math.Round(sizeSlider.Value);
                if (idx < 0) idx = 0;
                if (idx > Settings.SizeKeys.Length - 1) idx = Settings.SizeKeys.Length - 1;
                cfg.Size = Settings.SizeKeys[idx];
                sizeVal.Text = Settings.SizeLabels[idx] + " " + (Settings.SizeFractions[idx] * 100).ToString("0") + "%";
                cfg.NotifyLive();
            };
            sizeSlider.DragCompleted += delegate { cfg.NotifyChanged(); };
            body.Children.Add(SliderRow("尺寸", sizeSlider, sizeVal));

            UiSlider opSlider = new UiSlider(p, 30, 100, cfg.Opacity);
            TextBlock opVal = Ui.Text(cfg.Opacity + "%", 12, p.Text, true);
            opSlider.ValueChanged += delegate
            {
                cfg.Opacity = (int)Math.Round(opSlider.Value);
                opVal.Text = cfg.Opacity + "%";
                cfg.NotifyLive();
            };
            opSlider.DragCompleted += delegate { cfg.NotifyChanged(); };
            body.Children.Add(SliderRow("透明度", opSlider, opVal));
            return sec;
        }

        private int NearestGridIndex()
        {
            int best = -1;
            double bestD = double.MaxValue;
            for (int i = 0; i < 9; i++)
            {
                double dx = cfg.PosX - GridX[i];
                double dy = cfg.PosY - GridY[i];
                double d = dx * dx + dy * dy;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        private FrameworkElement BuildPosition()
        {
            StackPanel body;
            Border sec = Ui.Section(p, "位置", out body);
            StackPanel row = Ui.Row();

            Grid pad = new Grid();
            pad.Margin = new Thickness(0, 0, 22, 8);
            int near = NearestGridIndex();
            string[] glyphs = { "↖", "↑", "↗", "←", "·", "→", "↙", "↓", "↘" };
            for (int i = 0; i < 9; i++)
            {
                int idx = i;
                Button b = Ui.MakeButton(glyphs[i], p, i == near ? "primary" : "secondary", 14);
                b.Padding = new Thickness(0);
                b.Width = 38;
                b.Height = 32;
                b.MinWidth = 0;
                b.Margin = new Thickness(2);
                b.Click += delegate
                {
                    cfg.PosX = GridX[idx];
                    cfg.PosY = GridY[idx];
                    cfg.NotifyChanged();
                    Rebuild();
                };
                Grid.SetRow(b, i / 3);
                Grid.SetColumn(b, i % 3);
                pad.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                if (i < 3) pad.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                pad.Children.Add(b);
            }
            row.Children.Add(pad);

            StackPanel right = new StackPanel();
            right.Width = 240;
            Grid marginRow = LabelRow("安全边距", MakeStepper(cfg.Margin, 0, 400, 4,
                delegate(double v) { cfg.Margin = (int)Math.Round(v); cfg.NotifyChanged(); }, "px"));
            right.Children.Add(marginRow);
            Button center = Ui.MakeButton("居中", p, "secondary", 13);
            center.HorizontalAlignment = HorizontalAlignment.Left;
            center.MinWidth = 88;
            center.Click += delegate
            {
                cfg.PosX = 0.5;
                cfg.PosY = 0.5;
                cfg.NotifyChanged();
                Rebuild();
            };
            right.Children.Add(center);
            Button adjustBtn = Ui.MakeButton("拖动以调节位置…", p, "secondary", 13);
            adjustBtn.HorizontalAlignment = HorizontalAlignment.Left;
            adjustBtn.Margin = new Thickness(0, 8, 0, 0);
            adjustBtn.Click += delegate { OnAdjustPositionRequested(); };
            right.Children.Add(adjustBtn);
            TextBlock hint = Ui.Text("进入后屏幕变暗，拖动时钟，再点「确认位置」。", 12, p.Muted, false);
            hint.Margin = new Thickness(0, 6, 0, 0);
            hint.TextWrapping = TextWrapping.Wrap;
            right.Children.Add(hint);
            row.Children.Add(right);

            body.Children.Add(row);
            return sec;
        }

        private void OnAdjustPositionRequested()
        {
            EventHandler h = AdjustPositionRequested;
            if (h == null)
            {
                Dialogs.Info(this, "拖动调节位置",
                    "请从托盘的快捷面板里点「设置…」打开本窗，才能进入调整模式（需要正在运行的时钟窗口）。");
                return;
            }
            h(this, EventArgs.Empty);
        }

        private FrameworkElement BuildBehavior()
        {
            StackPanel body;
            Border sec = Ui.Section(p, "显示与行为", out body);

            AddToggleRow(body, "显示秒", cfg.ShowSeconds, delegate(bool v) { cfg.ShowSeconds = v; cfg.NotifyChanged(); });
            AddToggleRow(body, "显示日期", cfg.ShowDate, delegate(bool v) { cfg.ShowDate = v; cfg.NotifyChanged(); });
            AddToggleRow(body, "点击穿透（不挡鼠标）", cfg.ClickThrough, delegate(bool v) { cfg.ClickThrough = v; cfg.NotifyChanged(); });
            AddToggleRow(body, "窗口置顶（总在最前）", cfg.Topmost, delegate(bool v) { cfg.Topmost = v; cfg.NotifyChanged(); });
            AddToggleRow(body, "悬停自动隐藏", cfg.AutoHide, delegate(bool v) { cfg.AutoHide = v; cfg.NotifyChanged(); });

            // start with windows needs a confirmation
            Grid g = LabelRow("开机自动启动", new Border());
            g.Children.RemoveAt(1);
            bool initial = cfg.StartWithWindows;
            try { initial = Startup.Get(); } catch { }
            ToggleSwitch ts = new ToggleSwitch(initial, p);
            ts.Toggled += delegate
            {
                bool want = ts.IsChecked;
                if (want)
                {
                    if (!Dialogs.Confirm(this, "开机自启",
                            "将把 FlipClock 写入注册表 HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run，实现开机自动启动。是否继续？"))
                    {
                        ts.SetChecked(false, true);
                        return;
                    }
                }
                Startup.Set(want);
                cfg.StartWithWindows = want;
                try { cfg.NotifyChanged(); } catch { }
            };
            Grid.SetColumn(ts, 1);
            g.Children.Add(ts);
            body.Children.Add(g);

            return sec;
        }

        private FrameworkElement BuildSaver()
        {
            StackPanel body;
            Border sec = Ui.Section(p, "系统屏保", out body);

            StackPanel btnRow = Ui.Row();
            Button reg = Ui.MakeButton("注册为系统屏保", p, "secondary", 13);
            reg.Margin = new Thickness(0, 0, 8, 0);
            reg.Click += delegate
            {
                if (!Dialogs.Confirm(this, "注册系统屏保",
                        "将把系统屏保设置为 FlipClock（写入注册表 HKCU\\Control Panel\\Desktop\\SCRNSAVE.EXE）。\r\n\r\n原来若已有其他屏保，会先备份到程序目录，可随时用「还原原来的屏保」恢复。是否继续？"))
                    return;
                string msg;
                bool ok = ScreenSaver.Register(out msg);
                Dialogs.Info(this, ok ? "翻页时钟" : "注册失败", msg);
                Rebuild();
            };
            btnRow.Children.Add(reg);

            Button res = Ui.MakeButton("还原原来的屏保", p, "secondary", 13);
            res.Margin = new Thickness(0, 0, 8, 0);
            res.Click += delegate
            {
                string msg;
                bool ok = ScreenSaver.Restore(out msg);
                Dialogs.Info(this, ok ? "翻页时钟" : "还原失败", msg);
                Rebuild();
            };
            btnRow.Children.Add(res);

            Button run = Ui.MakeButton("立即运行屏保", p, "primary", 13);
            run.Click += delegate { SaverLauncher.Launch(); };
            btnRow.Children.Add(run);
            btnRow.Margin = new Thickness(0, 0, 0, 10);
            body.Children.Add(btnRow);

            int ssi = Math.Max(0, Array.IndexOf(Settings.SizeKeys, cfg.SaverSize));
            UiSlider saverSizeSlider = new UiSlider(p, 0, Settings.SizeKeys.Length - 1, ssi);
            saverSizeSlider.Step = 1;
            TextBlock saverSizeVal = Ui.Text(Settings.SizeLabels[ssi] + " " + (Settings.SizeFractions[ssi] * 100).ToString("0") + "%", 12, p.Text, true);
            saverSizeSlider.ValueChanged += delegate
            {
                int idx = (int)Math.Round(saverSizeSlider.Value);
                if (idx < 0) idx = 0;
                if (idx > Settings.SizeKeys.Length - 1) idx = Settings.SizeKeys.Length - 1;
                cfg.SaverSize = Settings.SizeKeys[idx];
                saverSizeVal.Text = Settings.SizeLabels[idx] + " " + (Settings.SizeFractions[idx] * 100).ToString("0") + "%";
                cfg.NotifyLive();
            };
            saverSizeSlider.DragCompleted += delegate { cfg.NotifyChanged(); };
            body.Children.Add(SliderRow("屏保尺寸", saverSizeSlider, saverSizeVal));

            UiSlider opSlider = new UiSlider(p, 5, 100, cfg.SaverOpacity);
            TextBlock opVal = Ui.Text(cfg.SaverOpacity + "%", 12, p.Text, true);
            opSlider.ValueChanged += delegate
            {
                cfg.SaverOpacity = (int)Math.Round(opSlider.Value);
                opVal.Text = cfg.SaverOpacity + "%";
                cfg.NotifyLive();
            };
            opSlider.DragCompleted += delegate { cfg.NotifyChanged(); };
            body.Children.Add(SliderRow("屏保透明度", opSlider, opVal));

            string cur = ScreenSaver.Current();
            string status;
            if (string.IsNullOrEmpty(cur)) status = "当前：未设置屏保";
            else if (cur.IndexOf("flipcl", StringComparison.OrdinalIgnoreCase) >= 0) status = "当前：FlipClock.scr（已注册）";
            else status = "当前：" + Path.GetFileName(cur);
            TextBlock st = Ui.Text(status, 12, p.Muted, false);
            st.Margin = new Thickness(0, 2, 0, 0);
            body.Children.Add(st);
            return sec;
        }

        private void ResetClick(object sender, RoutedEventArgs e)
        {
            if (!Dialogs.Confirm(this, "恢复默认", "把所有设置恢复为默认值？")) return;
            cfg.ResetToDefaults();
            cfg.NotifyChanged();
            Rebuild();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            if (standalone)
            {
                if (Application.Current != null) Application.Current.Shutdown();
            }
        }
    }
}
