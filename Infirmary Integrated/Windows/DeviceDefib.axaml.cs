/* Infirmary Integrated Simulator
 * By Ibi Keller (Tanjera), (c) 2023
 */

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Threading.Tasks;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

using II;
using II.Drawing;
using II.Rhythm;
using II.Settings;
using II.Waveform;

using LibVLCSharp.Shared;

namespace IISIM {

    public partial class DeviceDefib : DeviceWindow {

        // Device settings
        public Modes Mode = Modes.Defib;

        public ChargeStates Charge;
        public AnalyzeStates Analyze;

        public int DefibEnergy = 200,
                    PacerEnergy = 0,
                    PacerRate = 80;

        private int _rowsTracings = 0;
        private int _colsNumerics = 0;

        private int _autoScaleIter = Strip.DefaultAutoScaleIterations;

        private Color.Schemes _colorScheme = Color.Schemes.Dark;

        private List<Controls.DefibTracing> _listTracings = new ();
        private List<Controls.DefibNumeric> _listNumerics = new ();

        /* Variables for audio tones (QRS or SPO2 beeps) and defibrillator charger */
        public MediaPlayer? TonePlayer, ChargePlayer;
        private MemoryStream? _toneMedia, _chargeMedia;

        private List<Device.Numeric>? Numerics {
            set { 
                if (Instance?.Scenario?.DeviceDefib is not null)
                    Instance.Scenario.DeviceDefib.Numerics = value ?? new List<Device.Numeric> (); 
            }
            get { return Instance?.Scenario?.DeviceDefib.Numerics; }
        }

        private List<Device.Numeric>? TransducersZeroed {
            set { 
                if (Instance?.Scenario?.DeviceDefib is not null)
                    Instance.Scenario.DeviceDefib.TransducersZeroed = value ?? new List<Device.Numeric> (); 
            }
            get { return Instance?.Scenario?.DeviceDefib.TransducersZeroed; }
        }
        
        private List<II.Settings.Device.Tracing>? Tracings {
            set { 
                if (Instance?.Scenario?.DeviceDefib is not null)
                    Instance.Scenario.DeviceDefib.Tracings = value ?? new List<Device.Tracing> (); 
            }
            get { return Instance?.Scenario?.DeviceDefib.Tracings; }
        }

        public enum AnalyzeStates {
            Inactive,
            Analyzing,
            Analyzed
        }

        public enum ChargeStates {
            Discharged,
            Charging,
            Charged
        }

        public enum Modes {
            Defib,
            Sync,
            Pacer
        };

        public DeviceDefib () {
            InitializeComponent ();
        }

        public DeviceDefib (App? app) : base (app) {
            InitializeComponent ();

            DataContext = this;

            // Initiate Device variables per Instance.Settings
            DefibEnergy = Instance?.Settings?.DefibEnergyMaximum ?? 200;

            InitInterface ();
            OnLayoutChange ();
        }

        private void InitializeComponent () {
            AvaloniaXamlLoader.Load (this);
        }

        public override void InitAudio () {
            if (Instance?.AudioLib is null) {
                Debug.WriteLine ($"Null return at {this.Name}.{nameof (InitAudio)}");
                return;
            }

            base.InitAudio ();

            TonePlayer = new MediaPlayer (Instance.AudioLib);
            ChargePlayer = new MediaPlayer (Instance.AudioLib);
        }

        public override void DisposeAudio () {
            base.DisposeAudio ();

            if (TonePlayer is not null) {
                TonePlayer.Stop ();
                TonePlayer.Dispose ();
                TonePlayer = null;
            }

            if (_toneMedia is not null) {
                _toneMedia.Close ();
                _toneMedia.Dispose ();
                _toneMedia = null;
            }

            if (ChargePlayer is not null) {
                ChargePlayer.Stop ();
                ChargePlayer.Dispose ();
                ChargePlayer = null;
            }

            if (_chargeMedia is not null) {
                _chargeMedia.Close ();
                _chargeMedia.Dispose ();
                _chargeMedia = null;
            }
        }

