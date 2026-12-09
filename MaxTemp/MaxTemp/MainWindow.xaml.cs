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
        private void BtnAuswerten_Click(object sender, RoutedEventArgs e)
        {
            //Zugriff auf Datei erstellen.

            //Anfangswert setzen, um sinnvoll vergleichen zu können.

            //In einer Schleife die Werte holen und auswerten. Den größten Wert "merken".

            //Datei wieder freigeben.


            //Höchstwert auf Oberfläche ausgeben.

            MessageBox.Show("Gleich kachelt das Programm...");
            //kommentieren Sie die Exception aus.
            throw new Exception("peng");
        }

        private string getFilePath()
        {
            string dir = System.IO.Path.GetDirectoryName(
                System.Reflection.Assembly.GetExecutingAssembly().Location);

            string file = dir + @"\MaxTemp\temps.csv";
            return file;

        }

        private Dictionary<string, Dictionary<DateTime, float>> getCSVData(string filePath)
        {
            Dictionary<string, Dictionary<DateTime, float>> output = new Dictionary<string, Dictionary<DateTime, float>>();
            using (StreamReader reader = new StreamReader(filePath))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    string[] values = line.Split(',');
                    if (!output.ContainsKey(values[0]))
                    {
                        output.Add(values[0], new Dictionary<DateTime, float>());
                    }

                    output[values[0]].Add(DateTime.Parse(values[1]), float.Parse(values[2])) ;
                }
            }
            return output;
        }

        private  (DateTime,float) getMaxFloatValue(Dictionary<DateTime, float> input)
        {
            (DateTime,float) maxValue = (new DateTime(1900),0f);
            foreach(KeyValuePair<DateTime, float> pair in input)
            {
                if (pair.Value > maxValue.Item2)
                {
                    maxValue = (pair.Key, pair.Value);
                }
            }
        } 
    }
}
