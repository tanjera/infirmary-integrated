using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Interactivity;

namespace IISE.Controls {

    public partial class PropertyInt : UserControl {
        public IISIM.App? Instance;

        private bool isInitiated = false;

        public Keys Key;

        public enum Keys {
            HR, RR, ETCO2, SPO2,            // Heart rate, respiratory rate, end-tidal capnography, pulse oximetry
            CVP,                            // Central venous pressure,
            ICP, IAP,                       // Intracranial pressure, intra-abdominal pressure
            ImplantedPacemakerSetRate,
            PacerIPPMCapture,
            ImplantedPacemakerCaptureAtrial,
            ImplantedPacemakerCaptureVentricular,
            TranscutaneousPacemakerCaptureThreshold,
            
            FHR,                                    // Fetal heart rate
            ObstetricFHRVariability,                // Fetal heart rate variability
            ObstetricContractionFrequency,          // Uterine contraction parameters
            ObstetricContractionDuration,
            ObstetricContractionIntensity,
            ObstetricUterineRestingTone,

            ProgressTimer
        }

        public new event EventHandler<PropertyIntEventArgs>? PropertyChanged;

        public class PropertyIntEventArgs : EventArgs {
            public Keys Key;
            public int Value;
        }

        public PropertyInt () {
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

        public async Task InitStrings () {
            Label lblKey = this.GetControl<Label> ("lblKey");

            switch (Key) {
                default: break;
                case Keys.HR: lblKey.Content = $"{Localize ("PE:HeartRate")}:"; break;
                case Keys.RR: lblKey.Content = $"{Localize ("PE:RespiratoryRate")}:"; break;
                case Keys.ETCO2: lblKey.Content = $"{Localize ("PE:EndTidalCO2")}:"; break;
                case Keys.SPO2: lblKey.Content = $"{Localize ("PE:PulseOximetry")}:"; break;
                case Keys.CVP: lblKey.Content = $"{Localize ("PE:CentralVenousPressure")}:"; break;
                case Keys.ICP: lblKey.Content = $"{Localize ("PE:IntracranialPressure")}:"; break;
                case Keys.IAP: lblKey.Content = $"{Localize ("PE:IntraabdominalPressure")}:"; break;
                
                case Keys.ImplantedPacemakerSetRate: lblKey.Content = $"{Localize ("PE:PacerSetRate")}:"; break;
                case Keys.PacerIPPMCapture: lblKey.Content = $"{Localize ("PE:PacerCapture")}:"; break;
                case Keys.ImplantedPacemakerCaptureAtrial: lblKey.Content = $"{Localize ("PE:PacerCaptureAtrial")}:"; break;
                case Keys.ImplantedPacemakerCaptureVentricular: lblKey.Content = $"{Localize ("PE:PacerCaptureVentricular")}:"; break;
                case Keys.TranscutaneousPacemakerCaptureThreshold: lblKey.Content = $"{Localize ("PE:PacerCaptureThreshold")}:"; break;
                
                case Keys.FHR: lblKey.Content = $"{Localize ("PE:FetalHeartRate")}:"; break;
                case Keys.ObstetricFHRVariability: lblKey.Content = $"{Localize ("PE:FetalHeartRateVariability")}:"; break;
                case Keys.ObstetricContractionFrequency: lblKey.Content = $"{Localize ("PE:UterineContractionFrequency")} {Localize ("SE:InSeconds")}:"; break;
                case Keys.ObstetricContractionDuration: lblKey.Content = $"{Localize ("PE:UterineContractionDuration")} {Localize ("SE:InSeconds")}:"; break;
                case Keys.ObstetricContractionIntensity: lblKey.Content = $"{Localize ("PE:UterineContractionIntensity")}:"; break;
                case Keys.ObstetricUterineRestingTone: lblKey.Content = $"{Localize ("PE:UterineRestingTone")}:"; break;
                case Keys.ProgressTimer: lblKey.Content = $"{Localize ("SE:TimeUntilNextStep")} {Localize ("SE:InSeconds")}:"; break;
            }

            return;

            // Local function to localize strings, must be below the return statement
            string? Localize (string s)
                => Instance?.Language?.Localize (s);
        }

        public Task Init (Keys key, int increment, int minvalue, int maxvalue) {
            if (PropertyChanged != null) {              // In case of re-initiation, need to wipe all subscriptions
                foreach (Delegate d in PropertyChanged.GetInvocationList ())
                    PropertyChanged -= (EventHandler<PropertyIntEventArgs>)d;
            }

            NumericUpDown numValue = this.GetControl<NumericUpDown> ("numValue");

            Key = key;

            numValue.Increment = increment;
            numValue.Minimum = minvalue;
            numValue.Maximum = maxvalue;

            if (!isInitiated) {
                numValue.ValueChanged += SendPropertyChange;
                numValue.LostFocus += SendPropertyChange;
            }
            
            isInitiated = true;

            if (this.IsLoaded)
                _ = InitStrings ();
            
            return Task.CompletedTask;
        }

        public Task Set (int value) {
            NumericUpDown numValue = this.GetControl<NumericUpDown> ("numValue");

            numValue.ValueChanged -= SendPropertyChange;
            numValue.Value = value;
            numValue.ValueChanged += SendPropertyChange;

            return Task.CompletedTask;
        }

        private void SendPropertyChange (object? sender, EventArgs e) {
            NumericUpDown numValue = this.GetControl<NumericUpDown> ("numValue");

            PropertyIntEventArgs ea = new PropertyIntEventArgs ();
            ea.Key = Key;
            ea.Value = (int)numValue.Value;

            Debug.WriteLine ($"PropertyChanged: {ea.Key} '{ea.Value}'");
            PropertyChanged?.Invoke (this, ea);
        }
    }
}