using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Media;
using PixelFormat = System.Drawing.Imaging.PixelFormat;
using System.Windows.Media.Imaging;

namespace FlipClockApp
{
    /// <summary>Screen capture + box blur (≈ Gaussian) → WPF bitmap for the saver backdrop.</summary>
    internal static class Backdrop
    {
        public static BitmapSource Build(int x, int y, int width, int height)
        {
            try
            {
                if (width < 16 || height < 16) return null;
                using (Bitmap shot = new Bitmap(width, height, PixelFormat.Format32bppPArgb))
                {
                    using (Graphics g = Graphics.FromImage(shot))
                        g.CopyFromScreen(x, y, 0, 0, new Size(width, height), CopyPixelOperation.SourceCopy);
                    ForceOpaque(shot);

                    int dw = Math.Max(8, width / 5);
                    int dh = Math.Max(8, height / 5);
                    using (Bitmap small = new Bitmap(dw, dh, PixelFormat.Format32bppPArgb))
                    {
                        using (Graphics g = Graphics.FromImage(small))
                        {
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                            g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                            g.DrawImage(shot, new Rectangle(0, 0, dw, dh));
                        }
                        BoxBlur(small, 10, 3);
                        ForceOpaque(small);

                        // 4K 屏幕：输出（模糊后）最长边封顶 2560，省内存/耗时；反正是高度模糊的图，看不出差别
                        int outW = width, outH = height;
                        double cap = 2560.0 / Math.Max(width, height);
                        if (cap < 1.0)
                        {
                            outW = Math.Max(8, (int)(width * cap));
                            outH = Math.Max(8, (int)(height * cap));
                        }
                        using (Bitmap bg = new Bitmap(outW, outH, PixelFormat.Format32bppPArgb))
                        {
                            using (Graphics g = Graphics.FromImage(bg))
                            {
                                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                                g.DrawImage(small, new Rectangle(0, 0, outW, outH));
                            }
                            ForceOpaque(bg);
                            return ToSource(bg);
                        }
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        private static BitmapSource ToSource(Bitmap bmp)
        {
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height),
                ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try
            {
                byte[] data = new byte[bd.Stride * bmp.Height];
                Marshal.Copy(bd.Scan0, data, 0, data.Length);
                BitmapSource src = BitmapSource.Create(bmp.Width, bmp.Height, 96, 96,
                    PixelFormats.Pbgra32, null, data, bd.Stride);
                src.Freeze();
                return src;
            }
            finally
            {
                bmp.UnlockBits(bd);
            }
        }

        private static void ForceOpaque(Bitmap bmp)
        {
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height),
                ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
            try
            {
                int stride = bd.Stride;
                byte[] data = new byte[stride * bmp.Height];
                Marshal.Copy(bd.Scan0, data, 0, data.Length);
                for (int i = 3; i < data.Length; i += 4) data[i] = 255;
                Marshal.Copy(data, 0, bd.Scan0, data.Length);
            }
            finally
            {
                bmp.UnlockBits(bd);
            }
        }

        private static void BoxBlur(Bitmap bmp, int radius, int passes)
        {
            int w = bmp.Width, h = bmp.Height;
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite,
                PixelFormat.Format32bppPArgb);
            try
            {
                int stride = bd.Stride;
                int len = stride * h;
                byte[] a = new byte[len];
                byte[] t = new byte[len];
                Marshal.Copy(bd.Scan0, a, 0, len);
                int win = radius * 2 + 1;

                for (int pass = 0; pass < passes; pass++)
                {
                    for (int y = 0; y < h; y++)
                    {
                        int row = y * stride;
                        for (int c = 0; c < 4; c++)
                        {
                            int sum = 0;
                            for (int k = -radius; k <= radius; k++)
                            {
                                int xx = k < 0 ? 0 : (k >= w ? w - 1 : k);
                                sum += a[row + xx * 4 + c];
                            }
                            for (int x = 0; x < w; x++)
                            {
                                t[row + x * 4 + c] = (byte)(sum / win);
                                int addx = x + radius + 1; if (addx >= w) addx = w - 1;
                                int remx = x - radius; if (remx < 0) remx = 0;
                                sum += a[row + addx * 4 + c] - a[row + remx * 4 + c];
                            }
                        }
                    }
                    for (int x = 0; x < w; x++)
                    {
                        int col = x * 4;
                        for (int c = 0; c < 4; c++)
                        {
                            int sum = 0;
                            for (int k = -radius; k <= radius; k++)
                            {
                                int yy = k < 0 ? 0 : (k >= h ? h - 1 : k);
                                sum += t[yy * stride + col + c];
                            }
                            for (int y = 0; y < h; y++)
                            {
                                a[y * stride + col + c] = (byte)(sum / win);
                                int addy = y + radius + 1; if (addy >= h) addy = h - 1;
                                int remy = y - radius; if (remy < 0) remy = 0;
                                sum += t[addy * stride + col + c] - t[remy * stride + col + c];
                            }
                        }
                    }
                }
                Marshal.Copy(a, 0, bd.Scan0, len);
            }
            finally
            {
                bmp.UnlockBits(bd);
            }
        }
    }
}