        private void InitInterface () {
            if (Instance?.Language is null) {
                Debug.WriteLine ($"Null return at {this.Name}.{nameof (InitInterface)}");
                return;
            }

            // Populate UI strings per language selection

            this.GetControl<Avalonia.Controls.Window> ("wdwDeviceDefib").Title = Instance.Language.Localize ("DEFIB:WindowTitle");
            this.GetControl<MenuItem> ("menuDevice").Header = Instance.Language.Localize ("MENU:MenuDeviceOptions");
            this.GetControl<MenuItem> ("menuPauseSimulation").Header = Instance.Language.Localize ("MENU:PauseSimulation");
            this.GetControl<MenuItem> ("menuAddNumeric").Header = Instance.Language.Localize ("MENU:MenuAddNumeric");
            this.GetControl<MenuItem> ("menuAddTracing").Header = Instance.Language.Localize ("MENU:MenuAddTracing");
            this.GetControl<MenuItem> ("menuDefibEnergy").Header = Instance.Language.Localize ("DEFIB:DefibrillationEnergy");
            this.GetControl<MenuItem> ("menuDefibMaximum").Header = Instance.Language.Localize ("DEFIB:Maximum");
            this.GetControl<MenuItem> ("menuDefibMaximum_200").Header = $"200 {Instance.Language.Localize ("DEFIB:Joules")}";
            this.GetControl<MenuItem> ("menuDefibMaximum_360").Header = $"360 {Instance.Language.Localize ("DEFIB:Joules")}";
            this.GetControl<MenuItem> ("menuDefibIncrement").Header = Instance.Language.Localize ("DEFIB:Increment");
            this.GetControl<MenuItem> ("menuDefibIncrement_10").Header = $"10 {Instance.Language.Localize ("DEFIB:Joules")}";
            this.GetControl<MenuItem> ("menuDefibIncrement_20").Header = $"20 {Instance.Language.Localize ("DEFIB:Joules")}";
            this.GetControl<MenuItem> ("menuPacemakerDetection").Header = Instance.Language.Localize ("MENU:PacemakerDetection");
            this.GetControl<MenuItem> ("menuPacemakerDetectionOn").Header = Instance.Language.Localize ("BOOLEAN:On");
            this.GetControl<MenuItem> ("menuPacemakerDetectionOff").Header = Instance.Language.Localize ("BOOLEAN:Off");
            this.GetControl<MenuItem> ("menuToggleFullscreen").Header = Instance.Language.Localize ("MENU:MenuToggleFullscreen");
            this.GetControl<MenuItem> ("menuCloseDevice").Header = Instance.Language.Localize ("MENU:MenuCloseDevice");

            this.GetControl<MenuItem> ("menuAudio").Header = Instance.Language.Localize ("MENU:MenuAudio");
            this.GetControl<MenuItem> ("menuAudioOff").Header = Instance.Language.Localize ("MENU:MenuAudioOff");
            this.GetControl<MenuItem> ("menuAudioDefib").Header = Instance.Language.Localize ("MENU:MenuAudioDefib");
            this.GetControl<MenuItem> ("menuAudioECG").Header = Instance.Language.Localize ("MENU:MenuAudioECG");
            this.GetControl<MenuItem> ("menuAudioSPO2").Header = Instance.Language.Localize ("MENU:MenuAudioSPO2");
            this.GetControl<MenuItem> ("menuAudioDisable").Header = Instance.Language.Localize ("MENU:MenuAudioDisable");
            this.GetControl<MenuItem> ("menuAudioEnable").Header = Instance.Language.Localize ("MENU:MenuAudioEnable");

            this.GetControl<MenuItem> ("menuColor").Header = Instance.Language.Localize ("MENU:MenuColorScheme");
            this.GetControl<MenuItem> ("menuColorLight").Header = Instance.Language.Localize ("MENU:MenuColorSchemeLight");
            this.GetControl<MenuItem> ("menuColorDark").Header = Instance.Language.Localize ("MENU:MenuColorSchemeDark");
            this.GetControl<MenuItem> ("menuDeviceStyle").Header = LocalizeOrDefault ("DEFIB:DeviceStyle", "Device Style");
            this.GetControl<MenuItem> ("menuDeviceStyleClassic").Header = LocalizeOrDefault ("DEFIB:DeviceStyleClassic", "Classic");
            this.GetControl<MenuItem> ("menuDeviceStyleLifepak").Header = LocalizeOrDefault ("DEFIB:DeviceStyleLifepak", "Lifepak");

            this.GetControl<TextBlock> ("btntxtDefib").Text = Instance.Language.Localize ("DEFIB:Defibrillator");
            this.GetControl<TextBlock> ("txtDefibEnergy").Text = Instance.Language.Localize ("DEFIB:Energy");
            this.GetControl<TextBlock> ("btntxtDefibEnergyDecrease").Text = Instance.Language.Localize ("DEFIB:Decrease");
            this.GetControl<TextBlock> ("btntxtDefibEnergyIncrease").Text = Instance.Language.Localize ("DEFIB:Increase");
            this.GetControl<TextBlock> ("btntxtCharge").Text = Instance.Language.Localize ("DEFIB:Charge");
            this.GetControl<TextBlock> ("btntxtShock").Text = Instance.Language.Localize ("DEFIB:Shock");
            this.GetControl<TextBlock> ("btntxtAnalyze").Text = Instance.Language.Localize ("DEFIB:Analyze");
            this.GetControl<TextBlock> ("btntxtSync").Text = Instance.Language.Localize ("DEFIB:Sync");

            this.GetControl<TextBlock> ("btntxtPacer").Text = Instance.Language.Localize ("DEFIB:Pacer");
            this.GetControl<TextBlock> ("txtPaceRate").Text = Instance.Language.Localize ("DEFIB:Rate");
            this.GetControl<TextBlock> ("btntxtPaceRateDecrease").Text = Instance.Language.Localize ("DEFIB:Decrease");
            this.GetControl<TextBlock> ("btntxtPaceRateIncrease").Text = Instance.Language.Localize ("DEFIB:Increase");
            this.GetControl<TextBlock> ("txtPaceEnergy").Text = Instance.Language.Localize ("DEFIB:Energy");
            this.GetControl<TextBlock> ("btntxtPaceEnergyDecrease").Text = Instance.Language.Localize ("DEFIB:Decrease");
            this.GetControl<TextBlock> ("btntxtPaceEnergyIncrease").Text = Instance.Language.Localize ("DEFIB:Increase");
            this.GetControl<TextBlock> ("btntxtPacePause").Text = Instance.Language.Localize ("DEFIB:Pause");
        }

        private string LocalizeOrDefault (string key, string fallback) {
            string? localized = Instance?.Language?.Localize (key);
            return string.IsNullOrEmpty (localized) ? fallback : localized;
        }

        private void SetDeviceStyle (bool lifepak) {
            Canvas canvas = this.GetControl<Canvas> ("lifepakCanvas");
            Viewbox lifepakView = this.GetControl<Viewbox> ("lifepakView");
            Grid classicLayout = this.GetControl<Grid> ("classicLayout");
            Grid displayGrid = this.GetControl<Grid> ("displayGrid");
            Grid controlsGrid = this.GetControl<Grid> ("controlsGrid");

            canvas.Children.Remove (displayGrid);
            canvas.Children.Remove (controlsGrid);
            classicLayout.Children.Remove (displayGrid);
            classicLayout.Children.Remove (controlsGrid);

            SetStyleClass (displayGrid, "device-display", lifepak ? "lifepak" : "classic");
            SetStyleClass (controlsGrid, "device-controls", lifepak ? "lifepak" : "classic");

            if (lifepak) {
                classicLayout.IsVisible = false;
                lifepakView.IsVisible = true;

                displayGrid.Width = 582;
                displayGrid.Height = 444;
                Canvas.SetLeft (displayGrid, 54);
                Canvas.SetTop (displayGrid, 54);
                controlsGrid.Width = 262;
                controlsGrid.Height = 500;
                Canvas.SetLeft (controlsGrid, 687);
                Canvas.SetTop (controlsGrid, 55);

                canvas.Children.Add (displayGrid);
                canvas.Children.Add (controlsGrid);
            } else {
                lifepakView.IsVisible = false;
                classicLayout.IsVisible = true;

                displayGrid.Width = double.NaN;
                displayGrid.Height = double.NaN;
                controlsGrid.Width = double.NaN;
                controlsGrid.Height = double.NaN;
                Grid.SetRow (displayGrid, 0);
                Grid.SetColumn (displayGrid, 0);
                Grid.SetRow (controlsGrid, 0);
                Grid.SetColumn (controlsGrid, 1);

                classicLayout.Children.Add (displayGrid);
                classicLayout.Children.Add (controlsGrid);
            }

            this.GetControl<MenuItem> ("menuDeviceStyleClassic").IsChecked = !lifepak;
            this.GetControl<MenuItem> ("menuDeviceStyleLifepak").IsChecked = lifepak;
        }

