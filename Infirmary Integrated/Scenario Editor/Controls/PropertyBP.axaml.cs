using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Interactivity;

namespace IISE.Controls {

    public partial class PropertyBP : UserControl {
        public IISIM.App? Instance;

        private bool isInitiated = false;

        public Keys Key;

        public enum Keys {
            NSBP, NDBP, NMAP,               // Non-invasive blood pressures
            ASBP, ADBP, AMAP,               // Arterial line blood pressures
            PSP, PDP, PMP,                  // Pulmonary artery pressures
        }

        public new event EventHandler<PropertyIntEventArgs>? PropertyChanged;

        public class PropertyIntEventArgs : EventArgs {
            public Keys Key;
            public int? Value;
        }

        public PropertyBP () {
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

        public async Task InitStrings () {
            Label lblKey = this.GetControl<Label> ("lblKey");

            switch (Key) {
                default: break;
                case Keys.NSBP: lblKey.Content = $"{Localize ("PE:NonInvasiveBloodPressure")}:"; break;
                case Keys.ASBP: lblKey.Content = $"{Localize ("PE:ArterialBloodPressure")}:"; break;
                case Keys.PSP: lblKey.Content = $"{Localize ("PE:PulmonaryArteryPressure")}:"; break;
            }

            return;

            string? Localize (string s) 
                => Instance?.Language?.Localize (s);
        }

        public Task Init (Keys key,
            int sysInc, int sysMin, int sysMax,
            int diasInc, int diasMin, int diasMax) {
            if (PropertyChanged != null) {              // In case of re-initiation, need to wipe all subscriptions
                foreach (Delegate d in PropertyChanged.GetInvocationList ())
                    PropertyChanged -= (EventHandler<PropertyIntEventArgs>)d;
            }

            NumericUpDown numSystolic = this.GetControl<NumericUpDown> ("numSystolic");
            NumericUpDown numDiastolic = this.GetControl<NumericUpDown> ("numDiastolic");

            Key = key;

            numSystolic.Increment = sysInc;
            numSystolic.Minimum = sysMin;
            numSystolic.Maximum = sysMax;

            numDiastolic.Increment = diasInc;
            numDiastolic.Minimum = diasMin;
            numDiastolic.Maximum = diasMax;

            if (!isInitiated) {
                numSystolic.ValueChanged += SendPropertyChange;
                numSystolic.LostFocus += SendPropertyChange;
                numDiastolic.ValueChanged += SendPropertyChange;
                numDiastolic.LostFocus += SendPropertyChange;
            }

            isInitiated = true;

            if (this.IsLoaded)
                _ = InitStrings ();
            
            return Task.CompletedTask;
        }

        public Task Set (int systolic, int diastolic) {
            NumericUpDown numSystolic = this.GetControl<NumericUpDown> ("numSystolic");
            NumericUpDown numDiastolic = this.GetControl<NumericUpDown> ("numDiastolic");

            numSystolic.ValueChanged -= SendPropertyChange;
            numDiastolic.ValueChanged -= SendPropertyChange;

            numSystolic.Value = systolic;
            numDiastolic.Value = diastolic;

            numSystolic.ValueChanged += SendPropertyChange;
            numDiastolic.ValueChanged += SendPropertyChange;

            return Task.CompletedTask;
        }

        private void SendPropertyChange (object? sender, EventArgs e) {
            NumericUpDown numSystolic = this.GetControl<NumericUpDown> ("numSystolic");
            NumericUpDown numDiastolic = this.GetControl<NumericUpDown> ("numDiastolic");

            PropertyIntEventArgs ea = new PropertyIntEventArgs ();
            List<Keys> keys = new List<Keys> ();

            switch (Key) {
                default: break;
                case Keys.NSBP:
                    keys = new List<Keys> () { Keys.NSBP, Keys.NDBP, Keys.NMAP };
                    break;

                case Keys.ASBP:
                    keys = new List<Keys> () { Keys.ASBP, Keys.ADBP, Keys.AMAP };
                    break;

                case Keys.PSP:
                    keys = new List<Keys> () { Keys.PSP, Keys.PDP, Keys.PMP };
                    break;
            }

            for (int i = 0; i < keys.Count; i++) {
                ea = new PropertyIntEventArgs ();

                ea.Key = keys [i];

                switch (i) {
                    default: break;
                    case 0: ea.Value = (int)numSystolic.Value; break;
                    case 1: ea.Value = (int)numDiastolic.Value; break;
                    case 2: ea.Value = II.Physiology.CalculateMAP ((int)numSystolic.Value, (int)numDiastolic.Value); break;
                }

                Debug.WriteLine ($"PropertyChanged: {ea.Key} '{ea.Value}'");
                PropertyChanged?.Invoke (this, ea);
            }
        }
    }
}