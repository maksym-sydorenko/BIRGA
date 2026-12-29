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
        /// Bars needed before the first described one. Longer features are NaN until there is enough history
        /// </summary>
        public const int MinBars = 60;
        public const int FeaturesCount = 27;

        private static readonly int[] VolatilityPeriods = { 5, 20, 60, 250 };
        private static readonly int[] GrowthPeriods = { 1, 2, 5, 10, 20, 60, 120, 250 };
        private static readonly int[] AveragePeriods = { 10, 20, 50, 200 };
        private static readonly int[] RangePeriods = { 20, 60, 250 };

        private readonly double[] _open;
        private readonly double[] _high;
        private readonly double[] _low;
        private readonly double[] _close;
        private readonly double[] _value;

        public FeatureBuilder(ChartData chart)
        {
            _open = chart.Prices.Select(p => p.Open).ToArray();
            _high = chart.Prices.Select(p => p.High).ToArray();
            _low = chart.Prices.Select(p => p.Low).ToArray();
            _close = chart.Prices.Select(p => p.Close).ToArray();
            _value = chart.Values.ToArray();
        }

        public int Count { get { return _close.Length; } }

        /// <summary>
        /// Relative change of the close after the given number of bars
        /// </summary>
        public double FutureGrowth(int bar, int bars)
        {
            return _close[bar + bars] / _close[bar] - 1;
        }

        public float[] Build(int bar)
        {
            List<double> result = new List<double>(FeaturesCount);
            double close = _close[bar];

            foreach (int period in VolatilityPeriods)
            {
                result.Add(Volatility(bar, period));
            }
            double volatility = Volatility(bar, 20);
            foreach (int period in GrowthPeriods)
            {
                result.Add(bar >= period
                    ? Math.Log(close / _close[bar - period]) / (volatility * Math.Sqrt(period))
                    : double.NaN);
            }
            foreach (int period in AveragePeriods)
            {
                result.Add(close / Average(_close, bar, period) - 1);
            }
            foreach (int period in RangePeriods)
            {
                double highest = double.NaN, lowest = double.NaN;
                if (bar >= period)
                {
                    highest = double.MinValue;
                    lowest = double.MaxValue;
                    for (int i = bar - period + 1; i <= bar; ++i)
                    {
                        highest = Math.Max(highest, _high[i]);
                        lowest = Math.Min(lowest, _low[i]);
                    }
                }
                result.Add(close / highest - 1);
                result.Add(close / lowest - 1);
            }
            result.Add(Math.Log((_value[bar] + 1) / (Average(_value, bar, 20) + 1)));
            result.Add(Math.Log((Average(_value, bar, 5) + 1) / (Average(_value, bar, 60) + 1)));
            result.Add((_high[bar] - _low[bar]) / close);
            result.Add((close - _low[bar]) / (_high[bar] - _low[bar]));
            result.Add(Math.Log(_open[bar] / _close[bar - 1]));

            // NaN means "unknown" for LightGBM
            return result.Select(v => double.IsInfinity(v) ? float.NaN : (float)v).ToArray();
        }

        public double Volatility(int bar, int period)
        {
            if (bar < period) return double.NaN;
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
            if (bar < period - 1) return double.NaN;
            double sum = 0;
            for (int i = bar - period + 1; i <= bar; ++i)
            {
                sum += values[i];
            }
            return sum / period;
        }
    }

    /// <summary>
    /// One bar with features and the known future
    /// </summary>
    internal class Sample
    {
        public float[] Features;
        public double Growth;
        /// <summary>
        /// A trivial score to compare the model with
        /// </summary>
        public float Volatility;

        public bool IsStrongMove { get { return Math.Abs(Growth) >= TrainingData.StrongMove; } }
    }

    /// <summary>
    /// Builds train/validation/test sets from charts, split by date.
    /// The target is a strong move: the close HorizonBars later differs by at least StrongMove, up or down.
    /// </summary>
    internal class TrainingData
    {
        public const int HorizonBars = 10;
        public const double StrongMove = 0.05;

        private const double TrainPart = 0.70;
        private const double ValidationPart = 0.15;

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
                    if (target != null)
                    {
                        target.Add(new Sample
                        {
                            Features = builder.Build(bar),
                            Growth = builder.FutureGrowth(bar, HorizonBars),
                            Volatility = (float)builder.Volatility(bar, 20)
                        });
                    }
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