        private static void SetStyleClass (Avalonia.Controls.Control control, string category, string style) {
            control.Classes.Remove ("lifepak");
            control.Classes.Remove ("classic");
            control.Classes.Remove (category);
            control.Classes.Add (category);
            control.Classes.Add (style);
        }

        private void UpdateInterface () {
            Dispatcher.UIThread.InvokeAsync ((Action)(() => {
                _listNumerics
                    .Where<Controls.DefibNumeric> ((Func<Controls.DefibNumeric, bool>)(n => n.ControlType?.Value == Controls.DefibNumeric.ControlTypes.Values.Defib))
                    .ToList ()
                    .ForEach (n => n.UpdateVitals ());

                for (int i = 0; i < _listTracings.Count; i++)
                    _listTracings [i].SetColorScheme (_colorScheme);

                for (int i = 0; i < _listNumerics.Count; i++)
                    _listNumerics [i].SetColorScheme (_colorScheme);

                Avalonia.Controls.Window window = this.GetControl<Avalonia.Controls.Window> ("wdwDeviceDefib");
                window.Background = Color.GetBackground (Color.Devices.DeviceDefib, _colorScheme);
            }));
        }

        public async Task Load (string inc) {
            using StringReader sRead = new (inc);
            
            // For backwards-compatibility!
            int cNumerics = 0,
                rTracings = 0;
            List<string> tNumerics = new (),
                tTracings = new ();

            try {
                string? line;
                while ((line = await sRead.ReadLineAsync ()) != null) {
                    if (line.Contains (':')) {
                        string pName = line.Substring (0, line.IndexOf (':')),
                                pValue = line.Substring (line.IndexOf (':') + 1);
                        switch (pName) {
                            default: break;
                            case "rowsTracings": rTracings = int.Parse (pValue); break;
                            case "colsNumerics": cNumerics = int.Parse (pValue); break;

                            case "numericTypes": tNumerics.AddRange (pValue.Split (',').Where ((o) => o != "")); break;
                            case "tracingTypes": tTracings.AddRange (pValue.Split (',').Where ((o) => o != "")); break;
                            
                            case "Mode": Mode = (Modes)Enum.Parse (typeof (Modes), pValue); break;
                            case "Charge": Charge = (ChargeStates)Enum.Parse (typeof (ChargeStates), pValue); break;
                            case "Analyze": Analyze = (AnalyzeStates)Enum.Parse (typeof (AnalyzeStates), pValue); break;
                            case "DefibEnergy": DefibEnergy = int.Parse (pValue); break;
                            case "PacerEnergy": PacerEnergy = int.Parse (pValue); break;
                            case "PacerRate": PacerRate = int.Parse (pValue); break;
                            
                            
                            case "Numerics":
                                if (Instance?.Scenario is not null) {
                                    Numerics = new();
                                    foreach (string s in pValue.Split (',')) {
                                        if (Enum.TryParse (s, true, out Device.Numeric res)) {
                                            Numerics?.Add (res);
                                        }
                                    }
                                    SetNumerics (Instance.Scenario.DeviceDefib);
                                }
                                break;
                            
                            case "Numerics_Zeroed":
                                TransducersZeroed = new();
                                foreach (string s in pValue.Split (',')) {
                                    if (Enum.TryParse (s, true, out Device.Numeric res)) {
                                        TransducersZeroed.Add (res);
                                    }
                                }
                                break;
                            
                            case "Tracings":
                                if (Instance?.Scenario is not null) {
                                    Tracings = new();
                                    foreach (string s in pValue.Split (',')) {
                                        if (Enum.TryParse (s, true,
                                                out II.Settings.Device.Tracing res)) {
                                            Tracings.Add (res);
                                        }
                                    }
                                    SetTracings (Instance.Scenario.DeviceDefib);
                                }
                                break;
                        }
                    }
                }
                
                
                if (cNumerics > 0 && tNumerics.Count > 0 && Instance?.Scenario is not null) {
                    for (int i = 0; i < cNumerics && i < tNumerics.Count; i++) {
                        if (Enum.TryParse (tNumerics[i], true, out Device.Numeric res)) {
                            Numerics?.Add (res);
                        }
                    } 
                }
                
                if (rTracings > 0 && tTracings.Count > 0 && Instance?.Scenario is not null) {
                    for (int i = 0; i < rTracings && i < tTracings.Count; i++) {
                        if (Enum.TryParse (tTracings[i], true, out II.Settings.Device.Tracing res)) {
                            Tracings?.Add (res);
                        }
                    } 
                }
                
            } finally {
                sRead.Close ();
                OnLayoutChange ();
            }
        }

        public string Save () {
            UpdateSettings();
            
            StringBuilder sw = new ();

            if (Numerics?.Count > 0) {
                sw.AppendLine (String.Format ("{0}:{1}", 
                    "Numerics", 
                    string.Join (',', Numerics)));
            }
            
            if (TransducersZeroed?.Count > 0) {
                sw.AppendLine (String.Format ("{0}:{1}", 
                    "Numerics_Zeroed", 
                    string.Join (',', TransducersZeroed)));
            }
            
            if (Tracings?.Count > 0) {
                sw.AppendLine (String.Format ("{0}:{1}", 
                    "Tracings", 
                    string.Join (',', Tracings)));
            }
            
            sw.AppendLine (String.Format ("{0}:{1}", "Mode", Mode));
            sw.AppendLine (String.Format ("{0}:{1}", "Charge", Charge));
            sw.AppendLine (String.Format ("{0}:{1}", "Analyze", Analyze));
            sw.AppendLine (String.Format ("{0}:{1}", "DefibEnergy", DefibEnergy));
            sw.AppendLine (String.Format ("{0}:{1}", "PacerEnergy", PacerEnergy));
            sw.AppendLine (String.Format ("{0}:{1}", "PacerRate", PacerRate));

            return sw.ToString ();
        }

