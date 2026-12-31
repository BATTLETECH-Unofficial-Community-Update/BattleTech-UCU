// Asks the unlock server for a locked release's share (docs/keyserver-design.md). With no access code, the installer proves
// ownership through Steam (SteamTicket.cs) and the server confirms the ticket with Valve; an access code is the manual
// route for anyone Steam can't confirm. A GOG install has no ownership ticket a server outside GOG can check, so it unlocks
// on its files (the maintainer, 2026-11-15): the installer sends an HMAC of the install's fingerprint bound to the release, and the
// server checks it against the GOG fingerprints it holds. The fingerprint itself never leaves the PC. The share is never
// written to disk: every install or update asks again. The access code is remembered for this Windows user only.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace ReleaseGate
{
    public static class Unlock
    {
        /// <summary>The player's access code: --code, --code-file, the window, or the remembered one.</summary>
        public static string Code;
        /// <summary>--share-file: unlocks with the share itself, with no server. For the Release Manager's test installs.</summary>
        public static byte[] ShareOverride;
        /// <summary>--unlock-url: asks this server instead of the one the vault names (a local Worker in tests).</summary>
        public static string UrlOverride;
        /// <summary>The BATTLETECH folder being checked: its steam_api64.dll gets the Steam ticket.</summary>
        public static string Retail;
        /// <summary>For an install that replaced the original (ReplacedFolder.cs): the original's store and saved fingerprint; else null.</summary>
        public static string SavedStore;
        public static byte[] SavedFingerprint;
        /// <summary>How the last share was obtained: "steam", "gog", "mac", "code" or "share".</summary>
        public static string LastRoute;

        const string Agent = "BattleTechUCU-Setup";
        public const int CodeLength = 20;
        static readonly Dictionary<string, byte[]> Cache = new Dictionary<string, byte[]>();
        static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        static Unlock()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }

        public static string SavedCodeFile
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BattleTechUCU", "access.txt"); }
        }

        public static string LoadSaved()
        {
            try { return File.Exists(SavedCodeFile) ? File.ReadAllText(SavedCodeFile).Trim() : null; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return null; }
        }

        public static void Save(string code)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SavedCodeFile));
                File.WriteAllText(SavedCodeFile, Normalize(code));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        /// <summary>Upper case, with dashes, spaces and anything else that isn't a letter or digit dropped.</summary>
        public static string Normalize(string code)
        {
            return new string((code ?? "").ToUpperInvariant().Where(ch => (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9')).ToArray());
        }

        /// <summary>Reads a share or code file: its text, trimmed.</summary>
        public static string ReadFile(string path) { return File.ReadAllText(path).Trim(); }

        /// <summary>The share for this release, from the server. Throws UnlockException with a message for the player.</summary>
        public static byte[] Get(VaultLock lk)
        {
#if UCU_LINUX
            // A Linux install unlocks on its own game files, like the Mac and GOG routes: an HMAC of the Linux depot's fingerprint
            // bound to the release, checked by the server against the Linux fingerprints it holds. Nothing is written to disk.
            if (SavedStore == Gate.Steam) return BySteam(lk, "linux");
            string linuxKey = lk.Id + "|linux";
            lock (Cache)
            {
                byte[] hit;
                if (Cache.TryGetValue(linuxKey, out hit)) { LastRoute = "linux"; return hit; }
            }
            byte[] linuxShare = Ask((UrlOverride ?? lk.Url).TrimEnd('/') + "/v1/unlock", LinuxRequest(lk.Id, SavedFingerprint ?? Gate.Fingerprint(Retail)));
            lock (Cache) Cache[linuxKey] = linuxShare;
            LastRoute = "linux";
            return linuxShare;
#elif UCU_MAC
            // Unity 7 developer previews on macOS may require a developer access code (or fall back to the Mac file proof).
            string code = Gate.U7 ? Normalize(Code ?? LoadSaved()) : "";
            if (code.Length > 0)
            {
                if (code.Length != CodeLength) throw new UnlockException("An access code has " + CodeLength + " letters and digits (dashes don't count).");
                string codeKey = lk.Id + "|code|" + code;
                lock (Cache)
                {
                    byte[] hit;
                    if (Cache.TryGetValue(codeKey, out hit)) { LastRoute = "code"; return hit; }
                }
                byte[] codeShare = Ask((UrlOverride ?? lk.Url).TrimEnd('/') + "/v1/unlock", new Dictionary<string, object> { { "release", lk.Id }, { "code", code }, { "platform", "mac" }, { "installer", Version } });
                lock (Cache) Cache[codeKey] = codeShare;
                LastRoute = "code";
                return codeShare;
            }
            // A Mac install unlocks on its own game files, as a GOG install does: the proof is an HMAC of the install's
            // fingerprint bound to the release, and the server checks it against the Mac fingerprints it was given. The fingerprint
            // and the share stay in memory: nothing is written, and nothing secret is a command-line argument.
            if (SavedStore == Gate.Steam) return BySteam(lk, "mac");
            string macKey = lk.Id + "|mac";
            lock (Cache)
            {
                byte[] hit;
                if (Cache.TryGetValue(macKey, out hit)) { LastRoute = "mac"; return hit; }
            }
            byte[] macShare = Ask((UrlOverride ?? lk.Url).TrimEnd('/') + "/v1/unlock", MacRequest(lk.Id, SavedFingerprint ?? Gate.Fingerprint(Retail)));
            lock (Cache) Cache[macKey] = macShare;
            LastRoute = "mac";
            return macShare;
#else
            if (ShareOverride != null) { LastRoute = "share"; return ShareOverride; }
            string code = Normalize(Code);
            if (code.Length > 0 && code.Length != CodeLength) throw new UnlockException("An access code has " + CodeLength + " letters and digits (dashes don't count).");
            bool gog = code.Length == 0 && Retail != null && (SavedStore ?? Gate.StoreOf(Retail)) == Gate.Gog;
            string route = code.Length > 0 ? "code" : gog ? "gog" : "steam";
            string cacheKey = lk.Id + "|" + (code.Length > 0 ? code : route);
            lock (Cache)
            {
                byte[] hit;
                if (Cache.TryGetValue(cacheKey, out hit)) { LastRoute = route; return hit; }
            }
            string url = (UrlOverride ?? lk.Url).TrimEnd('/') + "/v1/unlock";
            byte[] share = code.Length > 0
                ? Ask(url, new Dictionary<string, object> { { "release", lk.Id }, { "code", code }, { "installer", Version } })
                : gog ? Ask(url, GogRequest(lk.Id, SavedFingerprint ?? Gate.Fingerprint(Retail)))
                : SteamTicket.With(Retail, t => Ask(url, new Dictionary<string, object> { { "release", lk.Id }, { "steam", t.Hex }, { "steamKind", t.Kind }, { "installer", Version } }));
            lock (Cache) Cache[cacheKey] = share;
            LastRoute = route;
            return share;
#endif
        }

#if UCU_MAC
        // An install that replaced the original from Steam has no files to prove, so the signed-in account does, on every update.
        static byte[] BySteam(VaultLock lk, string platform)
        {
            string key = lk.Id + "|steam";
            lock (Cache)
            {
                byte[] hit;
                if (Cache.TryGetValue(key, out hit)) { LastRoute = "steam"; return hit; }
            }
            byte[] share = SteamTicket.With(Retail, t => Ask((UrlOverride ?? lk.Url).TrimEnd('/') + "/v1/unlock",
                new Dictionary<string, object> { { "release", lk.Id }, { "steam", t.Hex }, { "steamKind", t.Kind }, { "platform", platform }, { "installer", Version } }));
            lock (Cache) Cache[key] = share;
            LastRoute = "steam";
            return share;
        }
#endif

        /// <summary>
        /// An exception's message followed by its inner exceptions' messages. On .NET 10 a failed TLS handshake says only "The SSL
        /// connection could not be established, see inner exception."; the cause is in the inner exceptions (GitHub issue 53).
        /// </summary>
        internal static string Detail(Exception e)
        {
            var parts = new List<string>();
            for (; e != null; e = e.InnerException)
            {
                string m = (e.Message ?? "").Trim().TrimEnd('.');
                if (m.Length > 0 && !parts.Contains(m)) parts.Add(m);
            }
            return string.Join(": ", parts);
        }

        static byte[] Ask(string url, Dictionary<string, object> request)
        {
            byte[] body = Encoding.UTF8.GetBytes(Json.Serialize(request));
            int status;
            Dictionary<string, object> answer;
            try { answer = Post(url, body, out status); }
            catch (WebException e) when (e.Response == null)
            {
                throw new UnlockException("Couldn't reach the unlock server (" + Detail(e) + "). Check your internet connection and try again.");
            }
            object v;
            string error = answer != null && answer.TryGetValue("error", out v) ? v as string : null;
            string message = answer != null && answer.TryGetValue("message", out v) ? v as string : null;
            if (status == 200 && answer != null && answer.TryGetValue("share", out v) && v is string)
            {
                byte[] share;
                try { share = Gate.FromHex((string)v); }
                catch (Exception e) when (e is FormatException || e is ArgumentException) { share = null; }
                if (share == null || share.Length != 32) throw new UnlockException("The unlock server's answer couldn't be read.");
                return share;
            }
            if (error == "code") throw new UnlockException("This access code isn't valid, or it was revoked.");
            if (error == "steam") throw new UnlockException((message ?? "Steam didn't confirm that you own BATTLETECH.") + " If you were given an access code, enter it instead.");
            if (error == "steam-borrowed") throw new UnlockException("This copy of BATTLETECH is borrowed through Steam Family Sharing. Sign in to the account that owns it, or enter an access code.");
            if (error == "steam-blocked") throw new UnlockException("This Steam account can't unlock releases. If you think that's a mistake, ask for an access code.");
            if (error == "steam-off") throw new UnlockException(string.IsNullOrEmpty(message) ? "Unlocking through Steam is switched off for now. Enter an access code instead." : message);
            if (error == "steam-down") throw new UnlockException("Steam couldn't be asked to confirm your copy right now. Try again later.");
#if UCU_LINUX
            if (error == "linux") throw new UnlockException("The unlock server didn't accept this Linux install of BATTLETECH. It needs the Steam or GOG version for Linux, unmodified: verify the game's files in Steam, or reinstall it from GOG, and try again.");
            if (error == "linux-off") throw new UnlockException(string.IsNullOrEmpty(message) ? "Unlocking is switched off for now. Try again later." : message);
            // A server from before the Linux route reads the request as a code and says it is badly formed.
            if (status == 400 && error == "bad-request") throw new UnlockException("The unlock server doesn't unlock Linux installs yet. Try again later, or download this tool again.");
#elif UCU_MAC
            if (error == "mac") throw new UnlockException("The unlock server didn't accept this Mac install of BATTLETECH. It needs the Steam or GOG version, unmodified: verify the game's files in Steam, or reinstall it from GOG, and try again.");
            if (error == "mac-off") throw new UnlockException(string.IsNullOrEmpty(message) ? "Unlocking is switched off for now. Try again later." : message);
            // A server from before the Mac route reads the request as a code and says it is badly formed.
            if (status == 400 && error == "bad-request") throw new UnlockException("The unlock server doesn't unlock Mac installs yet. Try again later, or download this tool again.");
#else
            if (error == "gog") throw new UnlockException("The unlock server didn't accept this GOG install of BATTLETECH. If you were given an access code, enter it instead.");
            if (error == "gog-off") throw new UnlockException(string.IsNullOrEmpty(message) ? "Unlocking GOG installs is switched off for now. Enter an access code instead." : message);
#endif
            if (error == "release") throw new UnlockException("This release has been withdrawn. Look for a newer one.");
            if (error == "dev-only") throw new UnlockException(string.IsNullOrEmpty(message) ? "This preview release requires a developer access code." : message);
            if (error == "closed") throw new UnlockException(string.IsNullOrEmpty(message) ? "Installing is switched off for now." : message);
            if (error == "slow-down") throw new UnlockException("Too many tries. Wait a while and try again.");
            throw new UnlockException("The unlock server answered " + status + (message != null ? ": " + message : "") + ". Try again later.");
        }

        /// <summary>
        /// Checks a server's Steam route without a real ticket: a dummy ticket must get as far as Valve and be refused
        /// there, which shows the route is on and the server's Web API key works. Null when it does; else what's wrong.
        /// </summary>
        public static string SteamRouteProblem(string baseUrl)
        {
            var request = new Dictionary<string, object> { { "release", new string('0', 32) }, { "steam", new string('0', 40) }, { "steamKind", "webapi" }, { "installer", Version } };
            int status;
            Dictionary<string, object> answer;
            try { answer = Post(baseUrl.TrimEnd('/') + "/v1/unlock", Encoding.UTF8.GetBytes(Json.Serialize(request)), out status); }
            catch (WebException e) when (e.Response == null) { return "the server can't be reached (" + Detail(e) + ")"; }
            object v;
            string error = answer != null && answer.TryGetValue("error", out v) ? v as string : null;
            string message = answer != null && answer.TryGetValue("message", out v) ? v as string : null;
            if (status == 403 && error == "steam") return null;
            if (error == "steam-off") return "its Steam route is off (no STEAM_WEBAPI_KEY secret, or admin.ps1 steam-off)";
            if (error == "steam-down") return "it couldn't use Valve's Web API" + (message != null ? " (" + message + ")" : "") + "; check its STEAM_WEBAPI_KEY secret";
            if (error == "closed") return "installing is switched off (admin.ps1 open)";
            if (status == 400) return "it has no Steam route yet; deploy the current keyserver";
            return "it answered " + status + (error != null ? " " + error : "");
        }

        /// <summary>
        /// Adds field "machine" to a GOG or Mac request (the maintainer, 2026-11-29: an identity for installs the server can't otherwise tell
        /// apart): SHA-256 of "btucu-machine|" + the machine's own id (Windows MachineGuid, Mac IOPlatformUUID). The raw id never leaves the PC;
        /// the server hashes the value again under its master secret before storing it. Left out when the id can't be read: the unlock still works.
        /// </summary>
        static Dictionary<string, object> WithMachine(Dictionary<string, object> request)
        {
            string id = null;
            try
            {
#if UCU_LINUX
                // systemd's machine id (the dbus copy on systems that only have that one).
                foreach (string f in new[] { "/etc/machine-id", "/var/lib/dbus/machine-id" })
                    if (File.Exists(f) && File.ReadAllText(f).Trim().Length > 0) { id = File.ReadAllText(f); break; }
#elif UCU_MAC
                var psi = new System.Diagnostics.ProcessStartInfo("/usr/sbin/ioreg", "-rd1 -c IOPlatformExpertDevice") { RedirectStandardOutput = true, UseShellExecute = false };
                using (var p = System.Diagnostics.Process.Start(psi))
                {
                    string text = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(5000);
                    var m = System.Text.RegularExpressions.Regex.Match(text, @"""IOPlatformUUID""\s*=\s*""([0-9A-Fa-f-]{16,})""");
                    if (m.Success) id = m.Groups[1].Value;
                }
#else
                using (var hk = Microsoft.Win32.RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, Microsoft.Win32.RegistryView.Registry64))
                using (var k = hk.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography"))
                    id = k == null ? null : k.GetValue("MachineGuid") as string;
#endif
            }
            catch { id = null; }
            if (!string.IsNullOrWhiteSpace(id))
                using (var h = SHA256.Create()) request["machine"] = Gate.Hex(h.ComputeHash(Encoding.UTF8.GetBytes("btucu-machine|" + id.Trim().ToLowerInvariant())));
            return request;
        }

        /// <summary>
        /// The GOG route's request: HMAC-SHA256 keyed with the install's fingerprint over "btucu-gog|" + the release id. The
        /// server holds the accepted fingerprints and recomputes it; the proof opens this release only.
        /// </summary>
        static Dictionary<string, object> GogRequest(string releaseId, byte[] fingerprint)
        {
            string proof;
            using (var h = new HMACSHA256(fingerprint)) proof = Gate.Hex(h.ComputeHash(Encoding.UTF8.GetBytes("btucu-gog|" + releaseId)));
            return WithMachine(new Dictionary<string, object> { { "release", releaseId }, { "gog", proof }, { "installer", Version } });
        }

#if UCU_LINUX
        /// <summary>
        /// The Linux route's request: HMAC-SHA256 keyed with the install's fingerprint over "btucu-linux|" + the release id. The server
        /// holds the accepted Linux fingerprints and recomputes it; the proof opens this release only, and the share it gets is a Linux share.
        /// </summary>
        static Dictionary<string, object> LinuxRequest(string releaseId, byte[] fingerprint)
        {
            string proof;
            using (var h = new HMACSHA256(fingerprint)) proof = Gate.Hex(h.ComputeHash(Encoding.UTF8.GetBytes("btucu-linux|" + releaseId)));
            return WithMachine(new Dictionary<string, object> { { "release", releaseId }, { "linux", proof }, { "installer", Version } });
        }

#elif UCU_MAC
        /// <summary>
        /// The Mac route's request: HMAC-SHA256 keyed with the install's fingerprint over "btucu-mac|" + the release id. The server
        /// holds the accepted Mac fingerprints and recomputes it; the proof opens this release only, and the share it gets is a Mac share.
        /// </summary>
        static Dictionary<string, object> MacRequest(string releaseId, byte[] fingerprint)
        {
            string proof;
            using (var h = new HMACSHA256(fingerprint)) proof = Gate.Hex(h.ComputeHash(Encoding.UTF8.GetBytes("btucu-mac|" + releaseId)));
            return WithMachine(new Dictionary<string, object> { { "release", releaseId }, { "mac", proof }, { "installer", Version } });
        }

#endif
        /// <summary>
        /// Checks a server's GOG route. With a GOG install's fingerprint, a real proof for this release must come back with
        /// the release's share (want), which shows the server holds that fingerprint. Without one, a dummy proof must be
        /// refused as "gog", which shows only that the route is on. Null when the check passes; else what's wrong.
        /// </summary>
        public static string GogRouteProblem(string baseUrl, VaultLock lk, byte[] fingerprint, byte[] want)
        {
            var request = fingerprint != null ? GogRequest(lk.Id, fingerprint)
                : new Dictionary<string, object> { { "release", new string('0', 32) }, { "gog", new string('0', 64) }, { "installer", Version } };
            int status;
            Dictionary<string, object> answer;
            try { answer = Post(baseUrl.TrimEnd('/') + "/v1/unlock", Encoding.UTF8.GetBytes(Json.Serialize(request)), out status); }
            catch (WebException e) when (e.Response == null) { return "the server can't be reached (" + Detail(e) + ")"; }
            object v;
            string error = answer != null && answer.TryGetValue("error", out v) ? v as string : null;
            if (fingerprint == null && status == 403 && error == "gog") return null;
            if (fingerprint != null && status == 200 && answer != null && answer.TryGetValue("share", out v) && v is string)
                return string.Equals((string)v, Gate.Hex(want), StringComparison.OrdinalIgnoreCase) ? null : "it answered with a different share (another master secret)";
            if (fingerprint != null && status == 403 && error == "gog") return "it doesn't hold this GOG install's fingerprint; set GOG_FINGERPRINTS to ReleasePack --fingerprint <GOG install>";
            if (error == "gog-off") return "its GOG route is off (no GOG_FINGERPRINTS secret, or admin.ps1 gog-off)";
            if (error == "closed") return "installing is switched off (admin.ps1 open)";
            if (error == "release") return "release " + lk.Id + " is retired";
            if (status == 400) return "it has no GOG route yet; deploy the current keyserver";
            return "it answered " + status + (error != null ? " " + error : "");
        }

        static string Version
        {
            get { return typeof(Unlock).Assembly.GetName().Version.ToString(); }
        }

        static Dictionary<string, object> Post(string url, byte[] body, out int status)
        {
            var r = (HttpWebRequest)WebRequest.Create(url);
            r.Method = "POST";
            r.ContentType = "application/json";
            r.UserAgent = Agent;
            r.Timeout = 30000;
            r.ReadWriteTimeout = 30000;
            using (Stream s = r.GetRequestStream()) s.Write(body, 0, body.Length);
            HttpWebResponse resp;
            try { resp = (HttpWebResponse)r.GetResponse(); }
            catch (WebException e) when (e.Response is HttpWebResponse) { resp = (HttpWebResponse)e.Response; }
            using (resp)
            {
                status = (int)resp.StatusCode;
                string text;
                using (var rd = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) text = rd.ReadToEnd();
                try { return Json.Deserialize<Dictionary<string, object>>(text); }
                catch (ArgumentException) { return null; }
                catch (InvalidOperationException) { return null; }
            }
        }
    }
}
