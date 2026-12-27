using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace FlipClockApp
{
    /// <summary>Small helpers: colours, typography, stylised buttons and animation primitives.</summary>
    public static class Ui
    {
        public static readonly FontFamily Family = new FontFamily("Microsoft YaHei UI");
        private static ControlTemplate _buttonTemplate;

        public static SolidColorBrush B(Color c)
        {
            return ThemeUtil.Brush(c);
        }

        public static TextBlock Text(string text, double size, Color color, bool bold)
        {
            TextBlock t = new TextBlock();
            t.Text = text;
            t.FontFamily = Family;
            t.FontSize = size;
            t.Foreground = B(color);
            t.FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal;
            t.TextWrapping = TextWrapping.NoWrap;
            return t;
        }

        public static ControlTemplate ButtonTemplate()
        {
            if (_buttonTemplate != null) return _buttonTemplate;
            string xaml =
                "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>" +
                "<Grid Background='Transparent'>" +
                "<Border x:Name='bd' CornerRadius='12' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'/>" +
                "<ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' Margin='{TemplateBinding Padding}' RecognizesAccessKey='False'/>" +
                "</Grid>" +
                "<ControlTemplate.Triggers>" +
                "<Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bd' Property='Opacity' Value='0.86'/></Trigger>" +
                "<Trigger Property='IsPressed' Value='True'><Setter TargetName='bd' Property='Opacity' Value='0.66'/></Trigger>" +
                "<Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.4'/></Trigger>" +
                "</ControlTemplate.Triggers>" +
                "</ControlTemplate>";
            _buttonTemplate = (ControlTemplate)XamlReader.Parse(xaml);
            return _buttonTemplate;
        }

        public static Button MakeButton(string text, UiPalette p, string kind, double fontSize)
        {
            Button b = new Button();
            b.Content = text;
            b.FontFamily = Family;
            b.FontSize = fontSize;
            b.Template = ButtonTemplate();
            b.Padding = new Thickness(14, 7, 14, 7);
            b.BorderThickness = new Thickness(1);
            b.Cursor = Cursors.Hand;
            b.FocusVisualStyle = null;
            b.RenderTransformOrigin = new Point(0.5, 0.5);
            b.RenderTransform = new ScaleTransform(1, 1);

            if (kind == "primary")
            {
                b.Background = B(p.Accent);
                b.Foreground = B(p.OnAccent);
                b.BorderBrush = B(p.Accent);
            }
            else if (kind == "ghost")
            {
                b.Background = Brushes.Transparent;
                b.Foreground = B(p.Text);
                b.BorderBrush = Brushes.Transparent;
            }
            else if (kind == "danger")
            {
                b.Background = B(p.Danger);
                b.Foreground = Brushes.White;
                b.BorderBrush = B(p.Danger);
            }
            else
            {
                b.Background = B(p.SurfaceAlt);
                b.Foreground = B(p.Text);
                b.BorderBrush = B(p.Stroke);
            }

            b.PreviewMouseLeftButtonDown += delegate { AnimateScale(b, 0.955, 90); };
            b.PreviewMouseLeftButtonUp += delegate { AnimateScale(b, 1.0, 160); };
            b.MouseLeave += delegate { AnimateScale(b, 1.0, 160); };
            return b;
        }

        private static void AnimateScale(Button b, double to, int ms)
        {
            ScaleTransform st = b.RenderTransform as ScaleTransform;
            if (st == null) return;
            DoubleAnimation a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms));
            a.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            st.BeginAnimation(ScaleTransform.ScaleXProperty, a);
            st.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }

        public static void AnimateOpacity(UIElement e, double from, double to, int ms, int delayMs)
        {
            DoubleAnimation a = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms));
            a.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            if (delayMs > 0) a.BeginTime = TimeSpan.FromMilliseconds(delayMs);
            e.BeginAnimation(UIElement.OpacityProperty, a);
        }

        public static void AnimateDoubleY(TranslateTransform tt, double from, double to, int ms, int delayMs)
        {
            DoubleAnimation a = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms));
            a.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            if (delayMs > 0) a.BeginTime = TimeSpan.FromMilliseconds(delayMs);
            tt.BeginAnimation(TranslateTransform.YProperty, a);
        }

        public static void AnimateDoubleX(TranslateTransform tt, double from, double to, int ms, int delayMs)
        {
            DoubleAnimation a = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms));
            a.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            if (delayMs > 0) a.BeginTime = TimeSpan.FromMilliseconds(delayMs);
            tt.BeginAnimation(TranslateTransform.XProperty, a);
        }

        public static void AnimateColor(SolidColorBrush brush, Color to, int ms)
        {
            ColorAnimation a = new ColorAnimation(to, TimeSpan.FromMilliseconds(ms));
            a.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            brush.BeginAnimation(SolidColorBrush.ColorProperty, a);
        }

        /// <summary>Rounded card used for the settings page sections.</summary>
        public static Border Section(UiPalette p, string title, out StackPanel body)
        {
            Border b = new Border();
            b.Background = B(p.Surface);
            b.BorderBrush = B(p.Stroke);
            b.BorderThickness = new Thickness(1);
            b.CornerRadius = new CornerRadius(16);
            b.Padding = new Thickness(18, 14, 18, 16);
            b.Margin = new Thickness(0, 0, 0, 14);

            StackPanel sp = new StackPanel();
            if (title != null)
            {
                TextBlock t = Text(title, 13, ThemeUtil.Mix(p.Text, p.Muted, 0.15), true);
                t.Margin = new Thickness(0, 0, 0, 10);
                sp.Children.Add(t);
            }
            body = new StackPanel();
            sp.Children.Add(body);
            b.Child = sp;
            return b;
        }

        public static StackPanel Row()
        {
            StackPanel sp = new StackPanel();
            sp.Orientation = Orientation.Horizontal;
            sp.VerticalAlignment = VerticalAlignment.Center;
            return sp;
        }

        public static Border Pill(UiPalette p, string text, out TextBlock label)
        {
            Border b = new Border();
            b.Background = B(p.SurfaceAlt);
            b.CornerRadius = new CornerRadius(8);
            b.Padding = new Thickness(10, 5, 10, 5);
            label = Text(text, 12, p.Muted, false);
            b.Child = label;
            return b;
        }

        public static DropShadowEffect Shadow()
        {
            DropShadowEffect e = new DropShadowEffect();
            e.BlurRadius = 28;
            e.ShadowDepth = 6;
            e.Direction = 270;
            e.Opacity = 0.26;
            e.Color = Colors.Black;
            return e;
        }

        /// <summary>全窗口文字渲染清晰度 + 布局取整（高 DPI / 4K 下更锐）。</summary>
        public static void Polish(Window w)
        {
            TextOptions.SetTextFormattingMode(w, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(w, TextRenderingMode.Auto);
            w.UseLayoutRounding = true;
            w.SnapsToDevicePixels = true;
        }

        /// <summary>把窗口从 Alt+Tab / Win+Tab 里隐藏（加 WS_EX_TOOLWINDOW）。</summary>
        public static void HideFromAltTab(Window w)
        {
            w.SourceInitialized += delegate
            {
                try
                {
                    IntPtr h = new System.Windows.Interop.WindowInteropHelper(w).Handle;
                    if (h != IntPtr.Zero) Native.HideFromAltTab(h);
                }
                catch { }
            };
        }
    }

    /// <summary>Apple-style pill switch with an animated knob.</summary>
    public class ToggleSwitch : FrameworkElement
    {
        public event EventHandler Toggled;
        public UiPalette Palette;
        private bool _checked;
        private readonly SolidColorBrush _track = new SolidColorBrush();

        private static readonly DependencyProperty KnobProperty =
            DependencyProperty.Register("Knob", typeof(double), typeof(ToggleSwitch),
                new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

        public ToggleSwitch(bool initial, UiPalette palette)
        {
            Palette = palette;
            _checked = initial;
            Width = 46;
            Height = 26;
            Cursor = Cursors.Hand;
            Focusable = false;
            _track.Color = initial ? palette.Accent : ThemeUtil.Mix(palette.Line, palette.Surface, 0.25);
            Knob = initial ? 1.0 : 0.0;
        }

        private double Knob
        {
            get { return (double)GetValue(KnobProperty); }
            set { SetValue(KnobProperty, value); }
        }

        public bool IsChecked
        {
            get { return _checked; }
        }

        public void SetChecked(bool v, bool animate)
        {
            _checked = v;
            if (animate)
            {
                DoubleAnimation a = new DoubleAnimation(v ? 1.0 : 0.0, TimeSpan.FromMilliseconds(160));
                a.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
                BeginAnimation(KnobProperty, a);
                Ui.AnimateColor(_track, v ? Palette.Accent : ThemeUtil.Mix(Palette.Line, Palette.Surface, 0.25), 160);
            }
            else
            {
                BeginAnimation(KnobProperty, null);
                Knob = v ? 1.0 : 0.0;
                _track.Color = v ? Palette.Accent : ThemeUtil.Mix(Palette.Line, Palette.Surface, 0.25);
            }
            InvalidateVisual();
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            SetChecked(!_checked, true);
            EventHandler h = Toggled;
            if (h != null) h(this, EventArgs.Empty);
            e.Handled = true;
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            double trackH = Math.Min(26, h);
            Rect track = new Rect(0, (h - trackH) / 2, w, trackH);
            double r = trackH / 2;
            dc.DrawRoundedRectangle(_track, null, track, r, r);
            double thumb = trackH - 6;
            double x = 3 + Knob * (w - thumb - 6);
            dc.DrawEllipse(Ui.B(Colors.White), null, new Point(x + thumb / 2, h / 2), thumb / 2, thumb / 2);
        }
    }

    /// <summary>Custom rounded slider (track + filled part + round thumb).</summary>
    public class UiSlider : FrameworkElement
    {
        public double Minimum = 0;
        public double Maximum = 100;
        public double Value;
        public double Step = 0; // >0: snap to this step (size slider); 0 = continuous
        public UiPalette Palette;
        public event EventHandler ValueChanged;
        public event EventHandler DragCompleted;
        private bool _dragging;
        private const double Pad = 12;

        public UiSlider(UiPalette p, double min, double max, double value)
        {
            Palette = p;
            Minimum = min;
            Maximum = max;
            Value = value;
            Height = 28;
            Cursor = Cursors.Hand;
            Focusable = false;
        }

        public void SetValue(double v)
        {
            if (v < Minimum) v = Minimum;
            if (v > Maximum) v = Maximum;
            if (Math.Abs(v - Value) < 0.0001) return;
            Value = v;
            InvalidateVisual();
        }

        private double XForValue(double v)
        {
            double t = (v - Minimum) / Math.Max(0.0001, Maximum - Minimum);
            return Pad + t * Math.Max(1, ActualWidth - Pad * 2);
        }

        private double ValueForX(double x)
        {
            double t = (x - Pad) / Math.Max(1, ActualWidth - Pad * 2);
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            double v = Minimum + t * (Maximum - Minimum);
            if (Step > 0.0001)
            {
                double k = Math.Round((v - Minimum) / Step);
                v = Minimum + k * Step;
                if (v < Minimum) v = Minimum;
                if (v > Maximum) v = Maximum;
            }
            return v;
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            _dragging = true;
            CaptureMouse();
            double nv = ValueForX(e.GetPosition(this).X);
            bool changed = Math.Abs(nv - Value) > 0.0001;
            SetValue(nv);
            if (changed) RaiseValue();
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_dragging) return;
            double nv = ValueForX(e.GetPosition(this).X);
            bool changed = Math.Abs(nv - Value) > 0.0001;
            SetValue(nv);
            if (changed) RaiseValue();
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (_dragging)
            {
                _dragging = false;
                ReleaseMouseCapture();
                EventHandler d = DragCompleted;
                if (d != null) d(this, EventArgs.Empty);
            }
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            if (_dragging)
            {
                _dragging = false;
                EventHandler d = DragCompleted;
                if (d != null) d(this, EventArgs.Empty);
            }
        }

        private void RaiseValue()
        {
            EventHandler h = ValueChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            InvalidateVisual();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            double cy = h / 2;
            double trackH = 4;
            // 轨道比原来更细、更贴近背景（避免一条亮线横穿卡片显得突兀）
            Color trackColor = ThemeUtil.Mix(Palette.Line, Palette.Surface, 0.55);
            Rect track = new Rect(Pad, cy - trackH / 2, Math.Max(1, w - Pad * 2), trackH);
            dc.DrawRoundedRectangle(Ui.B(trackColor), null, track, trackH / 2, trackH / 2);
            double xv = XForValue(Value);
            if (xv > Pad + 0.5)
            {
                Rect fill = new Rect(Pad, cy - trackH / 2, xv - Pad, trackH);
                dc.DrawRoundedRectangle(new SolidColorBrush(ThemeUtil.Alpha(Palette.Accent, 215)), null, fill, trackH / 2, trackH / 2);
            }
            if (Step > 0.0001)
            {
                // 分档滑条：轨道下方画一排小圆点，当前档位之前的点用强调色
                double ty = h - 4.5;
                for (double tv = Minimum; tv <= Maximum + 0.001; tv += Step)
                {
                    double tx = XForValue(tv);
                    bool active = tv <= Value + 0.001;
                    Color tc = active ? Palette.Accent : ThemeUtil.Mix(Palette.Line, Palette.Surface, 0.25);
                    double rr = active ? 1.8 : 1.4;
                    dc.DrawEllipse(Ui.B(tc), null, new Point(tx, ty), rr, rr);
                }
            }
            // 更小的圆形滑块；悬停/拖动时略微放大并填充强调色
            bool active2 = _dragging || IsMouseOver;
            double r = active2 ? 7.0 : 6.2;
            dc.DrawEllipse(Ui.B(Palette.Surface), new Pen(Ui.B(Palette.Accent), 1.6), new Point(xv, cy), r, r);
            if (active2) dc.DrawEllipse(Ui.B(Palette.Accent), null, new Point(xv, cy), r - 3.2, r - 3.2);
        }
    }

    /// <summary>替代系统滚动条的 4 DIP 圆角细指示条（可拖动/点击；滚轮仍由 ScrollViewer 处理）。</summary>
    public class SlimScrollIndicator : FrameworkElement
    {
        public ScrollViewer Target;
        public UiPalette Palette;
        private bool dragging;
        private double grab;

        public SlimScrollIndicator(ScrollViewer target, UiPalette p)
        {
            Target = target;
            Palette = p;
            Width = 14;
            HorizontalAlignment = HorizontalAlignment.Right;
            Cursor = Cursors.Hand;
            if (target != null) target.ScrollChanged += delegate { InvalidateVisual(); };
        }

        private double TrackH { get { return Math.Max(1, ActualHeight - 4); } }

        private double ThumbH()
        {
            if (Target == null) return 0;
            double ext = Target.ExtentHeight, vp = Target.ViewportHeight;
            if (ext <= vp + 0.5) return 0;
            return Math.Max(28, TrackH * vp / ext);
        }

        private double ThumbTop()
        {
            if (Target == null) return 0;
            double th = ThumbH();
            if (th <= 0) return 0;
            double max = Target.ExtentHeight - Target.ViewportHeight;
            double t = max > 0 ? Target.VerticalOffset / max : 0;
            return 2 + (TrackH - th) * t;
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (Target == null) return;
            double th = ThumbH();
            if (th <= 0) return;
            double x = (ActualWidth - 5) / 2;
            dc.DrawRoundedRectangle(Ui.B(ThemeUtil.Alpha(Palette.Line, 48)), null,
                new Rect(x, 2, 5, TrackH), 2.5, 2.5);
            dc.DrawRoundedRectangle(Ui.B(ThemeUtil.Alpha(Palette.Accent, 190)), null,
                new Rect(x, ThumbTop(), 5, th), 2.5, 2.5);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            if (Target == null) return;
            double th = ThumbH();
            if (th <= 0) return;
            double y = e.GetPosition(this).Y;
            double top = ThumbTop();
            grab = (y < top || y > top + th) ? th / 2 : y - top;
            dragging = true;
            CaptureMouse();
            Apply(y);
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging) Apply(e.GetPosition(this).Y);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (dragging) { dragging = false; ReleaseMouseCapture(); }
        }

        protected override void OnLostMouseCapture(MouseEventArgs e)
        {
            base.OnLostMouseCapture(e);
            dragging = false;
        }

        private void Apply(double y)
        {
            double th = ThumbH();
            if (th <= 0) return;
            double span = TrackH - th;
            if (span <= 0.01) { Target.ScrollToVerticalOffset(0); return; }
            double t = (y - grab - 2) / span;
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            Target.ScrollToVerticalOffset(t * (Target.ExtentHeight - Target.ViewportHeight));
            InvalidateVisual();
        }
    }
}
