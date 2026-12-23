using ApexSenseBridgeTray.Common;
using ApexSenseBridgeTray.Models;
using ApexSenseBridge.Security;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;

namespace ApexSenseBridgeTray.Services
{
    public class UpdateInfo
    {
        public bool HasUpdate { get; set; }
        public string CurrentVersion { get; set; }
        public string LatestVersion { get; set; }
        public string ReleaseNotes { get; set; }
        // Short NEW!/FIX! bullets from the beginning of the GitHub release:
        // "## Главное в обновлении". Shown in the update prompt.
        public List<ReleaseHighlight> ReleaseHighlights { get; set; } = new List<ReleaseHighlight>();
        public string ReleaseUrl { get; set; }
        public string InstallerUrl { get; set; }
        public string UpdatePackageUrl { get; set; }
        // Portable ZIP + SHA256SUMS.txt from the same GitHub release; used by
        // the checksum-verified automatic portable update.
        public string PortableZipUrl { get; set; }
        public string ChecksumUrl { get; set; }
        public bool RestartRequested { get; set; }
    }

    public sealed class ReleaseHighlight
    {
        public string Kind { get; set; }    // "NEW" or "FIX"
        public string Label { get; set; }   // "NEW!" / "FIX!"
        public string Text { get; set; }
    }

    // Reads the short "Главное в обновлении" block that release notes start
    // with. Each bullet starts with NEW! (shown blue) or FIX! (shown yellow).
    // The API path parses the Markdown release body; the no-API fallback reads
    // the same block from the public GitHub release page HTML.
    public static class ReleaseHighlightsParser
    {
        private const int MaximumHighlights = 12;
        private const string SectionPattern =
            @"^\s{0,3}#{1,6}\s*(?:\d+[\.\)]\s*)?(?:Главное\s+в\s+обновлении|What['’]s\s+new|Release\s+highlights)\s*#*\s*$";
        private const string HeadingHtmlPattern =
            @"(?:Главное\s+в\s+обновлении|What['’]s\s+new|Release\s+highlights)";
        private const string BulletPattern =
            @"^(NEW|FIX)\s*!\s*[:\-–—]?\s*(.+)$";

