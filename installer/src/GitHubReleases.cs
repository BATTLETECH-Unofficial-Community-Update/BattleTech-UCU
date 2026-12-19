// GitHub Releases for the Release Manager: the REST API, and the two-repository upload and publish (README.md, 3. GitHub
// Releases). The main repository's release carries only the installer; the data repository's release of the same tag
// carries package.vault, the data parts and a copy of the installer.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace ReleaseGate
{
    /// <summary>
    /// The Windows installer's Authenticode signature (off if Publisher is ever empty). The upload checks it beside the attestation,
    /// because CI attests its unsigned build too (ci/installer.yml).
    /// </summary>
    static class Signing
    {
        /// <summary>SHA-256 of the certificate's publisher name (its CN), as in the public repository's WINDOWS_SIGNING_PUBLISHER.</summary>
        public const string Publisher = "054b5c1115fa7c10b77f54521c4c9f4b0e80004cb0e8c53658514240ebccafd8";

        /// <summary>Why this file isn't a valid, timestamped installer of that publisher; null when it is, or when publisher is empty.</summary>
        public static string Problem(string file, string publisher)
        {
            if (publisher.Length == 0) return null;
            // Windows PowerShell does the trust check. The path goes through the environment, so no character in it is code.
            var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                "-NoProfile -NonInteractive -Command \"$ErrorActionPreference='Stop'; [Console]::OutputEncoding=[Text.Encoding]::UTF8; " +
                "$s=Get-AuthenticodeSignature -LiteralPath $env:UCU_SIGNED_FILE; $s.Status; [bool]$s.TimeStamperCertificate; " +
                "if ($s.SignerCertificate) { $s.SignerCertificate.GetNameInfo('SimpleName',$false) }\"")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 };
            start.EnvironmentVariables["UCU_SIGNED_FILE"] = Path.GetFullPath(file);
            start.EnvironmentVariables.Remove("PSModulePath");   // PowerShell 7's, inherited, hides Windows PowerShell's own modules
            string[] said;
            using (var p = Process.Start(start))
            {
                said = p.StandardOutput.ReadToEnd().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                p.WaitForExit();
                if (p.ExitCode != 0 || said.Length < 2) return "its signature couldn't be checked";
            }
            if (said[0] != "Valid") return "its signature is " + said[0];
            if (said.Length < 3 || !string.Equals(Sha256(said[2]), publisher, StringComparison.OrdinalIgnoreCase)) return "it is signed by \"" + (said.Length < 3 ? "" : said[2]) + "\", not by this project's publisher";
            return said[1] == "True" ? null : "its signature has no timestamp, so it would expire with the certificate";
        }

        static string Sha256(string s)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-", "");
        }
    }

    /// <summary>GitHub's REST API with a fine-grained token read from a file on every call. The token is never logged.</summary>
    sealed class GitHub
    {
        readonly string _repo, _tokenFile;
        static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        /// <summary>GitHub's API; tests point it at a local stand-in.</summary>
        internal static string ApiBase = "https://api.github.com/repos/";

        public GitHub(string repo, string tokenFile) { _repo = repo.Trim().Trim('/'); _tokenFile = tokenFile; }

        HttpWebRequest Request(string method, string url)
        {
            var r = (HttpWebRequest)WebRequest.Create(url);
            r.Method = method;
            r.UserAgent = "BattleTechUCU-ReleaseManager";
            r.Accept = "application/vnd.github+json";
            r.Headers["X-GitHub-Api-Version"] = "2022-11-28";
            r.Headers["Authorization"] = "Bearer " + File.ReadAllText(_tokenFile).Trim();
            return r;
        }

        object Call(string method, string path, object body)
        {
            HttpWebRequest r = Request(method, path.StartsWith("https://") ? path : ApiBase + _repo + path);
            if (body != null)
            {
                byte[] b = Encoding.UTF8.GetBytes(Json.Serialize(body));
                r.ContentType = "application/json";
                r.ContentLength = b.Length;
                using (Stream s = r.GetRequestStream()) s.Write(b, 0, b.Length);
            }
            return Read(r);
        }

        static object Read(HttpWebRequest r)
        {
            try
            {
                using (var resp = (HttpWebResponse)r.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    string text = sr.ReadToEnd();
                    return text.Length == 0 ? null : Json.DeserializeObject(text);
                }
            }
            catch (WebException e)
            {
                var resp = e.Response as HttpWebResponse;
                if (resp == null) throw;
                string text;
                using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) text = sr.ReadToEnd();
                string message = text;
                try
                {
                    var d = Json.DeserializeObject(text) as Dictionary<string, object>;
                    if (d != null && d.ContainsKey("message")) message = d["message"] + (d.ContainsKey("errors") ? " " + Json.Serialize(d["errors"]) : "");
                }
                catch (ArgumentException) { }
                throw new IOException(string.Format("GitHub {0} {1}: {2}", (int)resp.StatusCode, resp.StatusDescription, message));
            }
        }

        public Dictionary<string, object> Repo() { return (Dictionary<string, object>)Call("GET", "", null); }

        /// <summary>Every release, drafts included, newest first as GitHub lists them.</summary>
        public List<Dictionary<string, object>> Releases()
        {
            var all = new List<Dictionary<string, object>>();
            for (int page = 1; page < 50; page++)
            {
                var list = Call("GET", "/releases?per_page=100&page=" + page, null) as object[];
                if (list == null || list.Length == 0) break;
                all.AddRange(list.OfType<Dictionary<string, object>>());
            }
            return all;
        }

        /// <summary>Drafts included, which the tags endpoint doesn't return.</summary>
        public Dictionary<string, object> FindRelease(string tag)
        {
            for (int page = 1; page < 50; page++)
            {
                var list = Call("GET", "/releases?per_page=100&page=" + page, null) as object[];
                if (list == null || list.Length == 0) return null;
                foreach (Dictionary<string, object> r in list)
                    if (string.Equals(r["tag_name"] as string, tag, StringComparison.Ordinal)) return r;
            }
            return null;
        }

        public Dictionary<string, object> CreateRelease(string tag, string name, string body, bool draft, bool prerelease, bool preventLatest = false)
        {
            var fields = new Dictionary<string, object>
            {
                { "tag_name", tag }, { "name", name }, { "body", body }, { "draft", draft }, { "prerelease", prerelease },
            };
            if (preventLatest || prerelease) fields["make_latest"] = "false";
            return (Dictionary<string, object>)Call("POST", "/releases", fields);
        }

        public void DeleteAsset(object id) { Call("DELETE", "/releases/assets/" + id, null); }

        public void DeleteRelease(object id) { Call("DELETE", "/releases/" + id, null); }

        /// <summary>
        /// True when this repository holds a build attestation for a file with this SHA-256 (hex): its CI built those exact
        /// bytes (ci/installer.yml). Anyone can check the same with gh attestation verify.
        /// </summary>
        public bool HasAttestation(string sha256)
        {
            try
            {
                var d = Call("GET", "/attestations/sha256:" + sha256.ToLowerInvariant(), null) as Dictionary<string, object>;
                object list;
                return d != null && d.TryGetValue("attestations", out list) && list is object[] && ((object[])list).Length > 0;
            }
            catch (IOException e) when (e.Message.StartsWith("GitHub 404")) { return false; }
        }

        /// <summary>Adds a paragraph to a release's notes, keeping what is there.</summary>
        public Dictionary<string, object> AppendToBody(Dictionary<string, object> release, string paragraph)
        {
            string body = ((release["body"] as string) ?? "").TrimEnd();
            return SetBody(release, (body.Length == 0 ? "" : body + "\n\n") + paragraph);
        }

        /// <summary>Replaces a release's notes. The release's tag goes with them: a body-only PATCH of a draft whose tag
        /// doesn't exist yet makes GitHub reset its tag to "untagged-…" (the 2.3.11-4B Mac upload onto the Windows draft).</summary>
        public Dictionary<string, object> SetBody(Dictionary<string, object> release, string body)
        {
            var change = new Dictionary<string, object> { { "body", body } };
            string tag = release.ContainsKey("tag_name") ? release["tag_name"] as string : null;
            if (tag != null) change["tag_name"] = tag;
            return (Dictionary<string, object>)Call("PATCH", "/releases/" + release["id"], change);
        }

        /// <summary>A repository with no commit yet, where GitHub can't make the tag a release needs.</summary>
        public bool IsEmpty()
        {
            try { Call("GET", "/commits?per_page=1", null); return false; }
            catch (IOException e) when (e.Message.StartsWith("GitHub 409")) { return true; }
        }

        /// <summary>Gives an empty repository its first commit: a README.</summary>
        public void AddReadme(string text)
        {
            Call("PUT", "/contents/README.md", new Dictionary<string, object>
            {
                { "message", "Add README" }, { "content", Convert.ToBase64String(Encoding.UTF8.GetBytes(text)) },
            });
        }

        public Dictionary<string, object> Publish(Dictionary<string, object> release, bool preventLatest = false)
        {
            var change = new Dictionary<string, object> { { "draft", false } };
            if (preventLatest || true.Equals(release.ContainsKey("prerelease") ? release["prerelease"] : null)) change["make_latest"] = "false";
            return (Dictionary<string, object>)Call("PATCH", "/releases/" + release["id"], change);
        }

        public void Upload(Dictionary<string, object> release, string file, Action<long> sent, CancellationToken stop)
        {
            string url = Regex.Replace((string)release["upload_url"], "\\{.*\\}$", "") + "?name=" + Uri.EscapeDataString(Path.GetFileName(file));
            HttpWebRequest r = Request("POST", url);
            r.ContentType = "application/octet-stream";
            r.ContentLength = new FileInfo(file).Length;
            r.AllowWriteStreamBuffering = false;
            r.SendChunked = false;
            r.Timeout = Timeout.Infinite;
            r.ReadWriteTimeout = 10 * 60 * 1000;
            using (stop.Register(r.Abort))
            {
                try
                {
                    using (var i = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.SequentialScan))
                    using (Stream o = r.GetRequestStream())
                    {
                        var buf = new byte[1 << 20];
                        int n;
                        while ((n = i.Read(buf, 0, buf.Length)) > 0)
                        {
                            stop.ThrowIfCancellationRequested();
                            o.Write(buf, 0, n);
                            sent(n);
                        }
                    }
                    Read(r);
                }
                catch (WebException) when (stop.IsCancellationRequested) { throw new OperationCanceledException(); }
            }
        }

        public static IEnumerable<Dictionary<string, object>> Assets(Dictionary<string, object> release)
        {
            object a;
            return release.TryGetValue("assets", out a) && a is object[] ? ((object[])a).Cast<Dictionary<string, object>>() : Enumerable.Empty<Dictionary<string, object>>();
        }
    }

    static class GitHubReleases
    {
        // Players should never need the data repository, so its README only sends them to the main one.
        internal const string DataReadme = "# BattleTech UCU data\n\nThere's nothing to download here. Get BattleTech: Unofficial Community Update (UCU) " +
            "from {0}\n\nThe installer fetches the files in this repository by itself.\n";

        /// <summary>
        /// Finds or creates the release with this tag, then uploads the files in order, skipping any already there at the same
        /// size. Runs in a job; sent counts bytes for the progress bar.
        /// </summary>
        internal static Dictionary<string, object> UploadRelease(GitHub gh, string repoName, string tag, string name, string body, bool draft, bool pre,
            List<string> files, long[] sent, Action<string> current, CancellationToken token, ref int uploaded, ref int skipped, string mainName, Action<string> log, bool preventLatest = false)
        {
            if (gh.IsEmpty())
            {
                gh.AddReadme(string.Format(DataReadme, "https://github.com/" + mainName));
                log("Added a README to " + repoName + ", which had no commit for the release's tag.");
            }
            var rel = gh.FindRelease(tag);
            if (rel == null)
            {
                rel = gh.CreateRelease(tag, name, body, draft, pre, preventLatest || pre);
                log("Created release " + tag + " in " + repoName + (draft ? " (draft)" : "") + (pre ? " (pre-release)" : ""));
            }
            else log("Adding to the existing release " + tag + " in " + repoName + (true.Equals(rel["draft"]) ? " (draft)" : " (published)"));
            var have = GitHub.Assets(rel).ToDictionary(a => (string)a["name"], StringComparer.OrdinalIgnoreCase);
            foreach (string f in files)
            {
                token.ThrowIfCancellationRequested();
                string fn = Path.GetFileName(f);
                long len = new FileInfo(f).Length;
                Dictionary<string, object> a;
                if (have.TryGetValue(fn, out a))
                {
                    if (Convert.ToInt64(a["size"]) == len && (a["state"] as string) == "uploaded" && SameDigest(a, f, len))
                    {
                        Interlocked.Add(ref sent[0], len);
                        skipped++;
                        continue;
                    }
                    // A different or broken earlier upload of this file.
                    gh.DeleteAsset(a["id"]);
                    log("Replacing " + fn + " in " + repoName);
                }
                current(fn);
                gh.Upload(rel, f, n => Interlocked.Add(ref sent[0], n), token);
                uploaded++;
                log(string.Format("  uploaded {0} to {1}  {2}", fn, repoName, Checks.Gib(len)));
            }
            return rel;
        }

        /// <summary>
        /// A rebuilt installer or a repacked vault can keep its size, so size alone would skip it. Files under 256 MiB are
        /// checked against GitHub's sha256 digest when the asset has one; data parts (~2 GiB each) stay on size alone.
        /// </summary>
        static bool SameDigest(Dictionary<string, object> asset, string file, long len)
        {
            object d;
            string digest = asset.TryGetValue("digest", out d) ? d as string : null;
            if (len >= 256L << 20 || digest == null || !digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) return true;
            using (var sha = Gate.NewSha())
            using (var s = File.OpenRead(file))
                return string.Equals(digest.Substring(7), BitConverter.ToString(sha.ComputeHash(s)).Replace("-", ""), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Housekeeping (the maintainer, 2026-11-15: "auto-prune every 10 releases"; lowered to 6 on 2026-11-26): the data repository keeps the data parts of its newest
        /// KeepDataReleases published releases. Each release is about 8.75 GiB and GitHub has no total cap, so this is tidiness,
        /// not a limit. Nothing here depends on older parts: the installer reads only the newest published release.
        /// </summary>
        internal const int KeepDataReleases = 6;
        internal const int KeepPrereleases = 2;
        const string PrunedNote = "Data parts of this release were removed by housekeeping";

        static bool IsDataPart(string name) { return Regex.IsMatch(name ?? "", @"-data-\d+\.zip$", RegexOptions.IgnoreCase); }

        static bool IsPrerelease(Dictionary<string, object> r)
        {
            object v;
            return r != null && r.TryGetValue("prerelease", out v) && true.Equals(v);
        }

        /// <summary>
        /// A Unity 7 release: package-u7.vault in the data repository, the Unity 7 installer in the main repository. Counting
        /// every pre-release deleted the Mac releases v2.3.6-4B-mac and v2.3.4-4B-mac when 3.0.0-1A was published (2026-11-30).
        /// </summary>
        static bool IsUnity7(Dictionary<string, object> r)
        {
            return GitHub.Assets(r).Any(a =>
                string.Equals(a["name"] as string, Gate.U7VaultName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(a["name"] as string, Gate.U7MacVaultName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(a["name"] as string, Gate.LinuxVaultName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(a["name"] as string, Remote.U7BuildName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(a["name"] as string, PublicManifest.U7FileName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(a["name"] as string, "ucu-macos-arm64-u7", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(a["name"] as string, "ucu-setup-macos-arm64-u7.zip", StringComparison.OrdinalIgnoreCase));
        }

        static DateTimeOffset PublishedAt(Dictionary<string, object> r)
        {
            object v; DateTimeOffset t;
            return r.TryGetValue("published_at", out v) && v is string && DateTimeOffset.TryParse((string)v, out t) ? t : DateTimeOffset.MinValue;
        }

        /// <summary>
        /// Deletes the data parts (never package.vault, the manifest, the installer copy or the release itself) of every regular
        /// (non-prerelease) published release past the newest <paramref name="keep"/>, and says so in that release's notes.
        /// Drafts and pre-releases are never counted or touched here (pre-releases have their own cap in PrunePrereleases).
        /// The last 2.x release always keeps its parts (the maintainer, 2026-12-18: never delete the last 2.x build).
        /// Refuses to run when the newest regular published release has no data parts: something is wrong there and nothing should be deleted.
        /// </summary>
        internal static string PruneData(GitHub data, string dataName, int keep, bool dryRun, Action<string> log)
        {
            if (keep < 3) throw new ArgumentException("Keep at least 3 releases.");
            var pub = data.Releases().Where(r => !true.Equals(r["draft"]) && !IsPrerelease(r)).Select((r, i) => new { r, i })
                .OrderByDescending(x => PublishedAt(x.r)).ThenBy(x => x.i).Select(x => x.r).ToList();
            if (pub.Count <= keep) return string.Format("Nothing to prune: {0} has {1} published releases and keeps {2}.", dataName, pub.Count, keep);
            if (!GitHub.Assets(pub[0]).Any(a => IsDataPart(a["name"] as string)))
                throw new IOException("The newest published release " + pub[0]["tag_name"] + " in " + dataName + " has no data parts; pruned nothing.");
            var last2x = pub.FirstOrDefault(r => ((string)r["tag_name"]).StartsWith("v2.", StringComparison.OrdinalIgnoreCase));
            int releases = 0, files = 0; long bytes = 0;
            foreach (var r in pub.Skip(keep).Where(r => r != last2x))
            {
                var parts = GitHub.Assets(r).Where(a => IsDataPart(a["name"] as string)).ToList();
                if (parts.Count == 0) continue;
                string tag = (string)r["tag_name"];
                long size = parts.Sum(a => Convert.ToInt64(a["size"]));
                log(string.Format("{0} {1}: {2} data parts, {3}", dryRun ? "Would remove" : "Removing", tag, parts.Count, Checks.Gib(size)));
                if (!dryRun)
                {
                    foreach (var a in parts) data.DeleteAsset(a["id"]);
                    data.AppendToBody(r, PrunedNote + " on " + DateTime.UtcNow.ToString("yyyy-MM-dd") + " (the newest " + keep + " releases keep theirs). " +
                        "This version can't be installed online any more; the newest release can.");
                }
                releases++; files += parts.Count; bytes += size;
            }
            return string.Format("{0} {1} data parts ({2}) from {3} older releases in {4}.", dryRun ? "Would remove" : "Removed", files, Checks.Gib(bytes), releases, dataName);
        }

        /// <summary>
        /// Deletes published Unity 7 pre-releases past the newest <paramref name="keep"/> (default 2) in the data repository and,
        /// when given, the main repository. Drafts, regular releases and other pre-releases (the Mac releases are pre-releases
        /// too) are never counted or touched.
        /// </summary>
        internal static string PrunePrereleases(GitHub main, GitHub data, string mainName, string dataName, int keep, bool dryRun, Action<string> log)
        {
            if (keep < 1) throw new ArgumentException("Keep at least 1 pre-release.");
            int removedData = PrunePrereleasesRepo(data, dataName, keep, dryRun, log);
            int removedMain = main != null ? PrunePrereleasesRepo(main, mainName, keep, dryRun, log) : 0;
            if (removedData == 0 && removedMain == 0)
                return string.Format("No pre-releases to delete (keeping newest {0}).", keep);
            return string.Format("{0} {1} pre-release(s) in {2}{3}.",
                dryRun ? "Would delete" : "Deleted", removedData, dataName,
                main != null ? string.Format(" and {0} in {1}", removedMain, mainName) : "");
        }

        static int PrunePrereleasesRepo(GitHub gh, string repoName, int keep, bool dryRun, Action<string> log)
        {
            var pre = gh.Releases().Where(r => !true.Equals(r["draft"]) && IsPrerelease(r) && IsUnity7(r)).Select((r, i) => new { r, i })
                .OrderByDescending(x => PublishedAt(x.r)).ThenBy(x => x.i).Select(x => x.r).ToList();
            if (pre.Count <= keep) return 0;
            int removed = 0;
            foreach (var r in pre.Skip(keep))
            {
                string tag = (string)r["tag_name"];
                log(string.Format("{0} pre-release {1} in {2}", dryRun ? "Would delete" : "Deleting", tag, repoName));
                if (!dryRun) gh.DeleteRelease(r["id"]);
                removed++;
            }
            return removed;
        }

#if PUBLISH_CLI
        internal static string PublishBoth(GitHub main, GitHub data, string mainName, string dataName, string tag, Action<string> log, bool prune = true, Os os = Os.Windows)
#else
        internal static string PublishBoth(GitHub main, GitHub data, string mainName, string dataName, string tag, Action<string> log, bool prune = true)
#endif
        {
            var d = data.FindRelease(tag);
#if PUBLISH_CLI
            // A Mac or Linux release's visible page is the Windows release of the same version (Sam, 2026-11-29): only its data release
            // carries the -mac or -linux tag.
            string mainTag = PublishCli.MainTag(tag, os);
            var m = main.FindRelease(mainTag);
            if (os != Os.Windows && d != null && (m == null || true.Equals(m["draft"])))
                throw new IOException("The Windows release " + mainTag + " in " + mainName + " isn't published. Publish it first: the " + os + " tools are on its page. Nothing was published.");
#else
            var m = main.FindRelease(tag);
#endif
            if (d == null || m == null)
                throw new IOException("There's no release " + tag + " in " + (d == null ? dataName : mainName) + " to publish. Press Upload to GitHub first: it creates " +
                    "both releases and the tag (as drafts while Draft is ticked), then Publish makes them public. Nothing was published.");
#if PUBLISH_CLI
            string[] vaults = PublishCli.VaultNames(os, IsPrerelease(d));
            if (vaults.Length == 0) throw new IOException("The " + os + " data release " + tag + " isn't a pre-release. Nothing was published.");
            if (!GitHub.Assets(d).Any(a => vaults.Contains(a["name"] as string, StringComparer.OrdinalIgnoreCase)))
                throw new IOException("The data release has no " + string.Join(" or ", vaults) + " yet: its upload didn't finish. Upload again; nothing was published.");
#else
            bool hasVault = GitHub.Assets(d).Any(a => string.Equals(a["name"] as string, Gate.VaultName, StringComparison.OrdinalIgnoreCase)
                || (IsPrerelease(d) && string.Equals(a["name"] as string, Gate.U7VaultName, StringComparison.OrdinalIgnoreCase)));
            if (!hasVault)
                throw new IOException("The data release has no " + (IsPrerelease(d) ? Gate.U7VaultName + " or " + Gate.VaultName : Gate.VaultName) + " yet: its upload didn't finish. Upload again; nothing was published.");
#endif
            // Data first: the installer reads the data release, and a player who opens the main release should find it ready.
            if (true.Equals(d["draft"])) { d = data.Publish(d, IsPrerelease(d)); log("Published " + tag + " in " + dataName); }
#if PUBLISH_CLI
            if (true.Equals(m["draft"])) { m = main.Publish(m, os != Os.Windows || IsPrerelease(m)); log("Published " + tag + " in " + mainName); }
#else
            if (true.Equals(m["draft"])) { m = main.Publish(m, IsPrerelease(m)); log("Published " + tag + " in " + mainName); }
#endif
            string housekeeping = "";
            if (prune)
            {
                // The release is already public: a failure here must not turn into a failed publish.
                try { housekeeping += " " + PruneData(data, dataName, KeepDataReleases, false, log); }
                catch (Exception e) { log("Pruning skipped: " + e.Message); housekeeping += " Pruning skipped: " + e.Message; }
                try { housekeeping += " " + PrunePrereleases(main, data, mainName, dataName, KeepPrereleases, false, log); }
                catch (Exception e) { log("Pre-release pruning skipped: " + e.Message); housekeeping += " Pre-release pruning skipped: " + e.Message; }
            }
            return "Release " + tag + " is public. " + m["html_url"] + housekeeping;
        }

        /// <summary>
        /// GitHub's download counts, which its release pages don't show. Per release: downloads of the installer from the main
        /// repository, and reads of package.vault from the data repository (one per online install, update or check, by any
        /// installer). Counts are requests, not people; the unlock server's admin.ps1 steam counts people. Data parts aren't
        /// listed: the installer fetches each in many ranged requests, so their counts mean nothing.
        /// </summary>
        internal static string DownloadCounts(GitHub main, GitHub data, string mainName, string dataName, Action<string> log)
        {
            var vaultReads = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var r in data.Releases())
                vaultReads[(string)r["tag_name"]] = Count(r, Gate.VaultName);
            long installers = 0, reads = 0;
            var tags = new HashSet<string>(StringComparer.Ordinal);
            log(string.Format("Download counts ({0} installer, {1} {2}):", mainName, dataName, Gate.VaultName));
            foreach (var r in main.Releases())
            {
                string tag = (string)r["tag_name"];
                tags.Add(tag);
                long exe = Count(r, Remote.InstallerName), vault;
                vaultReads.TryGetValue(tag, out vault);
                installers += exe;
                reads += vault;
                log(string.Format("  {0,-16} {1,-9} {2,7:N0} installer downloads  {3,7:N0} online installs or checks  {4}", tag,
                    true.Equals(r["draft"]) ? "draft" : true.Equals(r["prerelease"]) ? "pre" : "published", exe, vault, Day(r)));
            }
            foreach (var kv in vaultReads.Where(kv => !tags.Contains(kv.Key)))
            {
                reads += kv.Value;
                log(string.Format("  {0,-16} {1,-9} {2,7}                       {3,7:N0} online installs or checks (data only)", kv.Key, "", "-", kv.Value));
            }
            return string.Format("{0:N0} installer downloads and {1:N0} online installs or checks across all releases. These count requests, not people; " +
                ".\\admin.ps1 steam counts the Steam accounts that unlocked.", installers, reads);
        }

        static long Count(Dictionary<string, object> release, string asset)
        {
            var a = GitHub.Assets(release).FirstOrDefault(x => string.Equals(x["name"] as string, asset, StringComparison.OrdinalIgnoreCase));
            object n;
            return a != null && a.TryGetValue("download_count", out n) && n != null ? Convert.ToInt64(n) : 0;
        }

        static string Day(Dictionary<string, object> release)
        {
            object at;
            string s = release.TryGetValue("published_at", out at) ? at as string : null;
            return s != null && s.Length >= 10 ? "published " + s.Substring(0, 10) : "";
        }
    }
}
