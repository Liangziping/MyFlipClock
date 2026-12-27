using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace FlipClockApp
{
    /// <summary>Apple-like continuous-corner (superellipse) rounded rectangles.</summary>
    internal static class Squircle
    {
        private static readonly Dictionary<string, StreamGeometry> Cache = new Dictionary<string, StreamGeometry>();
        private const double Exp = 2.0 / 4.5; // superellipse exponent n = 4.5

        public static StreamGeometry Rect(Rect r, double radius)
        {
            if (r.Width <= 0.01 || r.Height <= 0.01) return new StreamGeometry();
            double rr = Math.Min(radius, Math.Min(r.Width, r.Height) / 2.0);
            if (rr < 0.25)
            {
                StreamGeometry simple = new StreamGeometry();
                using (StreamGeometryContext c = simple.Open())
                {
                    c.BeginFigure(new Point(r.Left, r.Top), true, true);
                    c.LineTo(new Point(r.Right, r.Top), true, true);
                    c.LineTo(new Point(r.Right, r.Bottom), true, true);
                    c.LineTo(new Point(r.Left, r.Bottom), true, true);
                }
                simple.Freeze();
                return simple;
            }

            string key = Math.Round(r.X, 2) + "|" + Math.Round(r.Y, 2) + "|" + Math.Round(r.Width, 2) + "|"
                + Math.Round(r.Height, 2) + "|" + Math.Round(rr, 2);
            StreamGeometry found;
            if (Cache.TryGetValue(key, out found)) return found;
            if (Cache.Count > 300) Cache.Clear();

            const int steps = 8;
            List<Point> pts = new List<Point>();
            pts.Add(new Point(r.Left + rr, r.Top));                 // start of top edge
            pts.Add(new Point(r.Right - rr, r.Top));
            // top-right arc: (right-rr, top) -> (right, top+rr)
            for (int i = 1; i <= steps; i++)
            {
                double v = (Math.PI / 2.0) * i / steps;
                pts.Add(new Point(
                    r.Right - rr + rr * Math.Pow(Math.Sin(v), Exp),
                    r.Top + rr - rr * Math.Pow(Math.Cos(v), Exp)));
            }
            pts.Add(new Point(r.Right, r.Bottom - rr));
            // bottom-right arc: (right, bottom-rr) -> (right-rr, bottom)
            for (int i = 1; i <= steps; i++)
            {
                double v = (Math.PI / 2.0) * i / steps;
                pts.Add(new Point(
                    r.Right - rr + rr * Math.Pow(Math.Cos(v), Exp),
                    r.Bottom - rr + rr * Math.Pow(Math.Sin(v), Exp)));
            }
            pts.Add(new Point(r.Left + rr, r.Bottom));
            // bottom-left arc: (left+rr, bottom) -> (left, bottom-rr)
            for (int i = 1; i <= steps; i++)
            {
                double v = (Math.PI / 2.0) * i / steps;
                pts.Add(new Point(
                    r.Left + rr - rr * Math.Pow(Math.Sin(v), Exp),
                    r.Bottom - rr + rr * Math.Pow(Math.Cos(v), Exp)));
            }
            pts.Add(new Point(r.Left, r.Top + rr));
            // top-left arc: (left, top+rr) -> (left+rr, top)
            for (int i = 1; i <= steps; i++)
            {
                double v = (Math.PI / 2.0) * i / steps;
                pts.Add(new Point(
                    r.Left + rr - rr * Math.Pow(Math.Cos(v), Exp),
                    r.Top + rr - rr * Math.Pow(Math.Sin(v), Exp)));
            }

            StreamGeometry geo = new StreamGeometry();
            using (StreamGeometryContext c = geo.Open())
            {
                c.BeginFigure(pts[0], true, true);
                c.PolyLineTo(pts.GetRange(1, pts.Count - 1), true, true);
            }
            geo.Freeze();
            Cache[key] = geo;
            return geo;
        }
    }
}
