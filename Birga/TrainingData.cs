using System;
using System.Collections.Generic;
using System.Linq;

namespace Birga
{
    /// <summary>
    /// Describes the state of a chart at one bar using only this bar and the ones before it
    /// </summary>
    internal class FeatureBuilder
    {
        /// <summary>
        /// Bars needed before the first described one: a year, 10 bars and 50 bars of average volume
        /// </summary>
        public const int MinBars = 310;
        public const int FeaturesCount = 46;

        private const int YearBars = 250;
        private const int AverageVolumeBars = 50;

        private static readonly int[] GrowthPeriods = { 1, 2, 5, 10, 20, 60, 120, 250 };
        private static readonly int[] AveragePeriods = { 10, 20, 50, 200 };
        private static readonly int[] RangePeriods = { 20, 60, 250 };
        // Quarters in bars. Companies report every quarter, so what happened then may repeat soon
        private static readonly int[] QuarterLags = { 63, 126, 189, 252 };

        private const int DaysBetweenYears = 364; // the same day of the week a year later
        private const int MinBarsBetweenReports = 20; // closer filings are about the same report
        private const int NoReportSoon = 99;

        private readonly List<DateTime> _dates;
        private readonly List<int> _reportBars = new List<int>(); // the first bars which could react to reports
        private readonly double[] _open;
        private readonly double[] _high;
        private readonly double[] _low;
        private readonly double[] _close;
        private readonly double[] _volume;
        private readonly double[] _change; // absolute change of the close
        private readonly double[] _volumeJump; // volume relative to the average before the bar

        public FeatureBuilder(ChartData chart)
        {
            _dates = chart.Times;
            _open = chart.Prices.Select(p => p.Open).ToArray();
            _high = chart.Prices.Select(p => p.High).ToArray();
            _low = chart.Prices.Select(p => p.Low).ToArray();
            _close = chart.Prices.Select(p => p.Close).ToArray();
            _volume = chart.Values.ToArray();
            _change = new double[_close.Length];
            _volumeJump = new double[_close.Length];
            for (int i = AverageVolumeBars; i < _close.Length; ++i)
            {
                _change[i] = Math.Abs(Math.Log(_close[i] / _close[i - 1]));
                _volumeJump[i] = Math.Log((_volume[i] + 1) / (Average(_volume, i - 1, AverageVolumeBars) + 1));
            }
            foreach (Report report in chart.Reports.OrderBy(r => r.Date))
            {
                int bar = _dates.BinarySearch(report.Date);
                bar = bar < 0 ? ~bar : report.IsAfterClose ? bar + 1 : bar;
                if (bar > 0 && bar < _close.Length
                    && (_reportBars.Count == 0 || bar - _reportBars[_reportBars.Count - 1] >= MinBarsBetweenReports))
                {
                    _reportBars.Add(bar);
                }
            }
        }

        /// <summary>
        /// Bars which reacted to reports
        /// </summary>
        public IReadOnlyList<int> ReportBars { get { return _reportBars; } }

        /// <summary>
        /// Next report expected from the ones known at the bar: companies usually report on the same week every year
        /// </summary>
        public DateTime? ExpectedReport(int bar)
        {
            const int maxDelayDays = 5; // the report may be a little late
            int last = LastReport(bar);
            for (int i = Math.Max(0, last - 5); i <= last; ++i)
            {
                DateTime expected = _dates[_reportBars[i]].AddDays(DaysBetweenYears);
                if ((expected - _dates[bar]).TotalDays >= -maxDelayDays)
                {
                    return expected;
                }
            }
            return null;
        }

        /// <summary>
        /// Index of the last report known at the bar, or -1
        /// </summary>
        private int LastReport(int bar)
        {
            int index = _reportBars.BinarySearch(bar);
            return index >= 0 ? index : ~index - 1;
        }

        public int Count { get { return _close.Length; } }

        /// <summary>
        /// False when history is too short or the price does not move
        /// </summary>
        public bool CanBuild(int bar)
        {
            return bar >= MinBars && Volatility(bar, 20) > 0;
        }

        /// <summary>
        /// Relative change of the close, up or down, which is unusual for this chart
        /// </summary>
        public double UnusualMove(int bar)
        {
            return Math.Exp(TrainingData.UnusualSize * Volatility(bar, YearBars) * Math.Sqrt(TrainingData.HorizonBars)) - 1;
        }

