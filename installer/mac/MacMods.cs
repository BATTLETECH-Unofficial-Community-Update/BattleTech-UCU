// Mod support on macOS (tools/mod-bootstrap/mac/README.txt): the Mac counterpart of Installer.ApplyMods, the Windows installer's
// Mod support box. A Mac release ships <install>/ModSupport inert (Doorstop's libdoorstop.dylib, the bootstrap, the launcher).
// On puts the bootstrap beside ModTek's Mods folder in BattleTech.app/Contents/Resources (ModTek's own Mac layout), adds the
// BattleTech_Data -> Data link ModTek's run.sh makes there, and writes "BattleTech with mods.command" beside the app; the dylib
// stays in ModSupport, so a ModTek zip unpacked into Resources can't replace it. BattleTech.app started on its own loads no mods,
// on or off: only the launcher inserts Doorstop. None of these files are in the install record, so verify ignores them and an
// update never removes them. Off removes only files identical to ModSupport's and only our link, and remembers the choice in
// the same .ucu-mods-off marker the Windows installer writes.
using System;
using System.IO;
using System.Linq;

namespace ReleaseGate
{
    static class MacMods
    {
        public const string Boot = "BattleTechPortBootstrap.dll", Dylib = "libdoorstop.dylib", Launcher = "BattleTech with mods.command";
        const string Resources = "BattleTech.app/Contents/Resources", DataLink = "BattleTech_Data";

        /// <summary>Turns mod support on or off. Null when the install's ModSupport folder lacks the Mac loader.</summary>
        public static string Apply(string dest, bool on)
        {
#if UCU_LINUX
            return null;   // no mod loader for Linux until the Unity 7 release; install, update and repair call this and print nothing
#endif
            string src = Path.Combine(dest, "ModSupport"), res = Path.Combine(dest, Resources);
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
                    else if (target != "Data") note = " " + Resources + "/" + DataLink + " already exists and isn't UCU's link to Data; it was kept.";
                    string prep = Path.Combine(src, "MechPainterPrep");
                    string prepSh = Path.Combine(prep, "mech-painter-prep.sh");
                    if (File.Exists(prepSh)) MacPlatform.SetMode(prepSh, true);
                    InstallBundledPaintReader(res, prep);
                    InstallBundledPaintPacks(res, prep);
                    PreparePaintTargets(dest, res, prep);
                    if (File.Exists(off)) File.Delete(off);
                    return "Mod support is on: put ModTek's Mods folder in " + Resources + " and start the game with \"" + Launcher
                         + "\" beside BattleTech.app (BattleTech.app on its own starts without mods)." + note;
                }
                foreach (var p in new[] { Tuple.Create(boot, Boot), Tuple.Create(launcher, Launcher) })
                    if (File.Exists(p.Item1) && File.ReadAllBytes(p.Item1).SequenceEqual(File.ReadAllBytes(Path.Combine(src, p.Item2)))) File.Delete(p.Item1);
                if (new FileInfo(link).LinkTarget == "Data") File.Delete(link);   // the link itself, never through it
                File.WriteAllText(off, "Mod support was turned off with ucu mods off. Run ucu mods on to turn it on.\n");
                return "Mod support is off. The Mods folder in " + Resources + " was kept.";
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return "Mod support couldn't be changed: " + e.Message;
            }
        }

        const string BundledMarker = ".ucu-bundled";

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
                    if (new DirectoryInfo(target).LinkTarget != null || !File.Exists(Path.Combine(target, BundledMarker))) continue;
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

        static void PreparePaintTargets(string dest, string res, string prep)
        {
            string tool = Path.Combine(prep, "mech-painter-prep.sh");
            if (!File.Exists(tool)) return;
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo("/bin/bash")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = prep,
                };
                foreach (string arg in new[]
                {
                    tool,
                    "--game", dest,
                    "--mods", Path.Combine(res, "Mods"),
                    "--after-link",
                    "--catalog", Path.Combine(prep, "catalog.json.gz"),
                    "--output", Path.Combine(res, "MechPainter", "target-map.json"),
                }) psi.ArgumentList.Add(arg);
                using (System.Diagnostics.Process.Start(psi)) { }
            }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is IOException || e is InvalidOperationException) { }
        }
    }
}
