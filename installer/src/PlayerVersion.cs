// The port version of a player build or an installed copy: PortVersion and BuildNumber from the version.json compiled into
// resources.assets, with BattleTech_Data\build-label.txt applied (patches 103 and 234). Shared by the Release Manager and the
// launcher.
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ReleaseGate
{
    public static class PlayerVersion
    {
        /// <summary>Reads the port version and BuildNumber from version.json, which the build compiles into resources.assets. The port
        /// version is PortVersion (patch 107, D1: ProductVersion went back to retail's 1.9.1); a player built before 107 has only
        /// ProductVersion, which then held the port version.</summary>
        public static string DetectVersion(string player)
        {
            string path = Path.Combine(player, "BattleTech_Data", "resources.assets");
            if (!File.Exists(path)) return null;
            byte[] needle = Encoding.ASCII.GetBytes("\"BuildNumber\"");
            using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 20, FileOptions.SequentialScan))
            {
                var buf = new byte[4 << 20];
                int keep = 0;
                long baseAt = 0;
                while (true)
                {
                    int n = f.Read(buf, keep, buf.Length - keep);
                    if (n <= 0) return null;
                    int len = keep + n;
                    int at = Find(buf, len, needle);
                    if (at >= 0)
                    {
                        f.Position = Math.Max(0, baseAt + at - 1024);
                        var win = new byte[2048];
                        int got = f.Read(win, 0, win.Length);
                        string text = Encoding.ASCII.GetString(win, 0, got);
                        Match pv = Regex.Match(text, "\"PortVersion\"\\s*:\\s*\"([^\"]+)\""), bn = Regex.Match(text, "\"BuildNumber\"\\s*:\\s*\"([^\"]+)\"");
                        if (!pv.Success) pv = Regex.Match(text, "\"ProductVersion\"\\s*:\\s*\"([^\"]+)\"");
                        if (!bn.Success) return null;
                        return (pv.Success ? pv.Groups[1].Value + "-" : "") + bn.Groups[1].Value;
                    }
                    keep = Math.Min(needle.Length - 1, len);
                    Buffer.BlockCopy(buf, len - keep, buf, 0, keep);
                    baseAt += len - keep;
                }
            }
        }

        static int Find(byte[] b, int len, byte[] needle)
        {
            for (int i = 0; i + needle.Length <= len; i++)
            {
                if (b[i] != needle[0]) continue;
                int k = 1;
                while (k < needle.Length && b[i + k] == needle[k]) k++;
                if (k == needle.Length) return i;
            }
            return -1;
        }

        /// <summary>
        /// Patch 103: a player may take its build label from BattleTech_Data\build-label.txt (tools/set-player-label.ps1 writes
        /// it) instead of the BuildNumber compiled into resources.assets. Patch 234: the same file may hold the full
        /// &lt;PortVersion&gt;-&lt;BuildNumber&gt; pair (e.g. 9.9.9-9Z), which then replaces both; the label-only form (e.g. 11A)
        /// replaces only the label. A player without the patch ignores the file, and so does this. Returns the version with
        /// the file's values applied, or unchanged.
        /// </summary>
        public static string WithFileLabel(string player, string version)
        {
            string text = FileLabel(player);
            if (text == null) return version;
            if (Regex.IsMatch(text, "^\\d+\\.\\d+\\.\\d+-[0-9]{1,4}[A-Z]$")) return text;
            if (version == null) return text;
            int dash = version.LastIndexOf('-');
            return dash < 0 ? text : version.Substring(0, dash + 1) + text;
        }

        static string FileLabel(string player)
        {
            string file = Path.Combine(player, "BattleTech_Data", "build-label.txt");
            string dll = Path.Combine(player, "Managed", "Assembly-CSharp.dll");
            if (!File.Exists(dll)) dll = Path.Combine(player, "BattleTech_Data", "Managed", "Assembly-CSharp.dll");
            try
            {
                if (!File.Exists(file) || !File.Exists(dll)) return null;
                string text = File.ReadAllText(file).Trim();
                bool full = Regex.IsMatch(text, "^\\d+\\.\\d+\\.\\d+-[0-9]{1,4}[A-Z]$");
                if (!full && !Regex.IsMatch(text, "^[0-9]{1,4}[A-Z]$")) return null;
                byte[] b = File.ReadAllBytes(dll), w = Encoding.Unicode.GetBytes("build-label.txt");
                if (Find(b, b.Length, w) < 0) return null;
                // Patch 234's full-form regex is a literal in the DLL: without it the player ignores a full-form file.
                if (full && Find(b, b.Length, Encoding.Unicode.GetBytes("^(\\d+\\.\\d+\\.\\d+)-([0-9]{1,4}[A-Z])$")) < 0) return null;
                return text;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
}
