using System;
using System.Collections.Generic;
using System.Linq;

namespace Birga
{
    /// <summary>
    /// Windows with labels, ready for training
    /// </summary>
    internal class SampleSet
    {
        public float[,,] X;
        public float[,] Y;
        /// <summary>
        /// Volatility of each window: a trivial score to compare the model with
        /// </summary>
        public float[] Volatility;

        public int Count { get { return Y.GetLength(0); } }

        public int Positives { get { return Y.Cast<float>().Count(y => y > 0.5f); } }
    }

    /// <summary>
    /// Builds train/validation/test sets from charts.
    /// A window is positive when the close HorizonBars after its last bar is higher by at least TargetGrowth.
    /// </summary>
    internal class TrainingData
    {
        public const int HorizonBars = 10;
        public const double TargetGrowth = 0.05;
        public const int FeaturesCount = 5;

        private const double TrainPart = 0.70;
        private const double ValidationPart = 0.15;

        private struct Sample
        {
            public ChartData Chart;
            public int LastBar;
        }

        public SampleSet Train;
        public SampleSet Validation;
        public SampleSet Test;
        public DateTime ValidationStart;
        public DateTime TestStart;

        public static TrainingData Build(IList<ChartData> charts, int pointsCount)
        {
            List<DateTime> dates = charts.SelectMany(c => c.Times).Distinct().OrderBy(d => d).ToList();
            if (dates.Count == 0)
            {
                throw new InvalidOperationException("There are no bars in the charts.");
            }

            TrainingData result = new TrainingData();
            result.ValidationStart = dates[(int)(dates.Count * TrainPart)];
            result.TestStart = dates[(int)(dates.Count * (TrainPart + ValidationPart))];

            List<Sample> train = new List<Sample>();
            List<Sample> validation = new List<Sample>();
            List<Sample> test = new List<Sample>();
            foreach (ChartData chart in charts)
            {
                for (int last = pointsCount - 1; last + HorizonBars < chart.Times.Count; ++last)
                {
                    if (!IsValid(chart, last, pointsCount))
                    {
                        continue;
                    }
                    Sample sample = new Sample { Chart = chart, LastBar = last };
                    DateTime windowEnd = chart.Times[last];
                    DateTime labelDate = chart.Times[last + HorizonBars];
                    // Windows whose label falls into the next period are dropped, otherwise the future leaks into training
                    if (windowEnd >= result.TestStart) test.Add(sample);
                    else if (windowEnd >= result.ValidationStart) { if (labelDate < result.TestStart) validation.Add(sample); }
                    else if (labelDate < result.ValidationStart) train.Add(sample);
                }
            }

            Shuffle(train);
            result.Train = ToSet(train, pointsCount);
            result.Validation = ToSet(validation, pointsCount);
            result.Test = ToSet(test, pointsCount);
            return result;
        }

        /// <summary>
        /// Fill features of one window. Prices are relative to the last close, value to its window average
        /// </summary>
        public static void FillFeatures(ChartData chart, int lastBar, int pointsCount, float[,,] target, int index)
        {
            const double priceScale = 10; // typical moves are a few percent, bring them closer to 1
            int first = lastBar - pointsCount + 1;
            double lastClose = chart.Prices[lastBar].Close;
            double averageValue = 0;
            for (int i = first; i <= lastBar; ++i)
            {
                averageValue += chart.Values[i] / pointsCount;
            }
            for (int i = 0; i < pointsCount; ++i)
            {
                var bar = chart.Prices[first + i];
                target[index, i, 0] = (float)(Math.Log(bar.Open / lastClose) * priceScale);
                target[index, i, 1] = (float)(Math.Log(bar.High / lastClose) * priceScale);
                target[index, i, 2] = (float)(Math.Log(bar.Low / lastClose) * priceScale);
                target[index, i, 3] = (float)(Math.Log(bar.Close / lastClose) * priceScale);
                target[index, i, 4] = (float)Math.Log((chart.Values[first + i] + 1) / (averageValue + 1));
            }
        }

        private static bool IsValid(ChartData chart, int lastBar, int pointsCount)
        {
            for (int i = lastBar - pointsCount + 1; i <= lastBar; ++i)
            {
                var bar = chart.Prices[i];
                if (!(bar.Open > 0 && bar.High > 0 && bar.Low > 0 && bar.Close > 0 && chart.Values[i] >= 0))
                {
                    return false;
                }
            }
            return true;
        }

        private static SampleSet ToSet(List<Sample> samples, int pointsCount)
        {
            SampleSet set = new SampleSet
            {
                X = new float[samples.Count, pointsCount, FeaturesCount],
                Y = new float[samples.Count, 1],
                Volatility = new float[samples.Count]
            };
            for (int i = 0; i < samples.Count; ++i)
            {
                ChartData chart = samples[i].Chart;
                int last = samples[i].LastBar;
                FillFeatures(chart, last, pointsCount, set.X, i);
                double growth = chart.Prices[last + HorizonBars].Close / chart.Prices[last].Close - 1;
                set.Y[i, 0] = growth >= TargetGrowth ? 1 : 0;

                double sum = 0;
                for (int bar = last - pointsCount + 2; bar <= last; ++bar)
                {
                    double change = Math.Log(chart.Prices[bar].Close / chart.Prices[bar - 1].Close);
                    sum += change * change;
                }
                set.Volatility[i] = (float)Math.Sqrt(sum / (pointsCount - 1));
            }
            return set;
        }

        private static void Shuffle(List<Sample> samples)
        {
            Random random = new Random(1);
            for (int i = samples.Count - 1; i > 0; --i)
            {
                int j = random.Next(i + 1);
                Sample tmp = samples[i];
                samples[i] = samples[j];
                samples[j] = tmp;
            }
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
        public static double Auc(float[] scores, float[,] labels)
        {
            int[] order = Enumerable.Range(0, scores.Length).OrderBy(i => scores[i]).ToArray();
            double rankSum = 0, positives = 0;
            for (int i = 0; i < order.Length;)
            {
                int end = i;
                while (end < order.Length && scores[order[end]] == scores[order[i]]) ++end;
                double rank = (i + 1 + end) / 2.0; // average rank of equal scores
                for (; i < end; ++i)
                {
                    if (labels[order[i], 0] > 0.5f) { rankSum += rank; ++positives; }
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

        /// <summary>
        /// Share of positives among samples at or above the threshold
        /// </summary>
        public static double Precision(float[] scores, float[,] labels, float threshold, out int selected)
        {
            selected = 0;
            int hits = 0;
            for (int i = 0; i < scores.Length; ++i)
            {
                if (scores[i] < threshold) continue;
                ++selected;
                if (labels[i, 0] > 0.5f) ++hits;
            }
            return selected == 0 ? double.NaN : (double)hits / selected;
        }
    }
}
