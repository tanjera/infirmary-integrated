using System;
using System.Collections.Generic;
using System.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace IISIM {
    public sealed class NotificationOptions {
        public string? Title { get; init; }
        public string Message { get; init; } = String.Empty;
        public string? StyleClass { get; init; }
        public bool AutoDismiss { get; init; } = true;
        public IReadOnlyList<NotificationAction> Actions { get; init; } = Array.Empty<NotificationAction> ();
        internal Action? Dismiss { get; set; }
    }

    public sealed class NotificationAction {
        public string Label { get; }
        public Action Callback { get; }
        public bool IsEnabled { get; }

        public NotificationAction (string label, Action callback, bool isEnabled = true) {
            Label = label ?? throw new ArgumentNullException (nameof (label));
            Callback = callback ?? throw new ArgumentNullException (nameof (callback));
            IsEnabled = isEnabled;
        }
    }

    internal static class Notifications {
        public static void Show (StackPanel stack, NotificationOptions options) {
            ArgumentNullException.ThrowIfNull (options);

            if (!Dispatcher.UIThread.CheckAccess ()) {
                Dispatcher.UIThread.Post (() => Show (stack, options));
                return;
            }

            Grid header = new () {
                ColumnDefinitions = {
                    new ColumnDefinition () { Width = new GridLength (1, GridUnitType.Star) },
                    new ColumnDefinition () { Width = GridLength.Auto }
                }
            };
            StackPanel messagePanel = new ();

            if (!String.IsNullOrWhiteSpace (options.Title)) {
                messagePanel.Children.Add (new TextBlock {
                    Classes = { "notificationTitle" },
                    Text = options.Title
                });
            }

            messagePanel.Children.Add (new TextBlock {
                Classes = { "notification" },
                Text = options.Message
            });
            header.Children.Add (messagePanel);

            string closeText = "X";
            Button closeButton = new () {
                Name = "notificationClose",
                Classes = { "notificationClose" },
                Content = closeText
            };
            ToolTip.SetTip (closeButton, closeText);
            Grid.SetColumn (closeButton, 1);
            header.Children.Add (closeButton);

            StackPanel content = new () {
                Children = { header }
            };
            bool dismissed = false;
            DispatcherTimer? timer = null;
            List<(Button Button, NotificationAction Action)> actionButtons = new ();

            if (options.Actions.Count > 0) {
                StackPanel actions = new () {
                    Classes = { "notificationActions" }
                };

                foreach ((NotificationAction action, int index) in options.Actions.Select ((action, index) => (action, index))) {
                    Button actionButton = new () {
                        Name = $"notificationAction{index}",
                        Classes = { "notificationAction" },
                        Content = new TextBlock {
                            Text = action.Label,
                            TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                            TextAlignment = Avalonia.Media.TextAlignment.Center
                        },
                        IsEnabled = action.IsEnabled
                    };
                    actions.Children.Add (actionButton);
                    actionButtons.Add ((actionButton, action));
                }

                content.Children.Add (actions);
            }

            Border card = new () {
                Classes = { "notification" },
                Child = content
            };
            if (!String.IsNullOrWhiteSpace (options.StyleClass))
                card.Classes.Add (options.StyleClass);

            void dismiss () {
                if (dismissed)
                    return;

                dismissed = true;
                timer?.Stop ();
                stack.Children.Remove (card);
                stack.IsVisible = stack.Children.Count > 0;
            }

            options.Dismiss = dismiss;

            foreach ((Button actionButton, NotificationAction action) in actionButtons) {
                actionButton.Click += (_, _) => {
                    if (dismissed || !action.IsEnabled)
                        return;

                    dismiss ();
                    action.Callback ();
                };
            }

            closeButton.Click += (_, _) => dismiss ();

            if (options.AutoDismiss) {
                timer = new DispatcherTimer {
                    Interval = TimeSpan.FromSeconds (8)
                };
                timer.Tick += (_, _) => dismiss ();
            }

            stack.Children.Insert (0, card);
            stack.IsVisible = true;
            timer?.Start ();
        }
    }
}