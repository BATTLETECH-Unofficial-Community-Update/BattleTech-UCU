// Updating the mod pack of an install that replaced the original (ReplaceInstall.cs). A pack's own installer, such as BTA's, looks for the
// original's BattleTech.exe and for the pack in the game folder's Mods. Prepare puts both there and UCU's own aside; Finish puts them back.
// Everything is a rename. The marker lists what was UCU's before the first one, so either can stop anywhere and be run again, or be
// followed by the other. The pack itself is in "Original mods", where the launcher links it from.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ReleaseGate
{
    public static partial class ReplaceInstall
    {
        const string UcuShelf = "ucu";      // in .ucu-original: what is UCU's, while the pack's is in place

        static IEnumerable<string> Swapped { get { return ModFolders.Concat(ReplaceSection.Loaders).Concat(new[] { "battlehinge_config.ini", ModPacks.InfoName }); } }

        /// <summary>Why UCU can't be played, updated or checked in this folder now, or null.</summary>
        public static string Blocked(string folder)
        {
            return ReplacedFolder.State(folder) == ReplacedFolder.Damaged ? ReplacedFolder.DamagedText : UpdatingPack(folder) ? "Finish the mod pack update first: UCU's own files are set aside until then."
                : ReplacedFolder.StoreRestored(folder) ? "The store has put the original's files back over UCU. Replace it again or go back to the original." : null;
        }

        public static bool UpdatingPack(string folder) { return ReplacedFolder.State(folder) == ReplacedFolder.PackUpdate; }

        /// <summary>True for a replaced install whose original had a mod pack and an exe to give back.</summary>
        public static bool CanUpdatePack(string folder)
        {
            return ReplacedFolder.Exe != null && ReplacedFolder.Is(folder) && File.Exists(Path.Combine(folder, ReplacedFolder.KeepName, ReplacedFolder.Exe));
        }

        /// <summary>Puts the original's exe and the pack in place for the pack's installer. Null when done, otherwise why not.</summary>
        public static string PreparePackUpdate(string folder)
        {
            try
            {
                folder = Full(folder);
                ReplaceMarker m = ReplacedFolder.Read(folder);
                if (m == null || m.State == ReplacedFolder.Swapping || !CanUpdatePack(folder)) return "Only a finished UCU install that replaced the original BATTLETECH can do this.";
                if (GameRunning(folder)) return "The game is running. Close it, then try again.";
                string exe = Path.Combine(folder, ReplacedFolder.Exe), shelf = Path.Combine(folder, ReplacedFolder.KeepName, UcuShelf), pack = Path.Combine(folder, PackFolder);
                if (m.State != ReplacedFolder.PackUpdate)
                {
                    if (ReplacedFolder.StoreRestored(folder)) return "The store has put the original's files back, so nothing has to be prepared.";
                    m.State = ReplacedFolder.PackUpdate;
                    m.Shelved = Swapped.Concat(new[] { ReplacedFolder.Exe }).Where(n => ModPacks.Exists(Path.Combine(folder, n))).ToArray();
                    ReplacedFolder.Write(folder, m);
                }
                Directory.CreateDirectory(shelf);
                foreach (string n in m.Shelved) if (!ModPacks.Exists(Path.Combine(shelf, n)) && ModPacks.Exists(Path.Combine(folder, n))) ModPacks.Rename(Path.Combine(folder, n), Path.Combine(shelf, n));
                foreach (string n in Swapped) if (ModPacks.Exists(Path.Combine(pack, n)) && !ModPacks.Exists(Path.Combine(folder, n))) ModPacks.Rename(Path.Combine(pack, n), Path.Combine(folder, n));
                File.Copy(Path.Combine(folder, ReplacedFolder.KeepName, ReplacedFolder.Exe), exe, true);
                return null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException) { return Stopped(e); }
        }

        /// <summary>Puts the updated pack back into "Original mods" and UCU's own files in place. Null when done, otherwise why not.</summary>
        public static string FinishPackUpdate(string folder)
        {
            try
            {
                folder = Full(folder);
                ReplaceMarker m = ReplacedFolder.Read(folder);
                if (m == null || m.State != ReplacedFolder.PackUpdate) return "No mod pack update is being made in " + folder + ".";
                if (GameRunning(folder)) return "The game is running. Close it, then try again.";
                string exe = Path.Combine(folder, ReplacedFolder.Exe), shelf = Path.Combine(folder, ReplacedFolder.KeepName, UcuShelf), pack = Path.Combine(folder, PackFolder);
                // UCU's name with nothing on the shelf: it never left, or is back already.
                Func<string, bool> packs = n => ModPacks.Exists(Path.Combine(folder, n)) && (!m.Shelved.Contains(n) || ModPacks.Exists(Path.Combine(shelf, n)));
                Directory.CreateDirectory(pack);
                foreach (string n in Swapped.Where(packs).ToList())
                {
                    if (ModPacks.Exists(Path.Combine(pack, n))) MoveFree(Path.Combine(pack, n), Path.Combine(folder, ReplacedFolder.KeepName, AsideName, n));
                    ModPacks.Rename(Path.Combine(folder, n), Path.Combine(pack, n));
                }
                if (packs(ReplacedFolder.Exe)) Uninstaller.RemoveCopy(exe);
                foreach (string n in m.Shelved) if (ModPacks.Exists(Path.Combine(shelf, n))) ModPacks.Rename(Path.Combine(shelf, n), Path.Combine(folder, n));
                Uninstaller.RemoveEmpty(pack);
                Uninstaller.RemoveEmpty(shelf);
                m.State = ReplacedFolder.Replaced;
                ReplacedFolder.Write(folder, m);
                return null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException) { return Stopped(e); }
        }

        static string Stopped(Exception e) { return "It stopped partway: " + e.Message.TrimEnd('.') + ". Close the pack's installer and any program using that folder, then try again."; }

        // ---- going back ----

        /// <summary>After UCU's files are gone: the mods and the files that were set aside return to where the original had them. What is there already stays.</summary>
        internal static void PutBack(string folder)
        {
            string keep = Path.Combine(folder, ReplacedFolder.KeepName), pack = Path.Combine(folder, PackFolder);
            Merge(Path.Combine(keep, AsideName), folder);
            // On a Mac the original loads its mods from inside the app.
            string mods = Path.GetDirectoryName(OfficialMods.ModsDir(folder));
            foreach (string n in ModFolders.Where(n => ModPacks.Exists(Path.Combine(pack, n)))) Into(Path.Combine(pack, n), Path.Combine(mods, n));
            Merge(pack, folder);
            if (Directory.Exists(keep)) Uninstaller.RemoveEmpty(keep);
        }

        static void Merge(string from, string to)
        {
            if (!Directory.Exists(from)) return;
            foreach (string e in Directory.GetFileSystemEntries(from)) Into(e, Path.Combine(to, Path.GetFileName(e)));
            Uninstaller.RemoveEmpty(from);
        }

        static void Into(string e, string target)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            if (!ModPacks.Exists(target)) ModPacks.Rename(e, target);
            else if (Directory.Exists(e) && Directory.Exists(target) && !Uninstaller.IsLink(e) && !Uninstaller.IsLink(target)) Merge(e, target);
        }
    }
}
