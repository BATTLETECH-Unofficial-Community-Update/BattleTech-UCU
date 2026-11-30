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
    }
}
