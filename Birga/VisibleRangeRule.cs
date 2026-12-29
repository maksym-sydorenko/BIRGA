using ScottPlot;
using System;

namespace Birga
{
    /// <summary>
    /// Fits the vertical scale to the visible bars: prices on top, volume in the bottom part of the chart
    /// </summary>
    internal class VisibleRangeRule : IAxisRule
    {
        private const double VolumeSpace = 0.30; // free space under the prices, as a part of the price range
        private const double TopSpace = 0.18; // for the legend
        private const double VolumeScale = 5; // the highest volume takes 1/5 of the chart

        private readonly double[] _dates;
        private readonly double[] _highs;
        private readonly double[] _lows;
        private readonly double[] _volumes;

        public VisibleRangeRule(double[] dates, double[] highs, double[] lows, double[] volumes)
        {
            _dates = dates;
            _highs = highs;
            _lows = lows;
            _volumes = volumes;
        }

        public void Apply(RenderPack rp, bool beforeLayout)
        {
            var axes = rp.Plot.Axes;
            double high = double.MinValue, low = double.MaxValue, volume = 0;
            for (int i = 0; i < _dates.Length; ++i)
            {
                if (_dates[i] < axes.Bottom.Min || _dates[i] > axes.Bottom.Max)
                {
                    continue;
                }
                high = Math.Max(high, _highs[i]);
                low = Math.Min(low, _lows[i]);
                volume = Math.Max(volume, _volumes[i]);
            }
            if (high < low)
            {
                return; // no bars are visible
            }
            double range = high > low ? high - low : Math.Max(Math.Abs(high) * 0.01, 0.01);
            axes.SetLimitsY(low - range * VolumeSpace, high + range * TopSpace, axes.Left);
            axes.SetLimitsY(0, Math.Max(volume, 1) * VolumeScale, axes.Right);
        }
    }
}