        /// <summary>
        /// Future change of the close relative to the one usual for this chart, 1 is usual
        /// </summary>
        public double FutureMove(int bar)
        {
            return Math.Log(_close[bar + TrainingData.HorizonBars] / _close[bar])
                / (Volatility(bar, YearBars) * Math.Sqrt(TrainingData.HorizonBars));
        }

        /// <summary>
        /// Recent volatility relative to the usual one: a trivial score to compare the model with
        /// </summary>
        public double RelativeVolatility(int bar)
        {
            return Volatility(bar, 20) / Volatility(bar, YearBars);
        }

        public float[] Build(int bar)
        {
            List<double> result = new List<double>(FeaturesCount);
            double close = _close[bar];
            double usual = Volatility(bar, YearBars);
            double week = Volatility(bar, 5), month = Volatility(bar, 20), quarter = Volatility(bar, 60);
            result.AddRange(new[] { week, month, quarter, usual, week / usual, month / usual, quarter / usual });

            foreach (int period in GrowthPeriods)
            {
                result.Add(Math.Log(close / _close[bar - period]) / (month * Math.Sqrt(period)));
            }
            foreach (int period in AveragePeriods)
            {
                result.Add(close / Average(_close, bar, period) - 1);
            }
            foreach (int period in RangePeriods)
            {
                result.Add(close / Highest(_high, bar - period + 1, period) - 1);
                double lowest = double.MaxValue;
                for (int i = bar - period + 1; i <= bar; ++i)
                {
                    lowest = Math.Min(lowest, _low[i]);
                }
                result.Add(close / lowest - 1);
            }
            result.Add(Math.Log((_volume[bar] + 1) / (Average(_volume, bar, 20) + 1)));
            result.Add(Math.Log((Average(_volume, bar, 5) + 1) / (Average(_volume, bar, 60) + 1)));
            result.Add((_high[bar] - _low[bar]) / close / usual);
            result.Add((close - _low[bar]) / (_high[bar] - _low[bar]));
            result.Add(Math.Log(_open[bar] / _close[bar - 1]) / usual);

            // The same 10 bars some quarters ago
            foreach (int lag in QuarterLags)
            {
                result.Add(Highest(_change, bar + 1 - lag, TrainingData.HorizonBars) / usual);
                result.Add(Highest(_volumeJump, bar + 1 - lag, TrainingData.HorizonBars));
            }
            // The last 10 bars and the time since the last burst
            result.Add(Highest(_change, bar - 9, 10) / usual);
            result.Add(Highest(_volumeJump, bar - 9, 10));
            int sinceBurst = 0;
            while (sinceBurst < 90 && !(_volumeJump[bar - sinceBurst] > 0.6 && _change[bar - sinceBurst] > 2 * usual))
            {
                ++sinceBurst;
            }
            result.Add(sinceBurst);
            AddReportFeatures(result, bar, usual);

            // NaN means "unknown" for LightGBM
            return result.Select(v => double.IsInfinity(v) ? float.NaN : (float)v).ToArray();
        }

        /// <summary>
        /// Time from the last report and to the next one, and how strongly the price reacted before
        /// </summary>
        private void AddReportFeatures(List<double> result, int bar, double usual)
        {
            const int reactionsCount = 8;
            int last = LastReport(bar);
            if (last < 0)
            {
                result.AddRange(new[] { double.NaN, NoReportSoon, double.NaN, double.NaN, double.NaN });
                return;
            }
            double[] reactions = _reportBars.Take(last + 1).Skip(Math.Max(0, last + 1 - reactionsCount))
                .Select(i => Math.Abs(Math.Log(_close[i] / _close[i - 1])) / usual).ToArray();
            DateTime? expected = ExpectedReport(bar);
            result.Add(bar - _reportBars[last]);
            result.Add(expected == null ? NoReportSoon : Math.Min(NoReportSoon, (expected.Value - _dates[bar]).TotalDays));
            result.Add(reactions.Average());
            result.Add(reactions.Max());
            result.Add(reactions[reactions.Length - 1]);
        }

        private double Volatility(int bar, int period)
        {
            double sum = 0;
            for (int i = bar - period + 1; i <= bar; ++i)
            {
                double change = Math.Log(_close[i] / _close[i - 1]);
                sum += change * change;
            }
            return Math.Sqrt(sum / period);
        }

        private static double Average(double[] values, int bar, int period)
        {
            double sum = 0;
            for (int i = bar - period + 1; i <= bar; ++i)
            {
                sum += values[i];
            }
            return sum / period;
        }

