using System;
using System.Globalization;

namespace nVidiaDriverSilentUpdater.Core
{
    /// <summary>All user-visible strings. One instance per language; compile-time checked.</summary>
    internal sealed class Strings
    {
        public CultureInfo Culture;

        // Menu
        public string MenuInstallDriverFormat, MenuCheckDriver, MenuOpen, MenuReleaseNotesFormat, MenuLanguage, MenuLanguageSystem,
            MenuCheckUpdates, MenuInstallUpdateFormat, MenuAboutFormat, MenuQuit;

        // Tray
        public string TooltipIdle, TooltipCurrentFormat, TooltipAvailableFormat, TooltipUpdating;
        public string InstalledFormat, UpdatedFormat, UpToDateFormat, UpdateAvailableFormat, UpdateCheckFailedFormat, UpdateDownloading, UpdateFailedFormat;
        public string UninstallConfirm, UninstallDone, StartFailedFormat;

        // Driver: {0} = version
        public string DriverAvailableFormat, DriverUpToDateFormat, DriverCheckFailedFormat, NoCard, CardOff, UnknownCardFormat;
        /// <summary>{0} = new version, {1} = previous version.</summary>
        public string DriverInstalledFormat;
        public string DriverRestartFormat, RestartAdvice, DriverRefused, DriverBadSignature, DriverTimedOut, DriverFailedFormat, DriverSetupFailedFormat;

        // Warning shown during the update
        public string WarningTitle, WarningText;
        public string StageStarting, StageDownloading, StageVerifying, StageInstalling;
        /// <summary>{0} = received, {1} = total, in megabytes.</summary>
        public string StageDownloadingFormat;
        /// <summary>{0} = minutes, {1} = seconds.</summary>
        public string StageInstallingFormat;

        // Window
        public string Card, InstalledDriver, LatestDriver, LastCheck, LogTitle, LogEmpty, None, Never, DateFormat;
        // Log: {0} = card, {1} = installed, {2} = new version, {3} = address
        public string LogStartFormat, LogSetupEndedFormat;

