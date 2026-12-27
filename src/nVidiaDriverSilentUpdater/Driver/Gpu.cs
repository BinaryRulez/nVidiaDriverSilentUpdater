using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using nVidiaDriverSilentUpdater.Core;

namespace nVidiaDriverSilentUpdater.Driver
{
    /// <summary>The NVIDIA graphics card and its installed driver, read from the registry.</summary>
    internal sealed class Gpu
    {
        private const string PciKey = @"SYSTEM\CurrentControlSet\Enum\PCI";
        private const string ClassKey = @"SYSTEM\CurrentControlSet\Control\Class\";
        private const string DisplayClass = "{4d36e968-e325-11ce-bfc1-08002be10318}";

        /// <summary>"GeForce RTX 4070 Laptop GPU", without the brand.</summary>
        public string Name { get; set; }

        /// <summary>Null when Windows runs the card with its own basic driver.</summary>
        public Version Installed { get; set; }

        /// <summary>False when the card is unplugged or switched off, as laptops do in their integrated-graphics mode.</summary>
        public bool Present { get; set; }

        /// <summary>The card in use, otherwise one that Windows remembers. Null when there is none.</summary>
        public static Gpu Find()
        {
            Gpu best = null;
            try
            {
                using (var pci = Registry.LocalMachine.OpenSubKey(PciKey))
                {
                    if (pci == null) return null;
                    foreach (string model in pci.GetSubKeyNames())
                    {
                        if (!model.StartsWith("VEN_10DE", StringComparison.OrdinalIgnoreCase)) continue;
                        using (var modelKey = pci.OpenSubKey(model))
                            foreach (string instance in modelKey.GetSubKeyNames())
                            {
                                var gpu = Read(modelKey, instance, @"PCI\" + model + @"\" + instance);
                                if (gpu != null && (best == null || gpu.Present && !best.Present)) best = gpu;
                            }
                    }
                }
            }
            catch (Exception ex) { Log.Error("Could not look for the graphics card", ex); }
            return best;
        }

        private static Gpu Read(RegistryKey modelKey, string instance, string deviceId)
        {
            using (var device = modelKey.OpenSubKey(instance))
            {
                // NVIDIA cards also hold a sound chip and USB controllers: keep display devices only.
                if (!string.Equals(device?.GetValue("ClassGUID") as string, DisplayClass, StringComparison.OrdinalIgnoreCase)) return null;
                if (!(device.GetValue("Driver") is string driverKey)) return null;
                using (var driver = Registry.LocalMachine.OpenSubKey(ClassKey + driverKey))
                {
                    string name = CleanName(driver?.GetValue("DriverDesc") as string);
                    if (name == null) return null;
                    bool nvidia = (driver.GetValue("ProviderName") as string ?? "").IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0;
                    return new Gpu
                    {
                        Name = name,
                        Installed = nvidia ? DriverVersion.FromWindows(driver.GetValue("DriverVersion") as string) : null,
                        Present = CM_Locate_DevNodeW(out _, deviceId, 0) == 0,
                    };
                }
            }
        }

        internal static string CleanName(string name)
        {
            name = name?.Trim();
            if (string.IsNullOrEmpty(name)) return null;
            return name.StartsWith("NVIDIA ", StringComparison.OrdinalIgnoreCase) ? name.Substring(7).Trim() : name;
        }

        /// <summary>Succeeds only for a device that is present now.</summary>
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
        private static extern int CM_Locate_DevNodeW(out uint devInst, string deviceId, uint flags);
    }
}
