using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace nVidiaDriverSilentUpdater.Core
{
    /// <summary>User settings stored as JSON in %LOCALAPPDATA%\nVidiaDriverSilentUpdater\config.json. Unknown keys are preserved.</summary>
    internal sealed class Settings
    {
        private const string KeyLanguage = "Language";
        private const string KeyLastUpdateCheck = "LastUpdateCheck";
        private const string KeyLastDriverCheck = "LastDriverCheck";
        private const string KeyAnnouncedDriver = "AnnouncedDriver";

        private readonly string _path;
        private readonly Dictionary<string, object> _values;

        private Settings(string path, Dictionary<string, object> values)
        {
            _path = path;
            _values = values;
        }

        public static Settings Load(string path)
        {
            var values = new Dictionary<string, object>(StringComparer.Ordinal);
            try
            {
                if (File.Exists(path))
                    foreach (var kv in Json.ParseObject(File.ReadAllText(path, Encoding.UTF8))) values[kv.Key] = kv.Value;
            }
            catch (Exception ex)
            {
                Log.Error("Unreadable settings, starting fresh", ex);
            }
            return new Settings(path, values);
        }

        /// <summary>"auto", "en" or "fr".</summary>
        public string Language
        {
            get => _values.GetString(KeyLanguage) ?? "auto";
            set { _values[KeyLanguage] = value; Save(); }
        }

        public DateTimeOffset? LastUpdateCheck
        {
            get => _values.GetDate(KeyLastUpdateCheck);
            set { _values[KeyLastUpdateCheck] = value?.ToString("o", CultureInfo.InvariantCulture); Save(); }
        }

        /// <summary>Last successful question to NVIDIA.</summary>
        public DateTimeOffset? LastDriverCheck
        {
            get => _values.GetDate(KeyLastDriverCheck);
            set { _values[KeyLastDriverCheck] = value?.ToString("o", CultureInfo.InvariantCulture); Save(); }
        }

        /// <summary>Driver version already announced with a notification, so that each one is announced once.</summary>
        public string AnnouncedDriver
        {
            get => _values.GetString(KeyAnnouncedDriver);
            set { _values[KeyAnnouncedDriver] = value; Save(); }
        }

        private void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path));
                File.WriteAllText(_path, Json.Serialize(_values), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Log.Error("Could not save settings", ex);
            }
        }
    }
}
