namespace Birga
{
    partial class MainForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.splitMain = new System.Windows.Forms.SplitContainer();
            this.tlpLeft = new System.Windows.Forms.TableLayoutPanel();
            this.btOpenFolder = new System.Windows.Forms.Button();
            this.tlpSearch = new System.Windows.Forms.TableLayoutPanel();
            this.lbSearch = new System.Windows.Forms.Label();
            this.tbSearch = new System.Windows.Forms.TextBox();
            this.cbSignalsOnly = new System.Windows.Forms.CheckBox();
            this.dgvCharts = new System.Windows.Forms.DataGridView();
            this.tlpButtons = new System.Windows.Forms.TableLayoutPanel();
            this.btTrainModel = new System.Windows.Forms.Button();
            this.btScan = new System.Windows.Forms.Button();
            this.btSaveModel = new System.Windows.Forms.Button();
            this.btLoadModel = new System.Windows.Forms.Button();
            this.btUpdateReports = new System.Windows.Forms.Button();
            this.btDescribeModel = new System.Windows.Forms.Button();
            this.btUpdateCrypto = new System.Windows.Forms.Button();
            this.tlpRight = new System.Windows.Forms.TableLayoutPanel();
            this.tlpTop = new System.Windows.Forms.TableLayoutPanel();
            this.lbReadout = new System.Windows.Forms.Label();
            this.btYear = new System.Windows.Forms.Button();
            this.btThreeYears = new System.Windows.Forms.Button();
            this.btAll = new System.Windows.Forms.Button();
            this.lbReports = new System.Windows.Forms.Label();
            this.fpCharts = new ScottPlot.WinForms.FormsPlot();
            this.rtbLog = new System.Windows.Forms.RichTextBox();
            this.tlpStatus = new System.Windows.Forms.TableLayoutPanel();
            this.lbStatus = new System.Windows.Forms.Label();
            this.pbProgress = new System.Windows.Forms.ProgressBar();
            this.renderTimer = new System.Windows.Forms.Timer(this.components);
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
            this.splitMain.Panel1.SuspendLayout();
            this.splitMain.Panel2.SuspendLayout();
            this.splitMain.SuspendLayout();
            this.tlpLeft.SuspendLayout();
            this.tlpSearch.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvCharts)).BeginInit();
            this.tlpButtons.SuspendLayout();
            this.tlpRight.SuspendLayout();
            this.tlpTop.SuspendLayout();
            this.tlpStatus.SuspendLayout();
            this.SuspendLayout();
            // 
            // splitMain
            // 
            this.splitMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitMain.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
            this.splitMain.Location = new System.Drawing.Point(0, 0);
            this.splitMain.Name = "splitMain";
            // 
            // splitMain.Panel1
            // 
            this.splitMain.Panel1.Controls.Add(this.tlpLeft);
            this.splitMain.Panel1MinSize = 300;
            // 
            // splitMain.Panel2
            // 
            this.splitMain.Panel2.Controls.Add(this.tlpRight);
            this.splitMain.Size = new System.Drawing.Size(1284, 735);
            this.splitMain.SplitterDistance = 400;
            this.splitMain.TabIndex = 0;
            // 
            // tlpLeft
            // 
            this.tlpLeft.ColumnCount = 1;
            this.tlpLeft.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpLeft.Controls.Add(this.btOpenFolder, 0, 0);
            this.tlpLeft.Controls.Add(this.tlpSearch, 0, 1);
            this.tlpLeft.Controls.Add(this.dgvCharts, 0, 2);
            this.tlpLeft.Controls.Add(this.tlpButtons, 0, 3);
            this.tlpLeft.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpLeft.Location = new System.Drawing.Point(0, 0);
            this.tlpLeft.Name = "tlpLeft";
            this.tlpLeft.Padding = new System.Windows.Forms.Padding(4);
            this.tlpLeft.RowCount = 4;
            this.tlpLeft.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpLeft.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpLeft.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpLeft.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpLeft.Size = new System.Drawing.Size(400, 735);
            this.tlpLeft.TabIndex = 0;
            // 
            // btOpenFolder
            // 
            this.btOpenFolder.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btOpenFolder.Location = new System.Drawing.Point(7, 7);
            this.btOpenFolder.Name = "btOpenFolder";
            this.btOpenFolder.Size = new System.Drawing.Size(386, 28);
            this.btOpenFolder.TabIndex = 0;
            this.btOpenFolder.Text = "Open charts folder...";
            this.btOpenFolder.UseVisualStyleBackColor = true;
            this.btOpenFolder.Click += new System.EventHandler(this.btOpenFolder_Click);
            // 
            // tlpSearch
            // 
            this.tlpSearch.AutoSize = true;
            this.tlpSearch.ColumnCount = 3;
            this.tlpSearch.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpSearch.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpSearch.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpSearch.Controls.Add(this.lbSearch, 0, 0);
            this.tlpSearch.Controls.Add(this.tbSearch, 1, 0);
            this.tlpSearch.Controls.Add(this.cbSignalsOnly, 2, 0);
            this.tlpSearch.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpSearch.Location = new System.Drawing.Point(7, 41);
            this.tlpSearch.Name = "tlpSearch";
            this.tlpSearch.RowCount = 1;
            this.tlpSearch.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpSearch.Size = new System.Drawing.Size(386, 28);
            this.tlpSearch.TabIndex = 1;
            // 
            // lbSearch
            // 
            this.lbSearch.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this.lbSearch.AutoSize = true;
            this.lbSearch.Location = new System.Drawing.Point(3, 6);
            this.lbSearch.Name = "lbSearch";
            this.lbSearch.Size = new System.Drawing.Size(51, 16);
            this.lbSearch.TabIndex = 0;
            this.lbSearch.Text = "Search:";
            // 
            // tbSearch
            // 
            this.tbSearch.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.tbSearch.Location = new System.Drawing.Point(60, 3);
            this.tbSearch.Name = "tbSearch";
            this.tbSearch.Size = new System.Drawing.Size(220, 22);
            this.tbSearch.TabIndex = 1;
            this.tbSearch.TextChanged += new System.EventHandler(this.filter_Changed);
            // 
            // cbSignalsOnly
            // 
            this.cbSignalsOnly.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this.cbSignalsOnly.AutoSize = true;
            this.cbSignalsOnly.Location = new System.Drawing.Point(286, 4);
            this.cbSignalsOnly.Name = "cbSignalsOnly";
            this.cbSignalsOnly.Size = new System.Drawing.Size(97, 20);
            this.cbSignalsOnly.TabIndex = 2;
            this.cbSignalsOnly.Text = "Signals only";
            this.cbSignalsOnly.UseVisualStyleBackColor = true;
            this.cbSignalsOnly.CheckedChanged += new System.EventHandler(this.filter_Changed);
            // 
            // dgvCharts
            // 
            this.dgvCharts.AllowUserToAddRows = false;
            this.dgvCharts.AllowUserToDeleteRows = false;
            this.dgvCharts.AllowUserToResizeRows = false;
            this.dgvCharts.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvCharts.BackgroundColor = System.Drawing.SystemColors.Window;
            this.dgvCharts.CellBorderStyle = System.Windows.Forms.DataGridViewCellBorderStyle.SingleHorizontal;
            this.dgvCharts.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvCharts.GridColor = System.Drawing.SystemColors.ControlLight;
            this.dgvCharts.Location = new System.Drawing.Point(7, 75);
            this.dgvCharts.MultiSelect = false;
            this.dgvCharts.Name = "dgvCharts";
            this.dgvCharts.ReadOnly = true;
            this.dgvCharts.RowHeadersVisible = false;
            this.dgvCharts.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvCharts.Size = new System.Drawing.Size(386, 577);
            this.dgvCharts.TabIndex = 2;
            this.dgvCharts.CellFormatting += new System.Windows.Forms.DataGridViewCellFormattingEventHandler(this.dgvCharts_CellFormatting);
            this.dgvCharts.ColumnHeaderMouseClick += new System.Windows.Forms.DataGridViewCellMouseEventHandler(this.dgvCharts_ColumnHeaderMouseClick);
            this.dgvCharts.SelectionChanged += new System.EventHandler(this.dgvCharts_SelectionChanged);
            // 
            // tlpButtons
            // 
            this.tlpButtons.AutoSize = true;
            this.tlpButtons.ColumnCount = 2;
            this.tlpButtons.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpButtons.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.tlpButtons.Controls.Add(this.btTrainModel, 0, 0);
            this.tlpButtons.Controls.Add(this.btScan, 1, 0);
            this.tlpButtons.Controls.Add(this.btSaveModel, 0, 1);
            this.tlpButtons.Controls.Add(this.btLoadModel, 1, 1);
            this.tlpButtons.Controls.Add(this.btUpdateReports, 0, 2);
            this.tlpButtons.Controls.Add(this.btDescribeModel, 1, 2);
            this.tlpButtons.Controls.Add(this.btUpdateCrypto, 0, 3);
            this.tlpButtons.SetColumnSpan(this.btUpdateCrypto, 2);
            this.tlpButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpButtons.Location = new System.Drawing.Point(7, 658);
            this.tlpButtons.Name = "tlpButtons";
            this.tlpButtons.RowCount = 4;
            this.tlpButtons.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpButtons.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpButtons.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpButtons.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpButtons.Size = new System.Drawing.Size(386, 70);
            this.tlpButtons.TabIndex = 3;
            // 
            // btTrainModel
            // 
            this.btTrainModel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btTrainModel.Name = "btTrainModel";
            this.btTrainModel.Size = new System.Drawing.Size(187, 28);
            this.btTrainModel.TabIndex = 0;
            this.btTrainModel.Text = "Train model";
            this.btTrainModel.UseVisualStyleBackColor = true;
            this.btTrainModel.Click += new System.EventHandler(this.btTrainModel_Click);
            // 
            // btScan
            // 
            this.btScan.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btScan.Name = "btScan";
            this.btScan.Size = new System.Drawing.Size(187, 28);
            this.btScan.TabIndex = 1;
            this.btScan.Text = "Scan";
            this.btScan.UseVisualStyleBackColor = true;
            this.btScan.Click += new System.EventHandler(this.btScan_Click);
            // 
            // btSaveModel
            // 
            this.btSaveModel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btSaveModel.Name = "btSaveModel";
            this.btSaveModel.Size = new System.Drawing.Size(187, 28);
            this.btSaveModel.TabIndex = 2;
            this.btSaveModel.Text = "Save model...";
            this.btSaveModel.UseVisualStyleBackColor = true;
            this.btSaveModel.Click += new System.EventHandler(this.btSaveModel_Click);
            // 
            // btLoadModel
            // 
            this.btLoadModel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btLoadModel.Name = "btLoadModel";
            this.btLoadModel.Size = new System.Drawing.Size(187, 28);
            this.btLoadModel.TabIndex = 3;
            this.btLoadModel.Text = "Load model...";
            this.btLoadModel.UseVisualStyleBackColor = true;
            this.btLoadModel.Click += new System.EventHandler(this.btLoadModel_Click);
            // 
            // btUpdateReports
            // 
            this.btUpdateReports.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btUpdateReports.Name = "btUpdateReports";
            this.btUpdateReports.Size = new System.Drawing.Size(187, 28);
            this.btUpdateReports.TabIndex = 4;
            this.btUpdateReports.Text = "Update reports from SEC";
            this.btUpdateReports.UseVisualStyleBackColor = true;
            this.btUpdateReports.Click += new System.EventHandler(this.btUpdateReports_Click);
            // 
            // btDescribeModel
            // 
            this.btDescribeModel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btDescribeModel.Name = "btDescribeModel";
            this.btDescribeModel.Size = new System.Drawing.Size(187, 28);
            this.btDescribeModel.TabIndex = 5;
            this.btDescribeModel.Text = "Model description...";
            this.btDescribeModel.UseVisualStyleBackColor = true;
            this.btDescribeModel.Click += new System.EventHandler(this.btDescribeModel_Click);
            // 
            // btUpdateCrypto
            // 
            this.btUpdateCrypto.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btUpdateCrypto.Name = "btUpdateCrypto";
            this.btUpdateCrypto.Size = new System.Drawing.Size(187, 28);
            this.btUpdateCrypto.TabIndex = 6;
            this.btUpdateCrypto.Text = "Update crypto prices from Binance...";
            this.btUpdateCrypto.UseVisualStyleBackColor = true;
            this.btUpdateCrypto.Click += new System.EventHandler(this.btUpdateCrypto_Click);
            // 
            // tlpRight
            // 
            this.tlpRight.ColumnCount = 1;
            this.tlpRight.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRight.Controls.Add(this.tlpTop, 0, 0);
            this.tlpRight.Controls.Add(this.lbReports, 0, 1);
            this.tlpRight.Controls.Add(this.fpCharts, 0, 2);
            this.tlpRight.Controls.Add(this.rtbLog, 0, 3);
            this.tlpRight.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpRight.Location = new System.Drawing.Point(0, 0);
            this.tlpRight.Name = "tlpRight";
            this.tlpRight.Padding = new System.Windows.Forms.Padding(4);
            this.tlpRight.RowCount = 4;
            this.tlpRight.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpRight.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpRight.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpRight.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 110F));
            this.tlpRight.Size = new System.Drawing.Size(880, 735);
            this.tlpRight.TabIndex = 0;
            // 
            // tlpTop
            // 
            this.tlpTop.AutoSize = true;
            this.tlpTop.ColumnCount = 4;
            this.tlpTop.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpTop.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpTop.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpTop.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpTop.Controls.Add(this.lbReadout, 0, 0);
            this.tlpTop.Controls.Add(this.btYear, 1, 0);
            this.tlpTop.Controls.Add(this.btThreeYears, 2, 0);
            this.tlpTop.Controls.Add(this.btAll, 3, 0);
            this.tlpTop.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tlpTop.Location = new System.Drawing.Point(7, 7);
            this.tlpTop.Name = "tlpTop";
            this.tlpTop.RowCount = 1;
            this.tlpTop.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.tlpTop.Size = new System.Drawing.Size(866, 34);
            this.tlpTop.TabIndex = 0;
            // 
            // lbReadout
            // 
            this.lbReadout.AutoEllipsis = true;
            this.lbReadout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lbReadout.Name = "lbReadout";
            this.lbReadout.Size = new System.Drawing.Size(620, 28);
            this.lbReadout.TabIndex = 0;
            this.lbReadout.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // btYear
            // 
            this.btYear.Name = "btYear";
            this.btYear.Size = new System.Drawing.Size(70, 28);
            this.btYear.TabIndex = 1;
            this.btYear.Text = "1 year";
            this.btYear.UseVisualStyleBackColor = true;
            this.btYear.Click += new System.EventHandler(this.btYear_Click);
            // 
            // btThreeYears
            // 
            this.btThreeYears.Name = "btThreeYears";
            this.btThreeYears.Size = new System.Drawing.Size(70, 28);
            this.btThreeYears.TabIndex = 2;
            this.btThreeYears.Text = "3 years";
            this.btThreeYears.UseVisualStyleBackColor = true;
            this.btThreeYears.Click += new System.EventHandler(this.btThreeYears_Click);
            // 
            // btAll
            // 
            this.btAll.Name = "btAll";
            this.btAll.Size = new System.Drawing.Size(70, 28);
            this.btAll.TabIndex = 3;
            this.btAll.Text = "All";
            this.btAll.UseVisualStyleBackColor = true;
            this.btAll.Click += new System.EventHandler(this.btAll_Click);
            // 
            // lbReports
            // 
            this.lbReports.AutoSize = true;
            this.lbReports.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lbReports.Location = new System.Drawing.Point(7, 44);
            this.lbReports.Name = "lbReports";
            this.lbReports.Size = new System.Drawing.Size(866, 26);
            this.lbReports.TabIndex = 3;
            this.lbReports.Text = " \n ";
            // 
            // fpCharts
            // 
            this.fpCharts.DisplayScale = 0F;
            this.fpCharts.Dock = System.Windows.Forms.DockStyle.Fill;
            this.fpCharts.Location = new System.Drawing.Point(7, 47);
            this.fpCharts.Name = "fpCharts";
            this.fpCharts.Size = new System.Drawing.Size(866, 571);
            this.fpCharts.TabIndex = 1;
            this.fpCharts.MouseLeave += new System.EventHandler(this.fpCharts_MouseLeave);
            this.fpCharts.MouseMove += new System.Windows.Forms.MouseEventHandler(this.fpCharts_MouseMove);
            // 
            // rtbLog
            // 
            this.rtbLog.BackColor = System.Drawing.SystemColors.Window;
            this.rtbLog.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rtbLog.Location = new System.Drawing.Point(7, 624);
            this.rtbLog.Name = "rtbLog";
            this.rtbLog.ReadOnly = true;
            this.rtbLog.Size = new System.Drawing.Size(866, 104);
            this.rtbLog.TabIndex = 2;
            this.rtbLog.Text = "";
            // 
            // tlpStatus
            // 
            this.tlpStatus.ColumnCount = 2;
            this.tlpStatus.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpStatus.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.tlpStatus.Controls.Add(this.lbStatus, 0, 0);
            this.tlpStatus.Controls.Add(this.pbProgress, 1, 0);
            this.tlpStatus.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.tlpStatus.Location = new System.Drawing.Point(0, 735);
            this.tlpStatus.Name = "tlpStatus";
            this.tlpStatus.RowCount = 1;
            this.tlpStatus.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tlpStatus.Size = new System.Drawing.Size(1284, 26);
            this.tlpStatus.TabIndex = 1;
            // 
            // lbStatus
            // 
            this.lbStatus.AutoEllipsis = true;
            this.lbStatus.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lbStatus.Location = new System.Drawing.Point(3, 0);
            this.lbStatus.Name = "lbStatus";
            this.lbStatus.Size = new System.Drawing.Size(1072, 26);
            this.lbStatus.TabIndex = 0;
            this.lbStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // pbProgress
            // 
            this.pbProgress.Location = new System.Drawing.Point(1081, 3);
            this.pbProgress.Name = "pbProgress";
            this.pbProgress.Size = new System.Drawing.Size(200, 20);
            this.pbProgress.TabIndex = 1;
            this.pbProgress.Visible = false;
            // 
            // renderTimer
            // 
            this.renderTimer.Tick += new System.EventHandler(this.renderTimer_Tick);
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1284, 761);
            this.Controls.Add(this.splitMain);
            this.Controls.Add(this.tlpStatus);
            this.MinimumSize = new System.Drawing.Size(900, 500);
            this.Name = "MainForm";
            this.Text = "Birga";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.Shown += new System.EventHandler(this.MainForm_Shown);
            this.splitMain.Panel1.ResumeLayout(false);
            this.splitMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();
            this.splitMain.ResumeLayout(false);
            this.tlpLeft.ResumeLayout(false);
            this.tlpLeft.PerformLayout();
            this.tlpSearch.ResumeLayout(false);
            this.tlpSearch.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvCharts)).EndInit();
            this.tlpButtons.ResumeLayout(false);
            this.tlpRight.ResumeLayout(false);
            this.tlpRight.PerformLayout();
            this.tlpTop.ResumeLayout(false);
            this.tlpStatus.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.SplitContainer splitMain;
        private System.Windows.Forms.TableLayoutPanel tlpLeft;
        private System.Windows.Forms.Button btOpenFolder;
        private System.Windows.Forms.TableLayoutPanel tlpSearch;
        private System.Windows.Forms.Label lbSearch;
        private System.Windows.Forms.TextBox tbSearch;
        private System.Windows.Forms.CheckBox cbSignalsOnly;
        private System.Windows.Forms.DataGridView dgvCharts;
        private System.Windows.Forms.TableLayoutPanel tlpButtons;
        private System.Windows.Forms.Button btTrainModel;
        private System.Windows.Forms.Button btScan;
        private System.Windows.Forms.Button btSaveModel;
        private System.Windows.Forms.Button btLoadModel;
        private System.Windows.Forms.Button btUpdateReports;
        private System.Windows.Forms.Button btDescribeModel;
        private System.Windows.Forms.Button btUpdateCrypto;
        private System.Windows.Forms.TableLayoutPanel tlpRight;
        private System.Windows.Forms.TableLayoutPanel tlpTop;
        private System.Windows.Forms.Label lbReadout;
        private System.Windows.Forms.Button btYear;
        private System.Windows.Forms.Button btThreeYears;
        private System.Windows.Forms.Button btAll;
        private System.Windows.Forms.Label lbReports;
        private ScottPlot.WinForms.FormsPlot fpCharts;
        private System.Windows.Forms.RichTextBox rtbLog;
        private System.Windows.Forms.TableLayoutPanel tlpStatus;
        private System.Windows.Forms.Label lbStatus;
        private System.Windows.Forms.ProgressBar pbProgress;
        private System.Windows.Forms.Timer renderTimer;
    }
}
