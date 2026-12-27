using nVidiaDriverSilentUpdater.Core;
using nVidiaDriverSilentUpdater.Driver;

namespace nVidiaDriverSilentUpdater.UI
{
    internal static class StageText
    {
        public static string Describe(DriverProgress p, Strings t)
        {
            switch (p.Stage)
            {
                case Stage.Downloading: return p.Total > 0 ? t.Format(t.StageDownloadingFormat, p.Value, p.Total) : t.StageDownloading;
                case Stage.Verifying: return t.StageVerifying;
                case Stage.Installing: return p.Value > 0 ? t.Format(t.StageInstallingFormat, p.Value / 60, p.Value % 60) : t.StageInstalling;
                default: return t.StageStarting;
            }
        }
    }
}
