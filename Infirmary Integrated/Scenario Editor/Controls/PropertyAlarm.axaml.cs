using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Interactivity;
using II;
using II.Settings;

namespace IISE.Controls {

    public partial class PropertyAlarm : UserControl {
        public IISIM.App? Instance;
        
        private bool _isInitiated = false;

        public Device.Devices Device;
        public Alarm.Parameters Key;
        public List<string>? Values;

        private Label? _plblKey;
        private Label? _plblEnabled;
        private Label? _plblLow;
        private Label? _plblHigh;
        private Label? _plblPriority;
        
        private NumericUpDown? pnumHigh;
        private NumericUpDown? pnumLow;
        private CheckBox? pchkEnabled;
        private ComboBox? pcmbPriority;

        public new event EventHandler<PropertyAlarmEventArgs>? PropertyChanged;

        public class PropertyAlarmEventArgs : EventArgs {
            public Alarm.Parameters Key;
            public Alarm? Value;
            public Device.Devices Device;
        }

        public PropertyAlarm () {
            InitializeComponent ();
        }

        protected override void OnLoaded (RoutedEventArgs e) {
            base.OnLoaded (e);

            // Need to wait until the parent is assigned in OnLoaded() to grab App.Language
            if (TopLevel.GetTopLevel (this) is ScenarioEditor se)
                Instance = se.Instance;

            InitStrings ();         // Localize strings
        }
        
        private void InitializeComponent () {
            AvaloniaXamlLoader.Load (this);
        }

        private Task ReferenceView () {
            _plblKey = this.GetControl<Label> ("lblKey");
            _plblEnabled = this.GetControl<Label> ("lblEnabled");
            _plblLow = this.GetControl<Label> ("lblLow");
            _plblHigh = this.GetControl<Label> ("lblHigh");
            _plblPriority = this.GetControl<Label> ("lblPriority");
            
            pnumHigh = this.GetControl<NumericUpDown> ("numHigh");
            pnumLow = this.GetControl<NumericUpDown> ("numLow");
            pchkEnabled = this.GetControl<CheckBox> ("chkEnabled");
            pcmbPriority = this.GetControl<ComboBox> ("cmbPriority");
            
            return Task.CompletedTask;
        }

        public async Task Init (Device.Devices device, Alarm.Parameters key) {
            Device = device;
            Key = key;
            
            if (PropertyChanged != null) {              // In case of re-initiation, need to wipe all subscriptions
                foreach (Delegate d in PropertyChanged.GetInvocationList ())
                    PropertyChanged -= (EventHandler<PropertyAlarmEventArgs>)d;
            }

            await ReferenceView ();

            if (pnumHigh is not null && pnumLow is not null && pchkEnabled is not null && pcmbPriority is not null) {
                if (!_isInitiated) {
                    pcmbPriority.SelectionChanged += SendPropertyChange;
                    pcmbPriority.LostFocus += SendPropertyChange;

                    pnumHigh.ValueChanged += SendPropertyChange;
                    pnumHigh.LostFocus += SendPropertyChange;
                    pnumLow.ValueChanged += SendPropertyChange;
                    pnumLow.LostFocus += SendPropertyChange;

                    pchkEnabled.IsCheckedChanged += SendPropertyChange;
                    pchkEnabled.LostFocus += SendPropertyChange;
                }

                _isInitiated = true;
            }
            
            if (this.IsLoaded)
                _ = InitStrings ();
        }

