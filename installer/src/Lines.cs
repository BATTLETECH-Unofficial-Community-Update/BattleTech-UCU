// UCU 3.x is the line the launcher installs and updates. An existing UCU 2.x install is still read (its record, manifest and
// settings), can be updated to 3.x in the same folder through the over path (with the player's agreement), and can be managed
// or uninstalled with --line 2 when it already exists. Gate.U7 holds the line this process works on; this file tells which
// line a folder holds and keeps one line's install from being written over the other's.
using System;
using System.IO;

namespace ReleaseGate
{
    public static class Lines
    {
        public const int Two = 2, Three = 3;

        /// <summary>The line this process works on: UCU 3.x unless --line 2 manages an existing UCU 2.x install.</summary>
        public static int Current { get { return Gate.U7 ? Three : Two; } }

        public static string Name(int line) { return line == Three ? Texts.VersionsUcu : Texts.VersionsUcu2; }

        /// <summary>The player agreed to replace the UCU 2.x install in the folder: --over-2x, or the window's confirmation.</summary>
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

        /// <summary>True for a folder that already holds a UCU 2.x install (its record, unfinished marker or manifest).</summary>
        public static bool ExistingTwo(string dir)
        {
            if (Of(dir) != Two) return false;
            return File.Exists(Path.Combine(dir, Installer.RecordName)) || Installer.Unfinished(dir) || File.Exists(TwoManifest(dir));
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
            return Of(dest) == Two || (File.Exists(manifest) && File.Exists(Path.Combine(dest, Installer.RecordName)));
        }

        /// <summary>True when the window may offer to replace the UCU 2.x install in dest with UCU 3.x.</summary>
        public static bool CanOfferReplace(bool intelMac, int currentLine, int destLine)
        {
            return currentLine == Three && !intelMac && destLine == Two;
        }

        /// <summary>True on an Intel Mac, where UCU 3.x can't run and the launcher manages an existing UCU 2.x install.</summary>
        public static bool IntelMac
        {
            get
            {
#if UCU_MAC && !UCU_LINUX
                return OperatingSystem.IsMacOS() && System.Runtime.InteropServices.RuntimeInformation.OSArchitecture == System.Runtime.InteropServices.Architecture.X64;
#else
                return false;
#endif
            }
        }

        /// <summary>Why a line can't run on this computer, or null. An Intel Mac runs only 2.x; Linux has only 3.x.</summary>
        public static string NotHere(int line) { return NotHereFor(line, IsMac(), IsLinux(), IntelMac); }

        /// <summary>The platform-independent form of NotHere, so the tests can check the Intel Mac and Linux cases.</summary>
        public static string NotHereFor(int line, bool mac, bool linux, bool intel)
        {
            if (linux) return line == Two ? Texts.VersionsUcuHasNoLinux : null;
            if (mac && line == Three && intel) return Texts.VersionsUcuNeedsAMac;
            return null;
        }

        static bool IsMac()
        {
#if UCU_MAC && !UCU_LINUX
            return OperatingSystem.IsMacOS();
#else
            return false;
#endif
        }

        static bool IsLinux()
        {
#if UCU_LINUX
            return true;
#else
            return false;
#endif
        }

        /// <summary>
        /// UCU 3.x's folder beside BATTLETECH, in parent: BATTLETECH-UCU. UCU 2.x used that name too, and 3.x replaces
        /// it there. Up to 3.3.5-4B the folder was BATTLETECH-UCU-U7: a 3.x install there, finished or not, stays where it is.
        /// </summary>
        public static string DefaultFolder(string parent)
        {
            string dest = Path.Combine(parent, "BATTLETECH-UCU"), old = Path.Combine(parent, "BATTLETECH-UCU-U7");
            return Of(dest) != Three && Of(old) == Three ? old : dest;
        }

        /// <summary>
        /// Why this line can't be installed into the folder, or null. 3.x goes over an existing 2.x install only when the player agreed
        /// (--over-2x, or the window's own confirmation). 2.x never goes over 3.x and can't be installed new: --line 2 only manages or
        /// uninstalls an existing 2.x install. The window, the command line and Installer.Install all ask.
        /// </summary>
        public static string Refusal(string dest) { return Refusal(dest, false); }

        /// <summary>As above; allowReplaceOffer lets the window read a 2.x folder to offer replacing it, before the player agrees.</summary>
        public static string Refusal(string dest, bool allowReplaceOffer)
        {
            if (Current == Two)
            {
                if (Of(dest) == Three)
                    return Texts.VersionsThatFolderHoldsCant(name: Name(Three), newVersion: Name(Two));
                if (!ExistingTwo(dest))
                    return Texts.VersionsThatFolderHoldsNo(name: Name(Two), newVersion: Name(Three));
                return null;
            }
            // BATTLETECH's own files read as 2.x too. Without a UCU record it is the player's game, and --over-2x doesn't change that.
            if (Of(dest) == Two && !ExistingTwo(dest))
                return Texts.VersionsThatFolderHoldsA;
            if (Of(dest) == Two && !Over2x && !allowReplaceOffer)
                return Texts.VersionsThatFolderHoldsChoose(name: Name(Two), newVersion: Name(Three));
            return null;
        }
    }
}
