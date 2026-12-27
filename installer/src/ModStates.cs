// The mods in an install's Mods folder, and turning one off without removing it (the Mod Options tab, here and in ../mac). The switch is
// ModTek's own: modstate.json in the mod's folder, which ModTek writes at every start and reads before it loads the mod.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ModOptions.Core;

namespace ReleaseGate
{
    sealed class ModEntry
    {
        public string Name, Id, Folder, Description;    // Id is mod.json's name, which Mod Options may show another way
        public string Dll;                      // its own code, or null
        public bool HasModJson;                 // ModTek loads it, so it can be turned off
        public bool Enabled = true;
        public bool Linked;                     // its folder is the mod pack's own
        public List<string> DependsOn = new List<string>();
        public ModOptionsManifest Options;      // null when it has no settings to show

        public string Title { get { return Name + (!Enabled ? " (off)" : Options != null ? " (" + Options.Options.Count + ")" : ""); } }
    }

    static class ModStates
    {
        const string StateFile = "modstate.json";
        const int Depth = 3;                    // ModTek looks in every subfolder; packs group mods one or two deep

        public static List<ModEntry> List(string mods, List<ModOptionsManifest> options)
        {
            var found = new List<ModEntry>();
            if (Directory.Exists(mods)) Walk(mods, false, 0, found);
            foreach (ModOptionsManifest o in options)
            {
                ModEntry m = found.FirstOrDefault(x => string.Equals(x.Folder, o.ModFolder, StringComparison.OrdinalIgnoreCase));
                if (m == null) found.Add(m = new ModEntry { Folder = o.ModFolder, Id = o.ModId });
                m.Name = o.ModName;
                m.Description = o.Description;
                m.Options = o;
            }
            foreach (ModEntry m in found)
            {
                ModOptionsManifest o = ModLogging.Add(m.Options, m.Folder, mods);
                if (o != null && m.Options == null) options.Add(o);
                m.Options = o;
            }
            return found.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>What the enabled mods in a Mods folder depend on that isn't a mod in it. ModTek doesn't load a mod that needs one of those.</summary>
        public static List<string> Missing(string mods, out int modCount)
        {
            var found = new List<ModEntry>();
            if (Directory.Exists(mods)) Walk(mods, false, 0, found);
            modCount = found.Count;
            var have = new HashSet<string>(found.Select(m => m.Id), StringComparer.OrdinalIgnoreCase) { "ModTek" };    // UCU's own, whatever the pack holds
            return found.Where(m => m.Enabled).SelectMany(m => m.DependsOn).Where(d => !have.Contains(d))
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToList();
        }

        static void Walk(string dir, bool linked, int depth, List<ModEntry> found)
        {
            string[] subs;
            try { subs = Directory.GetDirectories(dir); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return; }     // a link whose pack is gone: the Mods tab and Play say so
            foreach (string d in subs)
            {
                string name = Path.GetFileName(d);
                if (name.StartsWith(".") || depth == 0 && (name.Equals("ModTek", StringComparison.OrdinalIgnoreCase) || name == ModLogLevels.Folder)) continue;
                bool shared = linked || (File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0;
                if (File.Exists(Path.Combine(d, "mod.json")))
                {
                    JsonObject j = ModOptionsDiscovery.TryParseJsonFile(Path.Combine(d, "mod.json"));
                    if (j == null) continue;    // ModTek can't read it either
                    JsonObject state = ModOptionsDiscovery.TryParseJsonFile(Path.Combine(d, StateFile));
                    found.Add(new ModEntry
                    {
                        Name = j.GetString("Name") ?? name, Id = j.GetString("Name") ?? name, Dll = j.GetString("DLL") == null ? null : Path.Combine(d, j.GetString("DLL")), Folder = d, Description = j.GetString("Description"), HasModJson = true, Linked = shared,
                        Enabled = (state ?? j).GetBool("Enabled", true),
                        DependsOn = (j.GetArray("DependsOn") ?? new List<object>()).OfType<string>().ToList(),
                    });
                }
                else if (depth + 1 < Depth) Walk(d, shared, depth + 1, found);
            }
        }

        /// <summary>Turns a mod on or off from the game's next start, and says what that means for the others.</summary>
        public static string Set(ModEntry mod, bool on, List<ModEntry> all)
        {
            ModOptionsStore.WriteAtomicUtf8(Path.Combine(mod.Folder, StateFile), on ? "{\"Enabled\":true}" : "{\"Enabled\":false}");
            mod.Enabled = on;
            string text = mod.Name + (on ? " loads again" : " stays installed but won't load") + ", from the next time the game starts.";
            if (mod.Linked) text += " It is linked from the mod pack, so the same goes for the pack's own install.";
            if (on)
            {
                List<string> off = all.Where(m => !m.Enabled && mod.DependsOn.Contains(m.Id, StringComparer.OrdinalIgnoreCase)).Select(m => m.Name).ToList();
                return off.Count == 0 ? text : text + " It needs these mods, which are off: " + string.Join(", ", off) + ".";
            }
            // Whatever needs it, and whatever needs those.
            var gone = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { mod.Id };
            var lost = new List<string>();
            for (bool more = true; more;)
            {
                more = false;
                foreach (ModEntry m in all)
                    if (m.Enabled && !gone.Contains(m.Id) && m.DependsOn.Any(gone.Contains)) { gone.Add(m.Id); lost.Add(m.Name); more = true; }
            }
            return lost.Count == 0 ? text : text + " These mods need it and won't load either: " + string.Join(", ", lost) + ".";
        }
    }
}