        public async Task InitStrings () {
            await ReferenceView ();

            _plblEnabled?.Content = $"{Localize ("SE:Enabled")}:";
            _plblLow?.Content = $"{Localize ("SE:Low")}:";
            _plblHigh?.Content = $"{Localize ("SE:High")}:";
            _plblPriority?.Content = $"{Localize ("SE:Priority")}:";
            
            if (_plblKey is not null) {
                switch (Key) {
                    default: break;
                    case Alarm.Parameters.HR: _plblKey.Content = $"{Localize ("PE:HeartRate")}:"; break;
                    case Alarm.Parameters.RR: _plblKey.Content = $"{Localize ("PE:RespiratoryRate")}:"; break;
                    case Alarm.Parameters.SPO2: _plblKey.Content = $"{Localize ("PE:PulseOximetry")}:"; break;
                    case Alarm.Parameters.ETCO2: _plblKey.Content = $"{Localize ("PE:EndTidalCO2")}:"; break;
                    case Alarm.Parameters.CVP: _plblKey.Content = $"{Localize ("PE:CentralVenousPressure")}:"; break;
                    case Alarm.Parameters.ICP: _plblKey.Content = $"{Localize ("PE:IntracranialPressure")}:"; break;
                    case Alarm.Parameters.IAP: _plblKey.Content = $"{Localize ("PE:IntraabdominalPressure")}:"; break;
                    case Alarm.Parameters.NSBP: _plblKey.Content = $"{Localize ("PE:NonInvasiveBloodPressure")} {Localize ("PE:SystolicPressure")}:"; break;
                    case Alarm.Parameters.NDBP: _plblKey.Content = $"{Localize ("PE:NonInvasiveBloodPressure")} {Localize ("PE:DiastolicPressure")}:"; break;
                    case Alarm.Parameters.NMAP: _plblKey.Content = $"{Localize ("PE:NonInvasiveBloodPressure")} {Localize ("PE:MeanPressure")}:"; break;
                    case Alarm.Parameters.ASBP: _plblKey.Content = $"{Localize ("PE:ArterialBloodPressure")} {Localize ("PE:SystolicPressure")}:"; break;
                    case Alarm.Parameters.ADBP: _plblKey.Content = $"{Localize ("PE:ArterialBloodPressure")} {Localize ("PE:DiastolicPressure")}:"; break;
                    case Alarm.Parameters.AMAP: _plblKey.Content = $"{Localize ("PE:ArterialBloodPressure")} {Localize ("PE:MeanPressure")}:"; break;
                    case Alarm.Parameters.PSP: _plblKey.Content = $"{Localize ("PE:PulmonaryArteryPressure")} {Localize ("PE:SystolicPressure")}:"; break;
                    case Alarm.Parameters.PDP: _plblKey.Content = $"{Localize ("PE:PulmonaryArteryPressure")} {Localize ("PE:DiastolicPressure")}:"; break;
                    case Alarm.Parameters.PMP: _plblKey.Content = $"{Localize ("PE:PulmonaryArteryPressure")} {Localize ("PE:MeanPressure")}:"; break;
                }
            }
            if (pnumHigh is not null && pnumLow is not null && pchkEnabled is not null && pcmbPriority is not null) {
                Values = new ();
                foreach (Alarm.Priorities p in Enum.GetValues<Alarm.Priorities>()) {
                    string s = p switch {
                        Alarm.Priorities.Low => $"{Localize ("SE:Low")}",
                        Alarm.Priorities.Medium => $"{Localize ("SE:Medium")}",
                        Alarm.Priorities.High => $"{Localize ("SE:High")}",
                        _ => ""
                    };
                    
                    pcmbPriority.Items.Add (new ComboBoxItem () { Content = s });
                    Values.Add (s);
                }
            }

            return;
            
            string? Localize (string s) 
                => Instance?.Language?.Localize (s);
        }

        public async Task Set (Alarm? alarm) {
            if (alarm is null)
                return;

            await ReferenceView ();

            if (pnumHigh is not null && pnumLow is not null && pchkEnabled is not null && pcmbPriority is not null) {
                pchkEnabled.IsCheckedChanged -= SendPropertyChange;
                pnumHigh.ValueChanged -= SendPropertyChange;
                pnumLow.ValueChanged -= SendPropertyChange;
                pcmbPriority.SelectionChanged -= SendPropertyChange;

                pchkEnabled.IsChecked = alarm.Enabled ?? false;
                pnumHigh.Value = alarm.High ?? 0;
                pnumLow.Value = alarm.Low ?? 0;
                pcmbPriority.SelectedIndex = alarm.Priority.GetHashCode ();

                pchkEnabled.IsCheckedChanged += SendPropertyChange;
                pnumHigh.ValueChanged += SendPropertyChange;
                pnumLow.ValueChanged += SendPropertyChange;
                pcmbPriority.SelectionChanged += SendPropertyChange;
            }
        }

        private void SendPropertyChange (object? sender, EventArgs e) {
            pnumHigh = this.GetControl<NumericUpDown> ("numHigh");
            pnumLow = this.GetControl<NumericUpDown> ("numLow");
            pchkEnabled = this.GetControl<CheckBox> ("chkEnabled");
            pcmbPriority = this.GetControl<ComboBox> ("cmbPriority");

            PropertyAlarmEventArgs ea = new () {
                Device = Device,
                Key = Key
            };

            if (Values != null && Values.Count > 0)
                ea.Value = new Alarm (Key, pchkEnabled.IsChecked, (int)pnumHigh.Value, (int)pnumLow.Value, (Alarm.Priorities)pcmbPriority.SelectedIndex);

            Debug.WriteLine ($"PropertyChanged: Alarm {ea.Device}:{ea.Key} '{ea.Value?.Parameter} {ea.Value?.Enabled} {ea.Value?.Low} {ea.Value?.High}'");
            PropertyChanged?.Invoke (this, ea);
        }
    }
}