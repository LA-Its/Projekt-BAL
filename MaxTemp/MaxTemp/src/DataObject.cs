using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MaxTemp.src
{
    internal class DataObject
    {
        public Dictionary<string, Dictionary<DateTime, float>> _CSVData;

        public DataObject() 
        {
            _CSVData = getCSVData(getFilePath());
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

                    output[values[0]].Add(DateTime.Parse(values[1]), float.Parse(values[2]));
                }
            }
            return output;
        }

        private (DateTime, float) getMaxValue(Dictionary<DateTime, float> input)
        {
            (DateTime, float) maxValue = (new DateTime(1900), 0f);
            foreach (KeyValuePair<DateTime, float> pair in input)
            {
                if (pair.Value > maxValue.Item2)
                {
                    maxValue = (pair.Key, pair.Value);
                }
            }
            return maxValue;
        }
    }
}
