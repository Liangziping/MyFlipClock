using System;
using System.Windows.Media;

namespace FlipClockApp
{
    public class ClockTheme
    {
        public Color Back;
        public Color Card;
        public Color Text;
        public Color Seam;
        public Color DateText;
        public Color Colon;
        public Color Line;

        public static ClockTheme Get(string name)
        {
            ClockTheme t = new ClockTheme();
            string key = (name ?? "").ToLowerInvariant();
            switch (key)
            {
                case "light":
                    t.Back = Color.FromRgb(233, 238, 243);
                    t.Card = Color.FromRgb(247, 250, 252);
                    t.Text = Color.FromRgb(43, 95, 138);
                    t.Seam = Color.FromRgb(198, 212, 224);
                    t.DateText = Color.FromRgb(104, 128, 143);
                    t.Colon = Color.FromRgb(52, 95, 134);
                    t.Line = Color.FromRgb(214, 225, 234);
                    break;
                case "night":
                    t.Back = Color.FromRgb(10, 16, 24);
                    t.Card = Color.FromRgb(18, 28, 40);
                    t.Text = Color.FromRgb(198, 218, 236);
                    t.Seam = Color.FromRgb(6, 10, 15);
                    t.DateText = Color.FromRgb(124, 150, 173);
                    t.Colon = Color.FromRgb(138, 180, 214);
                    t.Line = Color.FromRgb(38, 60, 80);
                    break;
                case "mist":
                    t.Back = Color.FromRgb(227, 235, 239);
                    t.Card = Color.FromRgb(243, 248, 250);
                    t.Text = Color.FromRgb(47, 95, 115);
                    t.Seam = Color.FromRgb(201, 219, 227);
                    t.DateText = Color.FromRgb(108, 133, 147);
                    t.Colon = Color.FromRgb(64, 122, 144);
                    t.Line = Color.FromRgb(194, 213, 222);
                    break;
                default: // dark —— 墨黑
                    t.Back = Color.FromRgb(15, 18, 22);
                    t.Card = Color.FromRgb(26, 31, 38);
                    t.Text = Color.FromRgb(143, 182, 217);
                    t.Seam = Color.FromRgb(12, 15, 19);
                    t.DateText = Color.FromRgb(110, 130, 150);
                    t.Colon = Color.FromRgb(143, 182, 217);
                    t.Line = Color.FromRgb(43, 54, 66);
                    break;
            }
            return t;
        }

        /// <summary>Custom theme derived from a chosen accent colour + light/dark base.</summary>
        public static ClockTheme Build(string hex, bool dark)
        {
            string h = Settings.NormalizeHex(hex);
            if (h == null) return Get("dark");
            Color c = Color.FromRgb(Convert.ToByte(h.Substring(0, 2), 16),
                Convert.ToByte(h.Substring(2, 2), 16), Convert.ToByte(h.Substring(4, 2), 16));
            ClockTheme t = new ClockTheme();
            Color white = Colors.White;
            if (dark)
            {
                t.Back = ThemeUtil.Mix(Color.FromRgb(11, 16, 22), c, 0.10);
                t.Card = ThemeUtil.Mix(Color.FromRgb(17, 22, 29), c, 0.16);
                t.Text = ThemeUtil.Mix(c, white, 0.70);
                t.Seam = ThemeUtil.Mix(t.Back, Colors.Black, 0.45);
                t.DateText = ThemeUtil.Mix(t.Text, t.Back, 0.45);
                t.Colon = ThemeUtil.Mix(c, white, 0.28);
                t.Line = ThemeUtil.Mix(t.Card, c, 0.38);
            }
            else
            {
                t.Back = ThemeUtil.Mix(white, c, 0.08);
                t.Card = ThemeUtil.Mix(white, c, 0.025);
                t.Text = ThemeUtil.Mix(c, Color.FromRgb(16, 24, 32), 0.58);
                t.Seam = ThemeUtil.Mix(t.Card, t.Text, 0.16);
                t.DateText = ThemeUtil.Mix(t.Text, t.Back, 0.40);
                t.Colon = ThemeUtil.Mix(c, Colors.Black, 0.22);
                t.Line = ThemeUtil.Mix(t.Back, t.Text, 0.22);
            }
            return t;
        }

        /// <summary>The theme for settings: custom swatch colour (if set) or the named preset.</summary>
        public static ClockTheme Resolve(Settings s)
        {
            if (s != null && !string.IsNullOrEmpty(s.ThemeColor))
                return Build(s.ThemeColor, s.ThemeDark);
            return Get(s != null ? s.Theme : "dark");
        }
    }

    /// <summary>Colour helpers shared by painter and UI.</summary>
    public static class ThemeUtil
    {
        public static SolidColorBrush Brush(Color c)
        {
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static Color Mix(Color a, Color b, double t)
        {
            if (t < 0) t = 0;
            if (t > 1) t = 1;
            return Color.FromArgb(
                (byte)Math.Round(a.A + (b.A - a.A) * t),
                (byte)Math.Round(a.R + (b.R - a.R) * t),
                (byte)Math.Round(a.G + (b.G - a.G) * t),
                (byte)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static Color Alpha(Color c, byte a)
        {
            return Color.FromArgb(a, c.R, c.G, c.B);
        }

        public static Color ContrastText(Color bg)
        {
            double lum = (0.2126 * bg.R + 0.7152 * bg.G + 0.0722 * bg.B) / 255.0;
            return lum > 0.55 ? Color.FromRgb(0x0B, 0x10, 0x17) : Colors.White;
        }

        public static string Hex(Color c)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }
    }

    /// <summary>UI colour tokens derived from the clock theme (one design language everywhere).</summary>
    public class UiPalette
    {
        public Color Page;
        public Color Surface;
        public Color SurfaceAlt;
        public Color Text;
        public Color Muted;
        public Color Stroke;
        public Color Line;
        public Color Accent;
        public Color OnAccent;
        public Color Hover;
        public Color Pressed;
        public Color Danger;
        public ClockTheme Clock;

        public static UiPalette From(Settings s)
        {
            return FromTheme(ClockTheme.Resolve(s));
        }

        public static UiPalette From(string themeName)
        {
            return FromTheme(ClockTheme.Get(themeName));
        }

        private static UiPalette FromTheme(ClockTheme t)
        {
            UiPalette p = new UiPalette();
            p.Clock = t;
            p.Page = t.Back;
            p.Surface = t.Card;
            p.SurfaceAlt = ThemeUtil.Mix(t.Card, t.Line, 0.35);
            p.Text = t.Text;
            p.Muted = t.DateText;
            p.Stroke = ThemeUtil.Alpha(t.Line, 190);
            p.Line = t.Line;
            p.Accent = t.Colon;
            p.OnAccent = ThemeUtil.ContrastText(t.Colon);
            p.Hover = ThemeUtil.Mix(t.Card, t.Line, 0.45);
            p.Pressed = ThemeUtil.Mix(t.Card, t.Line, 0.75);
            p.Danger = Color.FromRgb(196, 86, 96);
            return p;
        }
    }
}
