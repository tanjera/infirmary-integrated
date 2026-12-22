/* Infirmary Integrated Scenario Editor
 * By Ibi Keller (Tanjera), (c) 2023
 */

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

using II;

using IISE.Controls;
using IISE.Windows;

namespace IISE {

    public partial class WindowMain : Window {
        public App? Instance;
        
        /* Main data structure to build our scene into */
        private Scenario Scenario;
        
        public WindowStates WindowStatus = WindowStates.Null;   // Monitors status of the Window; Active? Closed?

        /* Pointers for interface items */
        private TabControl ITabControl;
        private PanelSimulation IPanelSimulation;
        private PanelStepEditor IPanelStepEditor;
        private PanelParameters IPanelParameters;

        /* Data structures for use */
        private string? _saveFilePath;
        
        public enum WindowStates {
            Null,
            Active,
            Closed
        }
        
        public WindowMain (App? app) {
            Instance = app;
            
            InitializeComponent ();

            Init ();
        }

        private void InitializeComponent () {
            AvaloniaXamlLoader.Load (this);
        }

        private void Init () {
            DataContext = this;

            ITabControl = this.GetControl<TabControl> ("tabControl");
            IPanelParameters = new PanelParameters (Instance) { Name = "panelParameters" };
            IPanelSimulation = new PanelSimulation (Instance) { Name = "panelSimulation" };
            IPanelStepEditor = new PanelStepEditor (Instance) { Name = "panelStepEditor" };

            this.GetControl<TabItem> ("tiPanelParameters").Content = IPanelParameters;
            this.GetControl<TabItem> ("tiPanelSimulation").Content = IPanelSimulation;
            this.GetControl<TabItem> ("tiPanelStepEditor").Content = IPanelStepEditor;
            
            if (!II.Settings.Instance.Exists () || !(Instance?.Settings.AcceptedEULA ?? false)) {
                DialogEULA ();
            }

            Dispatcher.UIThread.InvokeAsync (async () => {
                await InitScenario ();

                await InitUpgradeVelopack ();
            });
        }
        
        public async Task DialogAbout () {
            DialogAbout dlg = new ();
            await dlg.ShowDialog (this);
        }
        
        private void DialogEULA () {
            Dispatcher.UIThread.InvokeAsync (async () => {
                DialogEULA dlg = new (Instance);
                dlg.Activate ();

                if (!this.IsVisible)                    // Avalonia's parent must be visible to attach a window
                    this.Show ();

                await dlg.ShowDialog (this);
            });
        }
        
        private async Task Exit (bool toConfirm = true) {
            if (toConfirm && Scenario.Steps.Count > 0) {
                DialogMessage dlg = new () {
                    Title = "Lose Unsaved Work?",
                    Message = "Are you sure you want to continue? All unsaved work will be lost!",
                    Option = DialogMessage.Options.YesNo,
                    Indicator = DialogMessage.Indicators.InfirmaryIntegratedScenarioEditor
                };
                DialogMessage.Responses? response = await dlg.AsyncShow (this);

                if (response != null && response == DialogMessage.Responses.Yes)
                    await Instance?.Exit ();
                else
                    return;
            } else
                await Instance?.Exit ();
        }

        private async Task<bool> PromptUnsavedWork () {
            DialogMessage dlg = new () {
                Title = "Lose Unsaved Work?",
                Message = "Are you sure you want to continue? All unsaved work will be lost!",
                Option = DialogMessage.Options.YesNo,
                Indicator = DialogMessage.Indicators.InfirmaryIntegratedScenarioEditor
            };
            DialogMessage.Responses? response = await dlg.AsyncShow (this);

            return (response != null && response == DialogMessage.Responses.Yes);
        }

        private async Task InitScenario () {
            _saveFilePath = null;

            Scenario s = new Scenario (new Timer(), true);
            s.Steps.First().Name = "Initial Step";
            
            await SetScenario (s);
        }

        private async Task SetScenario (Scenario scenario) {
            Scenario = scenario;

            await IPanelSimulation.SetScenario (Scenario);
            await IPanelStepEditor.SetScenario (Scenario);
            await IPanelParameters.SetStep (Scenario.Steps.First());

            ITabControl.SelectedIndex = 0;
        }

        public async Task SetStep (Scenario.Step? step) {
            await IPanelParameters.SetStep (step);
        }

        public async Task UpdateStep () {
            await IPanelParameters.UpdateView ();
        }

        private async Task NewScenario () {
            if (await PromptUnsavedWork () == false)
                return;

            await InitScenario ();
        }

