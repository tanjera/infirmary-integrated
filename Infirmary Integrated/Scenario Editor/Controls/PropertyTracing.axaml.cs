using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Interactivity;

using II;
using II.Settings;

namespace IISE.Controls {

    public class TracingOption : INotifyPropertyChanged {
        public Device.Tracing Tracing { get; init; }
        public string Key { get; init; } = "";        // Localization key, e.g. "LEAD:ECGI"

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

    public partial class PropertyTracing : UserControl {
        public IISIM.App? Instance;

        private bool isInitiated = false;

        public int Index;
        public Device.Devices Device;
        public Device.Tracing Tracing;

        private Label? plblIndex;
        private ComboBox? pcmbTracing;

        private ObservableCollection<TracingOption> _tracingOptions = new ();

        public new event EventHandler<PropertyTracingEventArgs>? PropertyChanged;

        public class PropertyTracingEventArgs : EventArgs {
            public int Index;
            public Device.Tracing Tracing;
            public Device.Devices Device;
            
            public bool toAdd = false;
            public bool toRemove = false;
            public bool toMove = false;
            public int toMove_Delta = 0;
        }
        
        public PropertyTracing () {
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

        private Task ReferenceView () {
            plblIndex = this.GetControl<Label> ("lblIndex");
            pcmbTracing = this.GetControl<ComboBox> ("cmbTracing");


            return Task.CompletedTask;
        }

        public async Task Init (Device.Devices device, int index, Device.Tracing tracing) {
            if (PropertyChanged != null) {              // In case of re-initiation, need to wipe all subscriptions
                foreach (Delegate d in PropertyChanged.GetInvocationList ())
                    PropertyChanged -= (EventHandler<PropertyTracingEventArgs>)d;
            }

            await ReferenceView ();

            Device = device;
            Index = index;
            Tracing = tracing;

            if (plblIndex is not null && pcmbTracing is not null) {
                plblIndex.Content = $"{Index + 1}:";

                _tracingOptions.Clear ();

                foreach (Device.Tracing t in Enum.GetValues<Device.Tracing> ()) {
                    if (II.Settings.Device.CanUse (Device, t)) {
                        string key = II.Settings.Device.TracingLookup[t];
                        _tracingOptions.Add (new TracingOption () {
                            Tracing = t,
                            Key = key
                        });
                    }
                }

                pcmbTracing.ItemsSource = _tracingOptions;
                pcmbTracing.SelectedItem = _tracingOptions.FirstOrDefault (o => o.Tracing == Tracing);

                if (!isInitiated) {
                    pcmbTracing.SelectionChanged += SendPropertyChange;
                    pcmbTracing.LostFocus += SendPropertyChange;
                }

                isInitiated = true;
                
                if (this.IsLoaded)
                    _ = InitStrings ();
            }
        }

        public async Task InitStrings () {
            await ReferenceView ();

            foreach (TracingOption opt in _tracingOptions)
                opt.Display = Localize (opt.Key) ?? opt.Key;
        }

        private string? Localize (string s)
            => Instance?.Language?.Localize (s);

        public void Set (PropertyTracingEventArgs? ptea) {
            if (ptea is null)
                return;

            Task.WaitAll(ReferenceView());

            if (plblIndex is not null && pcmbTracing is not null) {
                pcmbTracing.SelectionChanged -= SendPropertyChange;
                pcmbTracing.LostFocus -= SendPropertyChange;
                
                Index = ptea.Index;
                Tracing = ptea.Tracing;
                Device = ptea.Device;

                plblIndex.Content = $"{Index + 1}:";
                
                pcmbTracing.SelectedItem = _tracingOptions.FirstOrDefault (o => o.Tracing == ptea.Tracing);
                
                pcmbTracing.SelectionChanged += SendPropertyChange;
                pcmbTracing.LostFocus += SendPropertyChange;
            }
        }

        
        private void SendPropertyChange (object? sender, EventArgs e) {
            pcmbTracing = this.GetControl<ComboBox> ("cmbTracing");
            Tracing = (pcmbTracing.SelectedItem as TracingOption)?.Tracing ?? Tracing;

            PropertyTracingEventArgs ptea = new() {
                Index = Index,
                Device = Device,
                Tracing = Tracing,
            };
            
            Debug.WriteLine ($"PropertyChanged: Tracing {ptea.Device}:{ptea.Index} '{ptea.Tracing.ToString()}'");
            PropertyChanged?.Invoke (this, ptea);
        }

        private void BtnMoveUp_Click (object? sender, RoutedEventArgs e) {
            Debug.WriteLine ($"PropertyChanged: Tracing {Device}:{Index} '{Tracing.ToString()}' toMove -1");
            
            PropertyChanged?.Invoke(this, 
                new PropertyTracingEventArgs () {
                    Index = Index,
                    Device = Device,
                    Tracing = Tracing,
                    toMove = true,
                    toMove_Delta = -1
                });
        }
        
        private void BtnMoveDown_Click (object? sender, RoutedEventArgs e) {
            Debug.WriteLine ($"PropertyChanged: Tracing {Device}:{Index} '{Tracing.ToString()}' toMove +1");
            
            PropertyChanged?.Invoke(this, new PropertyTracingEventArgs () {
                Index = Index,
                Device = Device,
                Tracing = Tracing,
                toMove = true,
                toMove_Delta = 1,
            });
        }
        
        private void BtnAdd_Click (object? sender, RoutedEventArgs e) {
            Debug.WriteLine ($"PropertyChanged: Tracing {Device}:{Index} '{Tracing.ToString()}' toMove +1");
            
            PropertyChanged?.Invoke(this, new PropertyTracingEventArgs () {
                Index = Index,
                Device = Device,
                Tracing = Tracing,
                toAdd = true,
            });
        }
        
        private void BtnRemove_Click (object? sender, RoutedEventArgs e) {
            Debug.WriteLine ($"PropertyChanged: Tracing {Device}:{Index} '{Tracing.ToString()}' toMove +1");
            
            PropertyChanged?.Invoke(this, new PropertyTracingEventArgs () {
                Index = Index,
                Device = Device,
                Tracing = Tracing,
                toRemove = true,
            });
        }
    }
}