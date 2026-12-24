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

    public partial class ScenarioEditor : Window {
        public IISIM.App? Instance;
        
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
        private bool _closeConfirmed;
        
        public enum WindowStates {
            Null,
            Active,
            Closed
        }
        
        public ScenarioEditor (IISIM.App? app) {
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

            TabItem tiPanelParameters = this.GetControl<TabItem> ("tiPanelParameters");
            TabItem tiPanelSimulation = this.GetControl<TabItem> ("tiPanelSimulation");
            TabItem tiPanelStepEditor = this.GetControl<TabItem> ("tiPanelStepEditor");
            
            tiPanelParameters.Content = IPanelParameters;
            tiPanelSimulation.Content = IPanelSimulation;
            tiPanelStepEditor.Content = IPanelStepEditor;

            tiPanelParameters.Header = Instance?.Language?.Localize ("SE:PanelSimulation");
            tiPanelSimulation.Header = Instance?.Language?.Localize ("SE:PanelStepEditor");
            tiPanelStepEditor.Header = Instance?.Language?.Localize ("SE:PanelParameters");

            Dispatcher.UIThread.InvokeAsync (async () => {
                await InitScenario ();
            });
        }

        private async Task<bool> PromptUnsavedWork () {
            DialogMessage dlg = new (Instance) {
                Title = Instance?.Language?.Localize ("SE:PromptUnsavedWork"),
                Message = Instance?.Language?.Localize ("SE:PromptUnsavedWorkMessage"),
                Option = DialogMessage.Options.YesNo,
                Indicator = DialogMessage.Indicators.InfirmaryIntegratedScenarioEditor
            };
            DialogMessage.Responses? response = await dlg.AsyncShow (this);

            return (response != null && response == DialogMessage.Responses.Yes);
        }

        private async Task InitScenario () {
            _saveFilePath = null;

            Scenario s = new Scenario (new Timer(), true);
            s.Steps.First().Name = Instance?.Language?.Localize("SE:InitialStep");
            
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
                DialogMessage dlg = new(Instance) {
                    Title = Instance?.Language?.Localize ("SE:PromptNoStepsLoaded"),
                    Message = Instance?.Language?.Localize ("SE:PromptNoStepsLoadedMessage"),
                    Option = DialogMessage.Options.Ok,
                    Indicator = DialogMessage.Indicators.InfirmaryIntegratedScenarioEditor
                };
                
                await dlg.AsyncShow (this);
            }
        }

        private async Task SaveScenario (bool useCurrentFile = false) {
            if (Scenario.Steps.Count == 0) {
                DialogMessage dlg = new(Instance) {
                    Title = Instance?.Language?.Localize("SE:PromptNoStepsSaved"),
                    Message = Instance?.Language?.Localize("SE:PromptNoStepsSavedMessage"),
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
                SuggestedFileName = Instance?.Language?.Localize("SE:SuggestedFileName"),
                AllowMultiple = false,
                
                FileTypeFilter = [
                    new FilePickerFileType(Instance?.Language?.Localize("SE:SuggestedFileType"))
                    {
                        Patterns = ["*.ii"],
                        MimeTypes = ["text/plain"]
                    }
                ],
                SuggestedStartLocation = await wdwMain.StorageProvider.TryGetWellKnownFolderAsync(WellKnownFolder.Documents)
            };

            var files = await wdwMain.StorageProvider.OpenFilePickerAsync(fpoo);
            
            return files.Count > 0 && files.First()?.TryGetLocalPath() is not null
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
                SuggestedFileName = Instance?.Language?.Localize("SE:SuggestedFileName"),
                DefaultExtension = ".ii",
                FileTypeChoices = [
                    new FilePickerFileType(Instance?.Language?.Localize("SE:SuggestedFileType"))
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
            DialogMessage dlg = new (Instance) {
                Title = Instance?.Language?.Localize("SE:PromptLoadFail"),
                Message = Instance?.Language?.Localize("SE:PromptLoadFailMessage"),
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
        
        public void MenuFileNew_Click (object sender, RoutedEventArgs e)
            => _ = NewScenario ();

        public void MenuFileLoad_Click (object sender, RoutedEventArgs e)
            => _ = LoadScenario ();

        public void MenuFileSave_Click (object sender, RoutedEventArgs e)
            => _ = SaveScenario (true);

        public void MenuFileSaveAs_Click (object sender, RoutedEventArgs e)
            => _ = SaveScenario (false);

        public void MenuFileExit_Click (object sender, RoutedEventArgs e)
            => Close ();
        
        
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
        
        
        private async void OnClosing (object? sender, WindowClosingEventArgs e) {
            if (!_closeConfirmed) {
                e.Cancel = true;
                
                if (await PromptUnsavedWork () == false)
                    return;
                
                _closeConfirmed = true;
                Close ();
                return;
            }
            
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
        }
    }
}