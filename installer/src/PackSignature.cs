// Signed mod packs (docs/mod-packs.md, "Signed packs"): a pack whose programs are all the ones the project signed is linked without
// the question a pack that another program added gets. Anything that can't be shown to be that keeps the question.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ReleaseGate
{
    static class PackSignature
    {
        public const string FileName = "ucu-pack.sig";
        const string Header = "ucu-pack-signature 1";

        /// <summary>The project's public key for packs. Its private half signs a pack's list where the pack is built.</summary>
        const string Key = "<RSAKeyValue><Modulus>8T3PuoqDmnDoip1vzFn25xFFTRh4BlYhEAVLWIIJWCOjxCCgYz1/y8uwVjzinycW+Urj7esXVQOrkmXzAhre4TLYzbEJ5cWH+86dzqdlL1BCCzMl1sUdqbuFECvo0Uh5PFo+QwjOXYdaBC+rXCT9MgxrMMAybNkqxZY06+Z5oMF5iK46Zv3BnzwyxLAmeAUFSzn/y34g8Di0tIsrrnF1z7zZ3916E26iVC/5DecAqIyhVptjAHaauk0scmrfoFIjjr0J2XgD/TQRYK0Ck5vegWUL9yIy4n+3HYt9nO843KXHhqKIHnH2w24nViIyB7DE6YMoT5HNFJkQUG6umfPjjLwWmqf7oRKqH7nMgbN0iog+913pvFOqv9rU8zavOwT+K2qSmHkq1kzaFwhWy36hQG5Ld95PTwRi2tTfILuXL7kt4xkG++veL1rC4fN0lEk/eNNtw5iyZ4p/d+H8TIxZerVT2E658TiydkC/L1ZFyMYers5DOUt35ICdms4nFkeV</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";

        /// <summary>
        /// True when the pack's ucu-pack.sig is the project's, and every file in the pack that is a program or says which programs to
        /// load is in that list with these contents: each mod.json, each compiled file, the injectors and the pack's updater. Files the
        /// list names may be missing, and data files may be anything. Reads every file the launcher would link.
        /// </summary>
        public static bool Covers(string folder, string publicKey = Key)
        {
            try
            {
                Dictionary<string, string> signed = Read(Path.Combine(folder, FileName), publicKey);
                if (signed == null) return false;
                folder = Path.GetFullPath(folder).TrimEnd('\\', '/');
                string mods = Launcher.PackMods(folder);
                if (mods == null || !string.Equals(mods, Path.Combine(folder, "Mods"), StringComparison.OrdinalIgnoreCase)) return false;
                string updater = ModPacks.Updater(folder);
                if (updater != null && !Listed(signed, updater, Path.GetFileName(updater))) return false;
                return new[] { "Mods", "Mods_sfx", "Music" }.All(top => Walk(signed, new DirectoryInfo(Path.Combine(folder, top)), top));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException || e is System.Security.SecurityException || e is CryptographicException) { return false; }
        }

        /// <summary>The list, path to hash, when its signature is good; else null.</summary>
        static Dictionary<string, string> Read(string file, string publicKey)
        {
            var info = new FileInfo(file);
            if (!info.Exists || info.Length > 4 << 20) return null;
            string[] parts = File.ReadAllText(file, Encoding.UTF8).Split(new[] { '\n' }, 3);
            if (parts.Length != 3 || parts[0] != Header) return null;
            byte[] signature;
            try { signature = Convert.FromBase64String(parts[1]); }
            catch (FormatException) { return null; }
            using (RSA rsa = RSA.Create())
            {
                rsa.FromXmlString(publicKey);
                if (!rsa.VerifyData(Encoding.UTF8.GetBytes(parts[2]), signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)) return null;
            }
            var signed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in parts[2].Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int gap = line.IndexOf("  ", StringComparison.Ordinal);
                if (gap > 0) signed[line.Substring(gap + 2)] = line.Substring(0, gap);
            }
            return signed;
        }

        static bool Walk(Dictionary<string, string> signed, DirectoryInfo dir, string path)
        {
            if (!dir.Exists) return true;
            if ((dir.Attributes & FileAttributes.ReparsePoint) != 0) return false;     // what it leads to can be changed from outside
            foreach (FileSystemInfo entry in dir.EnumerateFileSystemInfos())
            {
                string name = entry.Name, rel = path + "/" + name;
                var sub = entry as DirectoryInfo;
                if (path == "Mods" && sub != null)
                {
                    // Never linked: ModTek's cache and the bootstrap's. Of the pack's ModTek only the injectors are taken.
                    if (Same(name, ".modtek") || Same(name, ".port")) continue;
                    if (Same(name, "ModTek"))
                    {
                        var injectors = new DirectoryInfo(Path.Combine(sub.FullName, "Injectors"));
                        if (injectors.Exists && !injectors.EnumerateFiles().All(f => Listed(signed, f.FullName, rel + "/Injectors/" + f.Name))) return false;
                        continue;
                    }
                }
                if (sub != null) { if (!Walk(signed, sub, rel)) return false; }
                else if ((entry.Attributes & FileAttributes.ReparsePoint) != 0 || IsProgram((FileInfo)entry) && !Listed(signed, entry.FullName, rel)) return false;
            }
            return true;
        }

        static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

        /// <summary>mod.json names what ModTek loads; the rest goes by the first bytes, whatever the file is called.</summary>
        static bool IsProgram(FileInfo file)
        {
            if (Same(file.Name, "mod.json") || new[] { ".dll", ".exe", ".so", ".dylib" }.Any(x => Same(file.Extension, x))) return true;
            var b = new byte[4];
            int n;
            // A running game holds its mods' logs open for writing.
            using (FileStream s = file.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) n = s.Read(b, 0, 4);
            if (n >= 2 && b[0] == 'M' && b[1] == 'Z') return true;                                  // Windows and .NET
            if (n < 4) return false;
            uint magic = (uint)(b[0] << 24 | b[1] << 16 | b[2] << 8 | b[3]);
            return magic == 0x7F454C46u || magic == 0xCAFEBABEu || magic == 0xFEEDFACEu || magic == 0xFEEDFACFu || magic == 0xCEFAEDFEu || magic == 0xCFFAEDFEu;    // ELF, Mach-O
        }

        /// <summary>The hash is SHA-256 (64 characters), or git's blob id (40) for files that are pinned by it.</summary>
        static bool Listed(Dictionary<string, string> signed, string file, string rel)
        {
            string hash;
            if (!signed.TryGetValue(rel, out hash)) return false;
            using (FileStream s = File.OpenRead(file))
            using (HashAlgorithm h = hash.Length == 40 ? (HashAlgorithm)SHA1.Create() : SHA256.Create())
            {
                if (hash.Length == 40)
                {
                    byte[] head = Encoding.ASCII.GetBytes("blob " + s.Length + "\0");
                    h.TransformBlock(head, 0, head.Length, null, 0);
                }
                var buffer = new byte[1 << 16];
                for (int n; (n = s.Read(buffer, 0, buffer.Length)) > 0;) h.TransformBlock(buffer, 0, n, null, 0);
                h.TransformFinalBlock(buffer, 0, 0);
                return Same(BitConverter.ToString(h.Hash).Replace("-", ""), hash);
            }
        }
    }
}
