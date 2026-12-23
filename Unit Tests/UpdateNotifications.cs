extern alias Simulator;

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MainControl = Simulator::IISIM.Control;
using Settings = Simulator::II.Settings.Instance;

namespace Tests {
    [TestClass]
    public class UpdateNotificationTests {
        [TestMethod]
        public void ProgressWindowOnlyCancelsForUserCloseOrCancelButton () {
            using CancellationTokenSource completed = new ();
            Window success = new ();
            Button successCancel = new ();
            Action closeSuccess = MainControl.ConfigureProgressCancellation (success, successCancel, completed);
            success.Show ();
            closeSuccess ();
            Assert.IsFalse (completed.IsCancellationRequested);

            using CancellationTokenSource closed = new ();
            Window userClose = new ();
            Button closeCancel = new ();
            MainControl.ConfigureProgressCancellation (userClose, closeCancel, closed);
            userClose.Show ();
            userClose.Close ();
            Assert.IsTrue (closed.IsCancellationRequested);
            Assert.IsFalse (closeCancel.IsEnabled);

            using CancellationTokenSource cancelled = new ();
            Window userCancel = new ();
            Button cancel = new ();
            Action closeCancelled = MainControl.ConfigureProgressCancellation (userCancel, cancel, cancelled);
            userCancel.Show ();
            cancel.RaiseEvent (new RoutedEventArgs (Button.ClickEvent));
            Assert.IsTrue (cancelled.IsCancellationRequested);
            Assert.IsFalse (cancel.IsEnabled);
            closeCancelled ();
        }
        [TestMethod]
        public async Task DownloadCancellationRetryAndErrorsKeepRestartAndApplySeparate () {
            int prompts = 0, applied = 0, errors = 0, downloads = 0;
            Exception? lastError = null;
            Func<Task<bool>> restart = () => { prompts++; return Task.FromResult (true); };
            Action apply = () => applied++;
            Func<Exception, Task> error = ex => { errors++; lastError = ex; return Task.CompletedTask; };

            using CancellationTokenSource cancelled = new ();
            await MainControl.RunUpdateDownload (() => {
                downloads++;
                cancelled.Cancel ();
                return Task.FromCanceled (cancelled.Token);
            }, cancelled.Token, restart, apply, error);
            Assert.AreEqual (1, downloads);
            Assert.AreEqual (0, prompts);
            Assert.AreEqual (0, applied);
            Assert.AreEqual (0, errors);

            await MainControl.RunUpdateDownload (() => { downloads++; return Task.CompletedTask; },
                CancellationToken.None, restart, apply, error);
            Assert.AreEqual (2, downloads);
            Assert.AreEqual (1, prompts);
            Assert.AreEqual (1, applied);

            await MainControl.RunUpdateDownload (() => Task.CompletedTask, CancellationToken.None,
                () => Task.FromResult (false), apply, error);
            Assert.AreEqual (1, applied);

            InvalidOperationException failure = new ("download failed");
            await MainControl.RunUpdateDownload (() => Task.FromException (failure), CancellationToken.None, restart, apply, error);
            Assert.AreEqual (1, errors);
            Assert.AreSame (failure, lastError);
            Assert.AreEqual (1, prompts);
            Assert.AreEqual (1, applied);

            InvalidOperationException applyFailure = new ("apply failed");
            await MainControl.RunUpdateDownload (() => Task.CompletedTask, CancellationToken.None, restart,
                () => throw applyFailure, error);
            Assert.AreEqual (2, errors);
            Assert.AreSame (applyFailure, lastError);
        }
        [TestMethod]
        public async Task ControlledVelopackResultsFollowStartupAndManualPolicies () {
            DateTime now = new (2026, 12, 20);
            Settings settings = new () { MuteUpgrade = true, MuteUpgradeDate = now };
            int saves = 0, updates = 0, noUpdates = 0;
            Func<Task> showUpdate = () => { updates++; return Task.CompletedTask; };
            Func<Task> showNoUpdate = () => { noUpdates++; return Task.CompletedTask; };
            Action save = () => saves++;

            await MainControl.HandleUpdateResult (true, false, settings, save, now, showUpdate, showNoUpdate);
            Assert.AreEqual (0, updates);
            await MainControl.HandleUpdateResult (true, true, settings, save, now, showUpdate, showNoUpdate);
            Assert.AreEqual (1, updates);
            Assert.IsTrue (settings.MuteUpgrade);
            await MainControl.HandleUpdateResult (false, true, settings, save, now, showUpdate, showNoUpdate);
            Assert.AreEqual (1, noUpdates);
            Assert.IsTrue (settings.MuteUpgrade);
            await MainControl.HandleUpdateResult (false, false, settings, save, now, showUpdate, showNoUpdate);
            Assert.IsFalse (settings.MuteUpgrade);
            Assert.AreEqual (1, saves);
            Assert.AreEqual (1, noUpdates);
        }
        [TestMethod]
        public async Task ManualCheckFailuresShowNoUpdateAndSuccessShowsUpdate () {
            int updates = 0, noUpdates = 0, logged = 0;
            Func<Task> showUpdate = () => { updates++; return Task.CompletedTask; };
            Func<Task> showNoUpdate = () => { noUpdates++; return Task.CompletedTask; };
            Action<Exception> log = _ => logged++;

            await MainControl.HandleManualUpdateCheck<string> (
                () => Task.FromResult<string?> ("available"), _ => showUpdate (), showNoUpdate, log);
            await MainControl.HandleManualUpdateCheck<string> (
                () => Task.FromResult<string?> (null), _ => showUpdate (), showNoUpdate, log);
            InvalidOperationException failure = new ("check failed");
            await MainControl.HandleManualUpdateCheck<string> (
                () => Task.FromException<string?> (failure), _ => showUpdate (), showNoUpdate, log);

            Assert.AreEqual (1, updates);
            Assert.AreEqual (2, noUpdates);
            Assert.AreEqual (1, logged);
        }

