using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Tensorflow;
using Tensorflow.Keras.Engine;
using Tensorflow.NumPy;
using static Tensorflow.Binding;
using static Tensorflow.KerasApi;

namespace Birga
{
    /// <summary>
    /// Model
    /// </summary>
    internal class Model
    {
        IModel _model;
        const int MaxEpochs = 30;
        const int Patience = 5; // stop when validation has not improved for so many epochs
        const int BatchSize = 256;
        const double SelectedPart = 0.10; // windows with the best scores are treated as detected
        const string FileName = "birga-model.bin";
        const string FileHeader = "BIRGA-CNN-1";

        /// <summary>
        /// Window size the model was trained for
        /// </summary>
        public int PointsCount { get; private set; }

        /// <summary>
        /// Score from which a window is treated as positive
        /// </summary>
        public float Threshold { get; private set; }

        private static IModel CreateModelCNN(int points_count)
        {
            var input = tf.keras.layers.Input(new Shape(points_count, TrainingData.FeaturesCount));
            var conv1D = tf.keras.layers.Conv1D(32, kernel_size: 3, activation: "relu").Apply(input);
            var maxPooling1D = tf.keras.layers.MaxPooling1D(pool_size: 2).Apply(conv1D);
            var flatten = tf.keras.layers.Flatten().Apply(maxPooling1D);
            var dense = tf.keras.layers.Dense(units: 50, activation: "relu").Apply(flatten);
            // Імовірність того, що вікно позитивне
            var output = tf.keras.layers.Dense(units: 1, activation: "sigmoid").Apply(dense);
            IModel model = tf.keras.Model(input, output);
            model.compile(tf.keras.optimizers.Adam(0.0005f), tf.keras.losses.BinaryCrossentropy(), new string[] { "accuracy" });
            return model;
        }

        public void CreateModelRNN(int points_count)
        {
            try
            {
                // Визначення параметрів моделі
                int timeSteps = points_count; // Кількість часових кроків
                int features = 6;

                // Створення моделі LSTM
                var input = tf.keras.layers.Input(new Shape(timeSteps, features));
                var lstm1 = keras.layers.LSTM(50, return_sequences: true).Apply(input);
                var lstm2 = keras.layers.LSTM(50, return_sequences: false).Apply(lstm1);
                var dense = keras.layers.Dense(units: 25).Apply(lstm2);
                var output = keras.layers.Dense(units: 1).Apply(dense);
                _model = tf.keras.Model(input, output);
                _model.summary();

                // Компіляція моделі
                _model.compile(tf.keras.optimizers.Adam(), tf.keras.losses.MeanSquaredError());
                _model.summary();
            }
            catch
            {
            }
        }

        /// <summary>
        /// Train a new model. The current one is replaced only when training succeeds
        /// </summary>
        /// <param name="charts">charts to take windows from</param>
        /// <param name="pointsCount">window size</param>
        /// <param name="log">called on the caller's thread</param>
        /// <param name="onProgress">progress in percent, called on the caller's thread</param>
        public void ModelTrain(IList<ChartData> charts, int pointsCount, Action<string> log, Action<int> onProgress)
        {
            TrainingData data = TrainingData.Build(charts, pointsCount);
            log(string.Format("Positive window: close grows by {0:P0} or more in {1} bars. Window: {2} bars",
                TrainingData.TargetGrowth, TrainingData.HorizonBars, pointsCount));
            LogSet(log, "Train", data.Train);
            LogSet(log, string.Format("Validation from {0:yyyy-MM-dd}", data.ValidationStart), data.Validation);
            LogSet(log, string.Format("Test from {0:yyyy-MM-dd}", data.TestStart), data.Test);
            foreach (SampleSet set in new[] { data.Train, data.Validation, data.Test })
            {
                if (set.Positives == 0 || set.Positives == set.Count)
                {
                    throw new InvalidOperationException("Not enough data: every period needs both positive and negative windows. Load more charts.");
                }
            }

            IModel model = CreateModelCNN(pointsCount);
            NDArray trainX = np.array(data.Train.X);
            NDArray trainY = np.array(data.Train.Y);
            NDArray validationX = np.array(data.Validation.X);

            double bestAuc = double.MinValue;
            int bestEpoch = 0;
            List<float[]> bestWeights = null;
            for (int epoch = 1; epoch <= MaxEpochs && epoch - bestEpoch <= Patience; ++epoch)
            {
                model.fit(trainX, trainY, batch_size: BatchSize, epochs: 1, verbose: 0);
                double auc = Metrics.Auc(Predict(model, validationX), data.Validation.Y);
                if (double.IsNaN(auc))
                {
                    throw new InvalidOperationException("Training diverged.");
                }
                if (auc > bestAuc)
                {
                    bestAuc = auc;
                    bestEpoch = epoch;
                    bestWeights = GetWeights(model);
                }
                log(string.Format("Epoch {0}: validation AUC {1:F3}", epoch, auc));
                onProgress(epoch * 100 / MaxEpochs);
            }
            SetWeights(model, bestWeights);

            float threshold = Metrics.TopThreshold(Predict(model, validationX), SelectedPart);
            float volatilityThreshold = Metrics.TopThreshold(data.Validation.Volatility, SelectedPart);
            float[] testScores = Predict(model, np.array(data.Test.X));
            log(string.Format("Best epoch: {0}. Results on test data the model has not seen:", bestEpoch));
            log(string.Format("  any window: {0:P1} positive", (double)data.Test.Positives / data.Test.Count));
            LogResult(log, "model", testScores, data.Test, threshold);
            LogResult(log, "volatility only", data.Test.Volatility, data.Test, volatilityThreshold);

            _model = model;
            PointsCount = pointsCount;
            Threshold = threshold;
            onProgress(100);
        }

