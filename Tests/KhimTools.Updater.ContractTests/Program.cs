using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using KhimTools.Tools.Updater.Models;
using KhimTools.Tools.Updater.Services;

internal static class Program
{
    private static int _checks;
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        _checks++;
    }
    private sealed class ResponseHandler : HttpMessageHandler
    {
        private readonly string _content;
        public ResponseHandler(string content) { _content = content; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (_content == null) throw new HttpRequestException("SYNTHETIC offline response");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(_content) });
        }
    }
    private static async Task<UpdateInfo> Discover(string content)
    {
        using (var client = new HttpClient(new ResponseHandler(content)))
            return await new UpdateService(client).CheckForUpdatesAsync();
    }
    private static async Task CheckReleaseGuard()
    {
        const string tag = "v9.8.7";
        const string url = "https://github.com/nguyenkhiemkhiem079-boop/KhiemTools_/releases/download/v9.8.7/K-TOOLS.msi";
        string digest = new string('A', 64);
        var info = new UpdateInfo { LatestVersion = tag, DiscoverySucceeded = true, DownloadUrlMsi = url, Sha256Msi = digest };
        var asset = new { name = "K-TOOLS.msi", state = "uploaded", browser_download_url = url, digest = "sha256:" + digest };
        string payload = Newtonsoft.Json.JsonConvert.SerializeObject(new { tag_name = tag, draft = false, prerelease = false, assets = new[] { asset } });
        using (var client = new HttpClient(new ResponseHandler(payload)))
        {
            var release = await new UpdateService(client).VerifyReleaseAsync(info);
            Check(release.MsiUrl == url && release.NotesUrl.EndsWith("/tag/" + tag), "Verified release URLs");
        }
        foreach (string bad in new[] { payload.Replace(tag, "v9.9.9"), payload.Replace("false","true"),
            payload.Replace("uploaded", "pending"), payload.Replace(digest, "unknown"), payload.Replace(url, url + "?query"),
            payload.Replace("sha256:", "other:"), "{}", Newtonsoft.Json.JsonConvert.SerializeObject(new { tag_name = tag, draft = false, prerelease = false, assets = new[] { asset, asset } }) })
        {
            using var client = new HttpClient(new ResponseHandler(bad));
            bool refused = false;
            try { await new UpdateService(client).VerifyReleaseAsync(info); }
            catch (InvalidOperationException) { refused = true; }
            Check(refused, "Reject invalid release metadata");
        }
        foreach (string variant in new[] {"missing hash", "wrong URL", "invalid tag", "failed discovery"})
        {
            var invalid = new UpdateInfo { LatestVersion = tag, DiscoverySucceeded = true, DownloadUrlMsi = url, Sha256Msi = digest };
            if (variant == "missing hash") invalid.Sha256Msi = "";
            if (variant == "wrong URL") invalid.DownloadUrlMsi += "?extra";
            if (variant == "invalid tag") invalid.LatestVersion = "v9.8.7-rc";
            if (variant == "failed discovery") invalid.DiscoverySucceeded = false;
            using var client = new HttpClient(new ResponseHandler(null));
            bool refused = false;
            try { await new UpdateService(client).VerifyReleaseAsync(invalid); }
            catch (InvalidOperationException) { refused = true; }
            Check(refused, variant);
        }
        Check(!UpdateService.IsOfficialReleaseUrl(url), "No binary URL handed to shell");
        var file = System.IO.Path.GetTempFileName();
        try
        {
            string actual;
            Check(!KhiemToolsApp.Deployment.SafeDeploymentEngine.VerifyMsiSha256(file, null, out actual), "No digest, no verification");
            foreach (string hash in new[] { null, "", "not a hash", digest, actual })
            {
                bool refused = false;
                try { new KhiemToolsApp.Deployment.SafeDeploymentEngine().DeployMsi(file, hash, null, tag); }
                catch (KhiemToolsApp.Deployment.DeploymentValidationException) { refused = true; }
                Check(refused, "Unsigned fixture cannot reach Windows Installer");
            }
        }
        finally { System.IO.File.Delete(file); }
    }
    private static async Task Main()
    {
        var empty = new UpdateInfo();
        Check(!empty.DiscoverySucceeded && empty.LatestVersion == "" && empty.ReleaseDate == "", "No fabricated release defaults");
        UpdateInfo valid = await Discover("{\"latest_version\":\"v9.8.7\",\"release_date\":\"SYNTHETIC TEST ONLY\",\"changelog\":[\"SYNTHETIC\"]}");
        Check(valid.DiscoverySucceeded && valid.LatestVersion == "v9.8.7" && valid.ReleaseDate == "SYNTHETIC TEST ONLY", "Valid metadata is preserved exactly");
        UpdateInfo offline = await Discover(null);
        Check(!offline.DiscoverySucceeded && offline.LatestVersion == "" && offline.ReleaseDate == "" && !string.IsNullOrWhiteSpace(offline.DiscoveryError), "Offline failure stays unavailable");
        UpdateInfo malformed = await Discover("{bad-json");
        Check(!malformed.DiscoverySucceeded && malformed.LatestVersion == "", "Malformed JSON cannot become a release");
        UpdateInfo missing = await Discover("{}");
        Check(!missing.DiscoverySucceeded && missing.ReleaseDate == "", "Missing release identity is blocked");
        Check(UpdateService.IsOfficialReleaseUrl("https://github.com/nguyenkhiemkhiem079-boop/KhiemTools_/releases/latest") &&
              !UpdateService.IsOfficialReleaseUrl("https://github.com.evil.invalid/nguyenkhiemkhiem079-boop/KhiemTools_/releases/latest") &&
              !UpdateService.IsOfficialReleaseUrl("file:///C:/updater.exe"), "Download route stays on the official HTTPS repository");
        await CheckReleaseGuard();
        Console.WriteLine("UPDATER_CONTRACT=PASS (" + _checks + " checks); deterministic fake HTTP, no live network or installation.");
    }
}
