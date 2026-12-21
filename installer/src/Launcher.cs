// The launcher side of BattleTechUCUSetup.exe: what the window's Home, Mods, Settings and Tools tabs read and do for an
// installed copy. Installing and updating stay in Installer.cs; linking a mod pack stays in link-mods.ps1 (tools/mod-link),
// which this exe carries and runs with the folders and mode the player chose, so a replaced launcher brings its fixes to
// an existing install without a new release.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;

namespace ReleaseGate
{
    /// <summary>The launcher's own settings, per Windows user: %APPDATA%\BattleTechUCU\launcher.ini, key=value lines.</summary>
    public sealed class LauncherSettings
    {
        public const string D3D11 = "d3d11", D3D12 = "d3d12", D3D12NoJobs = "d3d12-nojobs", Vulkan = "vulkan";
        public const string DlssOff = "off", DlssDlaa = "dlaa";
        public string Install = "";             // the install the launcher last managed
        public string RetailFolder = "";        // the BATTLETECH folder the player last used for an install or update; changed only when the player changes it
        public string OfficialKnown;            // official mods: ids the list offered when the player's choice was saved (comma list); null = never saved, so all are wanted
        public string OfficialChosen = "";      // official mods: ids the player left ticked then (comma list)
        public bool CheckOnStart = true;        // look for a newer release when the window opens
        public bool CloseOnPlay = true;         // close the launcher once the game has started
        public string GraphicsApi = D3D12;      // d3d12 (DirectX 12 with split graphics jobs), d3d12-nojobs, d3d11 or vulkan (3.x only); a saved "default" reads as d3d12
        public bool ApiChosen;                  // the player picked GraphicsApi; false = it follows GraphicsCards.DefaultApi
        public int AiThinking = 30;             // the AI's influence-map think time per frame in ms: 30 (the default) or 20 (retail)
        public bool WeightedHitNumbers;         // false (the default): hit rolls match the chance shown; true: retail's hidden weighting (patch 255)
        public string Dlss = DlssOff;           // off (retail's TAA) or dlaa (NVIDIA DLAA in its place, RTX GPUs; patch 246)
        public string ExtraArgs = "";           // passed to BattleTech.exe after the launcher's own
        public bool PackCopy;                   // PackCopy and PackNoSaves: the form that adds a mod pack, as the player left it
        public bool PackNoSaves;
        public readonly List<ModPack> Packs = new List<ModPack>();      // the player's mod packs (ModPacks.cs)
        public string PackSelected;             // the id of the pack Play starts, "" for none; null = never chosen, so the linked one
        public bool CombatSavesEnabled = true;  // the UCU combat-save shim: on unless unticked; the install's marker files decide (DefaultCombatSaves)

        readonly bool _u7 = Gate.U7;            // the line these settings belong to

        /// <summary>Each line keeps its own settings: BattleTechUCU (2.x) and BattleTechUCU-U7 (3.x).</summary>
        public static string Folder { get { return FolderFor(Gate.U7); } }

        public static string FolderFor(bool unity7) { return BaseFolder + (unity7 ? "-U7" : ""); }