        public void ToggleFullscreen () {
            if (WindowState == WindowState.FullScreen)
                WindowState = WindowState.Normal;
            else
                WindowState = WindowState.FullScreen;
        }

        public Task SetDefibEnergyMaximum (int joules) {
            if (Instance?.Settings is null)
                return Task.CompletedTask;

            Instance.Settings.DefibEnergyMaximum = joules;
            Instance.Settings.Save ();

            DefibEnergy = II.Math.Clamp (DefibEnergy, 0, Instance?.Settings?.DefibEnergyMaximum ?? joules);
            UpdateInterface ();

            return Task.CompletedTask;
        }

        public Task SetDefibEnergyIncrement (int joules) {
            if (Instance?.Settings is null)
                return Task.CompletedTask;

            Instance.Settings.DefibEnergyIncrement = joules;
            Instance.Settings.Save ();

            return Task.CompletedTask;
        }

        public async Task SetChargeState (ChargeStates charge) {
            Charge = charge;
            await PlayAudioCharge ();
        }

        public async Task PlayAudioCharge () {
            if (ChargePlayer is null || Instance?.AudioLib is null) {
                Debug.WriteLine ($"Null return at {this.Name}.{nameof (PlayAudioCharge)}");
                return;
            }

            if (!(Instance?.Settings?.AudioEnabled ?? false) || ((Instance?.Settings?.DefibAudioSource ?? II.Settings.Instance.ToneSources.Mute) == II.Settings.Instance.ToneSources.Mute)) {
                ChargePlayer.Stop ();
                await ReleaseAudioCharge ();
            } else {
                switch (Charge) {
                    default:
                        ChargePlayer.Stop ();
                        break;

                    case ChargeStates.Charging:
                        ChargePlayer.Stop ();
                        await ReleaseAudioCharge ();
                        _chargeMedia = await Audio.ToneGenerator (3, 440, true);
                        ChargePlayer.Media = new Media (Instance.AudioLib, new StreamMediaInput (_chargeMedia));
                        ChargePlayer.Play ();
                        break;

                    case ChargeStates.Charged:
                        ChargePlayer.Stop ();
                        await ReleaseAudioCharge ();
                        _chargeMedia = await Audio.ToneGenerator (30, 660, true);
                        ChargePlayer.Media = new Media (Instance.AudioLib, new StreamMediaInput (_chargeMedia));
                        ChargePlayer.Play ();
                        break;
                }
            }
        }

        public void SetAudio_On () => _ = Instance?.WindowControl?.SetAudio (true);

        public void SetAudio_Off () => _ = Instance?.WindowControl?.SetAudio (false);

        public void SetAudioTone_Off () => _ = SetAudioTone (II.Settings.Instance.ToneSources.Mute);

        public void SetAudioTone_Defib () => _ = SetAudioTone (II.Settings.Instance.ToneSources.Defibrillator);

        public void SetAudioTone_ECG () => _ = SetAudioTone (II.Settings.Instance.ToneSources.ECG);

        public void SetAudioTone_SPO2 () => _ = SetAudioTone (II.Settings.Instance.ToneSources.SPO2);

        public async Task SetAudioTone (Instance.ToneSources source) {
            if (Instance?.Settings is null)
                return;

            Instance.Settings.DefibAudioSource = source;
            Instance.Settings.Save ();

            if (TonePlayer is not null && Instance?.AudioLib is not null) {
                switch (Instance.Settings.DefibAudioSource) {
                    default:
                    case II.Settings.Instance.ToneSources.SPO2:
                        await ReleaseAudioTone ();
                        break;

                    case II.Settings.Instance.ToneSources.ECG:
                        await ReleaseAudioTone ();
                        _toneMedia = await Audio.ToneGenerator (0.15, 330, true);
                        TonePlayer.Media = new Media (Instance.AudioLib, new StreamMediaInput (_toneMedia));
                        break;
                }
            }

            return;
        }

        public async Task PlayAudioTone (Instance.ToneSources trigger, Physiology? p) {
            if (TonePlayer is null || Instance?.AudioLib is null) {
                Debug.WriteLine ($"Null return at {this.Name}.{nameof (PlayAudioTone)}");
                return;
            }

            if (Instance.Settings.DefibAudioSource == trigger && (Instance?.Settings.AudioEnabled ?? false)) {
                switch (Instance.Settings.DefibAudioSource) {
                    default: break;

                    case II.Settings.Instance.ToneSources.ECG:           // Plays a fixed tone each QRS complex
                        TonePlayer.Stop ();
                        TonePlayer.Play ();
                        break;

                    case II.Settings.Instance.ToneSources.SPO2:          // Plays a variable tone depending on SpO2
                        TonePlayer.Stop ();
                        await ReleaseAudioTone ();
                        _toneMedia = await Audio.ToneGenerator (0.15, II.Math.Lerp (110, 330, (double)(p?.SPO2 ?? 100) / 100), true);
                        TonePlayer.Media = new Media (Instance.AudioLib, new StreamMediaInput (_toneMedia));
                        TonePlayer.Play ();
                        break;
                }
            }
        }

        private Task ReleaseAudioCharge () {
            ChargePlayer?.Stop ();
            if (ChargePlayer is not null)
                ChargePlayer.Media = null;

            _chargeMedia?.Close ();
            _chargeMedia?.Dispose ();

            return Task.CompletedTask;
        }

        private Task ReleaseAudioTone () {
            TonePlayer?.Stop ();
            if (TonePlayer is not null)
                TonePlayer.Media = null;

            _toneMedia?.Close ();
            _toneMedia?.Dispose ();

            return Task.CompletedTask;
        }

        private void SetColorScheme_Light () => SetColorScheme (Color.Schemes.Light);

        private void SetColorScheme_Dark () => SetColorScheme (Color.Schemes.Dark);

        public void SetColorScheme (Color.Schemes scheme) {
            _colorScheme = scheme;
            UpdateInterface ();
        }

        public void SetTracing_1 () => SetTracing (1);

        public void SetTracing_2 () => SetTracing (2);

        public void SetTracing_3 () => SetTracing (3);

        public void SetTracing_4 () => SetTracing (4);
        