        public static readonly Strings En = new Strings
        {
            Culture = CultureInfo.GetCultureInfo("en-US"),
            MenuInstallDriverFormat = "Install driver {0}",
            MenuCheckDriver = "Check for a new driver",
            MenuOpen = "Open",
            MenuReleaseNotesFormat = "Release notes for driver {0}",
            MenuLanguage = "Language",
            MenuLanguageSystem = "System default",
            MenuCheckUpdates = "Check for updates of this app",
            MenuInstallUpdateFormat = "Install app update v{0}",
            MenuAboutFormat = "nVidiaDriverSilentUpdater {0} on GitHub",
            MenuQuit = "Quit",
            TooltipIdle = "nVidiaDriverSilentUpdater",
            TooltipCurrentFormat = "NVIDIA driver {0}, up to date",
            TooltipAvailableFormat = "New NVIDIA driver: {0}",
            TooltipUpdating = "NVIDIA driver update in progress",
            InstalledFormat = "Version {0} is installed. It looks for a new NVIDIA driver every day.",
            UpdatedFormat = "Updated to version {0}.",
            UpToDateFormat = "Version {0} of the app is up to date.",
            UpdateAvailableFormat = "App update available: v{0} (right click the icon to install it)",
            UpdateCheckFailedFormat = "Could not check for app updates: {0}",
            UpdateDownloading = "Downloading the app update…",
            UpdateFailedFormat = "App update failed: {0}",
            UninstallConfirm = "Uninstall nVidiaDriverSilentUpdater and delete its settings? Your NVIDIA driver stays installed.",
            UninstallDone = "nVidiaDriverSilentUpdater has been uninstalled.",
            StartFailedFormat = "nVidiaDriverSilentUpdater could not start: {0}",
            DriverAvailableFormat = "NVIDIA driver {0} is available. Click here to install it.",
            DriverUpToDateFormat = "Your NVIDIA driver is up to date ({0}).",
            DriverCheckFailedFormat = "Could not ask NVIDIA for the latest driver: {0}",
            NoCard = "No NVIDIA graphics card found.",
            CardOff = "The NVIDIA graphics card is switched off. Turn it back on (graphics mode of the laptop), then try again.",
            UnknownCardFormat = "NVIDIA does not list this graphics card: {0}",
            DriverInstalledFormat = "Driver {0} is installed (previously {1}). You can play again.",
            DriverRestartFormat = "The setup has ended, but driver {0} is not active yet. Restart Windows to finish.",
            RestartAdvice = "Restart Windows to finish.",
            DriverRefused = "Update canceled: administrator rights are needed to install a driver.",
            DriverBadSignature = "Update stopped: the downloaded file is not signed by NVIDIA. Nothing was installed.",
            DriverTimedOut = "NVIDIA's setup is still running after 45 minutes. Restart Windows, then try again.",
            DriverFailedFormat = "The driver update failed: {0}",
            DriverSetupFailedFormat = "NVIDIA's setup failed (code {0}). Your previous driver is still in place.",
            WarningTitle = "Graphics driver update in progress",
            WarningText = "Do not start a game or a 3D app until this message disappears. The screen may flicker or go black for a few seconds: this is normal.",
            StageStarting = "Waiting for your permission…",
            StageDownloading = "Downloading…",
            StageDownloadingFormat = "Downloading: {0:N0} of {1:N0} MB",
            StageVerifying = "Checking the file…",
            StageInstalling = "Installing…",
            StageInstallingFormat = "Installing: {0} min {1:00} s",
            Card = "Graphics card",
            InstalledDriver = "Installed driver",
            LatestDriver = "Latest driver",
            LastCheck = "Last check",
            LogTitle = "Last update",
            LogEmpty = "No driver update yet.",
            None = "none",
            Never = "never",
            DateFormat = "MMM d, h:mm tt",
            LogStartFormat = "{0}: driver {1} → {2}\r\n{3}",
            LogSetupEndedFormat = "NVIDIA's setup ended with code {0}",
        };

