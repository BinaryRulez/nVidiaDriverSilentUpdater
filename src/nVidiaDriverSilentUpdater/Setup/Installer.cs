using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using nVidiaDriverSilentUpdater.Core;

namespace nVidiaDriverSilentUpdater.Setup
{
    /// <summary>
    /// Per-user installation (no admin rights): copies the exe to %LOCALAPPDATA%\Programs\nVidiaDriverSilentUpdater,
    /// registers it in "Installed apps" and adds a Start menu shortcut.
    /// The autostart entry is written by the installed copy itself when it starts.
    /// </summary>
    internal static class Installer
    {
        private const string UninstallKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + AppInfo.Name;

        public static int Install(bool quiet, bool launch, bool isUpdate)
        {
            StopRunningInstances();

            Directory.CreateDirectory(AppInfo.InstallDir);
            if (!AppInfo.IsRunningInstalledCopy) CopyWithRetry(AppInfo.CurrentExe, AppInfo.InstalledExe);

            RegisterUninstallEntry();
            CreateStartMenuShortcut();
            Log.Info((isUpdate ? "Updated to " : "Installed ") + AppInfo.VersionString);

            if (launch)
                Process.Start(new ProcessStartInfo(AppInfo.InstalledExe, isUpdate ? "--updated" : "--installed")
                {
                    UseShellExecute = false,
                    WorkingDirectory = AppInfo.InstallDir,
                });
            return 0;
        }

        public static int Uninstall(bool quiet)
        {
            if (!quiet && MessageBox.Show(L.T.UninstallConfirm, AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                != DialogResult.Yes)
                return 0;

            StopRunningInstances();
            Autostart.Disable();
            Directory.SetCurrentDirectory(Path.GetTempPath()); // never hold our own folder open
            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKeyPath, false); }
            catch (Exception ex) { Log.Error("Could not remove the uninstall entry", ex); }
            TryDeleteFile(AppInfo.StartMenuShortcut);
            Log.FilePath = null; // the log lives in the data folder we are deleting
            TryDeleteDirectory(AppInfo.DataDir);

            if (AppInfo.IsRunningInstalledCopy) RemoveRunningCopy(AppInfo.InstallDir);
            else TryDeleteDirectory(AppInfo.InstallDir);

            if (!quiet) MessageBox.Show(L.T.UninstallDone, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 0;
        }

        /// <summary>Asks every running instance to quit cleanly, then force-closes what is left.</summary>
        public static void StopRunningInstances()
        {
            try
            {
                using (var ev = EventWaitHandle.OpenExisting(AppInfo.QuitEventName)) ev.Set();
            }
            catch (WaitHandleCannotBeOpenedException) { /* nothing running */ }
            catch (Exception ex) { Log.Error("Could not signal the running instance", ex); }

            var deadline = DateTime.UtcNow.AddSeconds(8);
            while (DateTime.UtcNow < deadline && FindAppProcessIds().Any()) Thread.Sleep(250);
            foreach (int pid in FindAppProcessIds()) TryKill(pid);
        }

        private static int[] FindAppProcessIds()
        {
            int self = Process.GetCurrentProcess().Id;
            return Process.GetProcessesByName(AppInfo.Name).Select(p => p.Id).Where(id => id != self).ToArray();
        }

        private static void TryKill(int pid)
        {
            try
            {
                using (var p = Process.GetProcessById(pid))
                {
                    p.Kill();
                    p.WaitForExit(3000);
                }
            }
            catch { /* already gone */ }
        }

        private static void CopyWithRetry(string source, string target)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    File.Copy(source, target, true);
                    return;
                }
                catch (IOException) when (attempt < 20)
                {
                    Thread.Sleep(250); // the old exe may take a moment to be released
                }
                catch (UnauthorizedAccessException) when (attempt < 20)
                {
                    Thread.Sleep(250);
                }
            }
        }

        private static void RegisterUninstallEntry()
        {
            using (var k = Registry.CurrentUser.CreateSubKey(UninstallKeyPath))
            {
                if (k == null) return;
                string exe = AppInfo.InstalledExe;
                k.SetValue("DisplayName", AppInfo.Name);
                k.SetValue("DisplayVersion", AppInfo.VersionString);
                k.SetValue("Publisher", AppInfo.Publisher);
                k.SetValue("DisplayIcon", exe + ",0");
                k.SetValue("InstallLocation", AppInfo.InstallDir);
                k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
                k.SetValue("UninstallString", "\"" + exe + "\" --uninstall");
                k.SetValue("QuietUninstallString", "\"" + exe + "\" --uninstall --quiet");
                k.SetValue("URLInfoAbout", AppInfo.RepoUrl);
                k.SetValue("HelpLink", AppInfo.RepoUrl + "/issues");
                k.SetValue("URLUpdateInfo", AppInfo.RepoUrl + "/releases");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("EstimatedSize", DirectorySizeKb(AppInfo.InstallDir), RegistryValueKind.DWord);
            }
        }

        private static int DirectorySizeKb(string dir)
        {
            try
            {
                long bytes = new DirectoryInfo(dir).EnumerateFiles("*", SearchOption.AllDirectories).Sum(f => f.Length);
                return (int)Math.Min(int.MaxValue, bytes / 1024);
            }
            catch { return 0; }
        }

        /// <summary>Creates the Start menu shortcut through the WScript.Shell COM object (late-bound).</summary>
        private static void CreateStartMenuShortcut()
        {
            try
            {
                var shellType = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(shellType);
                object link = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell,
                    new object[] { AppInfo.StartMenuShortcut });
                var linkType = link.GetType();
                linkType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { AppInfo.InstalledExe });
                linkType.InvokeMember("Arguments", BindingFlags.SetProperty, null, link, new object[] { "" });
                linkType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { AppInfo.InstallDir });
                linkType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, new object[] { AppInfo.InstalledExe + ",0" });
                linkType.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { "Watches for new NVIDIA drivers and installs them silently" });
                linkType.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            }
            catch (Exception ex)
            {
                Log.Error("Could not create the Start menu shortcut", ex);
            }
        }

        /// <summary>
        /// A running exe cannot be deleted but can be renamed: move it to the temp folder, then delete the
        /// program folder. No cmd.exe or script involved (antivirus heuristics dislike self-deletion scripts).
        /// </summary>
        private static void RemoveRunningCopy(string dir)
        {
            try
            {
                File.Move(AppInfo.CurrentExe, Path.Combine(Path.GetTempPath(), AppInfo.Name + "-removed-" + Guid.NewGuid().ToString("N") + ".tmp"));
            }
            catch (Exception ex) { Log.Error("Could not move the running exe", ex); }
            TryDeleteDirectory(dir);
        }

        private static void TryDeleteFile(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch (Exception ex) { Log.Error("Could not delete " + path, ex); }
        }

        private static void TryDeleteDirectory(string path)
        {
            for (int attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    if (Directory.Exists(path)) Directory.Delete(path, true);
                    return;
                }
                catch (Exception) when (attempt < 4)
                {
                    Thread.Sleep(400);
                }
                catch (Exception ex)
                {
                    Log.Error("Could not delete " + path, ex);
                }
            }
        }
    }
}