        public void SetTracings (Device settings) {
            _rowsTracings = 0;           // Reset for re-instantiation
            _listTracings.Clear ();
        }
        
        public void SetTracing (int amount) {
            _rowsTracings = amount;
            OnLayoutChange ();
        }

        public void AddTracing () {
            _rowsTracings += 1;
            OnLayoutChange ();
        }

        public void RemoveTracing (Controls.DefibTracing requestSender) {
            if (_rowsTracings == 1) // Don't remove the last Control!
                return;
            
            _rowsTracings -= 1;

            Dispatcher.UIThread.InvokeAsync (() => {
                _listTracings.Remove (requestSender);
                OnLayoutChange ();
            });
        }
        
        public void MoveTracing (Controls.DefibTracing req, int delta) {
            int i = _listTracings.FindIndex (o => o == req);

            if (i + delta >= 0 && i + delta < _listTracings.Count) {    // Ensure the proposed move is sane
                if (i + delta < _rowsTracings) {                        // Ensure the proposed move is valid in the existing visuals
                    _listTracings.RemoveAt (i);
                    _listTracings.Insert (i + delta, req);
                    OnLayoutChange ();
                }
            }
        }

        public void MoveTracing_Up (Controls.DefibTracing req)
            => MoveTracing (req, -1);

        public void MoveTracing_Down (Controls.DefibTracing req) 
            => MoveTracing (req, 1);


        public void SetNumeric_1 () => SetNumeric (1);

        public void SetNumeric_2 () => SetNumeric (2);

        public void SetNumeric_3 () => SetNumeric (3);

        public void SetNumeric_4 () => SetNumeric (4);

        public void SetNumeric_5 () => SetNumeric (5);

        public void SetNumeric_6 () => SetNumeric (6);
        
        public void SetNumerics (Device settings) {
            _colsNumerics = 0;           // Reset for re-instantiation
            _listNumerics.Clear ();
        }
        
        public void SetNumeric (int amount) {
            _colsNumerics = amount;
            OnLayoutChange ();
        }

        public void AddNumeric () {
            _colsNumerics += 1;
            OnLayoutChange ();
        }

        public void RemoveNumeric (Controls.DefibNumeric requestSender) {
            if (_colsNumerics == 1) // Don't remove the last Control!
                return;
            
            _colsNumerics -= 1;

            Dispatcher.UIThread.InvokeAsync (() => {
                _listNumerics.Remove (requestSender);
                OnLayoutChange ();
            });
        }
        
        public void MoveNumeric (Controls.DefibNumeric req, int delta) {
            int i = _listNumerics.FindIndex (o => o == req);

            if (i + delta >= 0 && i + delta < _listNumerics.Count) {    // Ensure the proposed move is sane
                if (i + delta < _colsNumerics) {
                    // Ensure the proposed move is valid in the existing visuals
                    _listNumerics.RemoveAt (i);
                    _listNumerics.Insert (i + delta, req);
                    OnLayoutChange ();
                }
            }
        }

        public void MoveNumeric_Left (Controls.DefibNumeric req)
            => MoveNumeric (req, -1);

        public void MoveNumeric_Right (Controls.DefibNumeric req) 
            => MoveNumeric (req, 1);

        
        private void UpdateTranscutaneousPacemaker () {
            _ = Instance?.Physiology?.TranscutaneousPacemaker (Mode == Modes.Pacer, PacerRate, PacerEnergy);
        }

        private void IterateAutoScale () {
            /* Iterations and trigger for auto-scaling pressure waveform strips */
            _autoScaleIter -= 1;

            if (_autoScaleIter <= 0) {
                for (int i = 0; i < _listTracings.Count; i++) {
                    _listTracings [i].Strip?.SetAutoScale (Instance?.Physiology);
                    Dispatcher.UIThread.InvokeAsync (_listTracings [i].UpdateScale);
                }

                _autoScaleIter = Strip.DefaultAutoScaleIterations;
            }
        }

        private void ButtonDefib_Click (object s, RoutedEventArgs e) {
            Mode = Modes.Defib;
            UpdateTranscutaneousPacemaker ();
            UpdateInterface ();
        }

        private void ButtonDefibEnergyDecrease_Click (object s, RoutedEventArgs e) {
            if (Mode != Modes.Defib && Mode != Modes.Sync)
                return;

            // Discard any charged energy if energy selection buttons are pressed!
            _ = SetChargeState (ChargeStates.Discharged);

            DefibEnergy = II.Math.Clamp (
                DefibEnergy - (Instance?.Settings?.DefibEnergyIncrement ?? 20),
                0,
                Instance?.Settings?.DefibEnergyMaximum ?? 200);

            UpdateInterface ();
        }

        private void ButtonDefibEnergyIncrease_Click (object s, RoutedEventArgs e) {
            if (Mode != Modes.Defib && Mode != Modes.Sync)
                return;

            // Discard any charged energy if energy selection buttons are pressed!
            _ = SetChargeState (ChargeStates.Discharged);

            DefibEnergy = II.Math.Clamp (
                DefibEnergy + (Instance?.Settings?.DefibEnergyIncrement ?? 20),
                0,
                Instance?.Settings?.DefibEnergyMaximum ?? 200);

            UpdateInterface ();
        }

        private void ButtonCharge_Click (object s, RoutedEventArgs e) {
            // Only charge if in Defib or Sync mode...
            if (Mode != Modes.Defib && Mode != Modes.Sync)
                return;

            Analyze = AnalyzeStates.Inactive;

            if (TimerAncillary_Delay.IsLocked) {
                _ = SetChargeState (ChargeStates.Charged);
            } else {
                _ = SetChargeState (ChargeStates.Charging);

                TimerAncillary_Delay.Lock ();
                TimerAncillary_Delay.Tick += OnTick_ChargingComplete;
                TimerAncillary_Delay.Set (3000);
                TimerAncillary_Delay.Start ();
            }

            UpdateInterface ();
        }

        private void ButtonShock_Click (object s, RoutedEventArgs e) {
            if (Charge != ChargeStates.Charged)
                return;

            _ = SetChargeState (ChargeStates.Discharged);

            switch (Mode) {
                default: break;
                case Modes.Defib: _ = Instance?.Physiology?.Defibrillate (); break;
                case Modes.Sync: _ = Instance?.Physiology?.Cardiovert (); break;
            }

            UpdateInterface ();
        }