        public static readonly Strings Fr = new Strings
        {
            Culture = CultureInfo.GetCultureInfo("fr-FR"),
            MenuInstallDriverFormat = "Installer le pilote {0}",
            MenuCheckDriver = "Rechercher un nouveau pilote",
            MenuOpen = "Ouvrir",
            MenuReleaseNotesFormat = "Nouveautés du pilote {0}",
            MenuLanguage = "Langue",
            MenuLanguageSystem = "Langue du système",
            MenuCheckUpdates = "Rechercher une mise à jour de l'utilitaire",
            MenuInstallUpdateFormat = "Installer la mise à jour v{0} de l'utilitaire",
            MenuAboutFormat = "nVidiaDriverSilentUpdater {0} sur GitHub",
            MenuQuit = "Quitter",
            TooltipIdle = "nVidiaDriverSilentUpdater",
            TooltipCurrentFormat = "Pilote NVIDIA {0}, à jour",
            TooltipAvailableFormat = "Nouveau pilote NVIDIA : {0}",
            TooltipUpdating = "Mise à jour du pilote NVIDIA en cours",
            InstalledFormat = "La version {0} est installée. Elle cherche un nouveau pilote NVIDIA chaque jour.",
            UpdatedFormat = "Mise à jour vers la version {0} effectuée.",
            UpToDateFormat = "La version {0} de l'utilitaire est à jour.",
            UpdateAvailableFormat = "Mise à jour de l'utilitaire disponible : v{0} (clic droit sur l'icône pour l'installer)",
            UpdateCheckFailedFormat = "Impossible de vérifier les mises à jour de l'utilitaire : {0}",
            UpdateDownloading = "Téléchargement de la mise à jour de l'utilitaire…",
            UpdateFailedFormat = "Échec de la mise à jour de l'utilitaire : {0}",
            UninstallConfirm = "Désinstaller nVidiaDriverSilentUpdater et supprimer ses réglages ? Votre pilote NVIDIA reste installé.",
            UninstallDone = "nVidiaDriverSilentUpdater a été désinstallé.",
            StartFailedFormat = "nVidiaDriverSilentUpdater n'a pas pu démarrer : {0}",
            DriverAvailableFormat = "Le pilote NVIDIA {0} est disponible. Cliquez ici pour l'installer.",
            DriverUpToDateFormat = "Votre pilote NVIDIA est à jour ({0}).",
            DriverCheckFailedFormat = "Impossible de demander le dernier pilote à NVIDIA : {0}",
            NoCard = "Aucune carte graphique NVIDIA trouvée.",
            CardOff = "La carte graphique NVIDIA est éteinte. Réactivez-la (mode graphique du portable), puis réessayez.",
            UnknownCardFormat = "NVIDIA ne répertorie pas cette carte graphique : {0}",
            DriverInstalledFormat = "Le pilote {0} est installé (avant : {1}). Vous pouvez rejouer.",
            DriverRestartFormat = "L'installation est terminée, mais le pilote {0} n'est pas encore actif. Redémarrez Windows pour finir.",
            RestartAdvice = "Redémarrez Windows pour finir.",
            DriverRefused = "Mise à jour annulée : il faut les droits administrateur pour installer un pilote.",
            DriverBadSignature = "Mise à jour arrêtée : le fichier téléchargé n'est pas signé par NVIDIA. Rien n'a été installé.",
            DriverTimedOut = "L'installateur NVIDIA tourne encore après 45 minutes. Redémarrez Windows, puis réessayez.",
            DriverFailedFormat = "La mise à jour du pilote a échoué : {0}",
            DriverSetupFailedFormat = "L'installateur NVIDIA a échoué (code {0}). L'ancien pilote est toujours en place.",
            WarningTitle = "Mise à jour du pilote graphique",
            WarningText = "Ne lancez ni jeu ni application 3D tant que ce message est affiché. L'écran peut clignoter ou devenir noir quelques secondes : c'est normal.",
            StageStarting = "En attente de votre autorisation…",
            StageDownloading = "Téléchargement…",
            StageDownloadingFormat = "Téléchargement : {0:N0} sur {1:N0} Mo",
            StageVerifying = "Vérification du fichier…",
            StageInstalling = "Installation…",
            StageInstallingFormat = "Installation : {0} min {1:00} s",
            Card = "Carte graphique",
            InstalledDriver = "Pilote installé",
            LatestDriver = "Dernier pilote",
            LastCheck = "Dernière vérification",
            LogTitle = "Dernière mise à jour",
            LogEmpty = "Aucune mise à jour de pilote pour l'instant.",
            None = "aucun",
            Never = "jamais",
            DateFormat = "d MMM, HH:mm",
            LogStartFormat = "{0} : pilote {1} → {2}\r\n{3}",
            LogSetupEndedFormat = "L'installateur NVIDIA s'est terminé avec le code {0}",
        };

        public string Format(string format, params object[] args) => string.Format(Culture, format, args);
    }

    /// <summary>Holds the active language. Setting values: "auto" (system), "en", "fr".</summary>
    internal static class L
    {
        public static Strings T { get; private set; } = Strings.En;

        public static void Apply(string setting) => T = Resolve(setting, CultureInfo.CurrentUICulture);

        public static Strings Resolve(string setting, CultureInfo systemCulture)
        {
            switch ((setting ?? "auto").ToLowerInvariant())
            {
                case "en": return Strings.En;
                case "fr": return Strings.Fr;
                default:
                    return string.Equals(systemCulture?.TwoLetterISOLanguageName, "fr", StringComparison.OrdinalIgnoreCase)
                        ? Strings.Fr : Strings.En;
            }
        }
    }
}
