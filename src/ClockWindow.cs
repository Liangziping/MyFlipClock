using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace FlipClockApp
{
    /// <summary>Main desktop clock window (floating; optional always-on-top).</summary>
    public class ClockWindow : Window
    {
        private readonly Settings cfg;
        private readonly DispatcherTimer timer;
        private readonly CardAnim[] cards = new CardAnim[6];
        private ClockSurface surface;
        private System.Windows.Forms.NotifyIcon tray;
        private string dateStr = "";
        private int lastH = -1, lastM = -1, lastS = -1;
        private QuickPanel panel;
        private bool hoverHidden;
        private int topCheckTicks;
        private bool adjusting;
        private double adjustOrigX, adjustOrigY;
        private AdjustDimWindow dim;
        private AdjustBarWindow bar;
        private bool adjustFromSettings;
        private bool pendingSettingsAdjust;
        private const double ShadowInset = 28;
        private const double HoverPad = 16;

        public ClockWindow()
        {
            cfg = Settings.Current;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Title = "FlipClock";
            FontFamily = Ui.Family;
            Ui.Polish(this);
            Ui.HideFromAltTab(this);

            for (int i = 0; i < 6; i++) cards[i] = new CardAnim();
            SnapAll(DateTime.Now);

            surface = new ClockSurface();
            surface.Cfg = cfg;
            surface.Cards = cards;
            surface.DateText = dateStr;
            surface.HorizontalAlignment = HorizontalAlignment.Stretch;
            surface.VerticalAlignment = VerticalAlignment.Stretch;
            surface.MouseLeftButtonDown += OnSurfaceMouseDown;
            surface.MouseRightButtonUp += delegate { ShowQuickPanel(); };
            MouseRightButtonUp += delegate { ShowQuickPanel(); };
            Content = surface;

            Loaded += OnLoaded;
            SourceInitialized += OnSourceInitialized;
            Settings.Changed += OnSettingsChanged;
            Closed += delegate
            {
                Settings.Changed -= OnSettingsChanged;
                CompositionTarget.Rendering -= OnRendering;
                timer.Stop();
                if (tray != null) { try { tray.Visible = false; tray.Dispose(); } catch { } }
                try { if (dim != null) dim.Close(); } catch { }
                try { if (bar != null) bar.Close(); } catch { }
            };

            Activated += delegate
            {
                if (adjusting) { if (bar != null) bar.RaiseAbove(); }
                else if (EffectiveTopmost) ApplyTopmost();
            };

            PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (adjusting && e.Key == Key.Escape) { FinishPositionAdjust(false); e.Handled = true; }
                else if (adjusting && e.Key == Key.Enter) { FinishPositionAdjust(true); e.Handled = true; }
            };
            DpiChanged += delegate { ApplyAll(); };

            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(500); // 兜底；动画由 CompositionTarget.Rendering 按屏幕刷新率驱动
            timer.Tick += Tick;
            timer.Start();
            CompositionTarget.Rendering += OnRendering;
        }

        private void OnRendering(object sender, EventArgs e)
        {
            if (IsLoaded) Tick(null, EventArgs.Empty);
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            IntPtr hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            try { Native.SetClickThrough(hwnd, cfg.ClickThrough); } catch { }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            BuildTray();
            ApplyAll();
            if (Program.DumpGeometry) { DumpGeometry(); Close(); return; }
            surface.Opacity = 0;
            Ui.AnimateOpacity(surface, 0, 1, 200, 0);
        }

        private void BuildTray()
        {
            try
            {
                System.Drawing.Icon ico = System.Drawing.Icon.ExtractAssociatedIcon(
                    System.Reflection.Assembly.GetExecutingAssembly().Location);
                tray = new System.Windows.Forms.NotifyIcon();
                tray.Icon = ico;
                tray.Text = "FlipClock";
                tray.MouseClick += delegate(object s, System.Windows.Forms.MouseEventArgs e) { ShowQuickPanel(); };
                tray.Visible = true;
            }
            catch { }
        }

        private void SnapAll(DateTime t)
        {
            cards[0].Snap(t.Hour / 10);
            cards[1].Snap(t.Hour % 10);
            cards[2].Snap(t.Minute / 10);
            cards[3].Snap(t.Minute % 10);
            cards[4].Snap(t.Second / 10);
            cards[5].Snap(t.Second % 10);
            lastH = t.Hour; lastM = t.Minute; lastS = t.Second;
            dateStr = ClockPainter.FormatDate(t);
            if (surface != null) surface.DateText = dateStr;
        }

        private double DipScale()
        {
            try
            {
                System.Windows.DpiScale dpi = VisualTreeHelper.GetDpi(this);
                return dpi.PixelsPerInchX > 0 ? 96.0 / dpi.PixelsPerInchX : 1.0;
            }
            catch { return 1.0; }
        }

        private bool EffectiveTopmost { get { return cfg.Topmost || adjusting; } }

        private void ApplyAll()
        {
            Rect wa = SystemParameters.WorkArea;

            Topmost = EffectiveTopmost;
            Background = Brushes.Transparent;

            double margin = Placement.SafeMargin(wa, cfg.Margin);
            Size content = ClockPainter.Measure(cfg, new Size(wa.Width, wa.Height), margin);
            Size winSize = new Size(content.Width + ShadowInset * 2, content.Height + ShadowInset * 2);
            Rect r = Placement.Place(winSize, cfg.PosX, cfg.PosY, wa, margin);
            Left = r.X;
            Top = r.Y;
            Width = r.Width;
            Height = r.Height;
            surface.Floating = true;
            surface.ShadowInset = ShadowInset;
            surface.Effect = Ui.Shadow();
            surface.MaxCardHeight = 0;

            try { Opacity = adjusting ? 1.0 : Math.Min(1.0, Math.Max(0.05, cfg.Opacity / 100.0)); } catch { }

            IntPtr hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                try { Native.SetClickThrough(hwnd, cfg.ClickThrough && !adjusting); } catch { }
                ApplyTopmost();
            }

            if (adjusting && bar != null) bar.RaiseAbove();

            surface.InvalidateVisual();

            if (!cfg.AutoHide) ResetHoverHide();
        }

        /// <summary>置顶开关：除 WPF Topmost 外，再用 SetWindowPos 把窗口压到 TOPMOST 带的最上面。</summary>
        private void ApplyTopmost()
        {
            try
            {
                IntPtr hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero) Native.SetWindowTopmost(hwnd, EffectiveTopmost);
            }
            catch { }
        }

        private void EnsureTopmostStillSet()
        {
            if (!EffectiveTopmost) return;
            try
            {
                IntPtr hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                if (hwnd == IntPtr.Zero) return;
                int ex = Native.GetWindowLong(hwnd, Native.GWL_EXSTYLE);
                if ((ex & Native.WS_EX_TOPMOST) == 0) ApplyTopmost();
            }
            catch { }
        }

        /// <summary>悬停自动隐藏：光标进入时钟（外扩 16 DIP）就淡出，离开再淡入。</summary>
        private void CheckHoverHide()
        {
            double scale = DipScale();
            System.Drawing.Point cp = System.Windows.Forms.Cursor.Position;
            double cx = cp.X * scale;
            double cy = cp.Y * scale;
            bool inside = cx >= Left - HoverPad && cx <= Left + Width + HoverPad
                       && cy >= Top - HoverPad && cy <= Top + Height + HoverPad;
            if (inside == hoverHidden) return;
            hoverHidden = inside;
            Ui.AnimateOpacity(surface, surface.Opacity, inside ? 0.0 : 1.0, 160, 0);
            if (!inside && EffectiveTopmost) ApplyTopmost();
        }

        private void ResetHoverHide()
        {
            if (!hoverHidden) return;
            hoverHidden = false;
            surface.BeginAnimation(UIElement.OpacityProperty, null);
            surface.Opacity = 1.0;
        }

        private void OnSettingsChanged(object sender, EventArgs e)
        {
            ApplyAll();
        }

        private void OnSurfaceMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left) return;
            try { DragMove(); } catch { }

            Rect wa = SystemParameters.WorkArea;
            double margin = Placement.SafeMargin(wa, cfg.Margin);
            cfg.PosX = Placement.AnchorFromPosition(Left, wa.X, wa.Width, Width, margin);
            cfg.PosY = Placement.AnchorFromPosition(Top, wa.Y, wa.Height, Height, margin);
            cfg.NotifyChanged();
        }

        private void FlipIfChanged(int index, int oldValue, int newValue, int nowMs)
        {
            if (oldValue == newValue) return;
            // 翻页动画已停用：直接切数字（动画实现保留，ClockPainter.FlipAnimationEnabled 置 true 可恢复）
            if (!ClockPainter.FlipAnimationEnabled) { cards[index].Snap(newValue); return; }
            if (index >= 4 && !cfg.ShowSeconds) { cards[index].Snap(newValue); return; }
            cards[index].Flip(oldValue, newValue, nowMs);
        }

        private void Tick(object sender, EventArgs e)
        {
            int nowMs = Environment.TickCount;
            DateTime now = DateTime.Now;
            int h = now.Hour, m = now.Minute, s = now.Second;

            bool changed = false;
            if (h != lastH || m != lastM || s != lastS)
            {
                if (lastH < 0) SnapAll(now);
                else
                {
                    FlipIfChanged(0, lastH / 10, h / 10, nowMs);
                    FlipIfChanged(1, lastH % 10, h % 10, nowMs);
                    FlipIfChanged(2, lastM / 10, m / 10, nowMs);
                    FlipIfChanged(3, lastM % 10, m % 10, nowMs);
                    FlipIfChanged(4, lastS / 10, s / 10, nowMs);
                    FlipIfChanged(5, lastS % 10, s % 10, nowMs);
                }
                lastH = h; lastM = m; lastS = s;
                dateStr = ClockPainter.FormatDate(now);
                surface.DateText = dateStr;
                changed = true;
            }

            bool animating = false;
            bool justFinished = false;
            for (int i = 0; i < 6; i++)
            {
                bool wasActive = cards[i].Active;
                cards[i].Advance(nowMs);
                if (cards[i].Active) animating = true;
                else if (wasActive) justFinished = true;
            }

            if (IsLoaded)
            {
                if (!adjusting)
                {
                    if (cfg.AutoHide) CheckHoverHide();
                    else ResetHoverHide();
                }
            }

            // 定期检查置顶位是否被系统/别的程序弄丢（约 3 秒一次），丢了就重新压上去
            topCheckTicks++;
            if (topCheckTicks >= 180)
            {
                topCheckTicks = 0;
                EnsureTopmostStillSet();
            }

            if (changed || animating || justFinished) surface.InvalidateVisual();
        }

        private void ShowQuickPanel()
        {
            // 全局只允许一个快捷面板：即使同时存在多个时钟窗口，也不会重复弹出第二个面板
            Window openPanel = (panel != null && panel.IsVisible) ? (Window)panel : null;
            if (Application.Current != null)
            {
                foreach (Window w in Application.Current.Windows)
                {
                    if (w is QuickPanel && w.IsVisible) { openPanel = w; break; }
                }
            }
            if (openPanel != null) { openPanel.Activate(); return; }
            panel = new QuickPanel(OpenSettings);
            panel.Show();
            panel.Activate();
            try
            {
                IntPtr panelHwnd = new System.Windows.Interop.WindowInteropHelper(panel).Handle;
                if (panelHwnd != IntPtr.Zero) Native.SetForegroundWindow(panelHwnd);
            }
            catch { }
            panel.UpdateLayout();
            double scale = DipScale();
            System.Drawing.Point cp = System.Windows.Forms.Cursor.Position;
            double x = cp.X * scale;
            double y = cp.Y * scale;
            Rect wa = SystemParameters.WorkArea;
            double pw = panel.ActualWidth > 0 ? panel.ActualWidth : 380;
            double ph = panel.ActualHeight > 0 ? panel.ActualHeight : 480;
            double l = x - 24;
            double t = y + 12;
            if (l + pw > wa.Right - 8) l = wa.Right - pw - 8;
            if (t + ph > wa.Bottom - 8) t = y - ph - 12;
            if (l < wa.Left + 8) l = wa.Left + 8;
            if (t < wa.Top + 8) t = wa.Top + 8;
            panel.Left = l;
            panel.Top = t;
        }

        private void OpenSettings()
        {
            SettingsWindow sw = new SettingsWindow(false);
            sw.Owner = this;
            sw.AdjustPositionRequested += delegate { pendingSettingsAdjust = true; sw.Close(); };
            sw.ShowDialog();
            ApplyAll();
            if (pendingSettingsAdjust)
            {
                pendingSettingsAdjust = false;
                BeginPositionAdjust();
            }
        }

        private void BeginPositionAdjust()
        {
            Trace("Begin enter adjusting=" + adjusting);
            if (adjusting) return;
            adjusting = true;
            adjustFromSettings = true;
            adjustOrigX = cfg.PosX;
            adjustOrigY = cfg.PosY;

            ResetHoverHide();
            try { Topmost = true; } catch { }
            IntPtr hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero) try { Native.SetClickThrough(hwnd, false); } catch { }
            try { Opacity = 1.0; } catch { }
            surface.SetHighlight(true);

            double scale = DipScale();
            System.Drawing.Rectangle px = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            Rect screen = new Rect(px.X * scale, px.Y * scale, px.Width * scale, px.Height * scale);
            dim = new AdjustDimWindow(screen);
            dim.Show();
            dim.Root.Opacity = 0;
            Ui.AnimateOpacity(dim.Root, 0, 0.58, 180, 0);
            dim.MouseLeftButtonDown += delegate
            {
                Trace("dim click");
                ApplyTopmost();
                if (bar != null) bar.RaiseAbove();
            };

            ApplyTopmost(); // 时钟压到变暗层上面

            UiPalette pal = UiPalette.From(cfg);
            bar = new AdjustBarWindow(pal,
                delegate { Trace("bar confirm click"); FinishPositionAdjust(true); },
                delegate { Trace("bar cancel click"); FinishPositionAdjust(false); });
            bar.Show();
            bar.UpdateLayout();
            Rect wa = SystemParameters.WorkArea;
            bar.Left = wa.Left + (wa.Width - bar.ActualWidth) / 2;
            bar.Top = wa.Bottom - bar.ActualHeight - 28;
            bar.Activate();
            Trace("Begin shown dim=" + (dim != null) + " bar=" + (bar != null) + " dimVisible=" + (dim != null && dim.IsVisible));
        }

        private void FinishPositionAdjust(bool confirm)
        {
            Trace("Finish enter confirm=" + confirm + " adjusting=" + adjusting);
            if (!adjusting) return;
            adjusting = false;

            if (confirm)
            {
                Rect wa = SystemParameters.WorkArea;
                double margin = Placement.SafeMargin(wa, cfg.Margin);
                cfg.PosX = Placement.AnchorFromPosition(Left, wa.X, wa.Width, Width, margin);
                cfg.PosY = Placement.AnchorFromPosition(Top, wa.Y, wa.Height, Height, margin);
            }
            else
            {
                cfg.PosX = adjustOrigX;
                cfg.PosY = adjustOrigY;
            }

            surface.SetHighlight(false);

            AdjustDimWindow d = dim;
            AdjustBarWindow b = bar;
            dim = null;
            bar = null;
            if (b != null)
            {
                UIElement bc = b.Content as UIElement;
                if (bc != null) Ui.AnimateOpacity(bc, 1, 0, 140, 0);
            }
            if (d != null) Ui.AnimateOpacity(d.Root, d.Root.Opacity, 0, 140, 0);
            DispatcherTimer once = new DispatcherTimer();
            once.Interval = TimeSpan.FromMilliseconds(150);
            once.Tick += delegate
            {
                once.Stop();
                try { if (b != null) b.Close(); } catch { }
                try { if (d != null) d.Close(); } catch { }
            };
            once.Start();

            cfg.NotifyChanged(); // ApplyAll 恢复 Topmost / 透明度 / 点击穿透
            ApplyAll();

            if (adjustFromSettings)
            {
                adjustFromSettings = false;
                OpenSettings();
            }
            Trace("Finish done");
        }

        private static void Trace(string s)
        {
            try
            {
                System.IO.File.AppendAllText(System.IO.Path.Combine(Settings.AppDir(), "adjust-trace.log"),
                    DateTime.Now.ToString("HH:mm:ss.fff") + " " + s + "\r\n", new System.Text.UTF8Encoding(false));
            }
            catch { }
        }

        private void DumpGeometry()
        {
            try
            {
                double scale = DipScale();
                System.Windows.Forms.Screen scr = System.Windows.Forms.Screen.PrimaryScreen;
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                sb.AppendLine("time=" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.AppendLine("screen.dip=" + SystemParameters.PrimaryScreenWidth + "x" + SystemParameters.PrimaryScreenHeight);
                sb.AppendLine("scale=" + scale);
                sb.AppendLine("bounds=" + Left + "," + Top + "," + Width + "," + Height);
                sb.AppendLine("topmost=" + Topmost + " opacity=" + Opacity);
                sb.AppendLine("surfaceFloating=" + surface.Floating + " maxCard=" + surface.MaxCardHeight);
                System.IO.File.WriteAllText(System.IO.Path.Combine(Settings.AppDir(), "geometry.log"),
                    sb.ToString(), new System.Text.UTF8Encoding(false));
            }
            catch { }
        }
    }

    /// <summary>Apple-style quick panel shown from the tray icon or by right-clicking the clock.</summary>
    public class QuickPanel : Window
    {
        private readonly Settings cfg;
        private readonly UiPalette p;
        private readonly Action openSettings;
        private bool everActive;
        private bool closingPanel;

        public QuickPanel(Action openSettings)
        {
            cfg = Settings.Current;
            p = UiPalette.From(cfg);
            this.openSettings = openSettings;

            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            Topmost = true;
            WindowStartupLocation = WindowStartupLocation.Manual;
            SizeToContent = SizeToContent.WidthAndHeight;
            FontFamily = Ui.Family;
            Title = "FlipClock";
            Ui.Polish(this);
            Ui.HideFromAltTab(this);
            Activated += delegate { everActive = true; };
            // Close() 时窗口还会再触发一次 Deactivated；不设 guard 会在关闭过程中二次 Close 抛异常。
            Deactivated += delegate
            {
                if (everActive && !closingPanel)
                {
                    closingPanel = true;
                    try { Close(); } catch { }
                }
            };
            PreviewKeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) Close(); };
            Build();
            Loaded += delegate { Ui.AnimateOpacity(Content as UIElement, 0, 1, 100, 0); };
        }

        private FrameworkElement RowFor(string label, FrameworkElement control)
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

        private void Build()
        {
            Border shell = new Border();
            shell.Margin = new Thickness(22);
            shell.CornerRadius = new CornerRadius(18);
            shell.Background = Ui.B(p.Surface);
            shell.BorderBrush = Ui.B(p.Stroke);
            shell.BorderThickness = new Thickness(1);
            shell.Effect = Ui.Shadow();
            shell.Padding = new Thickness(18, 14, 18, 16);
            shell.Width = 372;
            shell.SizeChanged += delegate
            {
                if (shell.ActualWidth > 1 && shell.ActualHeight > 1)
                    shell.Clip = Squircle.Rect(new Rect(0, 0, shell.ActualWidth, shell.ActualHeight), 18);
            };

            StackPanel root = new StackPanel();

            TextBlock title = Ui.Text("FlipClock", 15, p.Text, true);
            title.Margin = new Thickness(0, 0, 0, 10);
            root.Children.Add(title);

            // 置顶开关（替代原来的三模式）
            root.Children.Add(ToggleRow("窗口置顶", cfg.Topmost, delegate(bool v)
            {
                cfg.Topmost = v;
                cfg.NotifyChanged();
            }));

            // theme swatches（4 个命名主题 + 收藏的快捷色）；快捷面板不加尺寸/透明度滑条
            WrapPanel swatches = new WrapPanel();
            swatches.Margin = new Thickness(0, 0, 0, 4);
            for (int i = 0; i < Settings.ThemeKeys.Length; i++)
            {
                string key = Settings.ThemeKeys[i];
                ThemeSwatch sw = new ThemeSwatch(ClockTheme.Get(key));
                sw.Selected = string.IsNullOrEmpty(cfg.ThemeColor) && cfg.Theme == key;
                sw.Width = 76;
                sw.Height = 36;
                sw.Margin = new Thickness(0, 0, 6, 6);
                sw.MouseLeftButtonUp += delegate
                {
                    cfg.Theme = key;
                    cfg.ThemeColor = "";
                    cfg.NotifyChanged();
                    Close();
                };
                swatches.Children.Add(sw);
            }
            foreach (string hx0 in cfg.FavoriteColors)
            {
                string hx = hx0;
                ThemeSwatch sw = new ThemeSwatch(ClockTheme.Build(hx, cfg.ThemeDark));
                sw.Selected = string.Equals(cfg.ThemeColor, hx, StringComparison.OrdinalIgnoreCase);
                sw.Width = 76;
                sw.Height = 36;
                sw.Margin = new Thickness(0, 0, 6, 6);
                sw.ToolTip = "#" + hx;
                sw.MouseLeftButtonUp += delegate
                {
                    cfg.ThemeColor = hx;
                    cfg.NotifyChanged();
                    Close();
                };
                swatches.Children.Add(sw);
            }
            root.Children.Add(swatches);

            // toggles
            root.Children.Add(ToggleRow("显示秒", cfg.ShowSeconds, delegate(bool v) { cfg.ShowSeconds = v; cfg.NotifyChanged(); }));
            root.Children.Add(ToggleRow("显示日期", cfg.ShowDate, delegate(bool v) { cfg.ShowDate = v; cfg.NotifyChanged(); }));
            root.Children.Add(ToggleRow("点击穿透", cfg.ClickThrough, delegate(bool v)
            {
                cfg.ClickThrough = v;
                cfg.NotifyChanged();
            }));
            root.Children.Add(ToggleRow("悬停自动隐藏", cfg.AutoHide, delegate(bool v)
            {
                cfg.AutoHide = v;
                cfg.NotifyChanged();
            }));

            StackPanel btns = Ui.Row();
            btns.Margin = new Thickness(0, 8, 0, 0);
            Button run = Ui.MakeButton("立即运行屏保", p, "secondary", 13);
            run.Margin = new Thickness(0, 0, 6, 0);
            run.Click += delegate { Close(); SaverLauncher.Launch(); };
            btns.Children.Add(run);
            Button set = Ui.MakeButton("设置…", p, "primary", 13);
            set.Margin = new Thickness(0, 0, 6, 0);
            set.Click += delegate { Close(); if (openSettings != null) openSettings(); };
            btns.Children.Add(set);
            Button exit = Ui.MakeButton("退出", p, "ghost", 13);
            exit.Click += delegate { Close(); Application.Current.Shutdown(); };
            btns.Children.Add(exit);
            root.Children.Add(btns);

            shell.Child = root;
            Content = shell;
        }

        private FrameworkElement ToggleRow(string label, bool value, Action<bool> set)
        {
            return RowFor(label, MakeToggle(value, set));
        }

        private ToggleSwitch MakeToggle(bool value, Action<bool> set)
        {
            ToggleSwitch ts = new ToggleSwitch(value, p);
            ts.Toggled += delegate { set(ts.IsChecked); };
            return ts;
        }
    }
}
