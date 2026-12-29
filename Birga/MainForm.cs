using ScottPlot;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Birga
{
    /// <summary>
    /// Main form: list of charts with scan results, chart of the selected one and model controls
    /// </summary>
    public partial class MainForm : Form
    {
        private const string ColumnName = "Stock";
        private const string ColumnDate = "Last bar";
        private const string ColumnProbability = "Probability";
        private const string ColumnRatio = "Vs usual";
        private const string ColumnMove = "Move";
        private const string ColumnReport = "Report";
        private const string ColumnSignal = "Signal";

        private class ScanResult
        {
            public string Name;
            public DateTime Date;
            public float Probability;
            public double Move;
            public DateTime? Report;
            public bool IsOutdated; // not traded any more or the file is old
        }

        /// <summary>
        /// Trained models are kept here, one for each folder of charts
        /// </summary>
        private static string _autoSavePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BIRGA", "Models");

        /// <summary>
        /// Crypto prices are downloaded here
        /// </summary>
        private static string _cryptoPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "BIRGA", "Crypto");

        private readonly FolderBrowserDialog _chartsDialog = new FolderBrowserDialog { Description = "Folder with csv charts" };
        private readonly FolderBrowserDialog _modelDialog = new FolderBrowserDialog { Description = "Folder of the model" };
        private readonly Model _model = new Model();
        private readonly DataTable _table = new DataTable();
        private readonly System.Drawing.Font _signalFont;

        private string _path = "";
        private volatile ReportDates _reports = new ReportDates();
        private volatile int _progress = 0;
        private bool _isBusy = false;
        private bool _isModelSaved = false;
        private string _nextFolderModel = null; // loaded before any charts were opened
        private bool _isListUpdating = false;

        private string _chartName = null;
        private ChartData _chart = null;
        private double[] _dates = null;
        private float[] _scores = null; // of the current chart, null when there is no model
        private ReportHistory _reportHistory = null;
        private ScottPlot.Plottables.Crosshair _crosshair = null;

        /// <summary>
        /// Constructor
        /// </summary>
        public MainForm()
        {
            InitializeComponent();
            using (Stream icon = typeof(MainForm).Assembly.GetManifestResourceStream("Birga.icon.ico"))
            {
                Icon = new System.Drawing.Icon(icon);
            }
            _signalFont = new System.Drawing.Font(dgvCharts.Font, System.Drawing.FontStyle.Bold);

            _table.Columns.Add(ColumnName, typeof(string));
            _table.Columns.Add(ColumnDate, typeof(DateTime));
            _table.Columns.Add(ColumnProbability, typeof(float));
            _table.Columns.Add(ColumnRatio, typeof(float));
            _table.Columns.Add(ColumnMove, typeof(double));
            _table.Columns.Add(ColumnReport, typeof(DateTime));
            _table.Columns.Add(ColumnSignal, typeof(bool));
            _table.DefaultView.Sort = "[" + ColumnName + "]";
            dgvCharts.DataSource = _table.DefaultView;
            foreach (DataGridViewColumn column in dgvCharts.Columns)
            {
                column.SortMode = DataGridViewColumnSortMode.Programmatic;
            }
            dgvCharts.Columns[ColumnDate].DefaultCellStyle.Format = "yyyy-MM-dd";
            dgvCharts.Columns[ColumnProbability].DefaultCellStyle.Format = "P0";
            dgvCharts.Columns[ColumnRatio].DefaultCellStyle.Format = "x0.0";
            dgvCharts.Columns[ColumnMove].DefaultCellStyle.Format = "±0%";
            dgvCharts.Columns[ColumnReport].DefaultCellStyle.Format = "~MM-dd";
            dgvCharts.Columns[ColumnReport].ToolTipText = "Expected date of the next company report, estimated from the last year";
            dgvCharts.Columns[ColumnDate].FillWeight = 130; // the date must fit in bold too
            dgvCharts.Columns[ColumnSignal].Visible = false;
            dgvCharts.Columns[ColumnProbability].ToolTipText = string.Format("Probability of an unusual move in {0} bars, up or down", TrainingData.HorizonBars);
            dgvCharts.Columns[ColumnRatio].ToolTipText = "How many times the probability is higher than for an average bar";
            dgvCharts.Columns[ColumnMove].ToolTipText = "Size of a move that is unusual for this stock";

            fpCharts.Menu?.Clear();
            fpCharts.Menu?.Add("Last year", plot => ShowPeriod(1));
            fpCharts.Menu?.Add("Last 3 years", plot => ShowPeriod(3));
            fpCharts.Menu?.Add("All history", plot => ShowPeriod(0));
            // The scale goes below zero to make room for volume, but there are no such prices
            fpCharts.Plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericAutomatic
            {
                LabelFormatter = value => value < 0 ? "" : value.ToString(value < 1 ? "0.##########" : "#,0.####")
            };
            UpdateState();
        }

        #region UI events
        private async void MainForm_Shown(object sender, EventArgs e)
        {
            try
            {
                FolderModels.MoveOldSetting();
                string chartsPath = Properties.Settings.Default.ChartsPath;
                if (Directory.Exists(chartsPath))
                {
                    await OpenFolder(chartsPath);
                }
                else
                {
                    Log("Open a folder with csv charts to start.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message);
            }
        }

        private async void btOpenFolder_Click(object sender, EventArgs e)
        {
            try
            {
                _chartsDialog.SelectedPath = _path;
                if (_chartsDialog.ShowDialog() == DialogResult.OK)
                {
                    await OpenFolder(_chartsDialog.SelectedPath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message);
            }
        }

        private async void btTrainModel_Click(object sender, EventArgs e)
        {
            await Train();
        }

        private async Task Train()
        {
            await Run((files, log) =>
            {
                log("Training...");
                _model.ModelTrain(LoadCharts(files, log).Select(c => c.Value).ToList(), log);
                _isModelSaved = false;
                log("Training is finished.");
                AutoSaveModel(log);
            });
        }

        private async void btScan_Click(object sender, EventArgs e)
        {
            await Run(null);
        }

        private void btSaveModel_Click(object sender, EventArgs e)
        {
            try
            {
                if (_modelDialog.ShowDialog() == DialogResult.OK)
                {
                    SaveModel(_modelDialog.SelectedPath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message);
            }
        }

        private async void btLoadModel_Click(object sender, EventArgs e)
        {
            try
            {
                if (_modelDialog.ShowDialog() == DialogResult.OK)
                {
                    LoadModel(_modelDialog.SelectedPath);
                    if (_table.Rows.Count > 0)
                    {
                        await Run(null);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message);
            }
        }

        private async void btUpdateReports_Click(object sender, EventArgs e)
        {
            string folder = _path;
            await Run((files, log) =>
            {
                log("Downloading report dates. The first time it takes several minutes...");
                _reports = ReportDates.Update(folder, files.Select(Path.GetFileNameWithoutExtension).ToList(), log, percent => _progress = percent);
                log("Report dates are updated.");
            });
            ReloadChart();
        }

        private async void btUpdateCrypto_Click(object sender, EventArgs e)
        {
            try
            {
                // The folder with prices could be moved and opened from another place
                await UpdateCrypto(BinancePrices.IsCryptoFolder(_path) ? _path : _cryptoPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message);
            }
        }

        private void btDescribeModel_Click(object sender, EventArgs e)
        {
            using (Form form = new Form { Text = "Model description", Icon = Icon, Size = new System.Drawing.Size(820, 720), StartPosition = FormStartPosition.CenterParent, ShowInTaskbar = false, MinimizeBox = false })
            {
                form.Controls.Add(new RichTextBox
                {
                    Dock = DockStyle.Fill,
                    ReadOnly = true,
                    BackColor = System.Drawing.SystemColors.Window,
                    Font = new System.Drawing.Font("Consolas", 9F),
                    Text = _model.Description != "" ? _model.Description : "This model was saved without a description. Train it again to get one."
                });
                form.ShowDialog(this);
            }
        }

        private void btYear_Click(object sender, EventArgs e)
        {
            ShowPeriod(1);
        }

        private void btThreeYears_Click(object sender, EventArgs e)
        {
            ShowPeriod(3);
        }

        private void btAll_Click(object sender, EventArgs e)
        {
            ShowPeriod(0);
        }

        private void filter_Changed(object sender, EventArgs e)
        {
            ApplyFilter();
        }

        private void dgvCharts_ColumnHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            string column = dgvCharts.Columns[e.ColumnIndex].Name;
            string ascending = "[" + column + "]";
            string descending = ascending + " DESC";
            string current = _table.DefaultView.Sort;
            // Names start from A, reports from the nearest, numbers from the highest
            bool isAscendingFirst = column == ColumnName || column == ColumnReport;
            string first = isAscendingFirst ? ascending : descending;
            string second = isAscendingFirst ? descending : ascending;
            SortList(current == first ? second : first);
        }

        private void dgvCharts_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            DataRowView row = dgvCharts.Rows[e.RowIndex].DataBoundItem as DataRowView;
            if (row != null && row[ColumnSignal] is bool && (bool)row[ColumnSignal])
            {
                e.CellStyle.Font = _signalFont;
                e.CellStyle.BackColor = System.Drawing.Color.FromArgb(255, 243, 220);
            }
        }

        private void dgvCharts_SelectionChanged(object sender, EventArgs e)
        {
            if (_isListUpdating || _isBusy || dgvCharts.SelectedRows.Count == 0)
            {
                return;
            }
            string name = (string)dgvCharts.SelectedRows[0].Cells[ColumnName].Value;
            if (name != _chartName)
            {
                OpenChart(name);
            }
        }

        private void fpCharts_MouseMove(object sender, MouseEventArgs e)
        {
            if (_chart == null || _crosshair == null)
            {
                return;
            }
            Coordinates mouse = fpCharts.Plot.GetCoordinates(new Pixel(e.X, e.Y));
            int bar = FindBar(mouse.X);
            _crosshair.IsVisible = true;
            _crosshair.Position = new Coordinates(_dates[bar], mouse.Y);
            _crosshair.VerticalLine.Text = _chart.Times[bar].ToString("yyyy-MM-dd");
            _crosshair.HorizontalLine.Text = FormatPrice(mouse.Y);
            ShowReadout(bar);
            fpCharts.Refresh();
        }

        private void fpCharts_MouseLeave(object sender, EventArgs e)
        {
            if (_chart == null || _crosshair == null)
            {
                return;
            }
            _crosshair.IsVisible = false;
            ShowReadout(_dates.Length - 1);
            fpCharts.Refresh();
        }

        private void renderTimer_Tick(object sender, EventArgs e)
        {
            pbProgress.Value = _progress;
        }
        #endregion

        #region State
        private void Log(string message)
        {
            rtbLog.AppendText(message + "\n");
            rtbLog.ScrollToCaret();
        }

        private void UpdateState()
        {
            bool hasCharts = _table.Rows.Count > 0;
            btOpenFolder.Enabled = !_isBusy;
            btTrainModel.Enabled = !_isBusy && hasCharts;
            btScan.Enabled = !_isBusy && hasCharts && _model.IsReady;
            btSaveModel.Enabled = !_isBusy && _model.IsReady;
            btLoadModel.Enabled = !_isBusy;
            btUpdateReports.Enabled = !_isBusy && hasCharts && !BinancePrices.IsCryptoFolder(_path); // coins have no reports
            btUpdateCrypto.Enabled = !_isBusy;
            btDescribeModel.Enabled = !_isBusy && _model.IsReady;
            dgvCharts.Enabled = !_isBusy;
            tlpSearch.Enabled = !_isBusy;
            pbProgress.Visible = _isBusy;
            if (_isBusy)
            {
                lbStatus.Text = "Working...";
            }
            else if (!_model.IsReady)
            {
                lbStatus.Text = "No model for these charts: train a new one or load a saved one";
            }
            else
            {
                lbStatus.Text = string.Format("Model is ready{0}. Built on data before {1:yyyy-MM-dd}. Signal: probability from {2:P0}, average is {3:P0}",
                    _isModelSaved ? "" : " (not saved)", _model.SeenUntil, _model.Threshold, _model.UsualProbability);
            }
        }

        /// <summary>
        /// Run a long action on a worker thread and then scan all charts if there is a model
        /// </summary>
        /// <param name="action">gets chart files and a log; must not touch UI. Can be null</param>
        private async Task Run(Action<string[], Action<string>> action)
        {
            string[] files = _table.Rows.Cast<DataRow>().Select(row => GetFile((string)row[ColumnName])).ToArray();
            List<ScanResult> results = null;
            await RunInBackground(log =>
            {
                action?.Invoke(files, log);
                results = _model.IsReady ? Scan(files, log) : null;
            });
            if (results != null)
            {
                ShowResults(results);
            }

            // The model could change, so the current chart needs new signals
            if (_chartName != null)
            {
                UpdateScores();
                RenderChart(true);
            }
            else
            {
                OpenSelectedOrFirst();
            }
        }

        /// <summary>
        /// Run an action on a worker thread and show its progress
        /// </summary>
        /// <returns>false when the action failed</returns>
        private async Task<bool> RunInBackground(Action<Action<string>> action)
        {
            // Created on the UI thread, so its handler runs there too
            IProgress<string> log = new Progress<string>(Log);
            try
            {
                _progress = 0;
                pbProgress.Value = 0;
                _isBusy = true;
                renderTimer.Enabled = true;
                UpdateState();
                await Task.Run(() => action(log.Report));
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message);
                return false;
            }
            finally
            {
                _isBusy = false;
                renderTimer.Enabled = false;
                UpdateState();
            }
        }

        private async Task UpdateCrypto(string folder)
        {
            bool isDone = await RunInBackground(log =>
            {
                log("Downloading crypto prices to " + folder + ". The first time it takes several minutes...");
                Directory.CreateDirectory(folder);
                BinancePrices.Update(folder, log, percent => _progress = percent);
            });
            if (isDone)
            {
                await OpenFolder(folder);
                if (!_model.IsReady && _table.Rows.Count > 0)
                {
                    await Train(); // so the first download is enough to start
                }
            }
        }

        /// <summary>
        /// Keep the trained model for the next start. Runs on a worker thread: must not touch UI
        /// </summary>
        private void AutoSaveModel(Action<string> log)
        {
            try
            {
                string path = Path.Combine(_autoSavePath, FolderModels.AutoSaveName(_path));
                Directory.CreateDirectory(path);
                _model.ModelSave(path);
                FolderModels.Set(_path, path);
                _isModelSaved = true;
                log("Model is saved to " + path);
            }
            catch (Exception ex)
            {
                // The model is still in memory and can be saved to another folder
                log("The model is not saved: " + ex.Message + " Use Save model to keep it.");
            }
        }

        private void SaveModel(string path)
        {
            _model.ModelSave(path);
            if (!_isModelSaved)
            {
                // Otherwise it is only a copy and the next start uses the same model as before
                FolderModels.Set(_path, path);
                _isModelSaved = true;
            }
            Log("Model is saved to " + path);
            UpdateState();
        }

        /// <summary>
        /// Load a model and use it for the current charts from now on
        /// </summary>
        private void LoadModel(string path)
        {
            _model.ModelLoad(path);
            _isModelSaved = true;
            if (_path != "")
            {
                FolderModels.Set(_path, path);
            }
            else
            {
                _nextFolderModel = path;
            }
            Log("Model is loaded from " + path);
            UpdateState();
        }
        #endregion

        #region List of charts
        private string GetFile(string name)
        {
            return Path.Combine(_path, name + ".csv");
        }

        private async Task OpenFolder(string path)
        {
            string[] names = Directory.GetFiles(path, "*.csv")
                .Where(file => string.Equals(Path.GetExtension(file), ".csv", StringComparison.OrdinalIgnoreCase) && new FileInfo(file).Length > 1024)
                .Select(Path.GetFileNameWithoutExtension)
                .ToArray();

            bool isSameFolder = path == _path;
            _path = path;
            _reports = ReportDates.Load(path);
            Text = "Birga: " + path;
            CloseChart();
            UpdateList(() =>
            {
                _table.Rows.Clear();
                foreach (string name in names)
                {
                    _table.Rows.Add(name);
                }
            });
            Properties.Settings.Default.ChartsPath = path;
            Properties.Settings.Default.Save();
            if (!isSameFolder || !_model.IsReady)
            {
                OpenFolderModel();
            }
            UpdateState();

            if (names.Length == 0)
            {
                Log("There are no csv charts in " + path);
            }
            else if (_model.IsReady)
            {
                await Run(null);
            }
            else
            {
                OpenSelectedOrFirst();
            }
        }

        /// <summary>
        /// Every folder has its own model: the one for stocks means nothing for coins
        /// </summary>
        private void OpenFolderModel()
        {
            string modelPath = _nextFolderModel ?? FolderModels.Get(_path);
            _nextFolderModel = null;
            _model.Clear();
            if (modelPath == null)
            {
                Log("There is no model for these charts yet. Train a new one or load a saved one.");
                return;
            }
            try
            {
                LoadModel(modelPath);
            }
            catch (Exception ex)
            {
                Log("The model of these charts is not loaded: " + ex.Message);
            }
        }

        /// <summary>
        /// Change the list without opening other charts and keep the current one selected
        /// </summary>
        private void UpdateList(Action change)
        {
            _isListUpdating = true;
            try
            {
                change();
                dgvCharts.ClearSelection();
                foreach (DataGridViewRow row in dgvCharts.Rows)
                {
                    if ((string)row.Cells[ColumnName].Value == _chartName)
                    {
                        dgvCharts.CurrentCell = row.Cells[ColumnName];
                        row.Selected = true;
                        break;
                    }
                }
            }
            finally
            {
                _isListUpdating = false;
            }
        }

        private void SortList(string sort)
        {
            UpdateList(() => _table.DefaultView.Sort = sort);
            foreach (DataGridViewColumn column in dgvCharts.Columns)
            {
                column.HeaderCell.SortGlyphDirection =
                    sort == "[" + column.Name + "]" ? SortOrder.Ascending
                    : sort == "[" + column.Name + "] DESC" ? SortOrder.Descending
                    : SortOrder.None;
            }
        }

        private void ApplyFilter()
        {
            List<string> conditions = new List<string>();
            string text = tbSearch.Text.Trim();
            if (text != "")
            {
                // Special characters of LIKE must be in brackets
                string pattern = string.Concat(text.Select(c => "[]*%".IndexOf(c) >= 0 ? "[" + c + "]" : c == '\'' ? "''" : c.ToString()));
                conditions.Add(string.Format("[{0}] LIKE '%{1}%'", ColumnName, pattern));
            }
            if (cbSignalsOnly.Checked)
            {
                conditions.Add("[" + ColumnSignal + "] = true");
            }
            UpdateList(() => _table.DefaultView.RowFilter = string.Join(" AND ", conditions));
        }

        private void ShowResults(List<ScanResult> results)
        {
            Dictionary<string, ScanResult> byName = results.ToDictionary(r => r.Name);
            UpdateList(() =>
            {
                foreach (DataRow row in _table.Rows.Cast<DataRow>().ToArray())
                {
                    ScanResult result;
                    bool isFound = byName.TryGetValue((string)row[ColumnName], out result);
                    row[ColumnDate] = isFound ? (object)result.Date : DBNull.Value;
                    isFound = isFound && !result.IsOutdated;
                    row[ColumnProbability] = isFound ? (object)result.Probability : DBNull.Value;
                    row[ColumnRatio] = isFound ? (object)(result.Probability / _model.UsualProbability) : DBNull.Value;
                    row[ColumnMove] = isFound ? (object)result.Move : DBNull.Value;
                    row[ColumnReport] = isFound && result.Report != null ? (object)result.Report.Value : DBNull.Value;
                    row[ColumnSignal] = isFound && result.Probability >= _model.Threshold;
                }
            });
            SortList("[" + ColumnProbability + "] DESC");
        }

        private void OpenSelectedOrFirst()
        {
            if (dgvCharts.Rows.Count == 0)
            {
                return;
            }
            DataGridViewRow row = dgvCharts.SelectedRows.Count > 0 ? dgvCharts.SelectedRows[0] : dgvCharts.Rows[0];
            OpenChart((string)row.Cells[ColumnName].Value);
            UpdateList(() => { });
        }
        #endregion

        #region Chart
        private void OpenChart(string name)
        {
            CloseChart();
            // Set at once, so a broken chart is reported only when it is selected
            _chartName = name;
            try
            {
                ChartData chart = ChartData.Load(GetFile(name));
                if (chart.SkippedLines > 0)
                {
                    Log(string.Format("{0}: skipped {1} invalid line(s)", name, chart.SkippedLines));
                }
                string problem = chart.Times.Count == 0 ? "there are no bars" : chart.FindProblem();
                if (problem != null)
                {
                    Log(string.Format("{0}: the chart is not shown, {1}", name, problem));
                    return;
                }
                chart.Reports = _reports.Get(name);
                _chart = chart;
                _dates = chart.Times.Select(t => t.ToOADate()).ToArray();
                UpdateReportHistory();
                UpdateScores();
                RenderChart(false);
            }
            catch (Exception ex)
            {
                Log(string.Format("{0}: {1}", name, ex.Message));
            }
        }

        /// <summary>
        /// Apply new report dates to the current chart
        /// </summary>
        private void ReloadChart()
        {
            if (_chart != null)
            {
                _chart.Reports = _reports.Get(_chartName);
                UpdateReportHistory();
                UpdateScores();
                RenderChart(true);
            }
        }

        private void CloseChart()
        {
            _chartName = null;
            _chart = null;
            _dates = null;
            _scores = null;
            _crosshair = null;
            _reportHistory = null;
            lbReadout.Text = "";
            lbReports.Text = " \n "; // keeps the height
            fpCharts.Plot.Axes.Rules.Clear();
            fpCharts.Plot.Clear();
            fpCharts.Plot.HideLegend();
            fpCharts.Refresh();
        }

        private void UpdateReportHistory()
        {
            _reportHistory = new ReportHistory(_chart);
            lbReports.Text = BinancePrices.IsCryptoFolder(_path) ? " \n " : _reportHistory.Describe();
        }

        private void UpdateScores()
        {
            _scores = _chart != null && _model.IsReady ? _model.Score(_chart) : null;
        }

        private void RenderChart(bool keepPeriod)
        {
            if (_chart == null)
            {
                return;
            }
            var plot = fpCharts.Plot;
            double left = plot.Axes.Bottom.Min, right = plot.Axes.Bottom.Max;
            plot.Clear();
            plot.HideLegend();

            Color volumeColor = Colors.SteelBlue.WithAlpha(0.45);
            var volume = plot.Add.Bars(_dates.Select((date, i) => new Bar
            {
                Position = date,
                Value = _chart.Values[i],
                Size = 0.8,
                FillColor = volumeColor,
                LineWidth = 0
            }).ToArray());
            volume.Axes.YAxis = plot.Axes.Right;
            plot.Axes.Right.IsVisible = false;

            plot.Add.Candlestick(_chart.Prices);
            plot.Axes.DateTimeTicksBottom();
            AddReports();
            AddSignals();
            plot.ShowLegend(Alignment.UpperLeft, ScottPlot.Orientation.Horizontal);

            _crosshair = plot.Add.Crosshair(_dates[_dates.Length - 1], _chart.Prices[_dates.Length - 1].Close);
            _crosshair.TextColor = Colors.White;
            _crosshair.LineColor = Colors.Gray;
            _crosshair.TextBackgroundColor = Colors.Gray;
            _crosshair.IsVisible = false;

            plot.Axes.Rules.Clear();
            plot.Axes.Rules.Add(new VisibleRangeRule(_dates,
                _chart.Prices.Select(p => p.High).ToArray(), _chart.Prices.Select(p => p.Low).ToArray(), _chart.Values.ToArray()));

            ShowReadout(_dates.Length - 1);
            if (keepPeriod)
            {
                plot.Axes.SetLimitsX(left, right);
                fpCharts.Refresh();
            }
            else
            {
                ShowPeriod(1);
            }
        }

        /// <summary>
        /// Show the last years of the chart
        /// </summary>
        /// <param name="years">0 to show everything</param>
        private void ShowPeriod(int years)
        {
            if (_chart == null)
            {
                return;
            }
            double last = _dates[_dates.Length - 1];
            double first = years == 0 ? _dates[0] : Math.Max(_dates[0], _chart.Times[_dates.Length - 1].AddYears(-years).ToOADate());
            double space = Math.Max(1, (last - first) * 0.02);
            fpCharts.Plot.Axes.SetLimitsX(first - space, last + space);
            fpCharts.Refresh();
        }

        /// <summary>
        /// Mark bars after which an unusual move is likely
        /// </summary>
        private void AddSignals()
        {
            if (_scores == null)
            {
                return;
            }
            int[] signals = Enumerable.Range(0, _scores.Length).Where(i => _scores[i] >= _model.Threshold).ToArray();
            AddMarkers(signals.Where(i => _chart.Times[i] < _model.SeenUntil).ToArray(), Colors.Gray, "Signal (training data)");
            AddMarkers(signals.Where(i => _chart.Times[i] >= _model.SeenUntil).ToArray(), Colors.Orange, "Signal");
        }

        /// <summary>
        /// Mark bars which reacted to company reports
        /// </summary>
        private void AddReports()
        {
            int[] bars = new FeatureBuilder(_chart).ReportBars.ToArray();
            if (bars.Length > 0)
            {
                var markers = fpCharts.Plot.Add.Markers(
                    bars.Select(i => _dates[i]).ToArray(),
                    bars.Select(i => _chart.Prices[i].Low * 0.985).ToArray(), // slightly below the bar
                    MarkerShape.FilledDiamond, 8, Colors.RoyalBlue);
                markers.LegendText = "Report";
            }
        }

        private void AddMarkers(int[] bars, Color color, string text)
        {
            if (bars.Length == 0)
            {
                return;
            }
            double[] xs = bars.Select(i => _dates[i]).ToArray();
            double[] ys = bars.Select(i => _chart.Prices[i].High * 1.01).ToArray(); // slightly above the bar
            var markers = fpCharts.Plot.Add.Markers(xs, ys, MarkerShape.FilledTriangleDown, 8, color);
            markers.LegendText = text;
        }

        private int FindBar(double date)
        {
            int index = Array.BinarySearch(_dates, date);
            if (index >= 0)
            {
                return index;
            }
            int next = ~index;
            if (next == 0) return 0;
            if (next == _dates.Length) return _dates.Length - 1;
            return date - _dates[next - 1] < _dates[next] - date ? next - 1 : next;
        }

        /// <summary>
        /// Two decimals, or more for prices below 1: some coins cost less than 0.0001
        /// </summary>
        private static string FormatPrice(double price)
        {
            double size = Math.Abs(price);
            int decimals = size >= 1 || size < 1e-10 ? 2 : Math.Min(10, 3 - (int)Math.Floor(Math.Log10(size)));
            return price.ToString("N" + decimals);
        }

        private void ShowReadout(int bar)
        {
            OHLC price = _chart.Prices[bar];
            string text = string.Format("{0}   {1:yyyy-MM-dd}   Open {2}   High {3}   Low {4}   Close {5}   Volume {6:N0}",
                _chartName, _chart.Times[bar], FormatPrice(price.Open), FormatPrice(price.High), FormatPrice(price.Low), FormatPrice(price.Close), _chart.Values[bar]);
            if (_scores != null && !float.IsNaN(_scores[bar]))
            {
                text += string.Format("   Unusual move {0:P0}", _scores[bar]);
            }
            double? reaction = _reportHistory.Reaction(bar);
            if (reaction != null)
            {
                text += "   Reaction to report " + ReportHistory.Format(reaction.Value);
            }
            lbReadout.Text = text;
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
                string name = Path.GetFileNameWithoutExtension(files[i]);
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
                chart.Reports = _reports.Get(name);
                yield return new KeyValuePair<string, ChartData>(name, chart);
            }
        }

        /// <summary>
        /// Estimate the last bar of every chart. Runs on a worker thread: must not touch UI
        /// </summary>
        private List<ScanResult> Scan(string[] files, Action<string> log)
        {
            List<ScanResult> results = new List<ScanResult>();
            int skipped = 0, withoutReports = 0;
            foreach (var chart in LoadCharts(files, log))
            {
                int last = chart.Value.Times.Count - 1;
                float score = last < 0 ? float.NaN : _model.Score(chart.Value, last)[last];
                if (float.IsNaN(score))
                {
                    ++skipped;
                    continue;
                }
                FeatureBuilder builder = new FeatureBuilder(chart.Value);
                if (builder.ReportBars.Count == 0)
                {
                    ++withoutReports;
                }
                results.Add(new ScanResult
                {
                    Name = chart.Key,
                    Date = chart.Value.Times[last],
                    Probability = score,
                    Move = builder.UnusualMove(last),
                    Report = builder.ExpectedReport(last)
                });
            }
            const int maxDelayDays = 10;
            DateTime newest = results.Count > 0 ? results.Max(r => r.Date) : DateTime.MinValue;
            foreach (ScanResult result in results)
            {
                result.IsOutdated = (newest - result.Date).TotalDays > maxDelayDays;
            }
            int outdated = results.Count(r => r.IsOutdated);
            log(string.Format("Scan is finished: {0} signals in {1} charts. A signal means a move unusual for the chart is likely in {2} bars, the direction is unknown",
                results.Count(r => !r.IsOutdated && r.Probability >= _model.Threshold), results.Count - outdated, TrainingData.HorizonBars));
            if (outdated > 0)
            {
                log(string.Format("{0} chart(s) end more than {1} days before the others. They are used for training but not estimated", outdated, maxDelayDays));
            }
            if (skipped > 0)
            {
                log(string.Format("{0} chart(s) have too short history, {1} bars are needed", skipped, FeatureBuilder.MinBars + 1));
            }
            if (withoutReports > 0 && !BinancePrices.IsCryptoFolder(_path))
            {
                log(string.Format("{0} chart(s) have no report dates, estimates for them are less accurate", withoutReports));
            }
            return results;
        }
        #endregion
    }
}
