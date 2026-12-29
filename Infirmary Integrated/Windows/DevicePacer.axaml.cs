using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace IISIM {

    public partial class DevicePacer : DeviceWindow {

        public DevicePacer () {
            InitializeComponent ();
        }


        public DevicePacer (App? app) : base (app) {
            InitializeComponent ();
        }

        private void InitializeComponent () {
            AvaloniaXamlLoader.Load (this);
        }
    }
}