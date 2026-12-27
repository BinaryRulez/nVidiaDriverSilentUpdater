using System;
using System.Drawing;
using System.Windows.Forms;
using nVidiaDriverSilentUpdater.Core;

namespace nVidiaDriverSilentUpdater.UI
{
    /// <summary>What the window shows. Filled by <see cref="TrayApplication"/>.</summary>
    internal sealed class ViewState
    {
        public string Card, Installed, Latest, LastCheck, Action, Log;
        public bool ActionEnabled;
    }

    /// <summary>Card, installed and latest driver, one button, and the log of the last update.</summary>
    internal sealed class MainForm : Form
    {
        private readonly Label[] _names = new Label[4], _values = new Label[4];
        private readonly Button _action;
        private readonly Label _logTitle;
        private readonly TextBox _log;

        public event EventHandler ActionRequested;

        public MainForm()
        {
            Text = AppInfo.Name;
            Icon = Program.AppIcon;
            AutoScaleMode = AutoScaleMode.None; // sizes are scaled here
            Font = new Font("Segoe UI", 10f);
            BackColor = Color.FromArgb(32, 32, 32);
            ForeColor = Color.White;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            ClientSize = new Size(Px(560), Px(430));
            MinimumSize = new Size(Px(480), Px(380));

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(Px(20)), ColumnCount = 2, RowCount = 7 };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 6; i++) root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            for (int i = 0; i < 4; i++)
            {
                _names[i] = new Label { AutoSize = true, ForeColor = Color.FromArgb(175, 175, 175), Margin = new Padding(0, Px(3), Px(24), Px(3)) };
                _values[i] = new Label { AutoSize = true, Margin = new Padding(0, Px(3), 0, Px(3)), UseMnemonic = false };
                root.Controls.Add(_names[i], 0, i);
                root.Controls.Add(_values[i], 1, i);
            }

            _action = new Button
            {
                AutoSize = true, FlatStyle = FlatStyle.Flat, BackColor = EyeIcon.Green, ForeColor = Color.Black,
                Font = new Font("Segoe UI Semibold", 10f), Padding = new Padding(Px(12), Px(4), Px(12), Px(4)), Margin = new Padding(0, Px(14), 0, Px(18)),
            };
            _action.FlatAppearance.BorderSize = 0;
            _action.Click += (s, e) => ActionRequested?.Invoke(this, EventArgs.Empty);
            root.Controls.Add(_action, 0, 4);
            root.SetColumnSpan(_action, 2);

            _logTitle = new Label { AutoSize = true, ForeColor = Color.FromArgb(175, 175, 175), Margin = new Padding(0, 0, 0, Px(6)) };
            root.Controls.Add(_logTitle, 0, 5);
            root.SetColumnSpan(_logTitle, 2);

            _log = new TextBox
            {
                Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(22, 22, 22), ForeColor = Color.Gainsboro, Font = new Font("Consolas", 9.5f), Margin = new Padding(0), TabStop = false,
            };
            root.Controls.Add(_log, 0, 6);
            root.SetColumnSpan(_log, 2);
            Controls.Add(root);
            CreateHandle(); // progress arrives before the window is first shown
        }

        private static int Px(float at96) => (int)Math.Round(at96 * Dpi.Scale);

        public void Show(ViewState state)
        {
            var t = L.T;
            _names[0].Text = t.Card;
            _names[1].Text = t.InstalledDriver;
            _names[2].Text = t.LatestDriver;
            _names[3].Text = t.LastCheck;
            _values[0].Text = state.Card;
            _values[1].Text = state.Installed;
            _values[2].Text = state.Latest;
            _values[3].Text = state.LastCheck;
            _action.Text = state.Action;
            _action.Enabled = state.ActionEnabled;
            _logTitle.Text = t.LogTitle;
            string log = string.IsNullOrEmpty(state.Log) ? t.LogEmpty : state.Log;
            if (_log.Text == log) return;
            _log.Text = log;
            ScrollToEnd();
        }

        public void BringUp()
        {
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            ScrollToEnd();
        }

        private void ScrollToEnd()
        {
            _log.SelectionStart = _log.TextLength;
            _log.ScrollToCaret();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.DarkTitle(Handle);
        }

        /// <summary>Closing only hides the window: the app stays in the notification area.</summary>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
            base.OnFormClosing(e);
        }
    }
}
