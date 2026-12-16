// The two UCU lines one launcher manages: 2.x (Unity 6, Mono) and 3.x (Unity 7, CoreCLR). Each is an install of its own, in its own
// folder; the player switches between them. 3.x can also be installed over a 2.x folder, to save disk space, but only when the
// player chose that. Gate.U7 holds the line this process works on; this file tells which line a folder holds and keeps one line's
// install from being written over the other's.
using System;
using System.IO;

namespace ReleaseGate
{
    public static class Lines
    {
        public const int Two = 2, Three = 3;

        /// <summary>The line this process works on.</summary>
        public static int Current { get { return Gate.U7 ? Three : Two; } }

        public static string Name(int line) { return line == Three ? "UCU 3.x" : "UCU 2.x"; }

        /// <summary>The player chose to install 3.x over a 2.x install (the window's second choice, or --over-2x).</summary>
        public static bool Over2x;

        /// <summary>A --line argument: "2" or "3" ("2.x" and "3.x" too); 0 for anything else.</summary>
        public static int Parse(string s) { return s == "2" || s == "2.x" ? Two : s == "3" || s == "3.x" ? Three : 0; }

        /// <summary>Switches this process to a line: its names, its releases and its settings. Nothing read for the other line is kept.</summary>
        public static void Use(int line)
        {
            Gate.U7 = line == Three;
#if UCU_MAC
            Gate.Use(Gate.Platform);
#endif
            Over2x = false;
            Installer.ForgetPackage();
        }

        const string Key = "line=";

        /// <summary>What an install writes into its unfinished marker, so a run that stopped halfway through a 3.x-over-2.x install is finished as 3.x.</summary>
        public static string PendingLine { get { return Key + Current + "\r\n"; } }

        static bool Has(string dir, params string[] parts)
        {
            string p = dir;
            foreach (string s in parts) p = Path.Combine(p, s);
            return File.Exists(p);
        }

        /// <summary>
        /// The line a folder's UCU install belongs to: 2, 3, or 0 when the folder holds neither (or can't be read). An unfinished
        /// install's marker decides first, then the game's code (on Windows 3.x keeps Managed beside the player and 2.x inside its data
        /// folder; on macOS 3.x's Managed holds CoreCLR's core library), then the manifest an install keeps. A retail folder has 2.x's layout, so ask only
        /// about a UCU folder.
        /// </summary>
        public static int Of(string dir)
        {
            try
            {
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return 0;
                string pending = Path.Combine(dir, Installer.PendingName);
                if (File.Exists(pending))
                    foreach (string l in File.ReadAllLines(pending))
                        if (l.StartsWith(Key, StringComparison.Ordinal) && Parse(l.Substring(Key.Length).Trim()) != 0) return Parse(l.Substring(Key.Length).Trim());
                const string code = "Assembly-CSharp.dll";
#if UCU_MAC && !UCU_LINUX
                // Both lines keep Managed inside the app's data folder on macOS; only CoreCLR has its core library there.
                if (Has(dir, "BattleTech.app", "Contents", "Resources", "Data", "Managed", "System.Private.CoreLib.dll")) return Three;
                if (Has(dir, "BattleTech.app", "Contents", "Resources", "Data", "Managed", code)) return Two;
                return ByManifest(dir, PublicManifest.U7MacFileName, PublicManifest.U6MacFileName);
#else
#if UCU_LINUX
                // Only 3.x has a native Linux player. A folder with BattleTech.exe is a Windows install, run under Proton.
                if (Has(dir, PublicManifest.LinuxFileName) || Has(dir, Layout.LinuxPlayerExe)) return Three;
#endif
                if (Has(dir, "Managed", code)) return Three;
                if (Has(dir, "BattleTech_Data", "Managed", code)) return Two;
                return ByManifest(dir, PublicManifest.U7FileName, PublicManifest.U6FileName);
#endif
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException) { return 0; }
        }

        // A folder one line was installed over the other in, before the launcher kept them apart, can hold both: the newer one is right.
        static int ByManifest(string dir, string three, string two)
        {
            string a = Path.Combine(dir, three), b = Path.Combine(dir, two);
            if (!File.Exists(a)) return File.Exists(b) ? Two : 0;
            return !File.Exists(b) || File.GetLastWriteTimeUtc(a) >= File.GetLastWriteTimeUtc(b) ? Three : Two;
        }

        /// <summary>True unless the folder holds the other line's install.</summary>
        public static bool Fits(string dir)
        {
            int l = Of(dir);
            return l == 0 || l == Current;
        }

        /// <summary>The 2.x manifest an install keeps, under this platform's name.</summary>
        static string TwoManifest(string dest)
        {
#if UCU_MAC && !UCU_LINUX
            return Path.Combine(dest, PublicManifest.U6MacFileName);
#else
            return Path.Combine(dest, PublicManifest.U6FileName);
#endif
        }

        /// <summary>
        /// This install turns a 2.x folder into 3.x, or finishes one that started to: the 2.x manifest goes last, so it says the
        /// work isn't done. What it lists as BATTLETECH's own files may be hard links, which give no space back (Installer.PlanInstall).
        /// </summary>
        public static bool Replacing(string dest, out string manifest)
        {
            manifest = TwoManifest(dest);
            if (!Gate.U7) return false;
#if UCU_LINUX
            return false;   // the Linux player never replaces a Windows install
#else
            return Of(dest) == Two || (File.Exists(manifest) && File.Exists(Path.Combine(dest, Installer.RecordName)));
#endif
        }

        /// <summary>
        /// Why this line can't be installed into the folder, or null. 2.x never goes over 3.x; 3.x goes over 2.x only when the
        /// player chose it. The window, the command line and Installer.Install all ask.
        /// </summary>
        public static string Refusal(string dest)
        {
            int there = Of(dest);
            if (there == 0 || there == Current) return null;
            if (there == Three)
                return "That folder holds " + Name(Three) + ", and " + Name(Two) + " can't be installed over it. Choose another folder for " + Name(Two) + ". Nothing was changed.";
#if UCU_LINUX
            return "That folder holds the Windows version of " + Name(Two) + ". Choose another folder for the Linux version of " + Name(Three) + ". Nothing was changed.";
#else
            if (Over2x) return null;
            return "That folder holds " + Name(Two) + ". Choose another folder to keep it, or choose to install " + Name(Three) + " over it (--over-2x on the command line). Nothing was changed.";
#endif
        }
    }
}
