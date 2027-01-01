// Synced from BATTLETECH-Unofficial-Community-Update/Mod-Options (src/ModOptions.Core/ModOptionsCore.cs).
// Edit upstream there rather than diverging here.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ModOptions.Core
{
    public enum ApplyMode { Live = 0, NextLoad = 1, Restart = 2 }

    public enum OptionType { Bool = 0, Int = 1, Float = 2, String = 3, Enum = 4 }

    public sealed class OptionDescriptor
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public string Tooltip { get; set; }
        public string Section { get; set; }
        public OptionType Type { get; set; }
        public object DefaultValue { get; set; }
        /// <summary>True when an author or profile descriptor supplied "default"; otherwise the default comes from the snapshot in ModOptionsDefaults.</summary>
        public bool HasDeclaredDefault { get; set; }
        public object Value { get; set; }
        public string[] Choices { get; set; }
        public ApplyMode ApplyMode { get; set; }
        public string ReflectType { get; set; }
        public string ReflectMember { get; set; }
    }

    public sealed class ModOptionsManifest
    {
        public string ModId { get; set; }
        public string ModName { get; set; }
        public string Description { get; set; }
        public string ModFolder { get; set; }
        public string SettingsFile { get; set; }
        public string SettingsFormat { get; set; } // "mod.json", "json", "ini"
        public string JsonRootPath { get; set; }   // e.g. "Settings" for mod.json
        public bool IgnoreAll { get; set; }
        public HashSet<string> IgnoreKeys { get; private set; }
        public List<OptionDescriptor> Options { get; private set; }
        public string SourceKind { get; set; }     // "author", "profile", "auto"
        public string ModVersion { get; set; }     // mod.json "Version"
        public string DefaultsFile { get; set; }   // <Mods>/.modoptions/defaults/<ModId>.json, set by ScanMods

        public ModOptionsManifest()
        {
            IgnoreKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Options = new List<OptionDescriptor>();
        }

        public string SettingsFullPath
        {
            get
            {
                if (string.IsNullOrEmpty(ModFolder) || string.IsNullOrEmpty(SettingsFile))
                    return null;
                return Path.GetFullPath(Path.Combine(ModFolder, SettingsFile));
            }
        }
    }

    /// <summary>Order-preserving JSON object backed by a single key/value list.</summary>
    public sealed class JsonObject : IEnumerable<KeyValuePair<string, object>>
    {
        private readonly List<KeyValuePair<string, object>> _entries = new List<KeyValuePair<string, object>>();

        public int Count { get { return _entries.Count; } }

        private int IndexOf(string key)
        {
            if (key == null) return -1;
            for (int i = 0; i < _entries.Count; i++)
                if (string.Equals(_entries[i].Key, key, StringComparison.Ordinal)) return i;
            for (int i = 0; i < _entries.Count; i++)
                if (string.Equals(_entries[i].Key, key, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        public bool TryGetValue(string key, out object value)
        {
            int idx = IndexOf(key);
            if (idx >= 0) { value = _entries[idx].Value; return true; }
            value = null;
            return false;
        }

        public void Set(string key, object value)
        {
            if (key == null) throw new ArgumentNullException("key");
            int idx = IndexOf(key);
            if (idx >= 0)
                _entries[idx] = new KeyValuePair<string, object>(_entries[idx].Key, value);
            else
                _entries.Add(new KeyValuePair<string, object>(key, value));
        }

        public string GetString(string key, string fallback = null)
        {
            object v;
            return TryGetValue(key, out v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) : fallback;
        }

        public bool GetBool(string key, bool fallback = false)
        {
            object v;
            if (!TryGetValue(key, out v) || v == null) return fallback;
            if (v is bool) return (bool)v;
            bool parsed;
            return bool.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), out parsed) ? parsed : fallback;
        }

        public JsonObject GetObject(string key)
        {
            object v;
            return TryGetValue(key, out v) ? v as JsonObject : null;
        }

        public List<object> GetArray(string key)
        {
            object v;
            return TryGetValue(key, out v) ? v as List<object> : null;
        }

        public IEnumerator<KeyValuePair<string, object>> GetEnumerator() { return _entries.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return _entries.GetEnumerator(); }
    }

    /// <summary>Zero-dependency JSON parser/writer supporting UTF-8 BOM, // and /* */ comments, and trailing commas.</summary>
    public static class MiniJson
    {
        public static object Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            if (text[0] == '\uFEFF') text = text.Substring(1);
            int pos = 0;
            SkipTrivia(text, ref pos);
            return pos >= text.Length ? null : ParseValue(text, ref pos);
        }

        public static string Serialize(object value)
        {
            var sb = new StringBuilder();
            WriteValue(sb, value, 0);
            sb.AppendLine();
            return sb.ToString();
        }

        private static void SkipTrivia(string s, ref int pos)
        {
            while (pos < s.Length)
            {
                char c = s[pos];
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n') { pos++; continue; }
                if (c == '/' && pos + 1 < s.Length)
                {
                    if (s[pos + 1] == '/') { pos += 2; while (pos < s.Length && s[pos] != '\n') pos++; continue; }
                    if (s[pos + 1] == '*')
                    {
                        pos += 2;
                        while (pos + 1 < s.Length && !(s[pos] == '*' && s[pos + 1] == '/')) pos++;
                        pos = Math.Min(s.Length, pos + 2);
                        continue;
                    }
                }
                break;
            }
        }

        private static object ParseValue(string s, ref int pos)
        {
            SkipTrivia(s, ref pos);
            if (pos >= s.Length) throw new FormatException("Unexpected end of JSON.");
            char c = s[pos];
            if (c == '{') return ParseObject(s, ref pos);
            if (c == '[') return ParseArray(s, ref pos);
            if (c == '"') return ParseString(s, ref pos);
            if (c == 't' && MatchLiteral(s, ref pos, "true")) return true;
            if (c == 'f' && MatchLiteral(s, ref pos, "false")) return false;
            if (c == 'n' && MatchLiteral(s, ref pos, "null")) return null;
            if (c == '-' || (c >= '0' && c <= '9')) return ParseNumber(s, ref pos);
            throw new FormatException("Unexpected token '" + c + "' at position " + pos + ".");
        }

        private static bool MatchLiteral(string s, ref int pos, string literal)
        {
            if (pos + literal.Length > s.Length) return false;
            for (int i = 0; i < literal.Length; i++)
                if (s[pos + i] != literal[i]) return false;
            if (pos + literal.Length < s.Length && char.IsLetterOrDigit(s[pos + literal.Length]))
                return false;
            pos += literal.Length;
            return true;
        }

        private static JsonObject ParseObject(string s, ref int pos)
        {
            var obj = new JsonObject();
            pos++;
            while (true)
            {
                SkipTrivia(s, ref pos);
                if (pos >= s.Length) throw new FormatException("Unterminated JSON object.");
                if (s[pos] == '}') { pos++; return obj; }
                string key = ParseString(s, ref pos);
                SkipTrivia(s, ref pos);
                if (pos >= s.Length || s[pos] != ':') throw new FormatException("Expected ':' after key '" + key + "'.");
                pos++;
                obj.Set(key, ParseValue(s, ref pos));
                if (!ConsumeSeparatorOrEnd(s, ref pos, '}')) continue;
                return obj;
            }
        }

        private static List<object> ParseArray(string s, ref int pos)
        {
            var list = new List<object>();
            pos++;
            while (true)
            {
                SkipTrivia(s, ref pos);
                if (pos >= s.Length) throw new FormatException("Unterminated JSON array.");
                if (s[pos] == ']') { pos++; return list; }
                list.Add(ParseValue(s, ref pos));
                if (!ConsumeSeparatorOrEnd(s, ref pos, ']')) continue;
                return list;
            }
        }

        private static bool ConsumeSeparatorOrEnd(string s, ref int pos, char endChar)
        {
            SkipTrivia(s, ref pos);
            if (pos < s.Length && s[pos] == ',')
            {
                pos++;
                SkipTrivia(s, ref pos);
                if (pos < s.Length && s[pos] == endChar) { pos++; return true; }
                return false;
            }
            if (pos < s.Length && s[pos] == endChar) { pos++; return true; }
            throw new FormatException("Expected ',' or '" + endChar + "' at position " + pos + ".");
        }

        private static string ParseString(string s, ref int pos)
        {
            if (pos >= s.Length || s[pos] != '"') throw new FormatException("Expected '\"' at position " + pos + ".");
            pos++;
            var sb = new StringBuilder();
            while (pos < s.Length)
            {
                char c = s[pos++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (pos >= s.Length) throw new FormatException("Unterminated escape in string.");
                char esc = s[pos++];
                switch (esc)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (pos + 4 > s.Length) throw new FormatException("Incomplete unicode escape.");
                        sb.Append((char)int.Parse(s.Substring(pos, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        pos += 4;
                        break;
                    default: sb.Append(esc); break;
                }
            }
            throw new FormatException("Unterminated JSON string.");
        }

        private static object ParseNumber(string s, ref int pos)
        {
            int start = pos;
            if (s[pos] == '-') pos++;
            while (pos < s.Length && char.IsDigit(s[pos])) pos++;
            bool isFloat = false;
            if (pos < s.Length && s[pos] == '.') { isFloat = true; pos++; while (pos < s.Length && char.IsDigit(s[pos])) pos++; }
            if (pos < s.Length && (s[pos] == 'e' || s[pos] == 'E'))
            {
                isFloat = true;
                pos++;
                if (pos < s.Length && (s[pos] == '+' || s[pos] == '-')) pos++;
                while (pos < s.Length && char.IsDigit(s[pos])) pos++;
            }
            string raw = s.Substring(start, pos - start);
            long l;
            if (!isFloat && long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out l)) return l;
            double d;
            if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return d;
            throw new FormatException("Invalid JSON number '" + raw + "'.");
        }

        private static void WriteValue(StringBuilder sb, object value, int indent)
        {
            if (value == null) { sb.Append("null"); return; }
            if (value is bool) { sb.Append(((bool)value) ? "true" : "false"); return; }
            if (value is string) { WriteString(sb, (string)value); return; }
            if (value is int || value is long) { sb.Append(Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture)); return; }
            if (value is float || value is double || value is decimal)
            {
                double d = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                if (double.IsNaN(d) || double.IsInfinity(d)) { sb.Append("0"); return; }
                string fmt = d.ToString("G15", CultureInfo.InvariantCulture);
                if (fmt.IndexOf('.') < 0 && fmt.IndexOf('E') < 0 && fmt.IndexOf('e') < 0) fmt += ".0";
                sb.Append(fmt);
                return;
            }
            var obj = value as JsonObject;
            if (obj != null)
            {
                if (obj.Count == 0) { sb.Append("{}"); return; }
                sb.Append('{').AppendLine();
                int i = 0;
                foreach (var kv in obj)
                {
                    sb.Append(' ', (indent + 1) * 2);
                    WriteString(sb, kv.Key);
                    sb.Append(": ");
                    WriteValue(sb, kv.Value, indent + 1);
                    if (++i < obj.Count) sb.Append(',');
                    sb.AppendLine();
                }
                sb.Append(' ', indent * 2).Append('}');
                return;
            }
            var list = value as IList;
            if (list != null)
            {
                if (list.Count == 0) { sb.Append("[]"); return; }
                bool compact = list.Count <= 6 && list.Cast<object>().All(v => !(v is JsonObject) && !(v is IList));
                sb.Append('[');
                if (!compact) sb.AppendLine();
                for (int i = 0; i < list.Count; i++)
                {
                    if (!compact) sb.Append(' ', (indent + 1) * 2);
                    WriteValue(sb, list[i], indent + 1);
                    if (i + 1 < list.Count) sb.Append(compact ? ", " : ",");
                    if (!compact) sb.AppendLine();
                }
                if (!compact) sb.Append(' ', indent * 2);
                sb.Append(']');
                return;
            }
            WriteString(sb, Convert.ToString(value, CultureInfo.InvariantCulture));
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }

    /// <summary>Comment-preserving INI parser and writer supporting [Section] and Key=Value.</summary>
    public static class MiniIni
    {
        public static Dictionary<string, string> Read(string content)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(content)) return result;
            string section = "";
            string[] lines = content.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string t = lines[i].Trim();
                if (t.Length == 0 || t[0] == ';' || t[0] == '#') continue;
                if (t[0] == '[' && t[t.Length - 1] == ']') { section = t.Substring(1, t.Length - 2).Trim(); continue; }
                int eq = t.IndexOf('=');
                if (eq <= 0) continue;
                string fullKey = (section.Length > 0 ? section + "." : "") + t.Substring(0, eq).Trim();
                result[fullKey] = t.Substring(eq + 1).Trim();
            }
            return result;
        }

        public static string Update(string content, IDictionary<string, string> updates)
        {
            string eol = (content != null && content.IndexOf("\r\n", StringComparison.Ordinal) >= 0) ? "\r\n" : "\n";
            var lines = string.IsNullOrEmpty(content)
                ? new List<string>()
                : new List<string>(content.Replace("\r\n", "\n").Split('\n'));
            if (lines.Count > 0 && lines[lines.Count - 1] == "") lines.RemoveAt(lines.Count - 1);

            var remaining = new Dictionary<string, string>(updates, StringComparer.OrdinalIgnoreCase);
            string section = "";
            for (int i = 0; i < lines.Count; i++)
            {
                string raw = lines[i], t = raw.Trim();
                if (t.Length == 0 || t[0] == ';' || t[0] == '#') continue;
                if (t[0] == '[' && t[t.Length - 1] == ']') { section = t.Substring(1, t.Length - 2).Trim(); continue; }
                int eq = raw.IndexOf('=');
                if (eq <= 0) continue;
                string keyPart = raw.Substring(0, eq);
                string fullKey = (section.Length > 0 ? section + "." : "") + keyPart.Trim();
                string newVal;
                if (remaining.TryGetValue(fullKey, out newVal))
                {
                    lines[i] = keyPart + (keyPart.EndsWith(" ", StringComparison.Ordinal) ? "= " : "=") + (newVal ?? "");
                    remaining.Remove(fullKey);
                }
            }

            foreach (var secGroup in remaining.GroupBy(kv =>
            {
                int dot = kv.Key.LastIndexOf('.');
                return dot > 0 ? kv.Key.Substring(0, dot) : "";
            }, StringComparer.OrdinalIgnoreCase))
            {
                if (secGroup.Key.Length > 0) lines.Add("[" + secGroup.Key + "]");
                foreach (var kv in secGroup)
                {
                    int dot = kv.Key.LastIndexOf('.');
                    string k = dot > 0 ? kv.Key.Substring(dot + 1) : kv.Key;
                    lines.Add(k + "=" + (kv.Value ?? ""));
                }
            }
            return string.Join(eol, lines.ToArray()) + eol;
        }
    }

    public static class ModOptionsDiscovery
    {
        private const int MaxAutoDepth = 3;
        private const int MaxAutoEntriesPerMod = 80;

        private static readonly HashSet<string> SkipModFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".modtek", ".port", "ModTek", "ModOptions", "UCU Official Mods"
        };

        private static readonly string[] StandaloneJsonNames =
        {
            "settings.user.json", "settings.json", "Settings.json", "config.json", "options.json"
        };

        private static readonly string[] SkipJsonSuffixes =
        {
            ".help.json", ".last.json", ".legacy.json", ".loaded.json", ".backup.json"
        };

        private static readonly HashSet<string> SkipIniNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "desktop.ini", "doorstop_config.ini"
        };

        public static List<ModOptionsManifest> ScanMods(string modsDir, string profilesDir = null, IEnumerable<string> runtimeIgnoredMods = null, Func<string, IEnumerable<string>> runtimeIgnoredKeys = null)
        {
            var results = new List<ModOptionsManifest>();
            if (string.IsNullOrEmpty(modsDir) || !Directory.Exists(modsDir)) return results;

            var runtimeModSet = runtimeIgnoredMods != null
                ? new HashSet<string>(runtimeIgnoredMods, StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var candidateDirs = new List<string>();
            CollectSubdirs(modsDir, candidateDirs, SkipModFolders);
            CollectSubdirs(Path.Combine(modsDir, "UCU Official Mods"), candidateDirs, SkipModFolders);

            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < candidateDirs.Count; i++)
            {
                ModOptionsManifest manifest;
                try { manifest = InspectModFolder(candidateDirs[i], profilesDir, runtimeModSet, runtimeIgnoredKeys); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { continue; }     // a link that leads nowhere, which Directory.Exists still finds: the other mods are listed
                if (manifest == null || manifest.IgnoreAll || manifest.Options.Count == 0 || !seenIds.Add(manifest.ModId))
                    continue;
                ModOptionsStore.LoadValues(manifest);
                ModOptionsDefaults.Track(manifest, modsDir);
                results.Add(manifest);
            }

            results.Sort((a, b) => string.Compare(a.ModName, b.ModName, StringComparison.OrdinalIgnoreCase));
            return results;
        }

        private static void CollectSubdirs(string parent, List<string> target, HashSet<string> skipNames)
        {
            if (!Directory.Exists(parent)) return;
            string[] dirs = Directory.GetDirectories(parent);
            Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < dirs.Length; i++)
            {
                string name = Path.GetFileName(dirs[i]);
                if (!name.StartsWith(".", StringComparison.Ordinal) && !skipNames.Contains(name))
                    target.Add(dirs[i]);
            }
        }

        public static ModOptionsManifest InspectModFolder(string modFolder, string profilesDir = null, HashSet<string> runtimeIgnoredMods = null, Func<string, IEnumerable<string>> runtimeIgnoredKeys = null)
        {
            if (string.IsNullOrEmpty(modFolder) || !Directory.Exists(modFolder)) return null;

            string folderName = Path.GetFileName(modFolder);
            JsonObject modJson = TryParseJsonFile(Path.Combine(modFolder, "mod.json"));
            string modId = modJson != null ? (modJson.GetString("Name") ?? folderName) : folderName;
            if (string.Equals(modId, "ModOptions", StringComparison.OrdinalIgnoreCase)) return null;
            if (runtimeIgnoredMods != null && runtimeIgnoredMods.Contains(modId)) return null;

            JsonObject authorFile = TryParseJsonFile(Path.Combine(modFolder, "modoptions.json"));
            JsonObject inlineAuthor = modJson != null ? modJson.GetObject("ModOptions") : null;

            var manifest = new ModOptionsManifest
            {
                ModId = modId,
                ModName = modId,
                Description = modJson != null ? modJson.GetString("Description") : null,
                ModVersion = modJson != null ? modJson.GetString("Version") : null,
                ModFolder = modFolder
            };

            if ((authorFile != null && authorFile.GetBool("ignoreAll")) || (inlineAuthor != null && inlineAuthor.GetBool("ignoreAll")))
            {
                manifest.IgnoreAll = true;
                return manifest;
            }

            CollectIgnoreKeys(authorFile, manifest.IgnoreKeys);
            CollectIgnoreKeys(inlineAuthor, manifest.IgnoreKeys);
            if (runtimeIgnoredKeys != null)
            {
                IEnumerable<string> extra = runtimeIgnoredKeys(modId);
                if (extra != null)
                    foreach (string k in extra)
                        if (!string.IsNullOrWhiteSpace(k)) manifest.IgnoreKeys.Add(k.Trim());
            }

            ApplyMetaOverride(manifest, inlineAuthor);
            ApplyMetaOverride(manifest, authorFile);

            List<object> authorOptions = (authorFile != null ? authorFile.GetArray("options") : null)
                ?? (inlineAuthor != null ? inlineAuthor.GetArray("options") : null);
            if (authorOptions != null && authorOptions.Count > 0)
            {
                if (string.IsNullOrEmpty(manifest.SettingsFile)) InferSettingsTarget(manifest, modJson);
                if (string.IsNullOrEmpty(manifest.SettingsFile)) return null;
                manifest.SourceKind = "author";
                BuildOptionsFromDescriptorArray(manifest, authorOptions);
                return manifest;
            }

            JsonObject profileObj = LoadProfileObject(profilesDir, modId);
            if (profileObj != null)
            {
                if (profileObj.GetBool("ignoreAll")) { manifest.IgnoreAll = true; return manifest; }
                CollectIgnoreKeys(profileObj, manifest.IgnoreKeys);
                if (string.IsNullOrEmpty(manifest.SettingsFile)) ApplyMetaOverride(manifest, profileObj);
                if (string.IsNullOrEmpty(manifest.SettingsFile)) InferSettingsTarget(manifest, modJson);
                List<object> profOptions = profileObj.GetArray("options");
                if (profOptions != null && profOptions.Count > 0 && !string.IsNullOrEmpty(manifest.SettingsFile))
                {
                    manifest.SourceKind = "profile";
                    BuildOptionsFromDescriptorArray(manifest, profOptions);
                    return manifest;
                }
            }

            if (string.IsNullOrEmpty(manifest.SettingsFile)) InferSettingsTarget(manifest, modJson);
            if (string.IsNullOrEmpty(manifest.SettingsFile)) return null;

            manifest.SourceKind = "auto";
            AutoDiscoverOptions(manifest, modJson);
            return manifest;
        }

        private static JsonObject LoadProfileObject(string profilesDir, string modId)
        {
            if (string.IsNullOrEmpty(profilesDir) || !Directory.Exists(profilesDir)) return null;
            string expectedName = SanitizeFileName(modId) + ".json";
            string exact = Path.Combine(profilesDir, expectedName);
            if (File.Exists(exact)) return TryParseJsonFile(exact);

            // Case-insensitive fallback for Linux/macOS and casing differences (e.g. ColourfulFlashPoints vs ColourfulFlashpoints).
            string[] files = Directory.GetFiles(profilesDir, "*.json");
            for (int i = 0; i < files.Length; i++)
                if (string.Equals(Path.GetFileName(files[i]), expectedName, StringComparison.OrdinalIgnoreCase))
                    return TryParseJsonFile(files[i]);
            return null;
        }

        private static void ApplyMetaOverride(ModOptionsManifest manifest, JsonObject obj)
        {
            if (obj == null) return;
            string name = obj.GetString("name") ?? obj.GetString("displayName");
            if (!string.IsNullOrWhiteSpace(name)) manifest.ModName = name;
            string desc = obj.GetString("description");
            if (!string.IsNullOrWhiteSpace(desc)) manifest.Description = desc;
            string sf = obj.GetString("settingsFile");
            if (!string.IsNullOrWhiteSpace(sf)) manifest.SettingsFile = sf;
            string fmt = obj.GetString("settingsFormat");
            if (!string.IsNullOrWhiteSpace(fmt)) manifest.SettingsFormat = fmt.ToLowerInvariant();
            object rootPath;
            if (obj.TryGetValue("jsonRootPath", out rootPath) && rootPath != null)
                manifest.JsonRootPath = Convert.ToString(rootPath, CultureInfo.InvariantCulture);
        }

        private static void CollectIgnoreKeys(JsonObject obj, HashSet<string> target)
        {
            if (obj == null) return;
            List<object> arr = obj.GetArray("ignore");
            if (arr == null) return;
            for (int i = 0; i < arr.Count; i++)
            {
                string s = arr[i] as string;
                if (!string.IsNullOrWhiteSpace(s)) target.Add(s.Trim());
            }
        }

        private static void InferSettingsTarget(ModOptionsManifest manifest, JsonObject modJson)
        {
            string bestStandalone = null;
            int bestStandaloneScalars = 0;

            var jsonCandidates = new List<string>();
            for (int i = 0; i < StandaloneJsonNames.Length; i++)
            {
                string p = Path.Combine(manifest.ModFolder, StandaloneJsonNames[i]);
                if (File.Exists(p)) jsonCandidates.Add(StandaloneJsonNames[i]);
            }
            string[] extraSettings = Directory.GetFiles(manifest.ModFolder, "*Settings.json");
            Array.Sort(extraSettings, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < extraSettings.Length; i++)
            {
                string fn = Path.GetFileName(extraSettings[i]);
                if (!SkipJsonSuffixes.Any(suf => fn.EndsWith(suf, StringComparison.OrdinalIgnoreCase)) &&
                    !jsonCandidates.Any(c => string.Equals(c, fn, StringComparison.OrdinalIgnoreCase)))
                    jsonCandidates.Add(fn);
            }

            for (int i = 0; i < jsonCandidates.Count; i++)
            {
                JsonObject parsed = TryParseJsonFile(Path.Combine(manifest.ModFolder, jsonCandidates[i]));
                int count = CountScalarLeaves(parsed, 0);
                if (count > bestStandaloneScalars)
                {
                    bestStandalone = jsonCandidates[i];
                    bestStandaloneScalars = count;
                }
            }

            JsonObject modSettings = modJson != null ? modJson.GetObject("Settings") : null;
            int modSettingsScalars = CountScalarLeaves(modSettings, 0);

            // Prefer whichever source actually holds settings; on ties, prefer standalone file (e.g. BiggerDrops).
            if (bestStandalone != null && (bestStandaloneScalars >= modSettingsScalars || modSettingsScalars <= 1))
            {
                manifest.SettingsFile = bestStandalone;
                manifest.SettingsFormat = "json";
                manifest.JsonRootPath = manifest.JsonRootPath ?? "";
                return;
            }
            if (modSettingsScalars > 0)
            {
                manifest.SettingsFile = "mod.json";
                manifest.SettingsFormat = "mod.json";
                manifest.JsonRootPath = "Settings";
                return;
            }

            string[] iniFiles = Directory.GetFiles(manifest.ModFolder, "*.ini");
            Array.Sort(iniFiles, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < iniFiles.Length; i++)
            {
                string fn = Path.GetFileName(iniFiles[i]);
                if (!SkipIniNames.Contains(fn)) { manifest.SettingsFile = fn; manifest.SettingsFormat = "ini"; return; }
            }
        }

        private static int CountScalarLeaves(JsonObject obj, int depth)
        {
            if (obj == null || depth > MaxAutoDepth) return 0;
            int count = 0;
            foreach (var kv in obj)
            {
                if (kv.Value == null || kv.Value is IList) continue;
                var nested = kv.Value as JsonObject;
                if (nested != null)
                {
                    if (depth + 1 <= MaxAutoDepth && nested.Count <= 40)
                        count += CountScalarLeaves(nested, depth + 1);
                }
                else
                {
                    count++;
                }
            }
            return count;
        }

        private static void BuildOptionsFromDescriptorArray(ModOptionsManifest manifest, List<object> arr)
        {
            for (int i = 0; i < arr.Count; i++)
            {
                var d = arr[i] as JsonObject;
                if (d == null) continue;
                string key = d.GetString("key");
                if (string.IsNullOrWhiteSpace(key) || IsKeyIgnored(key, manifest.IgnoreKeys)) continue;

                OptionType type = ParseOptionType(d.GetString("type"));
                string[] choices = null;
                List<object> choicesList = d.GetArray("choices");
                if (choicesList != null && choicesList.Count > 0)
                {
                    choices = choicesList.Where(c => c != null).Select(c => Convert.ToString(c, CultureInfo.InvariantCulture)).ToArray();
                    type = OptionType.Enum;
                }

                object defVal;
                bool hasDefault = d.TryGetValue("default", out defVal) && defVal != null;
                manifest.Options.Add(new OptionDescriptor
                {
                    Key = key,
                    Label = d.GetString("label") ?? HumanizeKey(key),
                    Tooltip = d.GetString("tooltip"),
                    Section = d.GetString("section") ?? SectionFromKey(key),
                    Type = type,
                    DefaultValue = defVal,
                    HasDeclaredDefault = hasDefault,
                    Value = defVal,
                    Choices = choices,
                    ApplyMode = ParseApplyMode(d.GetString("applyMode")),
                    ReflectType = d.GetString("reflectType"),
                    ReflectMember = d.GetString("reflectMember")
                });
            }
        }

        private static void AutoDiscoverOptions(ModOptionsManifest manifest, JsonObject modJson)
        {
            string fullPath = manifest.SettingsFullPath;
            if (string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath)) return;

            if (string.Equals(manifest.SettingsFormat, "ini", StringComparison.OrdinalIgnoreCase))
            {
                Dictionary<string, string> ini = MiniIni.Read(File.ReadAllText(fullPath, Encoding.UTF8));
                foreach (var kv in ini)
                {
                    if (manifest.Options.Count >= MaxAutoEntriesPerMod) break;
                    if (IsKeyIgnored(kv.Key, manifest.IgnoreKeys)) continue;
                    OptionType t;
                    object val = InferScalarFromIniString(kv.Value, out t);
                    manifest.Options.Add(new OptionDescriptor
                    {
                        Key = kv.Key,
                        Label = HumanizeKey(kv.Key),
                        Section = SectionFromKey(kv.Key),
                        Type = t,
                        DefaultValue = val,
                        Value = val,
                        ApplyMode = ApplyMode.Restart
                    });
                }
                return;
            }

            JsonObject root = string.Equals(manifest.SettingsFormat, "mod.json", StringComparison.OrdinalIgnoreCase) && modJson != null
                ? modJson : TryParseJsonFile(fullPath);
            JsonObject target = string.IsNullOrEmpty(manifest.JsonRootPath) ? root : ResolveJsonPath(root, manifest.JsonRootPath);
            WalkJsonOptions(target, "", 0, manifest);
        }

        private static void WalkJsonOptions(JsonObject obj, string prefix, int depth, ModOptionsManifest manifest)
        {
            if (obj == null || depth > MaxAutoDepth || obj.Count > MaxAutoEntriesPerMod) return;
            foreach (var kv in obj)
            {
                if (manifest.Options.Count >= MaxAutoEntriesPerMod) return;
                string fullKey = string.IsNullOrEmpty(prefix) ? kv.Key : prefix + "." + kv.Key;
                if (IsKeyIgnored(fullKey, manifest.IgnoreKeys) || kv.Value == null || kv.Value is IList) continue;

                var nested = kv.Value as JsonObject;
                if (nested != null)
                {
                    if (depth + 1 <= MaxAutoDepth && nested.Count > 0 && nested.Count <= 40)
                        WalkJsonOptions(nested, fullKey, depth + 1, manifest);
                    continue;
                }

                OptionType t = kv.Value is bool ? OptionType.Bool
                    : (kv.Value is int || kv.Value is long) ? OptionType.Int
                    : (kv.Value is float || kv.Value is double || kv.Value is decimal) ? OptionType.Float
                    : OptionType.String;

                manifest.Options.Add(new OptionDescriptor
                {
                    Key = fullKey,
                    Label = HumanizeKey(kv.Key),
                    Section = string.IsNullOrEmpty(prefix) ? "General" : prefix,
                    Type = t,
                    DefaultValue = kv.Value,
                    Value = kv.Value,
                    ApplyMode = ApplyMode.Restart
                });
            }
        }

        public static bool IsKeyIgnored(string key, HashSet<string> ignoreKeys)
        {
            if (string.IsNullOrEmpty(key) || ignoreKeys == null || ignoreKeys.Count == 0) return false;
            if (ignoreKeys.Contains(key)) return true;
            foreach (string pattern in ignoreKeys)
            {
                if (pattern.EndsWith(".*", StringComparison.Ordinal))
                {
                    string prefix = pattern.Substring(0, pattern.Length - 1);
                    if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(key, pattern.Substring(0, pattern.Length - 2), StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            return false;
        }

        private static object InferScalarFromIniString(string raw, out OptionType type)
        {
            if (string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase)) { type = OptionType.Bool; return true; }
            if (string.Equals(raw, "false", StringComparison.OrdinalIgnoreCase)) { type = OptionType.Bool; return false; }
            long l;
            if (long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out l)) { type = OptionType.Int; return l; }
            double d;
            if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) { type = OptionType.Float; return d; }
            type = OptionType.String;
            return raw ?? "";
        }

        private static OptionType ParseOptionType(string raw)
        {
            if (string.Equals(raw, "bool", StringComparison.OrdinalIgnoreCase)) return OptionType.Bool;
            if (string.Equals(raw, "int", StringComparison.OrdinalIgnoreCase)) return OptionType.Int;
            if (string.Equals(raw, "float", StringComparison.OrdinalIgnoreCase)) return OptionType.Float;
            if (string.Equals(raw, "enum", StringComparison.OrdinalIgnoreCase)) return OptionType.Enum;
            return OptionType.String;
        }

        private static ApplyMode ParseApplyMode(string raw)
        {
            if (string.Equals(raw, "live", StringComparison.OrdinalIgnoreCase)) return ApplyMode.Live;
            if (string.Equals(raw, "nextLoad", StringComparison.OrdinalIgnoreCase)) return ApplyMode.NextLoad;
            return ApplyMode.Restart;
        }

        private static string SectionFromKey(string key)
        {
            int dot = string.IsNullOrEmpty(key) ? -1 : key.LastIndexOf('.');
            return dot > 0 ? key.Substring(0, dot) : "General";
        }

        private static string HumanizeKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            int dot = key.LastIndexOf('.');
            string leaf = dot >= 0 ? key.Substring(dot + 1) : key;
            var sb = new StringBuilder(leaf.Length + 8);
            for (int i = 0; i < leaf.Length; i++)
            {
                char c = leaf[i];
                if (c == '_' || c == '-') { if (sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(' '); continue; }
                if (i == 0) { sb.Append(char.ToUpperInvariant(c)); continue; }
                char prev = leaf[i - 1];
                if (char.IsUpper(c) && (char.IsLower(prev) || (i + 1 < leaf.Length && char.IsLower(leaf[i + 1]) && char.IsUpper(prev))))
                    sb.Append(' ');
                sb.Append(c);
            }
            return sb.ToString();
        }

        internal static string SanitizeFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "mod";
            char[] invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(name.Length);
            for (int i = 0; i < name.Length; i++)
                sb.Append(Array.IndexOf(invalid, name[i]) >= 0 ? '_' : name[i]);
            return sb.ToString();
        }

        internal static JsonObject TryParseJsonFile(string path)
        {
            try
            {
                return File.Exists(path) ? MiniJson.Parse(File.ReadAllText(path, Encoding.UTF8)) as JsonObject : null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is FormatException)
            {
                return null;
            }
        }

        internal static JsonObject ResolveJsonPath(JsonObject root, string dottedPath)
        {
            if (root == null || string.IsNullOrEmpty(dottedPath)) return root;
            string[] parts = dottedPath.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries);
            JsonObject cur = root;
            for (int i = 0; i < parts.Length && cur != null; i++)
                cur = cur.GetObject(parts[i]);
            return cur;
        }
    }

    public static class ModOptionsStore
    {
        public static void LoadValues(ModOptionsManifest manifest)
        {
            if (manifest == null) return;
            string fullPath = manifest.SettingsFullPath;
            if (string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath)) return;

            if (string.Equals(manifest.SettingsFormat, "ini", StringComparison.OrdinalIgnoreCase))
            {
                Dictionary<string, string> ini = MiniIni.Read(File.ReadAllText(fullPath, Encoding.UTF8));
                for (int i = 0; i < manifest.Options.Count; i++)
                {
                    OptionDescriptor opt = manifest.Options[i];
                    string raw;
                    if (ini.TryGetValue(opt.Key, out raw))
                        opt.Value = CoerceValue(raw, opt.Type, opt.DefaultValue);
                }
                return;
            }

            JsonObject root = ModOptionsDiscovery.TryParseJsonFile(fullPath);
            JsonObject target = string.IsNullOrEmpty(manifest.JsonRootPath) ? root : ModOptionsDiscovery.ResolveJsonPath(root, manifest.JsonRootPath);
            if (target == null) return;

            for (int i = 0; i < manifest.Options.Count; i++)
            {
                OptionDescriptor opt = manifest.Options[i];
                object raw;
                if (TryGetNested(target, opt.Key, out raw))
                    opt.Value = CoerceValue(raw, opt.Type, opt.DefaultValue);
            }
        }

        public static void SaveValues(ModOptionsManifest manifest, IDictionary<string, object> changes)
        {
            if (manifest == null) throw new ArgumentNullException("manifest");
            if (changes == null || changes.Count == 0) return;
            string fullPath = manifest.SettingsFullPath;
            if (string.IsNullOrEmpty(fullPath))
                throw new InvalidOperationException("No target settings file for " + manifest.ModName + ".");

            if (string.Equals(manifest.SettingsFormat, "ini", StringComparison.OrdinalIgnoreCase))
            {
                string existing = File.Exists(fullPath) ? File.ReadAllText(fullPath, Encoding.UTF8) : "";
                var strUpdates = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var kv in changes)
                    strUpdates[kv.Key] = kv.Value is bool ? (((bool)kv.Value) ? "true" : "false") : (Convert.ToString(kv.Value, CultureInfo.InvariantCulture) ?? "");
                WriteAtomicUtf8(fullPath, MiniIni.Update(existing, strUpdates));
            }
            else
            {
                JsonObject root = (File.Exists(fullPath) ? ModOptionsDiscovery.TryParseJsonFile(fullPath) : null) ?? new JsonObject();
                JsonObject target = string.IsNullOrEmpty(manifest.JsonRootPath) ? root : EnsureJsonPath(root, manifest.JsonRootPath);
                foreach (var kv in changes)
                    SetNested(target, kv.Key, kv.Value);
                WriteAtomicUtf8(fullPath, MiniJson.Serialize(root));
            }

            for (int i = 0; i < manifest.Options.Count; i++)
            {
                OptionDescriptor opt = manifest.Options[i];
                object newVal;
                if (changes.TryGetValue(opt.Key, out newVal))
                    opt.Value = CoerceValue(newVal, opt.Type, opt.DefaultValue);
            }
            ModOptionsDefaults.RecordSave(manifest);
        }

        /// <summary>Saves every option of the mod back to its default. Returns the changes written (empty if already at defaults).</summary>
        public static Dictionary<string, object> ResetToDefaults(ModOptionsManifest manifest)
        {
            Dictionary<string, object> changes = ModOptionsDefaults.GetResetChanges(manifest);
            if (changes.Count > 0) SaveValues(manifest, changes);
            return changes;
        }

        public static bool TryCoerceValue(object raw, OptionType type, out object coerced, out string error)
        {
            error = null;
            if (raw == null) { coerced = null; error = "Value cannot be empty."; return false; }
            switch (type)
            {
                case OptionType.Bool:
                    if (raw is bool) { coerced = raw; return true; }
                    bool b;
                    if (bool.TryParse(Convert.ToString(raw, CultureInfo.InvariantCulture), out b)) { coerced = b; return true; }
                    coerced = null; error = "Expected true or false."; return false;
                case OptionType.Int:
                    if (raw is long) { coerced = raw; return true; }
                    if (raw is int) { coerced = (long)(int)raw; return true; }
                    long l;
                    if (long.TryParse(Convert.ToString(raw, CultureInfo.InvariantCulture).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out l)) { coerced = l; return true; }
                    coerced = null; error = "Expected a whole number."; return false;
                case OptionType.Float:
                    if (raw is double) { coerced = raw; return true; }
                    if (raw is float) { coerced = (double)(float)raw; return true; }
                    if (raw is long || raw is int) { coerced = Convert.ToDouble(raw, CultureInfo.InvariantCulture); return true; }
                    double d;
                    if (double.TryParse(Convert.ToString(raw, CultureInfo.InvariantCulture).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out d) && !double.IsNaN(d) && !double.IsInfinity(d))
                    {
                        coerced = d;
                        return true;
                    }
                    coerced = null; error = "Expected a number."; return false;
                case OptionType.Enum:
                case OptionType.String:
                default:
                    coerced = Convert.ToString(raw, CultureInfo.InvariantCulture) ?? "";
                    return true;
            }
        }

        public static object CoerceValue(object raw, OptionType type, object fallback)
        {
            object coerced;
            string err;
            if (TryCoerceValue(raw, type, out coerced, out err)) return coerced;
            if (type == OptionType.Bool) return fallback is bool ? fallback : false;
            if (type == OptionType.Int) return fallback is long || fallback is int ? Convert.ToInt64(fallback, CultureInfo.InvariantCulture) : 0L;
            if (type == OptionType.Float) return fallback != null ? Convert.ToDouble(fallback, CultureInfo.InvariantCulture) : 0.0;
            return "";
        }

        private static bool TryGetNested(JsonObject root, string dottedKey, out object value)
        {
            string[] parts = dottedKey.Split('.');
            JsonObject cur = root;
            for (int i = 0; i < parts.Length - 1 && cur != null; i++) cur = cur.GetObject(parts[i]);
            if (cur == null) { value = null; return false; }
            return cur.TryGetValue(parts[parts.Length - 1], out value);
        }

        private static void SetNested(JsonObject root, string dottedKey, object value)
        {
            string[] parts = dottedKey.Split('.');
            JsonObject cur = root;
            for (int i = 0; i < parts.Length - 1; i++)
            {
                JsonObject next = cur.GetObject(parts[i]);
                if (next == null) { next = new JsonObject(); cur.Set(parts[i], next); }
                cur = next;
            }
            cur.Set(parts[parts.Length - 1], value);
        }

        private static JsonObject EnsureJsonPath(JsonObject root, string dottedPath)
        {
            string[] parts = dottedPath.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries);
            JsonObject cur = root;
            for (int i = 0; i < parts.Length; i++)
            {
                JsonObject next = cur.GetObject(parts[i]);
                if (next == null) { next = new JsonObject(); cur.Set(parts[i], next); }
                cur = next;
            }
            return cur;
        }

        internal static void WriteAtomicUtf8(string path, string content)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string tmp = path + ".tmp." + Guid.NewGuid().ToString("N");
            File.WriteAllText(tmp, content, new UTF8Encoding(false));
            if (File.Exists(path))
            {
                try { File.Replace(tmp, path, null); return; }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is PlatformNotSupportedException)
                { File.Delete(path); }
            }
            File.Move(tmp, path);
        }
    }

    /// <summary>
    /// Keeps each mod's original setting values in &lt;Mods&gt;/.modoptions/defaults/&lt;ModId&gt;.json, so that options without an
    /// author- or profile-declared "default" (auto-discovered settings) can still be reset. The snapshot is taken the first
    /// time Mod Options sees a mod, before anything is saved. When the mod's version changes and its settings file no longer
    /// matches what Mod Options last wrote, the update shipped a new file, so the snapshot is taken again.
    /// </summary>
    public static class ModOptionsDefaults
    {
        public const string FolderName = ".modoptions";

        public static string DefaultsDir(string modsDir)
        {
            return string.IsNullOrEmpty(modsDir) ? null : Path.Combine(Path.Combine(modsDir, FolderName), "defaults");
        }

        /// <summary>Loads (or first creates) the mod's default snapshot and fills DefaultValue for options without a declared default.</summary>
        public static void Track(ModOptionsManifest manifest, string modsDir)
        {
            string dir = DefaultsDir(modsDir);
            if (manifest == null || dir == null || string.IsNullOrEmpty(manifest.ModId)) return;
            manifest.DefaultsFile = Path.Combine(dir, ModOptionsDiscovery.SanitizeFileName(manifest.ModId) + ".json");

            string settingsHash = HashSettingsFile(manifest);
            JsonObject snap = ModOptionsDiscovery.TryParseJsonFile(manifest.DefaultsFile);
            JsonObject values = snap != null ? snap.GetObject("values") : null;
            bool dirty = false;
            if (values == null || !string.Equals(snap.GetString("settingsFile"), manifest.SettingsFile, StringComparison.OrdinalIgnoreCase))
            {
                values = new JsonObject();
                dirty = true;
            }
            else if (!string.Equals(snap.GetString("modVersion") ?? "", manifest.ModVersion ?? "", StringComparison.Ordinal))
            {
                if (!string.Equals(snap.GetString("settingsHash"), settingsHash, StringComparison.Ordinal))
                    values = new JsonObject();
                dirty = true;
            }

            for (int i = 0; i < manifest.Options.Count; i++)
            {
                OptionDescriptor opt = manifest.Options[i];
                object stored;
                if (!values.TryGetValue(opt.Key, out stored))
                {
                    if (opt.Value == null) continue;
                    stored = opt.Value;
                    values.Set(opt.Key, stored);
                    dirty = true;
                }
                if (!opt.HasDeclaredDefault && stored != null)
                    opt.DefaultValue = ModOptionsStore.CoerceValue(stored, opt.Type, opt.Value);
            }

            if (dirty) Write(manifest, values, settingsHash);
        }

        /// <summary>Called after Mod Options writes a mod's settings file, so a later mod update can tell whether it replaced that file.</summary>
        public static void RecordSave(ModOptionsManifest manifest)
        {
            if (manifest == null || string.IsNullOrEmpty(manifest.DefaultsFile)) return;
            JsonObject snap = ModOptionsDiscovery.TryParseJsonFile(manifest.DefaultsFile);
            JsonObject values = snap != null ? snap.GetObject("values") : null;
            if (values != null) Write(manifest, values, HashSettingsFile(manifest));
        }

        /// <summary>The options whose current value differs from their default, mapped to that default. Options with no known default are left out.</summary>
        public static Dictionary<string, object> GetResetChanges(ModOptionsManifest manifest)
        {
            var changes = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            if (manifest == null) return changes;
            for (int i = 0; i < manifest.Options.Count; i++)
            {
                OptionDescriptor opt = manifest.Options[i];
                object def;
                string err;
                if (opt.DefaultValue == null || !ModOptionsStore.TryCoerceValue(opt.DefaultValue, opt.Type, out def, out err)) continue;
                object cur;
                if (opt.Value != null && ModOptionsStore.TryCoerceValue(opt.Value, opt.Type, out cur, out err) && Equals(cur, def)) continue;
                changes[opt.Key] = def;
            }
            return changes;
        }

        private static void Write(ModOptionsManifest manifest, JsonObject values, string settingsHash)
        {
            var snap = new JsonObject();
            snap.Set("modId", manifest.ModId);
            snap.Set("modVersion", manifest.ModVersion ?? "");
            snap.Set("settingsFile", manifest.SettingsFile ?? "");
            snap.Set("settingsHash", settingsHash);
            snap.Set("values", values);
            try
            {
                ModOptionsStore.WriteAtomicUtf8(manifest.DefaultsFile, MiniJson.Serialize(snap));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // Read-only install: options without a declared default keep the value they loaded with.
            }
        }

        private static string HashSettingsFile(ModOptionsManifest manifest)
        {
            string path = manifest.SettingsFullPath;
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return "";
                using (SHA256 sha = SHA256.Create())
                    return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return "";
            }
        }
    }
}
