using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;

namespace nVidiaDriverSilentUpdater.UI
{
    internal enum IconState
    {
        Idle,
        /// <summary>Orange dot: a new driver is available.</summary>
        Available,
        /// <summary>No-entry sign: an update is running.</summary>
        Updating,
    }

    /// <summary>The NVIDIA eye, with a badge for the state.</summary>
    internal static class EyeIcon
    {
        public static readonly Color Green = Color.FromArgb(118, 185, 0);
        public static readonly Color Red = Color.FromArgb(222, 40, 40);

        private static readonly Image Eye = Image.FromStream(Assembly.GetExecutingAssembly().GetManifestResourceStream("eye.png"));

        public static Icon Create(IconState state)
        {
            using (var bitmap = Draw(Dpi.TrayIconSize.Width, state))
            {
                IntPtr handle = bitmap.GetHicon();
                try
                {
                    // The clone owns its own handle.
                    using (var icon = Icon.FromHandle(handle)) return (Icon)icon.Clone();
                }
                finally { NativeMethods.DestroyIcon(handle); }
            }
        }

        public static Bitmap Draw(int size, IconState state)
        {
            var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bitmap))
            {
                DrawEye(g, new RectangleF(0, 0, size, size));
                if (state == IconState.Idle) return bitmap;

                g.SmoothingMode = SmoothingMode.AntiAlias;
                float d = size * (state == IconState.Available ? 0.45f : 0.6f), x = size - d, y = size - d;
                // Clear a ring around the badge, so that it stands out on any taskbar color.
                g.CompositingMode = CompositingMode.SourceCopy;
                using (var clear = new SolidBrush(Color.Transparent)) g.FillEllipse(clear, x - size * 0.07f, y - size * 0.07f, d * 1.3f, d * 1.3f);
                g.CompositingMode = CompositingMode.SourceOver;
                using (var fill = new SolidBrush(state == IconState.Available ? Color.FromArgb(255, 150, 20) : Red)) g.FillEllipse(fill, x, y, d - 0.5f, d - 0.5f);
                if (state == IconState.Updating)
                    g.FillRectangle(Brushes.White, x + d * 0.2f, y + d * 0.4f, d * 0.58f, Math.Max(1.5f, d * 0.2f));
            }
            return bitmap;
        }

        public static void DrawEye(Graphics g, RectangleF bounds)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(Eye, bounds);
        }

        /// <summary>A game controller in a prohibition sign.</summary>
        public static void DrawNoGames(Graphics g, RectangleF bounds)
        {
            var saved = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(bounds.X, bounds.Y);
            g.ScaleTransform(bounds.Width / 100, bounds.Height / 100);

            using (var body = new GraphicsPath())
            using (var white = new SolidBrush(Color.FromArgb(240, 240, 240)))
            using (var dark = new SolidBrush(Color.FromArgb(32, 32, 32)))
            {
                body.AddClosedCurve(new[]
                {
                    new PointF(32, 34), new PointF(50, 37), new PointF(68, 34), new PointF(79, 48), new PointF(81, 66), new PointF(72, 69),
                    new PointF(62, 58), new PointF(50, 57), new PointF(38, 58), new PointF(28, 69), new PointF(19, 66), new PointF(21, 48),
                }, 0.45f);
                g.FillPath(white, body);
                g.FillRectangle(dark, 29, 44.5f, 13, 4);
                g.FillRectangle(dark, 33.5f, 40, 4, 13);
                g.FillEllipse(dark, 62, 47, 5.5f, 5.5f);
                g.FillEllipse(dark, 68, 41, 5.5f, 5.5f);
            }
            using (var pen = new Pen(Red, 9))
            {
                g.DrawEllipse(pen, 6, 6, 88, 88);
                g.DrawLine(pen, 19, 19, 81, 81);
            }
            g.Restore(saved);
        }
    }
}