        private void ButtonAnalyze_Click (object s, RoutedEventArgs e) {
            if (Mode != Modes.Defib)
                return;

            Analyze = AnalyzeStates.Analyzing;

            if (TimerAncillary_Delay.IsLocked) {
                Analyze = AnalyzeStates.Analyzed;
            } else {
                Analyze = AnalyzeStates.Analyzing;

                TimerAncillary_Delay.Lock ();
                TimerAncillary_Delay.Tick += OnTick_AnalyzingComplete;
                TimerAncillary_Delay.Set (3000);
                TimerAncillary_Delay.Start ();
            }

            UpdateInterface ();
        }

        private void ButtonSync_Click (object s, RoutedEventArgs e) {
            Analyze = AnalyzeStates.Inactive;
            Mode = (Mode != Modes.Sync ? Modes.Sync : Modes.Defib);
            UpdateTranscutaneousPacemaker ();
            UpdateInterface ();
        }

        private void ButtonPacer_Click (object s, RoutedEventArgs e) {
            Analyze = AnalyzeStates.Inactive;
            Mode = (Mode != Modes.Pacer ? Modes.Pacer : Modes.Defib);
            UpdateTranscutaneousPacemaker ();
            UpdateInterface ();
        }

        private void ButtonPaceRateDecrease_Click (object s, RoutedEventArgs e) {
            if (Mode != Modes.Pacer)
                return;

            PacerRate = II.Math.Clamp (PacerRate - 5, 0, 200);
            UpdateTranscutaneousPacemaker ();
            UpdateInterface ();
        }

        private void ButtonPaceRateIncrease_Click (object s, RoutedEventArgs e) {
            if (Mode != Modes.Pacer)
                return;

            PacerRate = II.Math.Clamp (PacerRate + 5, 0, 200);
            UpdateTranscutaneousPacemaker ();
            UpdateInterface ();
        }

        private void ButtonPaceEnergyDecrease_Click (object s, RoutedEventArgs e) {
            if (Mode != Modes.Pacer)
                return;

            PacerEnergy = II.Math.Clamp (PacerEnergy - 5, 0, 200);
            UpdateTranscutaneousPacemaker ();
            UpdateInterface ();
        }

        private void ButtonPaceEnergyIncrease_Click (object s, RoutedEventArgs e) {
            if (Mode != Modes.Pacer)
                return;

            PacerEnergy = II.Math.Clamp (PacerEnergy + 5, 0, 200);
            UpdateTranscutaneousPacemaker ();
            UpdateInterface ();
        }

        private void ButtonPacePause_Click (object s, RoutedEventArgs e)
            => _ = Instance?.Physiology?.TranscutaneousPacemakerPause ();

        
        private void UpdateSettings () {
            // Carry current visually present and set Numerics & Tracings into Device.Settings
            if (Numerics is not null) {
                for (int i = 0; i < _colsNumerics && i < _listNumerics.Count; i++) {
                    if (Enum.TryParse (_listNumerics [i]?.ControlType?.Value.ToString (),
                            true, out Device.Numeric res)) {
                        if (Numerics.Count <= i) {
                            Numerics.Add (res);
                        } else {
                            Numerics [i] = res;
                        }
                    }
                }
            }
            
            if (Tracings is not null) {
                for (int i = 0; i < _rowsTracings && i < _listTracings.Count; i++) {
                    if (Enum.TryParse (_listTracings [i].Lead?.Value.ToString (),
                            true, out Device.Tracing res)) {
                        if (Tracings.Count <= i) {
                            Tracings.Add (res);
                        } else {
                            Tracings [i] = res;
                        }
                    }
                }
            }
        }
        
        private void MenuToggleFullscreen_Click (object s, RoutedEventArgs e)
            => ToggleFullscreen ();

        private void MenuDeviceStyle_Classic_Click (object s, RoutedEventArgs e)
            => SetDeviceStyle (false);

        private void MenuDeviceStyle_Lifepak_Click (object s, RoutedEventArgs e)
            => SetDeviceStyle (true);

        private void MenuClose_Click (object s, RoutedEventArgs e)
            => this.Close ();

        private void MenuAddNumeric_Click (object s, RoutedEventArgs e)
            => AddNumeric ();

        private void MenuAddTracing_Click (object s, RoutedEventArgs e)
            => AddTracing ();

        private void MenuPauseSimulation_Click (object s, RoutedEventArgs e) 
            => PauseSimulation();

        private void MenuDefibEnergyMaximum_200 (object s, RoutedEventArgs e)
            => _ = SetDefibEnergyMaximum (200);

        private void MenuDefibEnergyMaximum_360 (object s, RoutedEventArgs e)
            => _ = SetDefibEnergyMaximum (360);

        private void MenuDefibEnergyIncrement_10 (object s, RoutedEventArgs e)
            => _ = SetDefibEnergyIncrement (10);

        private void MenuDefibEnergyIncrement_20 (object s, RoutedEventArgs e)
             => _ = SetDefibEnergyIncrement (20);
        
        private void MenuPacerDetectionOn (object? sender, RoutedEventArgs e) {
            foreach (var t in _listTracings) {
                t.Strip?.PacerDetection = true;
            }
        }
        
        private void MenuPacerDetectionOff (object? sender, RoutedEventArgs e) {
            foreach (var t in _listTracings) {
                t.Strip?.PacerDetection = false;
            }
        }
        
        private void MenuEnableAudio (object sender, RoutedEventArgs e)
            => SetAudio_On ();

        private void MenuDisableAudio (object sender, RoutedEventArgs e)
            => SetAudio_Off ();

        private void MenuAudioOff (object sender, RoutedEventArgs e)
            => _ = SetAudioTone (II.Settings.Instance.ToneSources.Mute);

        private void MenuAudioDefib (object sender, RoutedEventArgs e)
            => _ = SetAudioTone (II.Settings.Instance.ToneSources.Defibrillator);

        private void MenuAudioECG (object sender, RoutedEventArgs e)
            => _ = SetAudioTone (II.Settings.Instance.ToneSources.ECG);

        private void MenuAudioSPO2 (object sender, RoutedEventArgs e)
            => _ = SetAudioTone (II.Settings.Instance.ToneSources.SPO2);

