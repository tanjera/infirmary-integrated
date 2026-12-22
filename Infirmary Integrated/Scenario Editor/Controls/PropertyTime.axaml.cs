using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Interactivity;

namespace IISE.Controls {

    public partial class PropertyTime : UserControl {
        public IISIM.App? Instance;

        private bool isInitiated = false;

        public Keys Key;

        public enum Keys {
            SimulationTime
        }

        public new event EventHandler<PropertyTimeEventArgs>? PropertyChanged;

        public class PropertyTimeEventArgs : EventArgs {
            public Keys Key;
            public TimeOnly? Value;
        }

        public PropertyTime () {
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
                case Keys.SimulationTime: lblKey.Content = $"{Localize ("PE:SimulationTime")}:"; break;
            }

            return;

            // Local function to localize strings, must be below the return statement
            string? Localize (string s)
                => Instance?.Language?.Localize (s);
        }

        public Task Init (Keys key) {
            if (PropertyChanged != null) {              // In case of re-initiation, need to wipe all subscriptions
                foreach (Delegate d in PropertyChanged.GetInvocationList ())
                    PropertyChanged -= (EventHandler<PropertyTimeEventArgs>)d;
            }

            TimePicker tpValue = this.GetControl<TimePicker> ("tpValue");

            Key = key;

            if (!isInitiated) {
                tpValue.SelectedTimeChanged += SendPropertyChange;
            }

            isInitiated = true;

            return Task.CompletedTask;
        }

        public async Task Init (Keys key, TimeOnly value) {
            await Init (key);
            await Set (value);
        }

        public Task Set (DateTime? value)
            => Set (TimeOnly.FromDateTime (value ?? new DateTime ()));

        public Task Set (TimeOnly? value) {
            if (value is null)
                return Task.CompletedTask;

            TimePicker tpValue = this.GetControl<TimePicker> ("tpValue");

            tpValue.SelectedTimeChanged -= SendPropertyChange;
            tpValue.SelectedTime = new TimeSpan (
                    value?.Hour ?? 0,
                    value?.Minute ?? 0,
                    0);
            tpValue.SelectedTimeChanged += SendPropertyChange;

            return Task.CompletedTask;
        }

        private void SendPropertyChange (object? sender, TimePickerSelectedValueChangedEventArgs e) {
            PropertyTimeEventArgs ea = new PropertyTimeEventArgs ();
            ea.Key = Key;
            ea.Value = new TimeOnly (
                e.NewTime?.Hours ?? 0,
                e.NewTime?.Minutes ?? 0,
                0);

            Debug.WriteLine ($"PropertyChanged: {ea.Key} '{ea.Value}'");
            PropertyChanged?.Invoke (this, ea);
        }
    }
}