        private async Task LoadScenario () {
            if (await PromptUnsavedWork () == false)
                return;

            string filepath = await LoadDialog ();
            if (String.IsNullOrEmpty (filepath))
                return;

            Scenario? res = await LoadFile (filepath);
            if (res == null)
                await LoadFail ();
            else {
                _saveFilePath = filepath;
                await SetScenario (res);
            }

            if (res is not null && res.Steps.Count == 0) {
                DialogMessage dlg = new() {
                    Title = "No Steps Loaded",
                    Message = "The loaded Scenario has no Step. This may result in unintended Simulator functionality such as empty tracings and no vital signs showing. Please add a Step!",
                    Option = DialogMessage.Options.Ok,
                    Indicator = DialogMessage.Indicators.InfirmaryIntegratedScenarioEditor
                };
                
                await dlg.AsyncShow (this);
            }
        }

        private async Task SaveScenario (bool useCurrentFile = false) {
            if (Scenario.Steps.Count == 0) {
                DialogMessage dlg = new() {
                    Title = "Failed to Save: No Steps Found",
                    Message = "The Scenario has no Steps and cannot be saved yet. Saving a file without Steps will result in unintended simulator functionality such as empty tracings and no vital signs showing. Please add a Step in order to save!",
                    Option = DialogMessage.Options.Ok,
                    Indicator = DialogMessage.Indicators.InfirmaryIntegratedScenarioEditor
                };
                
                await dlg.AsyncShow (this);
                
            } else {

                string filepath;

                if (useCurrentFile && !String.IsNullOrEmpty (_saveFilePath))
                    filepath = _saveFilePath;
                else
                    filepath = await SaveDialog ();

                if (String.IsNullOrEmpty (filepath))
                    return;

                _saveFilePath = filepath;
                await SaveFile (filepath);
            }
        }

        private async Task<string> LoadDialog () {
            Window wdwMain = this.GetControl<Window> ("wdwMain");
            
            if (!wdwMain.StorageProvider.CanOpen) {
                return "" ;
            }
            
            var fpoo = new FilePickerOpenOptions ()
            {
                SuggestedFileName = "simulation",
                AllowMultiple = false,
                
                FileTypeFilter = [
                    new FilePickerFileType("Infirmary Integrated Simulations")
                    {
                        Patterns = ["*.ii"],
                        MimeTypes = ["text/plain"]
                    }
                ],
                SuggestedStartLocation = await wdwMain.StorageProvider.TryGetWellKnownFolderAsync(WellKnownFolder.Documents)
            };

            var files = await wdwMain.StorageProvider.OpenFilePickerAsync(fpoo);
            
            return files.First()?.TryGetLocalPath() is not null
                ? files?.First()?.TryGetLocalPath() ?? ""
                : "";
        
        }

        private async Task<string> SaveDialog () {
            
            Window wdwMain = this.GetControl<Window> ("wdwMain");
            
            if (!wdwMain.StorageProvider.CanSave) {
                return "";
            }
            var fpso = new FilePickerSaveOptions
            {
                SuggestedFileName = "simulation",
                DefaultExtension = ".ii",
                FileTypeChoices = [
                    new FilePickerFileType("Infirmary Integrated Simulations")
                    {
                        Patterns = ["*.ii"],
                        MimeTypes = ["text/plain"]
                    }
                ],
                SuggestedStartLocation = await wdwMain.StorageProvider.TryGetWellKnownFolderAsync(WellKnownFolder.Documents)
            };
            
            IStorageFile? file = await wdwMain.StorageProvider.SaveFilePickerAsync(fpso);

            return file is not null && file.TryGetLocalPath () is not null
                ? file.TryGetLocalPath () ?? ""
                : "";
        }

        private async Task<Scenario?> LoadFile (string filepath) {
            StreamReader sr = new StreamReader (filepath);

            try {
                // Read savefile metadata indicating data formatting
                // Supports II:T1 file structure
                string metadata = sr.ReadLine ();
                if (!metadata.StartsWith (".ii:t1")) {
                    return null;
                }

                // Savefile type 1: validated and encrypted
                // Line 1 is metadata (.ii:t1)
                // Line 2 is hash for validation (hash taken of raw string data, unobfuscated)
                // Line 3 is savefile data encrypted by AES encoding
                string hash = (await sr.ReadLineAsync ())?.Trim () ?? "";
                string file = Encryption.DecryptAES ((await sr.ReadToEndAsync ()).Trim ());

                // Original save files used MD5, later changed to SHA256
                if (hash != Encryption.HashSHA256 (file) && hash != Encryption.HashMD5 (file)) {
                    return null;
                }

                string? line, pline;
                StringBuilder pbuffer;
                Scenario loadScene = new (new Timer());

                using (StringReader sRead = new (file)) {
                    while (!String.IsNullOrEmpty (line = await sRead.ReadLineAsync ())) {
                        line = line.Trim ();

                        if (line == "> Begin: Scenario") {
                            pbuffer = new StringBuilder ();
                            while ((pline = (await sRead.ReadLineAsync ())?.Trim ()) != null
                                && pline != "> End: Scenario")
                                pbuffer.AppendLine (pline);

                            await loadScene.Load (pbuffer.ToString ());
                        }
                    }
                }

                return loadScene;
            } catch {
                return null;
            } finally {
                sr.Close ();
            }
        }