        private void MenuColorScheme_Light (object sender, RoutedEventArgs e)
            => SetColorScheme (Color.Schemes.Light);

        private void MenuColorScheme_Dark (object sender, RoutedEventArgs e)
            => SetColorScheme (Color.Schemes.Dark);

        private void OnTick_AnalyzingComplete (object? sender, EventArgs e) {
            TimerAncillary_Delay.Stop ();
            TimerAncillary_Delay.Unlock ();
            TimerAncillary_Delay.Tick -= OnTick_AnalyzingComplete;

            Analyze = AnalyzeStates.Analyzed;

            UpdateInterface ();
        }

        private void OnTick_ChargingComplete (object? sender, EventArgs e) {
            TimerAncillary_Delay.Stop ();
            TimerAncillary_Delay.Unlock ();
            TimerAncillary_Delay.Tick -= OnTick_ChargingComplete;

            _ = SetChargeState (ChargeStates.Charged);

            UpdateInterface ();
        }

        protected override void OnLoaded (RoutedEventArgs e) {
            base.OnLoaded(e);
            
            if (Instance?.Settings.UI?.DeviceDefib is not null && WindowStatus == WindowStates.Active) {
                var pos = new PixelPoint (
                    Instance.Settings.UI.DeviceDefib.X < 0 ? 0 : Instance.Settings.UI.DeviceDefib.X ?? Position.X,
                    Instance.Settings.UI.DeviceDefib.Y < 0 ? 0 : Instance.Settings.UI.DeviceDefib.Y ?? Position.Y);
                
                if (Screens.All.Any(o => o.WorkingArea.Contains (pos))) { 
                    Position = pos;
                }

                // Set Width, Height, and/or WindowState
                if (Instance.Settings.UI.DeviceDefib.WindowState == WindowState.Normal) {
                    SizeToContent = SizeToContent.Manual;
                    Width = Instance.Settings.UI.DeviceDefib.Width ?? Width;
                    Height = Instance.Settings.UI.DeviceDefib.Height ?? Height;
                } else {
                    WindowState = Instance.Settings.UI.DeviceDefib.WindowState ?? WindowState;
                }
            }
        }

        protected override void OnClosing (object? sender, CancelEventArgs e) {
            base.OnClosing (sender, e);

            if (Instance?.Settings.UI is not null) {
                Instance.Settings.UI.DeviceDefib = new() {
                    X = Position.X,
                    Y = Position.Y,
                    Width = Width,
                    Height = Height,
                    WindowState = WindowState
                };
                
                Instance.Settings.Save();
            }

            if (Instance?.Physiology is not null)
                Instance.Physiology.PhysiologyEvent -= OnPhysiologyEvent;
        }

        protected override void OnTick_Tracing (object? sender, EventArgs e) {
            if (Instance?.Settings.State != II.Settings.Instance.States.Running)
                return;

            for (int i = 0; i < _listTracings.Count; i++) {
                _listTracings [i].Strip?.Scroll ();
                Dispatcher.UIThread.InvokeAsync (_listTracings [i].DrawTracing);
            }
        }

        protected override void OnTick_Vitals_Cardiac (object? sender, EventArgs e) {
            if (Instance?.Settings.State != II.Settings.Instance.States.Running)
                return;

            _listNumerics
                .Where (n
                    => n.ControlType?.Value != Controls.DefibNumeric.ControlTypes.Values.ETCO2
                    && n.ControlType?.Value != Controls.DefibNumeric.ControlTypes.Values.RR)
                .ToList ()
                .ForEach (n => Dispatcher.UIThread.InvokeAsync (n.UpdateVitals));
        }

        protected override void OnTick_Vitals_Respiratory (object? sender, EventArgs e) {
            if (Instance?.Settings.State != II.Settings.Instance.States.Running)
                return;

            _listNumerics
                .Where (n
                    => n.ControlType?.Value == Controls.DefibNumeric.ControlTypes.Values.ETCO2
                    || n.ControlType?.Value == Controls.DefibNumeric.ControlTypes.Values.RR)
                .ToList ()
                .ForEach (n => Dispatcher.UIThread.InvokeAsync (n.UpdateVitals));
        }

