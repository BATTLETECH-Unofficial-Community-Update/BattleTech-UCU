// The Logging section of the Mod Options tab, here and in ../mac: the debug and log switches in a mod's own settings file, those a
// profile leaves out included. It is for troubleshooting, so it is in the launcher only (Sam, 2026-12-21); the in-game Mod Options,
// which shares ModOptionsCore.cs, doesn't show them.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ModOptions.Core;

namespace ReleaseGate
{
    static class ModLogging
    {
        public const string Section = "Logging and debugging";
        public const string Note = "For troubleshooting. Debug logging can slow the game and fill the disk with large log files. Reset logging puts it back. Some mods ignore their own switches here; Log level, above, works for those, and Quiet all mods sets it to Normal for every mod.";
        const int Depth = 4;

        static readonly Regex Word = new Regex("[A-Z]+(?![a-z])|[A-Z]?[a-z]+|[0-9]+");
        static readonly HashSet<string> Words = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "debug", "debugging", "debuglog", "log", "logs", "logging", "logger", "loglevel", "trace", "tracing", "verbose" };

        /// <summary>Whether a setting is about logging, by the words in its path. The combat log is part of the game's screen.</summary>
        public static bool Matches(string key)
        {
            List<string> words = Word.Matches(key).Cast<Match>().Select(m => m.Value.ToLowerInvariant()).ToList();
            return words.Where((w, i) => Words.Contains(w) && !(w == "log" && i > 0 && words[i - 1] == "combat")).Any();
        }

        /// <summary>
        /// The mod's options with its logging settings last, under Section; null when it has neither. A key its author hides stays hidden.
        /// </summary>
        public static ModOptionsManifest Add(ModOptionsManifest options, string folder, string mods)
        {
            ModOptionsManifest m = options;
            if (m == null)
            {
                m = ModOptionsDiscovery.InspectModFolder(folder);       // a mod whose profile hides it
                if (m == null || m.IgnoreAll) return null;
                m.Options.Clear();
            }
            List<OptionDescriptor> logging = m.Options.Where(o => Matches(o.Key)).ToList();
            foreach (KeyValuePair<string, object> kv in Settings(m))
                if (Matches(kv.Key) && !ModOptionsDiscovery.IsKeyIgnored(kv.Key, m.IgnoreKeys) && !m.Options.Any(o => o.Key.Equals(kv.Key, StringComparison.OrdinalIgnoreCase)))
                    logging.Add(new OptionDescriptor
                    {
                        Key = kv.Key, Label = Label(kv.Key), Value = kv.Value, DefaultValue = kv.Value, ApplyMode = ApplyMode.Restart,
                        Type = kv.Value is bool ? OptionType.Bool : kv.Value is int || kv.Value is long ? OptionType.Int : kv.Value is string ? OptionType.String : OptionType.Float,
                    });
            if (logging.Count > 0)
            {
                m.Options.RemoveAll(logging.Contains);
                foreach (OptionDescriptor o in logging)
                {
                    o.Section = Section;
                    if (m.SourceKind == "auto") o.Label = Label(o.Key);     // the section no longer says which group it was in
                }
                m.Options.AddRange(logging);
                ModOptionsDefaults.Track(m, mods);
            }
            return m.Options.Count > 0 ? m : null;
        }

        /// <summary>Puts every mod's logging settings back to their defaults, and gives how many that changed.</summary>
        public static int Reset(IEnumerable<ModOptionsManifest> mods)
        {
            int n = 0;
            foreach (ModOptionsManifest m in mods)
            {
                ModOptionsStore.LoadValues(m);
                Dictionary<string, object> changes = ModOptionsDefaults.GetResetChanges(m);
                foreach (OptionDescriptor o in m.Options) if (o.Section != Section) changes.Remove(o.Key);
                ModOptionsStore.SaveValues(m, changes);
                n += changes.Count;
            }
            return n;
        }

        // The settings file's values by their dotted path. Lists are left out, as Mod Options does.
        static IEnumerable<KeyValuePair<string, object>> Settings(ModOptionsManifest m)
        {
            string path = m.SettingsFullPath;
            if (path == null || !File.Exists(path)) return new KeyValuePair<string, object>[0];
            if (string.Equals(m.SettingsFormat, "ini", StringComparison.OrdinalIgnoreCase))
                return MiniIni.Read(File.ReadAllText(path, Encoding.UTF8)).Select(kv => { bool b; return new KeyValuePair<string, object>(kv.Key, bool.TryParse(kv.Value, out b) ? (object)b : kv.Value); });
            JsonObject root = ModOptionsDiscovery.TryParseJsonFile(path);
            var found = new List<KeyValuePair<string, object>>();
            Walk(string.IsNullOrEmpty(m.JsonRootPath) ? root : ModOptionsDiscovery.ResolveJsonPath(root, m.JsonRootPath), "", 0, found);
            return found;
        }

        static void Walk(JsonObject o, string prefix, int depth, List<KeyValuePair<string, object>> found)
        {
            if (o == null || depth == Depth) return;
            foreach (KeyValuePair<string, object> kv in o)
            {
                if (kv.Value is JsonObject) Walk((JsonObject)kv.Value, prefix + kv.Key + ".", depth + 1, found);
                else if (kv.Value != null && !(kv.Value is List<object>)) found.Add(new KeyValuePair<string, object>(prefix + kv.Key, kv.Value));
            }
        }

        // "Debug.showHitLog" reads "Debug: Show Hit Log".
        static string Label(string key)
        {
            return string.Join(": ", key.Split('.').Select(p => string.Join(" ", Word.Matches(p).Cast<Match>().Select(m => char.ToUpperInvariant(m.Value[0]) + m.Value.Substring(1)))));
        }
    }
}
