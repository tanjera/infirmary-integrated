using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace IISE.Controls {

    public partial class PropertyProgression : UserControl {
        public IISIM.App? Instance;

        private bool isInitiated = false;

        public string? UUID;
        public string? StepToUUID;
        public string? StepToName;
        public string? Description;

        public new event EventHandler<PropertyProgressionEventArgs>? PropertyChanged;

        public class PropertyProgressionEventArgs : EventArgs {
            public string? UUID;
            public string? StepToUUID;
            public string? StepToName;
            public string? Description;
            public bool ToDelete = false;
        }

        public PropertyProgression () {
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
            Label lblDescription = this.GetControl<Label> ("lblDescription");
            Label lblProgressionProperty = this.GetControl<Label> ("lblProgressionProperty");
            Button btnDelete = this.GetControl<Button> ("btnDelete");

            lblDescription.Content = $"{Localize ("SE:Description")}: ";
            lblProgressionProperty.Content = $"{Instance?.Language?.Localize("SE:ProgressionTo")}: {StepToName}";
            btnDelete.Content = Localize ("SE:DeleteProgression");
            

            return;

            // Local function to localize strings, must be below the return statement
            string? Localize (string s)
                => Instance?.Language?.Localize (s);
        }

        public void Init (string? uuid, string? stepToUUID, string? stepToName, string? desc) {
            if (PropertyChanged != null) {              // In case of re-initiation, need to wipe all subscriptions
                foreach (Delegate d in PropertyChanged.GetInvocationList ())
                    PropertyChanged -= (EventHandler<PropertyProgressionEventArgs>)d;
            }

            UUID = uuid;
            StepToUUID = stepToUUID;
            StepToName = stepToName;
            Description = desc;

            Label lblProgressionProperty = this.GetControl<Label> ("lblProgressionProperty");
            TextBox txtDescription = this.GetControl<TextBox> ("txtDescription");

            txtDescription.Text = Description;
            lblProgressionProperty.Content = $"{StepToName}";

            if (!isInitiated) {
                txtDescription.TextInput += SendPropertyChange;
                txtDescription.LostFocus += SendPropertyChange;
            }

            isInitiated = true;

            if (this.IsLoaded)
                _ = InitStrings ();
        }

        private void BtnDelete_Click (object? sender, RoutedEventArgs e) {
            PropertyProgressionEventArgs ea = new PropertyProgressionEventArgs ();
            ea.UUID = UUID;
            ea.StepToUUID = StepToUUID;
            ea.StepToName = StepToName;
            ea.ToDelete = true;

            PropertyChanged?.Invoke (this, ea);
        }

        private void SendPropertyChange (object? sender, EventArgs e) {
            TextBox txtDescription = this.GetControl<TextBox> ("txtDescription");

            PropertyProgressionEventArgs ea = new PropertyProgressionEventArgs ();
            ea.UUID = UUID;
            ea.StepToUUID = StepToUUID;
            ea.StepToName = StepToName;
            ea.Description = txtDescription.Text;

            Debug.WriteLine ($"PropertyChanged: Progression {ea.UUID} -> {ea.StepToUUID} ({ea.StepToName}) {ea.Description}");
            PropertyChanged?.Invoke (this, ea);
        }
    }
}