        static string BaseFolder
        {
#if UCU_LINUX
            // The XDG config folder (the Linux launcher, mac/MacLauncher.cs and MacWindow.cs).
            get { return Path.Combine(Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is string x && x.StartsWith("/") ? x : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config"), "BattleTechUCU"); }
#elif UCU_MAC
            // The macOS launcher (mac/MacLauncher.cs): ~/Library/Application Support, where a Mac app keeps its settings.
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support", "BattleTechUCU"); }
#else
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BattleTechUCU"); }
#endif
        }

        const string IniName = "launcher.ini";

        public static string FilePath { get { return Path.Combine(Folder, IniName); } }

        /// <summary>
        /// This line's settings. A line used for the first time starts from the other line's choices; the install they name is
        /// taken over only when it is this line's (macOS kept one file for both lines before 3.x's release).
        /// </summary>
        public static LauncherSettings Load()
        {
            string own = FilePath;
            LauncherSettings s;
            if (File.Exists(own))
            {
                s = Read(own);
                if (!Lines.Fits(s.Install)) s.Install = "";
                s.FollowCard(Gate.U7);
                return s;
            }
            s = Read(Path.Combine(FolderFor(!Gate.U7), IniName));
            if (Lines.Of(s.Install) != Lines.Current) s.Install = "";
            s.CombatSavesEnabled = true;        // a setting of one install, not a preference
            s.FollowCard(Gate.U7);
            return s;
        }

        void FollowCard(bool unity7)
        {
            if (!unity7 && GraphicsApi == Vulkan) ApiChosen = false;    // carried over from 3.x; 2.x has no Vulkan shaders
            if (!ApiChosen) GraphicsApi = GraphicsCards.DefaultApi(unity7);
        }

        /// <summary>A line's saved settings, to read: the defaults when it has none.</summary>
        public static LauncherSettings ForLine(int line)
        {
            LauncherSettings s = Read(Path.Combine(FolderFor(line == Lines.Three), IniName));
            s.FollowCard(line == Lines.Three);
            return s;
        }

        static LauncherSettings Read(string file)
        {
            var s = new LauncherSettings();
            try
            {
                if (!File.Exists(file)) return s;
                foreach (string line in File.ReadAllLines(file))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim(), v = line.Substring(eq + 1).Trim();
                    switch (k)
                    {
                        case "Install": s.Install = v; break;
                        case "RetailFolder": s.RetailFolder = v; break;
                        case "OfficialKnown": s.OfficialKnown = v; break;
                        case "OfficialChosen": s.OfficialChosen = v; break;
                        case "CheckOnStart": s.CheckOnStart = v != "0"; break;
                        case "CloseOnPlay": s.CloseOnPlay = v != "0"; break;
                        // d3d12 alone doesn't say whether the player picked it: launchers before ApiChosen saved it either way.
                        case "GraphicsApi":
                            s.GraphicsApi = v == D3D11 || v == D3D12NoJobs || v == Vulkan ? v : D3D12;
                            if (s.GraphicsApi != D3D12) s.ApiChosen = true;
                            break;
                        case "GraphicsApiChosen": if (v == "1") s.ApiChosen = true; break;
                        case "AiThinking": s.AiThinking = v == "20" ? 20 : 30; break;
                        case "WeightedHitNumbers": s.WeightedHitNumbers = v == "true"; break;
                        case "Dlss": s.Dlss = v == DlssDlaa ? DlssDlaa : DlssOff; break;
                        case "ExtraArgs": s.ExtraArgs = v; break;
                        case "PackCopy": s.PackCopy = v == "1"; break;
                        case "PackNoSaves": s.PackNoSaves = v == "1"; break;
                        case "Pack": ModPack pack = ModPack.FromLine(v); if (pack != null) s.Packs.Add(pack); break;
                        case "PackSelected": s.PackSelected = v; break;
                        case "CombatSavesEnabled": s.CombatSavesEnabled = v == "1"; break;
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            return s;
        }

        /// <summary>
        /// The BATTLETECH folder the player used last, when it still exists; else null (the caller searches the stores). A copy the
        /// player moved or uninstalled falls back to the search without forgetting it, so a drive that is only unplugged is found again.
        /// </summary>
        public static string SavedRetail()
        {
            try
            {
                string r = Load().RetailFolder;
                return !string.IsNullOrEmpty(r) && Directory.Exists(r) ? r : null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { return null; }
        }

        /// <summary>Null when saved, otherwise why not.</summary>
        public string Save()
        {
            var b = new StringBuilder();
            b.Append("Install=").Append(Install).Append("\r\n");
            b.Append("RetailFolder=").Append(RetailFolder ?? "").Append("\r\n");
            if (OfficialKnown != null)
            {
                b.Append("OfficialKnown=").Append(OfficialKnown).Append("\r\n");
                b.Append("OfficialChosen=").Append(OfficialChosen ?? "").Append("\r\n");
            }
            b.Append("CheckOnStart=").Append(CheckOnStart ? "1" : "0").Append("\r\n");
            b.Append("CloseOnPlay=").Append(CloseOnPlay ? "1" : "0").Append("\r\n");
            // A card's default is never saved as a choice, so it follows the card when the player changes it.
            bool cardDefault = !ApiChosen && GraphicsApi == GraphicsCards.DefaultApi(_u7);
            b.Append("GraphicsApi=").Append(cardDefault ? D3D12 : GraphicsApi).Append("\r\n");
            if (ApiChosen) b.Append("GraphicsApiChosen=1\r\n");
            b.Append("AiThinking=").Append(AiThinking).Append("\r\n");
            b.Append("WeightedHitNumbers=").Append(WeightedHitNumbers ? "true" : "false").Append("\r\n");
            if (!_u7) b.Append("Dlss=").Append(Dlss == DlssDlaa ? DlssDlaa : DlssOff).Append("\r\n");    // in 3.x it is the game's own option
            b.Append("ExtraArgs=").Append((ExtraArgs ?? "").Replace("\r", " ").Replace("\n", " ")).Append("\r\n");
            b.Append("PackCopy=").Append(PackCopy ? "1" : "0").Append("\r\n");
            b.Append("PackNoSaves=").Append(PackNoSaves ? "1" : "0").Append("\r\n");
            foreach (ModPack p in Packs) b.Append("Pack=").Append(p.ToLine()).Append("\r\n");
            if (PackSelected != null) b.Append("PackSelected=").Append(PackSelected).Append("\r\n");
            b.Append("CombatSavesEnabled=").Append(CombatSavesEnabled ? "1" : "0").Append("\r\n");
            try
            {
                Directory.CreateDirectory(FolderFor(_u7));
                File.WriteAllText(Path.Combine(FolderFor(_u7), IniName), b.ToString(), new UTF8Encoding(false));
                return null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return e.Message; }
        }

        /// <summary>The install a line's launcher last managed, when it is still there and still that line's; else null.</summary>
        public static string SavedInstall(int line)
        {
            string dir = Read(Path.Combine(FolderFor(line == Lines.Three), IniName)).Install;
            return Launcher.HasInstall(dir) && Lines.Of(dir) == line ? dir : null;
        }

        /// <summary>An install that is gone, or that became the other line's: the line's settings no longer name it.</summary>
        public static void Forget(int line, string dest)
        {
            string file = Path.Combine(FolderFor(line == Lines.Three), IniName);
            if (string.Equals(Read(file).Install.TrimEnd('\\', '/'), dest.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase)) SetKey(file, "Install", "");
        }

        // One key of a line's file, whichever line the window is on; the rest of the file stays as it is.
        static void SetKey(string file, string key, string value)
        {
            try
            {
                if (!File.Exists(file)) return;     // nothing saved for that line yet
                List<string> all = File.ReadAllLines(file).Where(l => !l.StartsWith(key + "=", StringComparison.Ordinal)).ToList();
                if (value.Length > 0) all.Insert(0, key + "=" + value);
                File.WriteAllText(file, string.Join("\r\n", all) + "\r\n", new UTF8Encoding(false));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }
    }

    /// <summary>The PC's graphics cards, and the Graphics API setting a player who never picked one gets on them.</summary>
    public static class GraphicsCards
    {
        // Public issue 113: with split graphics jobs on D3D12 single draws go missing for a frame, so the screen or parts of the UI
        // flicker. Seen in 3.x on an RTX 3080 and an RTX 3060 Laptop GPU, and in 2.x with DLAA on the RTX 40 series (issue 67); an
        // RTX 5090 doesn't show it. Desktop and laptop GeForce RTX 30 and 40 only: no report names any other card.
        static readonly System.Text.RegularExpressions.Regex Flickers = new System.Text.RegularExpressions.Regex(@"\bGeForce RTX (30|40)[5-9]0(?!\d)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);

        static string[] _names;

        public static bool FlickersWithJobs(string name) { return Flickers.IsMatch(name ?? ""); }

        /// <summary>The default for a line on the given cards. Any listed card counts: on a laptop the game may run on the second one.</summary>
        public static string DefaultApi(bool unity7, string[] names)
        {
            return unity7 && names.Any(FlickersWithJobs) ? LauncherSettings.D3D12NoJobs : LauncherSettings.D3D12;
        }

        public static string DefaultApi(bool unity7) { return unity7 ? DefaultApi(true, Names()) : LauncherSettings.D3D12; }

        /// <summary>The cards DXGI lists, the same list the game picks from; empty when it can't be read.</summary>
        public static string[] Names()
        {
            if (_names != null) return _names;
            var l = new List<string>();
#if !UCU_MAC && !UCU_LINUX
            try
            {
                Guid iid = typeof(IDXGIFactory).GUID;
                IDXGIFactory f;
                if (CreateDXGIFactory(ref iid, out f) >= 0)
                {
                    IDXGIAdapter a;
                    for (uint i = 0; i < 16 && f.EnumAdapters(i, out a) >= 0; i++)
                    {
                        AdapterDesc d;
                        if (a.GetDesc(out d) >= 0) l.Add(d.Description);
                        Marshal.ReleaseComObject(a);
                    }
                    Marshal.ReleaseComObject(f);
                }
            }
            catch (Exception e) when (e is COMException || e is DllNotFoundException || e is EntryPointNotFoundException || e is InvalidCastException) { }
#endif
            return _names = l.ToArray();
        }

#if !UCU_MAC && !UCU_LINUX
        [DllImport("dxgi.dll")]
        static extern int CreateDXGIFactory(ref Guid riid, out IDXGIFactory factory);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct AdapterDesc
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
            public uint VendorId, DeviceId, SubSysId, Revision;
            public UIntPtr DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
            public long Luid;
        }

        // Only the methods up to the one called are declared; the unused ones hold their places in the vtable.
        [ComImport, Guid("7b7166ec-21c7-44ae-b21a-c9ae321ae369"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDXGIFactory
        {
            void SetPrivateData(); void SetPrivateDataInterface(); void GetPrivateData(); void GetParent();
            [PreserveSig] int EnumAdapters(uint index, out IDXGIAdapter adapter);
        }

        [ComImport, Guid("2411e7e1-12ac-4ccf-bd14-9798e8534dc0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDXGIAdapter
        {
            void SetPrivateData(); void SetPrivateDataInterface(); void GetPrivateData(); void GetParent();
            void EnumOutputs();
            [PreserveSig] int GetDesc(out AdapterDesc desc);
        }
#endif
    }

    /// <summary>How the install's mod pack is linked: .mod-link.json, which link-mods.ps1 writes. Null fields when unknown.</summary>
    public sealed class PackLink
    {
        public string Source;
        public bool Junction;
        public bool Saves;
        public bool Incomplete;                 // the link started and hasn't finished
        public string LinkedAt;
        public string ModTek;                   // ModTek.dll's file version when linked; null in markers from before it was recorded
        public string[] Skipped = new string[0];
        public string[] Injectors = new string[0];   // the pack's files in UCU's Mods\ModTek\Injectors
    }

    public static class Launcher
    {
        /// <summary>The name the launcher keeps in an install folder: a copy of this exe, outside the install record.</summary>
        public const string FileName = "BattleTech UCU Launcher.exe";
        /// <summary>The launcher copy's name in a 3.x install from the two-line launcher; updated if present so old shortcuts keep working.</summary>
        public const string LegacyU7FileName = "BattleTech UCU Unity 7 Launcher.exe";
        public const string LinkMarker = ".mod-link.json";
        /// <summary>The marker's name before the rename (2026-12-09); link-mods.ps1 moves it to LinkMarker when it runs.</summary>
        public const string LegacyLinkMarker = ".bta-link.json";
        public const string LinkScript = "link-mods.ps1";
        public const string PackBta = "bta", PackRogueTech = "roguetech", PackBex = "bex", PackHyades = "hyadesrim";
        public const string IssuesPage = "https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/new/choose";
        public const string ReleasesPage = "https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/releases";

        /// <summary>True for an install of the line this launcher shows: a folder this installer filled that isn't the other line's.</summary>
        public static bool IsInstall(string dir) { return HasInstall(dir) && Lines.Fits(dir); }

        /// <summary>True for a folder this installer filled, of either line: BattleTech.exe and the install record.</summary>
        public static bool HasInstall(string dir)
        {
#if UCU_LINUX
            try { return !string.IsNullOrEmpty(dir) && Directory.Exists(Path.Combine(dir, "BattleTech_Data")) && File.Exists(Path.Combine(dir, Installer.RecordName)); }
#elif UCU_MAC
            try { return !string.IsNullOrEmpty(dir) && Directory.Exists(Path.Combine(dir, "BattleTech.app")) && File.Exists(Path.Combine(dir, Installer.RecordName)); }
#else
            try { return !string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, "BattleTech.exe")) && File.Exists(Path.Combine(dir, Installer.RecordName)); }
#endif
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is IOException) { return false; }
        }

        /// <summary>The install of either line this exe sits in (the launcher copy, or an installer saved into the folder), or null.</summary>
        public static string InstallBeside()
        {
            string dir = Installer.PackageFolder.TrimEnd('\\');
            return HasInstall(dir) ? dir : null;
        }

        /// <summary>The installed port version (for example 2.1.4-2B), or null when it can't be read. Reads resources.assets, so call it off the UI thread.</summary>
        public static string InstalledVersion(string dest)
        {
#if UCU_MAC
            // A Mac player's version is its build-label.txt beside BattleTech.app (the build writes it), else the one in the app's
            // data folder: what the Release Manager's Mac package tab reads (MacTabs.cs).
            try
            {
#if UCU_LINUX
                foreach (string f in new[] { Path.Combine(dest, "build-label.txt"), Path.Combine(dest, "BattleTech_Data", "build-label.txt") })
#else
                foreach (string f in new[] { Path.Combine(dest, "build-label.txt"), Path.Combine(dest, "BattleTech.app", "Contents", "Resources", "Data", "build-label.txt") })
#endif
                    if (File.Exists(f))
                    {
                        string v = File.ReadAllText(f).Trim();
                        if (v.Length > 0) return v;
                    }
                return null;
            }
#else
            try { return PlayerVersion.WithFileLabel(dest, PlayerVersion.DetectVersion(dest)); }
#endif
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return null; }
        }

        /// <summary>Release tags are v&lt;version&gt;; the game reports &lt;version&gt;.</summary>
        public static string Bare(string version)
        {
            string v = (version ?? "").Trim();
            return v.StartsWith("v", StringComparison.OrdinalIgnoreCase) && v.Length > 1 && char.IsDigit(v[1]) ? v.Substring(1) : v;
        }

        public static bool SameVersion(string a, string b)
        {
            return a != null && b != null && string.Equals(Bare(a), Bare(b), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Release pages are shown on the main repository, which carries the notes; the data repository's copy has only files.</summary>
        public static string NotesPage(ReleaseSummary r)
        {
            if (r == null) return ReleasesPage;
            return ReleasesPage + "/tag/" + Uri.EscapeDataString(r.Version);
        }

        // ---- the game ----

        /// <summary>BattleTech.exe processes started from this install.</summary>
        public static bool GameRunning(string dest)
        {
            string exe;
            try { exe = Path.GetFullPath(Path.Combine(dest, "BattleTech.exe")); }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is PathTooLongException) { return false; }
            foreach (Process p in Process.GetProcessesByName("BattleTech"))
            {
                try
                {
                    if (string.Equals(p.MainModule.FileName, exe, StringComparison.OrdinalIgnoreCase)) return true;
                }
                catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is InvalidOperationException || e is NotSupportedException) { }
                finally { p.Dispose(); }
            }
            return false;
        }

        /// <summary>The command line the launcher starts BattleTech.exe with.</summary>
        public static string GameArguments(LauncherSettings s)
        {
            var l = new List<string>();
            string extra = (s.ExtraArgs ?? "").Trim();
            // The 2.x build itself ships on D3D11 with graphics jobs off; the launcher's default starts D3D12 with split jobs (the maintainer,
            // 2026-11-30), without them in 3.x on the cards that flicker (GraphicsCards). 3.x ships the shaders of both, and Vulkan's since 3.1.2; a -force-d3d11 kept in its Extra launch options from before the setting still wins.
            if (!Gate.U7 || extra.IndexOf("-force-d3d11", StringComparison.OrdinalIgnoreCase) < 0)
                l.Add(s.GraphicsApi == LauncherSettings.D3D11 ? "-force-d3d11"
                    : s.GraphicsApi == LauncherSettings.Vulkan ? "-force-vulkan"
                    : s.GraphicsApi == LauncherSettings.D3D12NoJobs ? "-force-d3d12 -force-gfx-jobs off" : "-force-d3d12 -force-gfx-jobs split");
            // The game reads ai-thinking=20 or 30 (BattleTech-Unity6 patch 226); anything else is 20 there.
            l.Add("-ai-thinking=" + (s.AiThinking == 20 ? 20 : 30));
            // The game reads use-weighted-hit-numbers=true or false (BattleTech-Unity6 patch 255); anything else is true there.
            l.Add("-use-weighted-hit-numbers=" + (s.WeightedHitNumbers ? "true" : "false"));
            // The game reads dlss=dlaa (BattleTech-Unity6 patch 246) and falls back to its own TAA wherever DLSS can't run.
            // 3.x has it as its own Video > Upscaling option instead.
            if (!Gate.U7 && s.Dlss == LauncherSettings.DlssDlaa) l.Add("-dlss=dlaa");
            if (extra.Length > 0) l.Add(extra);
            return string.Join(" ", l);
        }

        /// <summary>False for an install whose version is known and older than the first one with Vulkan shaders (3.1.2).</summary>
        public static bool HasVulkan(string installedVersion)
        {
            Version v;
            return installedVersion == null || !Version.TryParse(Bare(installedVersion).Split('-')[0], out v) || v >= new Version(3, 1, 2);
        }

        public static Process StartGame(string dest, LauncherSettings s)
        {
            DefaultCombatSaves(dest);
#if !UCU_MAC && !UCU_LINUX
            PreferNativeLoader(dest);
#endif
            return Process.Start(new ProcessStartInfo(Path.Combine(dest, "BattleTech.exe"), GameArguments(s)) { WorkingDirectory = dest, UseShellExecute = false });
        }

        public static string CombatSavesMarkerPath(string dest)
        {
            return Path.Combine(dest, "Mods", ".port", "bta-combat-saves.on");
        }

        /// <summary>The text under the option, on every system (Sam, 2026-12-21).</summary>
        public const string CombatSavesAbout = "Modpacks disable combat saves because the original save system was challenging for mods to support and many mods stopped doing so. UCU adds adapters to each of these mods to make combat saves safe again. We recommend enabling this option; even if you find a problem, your out-of-combat saves don't change so the risk is low!";

        public static bool CombatSavesEnabled(string dest)
        {
            return File.Exists(CombatSavesMarkerPath(dest));
        }

        /// <summary>The player unticked in-mission saves for this install. Without this file they are on (DefaultCombatSaves).</summary>
        public static string CombatSavesOffPath(string dest)
        {
            return Path.Combine(dest, "Mods", ".port", "bta-combat-saves.off");
        }

        /// <summary>
        /// In-mission saves are on by default: puts the marker into an install with mod support where the player hasn't unticked
        /// them. Null when nothing was needed or it worked, otherwise the reason it failed.
        /// </summary>
        public static string DefaultCombatSaves(string dest)
        {
            if (!HasInstall(dest) || !Directory.Exists(Path.Combine(dest, "ModSupport")) || !Installer.ModsWanted(dest)
                || CombatSavesEnabled(dest) || File.Exists(CombatSavesOffPath(dest))) return null;
            return SetCombatSavesEnabled(dest, true);
        }

        /// <summary>The player's choice: creates or removes the game's marker, and keeps an off choice. Null on success, otherwise why it failed.</summary>
        public static string SetCombatSavesEnabled(string dest, bool enabled)
        {
            string marker = CombatSavesMarkerPath(dest), off = CombatSavesOffPath(dest);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(marker));
                if (enabled)
                {
                    if (File.Exists(off)) File.Delete(off);
                    using (new FileStream(marker, FileMode.CreateNew, FileAccess.Write, FileShare.Read)) { }
                }
                else
                {
                    File.WriteAllText(off, "");
                    if (File.Exists(marker)) File.Delete(marker);
                }
                return null;
            }
            catch (IOException e)
            {
                if (enabled && File.Exists(marker)) return null; // another launcher instance created the marker
                return e.Message;
            }
            catch (Exception e) when (e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException || e is PathTooLongException)
            {
                return e.Message;
            }
        }

#if !UCU_MAC && !UCU_LINUX
        // ---- Wine and Proton (public issue 118) ----

        [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
        [DllImport("kernel32", CharSet = CharSet.Ansi, ExactSpelling = true)] static extern IntPtr GetProcAddress(IntPtr module, string name);
        [DllImport("kernel32")] static extern IntPtr GetProcessHeap();
        [DllImport("kernel32")] static extern bool HeapFree(IntPtr heap, uint flags, IntPtr memory);
        // Exported by Wine's kernel32 only. The host's paths are UTF-8.
        [DllImport("kernel32", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr wine_get_unix_file_name([MarshalAs(UnmanagedType.LPWStr)] string dos);
        [DllImport("kernel32", CallingConvention = CallingConvention.Cdecl)] static extern IntPtr wine_get_dos_file_name(byte[] unix);

        /// <summary>True when this Windows launcher runs under Wine or Proton.</summary>
        public static bool UnderWine { get { return GetProcAddress(GetModuleHandle("ntdll.dll"), "wine_get_version") != IntPtr.Zero; } }

        /// <summary>The host's path for a Windows one, under Wine only.</summary>
        public static string UnixPath(string dos)
        {
            IntPtr p = wine_get_unix_file_name(dos);
            if (p == IntPtr.Zero) throw new IOException("Wine has no Linux path for " + dos);
            try
            {
                int n = 0;
                while (Marshal.ReadByte(p, n) != 0) n++;
                var b = new byte[n];
                Marshal.Copy(p, b, 0, n);
                return Encoding.UTF8.GetString(b);
            }
            finally { HeapFree(GetProcessHeap(), 0, p); }
        }

        /// <summary>The Windows path for a host one, under Wine only; null when Wine has none.</summary>
        public static string DosPath(string unix)
        {
            IntPtr p = wine_get_dos_file_name(Encoding.UTF8.GetBytes(unix + "\0"));
            if (p == IntPtr.Zero) return null;
            try { return Marshal.PtrToStringUni(p); }
            finally { HeapFree(GetProcessHeap(), 0, p); }
        }

        /// <summary>
        /// Wine loads its own winhttp.dll in place of the mod loader unless told otherwise. Says so for BattleTech.exe in this
        /// prefix, as WINEDLLOVERRIDES="winhttp=n,b" in the Steam launch options would; that option, when set, still wins.
        /// </summary>
        public static void PreferNativeLoader(string dest)
        {
            if (!UnderWine || !File.Exists(Path.Combine(dest, "winhttp.dll"))) return;
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Wine\AppDefaults\BattleTech.exe\DllOverrides"))
                    key.SetValue("winhttp", "native,builtin");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException) { }
        }
#endif

        // ---- mod packs ----

        /// <summary>
        /// The pack's mods folder: folder\Mods for a pack install, or the folder itself when it is a Mods folder (a pack kept
        /// beside retail's own, such as BATTLETECH\Mods_HyadesRim). Null when neither holds ModTek v4 and the folder has no
        /// ucu-pack.json beside a Mods folder (../docs/mod-packs.md). What link-mods.ps1 accepts (Pack-Mods). On a Mac an install's Mods is inside BattleTech.app.
        /// </summary>
        public static string PackMods(string folder)
        {
            try
            {
                if (string.IsNullOrEmpty(folder)) return null;
#if UCU_MAC
                foreach (string m in new[] { Path.Combine(folder, "BattleTech.app", "Contents", "Resources", "Mods"), Path.Combine(folder, "Mods"), folder })
#else
                foreach (string m in new[] { Path.Combine(folder, "Mods"), folder })
#endif
                    if (File.Exists(Path.Combine(m, "ModTek", "lib", "ModTek.Preloader.dll"))) return m;
                if (File.Exists(Path.Combine(folder, ModPacks.InfoName)) && Directory.Exists(Path.Combine(folder, "Mods"))) return Path.Combine(folder, "Mods");
            }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is IOException) { }
            return null;
        }

        public static bool IsModTekPack(string folder)
        {
            return PackMods(folder) != null;
        }

        public static string PackName(string kind)
        {
            return kind == PackRogueTech ? "RogueTech" : kind == PackBex ? "BEX:T" : kind == PackHyades ? "Hyades Rim" : "BTA";
        }

        /// <summary>A guess at which pack a folder holds, from its name and its Mods folders; for display only.</summary>
        public static string GuessPack(string folder)
        {
            try
            {
                var names = new List<string> { Path.GetFileName((folder ?? "").TrimEnd('\\')) };
                string mods = PackMods(folder) ?? Path.Combine(folder, "Mods");
                if (Directory.Exists(mods)) names.AddRange(Directory.GetDirectories(mods).Select(Path.GetFileName));
                // Hyades Rim's own mod folder is "HyadesRim"; no BTA or BEX:T install has one (checked 2026-11-23).
                if (names.Any(n => string.Equals(n, "HyadesRim", StringComparison.OrdinalIgnoreCase))) return PackHyades;
                // BEX:T before BTA: it ships "BTAdditionalDificultyOptions", which the BTA test below matches. BTA ships no
                // BT_Extended* or *BEX* folder (a 116-mod BTA install, checked 2026-11-22).
                if (names.Any(n => n.StartsWith("BT_Extended", StringComparison.OrdinalIgnoreCase) || n.IndexOf("BEX", StringComparison.Ordinal) >= 0)) return PackBex;
                // BTA before RogueTech: it ships a "RogueTechPerfFix" mod, so a RogueTech-first test called every BTA install RogueTech (issue 25).
                if (names.Any(n => n.IndexOf("BT Advanced", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("BTA", StringComparison.Ordinal) >= 0 || n.IndexOf("BattleTech Advanced", StringComparison.OrdinalIgnoreCase) >= 0)) return PackBta;
                if (names.Any(n => n.IndexOf("RogueTech", StringComparison.OrdinalIgnoreCase) >= 0)) return PackRogueTech;
            }
            catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is IOException || e is UnauthorizedAccessException) { }
            return null;
        }

        public static PackLink ReadLink(string dest)
        {
            try
            {
                string path = Path.Combine(dest, LinkMarker);
                if (!File.Exists(path)) path = Path.Combine(dest, LegacyLinkMarker);
                if (!File.Exists(path)) return null;
                var d = new JavaScriptSerializer().DeserializeObject(File.ReadAllText(path)) as Dictionary<string, object>;
                var l = new PackLink();
                if (d == null) return l;
                object v;
                if (d.TryGetValue("source", out v)) l.Source = v as string;
#if !UCU_MAC && !UCU_LINUX
                // link-mods.sh, run under Proton, records the host's path.
                if (l.Source != null && l.Source.StartsWith("/", StringComparison.Ordinal) && UnderWine) l.Source = DosPath(l.Source) ?? l.Source;
#endif
                if (d.TryGetValue("linkedAt", out v)) l.LinkedAt = v as string;
                // Markers from before junction mode have no "junction" field: those were copy runs (link-mods.ps1).
                l.Junction = d.TryGetValue("junction", out v) && true.Equals(v);
                l.Saves = !d.TryGetValue("saves", out v) || !false.Equals(v);
                l.Incomplete = d.TryGetValue("incomplete", out v) && true.Equals(v);
                if (d.TryGetValue("modtek", out v)) l.ModTek = v as string;
                if (d.TryGetValue("skipped", out v)) l.Skipped = Strings(v);
                if (d.TryGetValue("injectors", out v)) l.Injectors = Strings(v);
                return l;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is InvalidOperationException) { return new PackLink(); }
        }

        // ConvertTo-Json writes a list of one as a string.
        static string[] Strings(object v) { return v is object[] ? ((object[])v).OfType<string>().ToArray() : v is string ? new[] { (string)v } : new string[0]; }

        /// <summary>True when the install's ModSupport folder holds what link-mods.ps1 places: the loader (winhttp.dll) and its
        /// config, Doorstop's (Unity 6, and Unity 7 up to 3.0.0-16A) or BattleHinge's (Unity 7).</summary>
        public static bool CanLink(string dest)
        {
            string support = Path.Combine(dest, "ModSupport");
            return File.Exists(Path.Combine(support, "winhttp.dll"))
                && new[] { "battlehinge_config.ini", "doorstop_config.ini" }.Any(f => File.Exists(Path.Combine(support, f)));
        }

        /// <summary>Writes this exe's own link-mods.ps1 (an embedded resource) to a temp folder and returns its path.</summary>
        static string WriteLinkScript()
        {
            string dir = Path.Combine(Path.GetTempPath(), "BattleTechUCU");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, LinkScript);
            using (Stream s = typeof(Launcher).Assembly.GetManifestResourceStream(LinkScript))
            using (var f = File.Create(path))
                s.CopyTo(f);
            return path;
        }

        static readonly string[] CacheDirs = { ".modtek", ".port" };

        static string ModTekVersion(string mods)
        {
            string dll = Path.Combine(mods, "ModTek", "lib", "ModTek.dll");
            return File.Exists(dll) ? FileVersionInfo.GetVersionInfo(dll).FileVersion : null;
        }

        static bool SameBytes(string a, string b)
        {
            if (new FileInfo(a).Length != new FileInfo(b).Length) return false;
            using (var sha = System.Security.Cryptography.SHA256.Create())
            using (FileStream fa = File.OpenRead(a), fb = File.OpenRead(b))
                return sha.ComputeHash(fa).SequenceEqual(sha.ComputeHash(fb));
        }

        /// <summary>
        /// What has changed since the install's mod pack was linked, for Play: the pack moved, the pack updated (mods added or
        /// removed, another ModTek), or a UCU update brought loader files the root doesn't have yet. Empty when nothing is
        /// linked or everything is in place; each line is for the player. Only file stats and three small hashes. Pack checks
        /// are for junction links only: a copy keeps its own mods and ModTek, so a pack update doesn't reach it.
        /// </summary>
        public static List<string> LinkProblems(string dest)
        {
            var bad = new List<string>();
            PackLink link = ReadLink(dest);
            if (link == null) return bad;
            try
            {
                string mods = Path.Combine(dest, "Mods");
                string support = Path.Combine(dest, "ModSupport");
                bool bundledModTek = File.Exists(Path.Combine(support, "ModTek", "lib", "ModTek.Preloader.dll"));
                string ucuModTek = Path.Combine(mods, "ModTek");
                if (!File.Exists(Path.Combine(ucuModTek, "lib", "ModTek.Preloader.dll")))
                    bad.Add(link.Junction && !bundledModTek ? "ModTek can't be reached through the link: the mod pack may have been moved, renamed or uninstalled" : "Mods\\ModTek is missing");
                else if (bundledModTek && (File.GetAttributes(ucuModTek) & FileAttributes.ReparsePoint) != 0)
                    bad.Add("Mods\\ModTek is linked to the pack's ModTek instead of UCU's ModTek");
                // The release's own loader files: the installer updates ModSupport but leaves the root's copies alone.
                foreach (string f in Installer.LoaderFiles(support))
                {
                    string mine = Path.Combine(dest, f), want = Path.Combine(support, f);
                    if (!File.Exists(want)) continue;   // a release with no ModSupport folder: the script used its own payload
                    if (!File.Exists(mine)) bad.Add(f + " is missing");
                    else if (!SameBytes(mine, want)) bad.Add(f + " isn't this UCU version's (it differs from ModSupport\\" + f + ")");
                }
                if (!link.Junction || string.IsNullOrEmpty(link.Source)) return bad;
                string pack = PackMods(link.Source);
                if (pack == null)
                {
                    bad.Add(link.Source + " no longer holds a ModTek pack");
                    return bad;
                }
                // What link-mods.ps1 links: every folder of the pack's Mods but the caches and the mods the player skipped.
                var packNames = new HashSet<string>(Directory.GetDirectories(pack).Select(Path.GetFileName)
                    .Where(n => !CacheDirs.Contains(n, StringComparer.OrdinalIgnoreCase) && !link.Skipped.Contains(n, StringComparer.OrdinalIgnoreCase)
                        && (!bundledModTek || !string.Equals(n, "ModTek", StringComparison.OrdinalIgnoreCase))), StringComparer.OrdinalIgnoreCase);
                var have = Directory.Exists(mods) ? Directory.GetDirectories(mods) : new string[0];
                var haveNames = new HashSet<string>(have.Select(Path.GetFileName), StringComparer.OrdinalIgnoreCase);
                List<string> added = packNames.Where(n => !haveNames.Contains(n)).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
                // A junction whose mod the pack no longer has points at nothing; a real folder is a local override and stays.
                List<string> gone = have.Where(d => (File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0 && !packNames.Contains(Path.GetFileName(d)))
                    .Select(Path.GetFileName).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
                if (added.Count > 0) bad.Add(added.Count + " mod(s) in the pack aren't linked: " + string.Join(", ", added.Take(5)) + (added.Count > 5 ? ", ..." : ""));
                if (gone.Count > 0) bad.Add(gone.Count + " linked mod(s) are gone from the pack: " + string.Join(", ", gone.Take(5)) + (gone.Count > 5 ? ", ..." : ""));
                if (!bundledModTek)
                {
                    string now = ModTekVersion(pack);
                    if (link.ModTek != null && now != null && now != link.ModTek) bad.Add("the pack's ModTek changed from " + link.ModTek + " to " + now);
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                bad.Add("the linked mods couldn't be checked: " + e.Message);
            }
            return bad;
        }

        /// <summary>Single-quoted for PowerShell: a quote inside is doubled.</summary>
        static string Ps(string s) { return "'" + s.Replace("'", "''") + "'"; }

        /// <summary>
        /// The command that runs this exe's link-mods.ps1 on the install, for the link window. Mech Painter is left to ModPacks.Switch.
        /// The script makes every check itself (game running, NTFS, free space, a Mods folder it didn't make).
        /// </summary>
        public static ProcessStartInfo LinkCommand(string dest, ModPack pack, bool saves)
        {
            string script = WriteLinkScript();
            // UTF-8 for the pipe the window reads: the console's own code page can't carry every folder name.
            const string before = "[Console]::OutputEncoding = [Text.Encoding]::UTF8; & ", after = "; exit $LASTEXITCODE", options = "-NoProfile -NonInteractive";
            var cmd = new StringBuilder(before).Append(Ps(script)).Append(" -Ucu ").Append(Ps(dest.TrimEnd('\\'))).Append(" -Bta ").Append(Ps(pack.Folder.TrimEnd('\\')))
                .Append(" -PackName ").Append(Ps(pack.Name)).Append(" -NoPaint");
            if (pack.Copy) cmd.Append(" -Copy");
            if (!saves) cmd.Append(" -NoSaves");
            cmd.Append(after);
            string ps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe");
            return new ProcessStartInfo(ps, options + " -ExecutionPolicy Bypass -Command \"" + cmd.ToString().Replace("\"", "\\\"") + "\"") { WorkingDirectory = dest, UseShellExecute = false };
        }

        // ---- the launcher copy and shortcuts ----

        public static string CopyPath(string dest) { return Path.Combine(dest, FileName); }

        /// <summary>
        /// Keeps a copy of this exe in the install as the launcher, so the player has one place to start from after the
        /// download is gone. Not in the install record: an update leaves it alone, and the launcher refreshes it.
        /// A 3.x install from the two-line launcher also updates its old launcher copy, so old shortcuts open this one.
        /// Null when it is in place, otherwise why not.
        /// </summary>
        public static string PlaceCopy(string dest)
        {
            string problem = PlaceCopy(dest, CopyPath(dest));
            if (Gate.U7)
            {
                string legacy = Path.Combine(dest, LegacyU7FileName);
                if (File.Exists(legacy)) problem = problem ?? PlaceCopy(dest, legacy);
            }
            return problem;
        }

        static string PlaceCopy(string dest, string target)
        {
            string self = Assembly.GetExecutingAssembly().Location;
            try
            {
                if (string.Equals(Path.GetFullPath(self), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase)) return null;
                if (File.Exists(target) && Same(self, target)) return null;
                // A running launcher copy can't be overwritten, but it can be renamed out of the way.
                string old = target + ".old";
                if (File.Exists(old)) try { File.Delete(old); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                if (File.Exists(target)) File.Move(target, old);
                File.Copy(self, target);
                return null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                return "The launcher couldn't be copied into the install: " + e.Message;
            }
        }

        /// <summary>
        /// Replaces this exe with a newer one (Remote.NewerLauncher). A running exe can't be overwritten, so it is renamed to
        /// .old first, and renamed back if the new one can't take its place. Throws IOException or UnauthorizedAccessException.
        /// </summary>
        public static void ReplaceSelf(byte[] exe)
        {
            string self = Assembly.GetExecutingAssembly().Location, fresh = self + ".new", old = self + ".old";
            try
            {
                File.WriteAllBytes(fresh, exe);
                if (File.Exists(old)) File.Delete(old);
                File.Move(self, old);
                try { File.Move(fresh, self); }
                catch
                {
                    File.Move(old, self);
                    throw;
                }
            }
            catch
            {
                try { File.Delete(fresh); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
                throw;
            }
        }

        internal static bool Same(string a, string b)
        {
            var fa = new FileInfo(a);
            var fb = new FileInfo(b);
            return fa.Length == fb.Length && File.ReadAllBytes(a).SequenceEqual(File.ReadAllBytes(b));
        }

        /// <summary>Writes a .lnk through the Windows Script Host's shell object. Null when written, otherwise why not.</summary>
        public static string Shortcut(string lnk, string target, string arguments, string workDir, string description)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null) return "Windows Script Host isn't available, so no shortcut could be made.";
                object shell = Activator.CreateInstance(t);
                try
                {
                    object link = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                    Type lt = link.GetType();
                    lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { target });
                    lt.InvokeMember("Arguments", BindingFlags.SetProperty, null, link, new object[] { arguments ?? "" });
                    lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { workDir });
                    lt.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { description });
                    lt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, new object[] { target + ",0" });
                    lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
                    System.Runtime.InteropServices.Marshal.FinalReleaseComObject(link);
                }
                finally { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell); }
                return null;
            }
            catch (Exception e) when (e is TargetInvocationException || e is System.Runtime.InteropServices.COMException || e is UnauthorizedAccessException || e is IOException)
            {
                return "The shortcut couldn't be made: " + (e.InnerException ?? e).Message;
            }
        }

