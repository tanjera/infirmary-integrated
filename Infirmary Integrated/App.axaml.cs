using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using II;
using II.Localization;
using II.Server;
using IISE;
using LibVLCSharp.Shared;

namespace IISIM {

    public class App : Application {
        public string []? StartArgs;
        
        public II.Timer TimerSimulation = new();
        public System.Timers.Timer TimerMain = new ();
        
        public II.Settings.Instance Settings = new ();
        public Server? Server;
        public Mirror? Mirror;
        public Language? Language;

        public Scenario? Scenario;
        public Physiology? Physiology { get => Scenario?.Physiology; }

        public Splash? WindowSplash;
        public Control? WindowControl;
        
        public ScenarioEditor? WindowScenarioEditor;

        public DeviceMonitor? DeviceMonitor;
        public DeviceECG? DeviceECG;
        public DeviceDefib? DeviceDefib;
        public DevicePacer? DevicePacer;
        public DeviceIABP? DeviceIABP;
        public DeviceEFM? DeviceEFM;


        /* For temporary unpacking of files on runtime e.g. audio */
        public string PathTemporary = Path.Combine (Path.GetTempPath (), Guid.NewGuid ().ToString ());

        /* Audio Engine */
        public LibVLC? AudioLib;

        public override void Initialize () {
            AvaloniaXamlLoader.Load (this);

            Server = new Server (TimerSimulation);
            Mirror = new Mirror (TimerSimulation);
            Language = new ();
            
            TimerMain.Interval = 10; // q 10 milliseconds
            TimerMain.Start ();

            TimerMain.Elapsed += TimerSimulation.Process;
            TimerSimulation.Set (10);
            TimerSimulation.Start ();
            
            II.File.Init ();                                            // Init file structure (for config file, temp files)
            Settings.Load ();                                           // Load config file
            ActualThemeVariantChanged += (_, _) => UpdateThemeBrushes (); // Re-resolve brushes when the OS appearance changes (System mode)
            ApplyThemeVariant (Settings.Theme);                         // Apply the saved appearance theme (System/Light/Dark)
            Language = new (Settings.Language);                         // Load localization dictionary based on settings

            try {                                                       // try/catch in case LibVLC is not installed, fails, etc.
                AudioLib = new ();                                      // Init audio engine library
            } catch {
                AudioLib = null;
            }
        }

        public override async void OnFrameworkInitializationCompleted () {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) {
                StartArgs = desktop.Args;      // Must set *before* new Window_Main(this) for loading file from desktop

                WindowSplash = new ();
                WindowControl = new (this);

                /* Show the splash screen for 2 seconds, then swap out to the main window
                 * Note: Still run through Window_Splash logic for testing, even if Task.Delay(0)
                 */
                desktop.MainWindow = WindowSplash;
                WindowSplash.Show ();

#if RELEASE     // Splash screen for 2 seconds for Release version
                await Task.Delay (2000);
#else           // Otherwise (Debug version) immediately close splash screen
                await Task.Delay (200);
#endif

                WindowSplash.Hide ();
                WindowControl.Show ();

                desktop.MainWindow = WindowControl;

                WindowSplash.Close ();

                if (OperatingSystem.IsMacOS ())
                    _ = MacOSRegisterLaunchServices ();
            }

            base.OnFrameworkInitializationCompleted ();
        }

