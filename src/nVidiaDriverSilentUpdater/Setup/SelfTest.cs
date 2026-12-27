using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using nVidiaDriverSilentUpdater.Core;
using nVidiaDriverSilentUpdater.Driver;
using nVidiaDriverSilentUpdater.UI;

namespace nVidiaDriverSilentUpdater.Setup
{
    /// <summary>
    /// Run by CI on the published exe. "--self-test DIR" checks what needs no network and saves pictures of the
    /// windows. "--live-test DIR" asks NVIDIA for a real driver, then downloads, checks and runs its silent setup:
    /// for throwaway machines without an NVIDIA card only, where that setup must refuse. Exit code 0 = OK.
    /// </summary>
    internal static class SelfTest
    {
        private static readonly StringBuilder Report = new StringBuilder();
        private static int _failures;

        public static int Run(string dir, bool live)
        {
            dir = Path.GetFullPath(dir);
            Directory.CreateDirectory(dir);
            Log.FilePath = Path.Combine(dir, "error.log");
            Report.AppendLine(AppInfo.Name + " " + AppInfo.VersionString + (live ? " live test" : " self-test"));
            if (live) RunLive();
            else RunOffline(dir);
            Report.AppendLine(_failures == 0 ? "PASSED" : "FAILED (" + _failures + ")");
            File.WriteAllText(Path.Combine(dir, live ? "live-test.txt" : "self-test.txt"), Report.ToString(), Encoding.UTF8);
            return _failures == 0 ? 0 : 1;
        }

        private static void RunOffline(string dir)
        {
            Check("graphics card", () =>
            {
                var gpu = Gpu.Find();
                Report.AppendLine("     " + (gpu == null ? "no NVIDIA card" : gpu.Name + ", driver " + DriverVersion.Show(gpu.Installed) + ", present: " + gpu.Present));
            });
            Check("signatures", () =>
            {
                if (Signature.IsFromNvidia(AppInfo.CurrentExe)) throw new Exception("an unsigned file was accepted");
                // Validly signed, but by Microsoft.
                string dotnet = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"dotnet\dotnet.exe");
                if (File.Exists(dotnet) && Signature.IsFromNvidia(dotnet)) throw new Exception("another publisher was accepted");
            });
            Check("icons", () =>
            {
                foreach (IconState state in Enum.GetValues(typeof(IconState)))
                {
                    foreach (int size in new[] { 16, 24, 32, 64 })
                        using (var bitmap = EyeIcon.Draw(size, state)) bitmap.Save(Path.Combine(dir, "icon-" + state + "-" + size + ".png"), ImageFormat.Png);
                    using (EyeIcon.Create(state)) { }
                }
            });
            Check("warning", () =>
            {
                Warning("fr", new DriverProgress { Stage = Stage.Downloading, Value = 412, Total = 874 }, Path.Combine(dir, "warning-fr-download.png"));
                Warning("fr", new DriverProgress { Stage = Stage.Installing, Value = 83 }, Path.Combine(dir, "warning-fr.png"));
                Warning("en", new DriverProgress { Stage = Stage.Installing, Value = 83 }, Path.Combine(dir, "warning-en.png"));
            });
            Check("window", () =>
            {
                foreach (string language in new[] { "en", "fr" })
                {
                    L.Apply(language);
                    var t = L.T;
                    using (var form = new MainForm())
                    {
                        form.Show(new ViewState
                        {
                            Card = "GeForce RTX 4070 Laptop GPU", Installed = "621.01", Latest = "621.47", LastCheck = DateTime.Now.ToString(t.DateFormat, t.Culture),
                            Action = t.Format(t.MenuInstallDriverFormat, "621.47"), ActionEnabled = true,
                        });
                        form.BringUp();
                        Application.DoEvents();
                        Capture(form, Path.Combine(dir, "window-" + language + ".png"));
                    }
                }
            });
        }

        private static void RunLive()
        {
            DriverRelease release = null;
            Check("NVIDIA's answers", () =>
            {
                foreach (string card in new[] { "GeForce RTX 4070 Laptop GPU", "GeForce RTX 3060", "GeForce GTX 1060 6GB" })
                {
                    var found = Catalog.GetLatestAsync(card).GetAwaiter().GetResult();
                    Report.AppendLine("     " + card + ": " + DriverVersion.Show(found.Version) + ", " + found.DownloadUrl + ", " + found.PageUrl);
                    if (release == null) release = found;
                }
            });
            if (release == null) return;
            Check("driver update", () =>
            {
                if (Gpu.Find() != null) throw new Exception("this PC has an NVIDIA card: not running the setup");
                var stages = new List<Stage>();
                var clock = Stopwatch.StartNew();
                var end = DriverUpdate.RunAsync(release, new Recorder(stages)).GetAwaiter().GetResult();
                Report.AppendLine("     " + string.Join(", ", stages.Distinct()) + ", then " + end?.Compose() + " in " + (int)clock.Elapsed.TotalSeconds + " s");
                if (!stages.Contains(Stage.Installing) || end?.Stage != Stage.Finished) throw new Exception("the setup did not run to its end");
                if (end.Value.Value == 0) throw new Exception("the setup succeeded without a card");
            });
        }

        private sealed class Recorder : IProgress<DriverProgress>
        {
            private readonly List<Stage> _stages;
            public Recorder(List<Stage> stages) => _stages = stages;
            public void Report(DriverProgress value) => _stages.Add(value.Stage);
        }

        private static void Check(string name, Action action)
        {
            try
            {
                action();
                Report.AppendLine("OK   " + name);
            }
            catch (Exception ex)
            {
                _failures++;
                Report.AppendLine("FAIL " + name + ": " + ex);
            }
        }

        private static void Warning(string language, DriverProgress progress, string file)
        {
            L.Apply(language);
            using (var form = new WarningForm())
            {
                form.SetProgress(progress);
                form.Show();
                for (int i = 0; i < 20; i++)
                {
                    Application.DoEvents();
                    System.Threading.Thread.Sleep(30);
                }
                var screen = Screen.PrimaryScreen.WorkingArea;
                if (!form.TopMostStyle || !screen.Contains(form.Bounds) || form.Left < screen.Width / 2 && screen.Width > 2 * form.Width || form.Top < screen.Height / 2)
                    throw new Exception("not on top at the bottom right: " + form.Bounds + " in " + screen);
                Capture(form, file);
            }
        }

        private static void Capture(Form form, string file)
        {
            using (var bitmap = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size));
                bitmap.Save(file, ImageFormat.Png);
            }
        }
    }
}
