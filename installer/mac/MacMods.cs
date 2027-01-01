// Mod support on macOS (tools/mod-bootstrap/mac/README.txt): the Mac counterpart of Installer.ApplyMods, the Windows installer's
// Mod support box. A Mac release ships <install>/ModSupport inert (Doorstop's libdoorstop.dylib, the bootstrap, the launcher).
// On puts the bootstrap beside ModTek's Mods folder in BattleTech.app/Contents/Resources (ModTek's own Mac layout), adds the
// BattleTech_Data -> Data link ModTek's run.sh makes there, and writes "BattleTech with mods.command" beside the app; the dylib
// stays in ModSupport, so a ModTek zip unpacked into Resources can't replace it. BattleTech.app started on its own loads no mods,
// on or off: only the launcher inserts Doorstop. None of these files are in the install record, so verify ignores them and an
// update never removes them. Off removes only files identical to ModSupport's and only our link, and remembers the choice in
// the same .ucu-mods-off marker the Windows installer writes.
// That is a 2.x (Unity 6, Mono) install's ModSupport. A 3.x (Unity 7, CoreCLR, arm64) install's ModSupport carries BattleHinge
// instead (libbattlehinge.dylib and battlehinge_config.ini, from the ModTek release it bundles), UCU's ModTek and the 3.x launcher:
// ApplyCoreClr installs that ModTek as Resources/Mods/ModTek, as Installer.ApplyMods does on Windows, and the config in Resources,
// where BattleHinge reads it; the rest is the same. The dylib's name tells the two apart.
// On Linux (3.x only) the same files go in the install folder itself: Mods beside the player, libbattlehinge.so kept in ModSupport,
// and "BattleTech with mods.sh". A Windows install run under Proton takes winhttp.dll instead, and only from ucu link.
using System;
using System.IO;
using System.Linq;

namespace ReleaseGate
{
    static class MacMods
    {
        public const string Boot = "BattleTechPortBootstrap.dll", Dylib = "libdoorstop.dylib", BattleHingeConfig = "battlehinge_config.ini";
#if UCU_LINUX
        public const string Launcher = "BattleTech with mods.sh", BattleHinge = "libbattlehinge.so";
        const string Resources = "", ModsPlace = "Mods", DataLink = "BattleTech_Data";

        /// <summary>The native Linux player, not a Windows install run under Proton.</summary>
        public static bool Native(string dest) { return File.Exists(Path.Combine(dest, Layout.LinuxPlayerExe)); }
#else
        public const string Launcher = "BattleTech with mods.command", BattleHinge = "libbattlehinge.dylib";
        const string Resources = "BattleTech.app/Contents/Resources", ModsPlace = Resources + "/Mods", DataLink = "BattleTech_Data";
#endif

        /// <summary>Turns mod support on or off. Null when the install's ModSupport folder lacks this system's loader.</summary>
        public static string Apply(string dest, bool on)
        {
            bool failed;
            return Apply(dest, on, out failed);
        }

        /// <summary>The same; failed says whether the change went wrong, which the returned line explains.</summary>
        public static string Apply(string dest, bool on, out bool failed)
        {
            failed = false;
            string src = Path.Combine(dest, "ModSupport"), res = Path.Combine(dest, Resources);
#if UCU_LINUX
            return Native(dest) && File.Exists(Path.Combine(src, BattleHinge)) ? ApplyCoreClr(dest, on, src, res, out failed) : null;
#endif
            if (File.Exists(Path.Combine(src, BattleHinge))) return ApplyCoreClr(dest, on, src, res, out failed);
            if (!new[] { Boot, Dylib, Launcher }.All(f => File.Exists(Path.Combine(src, f))) || !Directory.Exists(res)) return null;
            string off = Path.Combine(dest, Installer.ModsOffName), link = Path.Combine(res, DataLink);
            string boot = Path.Combine(res, Boot), launcher = Path.Combine(dest, Launcher);
            try
            {
                if (on)
                {
                    File.Copy(Path.Combine(src, Boot), boot, true);
                    File.Copy(Path.Combine(src, Launcher), launcher, true);
                    MacPlatform.SetMode(launcher, true);
                    string note = "";
                    string target = new FileInfo(link).LinkTarget;   // a link's own text, dangling or not
                    if (target == null && !File.Exists(link) && !Directory.Exists(link)) File.CreateSymbolicLink(link, "Data");
                    else if (target != "Data") note = Texts.ModPacksAlreadyExistsAndIsnt(resources: Resources, dataLink: DataLink);
                    string prep = Path.Combine(src, "MechPainterPrep");
                    string prepSh = Path.Combine(prep, "mech-painter-prep.sh");
                    if (File.Exists(prepSh)) MacPlatform.SetMode(prepSh, true);
                    InstallBundledPaintReader(res, prep);
                    InstallBundledPaintPacks(res, prep);
                    PreparePaintTargets(dest, res);
                    if (File.Exists(off)) File.Delete(off);
                    return Texts.ModPacksModSupportIsOn(folder: res, howToPlay: HowToPlay(launcher), note: note);
                }
                foreach (var p in new[] { Tuple.Create(boot, Boot), Tuple.Create(launcher, Launcher) })
                    if (File.Exists(p.Item1) && File.ReadAllBytes(p.Item1).SequenceEqual(File.ReadAllBytes(Path.Combine(src, p.Item2)))) File.Delete(p.Item1);
                if (new FileInfo(link).LinkTarget == "Data") File.Delete(link);   // the link itself, never through it
                File.WriteAllText(off, Texts.ModPacksModSupportWasTurned);
                return Texts.ModPacksModSupportIsOffYour(modsPlace: Resources + "/Mods");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                failed = true;
                return Texts.InstallModSupportCouldntBe(reason: e.Message, blockedHint: "");
            }
        }

