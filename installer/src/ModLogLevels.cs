// The log level of a mod that writes to the game's own log (Mods/.modtek/battletech_log.txt), chosen on the Mod Options tab. The choice is a
// small mod the launcher writes, Mods/UcuLogLevels, which merges the levels into the game's debug settings, so nothing of the mod or its
// pack changes. It is Hidden: ModTek then leaves it off the list that co-op compares between players. ModPacks moves it with the pack in
// use. Measured in game 2026-12-21: the levels apply once every mod has loaded, and a mod that sets its own level after that wins.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ModOptions.Core;

namespace ReleaseGate
{
    static class ModLogLevels
    {
        public const string Folder = "UcuLogLevels";
        public static readonly string[] Labels = { "Default", "Normal (no debug)", "Debug", "Trace (everything)" };
        static readonly string[] Values = { null, "Log", "Debug", "200" };      // 200 is ModTek's Trace. Log quiets a mod whose code starts at Trace, as many in BTAU do whatever their settings say
        const string ChoicesFile = "choices.json";
        const int MaxLines = 300000;
        static readonly Encoding Bytes = Encoding.GetEncoding(28591);    // one character a byte
        static readonly Regex Line = new Regex(@"^\S+ (?:\[ThreadId=\d+\] )?(\S+(?: \S+)*?) \[(?:TRACE|DEBUG|LOG|WARNING|ERROR|FATAL)\] ");
        static readonly Regex LevelSet = new Regex(@"Log Level of logger name=(.+?) changed from level=");

        /// <summary>The names the mod logs under in the game's log; none when it doesn't use the game's logging.</summary>
        public static List<string> Loggers(ModEntry mod, string dest) { return Loggers(mod, Seen(dest), new Lazy<string>(() => Game(dest))); }

        static List<string> Loggers(ModEntry mod, HashSet<string> seen, Lazy<string> game)
        {
            var none = new List<string>();
            if (mod.Dll == null || !File.Exists(mod.Dll)) return none;
            string dll = Bytes.GetString(File.ReadAllBytes(mod.Dll));
            if (dll.IndexOf("HBS.Logging", StringComparison.Ordinal) < 0) return none;
            string own = Path.GetFileNameWithoutExtension(mod.Dll);
            // Names from the last two runs' logs that this DLL holds as text and the game itself doesn't.
            List<string> names = seen.Where(n => n == own || n == mod.Id || Holds(dll, n)).ToList();
            names.RemoveAll(n => n == "ModTek" || Holds(game.Value, n));      // ModTek's own log is what bug reports need
            if (names.Count > 0) return names;
            // Not seen yet: most mods log under their own name.
            names = new[] { own, mod.Id }.Distinct().Where(n => Holds(dll, n)).ToList();
            return names.Count > 0 ? names : new List<string> { own };
        }

        /// <summary>The place in Labels of the mod's level.</summary>
        public static int Get(ModEntry mod, string mods)
        {
            JsonObject c = Choices(mods).GetObject(mod.Id);
            return c == null ? 0 : Math.Max(0, Array.IndexOf(Values, c.GetString("level")));
        }

        public static string Set(ModEntry mod, int level, List<string> loggers, string mods)
        {
            JsonObject old = Choices(mods), choices = new JsonObject();
            foreach (KeyValuePair<string, object> kv in old) if (kv.Key != mod.Id) choices.Set(kv.Key, kv.Value);
            if (level > 0) choices.Set(mod.Id, Obj("level", Values[level], "loggers", loggers.Cast<object>().ToList()));
            Write(choices, mods);
            return mod.Name + (level == 0 ? "'s log level is its own again" : " logs at " + Labels[level] + " to Mods/.modtek/battletech_log.txt (as " + string.Join(", ", loggers) + ")") + ", from the next time the game starts."
                + (level == 0 ? "" : " A mod that sets its own level late can still override this.");
        }

