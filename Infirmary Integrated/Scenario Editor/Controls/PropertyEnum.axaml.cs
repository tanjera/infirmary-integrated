using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Interactivity;

namespace IISE.Controls {

    public class EnumOption : INotifyPropertyChanged {
        public string Key { get; init; } = "";        // Localization key, e.g. "RHYTHM:Asystole"
        public string Fallback { get; init; } = "";   // Display text used when Key is missing or empty

        private string _display = "";
        public string Display {                       // Localized display text
            get => _display;
            set {
                _display = value;
                PropertyChanged?.Invoke (this, new PropertyChangedEventArgs (nameof (Display)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public override string ToString () => Display;
    }

    public partial class PropertyEnum : UserControl {
        public IISIM.App? Instance;

        private bool isInitiated = false;

        public Keys Key;
        public List<string>? Values;

        private ObservableCollection<EnumOption> _enumOptions = new ();

        public enum Keys {
            Cardiac_Axis,
            Cardiac_Rhythms,
            Respiratory_Rhythms,
            IPPMPacingMode,
            IPPMSensingMode,
            IPPMResponseMode,
            PACatheter_Rhythms,
            FetalHeart_Rhythms
        }

        public new event EventHandler<PropertyEnumEventArgs>? PropertyChanged;

        public class PropertyEnumEventArgs : EventArgs {
            public Keys Key;
            public string? Value;
        }

        public PropertyEnum () {
            InitializeComponent ();
        }

        protected override void OnLoaded (RoutedEventArgs e) {
            base.OnLoaded (e);

            // Need to wait until the parent is assigned in OnLoaded() to grab App.Language
            if (TopLevel.GetTopLevel (this) is ScenarioEditor se)
                Instance = se.Instance;

            _ = InitStrings ();         // Localize strings
        }

        private void InitializeComponent () {
            AvaloniaXamlLoader.Load (this);
        }

        public Task Init (Keys key, string [] values, List<string> readable) {
            if (PropertyChanged != null) {              // In case of re-initiation, need to wipe all subscriptions
                foreach (Delegate d in PropertyChanged.GetInvocationList ())
                    PropertyChanged -= (EventHandler<PropertyEnumEventArgs>)d;
            }

            ComboBox cmbEnumeration = this.GetControl<ComboBox> ("cmbEnumeration");

            Key = key;
            Values = new List<string> (values);

            _enumOptions.Clear ();

            switch (key) {
                default:    
                case Keys.Cardiac_Axis:
                case Keys.Cardiac_Rhythms:
                case Keys.FetalHeart_Rhythms:
                case Keys.PACatheter_Rhythms:
                case Keys.Respiratory_Rhythms:
                    // These Enums have readable lookup values based on a format like "RHYTHM:<Key>"
                    for (int i = 0; i < values.Length; i++)
                        _enumOptions.Add (new EnumOption () {
                            Key = OptionKey (values [i]),
                            Fallback = i < readable.Count ? readable [i] : values [i]
                        });
                    break;
                
                case Keys.IPPMPacingMode:
                    case Keys.IPPMSensingMode:
                    case Keys.IPPMResponseMode:
                        // These Enums just pass the display values in readable[]
                        for (int i = 0; i < values.Length; i++)
                            _enumOptions.Add (new EnumOption () {
                                Key = OptionKey (values [i]),
                                Display = i < readable.Count ? readable [i] : values [i],
                                Fallback = i < readable.Count ? readable [i] : values [i]
                            });
                        break;
            }
            
            cmbEnumeration.ItemsSource = _enumOptions;

            if (!isInitiated) {
                cmbEnumeration.SelectionChanged += SendPropertyChange;
            }

            isInitiated = true;
            
            if (this.IsLoaded)
                _ = InitStrings ();

            return Task.CompletedTask;
        }

        public async Task InitStrings () {
            Label lblKey = this.GetControl<Label> ("lblKey");

            switch (Key) {
                default: break;
                case Keys.Cardiac_Axis: lblKey.Content = $"{Localize ("PE:CardiacAxis")}: "; break;
                case Keys.Cardiac_Rhythms: lblKey.Content = $"{Localize ("PE:CardiacRhythm")}: "; break;
                
                case Keys.IPPMPacingMode: lblKey.Content = $"{Localize ("PE:PacerPacingMode")}: "; break;
                case Keys.IPPMSensingMode: lblKey.Content = $"{Localize ("PE:PacerSensingMode")}: "; break;
                case Keys.IPPMResponseMode: lblKey.Content = $"{Localize ("PE:PacerResponseMode")}: "; break;
                
                case Keys.Respiratory_Rhythms: lblKey.Content = $"{Localize ("PE:RespiratoryRhythm")}: "; break;
                case Keys.PACatheter_Rhythms: lblKey.Content = $"{Localize ("PE:PulmonaryArteryCatheterPlacement")}: "; break;
                case Keys.FetalHeart_Rhythms: lblKey.Content = $"{Localize ("PE:FetalHeartRhythms")}: "; break;
            }


            switch (Key) {
                default:
                    // Some Enums are Init()iated with a Localize()ed List<String> readable
                    break;

                case Keys.Cardiac_Axis:
                case Keys.Cardiac_Rhythms:
                case Keys.FetalHeart_Rhythms:
                case Keys.PACatheter_Rhythms:
                case Keys.Respiratory_Rhythms:
                    // These Enums have readable lookup values based on their Key
                    foreach (EnumOption opt in _enumOptions)
                        opt.Display = Localize (opt.Key) ?? "";
                    break;
            }
        }

        private string? Localize (string s)
            => Instance?.Language?.Localize (s);

        // Build the dictionary key for an enum member, e.g. "RHYTHM:Asystole"
        private string OptionKey (string memberName) {
            string prefix = Key switch {
                Keys.Cardiac_Rhythms => "RHYTHM:",
                Keys.Respiratory_Rhythms => "RHYTHM:",
                Keys.PACatheter_Rhythms => "RHYTHM:",
                Keys.Cardiac_Axis => "CARDIAC_AXIS:",
                Keys.FetalHeart_Rhythms => "FETAL_RHYTHMS:",
                _ => ""
            };

            return prefix + memberName;
        }

        public Task Set (int index) {
            ComboBox cmbEnumeration = this.GetControl<ComboBox> ("cmbEnumeration");

            cmbEnumeration.SelectionChanged -= SendPropertyChange;
            cmbEnumeration.SelectedIndex = index;
            cmbEnumeration.SelectionChanged += SendPropertyChange;

            return Task.CompletedTask;
        }

        private void SendPropertyChange (object? sender, EventArgs e) {
            ComboBox cmbEnumeration = this.GetControl<ComboBox> ("cmbEnumeration");

            if (cmbEnumeration.SelectedIndex < 0)
                return;

            PropertyEnumEventArgs ea = new PropertyEnumEventArgs ();
            ea.Key = Key;
            if (Values != null && Values.Count > 0)
                ea.Value = Values [cmbEnumeration.SelectedIndex];

            Debug.WriteLine ($"PropertyChanged: {ea.Key} '{ea.Value}'");
            PropertyChanged?.Invoke (this, ea);
        }
    }
}