        [TestMethod]
        public void StartupMuteExpiresAndNoUpdateResetsItWhileManualChecksBypass () {
            DateTime now = new (2026, 12, 20, 12, 0, 0);
            Settings settings = new ();
            int saves = 0;
            Action save = () => saves++;

            MainControl.MuteUpdates (settings, save, now);
            Assert.IsTrue (settings.MuteUpgrade);
            Assert.AreEqual (now, settings.MuteUpgradeDate);
            Assert.AreEqual (1, saves);
            Assert.IsFalse (MainControl.ShouldShowUpdate (true, false, settings, save, now.AddDays (30)));
            Assert.IsTrue (MainControl.ShouldShowUpdate (true, true, settings, save, now));
            Assert.IsTrue (settings.MuteUpgrade);
            Assert.AreEqual (1, saves);

            Assert.IsTrue (MainControl.ShouldShowUpdate (true, false, settings, save, now.AddDays (30).AddTicks (1)));
            Assert.IsFalse (settings.MuteUpgrade);
            Assert.AreEqual (2, saves);

            MainControl.MuteUpdates (settings, save, now);
            Assert.IsFalse (MainControl.ShouldShowUpdate (false, false, settings, save, now));
            Assert.IsFalse (settings.MuteUpgrade);
            Assert.AreEqual (4, saves);
            Assert.IsFalse (MainControl.ShouldShowUpdate (false, true, settings, save, now));
        }

        [TestMethod]
        public void DelayUpdatesClearsMuteStampsDateAndSavesOnce () {
            DateTime now = new (2026, 12, 20);
            Settings settings = new () { MuteUpgrade = true, MuteUpgradeDate = now.AddDays (-10) };
            int saves = 0;
            Action save = () => saves++;

            MainControl.DelayUpdates (settings, save, now);
            Assert.IsFalse (settings.MuteUpgrade);
            Assert.AreEqual (now, settings.MuteUpgradeDate);
            Assert.AreEqual (1, saves);
            Assert.IsTrue (MainControl.ShouldShowUpdate (true, false, settings, save, now));
            Assert.AreEqual (1, saves);
        }

        [TestMethod]
        public void ManualNoUpdateShowsLocalizedNotificationAndPreservesOtherCards () {
            MainControl control = new ();
            StackPanel stack = control.GetControl<StackPanel> ("stackNotifications");
            control.ShowNotification ("Basic", false);

            control.ShowNoUpdateNotification (Localize);
            Dispatcher.UIThread.RunJobs ();

            Assert.IsTrue (control.IsVisible);
            Assert.AreEqual (2, stack.Children.Count);
            Assert.IsTrue (stack.IsVisible);

            Border card = (Border) stack.Children [0]!;
            TextBlock title = card.GetVisualDescendants ().OfType<TextBlock> ()
                .Single (text => text.Classes.Contains ("notificationTitle"));
            TextBlock message = card.GetVisualDescendants ().OfType<TextBlock> ()
                .Single (text => text.Classes.Contains ("notification"));
            Assert.AreEqual ("UPGRADE:NoUpgrade", title.Text);
            Assert.AreEqual (16d, title.FontSize);
            Assert.AreEqual ("UPGRADE:NoUpdateAvailable", message.Text);
            Assert.IsTrue (card.Classes.Contains ("noUpdate"));
            Assert.AreEqual (400d, card.Width);
            Assert.AreEqual (400d, card.MaxWidth);

            card.GetVisualDescendants ().OfType<Button> ().Single (button => button.Name == "notificationClose")
                .RaiseEvent (new RoutedEventArgs (Button.ClickEvent));
            Assert.AreEqual (1, stack.Children.Count);
            Assert.IsTrue (stack.IsVisible);
            control.Close ();
        }