        private static double Highest(double[] values, int first, int count)
        {
            double result = double.MinValue;
            for (int i = first; i < first + count; ++i)
            {
                result = Math.Max(result, values[i]);
            }
            return result;
        }
    }

    /// <summary>
    /// One bar with features and the known future
    /// </summary>
    internal class Sample
    {
        public float[] Features;
        /// <summary>
        /// Future move relative to the usual one, negative when the price falls
        /// </summary>
        public double Move;
        /// <summary>
        /// A trivial score to compare the model with
        /// </summary>
        public float RelativeVolatility;

        public bool IsUnusualMove { get { return Math.Abs(Move) >= TrainingData.UnusualSize; } }
    }

    /// <summary>
    /// Builds train/validation/test sets from charts, split by date.
    /// The target is an unusual move: in HorizonBars the close changes, up or down,
    /// at least UnusualSize times more than it usually did during the last year.
    /// </summary>
    internal class TrainingData
    {
        public const int HorizonBars = 10;
        public const double UnusualSize = 1.5;

        private const double TrainPart = 0.70;
        private const double ValidationPart = 0.15;
        private const int TrainStep = 3; // neighbour bars are almost the same, so a part of them is enough

        public readonly List<Sample> Train = new List<Sample>();
        public readonly List<Sample> Validation = new List<Sample>();
        public readonly List<Sample> Test = new List<Sample>();
        public DateTime ValidationStart;
        public DateTime TestStart;

        public static TrainingData Build(IList<ChartData> charts)
        {
            List<DateTime> dates = charts.SelectMany(c => c.Times).Distinct().OrderBy(d => d).ToList();
            if (dates.Count == 0)
            {
                throw new InvalidOperationException("There are no bars in the charts.");
            }

            TrainingData result = new TrainingData();
            result.ValidationStart = dates[(int)(dates.Count * TrainPart)];
            result.TestStart = dates[(int)(dates.Count * (TrainPart + ValidationPart))];

            foreach (ChartData chart in charts)
            {
                FeatureBuilder builder = new FeatureBuilder(chart);
                for (int bar = FeatureBuilder.MinBars; bar + HorizonBars < builder.Count; ++bar)
                {
                    DateTime date = chart.Times[bar];
                    DateTime labelDate = chart.Times[bar + HorizonBars];
                    // Bars whose label falls into the next period are dropped, otherwise the future leaks into training
                    List<Sample> target =
                        date >= result.TestStart ? result.Test
                        : date >= result.ValidationStart ? (labelDate < result.TestStart ? result.Validation : null)
                        : (labelDate < result.ValidationStart ? result.Train : null);
                    if (target == null || (target == result.Train && bar % TrainStep != 0) || !builder.CanBuild(bar))
                    {
                        continue;
                    }
                    target.Add(new Sample
                    {
                        Features = builder.Build(bar),
                        Move = builder.FutureMove(bar),
                        RelativeVolatility = (float)builder.RelativeVolatility(bar)
                    });
                }
            }
            return result;
        }
    }

    /// <summary>
    /// Quality of scores against labels
    /// </summary>
    internal static class Metrics
    {
        /// <summary>
        /// Probability that a random positive is scored above a random negative: 0.5 is guessing, 1 is perfect
        /// </summary>
        public static double Auc(float[] scores, bool[] labels)
        {
            int[] order = Enumerable.Range(0, scores.Length).ToArray();
            Array.Sort((float[])scores.Clone(), order);
            double rankSum = 0, positives = 0;
            for (int i = 0; i < order.Length;)
            {
                int end = i;
                while (end < order.Length && scores[order[end]] == scores[order[i]]) ++end;
                double rank = (i + 1 + end) / 2.0; // average rank of equal scores
                for (; i < end; ++i)
                {
                    if (labels[order[i]]) { rankSum += rank; ++positives; }
                }
            }
            double negatives = scores.Length - positives;
            if (positives == 0 || negatives == 0) return double.NaN;
            return (rankSum - positives * (positives + 1) / 2) / (positives * negatives);
        }

        /// <summary>
        /// Score that only the given part of samples exceeds
        /// </summary>
        public static float TopThreshold(float[] scores, double part)
        {
            float[] sorted = scores.OrderByDescending(s => s).ToArray();
            return sorted[Math.Min(sorted.Length - 1, (int)(sorted.Length * part))];
        }
    }
}
