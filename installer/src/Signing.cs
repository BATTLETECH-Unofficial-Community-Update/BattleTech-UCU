// Authenticode checks (docs/windows-signing-plan.md): the installers' before an upload, and the Windows player's files before a
// pack and around tools/build-probe/sign-player.ps1, which loads this class from ReleasePack.exe so both apply one rule.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace ReleaseGate
{
    public sealed class FileSignature
    {
        public string Status;      // Get-AuthenticodeSignature's: Valid, NotSigned, HashMismatch...; null when it couldn't be read
        public bool Timestamped;
        public string Signer = "";      // the certificate's publisher name
    }

    /// <summary>
    /// The project's Authenticode signature (off if Publisher is ever empty). The upload checks the installers' beside the
    /// attestation, because CI attests its unsigned build too (ci/installer.yml).
    /// </summary>
    public static class Signing
    {
        /// <summary>SHA-256 of the certificate's publisher name (its CN), as in the public repository's WINDOWS_SIGNING_PUBLISHER.</summary>
        public const string Publisher = "054b5c1115fa7c10b77f54521c4c9f4b0e80004cb0e8c53658514240ebccafd8";

        /// <summary>Why this file isn't a valid, timestamped file of that publisher; null when it is, or when publisher is empty.</summary>
        public static string Problem(string file, string publisher)
        {
            return publisher.Length == 0 ? null : Judge(Read(new[] { file })[0], publisher);
        }

        public static string Judge(FileSignature s, string publisher)
        {
            if (s.Status == null) return "its signature couldn't be checked";
            if (s.Status != "Valid") return "its signature is " + s.Status;
            if (!string.Equals(Sha256(s.Signer), publisher, StringComparison.OrdinalIgnoreCase)) return "it is signed by \"" + s.Signer + "\", not by this project's publisher";
            return s.Timestamped ? null : "its signature has no timestamp, so it would expire with the certificate";
        }

        /// <summary>The signatures of these files, in order, read by one Windows PowerShell.</summary>
        public static FileSignature[] Read(IList<string> files)
        {
            // Windows PowerShell does the trust check. The paths go through standard input, so no character in them is code.
            var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                "-NoProfile -NonInteractive -Command \"$ErrorActionPreference='Stop'; [Console]::OutputEncoding=[Text.Encoding]::UTF8; " +
                "$names=(New-Object IO.StreamReader([Console]::OpenStandardInput(),[Text.Encoding]::UTF8)).ReadToEnd(); " +
                "foreach ($f in $names.Split([char]10)) { $s=Get-AuthenticodeSignature -LiteralPath $f; $n=''; " +
                "if ($s.SignerCertificate) { $n=$s.SignerCertificate.GetNameInfo('SimpleName',$false) }; " +
                "[string]$s.Status+[char]9+[bool]$s.TimeStamperCertificate+[char]9+$n }\"")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8 };
            start.EnvironmentVariables.Remove("PSModulePath");   // PowerShell 7's, inherited, hides Windows PowerShell's own modules
            string[] said;
            using (var p = Process.Start(start))
            {
                byte[] names = new UTF8Encoding(false).GetBytes(string.Join("\n", files.Select(Path.GetFullPath)));
                p.StandardInput.BaseStream.Write(names, 0, names.Length);
                p.StandardInput.Close();
                said = p.StandardOutput.ReadToEnd().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                p.WaitForExit();
                if (p.ExitCode != 0 || said.Length != files.Count) return files.Select(f => new FileSignature()).ToArray();
            }
            return said.Select(l => l.Split('\t')).Select(c => new FileSignature { Status = c[0], Timestamped = c[1] == "True", Signer = c[2] }).ToArray();
        }

        static string Sha256(string s)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-", "");
        }
    }

    public sealed class PlayerFile
    {
        public string Path;
        public string Kind;      // ours, vendor, retail, left, to-sign or bad
        public string Problem;   // why a package can't hold the file as it is; null when it can
    }

    /// <summary>
    /// Which executables of a Unity 7 Windows player carry a signature (player-signing.tsv). Smart App Control can block an unsigned
    /// one (GitHub issue 130). ModSupport/ is left out: ModTek writes unsigned copies on the player's PC whatever it holds.
    /// </summary>
    public static class PlayerSigning
    {
        public static List<PlayerFile> Check(string player, string retail, Dictionary<string, List<string>> retailIndex)
        {
            HashSet<string> sign, vendors;
            Dictionary<string, string> left;
            Rules(out sign, out left, out vendors);
            var files = new List<PlayerFile>();
            foreach (string f in Directory.EnumerateFiles(player, "*", SearchOption.AllDirectories))
            {
                string rel = Pack.Rel(player, f);
                if (!Pack.Ships(rel) || rel.StartsWith("ModSupport/", StringComparison.OrdinalIgnoreCase) || !IsExe(f)) continue;
                var row = new PlayerFile { Path = rel };
                files.Add(row);
                List<string> candidates;
                if (!retailIndex.TryGetValue(Path.GetFileName(f) + "|" + new FileInfo(f).Length, out candidates)) continue;
                string sha = Gate.HashFile(f);
                if (candidates.Any(c => Gate.HashFile(Path.Combine(retail, c)) == sha)) row.Kind = "retail";
            }
            List<PlayerFile> rest = files.Where(r => r.Kind == null).ToList();
            if (rest.Count == 0) return files;
            FileSignature[] signatures = Signing.Read(rest.Select(r => Path.Combine(player, r.Path)).ToList());
            for (int i = 0; i < rest.Count; i++)
            {
                PlayerFile row = rest[i];
                FileSignature s = signatures[i];
                string pin;
                if (s.Status == "Valid" && vendors.Contains(s.Signer)) row.Kind = "vendor";
                else if (s.Status != "NotSigned") row.Kind = (row.Problem = Signing.Judge(s, Signing.Publisher)) == null ? "ours" : "bad";
                else if (sign.Contains(row.Path)) { row.Kind = "to-sign"; row.Problem = "it isn't signed"; }
                else if (!left.TryGetValue(row.Path, out pin)) { row.Kind = "bad"; row.Problem = "it isn't signed, and player-signing.tsv doesn't list it"; }
                else if (PublicManifest.Sha512File(Path.Combine(player, row.Path)) == pin) row.Kind = "left";
                else { row.Kind = "bad"; row.Problem = "it isn't signed, and it isn't the version player-signing.tsv leaves unsigned"; }
            }
            return files;
        }

        /// <summary>Refuses a player that holds an executable a release can't ship. There is no option to pack one anyway.</summary>
        public static void Require(string player, string retail, Dictionary<string, List<string>> retailIndex)
        {
            if (Signing.Publisher.Length == 0) return;
            List<PlayerFile> bad = Check(player, retail, retailIndex).Where(f => f.Problem != null).OrderBy(f => f.Path, StringComparer.Ordinal).ToList();
            if (bad.Count > 0)
                throw new InvalidDataException(bad.Count + " of the player's files can't ship as they are. Run tools/build-probe/sign-player.ps1 on the player (docs/windows-signing-plan.md, Phase 2):\n  "
                    + string.Join("\n  ", bad.Select(f => f.Path + ": " + f.Problem)));
        }

        static bool IsExe(string file)
        {
            using (var f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
                return f.ReadByte() == 'M' && f.ReadByte() == 'Z';
        }

        static void Rules(out HashSet<string> sign, out Dictionary<string, string> left, out HashSet<string> vendors)
        {
            sign = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            left = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            vendors = new HashSet<string>(StringComparer.Ordinal);
            using (Stream r = typeof(PlayerSigning).Assembly.GetManifestResourceStream("player-signing.tsv"))
            {
                if (r == null) throw new FileNotFoundException("This build has no player-signing.tsv; build it with build.ps1.");
                foreach (string line in new StreamReader(r, Encoding.UTF8).ReadToEnd().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (line[0] == '#') continue;
                    string[] c = line.Split('\t');
                    if (c[0] == "sign" && c.Length == 2) sign.Add(c[1]);
                    else if (c[0] == "leave" && c.Length == 3 && c[2].Length == 128) left.Add(c[1], c[2]);
                    else if (c[0] == "vendor" && c.Length == 2) vendors.Add(c[1]);
                    else throw new InvalidDataException("Bad line in player-signing.tsv: " + line);
                }
            }
        }
    }
}
