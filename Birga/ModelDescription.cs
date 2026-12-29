using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Birga
{
    /// <summary>
    /// Explains in words what a model has learned: what it looks at and how days with signals differ from the others
    /// </summary>
    internal static class ModelDescription
    {
        private const int ShownFeatures = 12;

        private enum Unit { Percent, Times, LogTimes, Days, Number }

        private class Feature
        {
            public readonly string Group, Name;
            public readonly Unit Unit;

            public Feature(string group, string name, Unit unit)
            {
                Group = group;
                Name = name;
                Unit = unit;
            }

            public string Format(double value)
            {
                CultureInfo culture = CultureInfo.InvariantCulture;
                if (double.IsNaN(value)) return "unknown";
                switch (Unit)
                {
                    case Unit.Percent: return value.ToString("0.0%", culture);
                    case Unit.Times: return value.ToString("0.00", culture) + "x";
                    case Unit.LogTimes: return Math.Exp(value).ToString("0.00", culture) + "x";
                    case Unit.Days: return value.ToString("0", culture);
                    default: return value.ToString("0.00", culture);
                }
            }
        }

        // The same order as in FeatureBuilder.Build
        private static readonly Feature[] Features = CreateFeatures().ToArray();

        private static IEnumerable<Feature> CreateFeatures()
        {
            const string volatility = "How restless the price is", trend = "Trend and position of the price", day = "The last day and volume",
                past = "The same days 1-4 quarters ago", burst = "Recent bursts", reports = "Company reports";
            foreach (string period in new[] { "5 bars", "20 bars", "60 bars", "250 bars" })
                yield return new Feature(volatility, "Daily volatility, " + period, Unit.Percent);
            foreach (string period in new[] { "5 bars", "20 bars", "60 bars" })
                yield return new Feature(volatility, "Volatility of " + period + " against the usual one", Unit.Times);
            foreach (int period in FeatureBuilder.GrowthPeriods)
                yield return new Feature(trend, string.Format("Move in {0} bar(s) against recent volatility", period), Unit.Number);
            foreach (int period in FeatureBuilder.AveragePeriods)
                yield return new Feature(trend, string.Format("Distance from the {0}-bar average", period), Unit.Percent);
            foreach (int period in FeatureBuilder.RangePeriods)
            {
                yield return new Feature(trend, string.Format("Distance from the {0}-bar high", period), Unit.Percent);
                yield return new Feature(trend, string.Format("Distance from the {0}-bar low", period), Unit.Percent);
            }
            yield return new Feature(day, "Volume against 20 bars", Unit.LogTimes);
            yield return new Feature(day, "Volume of 5 bars against 60 bars", Unit.LogTimes);
            yield return new Feature(day, "Range of the day against usual volatility", Unit.Times);
            yield return new Feature(day, "Close within the range of the day, 1 is the high", Unit.Number);
            yield return new Feature(day, "Gap at the open against usual volatility", Unit.Number);
            foreach (int lag in FeatureBuilder.QuarterLags)
            {
                yield return new Feature(past, string.Format("Largest daily move {0} bars ago against usual", lag), Unit.Times);
                yield return new Feature(past, string.Format("Largest volume jump {0} bars ago", lag), Unit.LogTimes);
            }
            yield return new Feature(burst, "Largest daily move of the last 10 bars against usual", Unit.Times);
            yield return new Feature(burst, "Largest volume jump of the last 10 bars", Unit.LogTimes);
            yield return new Feature(burst, "Bars since the last burst (90 is long ago)", Unit.Days);
            yield return new Feature(reports, "Bars since the last report", Unit.Days);
            yield return new Feature(reports, "Days to the expected report (99 is not soon)", Unit.Days);
            yield return new Feature(reports, "Average reaction to past reports against usual", Unit.Times);
            yield return new Feature(reports, "Largest reaction to past reports against usual", Unit.Times);
            yield return new Feature(reports, "Reaction to the last report against usual", Unit.Times);
        }

        /// <param name="weights">how much each feature is used by the model</param>
        /// <param name="samples">bars the model has not seen</param>
        /// <param name="scores">probabilities for the samples</param>
        public static string Create(double[] weights, List<Sample> samples, float[] scores, float threshold, int charts, DateTime from, DateTime until, IEnumerable<string> results)
        {
            if (weights.Length != Features.Length)
            {
                throw new InvalidOperationException("Every feature needs a name.");
            }
            double total = Math.Max(weights.Sum(), double.Epsilon);
            List<Sample> signals = samples.Where((s, i) => scores[i] >= threshold).ToList();

            StringBuilder text = new StringBuilder();
            text.AppendLine("WHAT THE MODEL LOOKS FOR");
            text.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "A state of the chart after which the close often changes, up or down, at least {0} times more than usual in {1} bars.",
                TrainingData.UnusualSize, TrainingData.HorizonBars));
            text.AppendLine("It is not one figure on the chart: the model adds up 200 small decision trees. It does not know the direction.");
            text.AppendLine();
            text.AppendLine("BUILT FROM");
            text.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0} charts, {1:yyyy-MM-dd} to {2:yyyy-MM-dd}. Later data is used only for the test.", charts, from, until));
            foreach (string line in results)
            {
                text.AppendLine(line);
            }
            text.AppendLine();
            text.AppendLine("WHAT IT PAYS ATTENTION TO");
            foreach (var group in Features.Select((f, i) => new { f.Group, Weight = weights[i] / total }).GroupBy(f => f.Group)
                .Select(g => new { g.Key, Weight = g.Sum(f => f.Weight) }).OrderByDescending(g => g.Weight))
            {
                text.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0,5:0%}  {1}", group.Weight, group.Key));
            }
            text.AppendLine();
            text.AppendLine("THE LEARNED PATTERN");
            if (signals.Count == 0)
            {
                text.AppendLine("There are no signals in the test data, so there is nothing to compare.");
                return text.ToString();
            }
            text.AppendLine("The most used signs, with the middle value on days with a signal and on all days of the test:");
            text.AppendLine();
            const string row = "{0,5}  {1,-54}{2,10}{3,10}";
            text.AppendLine(string.Format(row, "Used", "Sign", "Signal", "All days"));
            foreach (int i in Enumerable.Range(0, weights.Length).OrderByDescending(i => weights[i]).Take(ShownFeatures).Where(i => weights[i] > 0))
            {
                text.AppendLine(string.Format(row, (weights[i] / total).ToString("0%", CultureInfo.InvariantCulture), Features[i].Name,
                    Features[i].Format(Median(signals, i)), Features[i].Format(Median(samples, i))));
            }
            text.AppendLine();
            text.AppendLine("Similar signs share their use, so a sign which is not in the list can still matter.");
            text.AppendLine("The model uses signs together: one of them alone does not make a signal.");
            return text.ToString();
        }

        private static double Median(List<Sample> samples, int feature)
        {
            float[] values = samples.Select(s => s.Features[feature]).Where(v => !float.IsNaN(v)).OrderBy(v => v).ToArray();
            return values.Length == 0 ? double.NaN : values[values.Length / 2];
        }
    }
}
