// Official mods (SCOPE.md entry 16): curated ModTek mods published in the Official-Mods repository. The installer
// lists them (OfficialModsForm on Windows, MacWindow on a Mac and Linux), every one chosen by default on all three (Sam, 2026-12-05; the
// player's changed choice is remembered, Pref), and puts the chosen ones in one
// folder UCU owns inside ModTek's Mods folder (Sam, 2026-12-03, decision D-20261203-1 "A, the UCU Official Mods folder"):
// <install>\Mods\UCU Official Mods\<folder>, on a Mac BattleTech.app/Contents/Resources/Mods/UCU Official Mods/<folder>.
// ModTek finds them there because it searches Mods' subfolders for mod.json (its default). They are recorded in
// .ucu-official-mods.tsv, not in the install record, so a UCU update keeps them; link-mods leaves that folder alone on a link,
// -Copy and -Unlink. An official mod whose mod.json Name a mod already in Mods has (the pack's own copy) is skipped: the
// pack's copy wins.
//
// ModTek (Sam, 2026-12-03): "we'd want the version of Modtek that goes with their modpack (if they have one), and only to
// include ours if they don't have one otherwise." A Mods\ModTek with lib\ModTek.dll that UCU didn't write (a link-mods
// junction into the pack, a copied pack, a player's own) is used and never changed. Only when there is none, and an official
// mod is installed, UCU adds the stock ModTek the list names, pinned by SHA-256, from ModTek's own GitHub releases or the
// list's release: only the zip's Mods/ModTek folder (never its Doorstop files, which crash DirectX 12), with ModTek's own
// LICENSE (LGPL-2.1) and a marker naming the exact version and its source. link-mods replaces that copy with the pack's.
//
// Source: the newest published release (not a draft or pre-release) of the repository that carries mods.json. The installer
// reads only that release's assets, never a branch: mods.json names each mod's zip asset (or a release download url under
// BATTLETECH-Unofficial-Community-Update/ for mods hosted in their own org repository) with its SHA-256, and a zip whose
// bytes don't match is refused before anything is written.
//   {"schema":1,"mods":[{"id","name","description","author","version","asset","url","sha256","folder","ucu"}]}
// A zip holds one top-level folder named `folder` with the mod's mod.json. `ucu` (optional) is the lowest UCU version the
// mod runs on. `url` (optional) replaces `asset` when the zip is hosted in another repository of the UCU GitHub org.
//
//   "modtek": {"version", "url" (https://github.com/BattletechModders/ModTek/releases/download/...) or "asset", "sha256", "source"}
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace ReleaseGate
{
    public sealed class OfficialMod
    {
        public string Id, Name, Description, Author, Version, Asset, Sha256, Folder, Ucu;
        internal string Url;    // the asset's download URL, or a file path for a local source
    }

    /// <summary>The list, and the stock ModTek it names for installs that have none (null when it names none).</summary>
    public sealed class OfficialModList : List<OfficialMod>
    {
        public OfficialMod ModTek;  // Version, Sha256, Url; Description holds the source link
    }

    public static class OfficialMods
    {
        public const string DefaultSource = "github:BATTLETECH-Unofficial-Community-Update/Official-Mods";
        public const string IndexName = "mods.json";
        public const string StoreName = "UCU Official Mods";
        public const string RecordName = ".ucu-official-mods.tsv";
        /// <summary>In Mods\ModTek when UCU put it there: that copy is UCU's to update or remove, any other ModTek isn't.</summary>
        public const string ModTekMarker = "UCU-INSTALLED-MODTEK.txt";
        const string Skipped = "skipped";
        const string Eol = "\r\n";
        const string UpstreamModTek = "https://github.com/BattletechModders/ModTek/releases/download/";
        const string OrgReleases = "https://github.com/BATTLETECH-Unofficial-Community-Update/";
        const string Agent = "BattleTechUCU-Setup";
        const long MaxZip = 512L << 20, MaxIndex = 1L << 20;
        static readonly Regex SafeName = new Regex(@"^[A-Za-z0-9][A-Za-z0-9 ._()+-]{0,79}$");
        static readonly Regex Hex64 = new Regex("^[0-9a-fA-F]{64}$");

        /// <summary>--official-mods-source: github:owner/repo[@tag], or a local folder holding mods.json and the zips (tests).</summary>
        public static string Source = DefaultSource;

        static OfficialMods() { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; }

        // ---- the list ----

        /// <summary>ModTek's Mods folder: beside the exe on Windows, inside the app on a Mac (MacMods.cs).</summary>
        public static string ModsDir(string dest)
        {
#if UCU_MAC && !UCU_LINUX
            return Path.Combine(dest, "BattleTech.app", "Contents", "Resources", "Mods");
#else
            return Path.Combine(dest, "Mods");
#endif
        }

        public static string StoreDir(string dest) { return Path.Combine(ModsDir(dest), StoreName); }

        /// <summary>Reads the list. Failures are IOExceptions whose message is meant for the player.</summary>
        public static OfficialModList ReadIndex(CancellationToken stop)
        {
            string source = Source ?? DefaultSource;
            byte[] json;
            Dictionary<string, string> assets;
            if (Directory.Exists(source))
            {
                string index = Path.Combine(source, IndexName);
                if (!File.Exists(index)) throw new IOException(Texts.OfficialModsNoIn(indexName: IndexName, source: source));
                json = File.ReadAllBytes(index);
                assets = Directory.GetFiles(source).ToDictionary(f => Path.GetFileName(f), f => f, StringComparer.OrdinalIgnoreCase);
            }
            else
            {
                Dictionary<string, object> release = FindRelease(source);
                assets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var a in Items(release, "assets")) assets[Text(a, "name")] = Text(a, "browser_download_url");
                json = Get(assets[IndexName], MaxIndex, stop);
            }
            // A BOM is allowed: Windows editors and PowerShell 5.1 write one.
            return Parse(Encoding.UTF8.GetString(json).TrimStart('﻿'), assets);
        }

        static Dictionary<string, object> FindRelease(string source)
        {
            Match m = Regex.Match(source, @"^github:([\w.-]+/[\w.-]+)(?:@(.+))?$", RegexOptions.IgnoreCase);
            if (!m.Success) throw new IOException(Texts.OfficialModsNotAnOfficialMods(source: source));
            string api = "https://api.github.com/repos/" + m.Groups[1].Value;
            if (m.Groups[2].Success)
            {
                var r = Json(Get(api + "/releases/tags/" + Uri.EscapeDataString(m.Groups[2].Value), MaxIndex, CancellationToken.None)) as Dictionary<string, object>;
                if (r == null || !Items(r, "assets").Any(a => Text(a, "name") == IndexName)) throw new IOException(Texts.OfficialModsTheReleaseHasNo(indexName: IndexName));
                return r;
            }
            Dictionary<string, object> newest = null;
            foreach (object o in Json(Get(api + "/releases?per_page=30", 8L << 20, CancellationToken.None)) as object[] ?? new object[0])
            {
                var r = o as Dictionary<string, object>;
                if (r == null || true.Equals(Value(r, "draft")) || true.Equals(Value(r, "prerelease"))) continue;
                if (!Items(r, "assets").Any(a => string.Equals(Text(a, "name"), IndexName, StringComparison.OrdinalIgnoreCase))) continue;
                if (newest == null || string.CompareOrdinal(Text(r, "published_at"), Text(newest, "published_at")) > 0) newest = r;
            }
            if (newest == null) throw new IOException(Texts.SharedNoOfficialModsAre);
            return newest;
        }

        internal static OfficialModList Parse(string json, Dictionary<string, string> assets)
        {
            var root = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>;
            if (root == null || !(Value(root, "schema") is int) || (int)Value(root, "schema") != 1) throw new IOException(Texts.OfficialModsTheOfficialModsList);
            var list = new OfficialModList();
            var mt = Value(root, "modtek") as Dictionary<string, object>;
            if (mt != null)
            {
                string url = Text(mt, "url"), asset = Text(mt, "asset"), local;
                // Pinned twice: by SHA-256, and to ModTek's own releases or this list's release, never another host.
                if (url.Length == 0 && assets.TryGetValue(asset, out local)) url = local;
                else if (!url.StartsWith(UpstreamModTek, StringComparison.Ordinal)) url = "";
                if (url.Length > 0 && Hex64.IsMatch(Text(mt, "sha256")) && Numeric(Text(mt, "version")) != null)
                    list.ModTek = new OfficialMod { Id = "ModTek", Name = "ModTek", Version = Text(mt, "version"), Sha256 = Text(mt, "sha256"), Description = Text(mt, "source"), Url = url };
            }
            foreach (var d in Items(root, "mods"))
            {
                var m = new OfficialMod
                {
                    Id = Text(d, "id"), Name = Text(d, "name"), Description = Text(d, "description"), Author = Text(d, "author"),
                    Version = Text(d, "version"), Asset = Text(d, "asset"), Sha256 = Text(d, "sha256"), Folder = Text(d, "folder"), Ucu = Text(d, "ucu"),
                };
                string rawUrl = Text(d, "url"), url = null;
                // A malformed entry is left out rather than failing the list: the rest still install.
                // External URLs are pinned both by SHA-256 and to the UCU GitHub organization.
                if (rawUrl.Length > 0)
                {
                    if (!rawUrl.StartsWith(OrgReleases, StringComparison.Ordinal) ||
                        rawUrl.IndexOf("/releases/download/", OrgReleases.Length, StringComparison.Ordinal) <= OrgReleases.Length)
                        continue;
                    url = rawUrl;
                }
                else if (!assets.TryGetValue(m.Asset, out url))
                {
                    continue;
                }
                if (!SafeName.IsMatch(m.Id) || !SafeName.IsMatch(m.Folder) || m.Name.Length == 0 || !Hex64.IsMatch(m.Sha256)) continue;
                if (list.Any(o => string.Equals(o.Id, m.Id, StringComparison.OrdinalIgnoreCase) || string.Equals(o.Folder, m.Folder, StringComparison.OrdinalIgnoreCase))) continue;
                m.Url = url;
                list.Add(m);
            }
            return list;
        }

        /// <summary>The first dotted number in s (2.3.14 from "v2.3.14-4B"), or null.</summary>
        internal static Version Numeric(string s)
        {
            Match m = Regex.Match(s ?? "", @"\d+(\.\d+){1,3}");
            Version v;
            return m.Success && Version.TryParse(m.Value, out v) ? v : null;
        }

        /// <summary>False when the mod names a lowest UCU version above this one; true when either is unknown.</summary>
        public static bool RunsOn(OfficialMod m, string ucuVersion)
        {
            Version need = Numeric(m.Ucu), have = Numeric(ucuVersion);
            return need == null || have == null || have >= need;
        }

        // ---- the install's choice ----

        /// <summary>The install's chosen mods, id to (version, sha256, folder, name); empty when none or the folder is unreadable.</summary>
        public static Dictionary<string, string[]> Recorded(string dest)
        {
            var r = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string p = Path.Combine(dest, RecordName);
                if (!File.Exists(p)) return r;
                foreach (string line in File.ReadAllLines(p))
                {
                    string[] c = line.Split('\t');
                    if (c.Length >= 4 && !line.StartsWith("#") && SafeName.IsMatch(c[0]) && SafeName.IsMatch(c[3])) r[c[0]] = new[] { c[1], c[2], c[3], c.Length > 4 && c[4].Length > 0 ? c[4] : c[0] };
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException) { }
            return r;
        }

        // ---- the player's remembered choice (Sam, 2026-12-05: every official mod by default; a changed choice is remembered) ----

        /// <summary>
        /// What the player chose last: Known are the ids the list offered then, Chosen the ones left ticked. Known null means no choice
        /// was ever saved, so every mod is wanted. A mod the list adds later is not in Known and is wanted until the player unticks it.
        /// </summary>
        public sealed class Pref
        {
            public string[] Known, Chosen;
        }

        /// <summary>Parses a comma-separated list of mod ids, or null when s is null.</summary>
        public static string[] SplitIds(string s)
        {
            return s == null ? null : s.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).ToArray();
        }

        /// <summary>The preference to save for a choice made over this list. A mod that needs a newer UCU wasn't offered, so it stays new.</summary>
        public static Pref PrefFor(IEnumerable<OfficialMod> index, IEnumerable<string> chosen, string ucuVersion)
        {
            var known = index.Where(m => RunsOn(m, ucuVersion)).Select(m => m.Id).ToArray();
            return new Pref { Known = known, Chosen = chosen.Where(id => known.Contains(id, StringComparer.OrdinalIgnoreCase)).ToArray() };
        }

        /// <summary>
        /// The mods an install or update puts in: with no saved choice, every listed mod that runs on this UCU; with one, the ticked
        /// ones plus any the list has added since. An install made before choices were saved keeps what it has (its record is the
        /// choice). Mods the install holds that the list no longer names stay while they are chosen.
        /// </summary>
        public static HashSet<string> Preferred(IList<OfficialMod> index, string ucuVersion, string[] known, string[] chosen, ICollection<string> recorded)
        {
            var want = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            recorded = recorded ?? new string[0];
            HashSet<string> k = known == null ? null : new HashSet<string>(known, StringComparer.OrdinalIgnoreCase);
            var c = new HashSet<string>(chosen ?? new string[0], StringComparer.OrdinalIgnoreCase);
            if (k == null && recorded.Count > 0)
            {
                k = new HashSet<string>(index.Select(m => m.Id), StringComparer.OrdinalIgnoreCase);
                c = new HashSet<string>(recorded, StringComparer.OrdinalIgnoreCase);
            }
            foreach (OfficialMod m in index)
                if (RunsOn(m, ucuVersion) && (k == null || !k.Contains(m.Id) || c.Contains(m.Id))) want.Add(m.Id);
            foreach (string id in recorded)
                if (!index.Any(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase)) && (k == null || c.Contains(id))) want.Add(id);
            return want;
        }

        // ---- mods the player hasn't been told of (Sam, 2026-12-21: "prompt the user to review them") ----

        /// <summary>
        /// The listed mods this player hasn't been told of, which count as told from here on. With no record, or a damaged one, the whole
        /// list is recorded and nothing is new. Ids stay on record when the list drops them, so a mod that returns isn't new. A record that
        /// can't be saved gives nothing, or every start would ask again.
        /// </summary>
        public static List<OfficialMod> TakeNew(LauncherSettings s, List<OfficialMod> index)
        {
            var none = new List<OfficialMod>();
            if (index == null || index.Count == 0) return none;
            string[] saved = SplitIds(s.OfficialSeen) ?? new string[0];
            var seen = new HashSet<string>(saved.Where(id => SafeName.IsMatch(id)), StringComparer.OrdinalIgnoreCase);
            bool whole = seen.Count > 0 && saved.All(id => SafeName.IsMatch(id));
            List<OfficialMod> fresh = index.Where(m => !seen.Contains(m.Id)).ToList();
            if (whole && fresh.Count == 0) return none;
            string before = s.OfficialSeen;
            s.OfficialSeen = string.Join(",", seen.Concat(fresh.Select(m => m.Id)));
            if (s.Save() != null)
            {
                s.OfficialSeen = before;
                return none;
            }
            return whole ? fresh : none;
        }

        /// <summary>The question about new mods, for every launcher window.</summary>
        public static string NewText(List<OfficialMod> fresh)
        {
            const int most = 8;
            var b = new StringBuilder(fresh.Count == 1 ? Texts.OfficialModsNewOfficialModIs : Texts.OfficialModsNewOfficialModsAre);
            foreach (OfficialMod m in fresh.Take(most)) b.Append("\n    ").Append(m.Name).Append(m.Author.Length > 0 ? Texts.SharedBy(author: m.Author) : "");
            if (fresh.Count > most) b.Append(Texts.OfficialModsAndMore(count: fresh.Count - most));
            return b.Append(Texts.OfficialModsReviewTheListTo).ToString();
        }

        /// <summary>
        /// The install or update's official mods. pending is the window's choice, applied as it is; null applies the saved choice
        /// (Preferred). save comes back with the choice to remember, or null when the list couldn't be read. The list is read once
        /// and handed back in readIndex. Never throws for a download or network problem: the line says what failed.
        /// </summary>
        public static string ApplyPreferred(string dest, ICollection<string> pending, Pref pref, List<OfficialMod> index, string ucuVersion, CancellationToken stop,
            out Pref save, out List<OfficialMod> readIndex)
        {
            save = null;
            readIndex = index;
            if (index == null)
            {
                try { index = ReadIndex(stop); }
                catch (Exception e) when (e is IOException || e is WebException || e is UnauthorizedAccessException || e is ArgumentException || e is InvalidOperationException)
                {
                    if (pending != null) return Apply(dest, pending, null, ucuVersion, stop);
                    return Texts.OfficialModsOfficialModsCouldntRead(reason: e.Message);
                }
                readIndex = index;
            }
            ICollection<string> wanted = pending ?? Preferred(index, ucuVersion, pref == null ? null : pref.Known, pref == null ? null : pref.Chosen, Recorded(dest).Keys);
            save = PrefFor(index, wanted, ucuVersion);
            return Apply(dest, wanted, index, ucuVersion, stop);
        }

        /// <summary>
        /// Makes the install hold exactly the wanted mods, at the list's versions: a missing or outdated one is downloaded, checked
        /// and unpacked; one no longer wanted is removed. index null reads the list. Returns one line for the install message,
        /// or null when there was nothing to do. Never throws for a download or file problem: the line says what failed.
        /// </summary>
        public static string Apply(string dest, ICollection<string> wanted, List<OfficialMod> index, string ucuVersion, CancellationToken stop)
        {
            return Apply(dest, wanted, ref index, ucuVersion, stop);
        }

        /// <summary>The same; index comes back as the list that was read, or null when it wasn't.</summary>
        public static string Apply(string dest, ICollection<string> wanted, ref List<OfficialMod> index, string ucuVersion, CancellationToken stop)
        {
            bool failed;
            return Apply(dest, wanted, ref index, ucuVersion, stop, out failed);
        }

        /// <summary>The same; failed says whether something couldn't be got or changed, which the returned line explains.</summary>
        public static string Apply(string dest, ICollection<string> wanted, ref List<OfficialMod> index, string ucuVersion, CancellationToken stop, out bool failed)
        {
            bool modTekFailed;
            string line = ApplyMods(dest, wanted, ref index, ucuVersion, stop, out failed);
            string modtek = ApplyModTek(dest, index as OfficialModList, stop, out modTekFailed);
            failed |= modTekFailed;
            if (line == null) return modtek;
            return modtek == null ? line : line + " " + modtek;
        }

        static string ApplyMods(string dest, ICollection<string> wanted, ref List<OfficialMod> index, string ucuVersion, CancellationToken stop, out bool anyFailed)
        {
            anyFailed = false;
            Dictionary<string, string[]> had = Recorded(dest);
            var want = new HashSet<string>(wanted ?? (ICollection<string>)had.Keys, StringComparer.OrdinalIgnoreCase);
            if (want.Count == 0 && had.Count == 0) return null;
            var keep = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            var added = new List<string>();
            var failed = new List<string>();
            var removed = new List<string>();
            var skipped = new List<string>();
            string store = StoreDir(dest);
            Dictionary<string, string> others = null;   // mod.json Name -> folder, of the mods in Mods that aren't ours
            if (want.Count > 0 && index == null)
            {
                try { index = ReadIndex(stop); }
                catch (Exception e) when (e is IOException || e is WebException || e is UnauthorizedAccessException || e is ArgumentException || e is InvalidOperationException)
                {
                    // Offline or unreadable: the mods already here stay as they are.
                    foreach (var kv in had) if (want.Contains(kv.Key)) keep[kv.Key] = kv.Value;
                    index = null;
                    failed.Add(Texts.OfficialModsTheList(reason: e.Message));
                }
            }
            foreach (string id in want)
            {
                if (index == null) break;
                OfficialMod m = index.FirstOrDefault(o => string.Equals(o.Id, id, StringComparison.OrdinalIgnoreCase));
                string[] old;
                had.TryGetValue(id, out old);
                if (m == null)
                {
                    // No longer listed: keep what is here; it can still be removed.
                    if (old != null) keep[id] = old;
                    else failed.Add(Texts.OfficialModsNotInTheList(id: id));
                    continue;
                }
                if (!RunsOn(m, ucuVersion))
                {
                    if (old != null) keep[id] = old;
                    failed.Add(Texts.OfficialModsNeedsUcu(name: m.Name, ucu: m.Ucu));
                    continue;
                }
                try
                {
                    // The pack's own copy of the same mod wins; checked every time, since a relink can bring one.
                    if (others == null) others = OtherModNames(ModsDir(dest), store);
                    byte[] zip = null;
                    string name = old != null && old[0] != Skipped && string.Equals(old[1], m.Sha256, StringComparison.OrdinalIgnoreCase) ? ModName(Path.Combine(store, old[2], "mod.json")) : null;
                    if (name == null) name = ModNameIn(zip = Fetch(m, stop), m.Folder);
                    string theirs;
                    if (name != null && others.TryGetValue(name, out theirs))
                    {
                        if (old != null && old[0] != Skipped && Directory.Exists(Path.Combine(store, old[2]))) Directory.Delete(Path.Combine(store, old[2]), true);
                        keep[id] = new[] { Skipped, m.Sha256.ToLowerInvariant(), m.Folder, m.Name.Replace('\t', ' ') };
                        skipped.Add(Texts.OfficialModsModsAlreadyHasIt(name: m.Name, theirs: theirs));
                        continue;
                    }
                    if (zip == null && Directory.Exists(Path.Combine(store, old[2])))
                    {
                        keep[id] = old;
                        continue;
                    }
                    Unpack(zip ?? Fetch(m, stop), m.Folder, store, old != null && old[0] != Skipped ? old[2] : null);
                    keep[id] = new[] { m.Version, m.Sha256.ToLowerInvariant(), m.Folder, m.Name.Replace('\t', ' ') };
                    added.Add(m.Name + " " + m.Version);
                }
                catch (Exception e) when (e is IOException || e is WebException || e is UnauthorizedAccessException || e is InvalidDataException || e is ArgumentException || e is NotSupportedException)
                {
                    if (old != null) keep[id] = old;
                    failed.Add(m.Name + " (" + e.Message + ")");
                }
            }
            foreach (var kv in had)
            {
                if (keep.ContainsKey(kv.Key) || want.Contains(kv.Key)) continue;
                try
                {
                    string dir = Path.Combine(store, kv.Value[2]);
                    if (Directory.Exists(dir)) Directory.Delete(dir, true);
                    removed.Add(kv.Value[3]);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    keep[kv.Key] = kv.Value;
                    failed.Add(Texts.OfficialModsRemoving(name: kv.Value[3], reason: e.Message));
                }
            }
            try { WriteRecord(dest, keep); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { failed.Add(Texts.OfficialModsTheRecord(reason: e.Message)); }
            var parts = new List<string>();
            if (added.Count > 0) parts.Add(Texts.OfficialModsInstalled(list: string.Join(", ", added)));
            if (removed.Count > 0) parts.Add(Texts.OfficialModsRemoved(list: string.Join(", ", removed)));
            if (skipped.Count > 0) parts.Add(Texts.OfficialModsSkipped(list: string.Join(", ", skipped)));
            anyFailed = failed.Count > 0;
            if (anyFailed) parts.Add(Texts.OfficialModsCouldntGet(list: string.Join("; ", failed)));
            if (parts.Count == 0) return null;
            return Texts.OfficialModsOfficialMods(list: string.Join("; ", parts));
        }

        // ---- the pack's mods ----

        static readonly Regex ModJsonName = new Regex("\"Name\"\\s*:\\s*\"([^\"]+)\"");

        /// <summary>mod.json's Name (ModTek's identity of a mod), or null. A regex, not a parser: mod.json files may carry comments.</summary>
        static string ModName(string modJson)
        {
            try { return File.Exists(modJson) ? NameOf(File.ReadAllText(modJson)) : null; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return null; }
        }

        static string NameOf(string text)
        {
            Match m = ModJsonName.Match(text ?? "");
            return m.Success ? m.Groups[1].Value.Trim() : null;
        }

        static string ModNameIn(byte[] zip, string folder)
        {
            using (var a = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read))
            {
                ZipArchiveEntry e = a.GetEntry(folder + "/mod.json");
                if (e == null) return null;
                using (var r = new StreamReader(e.Open())) return NameOf(r.ReadToEnd());
            }
        }

        /// <summary>
        /// The mods in Mods that aren't official ones, by mod.json Name: each folder and the folders one level below it (ModTek
        /// searches deeper, but packs keep mod.json near the top, and walking a 20 GB pack would take minutes). ModTek and the
        /// caches are left out.
        /// </summary>
        static Dictionary<string, string> OtherModNames(string mods, string store)
        {
            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!Directory.Exists(mods)) return names;
            foreach (string d in Directory.GetDirectories(mods))
            {
                string n = Path.GetFileName(d);
                if (string.Equals(Path.GetFullPath(d), Path.GetFullPath(store), StringComparison.OrdinalIgnoreCase) || n.StartsWith(".") || string.Equals(n, "ModTek", StringComparison.OrdinalIgnoreCase)) continue;
                string own = ModName(Path.Combine(d, "mod.json"));
                if (own != null) { names[own] = n; continue; }
                try
                {
                    foreach (string sub in Directory.GetDirectories(d))
                    {
                        string inner = ModName(Path.Combine(sub, "mod.json"));
                        if (inner != null) names[inner] = n + "\\" + Path.GetFileName(sub);
                    }
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            }
            return names;
        }

        // ---- ModTek ----

        /// <summary>The install's ModTek: "none", "ucu" (UCU's marked copy) or "theirs" (a pack's or the player's), with its version.</summary>
        public static string ModTekState(string dest, out string version, out string where)
        {
            string dir = Path.Combine(ModsDir(dest), "ModTek"), dll = Path.Combine(dir, "lib", "ModTek.dll");
            version = null;
            where = dir;
            if (!File.Exists(dll)) return "none";
            try { version = System.Diagnostics.FileVersionInfo.GetVersionInfo(dll).FileVersion; } catch (Exception e) when (e is IOException || e is ArgumentException) { }
            var info = new DirectoryInfo(dir);
            // A link (link-mods' junction, a symlink) is the pack's even if the pack happens to hold our marker.
            if ((info.Attributes & FileAttributes.ReparsePoint) != 0)
            {
#if NET
                where = info.LinkTarget ?? dir;
#else
                try { where = Installer.RealPath(dir) ?? dir; } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
#endif
                return "theirs";
            }
            string marker = Path.Combine(dir, ModTekMarker);
            if (!File.Exists(marker)) return "theirs";
            // UCU's copy is the version its marker names (what the list pinned), whatever the DLL's resource says.
            try
            {
                Match m = Regex.Match(File.ReadAllText(marker), @"^Stock ModTek (\S+),");
                if (m.Success) version = m.Groups[1].Value;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return "ucu";
        }

        /// <summary>
        /// Gives an install with official mods a ModTek when it has none, and keeps UCU's copy at the list's version. A pack's or
        /// the player's ModTek is never changed. UCU's copy is removed once no official mod is installed and Mods holds nothing
        /// else that could need it. Returns one line for the install message, or null.
        /// </summary>
        static string ApplyModTek(string dest, OfficialModList index, CancellationToken stop, out bool failed)
        {
            failed = false;
            // Unity 7 CoreCLR bundles UCU's ModTek fork in ModSupport\ModTek and installs it via Installer.ApplyMods; never
            // download stock ModTek 4.x over or into a Unity 7 install.
            if (File.Exists(Path.Combine(dest, "ModSupport", "ModTek", "lib", "ModTek.Preloader.dll"))) return null;
            bool any = Recorded(dest).Values.Any(v => v[0] != Skipped);
            string version, where;
            string state = ModTekState(dest, out version, out where);
            string dir = Path.Combine(ModsDir(dest), "ModTek");
            try
            {
                if (state == "theirs") return any ? Texts.OfficialModsOfficialModsUseThe(version: version ?? Texts.OfficialModsVersionUnknown, folder: where) : null;
                if (!any)
                {
                    if (state != "ucu") return null;
                    string mods = ModsDir(dest);
                    bool others = Directory.GetDirectories(mods).Any(d => { string n = Path.GetFileName(d); return !n.StartsWith(".") && n != "ModTek" && n != StoreName; });
                    if (others) return null;
                    Directory.Delete(dir, true);
                    return Texts.OfficialModsRemovedUcusModtekNo(version: version);
                }
                failed = index == null && state == "none";
                if (index == null) return state == "none" ? Texts.OfficialModsOfficialModsNeedModtek : null;
                if (index.ModTek == null) return state == "none" ? Texts.OfficialModsOfficialModsNeedModtekAnd : null;
                if (state == "ucu" && string.Equals(version, index.ModTek.Version, StringComparison.OrdinalIgnoreCase)) return null;
                UnpackModTek(Fetch(index.ModTek, stop), dir, index.ModTek);
                return Texts.OfficialModsInstalledModtekLgplIn(version: index.ModTek.Version, modTekMarker: ModTekMarker);
            }
            catch (Exception e) when (e is IOException || e is WebException || e is UnauthorizedAccessException || e is InvalidDataException || e is ArgumentException || e is NotSupportedException)
            {
                failed = true;
                return Texts.OfficialModsOfficialModsCouldntGet(reason: e.Message);
            }
        }

        /// <summary>
        /// Unpacks the Mods/ModTek folder of ModTek's release zip (or a zip whose top folder is ModTek) as Mods\ModTek, with the
        /// marker. Nothing outside it is taken: ModTek's zip also carries its Doorstop, which UCU replaces with its own.
        /// </summary>
        static void UnpackModTek(byte[] zip, string dir, OfficialMod mt)
        {
            string parent = Path.GetDirectoryName(dir);
            Directory.CreateDirectory(parent);
            string temp = Path.Combine(parent, ".incoming-ModTek");
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
            string root = Path.GetFullPath(temp) + Path.DirectorySeparatorChar;
            try
            {
                int n = 0;
                using (var a = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read))
                {
                    foreach (ZipArchiveEntry e in a.Entries)
                    {
                        string name = e.FullName.Replace('\\', '/');
                        string rel = name.StartsWith("Mods/ModTek/", StringComparison.OrdinalIgnoreCase) ? name.Substring(12)
                                   : name.StartsWith("ModTek/", StringComparison.OrdinalIgnoreCase) ? name.Substring(7) : null;
                        if (rel == null || rel.Length == 0) continue;
                        string target = Path.GetFullPath(Path.Combine(temp, rel.Replace('/', Path.DirectorySeparatorChar)));
                        if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(Texts.OfficialModsTheZipNamesA);
                        if (name.EndsWith("/")) { Directory.CreateDirectory(target); continue; }
                        Directory.CreateDirectory(Path.GetDirectoryName(target));
                        using (Stream s = e.Open())
                        using (var f = File.Create(target)) s.CopyTo(f);
                        n++;
                    }
                }
                if (!File.Exists(Path.Combine(temp, "lib", "ModTek.dll"))) throw new InvalidDataException(Texts.OfficialModsModteksZipHasNo);
                if (!File.Exists(Path.Combine(temp, "LICENSE"))) throw new InvalidDataException(Texts.OfficialModsModteksZipHasNoLicense);
                File.WriteAllText(Path.Combine(temp, ModTekMarker),
                    "Stock ModTek " + mt.Version + ", installed by the BattleTech UCU installer for official mods because no other ModTek was found." + Eol +
                    "ModTek is free software under the GNU Lesser General Public License 2.1: see LICENSE in this folder." + Eol +
                    "Source code: " + (mt.Description.Length > 0 ? mt.Description : "https://github.com/BattletechModders/ModTek") + Eol +
                    "Downloaded from: " + (mt.Url.StartsWith("http", StringComparison.Ordinal) ? mt.Url : Texts.OfficialModsTheOfficialModsRelease) + Eol +
                    "SHA-256 of the zip: " + mt.Sha256.ToLowerInvariant() + Eol +
                    "UCU updates or removes this copy only while this file is here. Link a mod pack and its own ModTek replaces it." + Eol);
                // Keep the player's ModTek settings across an update of UCU's copy, as InstallBundledModTek does.
                foreach (string keep in new[] { "config.json", "ModTekPreloader.config.json" })
                    if (File.Exists(Path.Combine(dir, keep))) File.Copy(Path.Combine(dir, keep), Path.Combine(temp, keep), true);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                Directory.Move(temp, dir);
            }
            finally
            {
                if (Directory.Exists(temp)) Directory.Delete(temp, true);
            }
        }

        static void WriteRecord(string dest, Dictionary<string, string[]> keep)
        {
            string p = Path.Combine(dest, RecordName);
            if (keep.Count == 0)
            {
                if (File.Exists(p)) File.Delete(p);
                string store = StoreDir(dest);
                if (Directory.Exists(store) && !Directory.EnumerateFileSystemEntries(store).Any()) Directory.Delete(store);
                return;
            }
            var b = new StringBuilder("# id\tversion\tsha256 of the zip\tfolder under Mods\\" + StoreName + " (version " + Skipped + ": not installed, the pack has it)\tname (written by the UCU installer)\r\n");
            foreach (var kv in keep.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase)) b.Append(kv.Key).Append('\t').Append(string.Join("\t", kv.Value)).Append("\r\n");
            File.WriteAllText(p + ".tmp", b.ToString());
            if (File.Exists(p)) File.Delete(p);
            File.Move(p + ".tmp", p);
        }

        /// <summary>The zip's bytes, refused unless their SHA-256 is the list's.</summary>
        static byte[] Fetch(OfficialMod m, CancellationToken stop)
        {
            byte[] zip = File.Exists(m.Url) ? File.ReadAllBytes(m.Url) : Get(m.Url, MaxZip, stop);
            using (var sha = Gate.NewSha())
                if (!string.Equals(Gate.Hex(sha.ComputeHash(zip)), m.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException(Texts.OfficialModsTheDownloadDoesntMatch);
            return zip;
        }

        /// <summary>
        /// Unpacks the zip's one top-level folder (which must be `folder` and hold mod.json) beside the store, then swaps it in for
        /// the old copy. Nothing in the store changes unless every entry unpacks.
        /// </summary>
        static void Unpack(byte[] zip, string folder, string store, string oldFolder)
        {
            Directory.CreateDirectory(store);
            string temp = Path.Combine(store, ".incoming-" + folder);
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
            string root = Path.GetFullPath(temp) + Path.DirectorySeparatorChar;
            try
            {
                using (var a = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read))
                {
                    foreach (ZipArchiveEntry e in a.Entries)
                    {
                        string name = e.FullName.Replace('\\', '/');
                        int slash = name.IndexOf('/');
                        if (slash <= 0 || !string.Equals(name.Substring(0, slash), folder, StringComparison.Ordinal))
                            throw new InvalidDataException(Texts.OfficialModsTheZipMustHold(folder: folder));
                        string target = Path.GetFullPath(Path.Combine(temp, name.Replace('/', Path.DirectorySeparatorChar)));
                        if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(Texts.OfficialModsTheZipNamesA);
                        if (name.EndsWith("/")) { Directory.CreateDirectory(target); continue; }
                        Directory.CreateDirectory(Path.GetDirectoryName(target));
                        using (Stream s = e.Open())
                        using (var f = File.Create(target)) s.CopyTo(f);
                    }
                }
                string unpacked = Path.Combine(temp, folder);
                if (!File.Exists(Path.Combine(unpacked, "mod.json"))) throw new InvalidDataException(Texts.OfficialModsTheZipHasNo(folder: folder));
                string dst = Path.Combine(store, folder);
                // A mod the player turned off (ModStates.cs) stays off across its update.
                string state = Path.Combine(store, oldFolder ?? folder, "modstate.json");
                if (File.Exists(state)) File.Copy(state, Path.Combine(unpacked, "modstate.json"), true);
                if (oldFolder != null && Directory.Exists(Path.Combine(store, oldFolder))) Directory.Delete(Path.Combine(store, oldFolder), true);
                if (Directory.Exists(dst)) Directory.Delete(dst, true);
                Directory.Move(unpacked, dst);
            }
            finally
            {
                if (Directory.Exists(temp)) Directory.Delete(temp, true);
            }
        }

        // ---- plumbing ----

        static byte[] Get(string url, long max, CancellationToken stop)
        {
            if (url == null) throw new IOException(Texts.OfficialModsTheReleaseHasNo(indexName: IndexName));
            var r = (HttpWebRequest)WebRequest.Create(url);
            r.UserAgent = Agent;
            r.Accept = url.Contains("api.github.com") ? "application/vnd.github+json" : "application/octet-stream";
            r.Timeout = 60000;
            r.ReadWriteTimeout = 60000;
            string host = new Uri(url).Host;
            try
            {
                using (var resp = (HttpWebResponse)r.GetResponse())
                using (Stream s = resp.GetResponseStream())
                {
                    if (resp.ContentLength > max) throw new IOException(Texts.OfficialModsTheDownloadIsLarger(size: max >> 20));
                    var ms = new MemoryStream();
                    var buf = new byte[81920];
                    int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0)
                    {
                        stop.ThrowIfCancellationRequested();
                        ms.Write(buf, 0, n);
                        if (ms.Length > max) throw new IOException(Texts.OfficialModsTheDownloadIsLarger(size: max >> 20));
                    }
                    return ms.ToArray();
                }
            }
            catch (WebException e)
            {
                var resp = e.Response as HttpWebResponse;
                if (resp == null) throw new IOException(Texts.SharedCantReach(host: host, reason: e.Message), e);
                string why = (int)resp.StatusCode + " " + resp.StatusDescription;
                resp.Close();
                throw new IOException(Texts.SharedAnswered(host: host, why: why));
            }
        }

        static object Json(byte[] b)
        {
            try { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(Encoding.UTF8.GetString(b).TrimStart('﻿')); }
            catch (ArgumentException) { throw new IOException(Texts.DownloadDidntReturnARelease(host: "GitHub")); }
        }

        static object Value(Dictionary<string, object> d, string key)
        {
            object v;
            return d.TryGetValue(key, out v) ? v : null;
        }

        static string Text(Dictionary<string, object> d, string key)
        {
            return Value(d, key) as string ?? "";
        }

        static IEnumerable<Dictionary<string, object>> Items(Dictionary<string, object> d, string key)
        {
            return (Value(d, key) as object[] ?? new object[0]).OfType<Dictionary<string, object>>();
        }
    }
}
