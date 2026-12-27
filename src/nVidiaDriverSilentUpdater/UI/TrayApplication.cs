using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using nVidiaDriverSilentUpdater.Core;
using nVidiaDriverSilentUpdater.Driver;
using nVidiaDriverSilentUpdater.Setup;
using Timer = System.Windows.Forms.Timer;

namespace nVidiaDriverSilentUpdater.UI
{
    /// <summary>The notification-area application: daily driver check, driver updates, menu, updates of the app itself.</summary>
    internal sealed class TrayApplication : ApplicationContext
    {
        private static readonly TimeSpan CheckPeriod = TimeSpan.FromHours(24);

        private readonly Settings _settings;
        private readonly NotifyIcon _tray;
        private readonly ContextMenuStrip _menu = new ContextMenuStrip();
        private readonly Icon _idleIcon = EyeIcon.Create(IconState.Idle), _availableIcon = EyeIcon.Create(IconState.Available), _updatingIcon = EyeIcon.Create(IconState.Updating);
        private readonly Font _boldFont;
        private readonly MainForm _window;
        private readonly Timer _timer = new Timer { Interval = 5000 };
        private readonly SynchronizationContext _ui;
        private readonly EventWaitHandle _quitEvent, _showEvent;
        private readonly RegisteredWaitHandle _quitWait, _showWait;

        private Gpu _gpu;
        private DriverRelease _latest;
        private WarningForm _warning;
        private Stage? _loggedStage;
        private long _loggedTenth;
        private bool _checkingDriver, _updatingDriver, _firstCheckDone;
        private Action _balloonAction;

        private ReleaseInfo _appUpdate;
        private bool _appUpdateAnnounced, _updatingApp, _exiting;

        public TrayApplication(Settings settings, string startupNotice)
        {
            _settings = settings;
            _boldFont = new Font(_menu.Font, FontStyle.Bold);
            _window = new MainForm(); // also installs the WinForms synchronization context
            _ui = SynchronizationContext.Current;
            _window.ActionRequested += (s, e) => RunMainAction();

            Autostart.Enable(AppInfo.InstalledExe);

            _gpu = Gpu.Find();
            _tray = new NotifyIcon { ContextMenuStrip = _menu };
            _tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) OpenWindow(); };
            _tray.BalloonTipClicked += (s, e) => (_balloonAction ?? OpenWindow)();
            RefreshAll();
            _tray.Visible = true;

