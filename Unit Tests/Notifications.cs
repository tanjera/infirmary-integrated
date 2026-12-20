extern alias Simulator;

using System;
using System.Linq;
using System.Threading;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Simulator::IISIM;
using MainControl = Simulator::IISIM.Control;

namespace Tests {

    [TestClass]
    public class AvaloniaTestSetup {
        [AssemblyInitialize]
        public static void Initialize (TestContext _) {
            AppBuilder.Configure<Application> ()
                .UseHeadless (new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = true })
                .SetupWithoutStarting ();
        }
    }

    [TestClass]
    public class NotificationTests {

        [TestMethod]
        public void BasicCardsStackNewestFirstAndCloseHidesOverlay () {
            MainControl control = new ();
            StackPanel stack = control.GetControl<StackPanel> ("stackNotifications");

            control.ShowNotification ("First");
            control.ShowNotification ("Second");

            Assert.AreEqual (2, stack.Children.Count);
            Border newest = (Border) stack.Children [0]!;
            Border oldest = (Border) stack.Children [1]!;
            Assert.AreEqual ("Second", GetText (newest, "notification"));
            Assert.AreEqual ("First", GetText (oldest, "notification"));
            Assert.IsTrue (stack.IsVisible);

            GetCloseButton (newest).RaiseEvent (new RoutedEventArgs (Button.ClickEvent));
            GetCloseButton (newest).RaiseEvent (new RoutedEventArgs (Button.ClickEvent));
            Assert.AreEqual (1, stack.Children.Count);
            Assert.IsTrue (stack.IsVisible);

            GetCloseButton (oldest).RaiseEvent (new RoutedEventArgs (Button.ClickEvent));
            Assert.AreEqual (0, stack.Children.Count);
            Assert.IsFalse (stack.IsVisible);
        }

        [TestMethod]
        public void CloseAndDisabledActionsDoNotInvokeCallbacks () {
            MainControl control = new ();
            StackPanel stack = control.GetControl<StackPanel> ("stackNotifications");
            int callbackCount = 0;

            control.ShowNotification (new NotificationOptions {
                Message = "Persistent",
                AutoDismiss = false,
                Actions = new[] { new NotificationAction ("Unavailable", () => callbackCount++, false) }
            });

            Border card = (Border) stack.Children [0]!;
            Button action = GetActionButton (card);
            Assert.IsFalse (action.IsEnabled);
            action.RaiseEvent (new RoutedEventArgs (Button.ClickEvent));
            Assert.AreEqual (1, stack.Children.Count);
            Assert.AreEqual (0, callbackCount);

            GetCloseButton (card).RaiseEvent (new RoutedEventArgs (Button.ClickEvent));
            action.RaiseEvent (new RoutedEventArgs (Button.ClickEvent));
            Assert.AreEqual (0, stack.Children.Count);
            Assert.AreEqual (0, callbackCount);
            Assert.IsFalse (stack.IsVisible);
        }

        [TestMethod]
        public void StyledCardRendersTitleAndDismissesBeforeInvokingAction () {
            MainControl control = new ();
            StackPanel stack = control.GetControl<StackPanel> ("stackNotifications");
            int callbackCount = 0;
            bool cardWasDismissed = false;

            control.ShowNotification (new NotificationOptions {
                Title = "Update Available",
                Message = "A new version is ready.",
                StyleClass = "upgrade",
                AutoDismiss = false,
                Actions = new[] {
                    new NotificationAction ("Update now", () => {
                        callbackCount++;
                        cardWasDismissed = stack.Children.Count == 0;
                    })
                }
            });

            Border card = (Border) stack.Children [0]!;
            Assert.IsTrue (card.Classes.Contains ("upgrade"));
            Assert.AreEqual ("Update Available", GetText (card, "notificationTitle"));
            Assert.AreEqual ("A new version is ready.", GetText (card, "notification"));

            GetActionButton (card).RaiseEvent (new RoutedEventArgs (Button.ClickEvent));
            GetActionButton (card).RaiseEvent (new RoutedEventArgs (Button.ClickEvent));
            Assert.AreEqual (1, callbackCount);
            Assert.IsTrue (cardWasDismissed);
            Assert.AreEqual (0, stack.Children.Count);
            Assert.IsFalse (stack.IsVisible);
        }

        [TestMethod]
        public void AutoDismissOccursAfterEightSecondsAndPersistentCardRemains () {
            MainControl control = new ();
            StackPanel stack = control.GetControl<StackPanel> ("stackNotifications");

            control.ShowNotification ("Temporary");
            control.ShowNotification (new NotificationOptions {
                Title = "Persistent",
                Message = "This card requires an action.",
                AutoDismiss = false
            });

            Thread.Sleep (TimeSpan.FromMilliseconds (8500));
            Dispatcher.UIThread.RunJobs ();

            Assert.AreEqual (1, stack.Children.Count);
            Assert.AreEqual ("Persistent", GetText ((Border) stack.Children [0]!, "notificationTitle"));
            Assert.IsTrue (stack.IsVisible);
        }

        private static string? GetText (Border card, string className) =>
            card.GetVisualDescendants ().OfType<TextBlock> ()
                .Single (textBlock => textBlock.Classes.Contains (className)).Text;

        private static Button GetCloseButton (Border card) =>
            card.GetVisualDescendants ().OfType<Button> ().Single (button => button.Name == "notificationClose");

        private static Button GetActionButton (Border card) =>
            card.GetVisualDescendants ().OfType<Button> ().Single (button => button.Classes.Contains ("notificationAction"));
    }
}