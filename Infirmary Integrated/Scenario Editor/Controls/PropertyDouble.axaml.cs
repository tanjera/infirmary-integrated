using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Interactivity;

namespace IISE.Controls {

    public partial class PropertyDouble : UserControl {
        public IISIM.App? Instance;

        private bool isInitiated = false;

        public Keys Key;

        public enum Keys {
            T,
            CO,
            SystolicAmplitude,
            DiastolicAmplitude,
            QRSInterval,
            QTcInterval,
            RRInspiratoryRatio,
            RRExpiratoryRatio,
        }

        public new event EventHandler<PropertyDoubleEventArgs>? PropertyChanged;

        public class PropertyDoubleEventArgs : EventArgs {
            public Keys Key;
            public double? Value;
        }

        public PropertyDouble () {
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
                case Keys.T: lblKey.Content = $"{Localize ("PE:Temperature")}:"; break;
                case Keys.CO: lblKey.Content = $"{Localize ("PE:CardiacOutput")}:"; break;

                case Keys.SystolicAmplitude: lblKey.Content = $"{Localize ("PE:SystolicAmplitude")} {Localize ("SE:Multiplier")}:"; break;
                case Keys.DiastolicAmplitude: lblKey.Content = $"{Localize ("PE:DiastolicAmplitude")} {Localize ("SE:Multiplier")}:"; break;

                case Keys.QRSInterval: lblKey.Content = $"{Localize ("PE:QRSInterval")}:"; break;
                case Keys.QTcInterval: lblKey.Content = $"{Localize ("PE:QTcInterval")}:"; break;

                case Keys.RRExpiratoryRatio: lblKey.Content = $"{Localize ("PE:ExpiratoryRatio")}:"; break;
                case Keys.RRInspiratoryRatio: lblKey.Content = $"{Localize ("PE:InspiratoryRatio")}:"; break;
            }

            return;

            // Local function to localize strings, must be below the return statement
            string? Localize (string s)
                => Instance?.Language?.Localize (s);
        }

        public Task Init (Keys key, double increment, double minvalue, double maxvalue) {
            if (PropertyChanged != null) {              // In case of re-initiation, need to wipe all subscriptions
                foreach (Delegate d in PropertyChanged.GetInvocationList ())
                    PropertyChanged -= (EventHandler<PropertyDoubleEventArgs>)d;
            }

            NumericUpDown numValue = this.GetControl<NumericUpDown> ("numValue");

            Key = key;
            switch (Key) {
                default: break;
                case Keys.QRSInterval:
                    numValue.FormatString = "0.00";
                    break;

                case Keys.QTcInterval:
                    numValue.FormatString = "0.00"; break;
            }

            numValue.Increment = (decimal)increment;
            numValue.Minimum = (decimal)minvalue;
            numValue.Maximum = (decimal)maxvalue;

            if (!isInitiated) {
                numValue.ValueChanged += SendPropertyChange;
                numValue.LostFocus += SendPropertyChange;
            }

            isInitiated = true;

            if (this.IsLoaded)
                _ = InitStrings ();
            
            return Task.CompletedTask;
        }

        public Task Set (double value) {
            NumericUpDown numValue = this.GetControl<NumericUpDown> ("numValue");

            numValue.ValueChanged -= SendPropertyChange;
            numValue.Value = (decimal)value;
            numValue.ValueChanged += SendPropertyChange;

            return Task.CompletedTask;
        }

        private void SendPropertyChange (object? sender, EventArgs e) {
            NumericUpDown numValue = this.GetControl<NumericUpDown> ("numValue");

            PropertyDoubleEventArgs ea = new PropertyDoubleEventArgs ();
            ea.Key = Key;
            ea.Value = (double?)numValue.Value;

            Debug.WriteLine ($"PropertyChanged: {ea.Key} '{ea.Value}'");
            PropertyChanged?.Invoke (this, ea);
        }
    }
}