        [TestMethod]
        public void ReplacingUpdatePreservesBasicCardsAndUsesLatestUpdateAction () {
            MainControl control = new ();
            StackPanel stack = control.GetControl<StackPanel> ("stackNotifications");
            int previousUpdate = 0, currentUpdate = 0, muted = 0;
            control.ShowNotification ("Basic", false);

            control.ShowUpdateCard (Localize, () => previousUpdate++, true, () => { }, () => muted++);
            Border oldCard = (Border) stack.Children [0]!;
            TextBlock title = oldCard.GetVisualDescendants ().OfType<TextBlock> ()
                .Single (text => text.Classes.Contains ("notificationTitle"));
            Assert.AreEqual (16d, title.FontSize);
            control.ShowUpdateCard (Localize, () => currentUpdate++, true, () => { }, () => muted++);
            Border card = (Border) stack.Children [0]!;
            Assert.AreEqual (2, stack.Children.Count);
            Assert.AreNotSame (oldCard, card);
            ActionButton (oldCard, 0).RaiseEvent (new RoutedEventArgs (Button.ClickEvent));
            Assert.AreEqual (0, previousUpdate);
            Assert.AreEqual (0, currentUpdate);

            ActionButton (card, 0).RaiseEvent (new RoutedEventArgs (Button.ClickEvent));
            Assert.AreEqual (1, currentUpdate);
            Assert.AreEqual (0, previousUpdate);
            Assert.AreEqual (1, stack.Children.Count);
            Assert.IsTrue (stack.IsVisible);

            control.ShowUpdateCard (Localize, () => currentUpdate++, true, () => { }, () => muted++);
            card = (Border) stack.Children [0]!;
            Assert.AreEqual (3, card.GetVisualDescendants ().OfType<Button> ().Count (button => button.Classes.Contains ("notificationAction")));
            ActionButton (card, 0).RaiseEvent (new RoutedEventArgs (Button.ClickEvent));
            Assert.AreEqual (2, currentUpdate);
            Assert.AreEqual (0, previousUpdate);
            Assert.AreEqual (0, muted);
        }

        [TestMethod]
        public void LaterClearsMuteAndSavesOnceButCloseDoesNot () {
            MainControl control = new ();
            StackPanel stack = control.GetControl<StackPanel> ("stackNotifications");
            DateTime now = new (2026, 12, 20);
            Settings settings = new () { MuteUpgrade = true, MuteUpgradeDate = now.AddDays (-5) };
            int saves = 0;
            Action delay = () => MainControl.DelayUpdates (settings, () => saves++, now);
            Action mute = () => MainControl.MuteUpdates (settings, () => saves++, now);

            control.ShowUpdateCard (Localize, () => { }, false, delay, mute);
            Border card = (Border) stack.Children [0]!;
            Assert.IsFalse (ActionButton (card, 0).IsEnabled);
            ActionButton (card, 1).RaiseEvent (new RoutedEventArgs (Button.ClickEvent));
            Assert.IsFalse (settings.MuteUpgrade);
            Assert.AreEqual (now, settings.MuteUpgradeDate);
            Assert.AreEqual (1, saves);

            control.ShowUpdateCard (Localize, () => { }, true, delay, mute);
            card = (Border) stack.Children [0]!;
            card.GetVisualDescendants ().OfType<Button> ().Single (button => button.Name == "notificationClose")
                .RaiseEvent (new RoutedEventArgs (Button.ClickEvent));
            Assert.IsFalse (settings.MuteUpgrade);
            Assert.AreEqual (1, saves);

            control.ShowUpdateCard (Localize, () => { }, true, delay, mute);
            card = (Border) stack.Children [0]!;
            ActionButton (card, 2).RaiseEvent (new RoutedEventArgs (Button.ClickEvent));
            Assert.IsTrue (settings.MuteUpgrade);
            Assert.AreEqual (now, settings.MuteUpgradeDate);
            Assert.AreEqual (2, saves);
            Assert.IsFalse (stack.IsVisible);
        }

        private static string Localize (string key) => key;

        private static Button ActionButton (Border card, int index) =>
            card.GetVisualDescendants ().OfType<Button> ().Single (button => button.Name == $"notificationAction{index}");
    }
}