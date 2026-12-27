using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;
using nVidiaDriverSilentUpdater.Core;
using nVidiaDriverSilentUpdater.Setup;

namespace nVidiaDriverSilentUpdater.Driver
{
    /// <summary>A driver published by NVIDIA.</summary>
    internal sealed class DriverRelease
    {
        public Version Version { get; set; }
        public string DownloadUrl { get; set; }
        /// <summary>Release notes page. May be null.</summary>
        public string PageUrl { get; set; }
    }

    /// <summary>A line of NVIDIA's product list.</summary>
    internal sealed class Product
    {
        public string Name, SeriesId, ProductId;
    }

    /// <summary>The graphics card is not in NVIDIA's product list.</summary>
    internal sealed class UnknownProductException : Exception
    {
        public UnknownProductException(string gpu) : base(gpu) { }
    }

    /// <summary>
    /// Asks NVIDIA for the newest certified (WHQL) Game Ready driver of a graphics card. These are the services
    /// behind NVIDIA's own driver search page. They are not documented and may change.
    /// </summary>
    internal static class Catalog
    {
        private const string ProductsUrl = "https://www.nvidia.com/Download/API/lookupValueSearch.aspx?TypeID=3";
        private const string DriversUrl = "https://gfwsl.geforce.com/services_toolkit/services/com/nvidia/services/AjaxDriverService.php";

        public static async Task<DriverRelease> GetLatestAsync(string gpuName)
        {
            string xml = await Http.Client.GetStringAsync(ProductsUrl).ConfigureAwait(false);
            var products = FindProducts(xml, gpuName);
            if (products.Count == 0) throw new UnknownProductException(gpuName);
            foreach (var product in products)
            {
                var json = await Http.GetJsonAsync(BuildQuery(product, Environment.OSVersion.Version.Build)).ConfigureAwait(false);
                var release = ParseDrivers(json);
                if (release != null) return release;
            }
            throw new FormatException("no driver in NVIDIA's answer");
        }

        internal static string BuildQuery(Product product, int windowsBuild) =>
            DriversUrl + "?func=DriverManualLookup&psid=" + Uri.EscapeDataString(product.SeriesId) + "&pfid=" + Uri.EscapeDataString(product.ProductId) +
            "&osID=" + (windowsBuild >= 22000 ? 135 : 57) + // Windows 11, Windows 10 64-bit
            "&languageCode=1033&isWHQL=1&dch=1&sort1=0&numberOfResults=1";

        /// <summary>The products with this name; without the memory size or "Max-Q" when the full name is not listed.</summary>
        internal static List<Product> FindProducts(string xml, string gpuName)
        {
            var all = XDocument.Parse(xml).Descendants("LookupValue").Select(e => new Product
            {
                Name = Gpu.CleanName((string)e.Element("Name")),
                SeriesId = (string)e.Attribute("ParentID") ?? "",
                ProductId = ((string)e.Element("Value") ?? "").Trim(),
            }).ToList();
            foreach (string name in new[] { gpuName, Regex.Replace(gpuName, @"\s+(\d+\s?GB|with Max-Q Design)$", "", RegexOptions.IgnoreCase) })
            {
                var found = all.Where(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
                if (found.Count > 0) return found;
            }
            return new List<Product>();
        }

        /// <summary>Null when the answer holds no driver.</summary>
        internal static DriverRelease ParseDrivers(Dictionary<string, object> json)
        {
            var first = json.TryGetValue("IDS", out var ids) && ids is List<object> list ? list.FirstOrDefault() as Dictionary<string, object> : null;
            var info = first.GetObject("downloadInfo");
            var version = DriverVersion.Parse(info.GetString("Version")
                ?? info.GetDouble("Version")?.ToString("0.00", CultureInfo.InvariantCulture));
            string url = Uri.UnescapeDataString(info.GetString("DownloadURL") ?? "");
            if (version == null || !IsNvidiaUrl(url)) return null;
            string page = Uri.UnescapeDataString(info.GetString("DetailsURL") ?? "");
            return new DriverRelease { Version = version, DownloadUrl = url, PageUrl = IsNvidiaUrl(page) ? page : null };
        }

        /// <summary>Secure address on nvidia.com, and nothing else.</summary>
        internal static bool IsNvidiaUrl(string url) =>
            Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            && uri.Host.EndsWith(".nvidia.com", StringComparison.OrdinalIgnoreCase) && url.IndexOf('"') < 0;
    }
}