        /// <summary>The name of a shortcut to the launcher, without .lnk.</summary>
        public const string ShortcutName = "BattleTech UCU";

        /// <summary>What a .lnk file starts, or null when it can't be read.</summary>
        public static string ShortcutTarget(string lnk)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                if (t == null || !File.Exists(lnk)) return null;
                object shell = Activator.CreateInstance(t);
                try
                {
                    object link = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                    try { return link.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, link, null) as string; }
                    finally { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(link); }
                }
                finally { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell); }
            }
            catch (Exception e) when (e is TargetInvocationException || e is System.Runtime.InteropServices.COMException || e is UnauthorizedAccessException || e is IOException) { return null; }
        }

        // ---- folders ----

        /// <summary>Where the player writes Player.log: LocalLow\&lt;company&gt;\&lt;product&gt; (ProjectSettings: BTUCU, BattleTechUCU).</summary>
        public static string LogFolder()
        {
#if UCU_LINUX
            // Unity on Linux: ~/.config/unity3d/<company>/<product>/Player.log.
            string conf = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "unity3d");
            foreach (string sub in new[] { Path.Combine("BTUCU", "BattleTechUCU"), Path.Combine("Harebrained Schemes", "BATTLETECH") })
            {
                string p = Path.Combine(conf, sub);
                if (File.Exists(Path.Combine(p, "Player.log"))) return p;
            }
            return Path.Combine(conf, "BTUCU", "BattleTechUCU");