        public void PauseSimulation () {
            if (Settings.State == II.Settings.Instance.States.Running) {
                TimerSimulation.Pause ();
                Settings.State = II.Settings.Instance.States.Paused;
                
            } else if (Settings.State == II.Settings.Instance.States.Paused) {
                TimerSimulation.Unpause ();
                Settings.State = II.Settings.Instance.States.Running;
            }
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

            if (Resources ["ThemeNestedBackgroundBrush"] is Avalonia.Media.SolidColorBrush nested)
                nested.Color = light ? Avalonia.Media.Color.Parse ("#f2f2f2") : Avalonia.Media.Color.Parse ("#2b2b2b");

            if (Resources ["SystemRegionBrush"] is Avalonia.Media.SolidColorBrush systemRegion)
                systemRegion.Color = light ? Avalonia.Media.Color.Parse ("#f2f2f2") : Avalonia.Media.Color.Parse ("#383838");

            if (Resources ["ThemeBorderBrush"] is Avalonia.Media.SolidColorBrush border)
                border.Color = light ? Avalonia.Media.Color.Parse ("#D0D0D0") : Avalonia.Media.Color.Parse ("#B0B0B0");

            if (Resources ["ThemeLinkBrush"] is Avalonia.Media.SolidColorBrush link)
                link.Color = light ? Avalonia.Media.Color.Parse ("#1976D2") : Avalonia.Media.Color.Parse ("#64B5F6");

            if (Resources ["AdvisoryBackgroundBrush"] is Avalonia.Media.SolidColorBrush advisoryBackground)
                advisoryBackground.Color = light ? Avalonia.Media.Color.Parse ("#FFFBEB") : Avalonia.Media.Color.Parse ("#422006");

            if (Resources ["AdvisoryBorderBrush"] is Avalonia.Media.SolidColorBrush advisoryBorder)
                advisoryBorder.Color = Avalonia.Media.Color.Parse ("#F59E0B");   // Saturated amber reads well on both light and dark
        }
        
        public void OnMenuAbout_Click (object sender, EventArgs e) {
            if (WindowControl is not null)
                _ = WindowControl.DialogAbout ();
        }

        public void Exit () {
            // Close all Windows!
                WindowSplash?.Close ();
            
            if (WindowControl?.WindowStatus != Control.WindowStates.Closed)
                WindowControl?.Close ();
            
            // Close all Devices!
            if (DeviceDefib?.WindowStatus != DeviceWindow.WindowStates.Closed)
                DeviceDefib?.Close ();
            
            if (DeviceECG?.WindowStatus != DeviceWindow.WindowStates.Closed)
                DeviceECG?.Close ();
            
            if (DeviceEFM?.WindowStatus != DeviceWindow.WindowStates.Closed)
                DeviceEFM?.Close ();
            
            if (DeviceIABP?.WindowStatus != DeviceWindow.WindowStates.Closed)
                DeviceIABP?.Close ();
            
            if (DeviceMonitor?.WindowStatus != DeviceWindow.WindowStates.Closed)
                DeviceMonitor?.Close ();

            try {
                // If not fully initialized, may throw an exception... since exiting, just abort.
                AudioLib?.Dispose ();
            } finally {
                if (Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime dl){
                    dl.Shutdown();
                }
            }
        }

        public static Task MacOSRegisterLaunchServices () {
            /* Mac OS X Launch Services is a registration service that links the .app's Info.plist w/ file types.
             * By registering with Launch Services, the OS should recognize the file extension (.ii) in the Info.plist
             * and attempt to recognize the files as being associated with this app.
             */

            try {   // This function is a "fire and forget"- hopefully it works, possibly it won't; either way, it won't hang.
                string execAssembly = Assembly.GetExecutingAssembly ().Location;
                string execApp = execAssembly.Substring (0, execAssembly.IndexOf ("Infirmary Integrated.app") + "Infirmary Integrated.app".Length);
                Process proc = new Process ();
                proc.StartInfo.FileName = "/System/Library/Frameworks/CoreServices.framework/Frameworks/LaunchServices.framework/Support/lsregister";
                proc.StartInfo.Arguments = $"-R -f {execApp}";
                proc.StartInfo.UseShellExecute = false;
                proc.Start ();
                proc.WaitForExit ();

                Console.WriteLine ($"Registered {execApp} with Mac OS X Launch Services");

                return Task.CompletedTask;
            } catch {
                return Task.CompletedTask;
            }
        }
    }
}