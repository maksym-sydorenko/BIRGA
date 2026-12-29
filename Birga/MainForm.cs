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

        private async void btTrainModel_Click(object sender, EventArgs e)
        {
            string[] files = lbxCharts.Items.Cast<string>().Select(name => Path.Combine(_path, name)).ToArray();
            if (files.Length == 0)
            {
                MessageBox.Show("Load charts first.");
                return;
            }

            int pointsCount = _dataSelectForm.PointsCount;
            // These are created on the UI thread, so their handlers run on it too
            IProgress<string> log = new Progress<string>(Log);
            try
            {
                SetTraining(true);
                await Task.Run(() => TrainModelTask(files, pointsCount, log.Report));
                Log("Training is finished. Use Save Model to keep the result.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
            finally
            {
                SetTraining(false);
            }
        }

        private void SetTraining(bool isTraining)
        {
            _progress = 0;
            pbLoadChart.Value = 0;
            renderTimer.Enabled = isTraining;
            btTrainModel.Enabled = !isTraining;
            btSaveModel.Enabled = !isTraining;
            btLoadModel.Enabled = !isTraining;
            btLoadCharts.Enabled = !isTraining;
            lbxCharts.Enabled = !isTraining;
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
                    Log(string.Format("Model is loaded. Window: {0} bars", _model.PointsCount));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void btStartDetection_Click(object sender, EventArgs e)
        {
            try
            {
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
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

            fpCharts.Refresh();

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
        /// Runs on a worker thread: must not touch UI
        /// </summary>
        private void TrainModelTask(string[] files, int pointsCount, Action<string> log)
        {
            List<ChartData> charts = new List<ChartData>();
            foreach (string file in files)
            {
                ChartData chart = ChartData.Load(file);
                if (chart.SkippedLines > 0)
                {
                    log(string.Format("{0}: skipped {1} invalid line(s)", Path.GetFileName(file), chart.SkippedLines));
                }
                bool isOrdered = true;
                for (int i = 1; i < chart.Times.Count && isOrdered; ++i)
                {
                    isOrdered = chart.Times[i] > chart.Times[i - 1];
                }
                if (!isOrdered)
                {
                    log(string.Format("{0}: dates are not in ascending order, the chart is not used", Path.GetFileName(file)));
                    continue;
                }
                charts.Add(chart);
            }
            _model.ModelTrain(charts, pointsCount, log, percent => _progress = percent);
        }

        private void renderTimer_Tick(object sender, EventArgs e)
        {
            pbLoadChart.Value = _progress;
        }
        #endregion

    }
}
