using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace nVidiaDriverSilentUpdater.UI
{
    internal static class NativeMethods
    {
        public const int SM_CXSMICON = 49;
        public const int SM_CYSMICON = 50;

        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int index);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyIcon(IntPtr handle);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr window, int index);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

        /// <summary>Above every other window, without moving it or giving it the focus.</summary>
        public static void KeepOnTop(IntPtr window) => SetWindowPos(window, new IntPtr(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        /// <summary>Windows 11 only; Windows 10 ignores it.</summary>
        public static void RoundCorners(IntPtr window)
        {
            int round = 2;
            DwmSetWindowAttribute(window, 33, ref round, sizeof(int));
        }

        /// <summary>Dark title bar.</summary>
        public static void DarkTitle(IntPtr window)
        {
            int on = 1;
            DwmSetWindowAttribute(window, 20, ref on, sizeof(int));
        }
    }

    /// <summary>Screen scaling helpers (the process is system-DPI aware, see app.manifest).</summary>
    internal static class Dpi
    {
        private static float? _scale;

        public static float Scale
        {
            get
            {
                if (!_scale.HasValue)
                {
                    using (var g = Graphics.FromHwnd(IntPtr.Zero)) _scale = g.DpiX / 96f;
                }
                return _scale.Value;
            }
        }

        /// <summary>Size of a notification-area icon in physical pixels (16 at 100 %, 24 at 150 %…).</summary>
        public static Size TrayIconSize
        {
            get
            {
                int w = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSMICON);
                int h = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSMICON);
                return new Size(Math.Max(16, w), Math.Max(16, h));
            }
        }
    }
}
