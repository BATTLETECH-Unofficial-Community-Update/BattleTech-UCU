// The command-line side of a replaced install that the Windows installer (Setup.cs) and the macOS and Linux tool (../mac/MacMain.cs)
// share: converting a side-by-side install, a mod pack update, and going back.
using System;
using System.IO;
using System.Threading;

namespace ReleaseGate
{
    static class ReplaceCommand
    {
        public const string StoreRestoredText = "The store has put the original BATTLETECH back over UCU in this folder.";

        public static void Followed(string retail, string was)
        {
            if (ReplacedFolder.SavedRootOverride != null) return;      // a test's install isn't the player's
            LauncherSettings s = LauncherSettings.Load();
            ReplaceInstall.Follow(s, retail, was);
            string problem = s.Save();
            if (problem != null) Console.Error.WriteLine("The launcher's settings couldn't be saved: " + problem);
        }

        /// <summary>A side-by-side install that is up to date takes the original's place, or a conversion that stopped is finished.</summary>
        public static InstallResult Convert(string retail, string dest, string remote, InstallProgress progress, CancellationToken stop)
        {
            string message;
            if (retail == null) { Console.Error.WriteLine("BATTLETECH was not found. Pass --retail <folder>."); return InstallResult.NoRetail; }
            if (ReplacedFolder.Is(retail) && !ReplacedFolder.StoreRestored(retail))
            {
                // Stopped partway: the swap only goes forward.
                bool finished = ReplaceInstall.Finish(retail, progress, out message);
                (finished ? Console.Out : Console.Error).WriteLine(message ?? "UCU already replaced the original there.");
                if (finished && message != null) Followed(retail, dest);
                return finished ? InstallResult.Installed : InstallResult.Failed;
            }
            if (remote == null && !Installer.HasPackage) remote = Remote.DefaultSource;
            if (remote != null)
            {
                RemotePackage p;
                try { p = Remote.Open(remote, stop); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Console.Error.WriteLine(e.Message); return InstallResult.Failed; }
                if (p.NeedsNewerInstaller) { Console.Error.WriteLine("Release " + p.Version + " needs a newer installer. Update UCU first."); return InstallResult.Failed; }
                Installer.UseRemote(p);
            }
            RetailCheck c = Installer.Check(retail);
            if (c.Problem != null) { Console.Error.WriteLine(c.Problem); return InstallResult.RetailRefused; }
            string backup = SaveBackup.Run();
            if (backup != null) Console.Out.WriteLine(backup);
            bool done = ReplaceInstall.Convert(c, dest, progress, stop, out message);
            (done ? Console.Out : Console.Error).WriteLine(message);
            if (done) Followed(c.Folder, dest);
            return done ? InstallResult.Installed : InstallResult.Failed;
        }

        /// <summary>UCU leaves the original's folder; the store then downloads the original again.</summary>
        public static InstallResult GoBack(string dest)
        {
            string message = ReplacedFolder.Is(dest) ? Uninstaller.Refusal(dest) : dest + " is not a UCU install that replaced the original BATTLETECH.";
            if (message != null) { Console.Error.WriteLine(message); return InstallResult.Failed; }
            Uninstaller.Plan plan = Uninstaller.Read(dest);
            bool done = Uninstaller.Run(plan, new InstallProgress(), out message);
            (done ? Console.Out : Console.Error).WriteLine(message);
            if (done && Uninstaller.SelfInside(plan)) Uninstaller.FinishAfterExit(plan, null);
            return done ? InstallResult.Installed : InstallResult.Failed;
        }

        /// <summary>"on" puts the original's exe and mods in place for a mod pack's own installer; "off" puts UCU back.</summary>
        public static InstallResult OriginalExe(string dest, string to)
        {
            if (to != "on" && to != "off") { Console.Error.WriteLine("The original's exe goes on or off."); return InstallResult.Failed; }
            string problem = to == "on" ? ReplaceInstall.PreparePackUpdate(dest) : ReplaceInstall.FinishPackUpdate(dest);
            (problem == null ? Console.Out : Console.Error).WriteLine(problem ?? (to == "on" ? "The original's exe and mods are in place. Run the mod pack's installer, then this again with off." : "UCU is back in place."));
            return problem == null ? InstallResult.Installed : InstallResult.Failed;
        }
    }
}
