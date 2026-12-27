using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Threading.Tasks;

namespace nVidiaDriverSilentUpdater.Driver
{
    /// <summary>The app's side of an update: starts the elevated process and follows it.</summary>
    internal static class DriverUpdate
    {
        private const int UserRefused = 1223;

        /// <summary>Returns the last message of the elevated process; null when the user refused administrator rights.</summary>
        public static Task<DriverProgress?> RunAsync(DriverRelease release, IProgress<DriverProgress> progress) => Task.Run(() => Run(release, progress));

        private static DriverProgress? Run(DriverRelease release, IProgress<DriverProgress> progress)
        {
            string name = AppInfo.Name + "-" + Guid.NewGuid().ToString("N");
            using (var pipe = new NamedPipeServerStream(name, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous))
            {
                try
                {
                    // Returns once the user has answered Windows' question.
                    using (Process.Start(new ProcessStartInfo(AppInfo.CurrentExe,
                        "--install-driver " + name + " " + DriverVersion.Show(release.Version) + " \"" + release.DownloadUrl + "\"") { UseShellExecute = true, Verb = "runas" })) { }
                }
                catch (Win32Exception ex) when (ex.NativeErrorCode == UserRefused) { return null; }

                var connection = pipe.BeginWaitForConnection(null, null);
                if (!connection.AsyncWaitHandle.WaitOne(20000)) throw new TimeoutException("the update process did not answer");
                pipe.EndWaitForConnection(connection);

                using (var reader = new StreamReader(pipe))
                    for (string line; (line = reader.ReadLine()) != null;)
                    {
                        var p = DriverProgress.Parse(line);
                        if (!p.HasValue) continue;
                        if (p.Value.IsEnd) return p;
                        progress?.Report(p.Value);
                    }
                return new DriverProgress { Stage = Stage.Failed, Detail = "the update process stopped" };
            }
        }
    }
}
