using System;
using System.Collections.Generic;
using System.Linq;

namespace Birga
{
    /// <summary>
    /// How the price of one stock moved after its past reports. It is history and does not predict the direction
    /// </summary>
    internal class ReportHistory
    {
        public const int MaxReports = 12; // about 3 years

        private readonly ChartData _chart;
        private readonly HashSet<int> _reportBars;
        private readonly int[] _lastBars;

        public ReportHistory(ChartData chart)
        {
            _chart = chart;
            IReadOnlyList<int> bars = new FeatureBuilder(chart).ReportBars;
            _reportBars = new HashSet<int>(bars);
            _lastBars = bars.Skip(Math.Max(0, bars.Count - MaxReports)).ToArray();
        }

        /// <summary>
        /// Change of the close in the first day which could react to a report, null when the bar is another day
        /// </summary>
        public double? Reaction(int bar)
        {
            return _reportBars.Contains(bar) ? Move(bar, 1) : null;
        }

        /// <summary>
        /// Two lines of text: moves in one day and in the period of the signal
        /// </summary>
        public string Describe()
        {
            if (_lastBars.Length == 0)
            {
                return "Past reports: no dates for this stock\n ";
            }
            return string.Format("Past reports, day of reaction: {0}\nPast reports, {1} bars from it: {2}",
                Describe(1), TrainingData.HorizonBars, Describe(TrainingData.HorizonBars));
        }

        private string Describe(int days)
        {
            double[] moves = _lastBars.Select(bar => Move(bar, days)).Where(m => m != null).Select(m => m.Value).ToArray();
            if (moves.Length == 0)
            {
                return "no data yet";
            }
            double[] sizes = moves.Select(Math.Abs).OrderBy(m => m).ToArray();
            double middle = (sizes[(sizes.Length - 1) / 2] + sizes[sizes.Length / 2]) / 2;
            return string.Format("{0} up, {1} down, typical size {2:0.0%}, from {3} to {4}",
                moves.Count(m => m > 0), moves.Count(m => m < 0), middle, Format(moves.Min()), Format(moves.Max()));
        }

        public static string Format(double move)
        {
            return move.ToString("+0.0%;-0.0%;0.0%");
        }

        /// <summary>
        /// Change from the last close before the reaction, null when the period is not finished
        /// </summary>
        private double? Move(int bar, int days)
        {
            int last = bar + days - 1;
            return bar > 0 && last < _chart.Prices.Count ? _chart.Prices[last].Close / _chart.Prices[bar - 1].Close - 1 : (double?)null;
        }
    }
}