        /// <summary>Sets every mod that uses the game's logging to Normal, whatever was chosen before, and gives how many there are.</summary>
        public static int QuietAll(List<ModEntry> all, string dest)
        {
            HashSet<string> seen = Seen(dest);
            var game = new Lazy<string>(() => Game(dest));
            var choices = new JsonObject();
            foreach (ModEntry mod in all)
            {
                List<string> loggers = Loggers(mod, seen, game);
                if (loggers.Count > 0) choices.Set(mod.Id, Obj("level", "Log", "loggers", loggers.Cast<object>().ToList()));
            }
            Write(choices, OfficialMods.ModsDir(dest));
            return choices.Count;
        }

        /// <summary>Forgets every level, and gives how many there were.</summary>
        public static int Reset(string mods)
        {
            int n = Choices(mods).Count;
            Write(new JsonObject(), mods);
            return n;
        }

        static JsonObject Choices(string mods) { return ModOptionsDiscovery.TryParseJsonFile(Path.Combine(mods, Folder, ChoicesFile)) ?? new JsonObject(); }

        static void Write(JsonObject choices, string mods)
        {
            string dir = Path.Combine(mods, Folder);
            if (choices.Count == 0)
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                return;
            }
            var steps = new List<object>();
            foreach (KeyValuePair<string, object> kv in choices)
                foreach (object logger in ((JsonObject)kv.Value).GetArray("loggers"))
                    steps.Add(Obj("JSONPath", "loggerLevels", "Action", "ArrayAdd", "Value", Obj("k", logger, "v", ((JsonObject)kv.Value).GetString("level"))));
            ModOptionsStore.WriteAtomicUtf8(Path.Combine(dir, "levels.json"), MiniJson.Serialize(Obj("TargetID", "settings", "TargetType", "DebugSettings", "Instructions", steps)));
            ModOptionsStore.WriteAtomicUtf8(Path.Combine(dir, ChoicesFile), MiniJson.Serialize(choices));
            ModOptionsStore.WriteAtomicUtf8(Path.Combine(dir, "mod.json"), MiniJson.Serialize(Obj("Name", Folder, "Enabled", true, "Hidden", true, "Version", "1.0.0",
                "Description", "The log levels chosen in the UCU launcher, on the Mod Options tab.", "Manifest", new List<object> { Obj("Type", "AdvancedJSONMerge", "Path", "levels.json") })));
        }

        static JsonObject Obj(params object[] pairs)
        {
            var o = new JsonObject();
            for (int i = 0; i < pairs.Length; i += 2) o.Set((string)pairs[i], pairs[i + 1]);
            return o;
        }

        static IEnumerable<string> ManagedFolders(string dest)
        {
            return new[] { "Managed", "BattleTech_Data/Managed", "BattleTech.app/Contents/Resources/Data/Managed" }.Select(d => Path.Combine(dest, d));
        }

        static string Game(string dest)
        {
            return string.Concat(new[] { "Assembly-CSharp.dll", "Assembly-CSharp-firstpass.dll" }.SelectMany(f => ManagedFolders(dest).Select(d => Path.Combine(d, f)))
                .Where(File.Exists).Select(f => Bytes.GetString(File.ReadAllBytes(f))));
        }

        // The loggers named in the logs of the last two starts.
        static HashSet<string> Seen(string dest)
        {
            var names = new HashSet<string>();
            foreach (string f in new[] { "battletech_log.txt", "battletech_log.txt.1" })
            {
                string path = Path.Combine(OfficialMods.ModsDir(dest), ".modtek", f);
                if (!File.Exists(path)) continue;
                using (var r = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)))     // the game may have it open
                {
                    string l;
                    for (int n = 0; n < MaxLines && (l = r.ReadLine()) != null; n++)
                        foreach (Match m in new[] { Line.Match(l), LevelSet.Match(l) }) if (m.Success) names.Add(m.Groups[1].Value);
                }
            }
            return names;
        }

        // Whether a .NET DLL holds exactly this text: its text heap has each as its byte length, then UTF-16.
        static bool Holds(string dll, string text)
        {
            return text.Length < 64 && dll.IndexOf((char)(2 * text.Length + 1) + string.Concat(text.Select(c => c + "\0")), StringComparison.Ordinal) >= 0;
        }
    }
}
