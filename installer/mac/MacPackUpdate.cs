// The Home tab's line and button for what a mod pack's own updater offers (../src/PackUpdater.cs). ../src/PackUpdateRow.cs is the same
// for Windows.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;

namespace ReleaseGate
{
    sealed partial class MacWindow
    {
        readonly TextBlock _homePack = Note();
        readonly Button _homePackUpdate = new Button { IsVisible = false };
        PackOffer _packOffer;
        bool _askingPacks;

        void BuildPackOffer()
        {
            _homePack.IsVisible = false;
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
                ShowPackOffer(t.IsFaulted ? null : t.Result);
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        void ShowPackOffer(PackOffer offer)
        {
            _packOffer = offer;
            Show(_homePack, offer == null ? "" : offer.Text, Plain);
            _homePackUpdate.Content = offer == null ? null : new TextBlock { Text = offer.Button };     // a text block, so that "_" stays an underscore
            _homePack.IsVisible = _homePackUpdate.IsVisible = offer != null;
        }

        void StartPackUpdater()
        {
            if (_busy || MacLauncher.GameRunning(CurrentInstall()))
            {
                Show(_homeStatus, _busy ? "Wait for the running step to finish, then try again." : "Close the game first, then try again.", Bad);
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
