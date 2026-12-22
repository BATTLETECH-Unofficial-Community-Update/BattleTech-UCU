// A mod pack's own updater (docs/mod-packs.md, "updater"): the launcher asks it whether the pack has something to offer and shows the
// answer beside Play. It runs only for a pack the player has agreed to link, whose mods already run as programs. A pack without one, an
// updater that fails and one with nothing to say show nothing. The row on the Home tab is PackUpdateRow.cs, and ../mac/MacPackUpdate.cs.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ReleaseGate
{
    /// <summary>What a pack's updater offers: a line of text, and the button that starts it.</summary>
    sealed class PackOffer { public string Exe, Text, Button; }

    static class PackUpdater
    {
        const int Patience = 30000;

        /// <summary>The first offer of a pack on the list, or null. Slow: it runs the packs' updaters.</summary>
        public static PackOffer Check(IEnumerable<string> updaters)
        {
            return updaters.Select(Ask).FirstOrDefault(o => o != null);
        }

        /// <summary>The updaters that may run.</summary>
        public static List<string> Of(LauncherSettings s)
        {
#if !UCU_MAC
            // Under Wine the pack's program would be a second Windows program in the prefix that nobody tested.
            if (Launcher.UnderWine) return new List<string>();
#endif
            return s.Packs.Where(p => !p.Unconfirmed).Select(p => ModPacks.Updater(p.Folder)).Where(f => f != null).ToList();
        }

        static PackOffer Ask(string exe)
        {
            try
            {
                var psi = new ProcessStartInfo(exe, "--check-update")
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8, WorkingDirectory = Path.GetDirectoryName(exe),
                };
                using (Process p = Process.Start(psi))
                {
                    Task<string> said = p.StandardOutput.ReadToEndAsync();
                    if (!said.Wait(Patience) || !p.WaitForExit(1000))
                    {
                        try { p.Kill(); }
                        catch (Exception e) when (e is InvalidOperationException || e is System.ComponentModel.Win32Exception) { }     // it ended by itself
                        return null;
                    }
                    Dictionary<string, object> d = p.ExitCode == 0 ? ModPacks.Object(said.Result) : null;
                    string text = ModPacks.Plain(ModPacks.Text(d, "text"), 160), button = ModPacks.Plain(ModPacks.Text(d, "button"), 24);
                    return text == null || button == null ? null : new PackOffer { Exe = exe, Text = text, Button = button };
                }
            }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is IOException || e is InvalidOperationException || e is AggregateException) { return null; }
        }
    }
}
