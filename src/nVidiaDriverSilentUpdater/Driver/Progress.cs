using System;
using System.Globalization;

namespace nVidiaDriverSilentUpdater.Driver
{
    internal enum Stage
    {
        Starting,
        Downloading,
        Verifying,
        Installing,
        /// <summary>NVIDIA's setup has ended. Value = its exit code.</summary>
        Finished,
        BadSignature,
        /// <summary>NVIDIA's setup is still running after a very long time.</summary>
        TimedOut,
        Failed,
    }

    /// <summary>One message from the elevated process to the app.</summary>
    internal struct DriverProgress
    {
        public Stage Stage;
        /// <summary>Megabytes received, seconds of installation, or exit code.</summary>
        public long Value;
        /// <summary>Megabytes to receive; 0 when unknown.</summary>
        public long Total;
        /// <summary>Technical detail of a failure.</summary>
        public string Detail;

        public bool IsEnd => Stage >= Stage.Finished;

        public string Compose() =>
            string.Join("|", Stage, Value.ToString(CultureInfo.InvariantCulture), Total.ToString(CultureInfo.InvariantCulture),
                (Detail ?? "").Replace('\r', ' ').Replace('\n', ' '));

        public static DriverProgress? Parse(string line)
        {
            var parts = (line ?? "").Split(new[] { '|' }, 4);
            if (parts.Length != 4 || !Enum.TryParse(parts[0], out Stage stage) || !Enum.IsDefined(typeof(Stage), stage)
                || !long.TryParse(parts[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long value)
                || !long.TryParse(parts[2], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long total)) return null;
            return new DriverProgress { Stage = stage, Value = value, Total = total, Detail = parts[3].Length == 0 ? null : parts[3] };
        }
    }
}
