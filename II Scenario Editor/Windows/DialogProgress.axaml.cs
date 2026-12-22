/* Infirmary Integrated Simulator
 * By Ibi Keller (Tanjera), (c) 2023
 */

using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

using II;

namespace IISE {

    public partial class DialogProgress : Window {
        public App? Instance;
        
        public string? Message { get; set; }
        public Indicators Indicator { get; set; }
        public Options Option { get; set; }
        public bool ShowProgressBar { get; set; }
        private Responses? _response;

        public enum Indicators {
            None,
            InfirmaryIntegratedScenarioEditor,
            Error,
            Information
        }

        public enum Options {
            Ok,
            OkCancel,
            YesNo
        }

        public enum Responses {
            Ok,
            Cancel,
            Yes,
            No
        }

        public string [] IconSources = {
            "",
            "avares://infirmary-integrated-scenario-editor/Resources/Icon_IISE.ico",
            "avares://infirmary-integrated-scenario-editor/Third_Party/Icon_Error_128.png",
            "avares://infirmary-integrated-scenario-editor/Third_Party/Icon_Clipboard_128.png"
            
        };

        public DialogProgress () {
            InitializeComponent ();
        }

        public DialogProgress (App? app) {
            InitializeComponent ();

            DataContext = this;
            Instance = app;
        }

        private void InitializeComponent () {
            AvaloniaXamlLoader.Load (this);
        }

        public void UpdateViewModel () {
            TextBlock lblMessage = this.GetControl<TextBlock> ("lblMessage");
            Image imgIcon = this.GetControl<Image> ("imgIcon");
            ProgressBar pbarProgress = this.GetControl<ProgressBar> ("pbarProgress");
            Button btnLeft = this.GetControl<Button> ("btnLeft");
            Button btnRight = this.GetControl<Button> ("btnRight");

            pbarProgress.Value = 0;
            pbarProgress.IsVisible = ShowProgressBar;
            lblMessage.Text = string.IsNullOrEmpty (Message) ? "" : Message;

            if (!string.IsNullOrEmpty (IconSources [Indicator.GetHashCode ()])) {
                var asset = AssetLoader.Open (new Uri (IconSources [Indicator.GetHashCode ()]));
                if (asset != null)
                    imgIcon.Source = new Bitmap (asset);
            }

            switch (Option) {
                default:
                case Options.Ok:
                    btnRight.IsVisible = true;
                    btnRight.Content = Instance?.Language.Localize ("BUTTON:Continue"); ;

                    _response = Responses.Ok;            // Default response
                    break;

                case Options.OkCancel:
                    btnLeft.IsVisible = true;
                    btnLeft.Content = Instance?.Language.Localize ("BUTTON:Cancel");
                    btnRight.IsVisible = true;
                    btnRight.Content = Instance?.Language.Localize ("BUTTON:Continue");

                    _response = Responses.Ok;            // Default response
                    break;
                
                case Options.YesNo:
                    btnLeft.IsVisible = true;
                    btnLeft.Content = Instance?.Language.Localize ("BUTTON:No");
                    btnRight.IsVisible = true;
                    btnRight.Content = Instance?.Language.Localize ("BUTTON:Yes");

                    _response = Responses.No;            // Default response
                    break;
            }
        }

        public void SetProgress (double value) {
            double clamped = System.Math.Clamp (value, 0, 100);

            Dispatcher.UIThread.Post (() => {
                ProgressBar pbar = this.GetControl<ProgressBar> ("pbarProgress");
                if (pbar != null)
                    pbar.Value = clamped;
            });
        }

        public async Task<Responses?> AsyncShow (Window parent) {
            if (!parent.IsVisible)                    // Avalonia's parent must be visible to attach a window
                parent.Show ();

            UpdateViewModel ();
            
            this.Activate ();
            await this.ShowDialog (parent);

            return _response;
        }

        public void btnLeft_Click (object sender, RoutedEventArgs e) {
            switch (Option) {
                case Options.YesNo: _response = Responses.No; break;
                case Options.OkCancel: _response = Responses.Cancel; break;
            }

            this.Close ();
        }

        public void btnRight_Click (object sender, RoutedEventArgs e) {
            switch (Option) {
                case Options.Ok: _response = Responses.Ok; break;
                case Options.OkCancel: _response = Responses.Ok; break;
                case Options.YesNo: _response = Responses.Yes; break;
            }

            this.Close ();
        }
    }
}