#elif UCU_MAC
            // Unity on macOS: ~/Library/Logs/<company>/<product>/Player.log.
            string logs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Logs");
            foreach (string sub in new[] { Path.Combine("BTUCU", "BattleTechUCU"), Path.Combine("Harebrained Schemes", "BATTLETECH") })
            {
                string p = Path.Combine(logs, sub);
                if (File.Exists(Path.Combine(p, "Player.log"))) return p;
            }
            return Path.Combine(logs, "BTUCU", "BattleTechUCU");
#else
            string low = Path.Combine(Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)) ?? "", "LocalLow");
            foreach (string sub in new[] { Path.Combine("BTUCU", "BattleTechUCU"), Path.Combine("Harebrained Schemes", "BATTLETECH") })
            {
                string p = Path.Combine(low, sub);
                if (File.Exists(Path.Combine(p, "Player.log"))) return p;
            }
            return Path.Combine(low, "BTUCU", "BattleTechUCU");
#endif
        }

        public static void Open(string pathOrUrl)
        {
#if UCU_LINUX
            try { Process.Start(new ProcessStartInfo("xdg-open") { ArgumentList = { pathOrUrl }, UseShellExecute = false })?.Dispose(); }
            catch (System.ComponentModel.Win32Exception) { }   // no xdg-open on this system: nothing opens
#elif UCU_MAC
            Process.Start(new ProcessStartInfo("/usr/bin/open") { ArgumentList = { pathOrUrl }, UseShellExecute = false })?.Dispose();
#else
            Process.Start(new ProcessStartInfo(pathOrUrl) { UseShellExecute = true });
#endif
        }
    }
}