        public static List<ReleaseHighlight> ParseMarkdown(string markdown)
        {
            var result = new List<ReleaseHighlight>();
            if (string.IsNullOrWhiteSpace(markdown)) return result;
            var lines = markdown.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            var sectionStart = -1;
            for (var index = 0; index < lines.Length; ++index)
            {
                if (Regex.IsMatch(lines[index], SectionPattern,
                        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                {
                    sectionStart = index + 1;
                    break;
                }
            }
            if (sectionStart >= 0)
            {
                for (var index = sectionStart; index < lines.Length; ++index)
                {
                    if (Regex.IsMatch(lines[index], @"^\s{0,3}#{1,6}\s+")) break;
                    TryAddLine(lines[index], result);
                    if (result.Count >= MaximumHighlights) break;
                }
            }
            if (result.Count == 0)
            {
                // Tolerate older/alternative releases where the NEW!/FIX!
                // bullets are not grouped under a heading yet.
                foreach (var line in lines)
                {
                    TryAddLine(line, result);
                    if (result.Count >= MaximumHighlights) break;
                }
            }
            return result;
        }

        public static List<ReleaseHighlight> ParseReleasePageHtml(string html)
        {
            var result = new List<ReleaseHighlight>();
            if (string.IsNullOrWhiteSpace(html)) return result;
            var bodyMarker = html.IndexOf("data-test-selector=\"body-content\"",
                StringComparison.OrdinalIgnoreCase);
            var scopeStart = bodyMarker >= 0 ? bodyMarker : 0;
            var scopeLength = Math.Min(html.Length - scopeStart, 200000);
            var scope = html.Substring(scopeStart, scopeLength);

            var heading = Regex.Match(scope, @"<h[1-6][^>]*>(.*?)</h[1-6]>",
                RegexOptions.IgnoreCase | RegexOptions.Singleline);
            while (heading.Success)
            {
                var headingText = CleanText(heading.Groups[1].Value);
                if (Regex.IsMatch(headingText, HeadingHtmlPattern,
                        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                {
                    var contentStart = heading.Index + heading.Length;
                    var rest = scope.Substring(contentStart);
                    var nextHeading = Regex.Match(rest, @"<h[1-6][^>]*>",
                        RegexOptions.IgnoreCase);
                    var sectionLength = nextHeading.Success
                        ? nextHeading.Index : Math.Min(rest.Length, 30000);
                    var section = rest.Substring(0, sectionLength);
                    foreach (Match item in Regex.Matches(section,
                        @"<(?:li|p)[^>]*>(.*?)</(?:li|p)>",
                        RegexOptions.IgnoreCase | RegexOptions.Singleline))
                    {
                        var plain = CleanText(item.Groups[1].Value);
                        TryAddLine(plain, result);
                        if (result.Count >= MaximumHighlights) break;
                    }
                    break;
                }
                heading = heading.NextMatch();
            }
            if (result.Count == 0)
            {
                foreach (Match item in Regex.Matches(scope,
                    @"<li[^>]*>(.*?)</li>",
                    RegexOptions.IgnoreCase | RegexOptions.Singleline))
                {
                    TryAddLine(CleanText(item.Groups[1].Value), result);
                    if (result.Count >= MaximumHighlights) break;
                }
            }
            return result;
        }

        private static void TryAddLine(string rawLine, List<ReleaseHighlight> result)
        {
            if (result.Count >= MaximumHighlights || string.IsNullOrWhiteSpace(rawLine)) return;
            var line = rawLine.Trim();
            line = Regex.Replace(line, @"^\s*[-*•]\s+", string.Empty);
            line = line.Replace("**", string.Empty).Replace("__", string.Empty)
                .Replace("`", string.Empty).Trim();
            var match = Regex.Match(line, BulletPattern,
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (!match.Success) return;
            var kind = match.Groups[1].Value.ToUpperInvariant();
            var text = CleanText(match.Groups[2].Value);
            if (text.Length == 0) return;
            result.Add(new ReleaseHighlight
            {
                Kind = kind,
                Label = kind + "!",
                Text = text
            });
        }

        private static string CleanText(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            var text = Regex.Replace(value, @"<br\s*/?>", " ", RegexOptions.IgnoreCase);
            text = Regex.Replace(text, @"</(?:p|li|div|h[1-6])>", " ", RegexOptions.IgnoreCase);
            text = Regex.Replace(text, @"<[^>]+>", string.Empty);
            text = WebUtility.HtmlDecode(text);
            text = Regex.Replace(text, @"\[([^\]]+)\]\([^)]+\)", "$1");
            text = text.Replace("**", string.Empty).Replace("__", string.Empty)
                .Replace("`", string.Empty);
            return Regex.Replace(text, @"\s+", " ").Trim();
        }
    }

    public class UpdateCheckerService
    {
        // ApexSenseBridge Extended: updates come directly from the fork's
        // releases. The upstream ReynArts relay is intentionally not used.
        private const string GitHubApiLatestRelease = "https://api.github.com/repos/flippo2kk/ApexSenseBridge-Extended/releases/latest";
        private const string GitHubReleasesPage = "https://github.com/flippo2kk/ApexSenseBridge-Extended/releases";
        private const string GitHubLatestReleasePage = "https://github.com/flippo2kk/ApexSenseBridge-Extended/releases/latest";
        private const string GitHubExpandedAssetsPage = "https://github.com/flippo2kk/ApexSenseBridge-Extended/releases/expanded_assets/";

        private readonly TraySettings settings;

        private const int UacCancelledErrorCode = 1223;

        private int updateBusy;

        public event Action<UpdateInfo> UpdateAvailable;
        public event Action<string> UpdateStatusChanged;
        public event Action RestartRequested;

        public UpdateCheckerService(TraySettings settings = null)
        {
            this.settings = settings;
        }

        private async Task<HttpResponseMessage> RequestLatestAsync(HttpClient client)
        {
            // Only the fork's GitHub releases are authoritative for updates.
            return await client.GetAsync(GitHubApiLatestRelease);
        }

        public string GetCurrentVersion()
        {
            try
            {
                Version ver = Assembly.GetExecutingAssembly().GetName().Version;
                if (ver != null)
                {
                    return string.Format("{0}.{1}.{2}", ver.Major, ver.Minor, ver.Build);
                }
            }
            catch
            {
            }
            return "1.2.5";
        }

        public async Task<UpdateInfo> CheckForUpdatesAsync(bool silent)
        {
            UpdateInfo info = new UpdateInfo();
            info.CurrentVersion = GetCurrentVersion();
            info.HasUpdate = false;
            info.ReleaseUrl = GitHubReleasesPage;

            bool checkSucceeded = false;
            try
            {
                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(10);
                    client.DefaultRequestHeaders.Add("User-Agent", "ApexSenseBridgeExtendedTray/1.0");

                    // The unauthenticated GitHub API allows only 60 requests per
                    // hour per network (shared by every user behind the same IP).
                    // When it fails or is rate-limited, read GitHub's public
                    // release pages instead; they have no such quota.
                    checkSucceeded = await TryFetchLatestFromApiAsync(client, info);
                    if (!checkSucceeded)
                    {
                        checkSucceeded = await TryFetchLatestFromGitHubWebAsync(client, info);
                    }
                }
            }
            catch (Exception ex)
            {
                if (!silent)
                {
                    UpdateDialog.ShowWarning(LocalizationManager.Get("Loc_UpdateDialogTitle"),
                        LocalizationManager.Get("Loc_UpdateError") + ex.Message);
                }
                return info;
            }

            if (!checkSucceeded)
            {
                if (!silent)
                {
                    UpdateDialog.ShowWarning(LocalizationManager.Get("Loc_UpdateDialogTitle"),
                        LocalizationManager.Get("Loc_UpdateCheckUnavailable"));
                }
                return info;
            }

            info.HasUpdate = IsNewerVersion(info.LatestVersion, info.CurrentVersion);
            if (info.HasUpdate)
            {
                Action<UpdateInfo> handler = UpdateAvailable;
                if (handler != null)
                {
                    handler(info);
                }

                if (!silent)
                {
                    await PromptForUpdateAsync(info);
                }
            }
            else if (!silent)
            {
                UpdateDialog.ShowSuccess(LocalizationManager.Get("Loc_UpdateDialogTitle"),
                    LocalizationManager.Format("Loc_UpdateUpToDate", info.CurrentVersion));
            }

            return info;
        }

        /// <summary>
        /// Shows the themed update prompt for an already fetched update and
        /// starts the update flow when the user accepts. Shared by the manual
        /// check and the startup check (the latter checks silently first).
        /// </summary>
        public async Task<bool> PromptForUpdateAsync(UpdateInfo info)
        {
            if (info == null || !info.HasUpdate) return false;
            string msg = LocalizationManager.Format("Loc_UpdatePrompt", info.CurrentVersion, info.LatestVersion);
            if (!UpdateDialog.ShowUpdatePrompt(
                LocalizationManager.Get("Loc_UpdateDialogAvailableTitle"), msg,
                info.ReleaseHighlights))
            {
                return false;
            }
            await DownloadOrOpenReleaseAsync(info);
            return true;
        }

        private async Task<bool> TryFetchLatestFromApiAsync(HttpClient client, UpdateInfo info)
        {
            try
            {
                using (HttpResponseMessage response = await RequestLatestAsync(client))
                {
                    if (!response.IsSuccessStatusCode) return false;
                    string json = await response.Content.ReadAsStringAsync();
                    return ApplyLatestReleaseJson(json, info);
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool ApplyLatestReleaseJson(string json, UpdateInfo info)
        {
            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                serializer.MaxJsonLength = int.MaxValue;
                Dictionary<string, object> dict = serializer.Deserialize<Dictionary<string, object>>(json);
                if (dict == null) return false;

                string tagName = dict.ContainsKey("tag_name") && dict["tag_name"] != null
                    ? dict["tag_name"].ToString().TrimStart('v', 'V')
                    : string.Empty;
                if (string.IsNullOrWhiteSpace(tagName)) return false;
                info.LatestVersion = tagName;

                if (dict.ContainsKey("html_url") && dict["html_url"] != null)
                {
                    info.ReleaseUrl = dict["html_url"].ToString();
                }

                if (dict.ContainsKey("body") && dict["body"] != null)
                {
                    info.ReleaseNotes = dict["body"].ToString();
                    info.ReleaseHighlights =
                        ReleaseHighlightsParser.ParseMarkdown(info.ReleaseNotes);
                }

                if (dict.ContainsKey("assets") && dict["assets"] is ArrayList)
                {
                    ArrayList assets = dict["assets"] as ArrayList;
                    if (assets != null)
                    {
                        foreach (object rawAsset in assets)
                        {
                            Dictionary<string, object> asset = rawAsset as Dictionary<string, object>;
                            if (asset != null && asset.ContainsKey("name") && asset["name"] != null)
                            {
                                string name = asset["name"].ToString();
                                string downloadUrl = asset.ContainsKey("browser_download_url") &&
                                    asset["browser_download_url"] != null
                                    ? asset["browser_download_url"].ToString()
                                    : string.Empty;
                                if (string.IsNullOrEmpty(info.InstallerUrl) &&
                                    ReleaseSecurity.IsExpectedSetupAsset(name, downloadUrl))
                                {
                                    info.InstallerUrl = downloadUrl;
                                }
                                else if (string.IsNullOrEmpty(info.UpdatePackageUrl) &&
                                    UpdatePackage.IsExpectedUpdateAsset(name, downloadUrl))
                                {
                                    info.UpdatePackageUrl = downloadUrl;
                                }
                                if (string.IsNullOrEmpty(info.PortableZipUrl) &&
                                    IsExpectedReleaseAsset(name, downloadUrl, "ApexSenseBridge-Portable.zip"))
                                {
                                    info.PortableZipUrl = downloadUrl;
                                }
                                if (string.IsNullOrEmpty(info.ChecksumUrl) &&
                                    IsExpectedReleaseAsset(name, downloadUrl, "SHA256SUMS.txt"))
                                {
                                    info.ChecksumUrl = downloadUrl;
                                }
                            }
                        }
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        private async Task<bool> TryFetchLatestFromGitHubWebAsync(HttpClient client, UpdateInfo info)
        {
            try
            {
                using (HttpResponseMessage response = await client.GetAsync(GitHubLatestReleasePage))
                {
                    if (!response.IsSuccessStatusCode || response.RequestMessage == null) return false;
                    string html = await response.Content.ReadAsStringAsync();
                    Uri finalUri = response.RequestMessage.RequestUri;
                    string tagName = ExtractTagFromReleaseUri(finalUri);
                    if (string.IsNullOrWhiteSpace(tagName)) return false;
                    info.LatestVersion = tagName;
                    info.ReleaseUrl = finalUri.GetLeftPart(UriPartial.Path).TrimEnd('/');
                    info.ReleaseHighlights =
                        ReleaseHighlightsParser.ParseReleasePageHtml(html);
                }
                await ApplyAssetsFromReleasePageAsync(client, info);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string ExtractTagFromReleaseUri(Uri uri)
        {
            if (uri == null) return null;
            string path = uri.AbsolutePath ?? string.Empty;
            const string marker = "/releases/tag/";
            int start = path.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (start < 0) return null;
            string tag = Uri.UnescapeDataString(path.Substring(start + marker.Length).Trim('/'));
            if (tag.Length == 0 || tag.IndexOf('/') >= 0) return null;
            tag = tag.TrimStart('v', 'V');
            return tag.Length > 0 && char.IsDigit(tag[0]) ? tag : null;
        }

        private static bool IsExpectedReleaseAsset(string name, string downloadUrl, string expectedName)
        {
            if (!string.Equals(name, expectedName, StringComparison.OrdinalIgnoreCase)) return false;
            Uri uri;
            return Uri.TryCreate(downloadUrl, UriKind.Absolute, out uri) &&
                   string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase) &&
                   uri.AbsolutePath.StartsWith("/flippo2kk/ApexSenseBridge-Extended/releases/download/",
                       StringComparison.OrdinalIgnoreCase);
        }

        private async Task ApplyAssetsFromReleasePageAsync(HttpClient client, UpdateInfo info)
        {
            if (string.IsNullOrWhiteSpace(info.LatestVersion)) return;
            try
            {
                string pageUrl = GitHubExpandedAssetsPage + Uri.EscapeDataString(info.LatestVersion);
                using (HttpResponseMessage response = await client.GetAsync(pageUrl))
                {
                    if (!response.IsSuccessStatusCode) return;
                    string html = await response.Content.ReadAsStringAsync();
                    foreach (Match match in Regex.Matches(html,
                        "href\\s*=\\s*[\"']([^\"']*/releases/download/[^\"']+)[\"']",
                        RegexOptions.IgnoreCase))
                    {
                        string href = WebUtility.HtmlDecode(match.Groups[1].Value);
                        if (href.StartsWith("/")) href = "https://github.com" + href;
                        Uri assetUri;
                        if (!Uri.TryCreate(href, UriKind.Absolute, out assetUri)) continue;
                        string downloadUrl = assetUri.GetLeftPart(UriPartial.Path);
                        string name = Uri.UnescapeDataString(
                            assetUri.Segments[assetUri.Segments.Length - 1].Trim('/'));
                        if (string.IsNullOrEmpty(info.InstallerUrl) &&
                            ReleaseSecurity.IsExpectedSetupAsset(name, downloadUrl))
                        {
                            info.InstallerUrl = downloadUrl;
                        }
                        else if (string.IsNullOrEmpty(info.UpdatePackageUrl) &&
                                 UpdatePackage.IsExpectedUpdateAsset(name, downloadUrl))
                        {
                            info.UpdatePackageUrl = downloadUrl;
                        }
                        if (string.IsNullOrEmpty(info.PortableZipUrl) &&
                            IsExpectedReleaseAsset(name, downloadUrl, "ApexSenseBridge-Portable.zip"))
                        {
                            info.PortableZipUrl = downloadUrl;
                        }
                        if (string.IsNullOrEmpty(info.ChecksumUrl) &&
                            IsExpectedReleaseAsset(name, downloadUrl, "SHA256SUMS.txt"))
                        {
                            info.ChecksumUrl = downloadUrl;
                        }
                    }
                }
            }
            catch
            {
            }
        }

        public void DownloadOrOpenRelease(UpdateInfo info)
        {
            Task ignored = DownloadOrOpenReleaseAsync(info);
        }

        public async Task DownloadOrOpenReleaseAsync(UpdateInfo info)
        {
            if (Interlocked.CompareExchange(ref updateBusy, 1, 0) != 0)
            {
                return;
            }

            try
            {
                if (await TryApplyUpdatePackageAsync(info))
                {
                    return;
                }
                if (await TryRunSetupAsync(info))
                {
                    return;
                }
                if (await TryApplyPortableUpdateAsync(info))
                {
                    return;
                }
                OpenReleasePage(info);
            }
            finally
            {
                Interlocked.Exchange(ref updateBusy, 0);
            }
        }

        private void RaiseStatus(string text)
        {
            Action<string> handler = UpdateStatusChanged;
            if (handler != null)
            {
                handler(text);
            }
        }

        private async Task<bool> TryApplyUpdatePackageAsync(UpdateInfo info)
        {
            if (info == null)
            {
                return false;
            }

            string installDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            if (string.IsNullOrEmpty(installDirectory))
            {
                return false;
            }
            string updaterPath = Path.Combine(installDirectory, UpdateLaunchPolicy.UpdaterFileName);
            string enginePath = Path.Combine(installDirectory, "ApexSenseBridge.exe");
            string failedVersion = settings != null ? settings.UpdatePackageFailedVersion : null;
            if (!UpdateLaunchPolicy.ShouldTryPackage(
                info.UpdatePackageUrl, info.LatestVersion, failedVersion,
                File.Exists(updaterPath), File.Exists(enginePath)))
            {
                return false;
            }

            if (ControllerTestService.IsBridgeSessionActive())
            {
                UpdateDialog.ShowInfo(LocalizationManager.Get("Loc_UpdateDialogTitle"),
                    LocalizationManager.Get("Loc_UpdateSessionActive"));
                return true;
            }

            DeleteStaleUpdateFiles();
            string packagePath = Path.Combine(
                Path.GetTempPath(),
                "ApexSenseBridge-Update-" + Guid.NewGuid().ToString("N") + ".zip");
            bool launched = false;
            try
            {
                RaiseStatus(LocalizationManager.Format("Loc_UpdateDownloadingPackage", info.LatestVersion));
                if (!await DownloadPackageAsync(info.UpdatePackageUrl, packagePath))
                {
                    return false;
                }

                UpdatePackageManifest manifest;
                string error;
                if (!UpdatePackage.ReadManifest(packagePath, out manifest, out error) || manifest == null)
                {
                    return false;
                }
                string manifestVersion = UpdateLaunchPolicy.NormalizeVersion(manifest.Version);
                if (manifestVersion == null ||
                    manifestVersion != UpdateLaunchPolicy.NormalizeVersion(info.LatestVersion) ||
                    !IsNewerVersion(manifestVersion, info.CurrentVersion))
                {
                    return false;
                }
                string driversReason;
                if (!UpdatePackage.DriversMatchInstalled(manifest, out driversReason))
                {
                    return false;
                }

                string arguments = UpdateLaunchPolicy.BuildUpdaterArguments(
                    packagePath, installDirectory, info.LatestVersion, Process.GetCurrentProcess().Id);
                if (arguments == null)
                {
                    return false;
                }

                ProcessStartInfo psi = new ProcessStartInfo(updaterPath, arguments);
                psi.WorkingDirectory = installDirectory;
                psi.UseShellExecute = true;
                psi.Verb = "runas";

                if (settings != null)
                {
                    settings.BeginUpdateAttempt(info.LatestVersion);
                    settings.Save();
                }
                try
                {
                    Process.Start(psi);
                    launched = true;
                }
                catch (Win32Exception ex)
                {
                    if (settings != null)
                    {
                        settings.AbandonUpdateAttempt();
                        settings.Save();
                    }
                    if (ex.NativeErrorCode == UacCancelledErrorCode)
                    {
                        UpdateDialog.ShowInfo(LocalizationManager.Get("Loc_UpdateDialogTitle"),
                            LocalizationManager.Get("Loc_UpdateCancelled"));
                        return true;
                    }
                    return false;
                }
                catch (Exception)
                {
                    if (settings != null)
                    {
                        settings.AbandonUpdateAttempt();
                        settings.Save();
                    }
                    return false;
                }
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                if (!launched)
                {
                    try { File.Delete(packagePath); } catch { }
                }
            }

            info.RestartRequested = true;
            RaiseStatus(LocalizationManager.Format("Loc_UpdateRestarting", info.LatestVersion));
            Action restart = RestartRequested;
            if (restart != null)
            {
                restart();
            }
            return true;
        }

        private static async Task<bool> DownloadPackageAsync(string url, string destination)
        {
            using (HttpClient client = new HttpClient())
            using (CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5)))
            {
                client.Timeout = Timeout.InfiniteTimeSpan;
            client.DefaultRequestHeaders.Add("User-Agent", "ApexSenseBridgeExtendedTray/1.0");
                using (HttpResponseMessage response = await client.GetAsync(
                    url, HttpCompletionOption.ResponseHeadersRead, timeout.Token))
                {
                    if (!response.IsSuccessStatusCode)
                    {
                        return false;
                    }
                    long? length = response.Content.Headers.ContentLength;
                    if (length.HasValue && length.Value > UpdateLaunchPolicy.MaxPackageBytes)
                    {
                        return false;
                    }

                    using (Stream source = await response.Content.ReadAsStreamAsync())
                    using (FileStream target = new FileStream(
                        destination, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        byte[] buffer = new byte[81920];
                        long total = 0;
                        int read;
                        while ((read = await source.ReadAsync(buffer, 0, buffer.Length, timeout.Token)) > 0)
                        {
                            total += read;
                            if (total > UpdateLaunchPolicy.MaxPackageBytes)
                            {
                                return false;
                            }
                            await target.WriteAsync(buffer, 0, read, timeout.Token);
                        }
                        return total > 0;
                    }
                }
            }
        }

        private static void DeleteStaleUpdateFiles()
        {
            try
            {
                foreach (string file in Directory.GetFiles(Path.GetTempPath(), "ApexSenseBridge-Update-*.zip"))
                {
                    try
                    {
                        if (File.GetLastWriteTimeUtc(file) < DateTime.UtcNow.AddDays(-1))
                        {
                            File.Delete(file);
                        }
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// Fully automatic portable update: downloads the release's
        /// ApexSenseBridge-Portable.zip in a helper copy of the Tray, verifies
        /// its SHA-256 against the release's SHA256SUMS.txt, replaces the files
        /// with progress and relaunches the Tray. Signed Update.zip / setup
        /// assets still take priority above (Authenticode verification).
        /// </summary>
        private async Task<bool> TryApplyPortableUpdateAsync(UpdateInfo info)
        {
            if (info == null || string.IsNullOrWhiteSpace(info.PortableZipUrl) ||
                string.IsNullOrWhiteSpace(info.ChecksumUrl) ||
                string.IsNullOrWhiteSpace(info.LatestVersion) ||
                !PortableUpdateService.IsExpectedAssetUrl(info.PortableZipUrl, PortableUpdateService.PortableAssetName) ||
                !PortableUpdateService.IsExpectedAssetUrl(info.ChecksumUrl, PortableUpdateService.ChecksumAssetName))
            {
                return false;
            }
            string installDirectory = PortableUpdateService.GetInstallDirectory();
            if (string.IsNullOrWhiteSpace(installDirectory) || !Directory.Exists(installDirectory))
            {
                return false;
            }
            if (ControllerTestService.IsBridgeSessionActive())
            {
                UpdateDialog.ShowInfo(LocalizationManager.Get("Loc_UpdateDialogTitle"),
                    LocalizationManager.Get("Loc_UpdateSessionActive"));
                return true;
            }

            string error;
            bool started = PortableUpdateService.TryStartAutomaticUpdate(
                info, installDirectory, Process.GetCurrentProcess().Id, out error);
            if (!started)
            {
                try { AppLog.WriteLine("portable_update.log", "Could not start portable update helper: " + error); } catch { }
                return false;
            }

            info.RestartRequested = true;
            RaiseStatus(LocalizationManager.Format("Loc_UpdateRestarting", info.LatestVersion));
            Action restart = RestartRequested;
            if (restart != null) restart();
            return true;
        }

        private async Task<bool> TryRunSetupAsync(UpdateInfo info)
        {
            if (info != null && !string.IsNullOrEmpty(info.InstallerUrl))
            {
                try
                {
                    string tempPath = Path.Combine(
                        Path.GetTempPath(),
                        "ApexSenseBridge-Setup-" + Guid.NewGuid().ToString("N") + ".exe");
                    RaiseStatus(LocalizationManager.Format("Loc_UpdateDownloadingSetup", info.LatestVersion));
                    using (WebClient wc = new WebClient())
                    {
                        await wc.DownloadFileTaskAsync(info.InstallerUrl, tempPath);
                    }

                    string verificationError;
                    if (ReleaseSecurity.VerifyInstaller(
                        tempPath,
                        info.LatestVersion,
                        Assembly.GetExecutingAssembly().Location,
                        out verificationError))
                    {
                        ProcessStartInfo psi = new ProcessStartInfo(tempPath);
                        psi.UseShellExecute = true;
                        Process.Start(psi);
                        return true;
                    }
                    try { File.Delete(tempPath); } catch { }
                    UpdateDialog.ShowError(LocalizationManager.Get("Loc_UpdateDialogTitle"),
                        "The downloaded installer was not launched because its identity could not be verified.\n\n" +
                        verificationError);
                }
                catch (Exception ex)
                {
                    UpdateDialog.ShowWarning(LocalizationManager.Get("Loc_UpdateDialogTitle"),
                        LocalizationManager.Get("Loc_UpdateError") + ex.Message);
                }
            }
            return false;
        }

        private static void OpenReleasePage(UpdateInfo info)
        {
            string targetUrl = (info != null && !string.IsNullOrEmpty(info.ReleaseUrl)) ? info.ReleaseUrl : GitHubReleasesPage;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(targetUrl);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch
            {
            }
        }

        private bool IsNewerVersion(string latestStr, string currentStr)
        {
            try
            {
                Version latest;
                Version current;

                if (Version.TryParse(latestStr, out latest) && Version.TryParse(currentStr, out current))
                {
                    return latest > current;
                }

                string[] lParts = latestStr.Split('.');
                string[] cParts = currentStr.Split('.');
                int maxLen = Math.Max(lParts.Length, cParts.Length);

                for (int i = 0; i < maxLen; i++)
                {
                    int lNum = 0;
                    int cNum = 0;
                    if (i < lParts.Length) int.TryParse(lParts[i], out lNum);
                    if (i < cParts.Length) int.TryParse(cParts[i], out cNum);

                    if (lNum > cNum) return true;
                    if (lNum < cNum) return false;
                }
            }
            catch
            {
            }
            return false;
        }
    }
}
