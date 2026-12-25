using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Interactivity;

namespace IISE.Controls {

    public partial class PropertyCheck : UserControl {
        public IISIM.App? Instance;

        public Keys Key;

        public enum Keys {
            PulsusParadoxus,
            PulsusAlternans,
            ElectricalAlternans,
            BifidPWave,
            MechanicallyVentilated,

            MonitorIsEnabled,
            DefibIsEnabled,
            ECGIsEnabled,
            IABPIsEnabled
        }

        public new event EventHandler<PropertyCheckEventArgs>? PropertyChanged;

        public class PropertyCheckEventArgs : EventArgs {
            public Keys Key;
            public bool Value;
        }

        public PropertyCheck () {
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
            CheckBox chkValue = this.GetControl<CheckBox> ("chkValue");

            switch (Key) {
                default: break;
                case Keys.PulsusParadoxus: chkValue.Content = $"{Localize ("PE:PulsusParadoxus")}"; break;
                case Keys.PulsusAlternans: chkValue.Content = $"{Localize ("PE:PulsusAlternans")}"; break;
                case Keys.ElectricalAlternans: chkValue.Content = $"{Localize ("PE:ElectricalAlternans")}"; break;
                case Keys.BifidPWave: chkValue.Content = $"{Localize ("PE:PWaveBifid")}"; break;
                case Keys.MechanicallyVentilated: chkValue.Content = $"{Localize ("PE:MechanicallyVentilated")}"; break;

                case Keys.MonitorIsEnabled: chkValue.Content = $"{Localize ("SE:EnableCardiacMonitor")}"; break;
                case Keys.DefibIsEnabled: chkValue.Content = $"{Localize ("SE:EnableDefibrillator")}"; break;
                case Keys.ECGIsEnabled: chkValue.Content = $"{Localize ("SE:Enable12LeadECG")}"; break;
                case Keys.IABPIsEnabled: chkValue.Content = $"{Localize ("SE:EnableIntraAorticBalloonPump")}"; break;
            }

            return;

            // Local function to localize strings, must be below the return statement
            string? Localize (string s)
                => Instance?.Language?.Localize (s);
        }

        public Task Init (Keys key) {
            if (PropertyChanged != null) {              // In case of re-initiation, need to wipe all subscriptions
                foreach (Delegate d in PropertyChanged.GetInvocationList ())
                    PropertyChanged -= (EventHandler<PropertyCheckEventArgs>)d;
            }

            CheckBox chkValue = this.GetControl<CheckBox> ("chkValue");

            Key = key;

            chkValue.IsCheckedChanged += SendPropertyChange;
            chkValue.LostFocus += SendPropertyChange;

            if (this.IsLoaded)
                _ = InitStrings ();
            
            return Task.CompletedTask;
        }

        public Task Set (bool value) {
            CheckBox chkValue = this.GetControl<CheckBox> ("chkValue");

            chkValue.IsCheckedChanged -= SendPropertyChange;

            chkValue.IsChecked = value;

            chkValue.IsCheckedChanged += SendPropertyChange;

            return Task.CompletedTask;
        }

        private void SendPropertyChange (object? sender, EventArgs e) {
            CheckBox chkValue = this.GetControl<CheckBox> ("chkValue");

            PropertyCheckEventArgs ea = new PropertyCheckEventArgs ();
            ea.Key = Key;
            ea.Value = chkValue.IsChecked ?? false;

            Debug.WriteLine ($"PropertyChanged: {ea.Key} '{ea.Value}'");
            PropertyChanged?.Invoke (this, ea);
        }
    }
}