            // Signals from the installer (quit before an update) and from a second launch (show the window).
            _quitEvent = new EventWaitHandle(false, EventResetMode.AutoReset, AppInfo.QuitEventName);
            _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, AppInfo.ShowEventName);
            _quitWait = ThreadPool.RegisterWaitForSingleObject(_quitEvent, (s, t) => _ui.Post(_ => ExitApplication(), null), null, Timeout.Infinite, true);
            _showWait = ThreadPool.RegisterWaitForSingleObject(_showEvent, (s, t) => _ui.Post(_ => OpenWindow(), null), null, Timeout.Infinite, false);

            if (startupNotice != null) Notify(startupNotice, ToolTipIcon.Info);

            // First check shortly after start. Then every hour: is the last check a day old? This survives sleep,
            // and a check that failed (no network) is tried again one hour later.
            _timer.Tick += async (s, e) =>
            {
                _timer.Interval = 60 * 60 * 1000;
                await CheckDriverAsync(false);
                await CheckAppUpdateAsync(false);
            };
            _timer.Start();
        }

        private bool DriverAvailable => _latest != null && _gpu != null && (_gpu.Installed == null || _latest.Version > _gpu.Installed);

        // ---- Driver check ------------------------------------------------------

        private async Task CheckDriverAsync(bool interactive)
        {
            if (_checkingDriver || _updatingDriver || _exiting) return;
            if (!interactive && _firstCheckDone && DateTimeOffset.Now - _settings.LastDriverCheck < CheckPeriod) return;

            _gpu = Gpu.Find(); // the driver may have been changed by something else
            if (_gpu == null)
            {
                RefreshAll();
                if (interactive) Notify(L.T.NoCard, ToolTipIcon.Warning);
                return;
            }
            _checkingDriver = true;
            RefreshAll();
            string problem = null;
            try
            {
                _latest = await Catalog.GetLatestAsync(_gpu.Name);
                _settings.LastDriverCheck = DateTimeOffset.Now;
                _firstCheckDone = true;
            }
            catch (UnknownProductException ex) { problem = L.T.Format(L.T.UnknownCardFormat, ex.Message); }
            catch (Exception ex)
            {
                Log.Error("Driver check failed", ex);
                problem = L.T.Format(L.T.DriverCheckFailedFormat, ex.GetBaseException().Message);
            }
            _checkingDriver = false;
            if (_exiting) return;
            RefreshAll();

            if (problem != null)
            {
                if (interactive) Notify(problem, ToolTipIcon.Warning);
            }
            else if (DriverAvailable)
            {
                string version = DriverVersion.Show(_latest.Version);
                if (!interactive && _settings.AnnouncedDriver == version) return; // the orange dot stays
                _settings.AnnouncedDriver = version;
                Notify(L.T.Format(L.T.DriverAvailableFormat, version), ToolTipIcon.Info, UpdateDriver);
            }
            else if (interactive) Notify(L.T.Format(L.T.DriverUpToDateFormat, DriverVersion.Show(_gpu.Installed)), ToolTipIcon.Info);
        }

        private async void RunMainAction()
        {
            if (DriverAvailable) UpdateDriver();
            else await CheckDriverAsync(true);
        }

        // ---- Driver update -----------------------------------------------------

        private async void UpdateDriver()
        {
            if (_updatingDriver || _checkingDriver || _updatingApp || _exiting) return;
            _gpu = Gpu.Find();
            if (!DriverAvailable)
            {
                RefreshAll();
                return;
            }
            if (!_gpu.Present)
            {
                Notify(L.T.CardOff, ToolTipIcon.Warning);
                return;
            }

            var release = _latest;
            var before = _gpu.Installed;
            _updatingDriver = true;
            _loggedStage = null;
            StartLog();
            WriteLog(L.T.Format(L.T.LogStartFormat, _gpu.Name, before == null ? L.T.None : DriverVersion.Show(before), DriverVersion.Show(release.Version), release.DownloadUrl));
            WriteLog(L.T.StageStarting);
            RefreshAll();

            string message;
            var icon = ToolTipIcon.Error;
            try
            {
                var end = await DriverUpdate.RunAsync(release, new Progress<DriverProgress>(OnProgress));
                _gpu = Gpu.Find();
                message = Conclude(end, release, before, out icon);
            }
            catch (Exception ex)
            {
                Log.Error("Driver update failed", ex);
                message = L.T.Format(L.T.DriverFailedFormat, ex.Message);
            }
            _updatingDriver = false;
            CloseWarning();
            WriteLog(message);
            if (_exiting) return;
            RefreshAll();
            Notify(message, icon);
        }

        private string Conclude(DriverProgress? end, DriverRelease release, Version before, out ToolTipIcon icon)
        {
            var t = L.T;
            icon = ToolTipIcon.Warning;
            if (!end.HasValue) return t.DriverRefused;
            switch (end.Value.Stage)
            {
                case Stage.Finished:
                    WriteLog(t.Format(t.LogSetupEndedFormat, end.Value.Value));
                    string wanted = DriverVersion.Show(release.Version);
                    // The version Windows really uses decides, not the exit code. Code 1 = a restart is needed.
                    if (_gpu?.Installed >= release.Version)
                    {
                        icon = ToolTipIcon.Info;
                        string done = t.Format(t.DriverInstalledFormat, wanted, before == null ? t.None : DriverVersion.Show(before));
                        return end.Value.Value == 1 ? done + " " + t.RestartAdvice : done;
                    }
                    if (end.Value.Value == 0 || end.Value.Value == 1) return t.Format(t.DriverRestartFormat, wanted);
                    icon = ToolTipIcon.Error;
                    return t.Format(t.DriverSetupFailedFormat, end.Value.Value);
                case Stage.BadSignature:
                    icon = ToolTipIcon.Error;
                    return t.DriverBadSignature;
                case Stage.TimedOut: return t.DriverTimedOut;
                default:
                    icon = ToolTipIcon.Error;
                    return t.Format(t.DriverFailedFormat, end.Value.Detail);
            }
        }

        private void OnProgress(DriverProgress p)
        {
            if (!_updatingDriver || _exiting) return; // a late report
            if (_warning == null)
            {
                _warning = new WarningForm();
                _warning.SetProgress(p);
                _warning.Show();
            }
            _warning.SetProgress(p);

            // In the log: each new stage, then every 10 % or every 30 seconds.
            long tenth = p.Stage == Stage.Downloading ? (p.Total > 0 ? p.Value * 10 / p.Total : 0) : p.Value / 30;
            if (_loggedStage == p.Stage && tenth == _loggedTenth) return;
            _loggedStage = p.Stage;
            _loggedTenth = tenth;
            WriteLog(StageText.Describe(p, L.T));
            RefreshWindow();
        }

        private void CloseWarning()
        {
            _warning?.Dispose();
            _warning = null;
        }

        private static void StartLog()
        {
            try
            {
                Directory.CreateDirectory(AppInfo.DataDir);
                File.Delete(AppInfo.DriverLogFile);
            }
            catch (Exception ex) { Log.Error("Could not start the update log", ex); }
        }

        private static void WriteLog(string line)
        {
            try { File.AppendAllText(AppInfo.DriverLogFile, DateTime.Now.ToString("HH:mm:ss") + "  " + line + "\r\n", Encoding.UTF8); }
            catch (Exception ex) { Log.Error("Could not write the update log", ex); }
        }

        private static string ReadLog()
        {
            try { return File.Exists(AppInfo.DriverLogFile) ? File.ReadAllText(AppInfo.DriverLogFile, Encoding.UTF8).TrimEnd() : null; }
            catch (Exception) { return null; }
        }

        // ---- Display -----------------------------------------------------------

        private void OpenWindow()
        {
            if (!_updatingDriver) _gpu = Gpu.Find();
            RefreshAll();
            _window.BringUp();
        }

        private void RefreshAll()
        {
            var t = L.T;
            _tray.Icon = _updatingDriver ? _updatingIcon : DriverAvailable ? _availableIcon : _idleIcon;
            _tray.Text = _updatingDriver ? t.TooltipUpdating
                : DriverAvailable ? t.Format(t.TooltipAvailableFormat, DriverVersion.Show(_latest.Version))
                : _latest != null && _gpu != null ? t.Format(t.TooltipCurrentFormat, DriverVersion.Show(_gpu.Installed))
                : t.TooltipIdle;
            BuildMenu();
            RefreshWindow();
        }

        private void RefreshWindow()
        {
            var t = L.T;
            _window.Show(new ViewState
            {
                Card = _gpu?.Name ?? t.NoCard,
                Installed = _gpu?.Installed == null ? t.None : DriverVersion.Show(_gpu.Installed),
                Latest = _latest == null ? "?" : DriverVersion.Show(_latest.Version),
                LastCheck = _settings.LastDriverCheck?.LocalDateTime.ToString(t.DateFormat, t.Culture) ?? t.Never,
                Action = _updatingDriver ? t.TooltipUpdating : DriverActionText,
                ActionEnabled = !_updatingDriver && !_checkingDriver && _gpu != null,
                Log = ReadLog(),
            });
        }

        private string DriverActionText => DriverAvailable
            ? L.T.Format(L.T.MenuInstallDriverFormat, DriverVersion.Show(_latest.Version)) : L.T.MenuCheckDriver;

        private void BuildMenu()
        {
            var t = L.T;
            bool idle = !_updatingDriver && !_checkingDriver;
            _menu.Items.Clear();
            _menu.Items.Add(new ToolStripMenuItem(DriverActionText, null, (s, e) => RunMainAction()) { Font = _boldFont, Enabled = idle });
            if (DriverAvailable) _menu.Items.Add(new ToolStripMenuItem(t.MenuCheckDriver, null, async (s, e) => await CheckDriverAsync(true)) { Enabled = idle });
            if (_latest?.PageUrl != null)
                _menu.Items.Add(t.Format(t.MenuReleaseNotesFormat, DriverVersion.Show(_latest.Version)), null, (s, e) => OpenPage(_latest.PageUrl));
            _menu.Items.Add(t.MenuOpen, null, (s, e) => OpenWindow());
            _menu.Items.Add(new ToolStripSeparator());

            var language = new ToolStripMenuItem(t.MenuLanguage);
            language.DropDownItems.Add(LanguageItem(t.MenuLanguageSystem, "auto"));
            language.DropDownItems.Add(LanguageItem("English", "en"));
            language.DropDownItems.Add(LanguageItem("Français", "fr"));
            _menu.Items.Add(language);

            bool newer = Updater.IsNewer(_appUpdate);
            var update = new ToolStripMenuItem(newer ? t.Format(t.MenuInstallUpdateFormat, _appUpdate.Version.ToString(3)) : t.MenuCheckUpdates,
                null, async (s, e) => await OnAppUpdateMenuAsync()) { Enabled = !_updatingApp && !_updatingDriver };
            if (newer) update.Font = _boldFont;
            _menu.Items.Add(update);
            _menu.Items.Add(t.Format(t.MenuAboutFormat, AppInfo.VersionString), null, (s, e) => OpenPage(AppInfo.RepoUrl));
            _menu.Items.Add(new ToolStripSeparator());
            // Quitting during an update would remove the warning while the setup goes on.
            _menu.Items.Add(new ToolStripMenuItem(t.MenuQuit, null, (s, e) =>
            {
                // "Quit" also removes the autostart entry; launching the app again restores it.
                Autostart.Disable();
                ExitApplication();
            }) { Enabled = !_updatingDriver });
        }

        private ToolStripMenuItem LanguageItem(string text, string value)
        {
            var item = new ToolStripMenuItem(text) { Checked = string.Equals(_settings.Language, value, StringComparison.OrdinalIgnoreCase) };
            item.Click += (s, e) =>
            {
                _settings.Language = value;
                L.Apply(value);
                RefreshAll();
            };
            return item;
        }

        private static void OpenPage(string url)
        {
            try { Process.Start(url); }
            catch (Exception ex) { Log.Error("Could not open " + url, ex); }
        }

        /// <param name="onClick">Null: a click on the notification opens the window.</param>
        private void Notify(string text, ToolTipIcon icon, Action onClick = null)
        {
            _balloonAction = onClick;
            _tray.ShowBalloonTip(5000, "NVIDIA", text, icon);
        }

        // ---- Updates of the app itself -----------------------------------------

        private async Task OnAppUpdateMenuAsync()
        {
            if (!Updater.IsNewer(_appUpdate))
            {
                await CheckAppUpdateAsync(true);
                return;
            }
            _updatingApp = true;
            BuildMenu();
            try
            {
                Notify(L.T.UpdateDownloading, ToolTipIcon.Info);
                await Updater.DownloadAndInstallAsync(_appUpdate);
                // The downloaded installer signals this instance to quit, then starts the new version.
            }
            catch (Exception ex)
            {
                Log.Error("Update failed", ex);
                Notify(L.T.Format(L.T.UpdateFailedFormat, ex.Message), ToolTipIcon.Error);
                _updatingApp = false;
                BuildMenu();
            }
        }

        private async Task CheckAppUpdateAsync(bool interactive)
        {
            if (!interactive && (_updatingDriver || DateTimeOffset.Now - _settings.LastUpdateCheck < CheckPeriod)) return;
            try
            {
                var latest = await Updater.GetLatestAsync();
                if (_exiting) return;
                _settings.LastUpdateCheck = DateTimeOffset.Now;
                if (Updater.IsNewer(latest))
                {
                    _appUpdate = latest;
                    BuildMenu();
                    // A driver announcement still on screen keeps its click.
                    if (interactive || !_appUpdateAnnounced && !DriverAvailable)
                    {
                        Notify(L.T.Format(L.T.UpdateAvailableFormat, latest.Version.ToString(3)), ToolTipIcon.Info);
                        _appUpdateAnnounced = true;
                    }
                }
                else if (interactive) Notify(L.T.Format(L.T.UpToDateFormat, AppInfo.VersionString), ToolTipIcon.Info);
            }
            catch (Exception ex)
            {
                Log.Error("Update check failed", ex);
                if (interactive && !_exiting) Notify(L.T.Format(L.T.UpdateCheckFailedFormat, ex.Message), ToolTipIcon.Warning);
            }
        }

        // ---- Lifetime ----------------------------------------------------------

        private void ExitApplication()
        {
            if (_exiting) return;
            _exiting = true;
            _timer.Stop();
            _tray.Visible = false;
            CloseWarning();
            _window.Hide();
            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _quitWait.Unregister(null);
                _showWait.Unregister(null);
                _quitEvent.Dispose();
                _showEvent.Dispose();
                _timer.Dispose();
                CloseWarning();
                _tray.Dispose();
                _menu.Dispose();
                _window.Dispose();
                _boldFont.Dispose();
                _idleIcon.Dispose();
                _availableIcon.Dispose();
                _updatingIcon.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
