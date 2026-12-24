using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace ReleaseGate
{
    /// <summary>Builds the compile-only Unity 7 references package from a CoreCLR player.</summary>
    static class ManagedReferencePackage
    {
        internal const string Id = "battletech-ucu7-managedrefs";
        internal const string Source = "https://nuget.pkg.github.com/BATTLETECH-Unofficial-Community-Update/index.json";

        static List<string> Files(string player)
        {
            if (!Directory.Exists(Path.Combine(player, "CoreCLR")))
                throw new ArgumentException("The selected player is not a Unity 7 CoreCLR build.");

            string managed = Path.Combine(player, "Managed");
            if (!Directory.Exists(managed))
                throw new DirectoryNotFoundException("The CoreCLR player's root Managed folder is missing: " + managed);

            var files = new List<string>();
            foreach (string name in new[]
            {
                "Assembly-CSharp.dll", "Assembly-CSharp-firstpass.dll", "Dapper.Unity.dll", "InControl.dll",
                "Mono.Data.Sqlite.dll", "Newtonsoft.Json.dll", "Unity.TextMeshPro.dll", "UnityEngine.dll", "UnityEngine.UI.dll",
                "DOTween.dll", "DOTweenPro.dll", // for mods that use DOTweenAnimation or HBSDOTweenButton
                "ShadowrunDTO.dll", "BattleTech.Common.dll", // isogame and other game types outside Assembly-CSharp
                "Unity.RenderPipelines.Core.Runtime.dll", "Unity.RenderPipelines.Universal.Runtime.dll" // for mods with their own shaders
            })
            {
                string path = Path.Combine(managed, name);
                if (!File.Exists(path)) throw new FileNotFoundException("A required Unity 7 reference is missing: " + name, path);
                files.Add(path);
            }
            files.AddRange(Directory.GetFiles(managed, "UnityEngine.*Module.dll", SearchOption.TopDirectoryOnly)
                .OrderBy(x => Path.GetFileName(x), StringComparer.OrdinalIgnoreCase));
            if (files.Count < 3) throw new InvalidDataException("The CoreCLR player's root Managed folder has no UnityEngine module references.");
            return files;
        }

        internal static string Build(string player, string version, string output)
        {
            if (!Regex.IsMatch(version ?? "", @"\A[0-9]+\.[0-9]+\.[0-9]+(?:-[0-9A-Za-z.-]+)?\z"))
                throw new ArgumentException("The player build label is not a supported NuGet version: " + (version ?? ""));

            List<string> files = Files(player);
            string package = Path.GetFullPath(output);
            Directory.CreateDirectory(Path.GetDirectoryName(package));
            using (var stream = new FileStream(package, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
            {
                WriteText(archive, Id + ".nuspec", Nuspec(version));
                WriteText(archive, "README.md", Readme(version));
                WriteText(archive, "ManagedFiles.sha256.tsv", Hashes(files));
                foreach (string file in files) AddFile(archive, file, "ref/net10.0/" + Path.GetFileName(file));
            }
            return package;
        }

        static string Nuspec(string version)
        {
            return "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<package xmlns=\"http://schemas.microsoft.com/packaging/2012/06/nuspec.xsd\"><metadata>" +
                "<id>" + Id + "</id><version>" + version + "</version>" +
                "<authors>BATTLETECH-Unofficial-Community-Update</authors>" +
                "<readme>README.md</readme>" +
                "<description>Compile-time references from the UCU Unity 7 CoreCLR player " + version + ".</description>" +
                "<tags>battletech ucu unity7 coreclr</tags>" +
                "<repository type=\"git\" url=\"https://github.com/BATTLETECH-Unofficial-Community-Update/BTUCU-Internal\" branch=\"main\" />" +
                "<dependencies><group targetFramework=\"net10.0\" /></dependencies>" +
                "</metadata></package>";
        }

        static string Readme(string version)
        {
            return "# UCU Unity 7 managed references\n\n" +
                "Compile-time references from the UCU CoreCLR player build " + version + ".\n\n" +
                "The package contains the game, firstpass, Dapper, InControl, SQLite, Newtonsoft, TextMeshPro, DOTween, ShadowrunDTO, BattleTech.Common, URP, " +
                "UnityEngine, and `UnityEngine.*Module.dll` references used by ModTek and mods from the player's root `Managed` folder. " +
                ".NET 10 framework references come from the SDK. " +
                "`mscorlib.dll` is intentionally excluded because the player copy is a CoreCLR facade.\n\n" +
                "All assemblies are under `ref/net10.0/`; they are compile-time references and are not runtime payloads.\n";
        }

        static string Hashes(IEnumerable<string> files)
        {
            var text = new StringBuilder("sha256\tfile\n");
            foreach (string file in files)
            {
                using (var sha = SHA256.Create())
                using (var input = File.OpenRead(file))
                    text.Append(BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "").ToLowerInvariant())
                        .Append('\t').Append(Path.GetFileName(file)).Append('\n');
            }
            return text.ToString();
        }

        static void WriteText(ZipArchive archive, string path, string value)
        {
            ZipArchiveEntry entry = archive.CreateEntry(path, CompressionLevel.Optimal);
            using (Stream output = entry.Open())
            using (var writer = new StreamWriter(output, new UTF8Encoding(false))) writer.Write(value);
        }

        static void AddFile(ZipArchive archive, string source, string target)
        {
            ZipArchiveEntry entry = archive.CreateEntry(target, CompressionLevel.Optimal);
            using (Stream input = File.OpenRead(source))
            using (Stream output = entry.Open()) input.CopyTo(output);
        }
    }
}
