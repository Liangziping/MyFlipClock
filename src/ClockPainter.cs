using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace FlipClockApp
{
    /// <summary>One digit card. P is the flip progress: 0 = fully showing From, 1 = showing To.</summary>
    public class CardAnim
    {
        public int From;
        public int To;
        public double P = 1.0;
        public bool Active;
        public int StartMs;
        public const int DurationMs = 420;

        public void Snap(int value)
        {
            From = value;
            To = value;
            P = 1.0;
            Active = false;
        }

        public void Flip(int oldValue, int newValue, int nowMs)
        {
            From = oldValue;
            To = newValue;
            P = 0.0;
            Active = true;
            StartMs = nowMs;
        }

        public void Advance(int nowMs)
        {
            if (!Active) return;
            double e = (nowMs - StartMs) / (double)DurationMs;
            if (e >= 1.0)
            {
                P = 1.0;
                Active = false;
                From = To;
            }
            else if (e > 0)
            {
                P = e;
            }
        }
    }

    internal static class ClockFonts
    {
        public static readonly Typeface Digit = new Typeface(new FontFamily("Bahnschrift"), FontStyles.Normal,
            FontWeights.Bold, FontStretches.Normal);
        public static readonly Typeface Cjk = new Typeface(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    }

    public static class ClockPainter
    {
        /// <summary>翻页动画总开关。当前版本已停用（只直接切数字）；动画代码保留，改回 true 即可恢复。</summary>
        public static readonly bool FlipAnimationEnabled = false;

        public const double CardWFactor = 0.70;
        public const double PairGapFactor = 0.035;
        public const double ColonFactor = 0.32;
        public const double DateFactor = 0.14;
        public const double PadXFactor = 0.08;
        public const double PadTopFactor = 0.07;
        public const double PadBottomFactor = 0.03;
        // 极简档的上下边距对称（否则下边沿只有 0.03×牌面高，会显得很薄）
        public const double MinimalPadBottomFactor = 0.07;
        // Below this size → 极简档（80 DIP：xxs@125%≈58 DIP 触发；xs@125%≈82 DIP 保留细节）
        public const double MinDetailCardH = 80.0;
        public const double WindowRadius = 28.0;

        private static readonly Dictionary<string, Geometry> DigitCache = new Dictionary<string, Geometry>();

        public static double SizeFraction(string size)
        {
            int i = Array.IndexOf(Settings.SizeKeys, size);
            if (i >= 0) return Settings.SizeFractions[i];
            return 0.26;
        }

        private static double UnitsPerPair()
        {
            return CardWFactor * 2.0 + PairGapFactor;
        }

        public static int Pairs(bool showSeconds)
        {
            return showSeconds ? 3 : 2;
        }

        /// <summary>Window size that the clock wants for the given work area (DIP).</summary>
        public static Size Measure(Settings s, Size area, double margin)
        {
            int pairs = Pairs(s.ShowSeconds);
            double units = UnitsPerPair() * pairs + ColonFactor * (pairs - 1) + 2.0 * PadXFactor;
            double availW = (area.Width - margin * 2.0) / units;
            double maxH = Math.Max(1.0, area.Height - margin * 2.0);
            double dateF = s.ShowDate ? DateFactor : 0.0;
            double heightF = PadTopFactor + 1.0 + dateF + PadBottomFactor;
            double cardH = area.Height * SizeFraction(s.Size);
            cardH = Math.Min(cardH, Math.Min(availW, maxH / heightF));
            if (cardH < MinDetailCardH)
            {
                // 极简档：不显示日期，上下边距对称
                heightF = PadTopFactor + 1.0 + MinimalPadBottomFactor;
                cardH = area.Height * SizeFraction(s.Size);
                cardH = Math.Min(cardH, Math.Min(availW, maxH / heightF));
            }
            if (cardH < 26)
            {
                cardH = 26;
                heightF = PadTopFactor + 1.0 + MinimalPadBottomFactor;
            }
            return new Size(cardH * units, cardH * heightF);
        }

        public static string FormatDate(DateTime t)
        {
            return t.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture) + " · "
                + t.ToString("dddd", CultureInfo.GetCultureInfo("zh-CN"));
        }

        /// <summary>Height of the digit cards that PaintContent would use for this window.</summary>
        public static double CardHeightFor(Size bounds, bool showSeconds, bool showDate, double maxCardHeight)
        {
            bool dateOn;
            return ComputeCardHeight(bounds, showSeconds, showDate, maxCardHeight, out dateOn);
        }

        private static double ComputeCardHeight(Size bounds, bool showSeconds, bool showDate,
            double maxCardHeight, out bool dateOn)
        {
            int pairs = Pairs(showSeconds);
            double units = UnitsPerPair() * pairs + ColonFactor * (pairs - 1);
            double wUnits = units + 2.0 * PadXFactor;
            double dateF = showDate ? DateFactor : 0.0;
            double hUnits = PadTopFactor + 1.0 + dateF + PadBottomFactor;
            double h = Math.Min(bounds.Height / hUnits, bounds.Width / wUnits);
            if (maxCardHeight > 8.0) h = Math.Min(h, maxCardHeight);
            dateOn = showDate && h >= MinDetailCardH;
            if (h < MinDetailCardH)
            {
                dateOn = false;
                hUnits = PadTopFactor + 1.0 + MinimalPadBottomFactor;
                h = Math.Min(bounds.Height / hUnits, bounds.Width / wUnits);
                if (maxCardHeight > 8.0) h = Math.Min(h, maxCardHeight);
            }
            return h;
        }

        /// <summary>Draws the clock content (transparent background) inside bounds.</summary>
        public static void PaintContent(DrawingContext dc, Rect bounds, CardAnim[] cards,
            bool showSeconds, bool showDate, string dateText, Settings s, double maxCardHeight)
        {
            ClockTheme th = ClockTheme.Resolve(s);
            int pairs = Pairs(showSeconds);
            double units = UnitsPerPair() * pairs + ColonFactor * (pairs - 1);
            bool dateOn;
            double cardH = ComputeCardHeight(bounds.Size, showSeconds, showDate, maxCardHeight, out dateOn);
            if (cardH < 8) return;
            bool details = cardH >= MinDetailCardH;

            double cardW = cardH * CardWFactor;
            double pairGap = cardH * PairGapFactor;
            double colonW = cardH * ColonFactor;
            double dateH = dateOn ? cardH * DateFactor : 0;
            double padX = cardH * PadXFactor;
            double padTop = cardH * PadTopFactor;
            double padBottom = cardH * (details ? PadBottomFactor : MinimalPadBottomFactor);
            double clockW = cardH * units;
            double totalW = clockW + padX * 2;
            double totalH = padTop + cardH + dateH + padBottom;
            double ox = bounds.X + (bounds.Width - totalW) / 2 + padX;
            double oy = bounds.Y + (bounds.Height - totalH) / 2 + padTop;

            double x = ox;
            for (int p = 0; p < pairs; p++)
            {
                int i0 = p * 2;
                DrawCard(dc, new Rect(x, oy, cardW, cardH), cards[i0], th, details);
                x += cardW + pairGap;
                DrawCard(dc, new Rect(x, oy, cardW, cardH), cards[i0 + 1], th, details);
                x += cardW;

                if (p < pairs - 1)
                {
                    double dot = Math.Max(3.0, cardH * 0.062);
                    double cx = x + colonW / 2;
                    double y1 = oy + cardH * 0.31;
                    double y2 = oy + cardH * 0.57;
                    SolidColorBrush cb = ThemeUtil.Brush(th.Colon);
                    dc.DrawEllipse(cb, null, new Point(cx, y1 + dot / 2), dot / 2, dot / 2);
                    dc.DrawEllipse(cb, null, new Point(cx, y2 + dot / 2), dot / 2, dot / 2);
                    x += colonW;
                }
            }

            if (dateOn && dateH > 4)
            {
                DrawDate(dc, dateText, new Rect(ox, oy + cardH, clockW, dateH), th);
            }
        }

        /// <summary>Floating window: rounded (squircle) panel + soft shadow room + content.</summary>
        public static void PaintFloating(DrawingContext dc, Rect totalBounds, double shadowInset, CardAnim[] cards,
            bool showSeconds, bool showDate, string dateText, Settings s, double maxCardHeight)
        {
            ClockTheme th = ClockTheme.Resolve(s);
            Rect panel = totalBounds;
            panel.Inflate(-shadowInset, -shadowInset);
            if (panel.Width < 2 || panel.Height < 2) return;
            double radius = Math.Min(WindowRadius, Math.Min(panel.Width, panel.Height) / 2);
            Geometry shape = Squircle.Rect(panel, radius);
            dc.DrawGeometry(ThemeUtil.Brush(th.Back), null, shape);
            dc.PushClip(shape);
            PaintContent(dc, panel, cards, showSeconds, showDate, dateText, s, maxCardHeight);
            dc.Pop();
            Pen edge = new Pen(ThemeUtil.Brush(ThemeUtil.Alpha(th.Line, 170)), 1.0);
            dc.DrawGeometry(null, edge, shape);
        }

        private static void DrawDate(DrawingContext dc, string text, Rect strip, ClockTheme th)
        {
            if (string.IsNullOrEmpty(text) || strip.Height < 4) return;
            FormattedText ft = new FormattedText(text, CultureInfo.GetCultureInfo("zh-CN"),
                FlowDirection.LeftToRight, ClockFonts.Cjk, 100.0, ThemeUtil.Brush(th.DateText), 1.0);
            Geometry g = ft.BuildGeometry(new Point(0, 0));
            EnsureNonzero(g);
            Rect b = g.Bounds;
            if (b.Width < 0.01 || b.Height < 0.01) return;
            double k = Math.Min(strip.Height * 0.74 / b.Height, strip.Width * 0.80 / b.Width);
            TransformGroup tg = new TransformGroup();
            tg.Children.Add(new ScaleTransform(k, k));
            tg.Children.Add(new TranslateTransform(
                strip.X + strip.Width / 2 - (b.X + b.Width / 2) * k,
                strip.Y + strip.Height / 2 - (b.Y + b.Height / 2) * k));
            g.Transform = tg;
            dc.DrawGeometry(ThemeUtil.Brush(th.DateText), null, g);
        }

        private static void DrawCard(DrawingContext dc, Rect r, CardAnim a, ClockTheme th, bool details)
        {
            double w = r.Width, h = r.Height, half = h / 2.0;
            double radius = Math.Min(46.0, Math.Max(3.0, h * 0.17));
            Geometry shape = Squircle.Rect(r, radius);
            SolidColorBrush cardBrush = ThemeUtil.Brush(th.Card);
            SolidColorBrush textBrush = ThemeUtil.Brush(th.Text);
            dc.DrawGeometry(cardBrush, null, shape);

            Geometry toG = DigitGeometry(a.To, w, h, th.Text);
            bool flips = a.Active && a.From != a.To;
            Geometry fromG = flips ? DigitGeometry(a.From, w, h, th.Text) : null;

            dc.PushClip(shape);
            dc.PushTransform(new TranslateTransform(r.X, r.Y));

            if (!flips || fromG == null || toG == null)
            {
                if (toG != null) dc.DrawGeometry(textBrush, null, toG);
            }
            else
            {
                double p = a.P;
                if (p < 0) p = 0;
                if (p > 1) p = 1;
                // 参考经典翻牌钟（CSS flip clock）的 4 层纸片做法：一张翻片绕中缝的 X 轴旋转 0→180°，
                // 0–90° 看到旧数字的上半（背面不可见），90–180° 看到新数字的下半落下来盖住旧下半；
                // 同一 eased 角度驱动，加上透视收窄、明暗、中缝阴影与沿口高光。
                double e = FlipEase(p);               // smoothstep：起步慢、落下稳
                double ang = e * Math.PI;
                double sn = Math.Sin(ang);
                double cs = Math.Cos(ang);
                double px = 1.0 - 0.06 * sn;          // 透视：翻片接近竖直时横向略收窄
                double cx = w * 0.5;

                // 上半：新数字的上半先垫底，旧上半翻片绕中缝向下转；过了 90° 旧上半不再可见
                dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, half)));
                dc.DrawGeometry(textBrush, null, toG);
                if (ang < Math.PI / 2)
                {
                    double scTop = cs > 0 ? cs : 0.0;
                    dc.PushTransform(new ScaleTransform(px, scTop, cx, half));
                    dc.DrawGeometry(textBrush, null, fromG);
                    dc.Pop();
                    double flapTop = half - half * scTop;
                    DrawFlipShade(dc, new Rect(0, flapTop, w, half * scTop), 0.40 * sn);
                    if (flapTop > 1.0)
                        dc.DrawLine(new Pen(HighlightBrush(th), 1.0), new Point(w * 0.16, flapTop), new Point(w * 0.84, flapTop));
                }
                dc.Pop();

                // 下半：旧下半在底下；90° 后新数字的下半从中缝落下来，盖住旧下半
                dc.PushClip(new RectangleGeometry(new Rect(0, half, w, half)));
                dc.DrawGeometry(textBrush, null, fromG);
                if (ang >= Math.PI / 2)
                {
                    double sc = -cs; // 0 -> 1
                    if (sc < 0) sc = 0.0;
                    dc.PushTransform(new ScaleTransform(px, sc, cx, half));
                    dc.DrawGeometry(textBrush, null, toG);
                    dc.Pop();
                    DrawFlipShade(dc, new Rect(0, half, w, half * sc), 0.30 * (1.0 - sc));
                    double edgeY = half + half * sc;
                    if (edgeY < h - 1.0)
                        dc.DrawLine(new Pen(HighlightBrush(th), 1.0), new Point(w * 0.16, edgeY), new Point(w * 0.84, edgeY));
                }
                else if (sn > 0.01)
                {
                    // 上半还没落下时，在中缝下方投一条柔和的暗带（模拟翻片悬在上面的影子）
                    LinearGradientBrush sh = new LinearGradientBrush();
                    sh.StartPoint = new Point(0, 0);
                    sh.EndPoint = new Point(0, 1);
                    sh.GradientStops.Add(new GradientStop(Color.FromArgb((byte)Math.Min(255, (int)(64 * sn)), 0, 0, 0), 0));
                    sh.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 1));
                    dc.DrawRectangle(sh, null, new Rect(0, half, w, half * 0.45));
                }
                dc.Pop();
            }
            dc.Pop(); // translate
            dc.Pop(); // card clip

            double seamThickness = Math.Max(1.0, h / 140.0);
            Pen seamPen = new Pen(ThemeUtil.Brush(th.Seam), seamThickness);
            seamPen.StartLineCap = PenLineCap.Round;
            seamPen.EndLineCap = PenLineCap.Round;
            double cy = r.Y + h / 2;
            dc.DrawLine(seamPen, new Point(r.Left + seamThickness, cy), new Point(r.Right - seamThickness, cy));

            if (details)
            {
                Pen edge = new Pen(ThemeUtil.Brush(ThemeUtil.Alpha(th.Line, 200)), 1.0);
                dc.DrawGeometry(null, edge, shape);
            }
        }

        private static void DrawFlipShade(DrawingContext dc, Rect area, double alpha)
        {
            if (alpha <= 0.005 || area.Height <= 0.01) return;
            int a = (int)(255 * alpha);
            if (a > 220) a = 220;
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb((byte)a, 0, 0, 0)), null, area);
        }

        /// <summary>翻页的时空进度：smoothstep（0..1）。</summary>
        private static double FlipEase(double p)
        {
            if (p < 0) p = 0;
            if (p > 1) p = 1;
            return p * p * (3.0 - 2.0 * p);
        }

        /// <summary>自检用：给定进度 p 的翻片角度（度）。</summary>
        public static double FlipAngleDegreesForTest(double p)
        {
            return FlipEase(p) * 180.0;
        }

        private static Brush HighlightBrush(ClockTheme th)
        {
            // 翻片沿口的 1px 高光：深色主题用白色，浅色主题用黑色；都很轻
            double lum = 0.2126 * th.Card.R + 0.7152 * th.Card.G + 0.0722 * th.Card.B;
            if (lum < 128) return new SolidColorBrush(Color.FromArgb(72, 255, 255, 255));
            return new SolidColorBrush(Color.FromArgb(46, 0, 0, 0));
        }

        // ---------- digit geometry ----------

        /// <summary>Exposed for the self test (checks the fill rule that keeps the "4" strokes solid).</summary>
        public static Geometry DigitGeometryForTest(int digit, double w, double h, Color color)
        {
            return DigitGeometry(digit, w, h, color);
        }

        private static Geometry DigitGeometry(int digit, double w, double h, Color color)
        {
            string key = digit + "|" + Math.Round(w, 1) + "|" + Math.Round(h, 1) + "|" + color;
            Geometry g;
            if (DigitCache.TryGetValue(key, out g)) return g;
            if (DigitCache.Count > 600) DigitCache.Clear();
            g = BuildDigitGeometry(digit, w, h, color);
            if (g != null)
            {
                g.Freeze();
                DigitCache[key] = g;
            }
            return g;
        }

        private static Geometry BuildDigitGeometry(int digit, double w, double h, Color color)
        {
            string txt = digit.ToString(CultureInfo.InvariantCulture);
            FormattedText ft = new FormattedText(txt, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                ClockFonts.Digit, 100.0, ThemeUtil.Brush(color), 1.0);
            Geometry g = ft.BuildGeometry(new Point(0, 0));
            EnsureNonzero(g);
            Rect b = g.Bounds;
            if (b.Width < 0.01 || b.Height < 0.01) return null;
            double k = Math.Min(w * 0.84 / b.Width, h * 0.70 / b.Height);
            TransformGroup tg = new TransformGroup();
            tg.Children.Add(new ScaleTransform(k, k));
            tg.Children.Add(new TranslateTransform(w * 0.5 - (b.X + b.Width * 0.5) * k,
                h * 0.5 - (b.Y + b.Height * 0.5) * k));
            tg.Freeze();
            g.Transform = tg;
            return g;
        }

        /// <summary>WPF geometry defaults to EvenOdd; glyph outlines need Nonzero (otherwise the "4" gets holes).</summary>
        private static void EnsureNonzero(Geometry g)
        {
            GeometryGroup gg = g as GeometryGroup;
            if (gg != null)
            {
                gg.FillRule = FillRule.Nonzero;
                foreach (Geometry c in gg.Children) EnsureNonzero(c);
                return;
            }
            PathGeometry pg = g as PathGeometry;
            if (pg != null) pg.FillRule = FillRule.Nonzero;
        }
    }

    /// <summary>FrameworkElement that renders the clock (used by all windows).</summary>
    public class ClockSurface : FrameworkElement
    {
        public Settings Cfg;
        public CardAnim[] Cards;
        public string DateText = "";
        public double MaxCardHeight;
        public bool Floating;
        public double ShadowInset = 28;
        public bool Highlight;
        public static readonly DependencyProperty HighlightOpacityProperty = DependencyProperty.Register(
            "HighlightOpacity", typeof(double), typeof(ClockSurface),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        public double HighlightOpacity
        {
            get { return (double)GetValue(HighlightOpacityProperty); }
            set { SetValue(HighlightOpacityProperty, value); }
        }

        public void SetHighlight(bool on)
        {
            Highlight = on;
            DoubleAnimation a = new DoubleAnimation(on ? 1.0 : 0.0, TimeSpan.FromMilliseconds(160));
            a.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            BeginAnimation(HighlightOpacityProperty, a);
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            Rect r = new Rect(0, 0, ActualWidth, ActualHeight);
            if (r.Width < 1 || r.Height < 1 || Cards == null || Cfg == null) return;
            if (Floating)
            {
                ClockPainter.PaintFloating(dc, r, ShadowInset, Cards, Cfg.ShowSeconds, Cfg.ShowDate, DateText, Cfg, MaxCardHeight);
                if (Highlight && HighlightOpacity > 0.001 && ShadowInset > 0)
                {
                    Rect panel = r;
                    panel.Inflate(-ShadowInset, -ShadowInset);
                    if (panel.Width > 2 && panel.Height > 2)
                    {
                        double radius = Math.Min(ClockPainter.WindowRadius, Math.Min(panel.Width, panel.Height) / 2);
                        Geometry shape = Squircle.Rect(panel, radius);
                        ClockTheme th = ClockTheme.Resolve(Cfg);
                        Pen pen = new Pen(ThemeUtil.Brush(ThemeUtil.Alpha(th.Colon, (byte)Math.Min(255, 235 * HighlightOpacity))), 2.2);
                        dc.DrawGeometry(null, pen, shape);
                    }
                }
            }
            else
                ClockPainter.PaintContent(dc, r, Cards, Cfg.ShowSeconds, Cfg.ShowDate, DateText, Cfg, MaxCardHeight);
        }
    }

    /// <summary>Placement maths shared by the live window and the self test.</summary>
    public static class Placement
    {
        public static double SafeMargin(Rect area, int configured)
        {
            double min = Math.Min(area.Width, area.Height) * 0.02;
            return Math.Max(configured, min);
        }

        public static Rect Place(Size size, double nx, double ny, Rect area, double margin)
        {
            double availW = Math.Max(1, area.Width - margin * 2);
            double availH = Math.Max(1, area.Height - margin * 2);
            double w = Math.Min(size.Width, availW);
            double h = Math.Min(size.Height, availH);
            if (nx < 0) nx = 0;
            if (nx > 1) nx = 1;
            if (ny < 0) ny = 0;
            if (ny > 1) ny = 1;
            // 锚点：0 = 贴安全边距，0.5 = 居中，1 = 贴另一侧
            double x = area.X + margin + (availW - w) * nx;
            double y = area.Y + margin + (availH - h) * ny;
            return new Rect(x, y, w, h);
        }

        /// <summary>由窗口位置反算锚点 0..1（用于拖动/调整模式保存位置）。</summary>
        public static double AnchorFromPosition(double pos, double areaStart, double areaSize, double winSize, double margin)
        {
            double span = areaSize - margin * 2 - winSize;
            if (span <= 0.0001) return 0.5;
            double t = (pos - areaStart - margin) / span;
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            return t;
        }
    }
}
