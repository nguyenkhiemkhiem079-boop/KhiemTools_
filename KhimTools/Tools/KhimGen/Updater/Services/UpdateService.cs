using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;
using KhimTools.Tools.Updater.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Linq;
using System.Text.RegularExpressions;

namespace KhimTools.Tools.Updater.Services
{
    public class UpdateService
    {
        private const string UpdateCheckUrl = "https://raw.githubusercontent.com/nguyenkhiemkhiem079-boop/KhiemTools_/master/update_info.json";
        private static readonly HttpClient UpdateHttpClient = CreateClient();

        private static HttpClient CreateClient()
        {
            var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false });
            client.DefaultRequestHeaders.UserAgent.ParseAdd("KhimToolsUpdater/2");
            return client;
        }
        private readonly HttpClient _httpClient;

        public UpdateService(HttpClient httpClient = null) { _httpClient = httpClient ?? UpdateHttpClient; }

        public static string GetCurrentVersion()
        {
            Version ver = Assembly.GetExecutingAssembly().GetName().Version;
            return ver != null ? $"v{ver.Major}.{ver.Minor}.{ver.Build}" : "Unknown";
        }

        public async Task<UpdateInfo> CheckForUpdatesAsync()
        {
            string currentVer = GetCurrentVersion();
            string discoveryError = "Release metadata is unavailable.";

            try
            {
                string json = await _httpClient.GetStringAsync(new Uri(UpdateCheckUrl)).ConfigureAwait(false);
                var updateInfo = ParseObject(json).ToObject<UpdateInfo>();
                if (updateInfo != null && !string.IsNullOrWhiteSpace(updateInfo.LatestVersion) &&
                    Version.TryParse(updateInfo.LatestVersion.TrimStart('v', 'V').Split('-')[0], out _))
                {
                    updateInfo.CurrentVersion = currentVer;
                    updateInfo.DiscoverySucceeded = true;
                    return updateInfo;
                }
                discoveryError = "Release metadata has no valid latest_version.";
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[KhimTools.UpdateService] Error fetching update from '{UpdateCheckUrl}': {ex.Message}");
                discoveryError = "Release metadata could not be verified: " + ex.Message;
            }

            return new UpdateInfo
            {
                CurrentVersion = currentVer,
                DiscoverySucceeded = false,
                DiscoveryError = discoveryError
            };
        }

        private const string Repository = "nguyenkhiemkhiem079-boop/KhiemTools_";
        private const string Releases = "https://github.com/" + Repository + "/releases/";

        private static JObject ParseObject(string json)
        {
            return JObject.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
        }

        internal static bool IsOfficialReleaseUrl(string value)
        {
            return value == Releases + "latest" ||
                (value != null && value.StartsWith(Releases + "tag/", StringComparison.Ordinal) &&
                 ValidTag(value.Substring((Releases + "tag/").Length)));
        }

        private static bool ValidTag(string tag)
        {
            Version version;
            return tag != null && Regex.IsMatch(tag, @"\Av[0-9]+\.[0-9]+\.[0-9]+\z") &&
                Version.TryParse(tag.Substring(1), out version) && "v" + version.ToString(3) == tag;
        }

        internal sealed class Release
        {
            public string Tag { get; }
            public string Digest { get; }
            public string MsiUrl => Releases + "download/" + Tag + "/K-TOOLS.msi";
            public string NotesUrl => Releases + "tag/" + Tag;
            internal Release(string tag, string digest) { Tag = tag; Digest = digest; }
        }

        internal async Task<Release> VerifyReleaseAsync(UpdateInfo info)
        {
            if (info == null || !info.DiscoverySucceeded || !ValidTag(info.LatestVersion) ||
                !Regex.IsMatch(info.Sha256Msi ?? "", @"\A[0-9A-Fa-f]{64}\z"))
                throw new InvalidOperationException("Missing or invalid release identity.");
            var result = new Release(info.LatestVersion, info.Sha256Msi);
            if (info.DownloadUrlMsi != result.MsiUrl)
                throw new InvalidOperationException("Unexpected MSI address.");
            var url = "https://api.github.com/repos/" + Repository + "/releases/tags/" + result.Tag;
            var release = ParseObject(await _httpClient.GetStringAsync(url).ConfigureAwait(false));
            if ((string)release["tag_name"] != result.Tag ||
                release["draft"]?.Type != JTokenType.Boolean || (bool)release["draft"] ||
                release["prerelease"]?.Type != JTokenType.Boolean || (bool)release["prerelease"] ||
                !(release["assets"] is JArray assets))
                throw new InvalidOperationException("Stable release could not be confirmed.");
            var matches = assets.OfType<JObject>().Where(a => (string)a["name"] == "K-TOOLS.msi").ToList();
            if (matches.Count != 1 || (string)matches[0]["state"] != "uploaded" ||
                (string)matches[0]["browser_download_url"] != result.MsiUrl ||
                !string.Equals((string)matches[0]["digest"], "sha256:" + result.Digest, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Published MSI does not match the manifest.");
            return result;
        }
    }
}
