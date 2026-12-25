using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace IISE.Controls {

    public partial class PropertyString : UserControl {
        public IISIM.App? Instance;
        
        private bool isInitiated = false;

        public Keys Key;

        public enum Keys {
            ScenarioAuthor,
            ScenarioName,
            ScenarioDescription,

            StepName,
            StepDescription,
        }

        public new event EventHandler<PropertyStringEventArgs>? PropertyChanged;

        public class PropertyStringEventArgs : EventArgs {
            public Keys Key;
            public string? Value;
        }

        public PropertyString () {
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

        public Task Init (Keys key) {
            Key = key;
            
            if (PropertyChanged != null) {              // In case of re-initiation, need to wipe all subscriptions
                foreach (Delegate d in PropertyChanged.GetInvocationList ())
                    PropertyChanged -= (EventHandler<PropertyStringEventArgs>)d;
            }
            
            TextBox txtValue = this.GetControl<TextBox> ("txtValue");
            
            if (!isInitiated) {
                txtValue.KeyUp += SendPropertyChange;
                txtValue.LostFocus += SendPropertyChange;
            }

            isInitiated = true;

            if (this.IsLoaded)
                _ = InitStrings ();

            return Task.CompletedTask;

        }
        
        public Task InitStrings () {
            Label lblKey = this.GetControl<Label> ("lblKey");
            
            switch (Key) {
                default: break;
                case Keys.ScenarioAuthor: lblKey.Content = $"{Localize("SE:Author")}: "; break;
                case Keys.ScenarioName: lblKey.Content = $"{Localize("SE:Title")}: "; break;
                case Keys.ScenarioDescription: lblKey.Content = $"{Localize("SE:Description")}: "; break;

                case Keys.StepName: lblKey.Content = $"{Localize("SE:Name")}: "; break;
                case Keys.StepDescription: lblKey.Content = $"{Localize("SE:Description")}: "; break;
            }
            
            return Task.CompletedTask;

            string? Localize (string s) 
                => Instance?.Language?.Localize (s);
        }

        public Task Set (string value) {
            TextBox txtValue = this.GetControl<TextBox> ("txtValue");

            txtValue.TextInput -= SendPropertyChange;
            txtValue.Text = value;
            txtValue.TextInput += SendPropertyChange;

            return Task.CompletedTask;
        }

        private void SendPropertyChange (object? sender, EventArgs e) {
            TextBox txtValue = this.GetControl<TextBox> ("txtValue");

            PropertyStringEventArgs ea = new PropertyStringEventArgs ();
            ea.Key = Key;
            ea.Value = txtValue?.Text ?? "";

            Debug.WriteLine ($"PropertyChanged: {ea.Key} '{ea.Value}'");
            PropertyChanged?.Invoke (this, ea);
        }
    }
}