        // In the launcher window Play already starts the game through Launcher, so only the command line names that file.
        static string HowToPlay(string launcher)
        {
            return Avalonia.Application.Current != null ? Texts.ModPacksThenPressPlay : Texts.ModPacksToPlayWithMods(launcher: launcher);
        }

        // 3.x: on installs ModSupport/ModTek as Resources/Mods/ModTek and the launcher beside the app; off removes the launcher, the config and
        // our link and keeps Mods (UCU's ModTek in it stays, as on Windows, where off leaves Mods\ModTek).
        static string ApplyCoreClr(string dest, bool on, string src, string res, out bool failed)
        {
            failed = false;
            string modTek = Path.Combine(src, "ModTek");
            string config = Path.Combine(res, BattleHingeConfig), ourConfig = Path.Combine(src, BattleHingeConfig);
            if (!File.Exists(Path.Combine(src, Launcher)) || !File.Exists(ourConfig) || !File.Exists(Path.Combine(modTek, "lib", "ModTek.Preloader.dll")) || !Directory.Exists(res)) return null;
            string off = Path.Combine(dest, Installer.ModsOffName), link = Path.Combine(res, DataLink), launcher = Path.Combine(dest, Launcher);
            try
            {
                if (on)
                {
                    string note = Place(dest, res);
                    PreparePaintTargets(dest, res);
                    return Texts.ModPacksModSupportIsOnPut(folder: Path.Combine(res, "Mods"), howToPlay: HowToPlay(launcher), note: note);
                }
                foreach (var p in new[] { Tuple.Create(launcher, Path.Combine(src, Launcher)), Tuple.Create(config, ourConfig) })
                    if (File.Exists(p.Item1) && File.ReadAllBytes(p.Item1).SequenceEqual(File.ReadAllBytes(p.Item2))) File.Delete(p.Item1);
                if (new FileInfo(link).LinkTarget == "Data") File.Delete(link);
                File.WriteAllText(off, Texts.ModPacksModSupportWasTurned);
                return Texts.ModPacksModSupportIsOffYour(modsPlace: ModsPlace);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                failed = true;
                return Texts.InstallModSupportCouldntBe(reason: e.Message, blockedHint: "");
            }
        }

        /// <summary>
        /// What mod support places in a Unity 7 install: UCU's ModTek and the paint mods in root/Mods, the loader's files, and on a Mac
        /// the launcher and the link to Data. Returns a note for the player, or "". PackLinker runs it after linking a pack.
        /// </summary>
        public static string Place(string dest, string root)
        {
            string src = Path.Combine(dest, "ModSupport"), prep = Path.Combine(src, "MechPainterPrep"), note = "";
            InstallModTek(Path.Combine(src, "ModTek"), Path.Combine(root, "Mods", "ModTek"));
            File.Copy(Path.Combine(src, BattleHingeConfig), Path.Combine(root, BattleHingeConfig), true);
            string launcher = Path.Combine(dest, Launcher), link = Path.Combine(root, DataLink);
#if UCU_LINUX
            if (!Native(dest)) File.Copy(Path.Combine(src, "winhttp.dll"), Path.Combine(root, "winhttp.dll"), true);
            else
            {
                File.Copy(Path.Combine(src, Launcher), launcher, true);
                MacPlatform.SetMode(launcher, true);
            }
#else
            File.Copy(Path.Combine(src, Launcher), launcher, true);
            MacPlatform.SetMode(launcher, true);
            string target = new FileInfo(link).LinkTarget;
            if (target == null && !File.Exists(link) && !Directory.Exists(link)) File.CreateSymbolicLink(link, "Data");
            else if (target != "Data") note = Texts.ModPacksAlreadyExistsAndIsnt(resources: Resources, dataLink: DataLink);
#endif
            string prepSh = Path.Combine(prep, "mech-painter-prep.sh");
            if (File.Exists(prepSh)) MacPlatform.SetMode(prepSh, true);
            InstallBundledPaintReader(root, prep);
            InstallBundledPaintPacks(root, prep);
            File.Delete(Path.Combine(dest, Installer.ModsOffName));
            return note;
        }

