using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using nVidiaDriverSilentUpdater.Core;

namespace nVidiaDriverSilentUpdater.Driver
{
    /// <summary>
    /// The part of an update that runs as administrator, in its own process: download, signature check, silent
    /// setup. It reports to the app through a pipe, and carries on if the app goes away.
    /// </summary>
    internal static class ElevatedInstaller
    {
        /// <summary>Silent, no restart, no licence page, no final page, no splash screen.</summary>
        private const string SilentArguments = "-s -noreboot -noeula -nofinish -nosplash";
        private const int DownloadAttempts = 3;
        private static readonly TimeSpan SetupLimit = TimeSpan.FromMinutes(45);

        private static StreamWriter _writer;

        public static int Run(string pipeName, string version, string url)
        {
            // Identification: whoever owns the other end cannot act with this process's rights.
            using (var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.Out, PipeOptions.None, TokenImpersonationLevel.Identification))
            {
                pipe.Connect(5000);
                _writer = new StreamWriter(pipe) { AutoFlush = true };
                SetThreadExecutionState(0x80000001); // no automatic sleep until this process ends
                DriverProgress end;
                try { end = Update(version, url); }
                catch (Exception ex)
                {
                    Log.Error("Driver update failed", ex);
                    end = new DriverProgress { Stage = Stage.Failed, Detail = ex.Message };
                }
                Report(end);
                return end.Stage == Stage.Finished ? 0 : 1;
            }
        }

        private static void Report(DriverProgress progress)
        {
            try { _writer?.WriteLine(progress.Compose()); }
            catch (Exception ex) when (ex is IOException || ex is ObjectDisposedException) { _writer = null; } // the app is gone
        }

        private static DriverProgress Update(string version, string url)
        {
            // The arguments come from a process without administrator rights: trust nothing.
            if (DriverVersion.Parse(version) == null || !Catalog.IsNvidiaUrl(url)) throw new ArgumentException("unexpected driver address");

            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp", AppInfo.Name + "-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                string setup = Path.Combine(folder, "nvidia-" + DriverVersion.Show(DriverVersion.Parse(version)) + ".exe");
                Download(url, setup);
                // Kept open until the end, so that nothing can replace the file between the check and the launch.
                using (new FileStream(setup, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    Report(new DriverProgress { Stage = Stage.Verifying });
                    if (!Signature.IsFromNvidia(setup)) return new DriverProgress { Stage = Stage.BadSignature };
                    return RunSetup(setup, folder);
                }
            }
            finally
            {
                try { Directory.Delete(folder, true); }
                catch (Exception ex) { Log.Error("Could not delete " + folder, ex); }
            }
        }

        // ---- Download ----------------------------------------------------------

        private static void Download(string url, string target)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    DownloadOnce(url, target);
                    return;
                }
                catch (Exception ex) when (attempt < DownloadAttempts && (ex is WebException || ex is IOException))
                {
                    Log.Error("Download attempt " + attempt + " failed", ex);
                    Thread.Sleep(5000);
                }
            }
        }

        private static void DownloadOnce(string url, string target)
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = AppInfo.Name + "/" + AppInfo.VersionString;
            request.Timeout = 30000;
            request.ReadWriteTimeout = 60000; // a stalled connection fails, whatever the total duration
            using (var response = request.GetResponse())
            using (var input = response.GetResponseStream())
            using (var output = File.Create(target))
            {
                if (!Catalog.IsNvidiaUrl(response.ResponseUri.AbsoluteUri)) throw new WebException("redirected outside nvidia.com");
                long total = response.ContentLength, done = 0;
                var buffer = new byte[1 << 18];
                var clock = Stopwatch.StartNew();
                Report(new DriverProgress { Stage = Stage.Downloading, Total = Math.Max(0, total) >> 20 });
                for (int n; (n = input.Read(buffer, 0, buffer.Length)) > 0;)
                {
                    output.Write(buffer, 0, n);
                    done += n;
                    if (clock.ElapsedMilliseconds < 500) continue;
                    clock.Restart();
                    Report(new DriverProgress { Stage = Stage.Downloading, Value = done >> 20, Total = Math.Max(0, total) >> 20 });
                }
                if (total > 0 && done != total) throw new IOException("incomplete download");
            }
        }

        // ---- Setup -------------------------------------------------------------

        private static DriverProgress RunSetup(string setup, string folder)
        {
            var clock = Stopwatch.StartNew();
            Report(new DriverProgress { Stage = Stage.Installing });
            using (var process = Process.Start(new ProcessStartInfo(setup, SilentArguments) { UseShellExecute = false, WorkingDirectory = folder }))
            {
                // The download only unpacks NVIDIA's setup.exe and starts it: wait for both.
                var family = new HashSet<int> { process.Id };
                while (true)
                {
                    bool childSetup = Follow(family);
                    if (process.HasExited && !childSetup) break;
                    if (clock.Elapsed > SetupLimit) return new DriverProgress { Stage = Stage.TimedOut };
                    Report(new DriverProgress { Stage = Stage.Installing, Value = (long)clock.Elapsed.TotalSeconds });
                    Thread.Sleep(1000);
                }
                return new DriverProgress { Stage = Stage.Finished, Value = process.ExitCode };
            }
        }

        /// <summary>Adds new descendants to the family; true while a setup.exe among them is running.</summary>
        private static bool Follow(HashSet<int> family)
        {
            bool running = false;
            IntPtr snapshot = CreateToolhelp32Snapshot(2, 0); // processes
            if (snapshot == new IntPtr(-1)) return false;
            try
            {
                var entry = new ProcessEntry { Size = Marshal.SizeOf(typeof(ProcessEntry)) };
                for (bool ok = Process32FirstW(snapshot, ref entry); ok; ok = Process32NextW(snapshot, ref entry))
                {
                    // A child listed before its parent is found one second later.
                    if (family.Contains(entry.ParentId)) family.Add(entry.Id);
                    if (family.Contains(entry.Id) && string.Equals(entry.ExeFile, "setup.exe", StringComparison.OrdinalIgnoreCase)) running = true;
                }
            }
            finally { CloseHandle(snapshot); }
            return running;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct ProcessEntry
        {
            public int Size, Usage, Id;
            public IntPtr DefaultHeapId;
            public int ModuleId, Threads, ParentId, BasePriority, Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string ExeFile;
        }

        [DllImport("kernel32.dll")]
        private static extern uint SetThreadExecutionState(uint flags);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint processId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool Process32FirstW(IntPtr snapshot, ref ProcessEntry entry);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool Process32NextW(IntPtr snapshot, ref ProcessEntry entry);

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr handle);
    }
}
