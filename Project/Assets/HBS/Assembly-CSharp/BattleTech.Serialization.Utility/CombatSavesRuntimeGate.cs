using System;
using System.IO;

namespace BattleTechPort
{
    // Linked into both the bootstrap and Assembly-CSharp. AppDomain data shares the one marker read
    // despite the two assemblies containing separate copies of this type.
    public static class CombatSavesRuntimeGate
    {
        private const string SettingKey = "BattleTech.UCU.ModCombatSaves.Enabled.v1";
        private const string Marker = "bta-combat-saves.on";

        public static bool IsEnabled()
        {
            AppDomain domain = AppDomain.CurrentDomain;
            lock (domain)
            {
                string setting = domain.GetData(SettingKey) as string;
                if (setting == "on") return true;
                if (setting == "off") return false;

                string value = "off";
                try
                {
                    string root = InstallRoot();
                    if (root != null && File.Exists(Path.Combine(root, "Mods", ".port", Marker))) value = "on";
                }
                catch (Exception)
                {
                    // A missing or unreadable marker leaves the retail path active.
                }
                domain.SetData(SettingKey, value);
                return value == "on";
            }
        }

        // Issue 24 fault B (patch 161, Sam 2026-11-21): a co-op resync or rejoin snapshot of a modded combat must build and
        // load with the box off. NetworkGameInstance.IsCoopCombat reports here; only a contract with a joined client sets it.
        private const string CoopKey = "BattleTech.UCU.CoopCombat.v1";
        private const string ArmKey = "BattleTech.UCU.CoopSaveAdapters.Arm.v1";
        private const string DisarmKey = "BattleTech.UCU.CoopSaveAdapters.Disarm.v1";

        // The mod save support (patch 140's serializer paths and the bootstrap's save adapters): the marker, or a co-op combat
        // running. IsEnabled stays the marker alone; it is the single-player opt-in.
        public static bool SaveDataEnabled()
        {
            if (IsEnabled()) return true;
            return AppDomain.CurrentDomain.GetData(CoopKey) as string == "on";
        }

        // From the IsCoopCombat setter. On a change it runs the bootstrap's arm action (true) or disarm action (false). A
        // process that never has a co-op combat never writes the flag.
        public static void NoteCoopCombat(bool on)
        {
            AppDomain domain = AppDomain.CurrentDomain;
            Action action;
            lock (domain)
            {
                bool was = domain.GetData(CoopKey) as string == "on";
                if (was == on) return;
                domain.SetData(CoopKey, on ? "on" : "off");
                action = domain.GetData(on ? ArmKey : DisarmKey) as Action;
            }
            if (action == null) return;
            try
            {
                action();
            }
            catch (Exception)
            {
                // The bootstrap's actions log their own failures; a co-op combat must not fail on one.
            }
        }

        // From the bootstrap, when the marker is absent: the save adapters are registered by arm, at a co-op combat's start.
        public static void SetCoopActions(Action arm, Action disarm)
        {
            AppDomain domain = AppDomain.CurrentDomain;
            lock (domain)
            {
                domain.SetData(ArmKey, arm);
                domain.SetData(DisarmKey, disarm);
            }
        }

        internal static string InstallRoot()
        {
            string directory = AppDomain.CurrentDomain.BaseDirectory;
            if (string.IsNullOrEmpty(directory)) return null;
            directory = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string folder = Path.GetFileName(directory);
            if (string.Equals(folder, "Managed", StringComparison.OrdinalIgnoreCase))
            {
                DirectoryInfo parent = Directory.GetParent(directory);
                directory = parent == null ? null : parent.FullName;
                if (directory == null) return null;
                folder = Path.GetFileName(directory);
            }
            if (string.Equals(folder, "BattleTech_Data", StringComparison.OrdinalIgnoreCase))
            {
                DirectoryInfo parent = Directory.GetParent(directory);
                return parent == null ? null : parent.FullName;
            }
            // macOS: BaseDirectory is <App>.app/Contents/Resources/Data/Managed (Contents/MacOS for the
            // bootstrap). The UCU install, with its Mods folder, is the folder holding the .app; the marker
            // cannot sit in the bundle, whose ad-hoc signature seal breaks when a file in it changes. A runtime
            // check, not UNITY_STANDALONE_OSX: the CoreCLR bootstrap is one DLL for every platform and reads the
            // marker first (AppDomain data), so it must find the same root as the Mac player. Windows never walks.
            if (Path.DirectorySeparatorChar == '/')
            {
                for (DirectoryInfo at = Directory.GetParent(directory); at != null; at = at.Parent)
                {
                    if (at.Name.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
                    {
                        return at.Parent == null ? null : at.Parent.FullName;
                    }
                }
            }
            return directory;
        }
    }
}
