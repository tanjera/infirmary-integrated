extern alias Simulator;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using DeviceDefib = Simulator::IISIM.DeviceDefib;

namespace Tests {

    [TestClass]
    public class DeviceDefibStyleTests {

        [TestMethod]
        public void StyleSwitchPreservesLiveGridsAndUpdatesSelectionAndAppearance () {
            DeviceDefib device = new ();
            Grid displayGrid = device.GetControl<Grid> ("displayGrid");
            Grid controlsGrid = device.GetControl<Grid> ("controlsGrid");
            Grid numericsGrid = device.GetControl<Grid> ("gridNumerics");
            Grid tracingsGrid = device.GetControl<Grid> ("gridTracings");
            Canvas canvas = device.GetControl<Canvas> ("lifepakCanvas");
            Grid classicLayout = device.GetControl<Grid> ("classicLayout");
            MenuItem styleMenu = device.GetControl<MenuItem> ("menuDeviceStyle");
            MenuItem classicOption = device.GetControl<MenuItem> ("menuDeviceStyleClassic");
            MenuItem lifepakOption = device.GetControl<MenuItem> ("menuDeviceStyleLifepak");
            Button defibButton = device.GetControl<Button> ("buttonDefib");
            TextBlock defibLabel = device.GetControl<TextBlock> ("btntxtDefib");

            Assert.AreEqual ("Device Style", styleMenu.Header);
            Assert.AreEqual (2, styleMenu.Items.Count);
            Assert.AreSame (canvas, displayGrid.Parent);
            Assert.AreSame (canvas, controlsGrid.Parent);
            Assert.IsTrue (lifepakOption.IsChecked);
            Assert.IsFalse (classicOption.IsChecked);

            classicOption.RaiseEvent (new RoutedEventArgs (MenuItem.ClickEvent));

            Assert.AreSame (classicLayout, displayGrid.Parent);
            Assert.AreSame (classicLayout, controlsGrid.Parent);
            Assert.AreSame (displayGrid, numericsGrid.Parent);
            Assert.AreSame (displayGrid, tracingsGrid.Parent);
            Assert.IsTrue (classicOption.IsChecked);
            Assert.IsFalse (lifepakOption.IsChecked);
            Assert.IsTrue (controlsGrid.Classes.Contains ("classic"));
            Assert.AreEqual (Colors.LightGreen, ((SolidColorBrush) defibButton.Background!).Color);

            // Classic button labels are child TextBlocks; they must get an explicit black
            // foreground instead of inheriting the theme's light foreground.
            Assert.AreEqual (20d, defibLabel.FontSize);
            Assert.IsNotNull (defibLabel.Foreground);
            Assert.AreEqual (Colors.Black, ((SolidColorBrush) defibLabel.Foreground).Color);

            lifepakOption.RaiseEvent (new RoutedEventArgs (MenuItem.ClickEvent));
            classicOption.RaiseEvent (new RoutedEventArgs (MenuItem.ClickEvent));
            lifepakOption.RaiseEvent (new RoutedEventArgs (MenuItem.ClickEvent));

            Assert.AreSame (canvas, displayGrid.Parent);
            Assert.AreSame (canvas, controlsGrid.Parent);
            Assert.AreSame (displayGrid, numericsGrid.Parent);
            Assert.AreSame (displayGrid, tracingsGrid.Parent);
            Assert.IsTrue (lifepakOption.IsChecked);
            Assert.IsFalse (classicOption.IsChecked);
            Assert.IsTrue (controlsGrid.Classes.Contains ("lifepak"));
            Assert.AreEqual (Color.Parse ("#13815C"), ((SolidColorBrush) defibButton.Background!).Color);
            Assert.AreEqual (13d, defibLabel.FontSize);
        }
    }
}