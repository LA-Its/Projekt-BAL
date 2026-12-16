using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Controls.Primitives;

namespace MaxTemp
{
    /// <summary>
    /// Interaktionslogik für MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Diese Routine (EventHandler des Buttons Auswerten) liest die Werte
        /// zeilenweise aus der Datei temps.csv aus, merkt sich den höchsten Wert
        /// und gibt diesen auf der Oberfläche aus.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void SensorToggle_Click(object sender, RoutedEventArgs e)
        {
            ToggleButton toggle = sender as ToggleButton;
            if (toggle != null && toggle.Tag != null)
            {
                Visibility sichtbarkeit = (toggle.IsChecked == true) 
                    ? Visibility.Visible 
                    : Visibility.Collapsed;

                switch (toggle.Tag.ToString())
                {
                    case "1":
                        lineSensor1.Visibility = sichtbarkeit;
                        break;
                    case "2":
                        lineSensor2.Visibility = sichtbarkeit;
                        break;
                    case "3":
                        lineSensor3.Visibility = sichtbarkeit;
                        break;
                    case "4":
                        lineSensor4.Visibility = sichtbarkeit;
                        break;
                }
            }
        }

    }
}
