using System;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

using II;
using II.Localization;

namespace IISE {

    public partial class App : Application {
        public static string []? Start_Args;

        public II.Settings.Instance Settings = new ();
        
        public Language? Language = new Language ();

        public Scenario? Scenario;

        public WindowSplash? WindowSplash;
        public WindowMain? WindowMain;

        public override void Initialize () {
            AvaloniaXamlLoader.Load (this);
            
            Settings.Load ();                                           // Load config file
            ActualThemeVariantChanged += (_, _) => UpdateThemeBrushes (); // Re-resolve brushes when the OS appearance changes (System mode)
            ApplyThemeVariant (Settings.Theme);                         // Apply the saved appearance theme (System/Light/Dark)
        }

        public void ApplyThemeVariant (II.Settings.Instance.Themes theme) {
            /* System = follow the OS appearance (null), Light/Dark = override */
            RequestedThemeVariant = theme switch {
                II.Settings.Instance.Themes.Light => Avalonia.Styling.ThemeVariant.Light,
                II.Settings.Instance.Themes.Dark => Avalonia.Styling.ThemeVariant.Dark,
                _ => null
            };
            UpdateThemeBrushes ();
        }

        private void UpdateThemeBrushes () {
            /* Resolve the effective appearance (requested, or the OS one for "System") */
            var variant = RequestedThemeVariant ?? ActualThemeVariant;
            bool light = variant != Avalonia.Styling.ThemeVariant.Dark;

            if (Resources ["ThemeBackgroundBrush"] is Avalonia.Media.SolidColorBrush background)
                background.Color = light ? Avalonia.Media.Colors.White : Avalonia.Media.Color.Parse ("#2B2B2B");

            if (Resources ["ThemeBorderBrush"] is Avalonia.Media.SolidColorBrush border)
                border.Color = light ? Avalonia.Media.Colors.Black : Avalonia.Media.Color.Parse ("#B0B0B0");
            
            if (Resources ["ThemeGridSplitter"] is Avalonia.Media.SolidColorBrush splitter)
                splitter.Color = light ? Avalonia.Media.Color.Parse ("#999999") : Avalonia.Media.Color.Parse ("#B0B0B0");
            
            if (Resources ["ThemeTabBackgroundBrush"] is Avalonia.Media.SolidColorBrush tab)
                tab.Color = light ? Avalonia.Media.Color.Parse ("#f2f2f2") : Avalonia.Media.Color.Parse ("#383838");

            if (Resources ["ThemeTabStripBackgroundBrush"] is Avalonia.Media.SolidColorBrush strip)
                strip.Color = light ? Avalonia.Media.Color.Parse ("#d2d2d2") : Avalonia.Media.Color.Parse ("#2B2B2B");
        }

#pragma warning disable CS1998 // Async method lacks 'await' operators and will run synchronously

        public override async void OnFrameworkInitializationCompleted () {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) {
                WindowSplash = new ();
                WindowMain = new (this);

                // Show the splash screen for 2 seconds, then swap out to the main window
                desktop.MainWindow = WindowSplash;
                WindowSplash.Show ();

#if !DEBUG
                await Task.Delay (2000);
#endif

                WindowSplash.Hide ();
                WindowMain.Show ();

                desktop.MainWindow = WindowMain;

                WindowSplash.Close ();

                Start_Args = desktop.Args;
            }

            base.OnFrameworkInitializationCompleted ();
        }

#pragma warning restore CS1998 // Async method lacks 'await' operators and will run synchronously

        public void OnMenuAbout_Click (object sender, EventArgs e) {
            if (WindowMain is not null)
                _ = WindowMain.DialogAbout ();
        }

        public Task Exit () {
            WindowSplash?.Close ();
            
            if (WindowMain?.WindowStatus != WindowMain.WindowStates.Closed)
                WindowMain?.Close ();

            return Task.CompletedTask;
        }
    }
}