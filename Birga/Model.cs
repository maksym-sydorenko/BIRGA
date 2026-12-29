using Microsoft.ML;
using Microsoft.ML.Calibrators;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers.LightGbm;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Birga
{
    /// <summary>
    /// Estimates how likely a move unusual for the stock is after a bar. It does not know the direction of the move
    /// </summary>
    internal class Model
    {
        private const double SelectedPart = 0.10; // bars with the best scores are treated as signals
        private const string FileName = "birga-scanner.bin";
        private const string DescriptionName = "birga-scanner.txt";
        private const string FileHeader = "BIRGA-LGBM-3";

        private class Row
        {
            [VectorType(FeatureBuilder.FeaturesCount)]
            public float[] Features { get; set; }
            public bool Label { get; set; }
        }

        private class Prediction
        {
            public float Probability { get; set; }
        }

        private readonly MLContext _context = new MLContext(seed: 1);
        private ITransformer _model;

        public Model()
        {
            // Needed to load a saved model
            _context.ComponentCatalog.RegisterAssembly(typeof(LightGbmBinaryTrainer).Assembly);
        }

        public bool IsReady { get { return _model != null; } }

        /// <summary>
        /// Probability from which a bar is treated as a signal
        /// </summary>
        public float Threshold { get; private set; }

        /// <summary>
        /// Share of bars followed by an unusual move
        /// </summary>
        public float UsualProbability { get; private set; }

        /// <summary>
        /// Bars before this date were used to build the model, so its signals there look better than they are
        /// </summary>
        public DateTime SeenUntil { get; private set; }

        /// <summary>
        /// What the model has learned, in words. Empty when it is unknown
        /// </summary>
        public string Description { get; private set; } = "";

        public void Clear()
        {
            _model = null;
            Description = "";
        }

        /// <summary>
        /// Train a new model. The current one is replaced only when training succeeds
        /// </summary>
        /// <param name="charts">charts to learn from</param>
        /// <param name="log">called on the caller's thread</param>
        public void ModelTrain(IList<ChartData> charts, Action<string> log)
        {
            TrainingData data = TrainingData.Build(charts);
            log(string.Format("Unusual move: in {0} bars the close changes {1} times more than usual for the stock, up or down",
                TrainingData.HorizonBars, TrainingData.UnusualSize));
            LogSet(log, "Train", data.Train);
            LogSet(log, string.Format("Validation from {0:yyyy-MM-dd}", data.ValidationStart), data.Validation);
            LogSet(log, string.Format("Test from {0:yyyy-MM-dd}", data.TestStart), data.Test);
            foreach (List<Sample> set in new[] { data.Train, data.Validation, data.Test })
            {
                int positives = set.Count(s => s.IsUnusualMove);
                if (positives == 0 || positives == set.Count)
                {
                    throw new InvalidOperationException("Not enough data: every period needs bars with and without unusual moves. Load more charts.");
                }
            }

            var options = new LightGbmBinaryTrainer.Options
            {
                NumberOfIterations = 200,
                LearningRate = 0.03,
                NumberOfLeaves = 15,
                MinimumExampleCountPerLeaf = 200,
                Seed = 1,
                NumberOfThreads = Math.Max(1, Environment.ProcessorCount / 2), // keep the computer responsive
                Booster = new GradientBooster.Options { SubsampleFraction = 0.7, SubsampleFrequency = 1, FeatureFraction = 0.7 }
            };
            IDataView rows = _context.Data.LoadFromEnumerable(
                data.Train.Select(s => new Row { Features = s.Features, Label = s.IsUnusualMove }));
            var model = _context.BinaryClassification.Trainers.LightGbm(options).Fit(_context.Data.Cache(rows));

            float threshold = Metrics.TopThreshold(Predict(model, data.Validation.Select(s => s.Features)), SelectedPart);
            float volatilityThreshold = Metrics.TopThreshold(data.Validation.Select(s => s.RelativeVolatility).ToArray(), SelectedPart);
            List<string> results = new List<string>();
            Action<string> logResult = line => { results.Add(line); log(line); };
            float[] testScores = Predict(model, data.Test.Select(s => s.Features));
            logResult("Results on test data the model has not seen:");
            LogResult(logResult, "all bars", data.Test, null, 0);
            LogResult(logResult, "model", data.Test, testScores, threshold);
            LogResult(logResult, "volatility rule", data.Test, data.Test.Select(s => s.RelativeVolatility).ToArray(), volatilityThreshold);

            VBuffer<float> weights = default(VBuffer<float>);
            model.Model.SubModel.GetFeatureWeights(ref weights);
            Description = ModelDescription.Create(weights.DenseValues().Select(w => (double)w).ToArray(), data.Test, testScores, threshold,
                charts.Count, charts.Where(c => c.Times.Count > 0).Min(c => c.Times[0]), data.TestStart, results);
            _model = model;
            Threshold = threshold;
            UsualProbability = (float)data.Validation.Count(s => s.IsUnusualMove) / data.Validation.Count;
            SeenUntil = data.TestStart;
        }

        private static void LogSet(Action<string> log, string name, List<Sample> set)
        {
            log(string.Format("{0}: {1} bars, {2} before unusual moves", name, set.Count, set.Count(s => s.IsUnusualMove)));
        }

        private static void LogResult(Action<string> log, string name, List<Sample> set, float[] scores, float threshold)
        {
            List<Sample> selected = set.Where((s, i) => scores == null || scores[i] >= threshold).ToList();
            string auc = scores == null ? "" : string.Format(CultureInfo.InvariantCulture, "AUC {0:F3}, ", Metrics.Auc(scores, set.Select(s => s.IsUnusualMove).ToArray()));
            if (selected.Count == 0)
            {
                log(string.Format("  {0}: {1}nothing is selected", name, auc));
                return;
            }
            log(string.Format(CultureInfo.InvariantCulture, "  {0}: {1}{2} bars, unusual move {3:0.0%} (up {4:0.0%}, down {5:0.0%})", name, auc, selected.Count,
                (double)selected.Count(s => s.IsUnusualMove) / selected.Count,
                (double)selected.Count(s => s.IsUnusualMove && s.Move > 0) / selected.Count,
                (double)selected.Count(s => s.IsUnusualMove && s.Move < 0) / selected.Count));
        }

        /// <summary>
        /// Probability of an unusual move after each bar, NaN where history is too short
        /// </summary>
        /// <param name="chart">chart</param>
        /// <param name="firstBar">bars before this one are not calculated</param>
        public float[] Score(ChartData chart, int firstBar = 0)
        {
            if (_model == null)
            {
                throw new InvalidOperationException("There is no model. Load or train a model first.");
            }
            float[] result = Enumerable.Repeat(float.NaN, chart.Times.Count).ToArray();
            FeatureBuilder builder = new FeatureBuilder(chart);
            int[] bars = Enumerable.Range(firstBar, result.Length - firstBar).Where(builder.CanBuild).ToArray();
            if (bars.Length > 0)
            {
                float[] scores = Predict(_model, bars.Select(builder.Build));
                for (int i = 0; i < bars.Length; ++i)
                {
                    result[bars[i]] = scores[i];
                }
            }
            return result;
        }

        private float[] Predict(ITransformer model, IEnumerable<float[]> features)
        {
            IDataView rows = _context.Data.LoadFromEnumerable(features.Select(f => new Row { Features = f }).ToList());
            return _context.Data.CreateEnumerable<Prediction>(model.Transform(rows), false).Select(p => p.Probability).ToArray();
        }

        #region Load/Save
        public void ModelSave(string path)
        {
            if (_model == null)
            {
                throw new InvalidOperationException("There is no model to save. Load or train a model first.");
            }
            using (MemoryStream stream = new MemoryStream())
            {
                DataViewSchema schema = _context.Data.LoadFromEnumerable(new Row[0]).Schema;
                _context.Model.Save(_model, schema, stream);
                string file = Path.Combine(path, FileName);
                string temporary = file + ".tmp";
                // Write to another file first, so a failure does not damage the existing model
                using (BinaryWriter writer = new BinaryWriter(File.Create(temporary)))
                {
                    writer.Write(FileHeader);
                    writer.Write(Threshold);
                    writer.Write(UsualProbability);
                    writer.Write(SeenUntil.Ticks);
                    writer.Write((int)stream.Length);
                    writer.Write(stream.ToArray());
                }
                File.Copy(temporary, file, true);
                File.Delete(temporary);
                File.WriteAllText(Path.Combine(path, DescriptionName), Description);
            }
        }

        public void ModelLoad(string path)
        {
            string file = Path.Combine(path, FileName);
            if (!File.Exists(file))
            {
                throw new FileNotFoundException(string.Format("There is no {0} in the selected folder.", FileName));
            }
            using (BinaryReader reader = new BinaryReader(File.OpenRead(file)))
            {
                if (reader.ReadString() != FileHeader)
                {
                    throw new InvalidDataException("The model was made by another version of the program. Train a new one.");
                }
                float threshold = reader.ReadSingle();
                float usualProbability = reader.ReadSingle();
                DateTime seenUntil = new DateTime(reader.ReadInt64());
                byte[] content = reader.ReadBytes(reader.ReadInt32());

                DataViewSchema schema;
                _model = _context.Model.Load(new MemoryStream(content), out schema);
                Threshold = threshold;
                UsualProbability = usualProbability;
                SeenUntil = seenUntil;
                string description = Path.Combine(path, DescriptionName);
                Description = File.Exists(description) ? File.ReadAllText(description) : "";
            }
        }
        #endregion
    }
}
