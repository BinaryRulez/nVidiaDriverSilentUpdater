using System;
using System.Drawing;
using System.Net;
using System.Threading;
using System.Windows.Forms;
using nVidiaDriverSilentUpdater.Core;
using nVidiaDriverSilentUpdater.Driver;
using nVidiaDriverSilentUpdater.Setup;
using nVidiaDriverSilentUpdater.UI;

namespace nVidiaDriverSilentUpdater
{
    /// <summary>Command-line options. Without options, the exe installs itself unless it is the installed copy.</summary>
    internal sealed class Options
    {
        public bool Install, Uninstall, Quiet, Update, Installed, Updated;
        public string SelfTestDir, LiveTestDir;
        /// <summary>"--install-driver PIPE VERSION URL": the elevated part of a driver update.</summary>
        public string[] InstallDriver;

        public static Options Parse(string[] args)
        {
            var o = new Options();
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i].ToLowerInvariant().TrimStart('-', '/'))
                {
                    case "install": o.Install = true; break;
                    case "uninstall": o.Uninstall = true; break;
                    case "quiet": case "silent": case "s": o.Quiet = true; break;
                    case "update": o.Update = true; break;
                    case "installed": o.Installed = true; break;
                    case "updated": o.Updated = true; break;
                    case "self-test": o.SelfTestDir = i + 1 < args.Length ? args[++i] : "."; break;
                    case "live-test": o.LiveTestDir = i + 1 < args.Length ? args[++i] : "."; break;
                    case "install-driver":
                        o.InstallDriver = new string[3];
                        for (int k = 0; k < 3; k++) o.InstallDriver[k] = i + 1 < args.Length ? args[++i] : "";
                        break;
                }
            }
            return o;
        }
    }

    internal static class Program
    {
        public static Icon AppIcon { get; private set; }

        [STAThread]
        private static int Main(string[] args)
        {
            Log.FilePath = AppInfo.LogFile;
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var options = Options.Parse(args);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try { AppIcon = Icon.ExtractAssociatedIcon(AppInfo.CurrentExe); }
            catch { AppIcon = SystemIcons.Application; }

            try
            {
                if (options.InstallDriver != null)
                    return ElevatedInstaller.Run(options.InstallDriver[0], options.InstallDriver[1], options.InstallDriver[2]);
                if (options.SelfTestDir != null) return SelfTest.Run(options.SelfTestDir, live: false);
                if (options.LiveTestDir != null) return SelfTest.Run(options.LiveTestDir, live: true);

                var settings = Settings.Load(AppInfo.SettingsFile);
                L.Apply(settings.Language);

                if (options.Uninstall) return Installer.Uninstall(options.Quiet);
                if (options.Install || !AppInfo.IsRunningInstalledCopy)
                    return Installer.Install(options.Quiet, launch: true, isUpdate: options.Update);

                using (var mutex = new Mutex(true, AppInfo.MutexName, out bool createdNew))
                {
                    if (!createdNew)
                    {
                        // Already running: a second launch (Start menu) opens its window.
                        if (EventWaitHandle.TryOpenExisting(AppInfo.ShowEventName, out var show)) using (show) show.Set();
                        return 0;
                    }
                    string notice = options.Installed ? L.T.Format(L.T.InstalledFormat, AppInfo.VersionString)
                        : options.Updated ? L.T.Format(L.T.UpdatedFormat, AppInfo.VersionString)
                        : null;
                    using (var app = new TrayApplication(settings, notice)) Application.Run(app);
                    GC.KeepAlive(mutex);
                }
                return 0;
            }
            catch (Exception ex)
            {
                Log.Error("Fatal error", ex);
                if (!options.Quiet && options.SelfTestDir == null && options.LiveTestDir == null && options.InstallDriver == null)
                    MessageBox.Show(L.T.Format(L.T.StartFailedFormat, ex.Message), AppInfo.Name,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }
    }
}
