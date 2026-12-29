using ScottPlot;
using ScottPlot.Plottables;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Birga
{
    /// <summary>
    /// Main form
    /// </summary>
    public partial class MainForm : Form
    {
        private string _path = "";
        private volatile int _progress = 0;
        private FolderBrowserDialog _folderBrowserDialog =  new FolderBrowserDialog();
        private List<OHLC> _prices = null;
        private List<double> _values = null;
        private List<DateTime> _times = null;
        private string _selectedCompany = "";
        private Model _model = new Model();
        private ChartData _chart = null;
        private float[] _scores = null; // of the current chart, null when there are no signals to show
        private AxisSpanUnderMouse _spanBeingDragged = null;
        DataSelectForm _dataSelectForm = new DataSelectForm();
        ScottPlot.Plottables.Crosshair CH;
        ScottPlot.Plottables.HorizontalSpan HS;
        /// <summary>
        /// Constructor
        /// </summary>
        public MainForm()
        {
            InitializeComponent();
            using (Stream icon = typeof(MainForm).Assembly.GetManifestResourceStream("Birga.icon.ico"))
            {
                Icon = new System.Drawing.Icon(icon);
                _dataSelectForm.Icon = Icon;
            }
            _dataSelectForm.OnPointsCountChanged += _dataSelectForm_OnPointsCountChanged;
            pbLoadChart.Maximum = 100;
            pbLoadChart.Minimum = 0;

            CH = fpCharts.Plot.Add.Crosshair(0, 0);
            CH.TextColor = Colors.White;
            CH.TextBackgroundColor = CH.HorizontalLine.Color;

            HS = fpCharts.Plot.Add.HorizontalSpan(0, 0);
            HS.IsDraggable = true;
            HS.IsResizable = true;

            fpCharts.Menu?.Clear();

            fpCharts.Menu?.Add("Add Positive Template", (plot) => AddTemplate(true));

            fpCharts.Menu?.Add("Add Negative Template", (plot) => AddTemplate(false));

            fpCharts.Menu?.Add("Auto Scale", (plot) =>
            {
                plot.Axes.AutoScale();
                plot.PlotControl?.Refresh();
            });

            fpCharts.MouseMove += (s, e) =>
            {
                try
                {
                    Pixel mousePixel = new Pixel(e.X, e.Y);
                    Coordinates mouseCoordinates = fpCharts.Plot.GetCoordinates(mousePixel);
                    CH.Position = mouseCoordinates;
                    CH.VerticalLine.Text = $"{(DateTime.FromOADate(mouseCoordinates.X)).ToString("yyyy-MM-dd")}";
                    CH.HorizontalLine.IsVisible = false;

                    if (_spanBeingDragged != null)
                    {
                        Coordinates mouseNow = fpCharts.Plot.GetCoordinates(e.X, e.Y);
                        _spanBeingDragged.DragTo(mouseNow);
                    }
                    else
                    {
                        var spanUnderMouse = GetSpanUnderMouse(e.X, e.Y);
                        if (spanUnderMouse is null) Cursor = Cursors.Default;
                        else if (spanUnderMouse.IsMoving) Cursor = Cursors.SizeAll;
                    }
                    fpCharts.Refresh();
                }
                catch
                {
                }
            };

            fpCharts.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Right)
                {
                    return;
                }
                var span = GetSpanUnderMouse(e.X, e.Y);
                if (span != null)
                {
                    _spanBeingDragged = span;
                    fpCharts.UserInputProcessor.Disable();
                }
            };

            fpCharts.MouseUp += (s, e) =>
            {
                if (e.Button == MouseButtons.Right)
                {
                    return;
                }
                if (_spanBeingDragged != null)
                {
                    _spanBeingDragged = null;
                    SnapSpanToBars();
                    fpCharts.UserInputProcessor.Enable();
                }
                fpCharts.Refresh();
            };

        }

        private void _dataSelectForm_OnPointsCountChanged(object sender, int pointsCnt)
        {
            try
            {
                RenderChart();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void LoadCharts(string path)
        {
            string [] files = Directory.GetFiles(path);
            lbxCharts.Items.Clear();
            foreach (string file in files)
            {
                if (Path.GetExtension(file) == ".csv")
                {
                    long length = new System.IO.FileInfo(file).Length;
                    if (length > 1024 )
                    {
                        lbxCharts.Items.Add(Path.GetFileName(file));
                    }
                }
            }
        }

        #region UI events
        private void mainForm_Load(object sender, EventArgs e)
        {
            try
            {
                this.WindowState = FormWindowState.Maximized;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void btLoadCharts_Click(object sender, EventArgs e)
        {
            try
            {
                if(_folderBrowserDialog.ShowDialog() == DialogResult.OK)
                {
                    _path = _folderBrowserDialog.SelectedPath;
                    this.Text = "Birga: " + _path;
                    LoadCharts(_path);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private async void lbxCharts_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                if (lbxCharts.SelectedItem == null)
                {
                    return;
                }
                string path = Path.Combine(_path, lbxCharts.SelectedItem.ToString());
                _progress = 0;
                pbLoadChart.Value = 0;
                lbxCharts.Enabled = false;
                lbxCharts.Cursor = Cursors.WaitCursor;
                renderTimer.Enabled = true;

                ChartData data = await Task.Run(() => ChartData.Load(path, percent => _progress = percent));

                _prices = data.Prices;
                _values = data.Values;
                _times = data.Times;
                _selectedCompany = fpCharts.Plot.Axes.Title.Label.Text = Path.GetFileName(path);
                if (data.SkippedLines > 0)
                {
                    Log(string.Format("{0}: skipped {1} invalid line(s)", _selectedCompany, data.SkippedLines));
                }
                _chart = data;
                UpdateSignals();
                RenderChart();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
            finally
            {
                renderTimer.Enabled = false;
                pbLoadChart.Value = _progress;
                lbxCharts.Enabled = true;
                lbxCharts.Cursor = Cursors.Arrow;
            }
        }

        private void trbPointsTemplate_Scroll(object sender, EventArgs e)
        {
            try
            {
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void btTrainModel_Click(object sender, EventArgs e)
        {
            RunOnCharts((files, log) =>
            {
                List<ChartData> charts = LoadCharts(files, log).Select(c => c.Value).ToList();
                log("Training...");
                _model.ModelTrain(charts, log);
                log("Training is finished. Use Save Model to keep the result.");
            });
        }

        /// <summary>
        /// Run a long action for all charts of the list on a worker thread
        /// </summary>
        /// <param name="action">gets chart files and a log; must not touch UI</param>
        private async void RunOnCharts(Action<string[], Action<string>> action)
        {
            string[] files = lbxCharts.Items.Cast<string>().Select(name => Path.Combine(_path, name)).ToArray();
            if (files.Length == 0)
            {
                MessageBox.Show("Load charts first.");
                return;
            }

            // Created on the UI thread, so its handler runs there too
            IProgress<string> log = new Progress<string>(Log);
            try
            {
                SetBusy(true);
                await Task.Run(() => action(files, log.Report));
                UpdateSignals();
                RenderChart();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void SetBusy(bool isBusy)
        {
            _progress = 0;
            pbLoadChart.Value = 0;
            renderTimer.Enabled = isBusy;
            btTrainModel.Enabled = !isBusy;
            btSaveModel.Enabled = !isBusy;
            btLoadModel.Enabled = !isBusy;
            btLoadCharts.Enabled = !isBusy;
            btStartDetection.Enabled = !isBusy;
            lbxCharts.Enabled = !isBusy;
        }

        private void btSaveModel_Click(object sender, EventArgs e)
        {
            try
            {
                if (_folderBrowserDialog.ShowDialog() == DialogResult.OK)
                {
                    _model.ModelSave(_folderBrowserDialog.SelectedPath);
                    Log("Model is saved to " + _folderBrowserDialog.SelectedPath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void btLoadModel_Click(object sender, EventArgs e)
        {
            try
            {
                if (_folderBrowserDialog.ShowDialog() == DialogResult.OK)
                {
                    _model.ModelLoad(_folderBrowserDialog.SelectedPath);
                    Log(string.Format("Model is loaded. It was built on data before {0:yyyy-MM-dd}", _model.SeenUntil));
                    UpdateSignals();
                    RenderChart();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void btStartDetection_Click(object sender, EventArgs e)
        {
            if (!_model.IsReady)
            {
                MessageBox.Show("There is no model. Load or train a model first.");
                return;
            }
            RunOnCharts(ScanTask);
        }

        private void ntPointsSelection_Click(object sender, EventArgs e)
        {
            try
            {
                if (!_dataSelectForm.Visible)
                {
                    _dataSelectForm.Show(this);
                }
            }
            catch(Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void btClearLog_Click(object sender, EventArgs e)
        {
            try
            {
                rtbLog.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
        #endregion

        #region Render

        private void RenderChart()
        {
            var plot = fpCharts.Plot;
            plot.Clear();
            if (_values == null || _prices == null || _times == null) { return; }

            CH = fpCharts.Plot.Add.Crosshair(0, 0);
            CH.TextColor = Colors.White;
            CH.TextBackgroundColor = CH.HorizontalLine.Color;

            HS = null;
            if (_times.Count >= _dataSelectForm.PointsCount)
            {
                HS = fpCharts.Plot.Add.HorizontalSpan(_times[0].ToOADate(), _times[_dataSelectForm.PointsCount - 1].ToOADate());
                HS.IsDraggable = true;
                HS.IsResizable = false;
            }

            var ct = plot.Add.Candlestick(_prices);
            ct.Axes.YAxis = plot.Axes.Left;
            fpCharts.Plot.Axes.DateTimeTicksBottom();

            DateTime[] xs = _times.ToArray();
            double[] ys = _values.ToArray();

            var sc = plot.Add.Scatter(xs, ys, Colors.Aqua);
            sc.Axes.YAxis = plot.Axes.Right;
            sc.LegendText = "Value";

            AddSignals();

            fpCharts.Refresh();

        }

        /// <summary>
        /// Calculate signals of the current chart if there is a model
        /// </summary>
        private void UpdateSignals()
        {
            _scores = null;
            if (!_model.IsReady || _chart == null)
            {
                return;
            }
            string problem = _chart.FindProblem();
            if (problem != null)
            {
                Log(string.Format("{0}: no signals, {1}", _selectedCompany, problem));
                return;
            }
            _scores = _model.Score(_chart);
        }

        /// <summary>
        /// Mark bars after which a strong move is likely
        /// </summary>
        private void AddSignals()
        {
            if (_scores == null)
            {
                return;
            }
            int[] signals = Enumerable.Range(0, _scores.Length).Where(i => _scores[i] >= _model.Threshold).ToArray();
            AddMarkers(signals.Where(i => _times[i] < _model.SeenUntil).ToArray(), Colors.Gray, "Signal in the data used for training");
            AddMarkers(signals.Where(i => _times[i] >= _model.SeenUntil).ToArray(), Colors.Orange, "Strong move is likely (up or down)");
            fpCharts.Plot.ShowLegend(Alignment.UpperLeft);
        }

        private void AddMarkers(int[] bars, Color color, string text)
        {
            if (bars.Length == 0)
            {
                return;
            }
            double[] xs = bars.Select(i => _times[i].ToOADate()).ToArray();
            double[] ys = bars.Select(i => _prices[i].High * 1.02).ToArray(); // slightly above the bar
            var markers = fpCharts.Plot.Add.Markers(xs, ys, MarkerShape.FilledTriangleDown, 7, color);
            markers.LegendText = text;
        }

        /// <summary>
        /// Index of the first bar of the selected window, or -1 if there is no window
        /// </summary>
        private int GetWindowStartIndex()
        {
            if (HS == null || _times == null || _times.Count < _dataSelectForm.PointsCount)
            {
                return -1;
            }

            double left = Math.Min(HS.X1, HS.X2);
            int lastStart = _times.Count - _dataSelectForm.PointsCount;
            int best = 0;
            for (int i = 1; i <= lastStart; ++i)
            {
                if (Math.Abs(_times[i].ToOADate() - left) < Math.Abs(_times[best].ToOADate() - left))
                {
                    best = i;
                }
            }
            return best;
        }

        /// <summary>
        /// Align the window to bars, so it always covers exactly PointsCount of them
        /// </summary>
        private void SnapSpanToBars()
        {
            int start = GetWindowStartIndex();
            if (start < 0)
            {
                return;
            }
            HS.X1 = _times[start].ToOADate();
            HS.X2 = _times[start + _dataSelectForm.PointsCount - 1].ToOADate();
        }

        /// <summary>
        /// Add the selected window as a template; the date is the last bar of the window
        /// </summary>
        private void AddTemplate(bool isPositive)
        {
            int start = GetWindowStartIndex();
            if (start < 0)
            {
                return;
            }
            int pointsCount = _dataSelectForm.PointsCount;
            DateTime lastBar = _times[start + pointsCount - 1];
            string selection = string.Format("[{0}][{1}][{2}]", _selectedCompany, lastBar.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), pointsCount);
            _dataSelectForm.AddSelection(selection, isPositive);
        }

        private AxisSpanUnderMouse GetSpanUnderMouse(float x, float y)
        {
            CoordinateRect rect = fpCharts.Plot.GetCoordinateRect(x, y, radius: 10);

            foreach (AxisSpan span in fpCharts.Plot.GetPlottables<AxisSpan>().Reverse())
            {
                AxisSpanUnderMouse spanUnderMouse = span.UnderMouse(rect);
                if (spanUnderMouse != null)
                    return spanUnderMouse;
            }

            return null;
        }

        #endregion

        #region Logging
        private void Log(string message)
        {
            rtbLog.AppendText(message + "\n");
            rtbLog.ScrollToCaret();
        }
        #endregion

        #region Tasks
        /// <summary>
        /// Load charts which can be analyzed. Runs on a worker thread: must not touch UI
        /// </summary>
        private IEnumerable<KeyValuePair<string, ChartData>> LoadCharts(string[] files, Action<string> log)
        {
            for (int i = 0; i < files.Length; ++i)
            {
                string name = Path.GetFileName(files[i]);
                ChartData chart = ChartData.Load(files[i]);
                _progress = (i + 1) * 100 / files.Length;
                if (chart.SkippedLines > 0)
                {
                    log(string.Format("{0}: skipped {1} invalid line(s)", name, chart.SkippedLines));
                }
                string problem = chart.FindProblem();
                if (problem != null)
                {
                    log(string.Format("{0}: the chart is not used, {1}", name, problem));
                    continue;
                }
                yield return new KeyValuePair<string, ChartData>(name, chart);
            }
        }

        /// <summary>
        /// Find charts with a signal on the last bar. Runs on a worker thread: must not touch UI
        /// </summary>
        private void ScanTask(string[] files, Action<string> log)
        {
            const int shownCount = 20;
            int total = 0;
            var found = new List<Tuple<string, DateTime, float>>();
            foreach (var chart in LoadCharts(files, log))
            {
                ++total;
                int last = chart.Value.Times.Count - 1;
                if (last < FeatureBuilder.MinBars)
                {
                    continue;
                }
                float score = _model.Score(chart.Value, last)[last];
                if (score >= _model.Threshold)
                {
                    found.Add(Tuple.Create(chart.Key, chart.Value.Times[last], score));
                }
            }

            log(string.Format("Signals on the last bar: {0} of {1} charts. A move of {2:P0} or more in {3} bars is likely, the direction is unknown",
                found.Count, total, TrainingData.StrongMove, TrainingData.HorizonBars));
            foreach (var item in found.OrderByDescending(f => f.Item3).Take(shownCount))
            {
                log(string.Format("  {0} {1:yyyy-MM-dd}: {2:P0}", item.Item1, item.Item2, item.Item3));
            }
            if (found.Count > shownCount)
            {
                log(string.Format("  ... and {0} more", found.Count - shownCount));
            }
        }

        private void renderTimer_Tick(object sender, EventArgs e)
        {
            pbLoadChart.Value = _progress;
        }
        #endregion

    }
}
