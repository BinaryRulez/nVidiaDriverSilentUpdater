using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Win32;
using nVidiaDriverSilentUpdater.Core;
using nVidiaDriverSilentUpdater.Driver;

namespace nVidiaDriverSilentUpdater.UI
{
    /// <summary>
    /// "Do not start a game": stays above every window, bottom right, for the whole driver update.
    /// It never takes the keyboard focus and has no close button.
    /// </summary>
    internal sealed class WarningForm : Form
    {
        private const int Margin96 = 16, Width96 = 440, Padding96 = 18, Sign96 = 84, Bar96 = 4;

        private readonly Timer _timer = new Timer { Interval = 40 };
        private readonly Font _titleFont = new Font("Segoe UI Semibold", 12f), _textFont = new Font("Segoe UI", 9.5f), _stageFont = new Font("Segoe UI Semibold", 9.5f);
        private DriverProgress _progress;
        private int _ticks;

        public WarningForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None; // sizes are scaled here
            BackColor = Color.FromArgb(32, 32, 32);
            ForeColor = Color.White;
            DoubleBuffered = true;
            Cursor = Cursors.No;
            Text = L.T.WarningTitle;
            Place();
            _timer.Tick += (s, e) =>
            {
                // The driver setup resets the screen: take the first place back every second.
                if (++_ticks % 25 == 0) NativeMethods.KeepOnTop(Handle);
                if (_progress.Stage != Stage.Downloading) Invalidate(new Rectangle(0, Height - Px(Bar96), Width, Px(Bar96)));
            };
            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var p = base.CreateParams;
                p.ExStyle |= 0x08000000 | 0x80 | 0x8; // no activation, not in Alt+Tab, topmost
                p.ClassStyle |= 0x20000;              // shadow
                return p;
            }
        }

        /// <summary>Whether Windows really holds this window above the others.</summary>
        public bool TopMostStyle => (NativeMethods.GetWindowLong(Handle, -20) & 0x8) != 0;

        public void SetProgress(DriverProgress progress)
        {
            _progress = progress;
            Invalidate();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            NativeMethods.RoundCorners(Handle);
            Place();
            _timer.Start();
        }

        /// <summary>Only Windows itself (shutdown) and the app may close this window, not Alt+F4.</summary>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
            base.OnFormClosing(e);
        }

        private void OnDisplayChanged(object sender, EventArgs e)
        {
            if (IsHandleCreated && !IsDisposed) BeginInvoke((Action)Place);
        }

        private static int Px(float at96) => (int)Math.Round(at96 * Dpi.Scale);

        private Rectangle TextArea
        {
            get
            {
                int left = Px(Padding96 + Sign96 + Padding96);
                return new Rectangle(left, Px(Padding96 - 4), Px(Width96) - left - Px(Padding96), 0);
            }
        }

        private void Place()
        {
            var area = TextArea;
            int height = area.Top + Measure(L.T.WarningTitle, _titleFont) + Px(4) + Measure(L.T.WarningText, _textFont) + Px(10)
                + Measure("0", _stageFont) + Px(Padding96 - 4) + Px(Bar96);
            var size = new Size(Px(Width96), Math.Max(height, Px(Sign96 + 2 * Padding96)));
            var screen = Screen.PrimaryScreen.WorkingArea;
            Bounds = new Rectangle(screen.Right - size.Width - Px(Margin96), screen.Bottom - size.Height - Px(Margin96), size.Width, size.Height);
            Invalidate();
        }

        private const TextFormatFlags Flags = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

        private int Measure(string text, Font font) => TextRenderer.MeasureText(text, font, new Size(TextArea.Width, int.MaxValue), Flags).Height;

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var t = L.T;
            int sign = Px(Sign96), bar = Px(Bar96);
            EyeIcon.DrawNoGames(g, new RectangleF(Px(Padding96), (Height - bar - sign) / 2f, sign, sign));

            var area = TextArea;
            int y = area.Top;
            y = DrawLine(g, t.WarningTitle, _titleFont, Color.White, y) + Px(4);
            y = DrawLine(g, t.WarningText, _textFont, Color.FromArgb(215, 215, 215), y) + Px(10);
            DrawLine(g, StageText.Describe(_progress, t), _stageFont, Color.FromArgb(150, 215, 40), y);

            g.SmoothingMode = SmoothingMode.None;
            using (var track = new SolidBrush(Color.FromArgb(64, 64, 64))) g.FillRectangle(track, 0, Height - bar, Width, bar);
            using (var fill = new SolidBrush(EyeIcon.Green))
            {
                if (_progress.Stage == Stage.Downloading)
                {
                    if (_progress.Total > 0) g.FillRectangle(fill, 0, Height - bar, (float)Width * _progress.Value / _progress.Total, bar);
                }
                else
                {
                    // Unknown duration: a segment that keeps moving, so that the PC does not look frozen.
                    float segment = Width * 0.3f, position = (_ticks % 75) / 75f * (Width + segment) - segment;
                    g.FillRectangle(fill, position, Height - bar, segment, bar);
                }
            }
        }

        private int DrawLine(Graphics g, string text, Font font, Color color, int y)
        {
            int height = Measure(text, font);
            TextRenderer.DrawText(g, text, font, new Rectangle(TextArea.Left, y, TextArea.Width, height), color, Flags);
            return y + height;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
                _timer.Dispose();
                _titleFont.Dispose();
                _textFont.Dispose();
                _stageFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
