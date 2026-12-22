// The Home tab's line and button for what a mod pack's own updater offers (PackUpdater.cs). ../mac/MacPackUpdate.cs is the same for
// macOS and Linux.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ReleaseGate
{
    sealed partial class SetupForm
    {
        readonly Label _homePack = Note("HomePack");
        readonly Button _homePackUpdate = new UcuButton { Name = "HomePackUpdate", UseMnemonic = false, Visible = false };
        PackOffer _packOffer;
        bool _askingPacks;

        void BuildPackOffer()
        {
            _homePack.UseMnemonic = false;
            _homePack.Visible = false;
            _homePackUpdate.Click += (s, e) => StartPackUpdater();
        }

        /// <summary>Asks the packs' updaters, with every update check.</summary>
        void CheckPackUpdates()
        {
            if (_askingPacks) return;
            List<string> updaters = PackUpdater.Of(_settings);
            if (updaters.Count == 0) { ShowPackOffer(null); return; }
            _askingPacks = true;
            Task.Run(() => PackUpdater.Check(updaters)).ContinueWith(t =>
            {
                _askingPacks = false;
                if (!IsDisposed) ShowPackOffer(t.IsFaulted ? null : t.Result);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        void ShowPackOffer(PackOffer offer)
        {
            _packOffer = offer;
            Show(_homePack, offer == null ? "" : offer.Text, SystemColors.ControlText);
            _homePackUpdate.Text = offer == null ? "" : offer.Button;
            _homePack.Visible = _homePackUpdate.Visible = offer != null;
        }

        void StartPackUpdater()
        {
            if (_packOffer == null) return;
            if (Linking || Launcher.GameRunning(CurrentInstall()))
            {
                Show(_homeStatus, Linking ? "Wait for the mod pack to finish, then try again." : "Close the game first, then try again.", Bad);
                return;
            }
            try
            {
                using (Process.Start(new ProcessStartInfo(_packOffer.Exe, "--update") { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(_packOffer.Exe) })) { }
                ShowPackOffer(null);
            }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is IOException) { Show(_homeStatus, "The mod pack's updater couldn't start: " + e.Message, Bad); }
        }
    }
}
