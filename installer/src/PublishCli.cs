// ReleasePublish.exe: the Release Manager's GitHub steps from a command line (the maintainer, 2026-11-14: "Pack and push when ready",
// for an agent that can't press the manager's buttons). Each command runs the manager's own code: Volumes.WriteParts and its
// part check, ManagerForm.CheckServer (live unlock server and its Steam route), GitHub.HasAttestation (the installer is the
// one the public repository's CI built), GitHubReleases.UploadRelease and PublishBoth. Nothing here decides anything the
// manager doesn't; the manager's confirmation dialogs become the explicit command and its arguments.
//   prepare --package <dir> --assets <new dir> --label <label> --setup <BattleTechUCUSetup.exe> --verify <verify.ps1> [--part-gib 1.95]
//   prepare --platform mac --package <dir> --assets <new dir> --label <label> --ucu-arm64 <file> --ucu-x64 <file>
//           with the notarized setup apps when mac/app.sh's zips sit beside the two tools
//   check   --repo <owner/name> [--data-repo <owner/name>] --token <file> --tag <tag>
//   upload  --assets <dir> --repo <owner/name> [--data-repo <owner/name>] --token <file> --master-secret <file> --tag <tag>
//           --name <release name> --label <label> [--notes <file>] [--no-draft] [--platform mac --prerelease]
//   verify  --assets <dir> --repo <owner/name> [--data-repo <owner/name>] --token <file> --tag <tag>
//           every asset of both releases against the local file: name, size, GitHub's sha256 digest (all sizes)
//   publish --repo <owner/name> [--data-repo <owner/name>] --token <file> --tag <tag> [--no-prune]
//           [--assets <dir> --master-secret <file> | --public]: a Unity 7 release is refused until the unlock server keeps it
//           developer-only (keyserverdmin.ps1 dev-only after upload); --public publishes it to everyone instead
//           also prunes: the data repository keeps the data parts of its newest 6 published releases (the maintainer, 2026-11-15; 10 until 2026-11-26)
//   prune   [--data-repo <owner/name>] --token <file> [--keep 6] [--dry-run]
// Tests point the API at a local stand-in with BTUCU_GITHUB_API=http://127.0.0.1:<port>/repos/ (test/github-standin.py).
// The token is read from its file on every call and never printed. Exit 0 ok, 1 failed (nothing further was done).
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace ReleaseGate
{
    static class PublishCli
    {
        const string DataRepoWindows = "BATTLETECH-Unofficial-Community-Update/BattleTech-UCU-data";
        const string DataRepoMac = "BATTLETECH-Unofficial-Community-Update/BattleTech-UCU-mac-data";
        const string MacVaultName = Gate.MacVaultName;
        const string MacU7VaultName = Gate.U7MacVaultName;
        const string MacManifestName = "ucu-manifest-mac.tsv";
        const string MacGogManifestName = "ucu-manifest-mac-gog.tsv";   // PublicManifest.GogFileName under Gate.Use(Mac); only when packed with --gog
        const string MacU7ManifestName = PublicManifest.U7MacFileName;
        const string MacU7GogManifestName = PublicManifest.U7MacGogFileName;
        const string MacToolArm64 = "ucu-macos-arm64";
        const string MacToolX64 = "ucu-macos-intel";
        const string MacU7ToolArm64 = "ucu-macos-arm64-u7";

        static int Main(string[] a)
        {
            // As ManagerProgram.Main: .NET Framework 4.x defaults to protocols GitHub refuses.
            System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12;
            string api = Environment.GetEnvironmentVariable("BTUCU_GITHUB_API");
            if (!string.IsNullOrEmpty(api))
            {
                if (!api.StartsWith("http://127.0.0.1:")) { Console.Error.WriteLine("FAILED: BTUCU_GITHUB_API must be a local stand-in"); return 1; }
                GitHub.ApiBase = api;
            }
            try
            {
                if (a.Length == 0) throw new ArgumentException("Need a command: prepare, check, upload or publish");
                var o = new Dictionary<string, string>(StringComparer.Ordinal);
                var flags = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 1; i < a.Length; i++)
                {
                    if (!a[i].StartsWith("--")) throw new ArgumentException("Unexpected " + a[i]);
                    if (a[i] == "--no-draft" || a[i] == "--no-prune" || a[i] == "--dry-run" || a[i] == "--prerelease" || a[i] == "--public") { flags.Add(a[i]); continue; }
                    if (i + 1 >= a.Length) throw new ArgumentException("Missing value for " + a[i]);
                    o[a[i]] = a[++i];
                }
                Func<string, string> need = k => { string v; if (!o.TryGetValue(k, out v) || v.Trim().Length == 0) throw new ArgumentException("Need " + k); return v.Trim(); };
                Func<string, string, string> opt = (k, d) => { string v; return o.TryGetValue(k, out v) && v.Trim().Length > 0 ? v.Trim() : d; };
                string platform = opt("--platform", "windows").ToLowerInvariant();
                if (platform != "windows" && platform != "mac") throw new ArgumentException("--platform must be windows or mac");
                string dataDefault = platform == "mac" ? DataRepoMac : DataRepoWindows;
                Action<string> log = s => Console.WriteLine(DateTime.Now.ToString("HH:mm:ss") + "  " + s);
                switch (a[0])
                {
                    case "prepare": Console.WriteLine(platform == "mac"
                        ? PrepareMac(need("--package"), need("--assets"), need("--label"), need("--ucu-arm64"), opt("--ucu-x64", null), opt("--part-gib", "1.95"), log)
                        : Prepare(need("--package"), need("--assets"), need("--label"), need("--setup"), need("--verify"), opt("--part-gib", "1.95"), log)); break;
                    case "check": Console.WriteLine(Check(new GitHub(need("--repo"), need("--token")), new GitHub(opt("--data-repo", dataDefault), need("--token")), need("--tag"), log)); break;
                    case "upload":
                        string ua = need("--assets"), ul = need("--label"), uc = opt("--changelog", null);
                        bool u7Notes = platform == "mac" ? Gate.IsU7MacPackage(ua) : Gate.IsU7Package(ua);
                        Console.WriteLine(Upload(ua, need("--repo"), opt("--data-repo", dataDefault), need("--token"), need("--master-secret"), need("--tag"),
                            need("--name"), o.ContainsKey("--notes") ? File.ReadAllText(need("--notes")) : platform == "mac"
                                ? MacDefaultNotes(ul, uc, u7Notes) : ManagerForm.DefaultNotes(ul, uc, u7Notes), !flags.Contains("--no-draft"),
                            platform == "mac", flags.Contains("--prerelease"), log));
                        break;
                    case "verify":
                        string vm = need("--repo"), vd = opt("--data-repo", dataDefault);
                        Console.WriteLine(Verify(need("--assets"), new GitHub(vm, need("--token")), new GitHub(vd, need("--token")), vm, vd, need("--tag"), platform == "mac", log));
                        break;
                    case "publish":
                        string main = need("--repo"), data = opt("--data-repo", dataDefault);
                        CheckDataRepo(data, platform == "mac");
                        if (!flags.Contains("--public"))
                        {
                            string devOnly = ManagerForm.U7PublishProblem(new GitHub(data, need("--token")), need("--tag"), opt("--assets", null), opt("--master-secret", null), log);
                            if (devOnly != null)
                                throw new IOException(devOnly + " Run keyserver\\admin.ps1 dev-only <release id> after upload and pass --assets and --master-secret, or pass --public to publish it to everyone. Nothing was published.");
                        }
                        Console.WriteLine(GitHubReleases.PublishBoth(new GitHub(main, need("--token")), new GitHub(data, need("--token")), main, data, need("--tag"), log, !flags.Contains("--no-prune"), platform == "mac"));
                        break;
                    case "prune":
                        string pd = opt("--data-repo", dataDefault);
                        string pm = opt("--main-repo", null);
                        string tok = need("--token");
                        bool dry = flags.Contains("--dry-run");
                        var ghData = new GitHub(pd, tok);
                        var ghMain = pm != null ? new GitHub(pm, tok) : null;
                        Console.WriteLine(GitHubReleases.PruneData(ghData, pd, int.Parse(opt("--keep", GitHubReleases.KeepDataReleases.ToString())), dry, log));
                        Console.WriteLine(GitHubReleases.PrunePrereleases(ghMain, ghData, pm, pd, int.Parse(opt("--keep-pre", GitHubReleases.KeepPrereleases.ToString())), dry, log));
                        break;
                    default: throw new ArgumentException("Unknown command " + a[0]);
                }
                return 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("FAILED: " + e.Message);
                return 1;
            }
        }

        internal static void CheckDataRepo(string dataName, bool mac)
        {
            string refused = mac ? "BattleTech-UCU-data" : "BattleTech-UCU-mac-data";
            string leaf = dataName.TrimEnd('/').Split('/').Last();
            if (string.Equals(leaf, refused, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException((mac ? "Mac" : "Windows") + " assets cannot be sent to " + refused + ".");
        }

        internal static string PrepareMac(string package, string outDir, string label, string arm64, string x64, string partGib, Action<string> log,
            Action<long> written = null, CancellationToken token = default(CancellationToken))
        {
            package = Path.GetFullPath(package); outDir = Path.GetFullPath(outDir); label = Checks.SafeLabel(label);
            long partBytes = PartBytes(partGib);
            bool u7 = Gate.IsU7MacPackage(package);
            ValidateMacPackage(package, false, u7);
            if (Directory.Exists(outDir) && Directory.EnumerateFileSystemEntries(outDir).Any()) throw new IOException("The assets folder is not empty: " + outDir);
            if (!File.Exists(arm64)) throw new IOException("No arm64 ucu binary at " + arm64);
            if (!u7 && string.IsNullOrEmpty(x64)) throw new ArgumentException("Need --ucu-x64");
            if (!u7 && !File.Exists(x64)) throw new IOException("No x64 ucu binary at " + x64);
            List<string> apps = SetupApps(arm64, x64, u7, log);   // before anything is written
            Directory.CreateDirectory(outDir);
            foreach (string app in apps) File.Copy(app, Path.Combine(outDir, Path.GetFileName(app)));
            string vaultName = u7 ? MacU7VaultName : MacVaultName;
            string manifestName = u7 ? MacU7ManifestName : MacManifestName;
            string gogManifestName = u7 ? MacU7GogManifestName : MacGogManifestName;
            File.Copy(Path.Combine(package, vaultName), Path.Combine(outDir, vaultName));
            File.Copy(Path.Combine(package, manifestName), Path.Combine(outDir, manifestName));
            if (File.Exists(Path.Combine(package, gogManifestName))) File.Copy(Path.Combine(package, gogManifestName), Path.Combine(outDir, gogManifestName));
            File.Copy(arm64, Path.Combine(outDir, u7 ? MacU7ToolArm64 : MacToolArm64));
            if (!u7) File.Copy(x64, Path.Combine(outDir, MacToolX64));
            List<string> parts = Volumes.WriteParts(package, outDir, label, partBytes, written ?? (n => { }), token);
            var index = Volumes.Index(outDir);
            foreach (string blob in Directory.EnumerateFiles(Path.Combine(package, "data"), "*.pak"))
            {
                PartBlob b;
                if (!index.TryGetValue("data/" + Path.GetFileName(blob), out b) || b.Length != new FileInfo(blob).Length)
                    throw new IOException("Part check failed for " + Path.GetFileName(blob));
            }
            var files = MacAssetFiles(outDir);
            long biggest = files.Max(f => new FileInfo(f).Length);
            if (biggest >= Volumes.GitHubFileLimit) throw new IOException("A file is 2 GiB or more; GitHub won't take it.");
            if (files.Count > Volumes.GitHubAssetLimit) throw new IOException("More than 1,000 files; use a larger part size.");
            foreach (string f in files) log(string.Format("  {0}  {1}", Path.GetFileName(f), Checks.Gib(new FileInfo(f).Length)));
            return string.Format("Prepared Mac assets: {0} files, {1}, largest {2}; all {3} blobs found in {4} parts", files.Count,
                Checks.Gib(files.Sum(f => new FileInfo(f).Length)), Checks.Gib(biggest), index.Count, parts.Count);
        }

        internal const string SetupAppArm64 = "ucu-setup-macos-arm64.zip", SetupAppX64 = "ucu-setup-macos-intel.zip";   // not "BattleTechUCU*.zip": that is a data part
        internal const string SetupAppU7Arm64 = "ucu-setup-macos-arm64-u7.zip";
        const string SetupAppRoot = "BattleTech UCU Setup.app/Contents/";

        /// <summary>
        /// The setup apps beside the ucu tools (mac/app.sh writes each next to its tool): both (or arm64 alone for Unity 7),
        /// or none, and then the release has the command-line tools only. Each must be notarized, with its ticket stapled,
        /// and hold byte for byte the tool released with it: the launcher it installs tells an update from itself by that tool's digest.
        /// </summary>
        static List<string> SetupApps(string arm64, string x64, bool u7, Action<string> log)
        {
            var pairs = u7
                ? new[] { Tuple.Create(arm64, SetupAppU7Arm64) }
                : new[] { Tuple.Create(arm64, SetupAppArm64), Tuple.Create(x64, SetupAppX64) };
            var resolved = pairs.Select(t => Tuple.Create(t.Item1, Path.Combine(Path.GetDirectoryName(Path.GetFullPath(t.Item1)), t.Item2))).ToList();
            var found = resolved.Where(p => File.Exists(p.Item2)).ToList();
            if (found.Count == 0)
            {
                log("No setup app beside the ucu tools: Mac players get the command-line tools only.");
                return new List<string>();
            }
            if (found.Count != resolved.Count) throw new IOException("Only one CPU has its setup app beside its ucu tool: " + found[0].Item2 + ". Take both from one run of the Mac setup app workflow.");
            foreach (var p in resolved) CheckSetupApp(p.Item2, p.Item1);
            return resolved.Select(p => p.Item2).ToList();
        }

        static void CheckSetupApp(string zip, string tool)
        {
            using (var s = File.OpenRead(zip))
            using (var z = new ZipArchive(s, ZipArchiveMode.Read))
            {
                if (z.GetEntry(SetupAppRoot + "CodeResources") == null)
                    throw new IOException(zip + " has no stapled notarization ticket: it was signed ad-hoc or never notarized, so it can't be released.");
                ZipArchiveEntry inner = z.GetEntry(SetupAppRoot + "MacOS/ucu");
                if (inner == null) throw new IOException(zip + " holds no " + SetupAppRoot + "MacOS/ucu.");
                string a, b;
                using (var h = Gate.NewSha()) using (var f = inner.Open()) a = Gate.Hex(h.ComputeHash(f));
                using (var h = Gate.NewSha()) using (var f = File.OpenRead(tool)) b = Gate.Hex(h.ComputeHash(f));
                if (a != b) throw new IOException(zip + " holds another ucu than " + tool + ". Take both from one run of the Mac setup app workflow.");
            }
        }

        static long PartBytes(string partGib)
        {
            double g;
            if (!double.TryParse(partGib, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out g) || g < 0.01 || g >= 2.0)
                throw new ArgumentException("--part-gib must be from 0.01 to under 2");
            return (long)(g * 1073741824.0);
        }

        // ManagerForm.PrepareAssets without its dialogs: the assets folder must be new or empty.
        static string Prepare(string package, string outDir, string label, string setup, string verify, string partGib, Action<string> log)
        {
            package = Path.GetFullPath(package); outDir = Path.GetFullPath(outDir); label = Checks.SafeLabel(label);
            double g;
            if (!double.TryParse(partGib, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out g) || g < 0.01 || g >= 2.0)
                throw new ArgumentException("--part-gib must be from 0.01 to under 2");
            long partBytes = (long)(g * 1073741824.0);
            string problem = ManagerForm.PublishProblem(package);
            if (problem != null) throw new IOException(problem);
            if (Directory.Exists(outDir) && Directory.EnumerateFileSystemEntries(outDir).Any()) throw new IOException("The assets folder is not empty: " + outDir);
            if (!File.Exists(setup)) throw new IOException("No installer at " + setup);
            if (!File.Exists(verify)) throw new IOException("No verify script at " + verify);
            bool u7 = Gate.IsU7Package(package);
            string setupName = Remote.InstallerName;
            string vaultName = Gate.VaultNameFor(u7);
            string manifestName = PublicManifest.FileNameForUnity7(u7);
            string gogManifestName = PublicManifest.GogFileNameForUnity7(u7);
            Directory.CreateDirectory(outDir);
            File.Copy(setup, Path.Combine(outDir, setupName));
            if (u7) File.Copy(setup, Path.Combine(outDir, Remote.U7BuildName));
            File.Copy(Path.Combine(package, vaultName), Path.Combine(outDir, vaultName));
            foreach (string m in new[] { manifestName, gogManifestName })
                if (File.Exists(Path.Combine(package, m))) File.Copy(Path.Combine(package, m), Path.Combine(outDir, m));
            File.Copy(verify, Path.Combine(outDir, ManagerForm.VerifyScript));
            List<string> parts = Volumes.WriteParts(package, outDir, label, partBytes, n => { }, CancellationToken.None);
            var index = Volumes.Index(outDir);
            foreach (string blob in Directory.EnumerateFiles(Path.Combine(package, "data"), "*.pak"))
            {
                PartBlob b;
                if (!index.TryGetValue("data/" + Path.GetFileName(blob), out b) || b.Length != new FileInfo(blob).Length)
                    throw new IOException("Part check failed for " + Path.GetFileName(blob));
            }
            var files = ManagerForm.AssetFiles(outDir);
            long biggest = files.Max(f => new FileInfo(f).Length);
            if (biggest >= Volumes.GitHubFileLimit) throw new IOException("A file is 2 GiB or more; GitHub won't take it.");
            if (files.Count > Volumes.GitHubAssetLimit) throw new IOException("More than 1,000 files; use a larger part size.");
            foreach (string f in files) log(string.Format("  {0}  {1}", Path.GetFileName(f), Checks.Gib(new FileInfo(f).Length)));
            return string.Format("Prepared {0} files, {1}, largest {2}; all {3} blobs found in {4} parts", files.Count, Checks.Gib(files.Sum(f => new FileInfo(f).Length)),
                Checks.Gib(biggest), index.Count, parts.Count);
        }

        // Each release's assets against the local files the upload sends to it (data: every asset file; main: installer,
        // public manifest, verify.ps1): same names, sizes and sha256 (GitHub's digest, computed here for every size).
        internal static string Verify(string assets, GitHub main, GitHub data, string mainName, string dataName, string tag, bool mac, Action<string> log)
        {
            assets = Path.GetFullPath(assets);
            CheckDataRepo(dataName, mac);
            bool u7 = mac ? Gate.IsU7MacPackage(assets) : Gate.IsU7Package(assets);
            if (mac)
            {
                ValidateMacPackage(assets, true, u7);
            }
            List<string> files = mac ? MacAssetFiles(assets) : ManagerForm.AssetFiles(assets);
            var exeOnly = MainAssets(files, mac, u7);
            var dataFiles = DataAssets(files, mac);
            if (mac) RequireMacAssets(files, u7);
            int bad = 0, ok = 0;
            foreach (var pair in new[] { Tuple.Create(data, dataName, dataFiles), Tuple.Create(main, mainName, exeOnly) })
            {
                // The visible page holds both platforms' files: each platform checks only its own there.
                bool visible = pair.Item1 == main;
                string relTag = visible ? MainTag(tag, mac) : tag;
                var rel = pair.Item1.FindRelease(relTag);
                if (rel == null) { log("MISSING release " + relTag + " in " + pair.Item2); bad++; continue; }
                log(string.Format("{0} {1}: {2}, {3} assets", pair.Item2, relTag, true.Equals(rel["draft"]) ? "draft" : "published", GitHub.Assets(rel).Count()));
                var have = GitHub.Assets(rel).ToDictionary(x => (string)x["name"], StringComparer.OrdinalIgnoreCase);
                foreach (string f in pair.Item3)
                {
                    string fn = Path.GetFileName(f);
                    long len = new FileInfo(f).Length;
                    string sha;
                    using (var h = Gate.NewSha()) using (var s = File.OpenRead(f)) sha = Gate.Hex(h.ComputeHash(s));
                    Dictionary<string, object> x;
                    if (!have.TryGetValue(fn, out x)) { log("  MISSING " + fn); bad++; continue; }
                    object dg;
                    string digest = x.TryGetValue("digest", out dg) ? dg as string : null;
                    bool same = Convert.ToInt64(x["size"]) == len && (x["state"] as string) == "uploaded" && digest != null &&
                        string.Equals(digest, "sha256:" + sha, StringComparison.OrdinalIgnoreCase);
                    log(string.Format("  {0} {1} {2} {3}", same ? "OK" : "DIFFERS", fn, len, sha.Substring(0, 16)));
                    if (same) ok++; else bad++;
                    have.Remove(fn);
                }
                foreach (string extra in have.Keys)
                {
                    if (visible && MacMainNames.Contains(extra, StringComparer.OrdinalIgnoreCase) != mac) continue;
                    log("  EXTRA " + extra); bad++;
                }
            }
            if (bad > 0) throw new IOException(string.Format("{0} assets differ, are missing or extra; {1} equal.", bad, ok));
            return string.Format("VERIFY OK: {0} assets equal to the local files, by name, size and sha256.", ok);
        }

        // ManagerForm.GitHubCheck.
        internal static string Check(GitHub main, GitHub data, string tag, Action<string> log)
        {
            var lines = new List<string>();
            foreach (GitHub gh in new[] { main, data })
            {
                var repo = gh.Repo();
                object perms;
                bool push = repo.TryGetValue("permissions", out perms) && perms is Dictionary<string, object> && true.Equals(((Dictionary<string, object>)perms)["push"]);
                string s = string.Format("{0} is reachable; {1}.", repo["full_name"], push ? "the token can write releases" : "the token CAN'T write; it needs Contents read and write");
                if (gh.IsEmpty()) s += " It has no commit yet.";
                else
                {
                    var rel = gh.FindRelease(tag);
                    s += rel == null ? " No release has tag " + tag + " yet." :
                        string.Format(" Release {0} exists ({1}), {2} files.", tag, true.Equals(rel["draft"]) ? "draft" : "published", GitHub.Assets(rel).Count());
                }
                log(s);
                lines.Add(s);
            }
            return string.Join(" ", lines);
        }

        // ManagerForm.GitHubUpload without its dialogs: a package that isn't a locked v4 one, or has no public manifest, is refused.
        static List<string> MainAssets(List<string> files, bool mac, bool u7 = false)
        {
            string[] macNames = u7
                ? new[] { MacU7ToolArm64, SetupAppU7Arm64, MacU7ManifestName, MacU7GogManifestName }
                : new[] { MacToolArm64, MacToolX64, SetupAppArm64, SetupAppX64, MacManifestName, MacGogManifestName };
            return files.Where(f => (mac
                ? macNames
                : new[] { Remote.InstallerName, PublicManifest.FileNameForUnity7(u7), PublicManifest.GogFileNameForUnity7(u7), ManagerForm.VerifyScript })
                .Contains(Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)).ToList();
        }

        static List<string> DataAssets(List<string> files, bool mac)
        {
            return mac ? files.Where(f => !new[] { MacToolArm64, MacToolX64, MacU7ToolArm64, SetupAppArm64, SetupAppX64, SetupAppU7Arm64 }
                .Contains(Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)).ToList() : files;
        }

        static void RequireMacAssets(List<string> files, bool u7)
        {
            string[] req = u7
                ? new[] { MacU7ToolArm64, MacU7ManifestName, MacU7VaultName }
                : new[] { MacToolArm64, MacToolX64, MacManifestName, MacVaultName };
            foreach (string required in req)
                if (!files.Any(f => string.Equals(Path.GetFileName(f), required, StringComparison.OrdinalIgnoreCase)))
                    throw new IOException("Mac assets are missing " + required + ". Prepare them again.");
        }

        static List<string> MacAssetFiles(string dir)
        {
            return Directory.GetFiles(dir, "*", SearchOption.AllDirectories)
                .Where(f => !f.EndsWith(".part", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList();
        }

        static void ValidateMacPackage(string dir, bool preparedAssets, bool u7)
        {
            string vaultName = u7 ? MacU7VaultName : MacVaultName;
            string manifestName = u7 ? MacU7ManifestName : MacManifestName;
            string vault = Path.Combine(dir, vaultName);
            try
            {
                using (var f = File.OpenRead(vault))
                using (var r = new BinaryReader(f))
                {
                    if (Encoding.ASCII.GetString(r.ReadBytes(8)) != "BTU6GAM4" || !r.ReadBoolean())
                        throw new IOException("This package's Mac vault is not a locked v4 vault. Pack it again.");
                    if (r.ReadBytes(16).Length != 16) throw new EndOfStreamException();
                    r.ReadString();
                    if (r.ReadString() != "mac-steam") throw new IOException("This vault is not a macOS package.");
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is FormatException)
            {
                throw new IOException("The package's " + vaultName + " is not a readable locked macOS v4 vault: " + e.Message, e);
            }
            if (!File.Exists(Path.Combine(dir, manifestName))) throw new IOException("The package has no " + manifestName + ". Pack it again.");
            if (preparedAssets)
            {
                if (!Volumes.Index(dir).Keys.Any(k => k.StartsWith("data/", StringComparison.OrdinalIgnoreCase)))
                    throw new IOException("The Mac assets have no indexed data parts.");
            }
            else if (!Directory.Exists(Path.Combine(dir, "data")) || !Directory.EnumerateFiles(Path.Combine(dir, "data"), "*.pak").Any())
                throw new IOException("The macOS package has no data/*.pak files.");
        }

        internal static string MacDefaultNotes(string label, string changelog, bool u7 = false)
        {
            return u7
                ? "## macOS (Apple Silicon)\r\n\r\nDownload " + MacU7ToolArm64 + ", then run `ucu install --remote --code <developer code>`."
                : "## macOS\r\n\r\nDownload ucu-macos-arm64 for Apple silicon or ucu-macos-intel for Intel, then run `ucu install --remote`.";
        }

        // One release page per version (Sam, 2026-11-29: "combine the releases"): the Mac data release keeps its tag
        // (v<version>-mac, which ucu reads in BattleTech-UCU-mac-data), and the Mac tools and notes go onto the Windows
        // release v<version> in the visible repository, as one marked section.
        internal const string MacSectionStart = "<!-- macos -->", MacSectionEnd = "<!-- /macos -->";
        static readonly string[] MacMainNames = { MacToolArm64, MacToolX64, SetupAppArm64, SetupAppX64, MacManifestName, MacGogManifestName,
            MacU7ToolArm64, SetupAppU7Arm64, MacU7ManifestName, MacU7GogManifestName };
        internal const string MacSetupLine = "**Install without Terminal:** download " + SetupAppArm64 + " (Apple silicon) or " + SetupAppX64 +
            " (Intel), open it, and double-click BattleTech UCU Setup.";
        internal const string MacU7SetupLine = "**Install without Terminal:** download " + SetupAppU7Arm64 +
            " (Apple silicon), open it, and double-click BattleTech UCU Setup.";

        internal static string MainTag(string tag, bool mac)
        {
            return mac && tag.EndsWith("-mac", StringComparison.Ordinal) ? tag.Substring(0, tag.Length - 4) : tag;
        }

        /// <summary>The Windows notes with the Mac section put in, or replaced where an earlier upload put one.</summary>
        internal static string WithMacSection(string body, string section)
        {
            body = (body ?? "").Replace("\r\n", "\n");
            string block = MacSectionStart + "\n" + section.Replace("\r\n", "\n").Trim() + "\n" + MacSectionEnd;
            int s = body.IndexOf(MacSectionStart, StringComparison.Ordinal), e = body.IndexOf(MacSectionEnd, StringComparison.Ordinal);
            if (s >= 0 && e > s) return body.Substring(0, s) + block + body.Substring(e + MacSectionEnd.Length);
            return (body.TrimEnd() + "\n\n" + block).TrimStart();
        }

        // One release page, one change list for every OS (Sam, 2026-12-03). The page's own list is the whole version section,
        // macOS changes included; the macOS section only says how to get and run the Mac build, so it may list things under
        // these headings and nowhere else.
        static readonly string[] MacListHeadings = { "### What you need", "### Install", "### Known issues", "### Reporting" };

        /// <summary>Why these Mac notes can't join the release page, or null: they carry a change list of their own.</summary>
        internal static string MacNotesProblem(string section, string pageBody)
        {
            Func<string, IEnumerable<string>> lines = t => (t ?? "").Split('\n').Select(l => l.Trim());
            Func<string, bool> item = l => Regex.IsMatch(l, @"^([-*+]|\d+[.)])\s");
            string page = pageBody ?? "";
            int s = page.IndexOf(MacSectionStart, StringComparison.Ordinal), e = page.IndexOf(MacSectionEnd, StringComparison.Ordinal);
            if (s >= 0 && e > s) page = page.Remove(s, e - s);   // an earlier upload's section is about to be replaced
            var listed = new HashSet<string>(lines(page).Where(item));
            string heading = "";
            foreach (string l in lines(section))
            {
                if (l.StartsWith("#")) heading = l;
                else if (item(l) && (listed.Contains(l) || !MacListHeadings.Contains(heading)))
                    return "The macOS notes carry a change list: \"" + (l.Length > 80 ? l.Substring(0, 80) + "..." : l) + "\". A release page has one change list " +
                        "for every OS: put macOS changes in the release's own notes, and list things in the macOS notes only under " + string.Join(", ", MacListHeadings) + ".";
            }
            return null;
        }

        internal static string Upload(string assets, string mainName, string dataName, string tokenFile, string masterFile, string tag, string name, string body, bool draft, bool mac, bool prerelease, Action<string> log,
            long[] progress = null, Action<string> onFile = null, CancellationToken token = default(CancellationToken))
        {
            assets = Path.GetFullPath(assets);
            CheckDataRepo(dataName, mac);
            GitHub main = new GitHub(mainName, tokenFile), data = new GitHub(dataName, tokenFile);
            bool u7 = mac ? Gate.IsU7MacPackage(assets) : Gate.IsU7Package(assets);
            if (mac) ValidateMacPackage(assets, true, u7);
            else
            {
                string problem = ManagerForm.PublishProblem(assets);
                if (problem != null) throw new IOException(problem + " Nothing was uploaded.");
            }
            if (u7 && !prerelease)
                throw new IOException("Unity 7 packages (" + (mac ? MacU7VaultName : Gate.U7VaultName) + ") must be uploaded with --prerelease so regular launchers never see them. Nothing was uploaded.");
            List<string> files = mac ? MacAssetFiles(assets) : ManagerForm.AssetFiles(assets);
            var exeOnly = MainAssets(files, mac, u7);
            var dataFiles = DataAssets(files, mac);
            if (mac) RequireMacAssets(files, u7);
            string setupName = Remote.InstallerName;
            string manifestName = mac ? (u7 ? MacU7ManifestName : MacManifestName) : PublicManifest.FileNameForUnity7(u7);
            string gogManifestName = mac ? (u7 ? MacU7GogManifestName : MacGogManifestName) : PublicManifest.GogFileNameForUnity7(u7);
            string manifestFile = Path.Combine(assets, manifestName);
            if (!File.Exists(manifestFile)) throw new IOException("This package has no public manifest (" + manifestName + "). Pack it again.");
            string macGogLine = mac && File.Exists(Path.Combine(assets, gogManifestName))
                ? " GOG installs: " + gogManifestName + ", SHA-256 " + PublicManifest.Sha256Of(File.ReadAllBytes(Path.Combine(assets, gogManifestName))) + "."
                : "";
            string manifestLine = "Public manifest: " + manifestName + ", SHA-256 " + PublicManifest.Sha256Of(File.ReadAllBytes(manifestFile)) +
                (mac ? ". It lists every file the Mac tool installs, with SHA-512 and origin; check an install with ucu verify."
                    : ". It lists every file this release installs, with SHA-512 and origin; check an install with " + ManagerForm.VerifyScript + " or the installer's Verify install.")
                + (mac ? macGogLine : ManagerForm.GogManifestLine(assets));
            string setupZip = u7 ? SetupAppU7Arm64 : SetupAppArm64;
            bool hasSetupZipNotes = u7 ? body.Contains(SetupAppU7Arm64) : (body.Contains(SetupAppArm64) && body.Contains(SetupAppX64));
            if (mac && files.Any(f => Path.GetFileName(f) == setupZip) && !hasSetupZipNotes)   // notes naming the zip(s) give the instruction themselves
                body = (body.TrimEnd() + "\n\n" + (u7 ? MacU7SetupLine : MacSetupLine)).TrimStart();
            if (!body.Contains(manifestLine)) body = (body.TrimEnd() + "\n\n" + manifestLine).TrimStart();
            string dataBody = mac
                ? "Encrypted macOS package data for " + name + ". Download " + (u7 ? MacU7ToolArm64 : "the ucu-macos-arm64 or ucu-macos-intel tool") + " from https://github.com/" + mainName + "/releases."
                : "Package data for " + name + ". Players: download " + setupName + " from https://github.com/" + mainName + "/releases instead; it downloads these files itself.";
            string mainTag = MainTag(tag, mac);
            Dictionary<string, object> windows = null;
            if (mac)
            {
                if (!File.Exists(masterFile)) throw new IOException("No master secret file at " + masterFile);
                windows = main.FindRelease(mainTag);
                if (windows == null)
                    throw new IOException("There's no release " + mainTag + " in " + mainName + ". Upload the Windows release first: the Mac tools and notes go onto its page. Nothing was uploaded.");
                string problem = MacNotesProblem(body, windows["body"] as string);
                if (problem != null) throw new IOException(problem + " Nothing was uploaded.");
            }
            else
            {
                ManagerForm.CheckServer(assets, masterFile, log, true);
                string setupFile = Path.Combine(assets, setupName);
                string setupSha;
                using (var h = Gate.NewSha()) using (var f = File.OpenRead(setupFile)) setupSha = Gate.Hex(h.ComputeHash(f));
                if (!main.HasAttestation(setupSha))
                    throw new IOException("The installer in the assets folder (SHA-256 " + setupSha + ") has no build attestation in " + mainName + ". Nothing was uploaded.");
                log("Installer SHA-256 " + setupSha + " is attested by " + mainName + "'s CI.");
                string unsigned = Signing.Problem(setupFile, Signing.Publisher);
                if (unsigned != null) throw new IOException("The installer in the assets folder can't be released: " + unsigned + ". Use the signed-installer artifact of the Installer workflow. Nothing was uploaded.");
            }
            var sent = progress ?? new long[1];
            Action<string> current = onFile ?? (fn => { });
            int uploaded = 0, skipped = 0;
            var d = GitHubReleases.UploadRelease(data, dataName, tag, name, dataBody, draft, prerelease, dataFiles, sent, current, token, ref uploaded, ref skipped, mainName, log, prerelease);
            var m = GitHubReleases.UploadRelease(main, mainName, mainTag, name, body, draft, prerelease, exeOnly, sent, current, token, ref uploaded, ref skipped, mainName, log, mac || prerelease);
            if (mac)
            {
                string merged = WithMacSection(m["body"] as string, body);
                if (merged != ((m["body"] as string) ?? "").Replace("\r\n", "\n"))
                {
                    m = main.SetBody(m, merged);
                    log("Put the macOS section into the notes of " + mainTag + " in " + mainName);
                }
            }
            else if (!((m["body"] as string) ?? "").Contains(manifestLine))
            {
                m = main.AppendToBody(m, manifestLine);
                log("Added the public manifest's SHA-256 to the notes of " + tag + " in " + mainName);
            }
            bool drafts = true.Equals(d["draft"]) || true.Equals(m["draft"]);
            return string.Format("{0} uploaded, {1} already there. {2}", uploaded, skipped, drafts ? "Drafts: run publish to make them public." : "Both releases are live.") + " " + m["html_url"];
        }
    }
}