        // Installer.InstallBundledModTekFiles on macOS paths: a player's own config.json is kept, and lib/ holds only this
        // release's files (a stock 4.x ModTek's libraries beside the fork's stop HarmonyX). A linked ModTek (a pack's) is
        // replaced by the link's removal, never through it.
        // PackLinker carries a linked pack's injectors over.
        static void InstallModTek(string srcDir, string dstDir)
        {
            if (Directory.Exists(dstDir) && new DirectoryInfo(dstDir).LinkTarget != null) Directory.Delete(dstDir);
            string pending = Path.Combine(dstDir, Installer.ModTekPendingName);
            Directory.CreateDirectory(dstDir);
            File.WriteAllText(pending, "");
            foreach (string file in Directory.EnumerateFiles(srcDir, "*", SearchOption.AllDirectories))
            {
                string rel = Path.GetRelativePath(srcDir, file), dst = Path.Combine(dstDir, rel);
                if (rel == "config.json" && File.Exists(dst)) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                File.Copy(file, dst, true);
            }
            string lib = Path.Combine(dstDir, "lib");
            if (Directory.Exists(lib))
                foreach (string f in Directory.EnumerateFiles(lib, "*", SearchOption.AllDirectories).ToList())
                    if (!File.Exists(Path.Combine(srcDir, "lib", Path.GetRelativePath(lib, f)))) File.Delete(f);
            File.Delete(pending);
        }

        /// <summary>Installer.FinishModTek for this system's Mods folder.</summary>
        public static string FinishModTek(string dest)
        {
            string modTek = Path.Combine(MacLauncher.ModsFolder(dest), "ModTek");
            if (!File.Exists(Path.Combine(modTek, Installer.ModTekPendingName)) || !Installer.ModsWanted(dest)) return null;
            try { InstallModTek(Path.Combine(dest, "ModSupport", "ModTek"), modTek); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return e.Message; }
            return null;
        }

        public const string BundledMarker = ".ucu-bundled";

        static void InstallBundledPaintReader(string res, string prep)
        {
            string source = Path.Combine(prep, "MechPaintProof");
            if (!File.Exists(Path.Combine(source, "MechPaintProof.dll"))) return;
            string target = Path.Combine(res, "Mods", "MechPaintProof");
            if (Directory.Exists(target) &&
                (new DirectoryInfo(target).LinkTarget != null || !File.Exists(Path.Combine(target, BundledMarker)))) return;
            Directory.CreateDirectory(target);
            foreach (string name in new[] { "MechPaintProof.dll", "mod.json", BundledMarker })
                File.Copy(Path.Combine(source, name), Path.Combine(target, name), true);
        }

        static void InstallBundledPaintPacks(string res, string prep)
        {
            string packs = Path.Combine(prep, "Packs");
            if (!Directory.Exists(packs)) return;
            foreach (string pack in Directory.GetDirectories(packs))
            {
                string target = Path.Combine(res, "Mods", Path.GetFileName(pack));
                if (Directory.Exists(target))
                {
                    if (new DirectoryInfo(target).LinkTarget != null || !File.Exists(Path.Combine(target, BundledMarker)) || Installer.HasCopy(pack, target)) continue;
                    Directory.Delete(target, true);
                }
                foreach (string file in Directory.GetFiles(pack, "*", SearchOption.AllDirectories))
                {
                    string rel = Path.GetRelativePath(pack, file);
                    string to = Path.Combine(target, rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(to));
                    File.Copy(file, to, true);
                }
                File.WriteAllText(Path.Combine(target, BundledMarker), "Maintained by the UCU installer.");
            }
        }

        /// <summary>Runs Mech Painter over the installed mods (root/Mods); null when the release has no tool for this system.</summary>
        public static System.Diagnostics.ProcessStartInfo PaintCommand(string dest, string root)
        {
            string prep = Path.Combine(dest, "ModSupport", "MechPainterPrep"), tool = Path.Combine(prep, "mech-painter-prep.sh");
            if (!File.Exists(tool)) return null;
            var psi = new System.Diagnostics.ProcessStartInfo("/bin/bash") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = prep };
            foreach (string arg in new[]
            {
                tool,
                "--game", dest,
                "--mods", Path.Combine(root, "Mods"),
                "--after-link",
                "--catalog", Path.Combine(prep, "catalog.json.gz"),
                "--output", Path.Combine(root, "MechPainter", "target-map.json"),
            }) psi.ArgumentList.Add(arg);
            return psi;
        }

        // Not waited on: it takes minutes on a large pack, and turning mod support on shouldn't. A pack switch waits (ModPacks).
        static void PreparePaintTargets(string dest, string res)
        {
            System.Diagnostics.ProcessStartInfo psi = PaintCommand(dest, res);
            if (psi == null) return;
            try { Installer.Painting = System.Diagnostics.Process.Start(psi); }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is IOException || e is InvalidOperationException) { }
        }
    }
}
