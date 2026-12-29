using ScottPlot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Birga
{
    /// <summary>
    /// Daily bars of one chart, loaded from csv: Date,Open,High,Low,Close,Value
    /// </summary>
    internal class ChartData
    {
        public readonly List<OHLC> Prices = new List<OHLC>();
        public readonly List<double> Values = new List<double>();
        public readonly List<DateTime> Times = new List<DateTime>();
        public int SkippedLines = 0;
        /// <summary>
        /// Known company reports, can be empty
        /// </summary>
        public List<Report> Reports = new List<Report>();

        /// <summary>
        /// Load chart from file
        /// </summary>
        /// <param name="file">csv file</param>
        /// <param name="onProgress">progress in percent, called on the caller's thread</param>
        public static ChartData Load(string file, Action<int> onProgress = null)
        {
            ChartData data = new ChartData();
            TimeSpan timeSpan = TimeSpan.FromHours(24);
            string[] lines = File.ReadAllLines(file);
            for (int i = 0; i < lines.Length; ++i)
            {
                onProgress?.Invoke((int)((i + 1) * 100L / lines.Length));

                string[] parameters = lines[i].Split(',');
                DateTime dt;
                if (!DateTime.TryParseExact(parameters[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                {
                    continue; // header or empty line
                }

                double open = 0, high = 0, low = 0, close = 0, value = 0;
                if (parameters.Length < 6
                    || !TryParseNumber(parameters[1], out open)
                    || !TryParseNumber(parameters[2], out high)
                    || !TryParseNumber(parameters[3], out low)
                    || !TryParseNumber(parameters[4], out close)
                    || !TryParseNumber(parameters[5], out value)
                    || !(low <= Math.Min(open, close) && high >= Math.Max(open, close))) // OHLC throws on such bars
                {
                    data.SkippedLines++;
                    continue;
                }

                data.Prices.Add(new OHLC(open, high, low, close, dt, timeSpan));
                data.Values.Add(value);
                data.Times.Add(dt);
            }
            return data;
        }

        /// <summary>
        /// Reason why the chart cannot be analyzed, or null if it can
        /// </summary>
        public string FindProblem()
        {
            for (int i = 0; i < Times.Count; ++i)
            {
                if (i > 0 && Times[i] <= Times[i - 1])
                {
                    return "dates are not in ascending order";
                }
                OHLC bar = Prices[i];
                if (!(bar.Open > 0 && bar.High > 0 && bar.Low > 0 && bar.Close > 0 && Values[i] >= 0))
                {
                    return string.Format("invalid price or value on {0:yyyy-MM-dd}", Times[i]);
                }
            }
            return null;
        }

        private static bool TryParseNumber(string text, out double value)
        {
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }
    }
}
