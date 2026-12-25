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

    public class ComboOption : INotifyPropertyChanged {
        public string Key { get; init; } = "";        // Localization key, e.g. "SE:..."; empty for dynamic step names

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

    public partial class PropertyCombo : UserControl {
        public IISIM.App? Instance;

        private bool isInitiated = false;

        public Keys Key;
        public List<string>? Values;

        private ObservableCollection<ComboOption> _comboOptions = new ();

        public enum Keys {
            DefaultSource,
            DefaultProgression
        }

        public new event EventHandler<PropertyComboEventArgs>? PropertyChanged;

        public class PropertyComboEventArgs : EventArgs {
            public Keys Key;
            public string? Value;
        }

        public PropertyCombo () {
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
                    PropertyChanged -= (EventHandler<PropertyComboEventArgs>)d;
            }

            ComboBox cmbEnumeration = this.GetControl<ComboBox> ("cmbEnumeration");

            Key = key;
            Values = new List<string> (values);

            _comboOptions.Clear ();

            for (int i = 0; i < values.Length; i++)
                _comboOptions.Add (new ComboOption ());

            cmbEnumeration.ItemsSource = _comboOptions;

            if (!isInitiated) {
                cmbEnumeration.SelectionChanged += SendPropertyChange;
            }

            isInitiated = true;
            
            if (this.IsLoaded)
                _ = InitStrings ();

            return Task.CompletedTask;
        }

        public Task Update (List<string> values, List<string> readable, int index = 0) {
            ComboBox cmbEnumeration = this.GetControl<ComboBox> ("cmbEnumeration");

            cmbEnumeration.SelectionChanged -= SendPropertyChange;

            Values = new List<string> (values);

            _comboOptions.Clear ();

            for (int i = 0; i < values.Count; i++)
                _comboOptions.Add (new ComboOption () {
                    Display = readable[i]
                });

            cmbEnumeration.SelectedIndex = index;

            cmbEnumeration.SelectionChanged += SendPropertyChange;

            return Task.CompletedTask;
        }

        public async Task InitStrings () {
            Label lblKey = this.GetControl<Label> ("lblKey");

            switch (Key) {
                default: break;
                case Keys.DefaultSource: lblKey.Content = $"{Localize ("SE:ProgressFrom")}: "; break;
                case Keys.DefaultProgression: lblKey.Content = $"{Localize ("SE:ProgressTo")}: "; break;
            }

            foreach (ComboOption opt in _comboOptions)
                opt.Display = Localize (opt.Key) ?? "";
            
            return;
            
            string? Localize (string s)
                => Instance?.Language?.Localize (s);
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

            PropertyComboEventArgs ea = new PropertyComboEventArgs ();
            ea.Key = Key;
            if (Values != null && Values.Count > 0)
                ea.Value = Values [cmbEnumeration.SelectedIndex];

            Debug.WriteLine ($"PropertyChanged: {ea.Key} '{ea.Value}'");
            PropertyChanged?.Invoke (this, ea);
        }
    }
}