        private void OnLayoutChange () {
            List<string>? numericTypes = new List<string> ();
            List<string>? tracingTypes = new List<string> ();

            List<string> defaultNumerics =
                ["DEFIB", "ECG", "NIBP", "SPO2", "ETCO2", "ABP"];
            List<string> defaultTracings = ["ECG_II", "SPO2", "ETCO2", "ABP"];
            
            /* Process all Numerics; Load settings, instantiate Controls, and populate Grid */
            
            if (_colsNumerics == 0) {    // On instantiation only, use pre-defined or Load()ed settings!
                // If Device settings are present, then a Scenario is loaded
                if (Numerics is not null
                    && Numerics.Count > 0) {
                    foreach (var n in Numerics)
                        numericTypes.Add (n.ToString ());
                    
                    _colsNumerics = Numerics.Count;
                } else {
                    _colsNumerics = 3;
                    numericTypes.AddRange(defaultNumerics.Slice (0, _colsNumerics));
                }
            }
            
            // Cap available amount of numerics
            _colsNumerics = II.Math.Clamp (_colsNumerics, 1, defaultNumerics.Count);
            
            // Rebuild the Numeric visual controls; auto-rectifies as it iterates i vs. rowNumerics 
            for (int i = 0; i < _colsNumerics; i++) {
                if (_listNumerics.Count <= i) {      // Create new DefibNumerics only; we don't want to modify existing ones
                    // Because they may have been modified by the user through Add/Remove/Select Input
                    Controls.DefibNumeric n = new (
                        Instance, this,
                        (Controls.DefibNumeric.ControlTypes.Values)Enum.Parse (
                            typeof(Controls.DefibNumeric.ControlTypes.Values),
                            numericTypes.Count > i ? numericTypes [i] : defaultNumerics[i]), _colorScheme);
                    _listNumerics.Add (n);
                }
            }

            // Reset the UI container and repopulate with the UI elements
            Grid gridNumerics = this.GetControl<Grid> ("gridNumerics");
            
            gridNumerics.Children.Clear ();         // Avalonia Controls do *not* need Dispose()/Destroy() called
            gridNumerics.ColumnDefinitions.Clear ();
            
            for (int i = 0; i < _colsNumerics && i < _listNumerics.Count; i++) {
                gridNumerics.ColumnDefinitions.Add (new ColumnDefinition ());
                _listNumerics [i].SetValue (Grid.ColumnProperty, i);
                gridNumerics.Children.Add (_listNumerics [i]);
            }
            
            
            /* Process all Tracings; Load settings, instantiate Controls, and populate Grid */
            
            if (_rowsTracings == 0) {    // On instantiation only, use pre-defined or Load()ed settings!
                // If Device settings are present, then a Scenario is loaded
                if (Tracings is not null && Tracings.Count > 0) {
                    foreach (var n in Tracings)
                        tracingTypes.Add (n.ToString ());
                    
                    _rowsTracings = Tracings.Count;
                } else {
                    _rowsTracings = 3;
                    tracingTypes.AddRange(defaultTracings.Slice (0, _rowsTracings));
                }
            }

            // Cap available amount of tracings
            _rowsTracings = II.Math.Clamp (_rowsTracings, 1, defaultTracings.Count);
            
            // Rebuild the Tracing visual controls; auto-rectifies as it iterates i vs. rowTracings 
            for (int i = 0; i < _rowsTracings; i++) {
                if (_listTracings.Count <= i) {      // Create new DefibTracings only; we don't want to modify existing ones
                                                    // Because they may have been modified by the user through Add/Remove/Select Input
                    Strip s = new ((Lead.Values)Enum.Parse (typeof (Lead.Values), 
                        tracingTypes.Count > i ? tracingTypes [i] : defaultTracings[i]), 
                        6f, Instance?.TimerSimulation);
                    Controls.DefibTracing t = new (Instance, s, _colorScheme);
                    _listTracings.Add (t);
                }
            }

            // Reset the UI container and repopulate with the UI elements
            Grid gridTracings = this.GetControl<Grid> ("gridTracings");

            gridTracings.Children.Clear ();         // Avalonia Controls do *not* need Dispose()/Destroy() called
            gridTracings.RowDefinitions.Clear ();
            for (int i = 0; i < _rowsTracings && i < _listTracings.Count; i++) {
                gridTracings.RowDefinitions.Add (new RowDefinition ());
                _listTracings [i].SetValue (Grid.RowProperty, i);
                gridTracings.Children.Add (_listTracings [i]);
            }
            
            UpdateSettings();
        }

        public new void OnPhysiologyEvent (object? sender, Physiology.PhysiologyEventArgs e) {
            switch (e.EventType) {
                default: break;

                case Physiology.PhysiologyEventTypes.VitalsChange:
                    _listTracings.ForEach (c => {
                        c.Strip?.ClearFuture (Instance?.Physiology);
                        c.Strip?.Add_Baseline (Instance?.Physiology);
                    });

                    _listNumerics.ForEach ((n) => Dispatcher.UIThread.InvokeAsync (n.UpdateVitals));
                    break;

                case Physiology.PhysiologyEventTypes.Defibrillation:
                    _listTracings.ForEach (c => c.Strip?.Add_Beat__Cardiac_Defibrillation (Instance?.Physiology));
                    break;

                case Physiology.PhysiologyEventTypes.PacermakerSpike:
                    _listTracings.ForEach (c => c.Strip?.Add_Beat__Cardiac_Pacemaker (Instance?.Physiology));
                    break;

                case Physiology.PhysiologyEventTypes.CardiacBaseline:
                    _listTracings.ForEach (c => c.Strip?.Add_Beat__Cardiac_Baseline (Instance?.Physiology));
                    break;

                case Physiology.PhysiologyEventTypes.CardiacAtrialElectric:
                    _listTracings.ForEach (c => c.Strip?.Add_Beat__Cardiac_Atrial_Electrical (Instance?.Physiology));
                    break;

                case Physiology.PhysiologyEventTypes.CardiacVentricularElectric:
                    // QRS audio tone is only triggered by rhythms w/ a ventricular electrical (QRS complex) action
                    _ = PlayAudioTone (II.Settings.Instance.ToneSources.ECG, e.Physiology);

                    if (Mode == Modes.Sync) {
                        _listTracings.ForEach (c => c.Strip?.Add_Beat__Defib_Sync (Instance?.Physiology));    
                    }

                    _listTracings.ForEach (c => c.Strip?.Add_Beat__Cardiac_Ventricular_Electrical (Instance?.Physiology));
                    break;

                case Physiology.PhysiologyEventTypes.CardiacAtrialMechanical:
                    _listTracings.ForEach (c => c.Strip?.Add_Beat__Cardiac_Atrial_Mechanical (Instance?.Physiology));
                    break;

                case Physiology.PhysiologyEventTypes.CardiacVentricularMechanical:
                    // SPO2 audio tone is only triggered  by rhythms w/ a ventricular mechanical action (systole)
                    _ = PlayAudioTone (II.Settings.Instance.ToneSources.SPO2, e.Physiology);

                    _listTracings.ForEach (c => c.Strip?.Add_Beat__Cardiac_Ventricular_Mechanical (Instance?.Physiology));
                    IterateAutoScale ();
                    break;

                case Physiology.PhysiologyEventTypes.IABPBalloonInflation:
                    // Note: May draw either IABP or ABP waveforms (e.g. ABP with augmentation in non-pulsatile rhythm cases)
                    _listTracings.ForEach (c => c.Strip?.Add_Beat__IABP_Balloon (Instance?.Physiology));

                    if (Instance?.Physiology is not null && !Instance.Physiology.CardiacRhythm.HasVentricularPulse)
                        IterateAutoScale ();
                    break;

                case Physiology.PhysiologyEventTypes.RespiratoryBaseline:
                    _listTracings.ForEach (c => c.Strip?.Add_Breath__Respiratory_Baseline (Instance?.Physiology));
                    break;

                case Physiology.PhysiologyEventTypes.RespiratoryInspiration:
                    _listTracings.ForEach (c => c.Strip?.Add_Breath__Respiratory_Inspiration (Instance?.Physiology));
                    break;

                case Physiology.PhysiologyEventTypes.RespiratoryExpiration:
                    _listTracings.ForEach (c => c.Strip?.Add_Breath__Respiratory_Expiration (Instance?.Physiology));
                    break;
            }
        }
    }
}