        private async Task LoadFail () {
            DialogMessage dlg = new () {
                Title = "Unable to Load File",
                Message = "The selected file was unable to be loaded. Perhaps the file was damaged or edited outside of Infirmary Integrated.",
                Option = DialogMessage.Options.Ok,
                Indicator = DialogMessage.Indicators.InfirmaryIntegratedScenarioEditor
            };
            await dlg.AsyncShow (this);
        }

        private async Task SaveFile (string filepath, int indent = 1) {
            Scenario.Updated = DateTime.UtcNow;

            string dent = Utility.Indent (indent);
            StringBuilder sb = new ();

            sb.AppendLine ($"{dent}> Begin: Scenario");
            sb.Append (await Scenario.Save (indent + 1));
            sb.AppendLine ($"{dent}> End: Scenario");

            // Save in II:T1 format
            StreamWriter sw = new StreamWriter (filepath);
            await sw.WriteLineAsync (".ii:t1");                                            // Metadata (type 1 savefile)

            await sw.WriteLineAsync (Encryption.HashSHA256 (sb.ToString ()));              // Hash for validation
            await sw.WriteAsync (Encryption.EncryptAES (sb.ToString ()));                  // Savefile data encrypted with AES

#if DEBUG
            /* Note: the following debugging code CRASHES the Load() process */
            //sw.WriteLine ($"{Environment.NewLine}{Environment.NewLine}");
            //sw.WriteLine (sb.ToString ());                                      // FOR DEBUGGING: An unencrypted write call; human-readable output
#endif

            sw.Close ();
        }

        /// <summary>
        /// Shows a notification card in the top-right corner of the window.
        /// </summary>
        /// <param name="message">The notification text to display.</param>
        /// <param name="autoDismiss">If true, the card dismisses itself after a short delay.</param>
        public void ShowNotification (string message, bool autoDismiss = true) {
            ShowNotification (new NotificationOptions {
                Message = message,
                AutoDismiss = autoDismiss
            });
        }

        public void ShowNotification (NotificationOptions options) {
            ArgumentNullException.ThrowIfNull (options);
            if (!Dispatcher.UIThread.CheckAccess ()) {
                Dispatcher.UIThread.Post (() => ShowNotification (options));
                return;
            }

            Notifications.Show (this.GetControl<StackPanel> ("stackNotifications"), options);
        }
        
        public void MenuFileNew_Click (object sender, RoutedEventArgs e)
            => _ = NewScenario ();

        public void MenuFileLoad_Click (object sender, RoutedEventArgs e)
            => _ = LoadScenario ();

        public void MenuFileSave_Click (object sender, RoutedEventArgs e)
            => _ = SaveScenario (true);

        public void MenuFileSaveAs_Click (object sender, RoutedEventArgs e)
            => _ = SaveScenario (false);

        public void MenuFileExit_Click (object sender, RoutedEventArgs e)
            => _ = Exit (true);

        public void MenuHelpAbout_Click (object sender, RoutedEventArgs e)
            => _ = DialogAbout ();
        
        
        private void OnLoaded (object? sender, RoutedEventArgs e) {
            WindowStatus = WindowStates.Active;
            
            if (Instance?.Settings.UI?.ScenarioEditor is not null) {
                var pos = new PixelPoint (
                    Instance.Settings.UI.ScenarioEditor.X < 0 ? 0 : Instance.Settings.UI.ScenarioEditor.X ?? Position.X,
                    Instance.Settings.UI.ScenarioEditor.Y < 0 ? 0 : Instance.Settings.UI.ScenarioEditor.Y ?? Position.Y);

                if (Screens.All.Any(o => o.WorkingArea.Contains (pos))) { 
                    Position = pos;
                }

                if (Instance.Settings.UI.ScenarioEditor.WindowState == WindowState.Normal) {
                    SizeToContent = SizeToContent.Manual;
                    Width = Instance.Settings.UI.ScenarioEditor.Width ?? Width;
                    Height = Instance.Settings.UI.ScenarioEditor.Height ?? Height;
                } else {
                    WindowState = Instance.Settings.UI.ScenarioEditor.WindowState ?? WindowState;
                }
            }
        }
        
        private void OnClosing (object? sender, WindowClosingEventArgs e) {
            if (Instance?.Settings.UI is not null && WindowStatus == WindowStates.Active) {
                Instance.Settings.UI.ScenarioEditor = new() {
                    X = Position.X,
                    Y = Position.Y,
                    Width = Width,
                    Height = Height,
                    WindowState = WindowState
                };
                
                Instance.Settings.Save();
            }
        }

        private void OnClosed (object sender, EventArgs e) {
            WindowStatus = WindowStates.Closed;
            
            Exit ();
        }
    }
}