        private static void LogSet(Action<string> log, string name, SampleSet set)
        {
            log(string.Format("{0}: {1} windows, {2} positive", name, set.Count, set.Positives));
        }

        private static void LogResult(Action<string> log, string name, float[] scores, SampleSet set, float threshold)
        {
            int selected;
            double precision = Metrics.Precision(scores, set.Y, threshold, out selected);
            log(string.Format("  {0}: AUC {1:F3}, selected {2} windows, {3:P1} of them positive",
                name, Metrics.Auc(scores, set.Y), selected, precision));
        }

        /// <summary>
        /// Scores of windows, from 0 to 1
        /// </summary>
        public float[] Predict(float[,,] windows)
        {
            if (_model == null)
            {
                throw new InvalidOperationException("There is no model. Load or train a model first.");
            }
            return Predict(_model, np.array(windows));
        }

        private static float[] Predict(IModel model, NDArray windows)
        {
            Tensor scores = model.predict(windows, batch_size: 1024);
            return scores.numpy().ToArray<float>();
        }

        private static List<float[]> GetWeights(IModel model)
        {
            return model.TrainableWeights.Select(w => w.numpy().ToArray<float>()).ToList();
        }

        private static void SetWeights(IModel model, List<float[]> weights)
        {
            var variables = model.TrainableWeights;
            if (variables.Count != weights.Count
                || variables.Where((v, i) => v.shape.size != weights[i].Length).Any())
            {
                throw new InvalidDataException("Weights do not match the model.");
            }
            for (int i = 0; i < weights.Count; ++i)
            {
                variables[i].assign(np.array(weights[i]).reshape(variables[i].shape));
            }
        }

        #region Load/Save
        public void ModelSave(string path)
        {
            if (_model == null)
            {
                throw new InvalidOperationException("There is no model to save. Load or train a model first.");
            }
            // TensorFlow.NET 0.150 fails to save and restore Keras models, so weights are stored in our own file
            using (BinaryWriter writer = new BinaryWriter(File.Create(Path.Combine(path, FileName))))
            {
                List<float[]> weights = GetWeights(_model);
                writer.Write(FileHeader);
                writer.Write(PointsCount);
                writer.Write(Threshold);
                writer.Write(weights.Count);
                foreach (float[] values in weights)
                {
                    writer.Write(values.Length);
                    foreach (float value in values)
                    {
                        writer.Write(value);
                    }
                }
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
                    throw new InvalidDataException("Unknown model file format.");
                }
                int pointsCount = reader.ReadInt32();
                float threshold = reader.ReadSingle();
                List<float[]> weights = new List<float[]>();
                int count = reader.ReadInt32();
                for (int i = 0; i < count; ++i)
                {
                    float[] values = new float[reader.ReadInt32()];
                    for (int j = 0; j < values.Length; ++j)
                    {
                        values[j] = reader.ReadSingle();
                    }
                    weights.Add(values);
                }

                IModel model = CreateModelCNN(pointsCount);
                SetWeights(model, weights);
                _model = model;
                PointsCount = pointsCount;
                Threshold = threshold;
            }
        }
        #endregion

    }
}
