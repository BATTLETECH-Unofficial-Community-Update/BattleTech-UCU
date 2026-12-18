// Links a mod pack into a Unity 7 install on macOS and Linux (ucu link, ucu unlink, and the launcher's link window through them): what
// ../../mod-link/link-mods.ps1 does on Windows and link-mods.sh in a Linux shell, with the same .mod-link.json, so any of them can
// re-sync or undo what another made. Each folder of the pack's Mods becomes a symbolic link in UCU's Mods, or a copy with --copy.
// ModTek, the official mods and Mech Painter's folders stay UCU's own; the pack's ModTek gives only its injectors. The pack is only
// read. Links are removed as links, never through them.
// Where the mods go: BattleTech.app/Contents/Resources on macOS, the install folder on Linux (the native player, or a Windows install run under Proton).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace ReleaseGate
{
    static class PackLinker
    {
        static readonly string[] CacheDirs = { ".modtek", ".port" }, SideDirs = { "Mods_sfx", "Music" }, SaveDirs = { "BTASaves", "BTALightSaves", "ModSaves" };
        static readonly StringComparer Names = StringComparer.OrdinalIgnoreCase;

        /// <summary>Print LinkProgress lines too: the link window reads them.</summary>
        public static bool Report = Environment.GetEnvironmentVariable(LinkProgress.EnvName) == "1";

        static readonly Stopwatch Clock = Stopwatch.StartNew();

        static void Step(string stage, long done, long total, string text)
        {
            if (!Report || done > 0 && done < total && Clock.ElapsedMilliseconds < 100) return;
            Clock.Restart();
            Say(LinkProgress.Line(stage, done, total, text));
        }

        static void Say(string line) { Console.Out.WriteLine(line); }

        /// <summary>The folder that holds the install's Mods.</summary>
        static string Root(string dest)
        {
            return Path.GetDirectoryName(MacLauncher.ModsFolder(dest));
        }

        /// <summary>Why no pack can be linked to this install, or null.</summary>
        public static string Problem(string dest)
        {
            if (!Launcher.IsInstall(dest)) return "Install UCU first.";
            string support = Path.Combine(dest, "ModSupport");
            return File.Exists(Path.Combine(support, "ModTek", "lib", "ModTek.Preloader.dll")) && File.Exists(Path.Combine(support, MacMods.BattleHingeConfig))
                ? null : "This install has no UCU 3.x mod loader in its ModSupport folder: update UCU to link a pack.";
        }

        static bool IsLink(string path) { return new FileInfo(path).LinkTarget != null; }
        static bool Exists(string path) { return IsLink(path) || File.Exists(path) || Directory.Exists(path); }

        // .NET's recursive delete removes a link inside the folder as a link.
        static void Remove(string path)
        {
            if (IsLink(path) || File.Exists(path)) File.Delete(path);
            else if (Directory.Exists(path)) Directory.Delete(path, true);
        }

        /// <summary>The Mods folders that are UCU's own: kept on a link, a copy and an unlink. A link with such a name is the pack's.</summary>
        static Func<string, bool> Owned(string dest)
        {
            Installer.WritePlacedModsIndex(dest);
            var names = new HashSet<string>(File.ReadAllLines(Path.Combine(dest, Installer.PlacedModsIndexName)), Names) { "ModTek", ".modoptions" };
            return path => !IsLink(path) && Directory.Exists(path) && (names.Contains(Path.GetFileName(path)) || File.Exists(Path.Combine(path, MacMods.BundledMarker)));
        }

        static void CheckReady(string dest)
        {
            string problem = Problem(dest);
            if (problem != null) throw new IOException(problem);
            if (MacLauncher.GameRunning(dest)) throw new IOException("BattleTech is running. Close it and run this again.");
            string marker = Path.Combine(dest, Launcher.LinkMarker), legacy = Path.Combine(dest, Launcher.LegacyLinkMarker);
            if (!File.Exists(marker) && File.Exists(legacy)) File.Move(legacy, marker);
        }

        static void RemoveCarried(string mods, PackLink link)
        {
            foreach (string f in link.Injectors) File.Delete(Path.Combine(mods, "ModTek", "Injectors", Path.GetFileName(f)));
        }

        public static void Unlink(string dest)
        {
            CheckReady(dest);
            PackLink link = Launcher.ReadLink(dest);
            if (link == null) throw new IOException("No mod pack is linked to " + dest + ".");
            Step("mods", 0, 0, "Removing the pack's mods");
            string root = Root(dest), mods = Path.Combine(root, "Mods");
            Func<string, bool> owned = Owned(dest);
            if (Directory.Exists(mods))
            {
                if (Directory.Exists(Path.Combine(mods, "ModTek", "Injectors"))) RemoveCarried(mods, link);
                foreach (string e in Directory.GetFileSystemEntries(mods)) if (!owned(e)) Remove(e);
            }
            foreach (string d in SideDirs) Remove(Path.Combine(root, d));
            File.Delete(Path.Combine(dest, Launcher.LinkMarker));
            Step(LinkProgress.Finished, 1, 1, "Done");
            Say("Unlinked. The pack's mods are gone; UCU's own ModTek, official mods and paint jobs were kept, and so were the saves.");
        }

        /// <param name="skipPaint">Stops Mech Painter; the link is complete by then, and the result is still success.</param>
        public static void Link(string dest, string pack, bool copy, bool saves, CancellationToken skipPaint)
        {
            Step("check", 0, 0, "Checking both installs");
            CheckReady(dest);
            string root = Root(dest), mods = Path.Combine(root, "Mods"), marker = Path.Combine(dest, Launcher.LinkMarker);
            pack = Path.TrimEndingDirectorySeparator(Path.GetFullPath(pack));
            string packMods = Launcher.PackMods(pack);
            if (packMods == null) throw new IOException(pack + " holds no ModTek v4 pack. Choose the pack's install, or its Mods folder.");
            if (Real(packMods) == Real(mods)) throw new IOException(packMods + " is UCU's own Mods folder. Choose the pack's folder in its own install.");
            // The install's own Mods chosen directly is that install: the music and saves beside it are the pack's.
            if (packMods == pack && Path.GetFileName(pack) == "Mods")
            {
                pack = Path.GetDirectoryName(pack);
                const string inApp = "/BattleTech.app/Contents/Resources";
                if (pack.EndsWith(inApp, StringComparison.Ordinal)) pack = pack.Substring(0, pack.Length - inApp.Length);
            }
            // Any other Mods folder (Mods_HyadesRim) brings its mods only: what is beside it belongs to the pack in the install's own Mods.
            string packRoot = packMods == pack ? null : Path.GetDirectoryName(packMods);
            PackLink before = Launcher.ReadLink(dest);
            Func<string, bool> owned = Owned(dest);
            if (before == null)
            {
                if (Directory.Exists(mods) && (IsLink(mods) || Directory.GetFileSystemEntries(mods).Any(e => !owned(e) && !CacheDirs.Contains(Path.GetFileName(e), Names))))
                    throw new IOException(mods + " holds mods this launcher didn't put there. Move them aside and link again.");
                foreach (string d in SideDirs) if (Exists(Path.Combine(root, d))) throw new IOException(Path.Combine(root, d) + " already exists and this launcher didn't make it. Move it aside and link again.");
            }
            if (!copy) ProbeLinks(root, pack);

            // Where each save folder may be: beside the pack's Mods, and on macOS beside the app too.
            var saveDirs = new List<(string From, string To)>();
            if (saves && packRoot != null)
                foreach (var side in new[] { (From: packRoot, To: root), (From: pack, To: dest) }.Distinct())
                    foreach (string d in SaveDirs) if (Directory.Exists(Path.Combine(side.From, d))) saveDirs.Add((Path.Combine(side.From, d), Path.Combine(side.To, d)));
            long modBytes = 0, saveBytes = saveDirs.Sum(s => Bytes(s.From));
            string[] sideDirs = packRoot == null ? new string[0] : SideDirs.Where(d => Directory.Exists(Path.Combine(packRoot, d))).ToArray();
            string[] entries = Directory.GetFileSystemEntries(packMods).Where(e => !CacheDirs.Contains(Path.GetFileName(e), Names) && !owned(Path.Combine(mods, Path.GetFileName(e))) && !Names.Equals(Path.GetFileName(e), "ModTek")).OrderBy(e => e, Names).ToArray();
            if (copy)
            {
                Step("check", 0, 0, "Measuring the pack");
                modBytes = entries.Sum(Bytes) + sideDirs.Sum(d => Bytes(Path.Combine(packRoot, d)));
            }
            long need = modBytes + saveBytes, free = new DriveInfo(dest).AvailableFreeSpace;
            if (free < need * 1.05) throw new IOException(string.Format("This needs {0:F1} GiB free for {1}, and {2:F1} GiB is free.", need / 1073741824.0, dest, free / 1073741824.0));

            Say("Pack: " + pack);
            Say("UCU: " + dest);
            Say((copy ? "Copying" : "Linking") + string.Format(" the mods. {0:F1} GiB to copy. The pack's folder is only read.", need / 1073741824.0));
            if (packRoot == null) Say("That is a Mods folder: only its mods are taken, not the music or saves beside it.");

            // Written before the first mod, so a link that stops halfway can be run again instead of finding mods it doesn't know.
            if (before == null) WriteMarker(marker, pack, copy, saveDirs.Count > 0, new string[0]);
            Directory.CreateDirectory(mods);
            var kept = new List<string>();
            var copied = new Copier("mods", modBytes);
            int n = 0, folders = 0;
            foreach (string e in entries)
            {
                string name = Path.GetFileName(e), to = Path.Combine(mods, name);
                if (!copy) Step("mods", n++, entries.Length, name);
                if (!Directory.Exists(e) || copy)
                {
                    if (IsLink(to)) Remove(to);
                    copied.Mirror(e, to);
                    if (Directory.Exists(e)) folders++;
                    continue;
                }
                if (IsLink(to) || before != null && !before.Junction) Remove(to);
                else if (Directory.Exists(to)) { kept.Add(name); continue; }
                Directory.CreateSymbolicLink(to, e);
                folders++;
            }
            // What the pack no longer has: links always, and in a copy anything that isn't UCU's.
            var want = new HashSet<string>(entries.Select(Path.GetFileName), Names);
            foreach (string e in Directory.GetFileSystemEntries(mods))
                if (!want.Contains(Path.GetFileName(e)) && !owned(e) && (IsLink(e) || copy && !CacheDirs.Contains(Path.GetFileName(e), Names))) Remove(e);
            foreach (string d in SideDirs)
            {
                string to = Path.Combine(root, d), from = packRoot == null ? null : Path.Combine(packRoot, d);
                if (!sideDirs.Contains(d)) { if (IsLink(to)) Remove(to); }
                else if (copy) { if (IsLink(to)) Remove(to); copied.Mirror(from, to); }
                else { Remove(to); Directory.CreateSymbolicLink(to, from); }
            }
            Say((copy ? "Copied " : "Linked ") + folders + " mod folders.");
            if (kept.Count > 0) Say("Kept as local overrides (real folders): " + string.Join(", ", kept));

            Step("modtek", 0, 0, "Setting up ModTek");
            MacMods.Place(dest, root);
            List<string> carried = CarryInjectors(mods, packMods, before);
            if (carried.Count > 0) Say("Carried " + carried.Count + " injector file(s) from the pack's ModTek into UCU's: " + string.Join(", ", carried));

            if (saveDirs.Count > 0)
            {
                Step("saves", 0, saveBytes, "Copying saves");
                var saver = new Copier("saves", saveBytes);
                foreach (var s in saveDirs) saver.AddNewer(s.From, s.To);
                Say("Copied the pack's saves; a save made in UCU since is kept.");
            }
            WriteMarker(marker, pack, copy, saveDirs.Count > 0, carried);

            PreparePaint(dest, root, skipPaint);
            Step(LinkProgress.Finished, 1, 1, "Done");
            Say("");
            Say("The pack is " + (copy ? "copied. Run this again after the pack updates." : "linked. Its updates reach UCU on their own; run this again when the pack adds or removes a mod. Both games share the linked mods' settings and logs."));
#if UCU_LINUX
            if (!MacMods.Native(dest)) Say("Proton loads mods only with this in UCU's Steam launch options: WINEDLLOVERRIDES=\"winhttp=n,b\" %command%");
#endif
            Say("The first start builds ModTek's cache and is slow; later starts are quicker.");
        }

        static string Real(string dir)
        {
            string target = Directory.Exists(dir) ? new DirectoryInfo(dir).ResolveLinkTarget(true)?.FullName : null;
            return Path.TrimEndingDirectorySeparator(target ?? Path.GetFullPath(dir));
        }

        // An exFAT or FAT drive can't hold a link: found out before anything is written.
        static void ProbeLinks(string root, string target)
        {
            string probe = Path.Combine(root, ".mod-link-probe");
            try
            {
                File.Delete(probe);
                File.CreateSymbolicLink(probe, target);
                File.Delete(probe);
            }
            catch (IOException e) { throw new IOException("The drive that holds " + root + " can't hold links (" + e.Message + "). Choose Copy instead.", e); }
        }

        static long Bytes(string path)
        {
            if (IsLink(path)) return 0;   // copied as a link
            if (File.Exists(path)) return new FileInfo(path).Length;
            return Directory.GetFileSystemEntries(path).Sum(Bytes);
        }

        sealed class Copier
        {
            readonly string _stage;
            readonly long _total;
            long _done;

            public Copier(string stage, long total) { _stage = stage; _total = total; }

            /// <summary>Makes to the same as from. A file of the same size and time is left alone.</summary>
            public void Mirror(string from, string to)
            {
                if (IsLink(from))
                {
                    Remove(to);
                    File.CreateSymbolicLink(to, new FileInfo(from).ResolveLinkTarget(true).FullName);
                    return;
                }
                if (File.Exists(from))
                {
                    if (Directory.Exists(to)) Remove(to);
                    CopyFile(from, to, f => f.Exists && f.Length == new FileInfo(from).Length && f.LastWriteTimeUtc == File.GetLastWriteTimeUtc(from));
                    return;
                }
                if (Exists(to) && (IsLink(to) || !Directory.Exists(to))) Remove(to);
                Directory.CreateDirectory(to);
                string[] entries = Directory.GetFileSystemEntries(from);
                var names = new HashSet<string>(entries.Select(Path.GetFileName));
                foreach (string e in Directory.GetFileSystemEntries(to)) if (!names.Contains(Path.GetFileName(e))) Remove(e);
                foreach (string e in entries) Mirror(e, Path.Combine(to, Path.GetFileName(e)));
            }

            /// <summary>Copies what is missing or older in to, and removes nothing.</summary>
            public void AddNewer(string from, string to)
            {
                foreach (string f in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
                {
                    string target = Path.Combine(to, Path.GetRelativePath(from, f));
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    CopyFile(f, target, have => have.Exists && have.LastWriteTimeUtc >= File.GetLastWriteTimeUtc(f));
                }
            }

            void CopyFile(string from, string to, Func<FileInfo, bool> current)
            {
                if (!current(new FileInfo(to))) File.Copy(from, to, true);   // it keeps the file's time
                _done += new FileInfo(from).Length;
                Step(_stage, Math.Min(_done, _total), _total, Path.GetFileName(from));
            }
        }

        // The pack's own injectors are what add fields such as CustomComponents' ccCustoms; ModTek runs only those in its own folder.
        static List<string> CarryInjectors(string mods, string packMods, PackLink before)
        {
            string ours = Path.Combine(mods, "ModTek", "Injectors"), packs = Path.Combine(packMods, "ModTek", "Injectors");
            Directory.CreateDirectory(ours);
            if (before != null) RemoveCarried(mods, before);
            var carried = new List<string>();
            if (!Directory.Exists(packs)) return carried;
            var skip = new HashSet<string>(Installer.OwnInjectorFiles.Concat(Installer.DisabledInjectors(Path.Combine(mods, "ModTek", "ucu-mod-policy.json"))), Names);
            foreach (string f in Directory.GetFiles(packs).OrderBy(f => f, Names))
            {
                string name = Path.GetFileName(f);
                if (skip.Contains(name)) continue;
                File.Copy(f, Path.Combine(ours, name), true);
                carried.Add(name);
            }
            return carried;
        }

        // Indented, one value a line: link-mods.sh reads it with awk.
        static void WriteMarker(string path, string pack, bool copy, bool saves, IEnumerable<string> injectors)
        {
            var d = new Dictionary<string, object>
            {
                { "linkedAt", DateTime.Now.ToString("s") }, { "source", pack }, { "skipped", new string[0] }, { "saves", saves },
                { "junction", !copy }, { "modtek", null }, { "injectors", injectors }, { "os", RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? "macos" : "linux" },
            };
            File.WriteAllText(path, System.Text.Json.JsonSerializer.Serialize(d, new System.Text.Json.JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) + "\n");
        }

        // The link is complete whatever Mech Painter does: without its map, paint jobs still match by chassis name.
        static void PreparePaint(string dest, string root, CancellationToken skip)
        {
            ProcessStartInfo psi = MacMods.PaintCommand(dest, root);
            if (psi == null) { Say("This release has no Mech Painter tool for this system, so the pack's own mechs keep the paint jobs that match by name."); return; }
            Step(LinkProgress.Paint, 0, 0, "Starting Mech Painter");
            Say("Mech Painter is preparing the linked mechs...");
            psi.RedirectStandardOutput = psi.RedirectStandardError = true;
            if (Report) psi.Environment[LinkProgress.EnvName] = "1";
            try
            {
                using (Process p = Process.Start(psi))
                using (skip.Register(() => p.Kill(true)))
                {
                    DataReceivedEventHandler relay = (s, e) => { if (e.Data != null) Say(e.Data); };
                    p.OutputDataReceived += relay;
                    p.ErrorDataReceived += relay;
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    p.WaitForExit();
                    if (skip.IsCancellationRequested) Say("Skipped preparing the mechs.");
                    else if (p.ExitCode != 0) Say("Mech Painter stopped (exit " + p.ExitCode + "). The pack is linked.");
                }
            }
            catch (System.ComponentModel.Win32Exception e) { Say("Mech Painter couldn't start: " + e.Message + " The pack is linked."); }
        }
    }
}
