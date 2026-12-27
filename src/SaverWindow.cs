using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace FlipClockApp
{
    /// <summary>Full screen screen saver window (/s) and the little preview window (/p).</summary>
    public class SaverWindow : Window
    {
        private readonly Settings cfg;
        private readonly CardAnim[] cards = new CardAnim[6];
        private readonly DispatcherTimer timer;
        private readonly bool exitOnInput;
        private readonly IntPtr parentHandle;
        private string dateStr = "";
        private int lastH = -1, lastM = -1, lastS = -1;
        private Grid root;
        private ClockSurface surface;
        private BitmapSource backdrop;
        private bool embeddedPreview;
        private int previewTick;

        public SaverWindow(Rect boundsDip, System.Drawing.Rectangle capturePx, bool exitOnInput, IntPtr parentHandle)
        {
            cfg = Settings.Current;
            this.exitOnInput = exitOnInput;
            this.parentHandle = parentHandle;

            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = boundsDip.X;
            Top = boundsDip.Y;
            Width = boundsDip.Width;
            Height = boundsDip.Height;
            Title = "FlipClock";
            Background = Brushes.Black;
            FontFamily = Ui.Family;
            Ui.Polish(this);
            Ui.HideFromAltTab(this);

            for (int i = 0; i < 6; i++) cards[i] = new CardAnim();
            SnapAll(DateTime.Now);

            if (exitOnInput && parentHandle == IntPtr.Zero) Topmost = true;

            root = new Grid();
            root.Background = ThemeUtil.Brush(ClockTheme.Resolve(cfg).Back);

            if (capturePx.Width > 0 && capturePx.Height > 0)
            {
                backdrop = Backdrop.Build(capturePx.X, capturePx.Y, capturePx.Width, capturePx.Height);
                if (backdrop != null)
                {
                    Image img = new Image();
                    img.Source = backdrop;
                    img.Stretch = Stretch.Fill;
                    img.IsHitTestVisible = false;
                    root.Children.Add(img);
                }
            }

            // 整屏主题色蒙版：在模糊截图之上、时钟之下。深色主题更深，浅色主题更浅，色相跟当前主题色
            if (backdrop != null)
            {
                Rectangle veil = new Rectangle();
                veil.Fill = ThemeUtil.Brush(ComputeVeilColor(cfg));
                veil.Opacity = ComputeVeilAlpha(cfg);
                veil.IsHitTestVisible = false;
                root.Children.Add(veil);
            }

            surface = new ClockSurface();
            surface.Cfg = cfg;
            surface.Cards = cards;
            surface.Floating = false;
            surface.DateText = dateStr;
            surface.Opacity = Math.Min(1.0, Math.Max(0.05, cfg.SaverOpacity / 100.0));
            surface.IsHitTestVisible = false;
            surface.HorizontalAlignment = HorizontalAlignment.Stretch;
            surface.VerticalAlignment = VerticalAlignment.Stretch;
            root.Children.Add(surface);
            Content = root;

            SizeChanged += delegate
            {
                if (surface != null && ActualHeight > 1)
                    surface.MaxCardHeight = ClockPainter.SizeFraction(cfg.SaverSize) * ActualHeight;
            };

            PreviewKeyDown += delegate(object s, KeyEventArgs e)
            {
                if (exitOnInput && parentHandle == IntPtr.Zero && e.Key == Key.Space)
                {
                    Close();
                    e.Handled = true;
                }
            };

            Loaded += OnLoaded;
            Closed += delegate
            {
                CompositionTarget.Rendering -= OnRendering;
                if (timer != null) timer.Stop();
                backdrop = null;
                try { Mouse.OverrideCursor = null; } catch { }
            };

            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(500); // 兜底；动画由 CompositionTarget.Rendering 按刷新率驱动
            timer.Tick += Tick;
            timer.Start();
            CompositionTarget.Rendering += OnRendering;
        }

        private void OnRendering(object sender, EventArgs e)
        {
            if (IsLoaded) Tick(null, EventArgs.Empty);
        }

        /// <summary>屏保整屏蒙版的颜色：当前主题底色与强调色的混色（随 ThemeColor 变化）。</summary>
        public static Color ComputeVeilColor(Settings s)
        {
            ClockTheme th = ClockTheme.Resolve(s);
            return ThemeUtil.Mix(th.Back, th.Colon, 0.28);
        }

        /// <summary>屏保整屏蒙版的不透明度：深色主题更深（0.60），浅色主题更浅（0.50）。</summary>
        public static double ComputeVeilAlpha(Settings s)
        {
            ClockTheme th = ClockTheme.Resolve(s);
            double lum = (0.299 * th.Back.R + 0.587 * th.Back.G + 0.114 * th.Back.B) / 255.0;
            return lum < 0.4 ? 0.60 : 0.50;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            surface.MaxCardHeight = ClockPainter.SizeFraction(cfg.SaverSize) * ActualHeight;
            if (parentHandle != IntPtr.Zero) AttachPreview();
            try { Mouse.OverrideCursor = Cursors.None; } catch { }

            if (exitOnInput && parentHandle == IntPtr.Zero)
            {
                try { Activate(); Focus(); } catch { }
                root.Opacity = 0;
                Ui.AnimateOpacity(root, 0, 1, 250, 0);
            }

            if (Program.DumpGeometry)
            {
                try
                {
                    double cap = ClockPainter.SizeFraction(cfg.SaverSize) * ActualHeight;
                    System.IO.File.WriteAllText(
                        System.IO.Path.Combine(Settings.AppDir(), "saver-geometry.log"),
                        "bounds=" + Left + "," + Top + "," + Width + "," + Height + "\r\nclient=" + ActualWidth + "x" + ActualHeight
                        + "\r\ncap=" + cap + "\r\nsize=" + cfg.Size + "\r\nsaversize=" + cfg.SaverSize
                        + "\r\nsaveropacity=" + cfg.SaverOpacity + "\r\nbackdrop=" + (backdrop != null) + "\r\n",
                        new System.Text.UTF8Encoding(false));
                }
                catch { }
                Close();
            }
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
        }

        private void Flip(int index, int oldValue, int newValue, int nowMs)
        {
            if (oldValue == newValue) return;
            // 翻页动画已停用：直接切数字（动画实现保留，ClockPainter.FlipAnimationEnabled 置 true 可恢复）
            if (!ClockPainter.FlipAnimationEnabled) { cards[index].Snap(newValue); return; }
            if (index >= 4 && !cfg.ShowSeconds) { cards[index].Snap(newValue); return; }
            double cap = ClockPainter.SizeFraction(cfg.SaverSize) * ActualHeight;
            if (ClockPainter.CardHeightFor(new Size(ActualWidth, ActualHeight), cfg.ShowSeconds, cfg.ShowDate, cap) < ClockPainter.MinDetailCardH)
            {
                cards[index].Snap(newValue);
                return;
            }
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
                    Flip(0, lastH / 10, h / 10, nowMs);
                    Flip(1, lastH % 10, h % 10, nowMs);
                    Flip(2, lastM / 10, m / 10, nowMs);
                    Flip(3, lastM % 10, m % 10, nowMs);
                    Flip(4, lastS / 10, s / 10, nowMs);
                    Flip(5, lastS % 10, s % 10, nowMs);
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

            if (changed || animating || justFinished) surface.InvalidateVisual();

            if (parentHandle != IntPtr.Zero)
            {
                previewTick++;
                if (previewTick >= 12)
                {
                    previewTick = 0;
                    TickPreview();
                }
            }
        }

        private void AttachPreview()
        {
            Native.RECT rc;
            if (!Native.GetClientRect(parentHandle, out rc) || rc.Width < 1 || rc.Height < 1)
            {
                Close();
                return;
            }
            IntPtr hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            if (Native.GetParent(hwnd) != parentHandle)
            {
                Native.SetParent(hwnd, parentHandle);
            }
            embeddedPreview = Native.GetParent(hwnd) == parentHandle;
            if (embeddedPreview)
            {
                Left = 0;
                Top = 0;
                Width = rc.Width;
                Height = rc.Height;
            }
            else
            {
                Native.POINT pt = new Native.POINT();
                pt.X = 0;
                pt.Y = 0;
                Native.ClientToScreen(parentHandle, ref pt);
                Topmost = true;
                Left = pt.X;
                Top = pt.Y;
                Width = rc.Width;
                Height = rc.Height;
            }
        }

        private void TickPreview()
        {
            if (!Native.IsWindow(parentHandle) || !Native.IsWindowVisible(parentHandle))
            {
                Close();
                return;
            }
            if (embeddedPreview)
            {
                IntPtr hwnd = new System.Windows.Interop.WindowInteropHelper(this).Handle;
                if (Native.GetParent(hwnd) != parentHandle) Close();
                return;
            }
            Native.RECT rc;
            if (!Native.GetClientRect(parentHandle, out rc)) { Close(); return; }
            Native.POINT pt = new Native.POINT();
            pt.X = 0;
            pt.Y = 0;
            Native.ClientToScreen(parentHandle, ref pt);
            if (Math.Abs(Left - pt.X) > 0.5) Left = pt.X;
            if (Math.Abs(Top - pt.Y) > 0.5) Top = pt.Y;
            if (Math.Abs(Width - rc.Width) > 0.5) Width = rc.Width;
            if (Math.Abs(Height - rc.Height) > 0.5) Height = rc.Height;
        }
    }
}
