using System;
using System.Globalization;
using System.Linq;

namespace nVidiaDriverSilentUpdater.Driver
{
    /// <summary>NVIDIA driver versions, such as 621.47. Windows calls the same driver 32.0.16.2147.</summary>
    internal static class DriverVersion
    {
        /// <summary>"32.0.16.2147" → 621.47: the last five digits. Null when it is not such a version.</summary>
        public static Version FromWindows(string windowsVersion)
        {
            if (string.IsNullOrEmpty(windowsVersion)) return null;
            string digits = new string(windowsVersion.Where(c => c >= '0' && c <= '9').ToArray());
            if (digits.Length < 5) return null;
            digits = digits.Substring(digits.Length - 5);
            return new Version(int.Parse(digits.Substring(0, 3), CultureInfo.InvariantCulture), int.Parse(digits.Substring(3), CultureInfo.InvariantCulture));
        }

        /// <summary>"621.47" → 621.47. Null when it is not a version.</summary>
        public static Version Parse(string text) =>
            Version.TryParse(text?.Trim() ?? "", out var v) ? new Version(v.Major, v.Minor) : null;

        /// <summary>Always two decimals: 621.01, not 621.1.</summary>
        public static string Show(Version v) =>
            v == null ? "?" : v.Major.ToString(CultureInfo.InvariantCulture) + "." + v.Minor.ToString("00", CultureInfo.InvariantCulture);
    }
}
