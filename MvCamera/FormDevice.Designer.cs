namespace HikVisionCamera
{
    partial class FormDevice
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
            components = new System.ComponentModel.Container();
            DataGridViewCellStyle dataGridViewCellStyle1 = new DataGridViewCellStyle();
            splitContainer = new SplitContainer();
            pnlFill = new Panel();
            picCaramera = new PictureBox();
            pnlFillBottom = new Panel();
            lblFrameInfo = new Label();
            cmsFrameInfor = new ContextMenuStrip(components);
            tsmiResolution = new ToolStripMenuItem();
            tsmiThroughput = new ToolStripMenuItem();
            tsmiThrowFrameCount = new ToolStripMenuItem();
            tsmiRequestResendPacketCount = new ToolStripMenuItem();
            tsmiResendPacketCount = new ToolStripMenuItem();
            pnlFillTop = new Panel();
            tsCaramera = new ToolStrip();
            tsbStartGrabbing = new ToolStripButton();
            tsbStopGrabbing = new ToolStripButton();
            tsbCapture = new ToolStripButton();
            tsbRecording = new ToolStripSplitButton();
            tsmiRecording = new ToolStripMenuItem();
            tsmiCapture = new ToolStripMenuItem();
            tabRight = new TabControl();
            tabPage0 = new TabPage();
            dgvProperty = new DataGridView();
            colKey = new DataGridViewTextBoxColumn();
            colName = new DataGridViewTextBoxColumn();
            colValue = new DataGridViewTextBoxColumn();
            colRefresh = new DataGridViewTextBoxColumn();
            timerTriggerAuto = new System.Windows.Forms.Timer(components);
            timerParameter = new System.Windows.Forms.Timer(components);
            ((System.ComponentModel.ISupportInitialize)splitContainer).BeginInit();
            splitContainer.Panel1.SuspendLayout();
            splitContainer.Panel2.SuspendLayout();
            splitContainer.SuspendLayout();
            pnlFill.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)picCaramera).BeginInit();
            pnlFillBottom.SuspendLayout();
            cmsFrameInfor.SuspendLayout();
            pnlFillTop.SuspendLayout();
            tsCaramera.SuspendLayout();
            tabRight.SuspendLayout();
            tabPage0.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvProperty).BeginInit();
            SuspendLayout();
            // 
            // splitContainer
            // 
            splitContainer.Dock = DockStyle.Fill;
            splitContainer.Location = new Point(0, 0);
            splitContainer.Name = "splitContainer";
            // 
            // splitContainer.Panel1
            // 
            splitContainer.Panel1.Controls.Add(pnlFill);
            // 
            // splitContainer.Panel2
            // 
            splitContainer.Panel2.Controls.Add(tabRight);
            splitContainer.Size = new Size(988, 586);
            splitContainer.SplitterDistance = 696;
            splitContainer.TabIndex = 1;
            // 
            // pnlFill
            // 
            pnlFill.Controls.Add(picCaramera);
            pnlFill.Controls.Add(pnlFillBottom);
            pnlFill.Controls.Add(pnlFillTop);
            pnlFill.Dock = DockStyle.Fill;
            pnlFill.Location = new Point(0, 0);
            pnlFill.Name = "pnlFill";
            pnlFill.Size = new Size(696, 586);
            pnlFill.TabIndex = 0;
            pnlFill.Visible = false;
            // 
            // picCaramera
            // 
            picCaramera.Dock = DockStyle.Fill;
            picCaramera.Location = new Point(0, 33);
            picCaramera.Name = "picCaramera";
            picCaramera.Size = new Size(696, 522);
            picCaramera.TabIndex = 3;
            picCaramera.TabStop = false;
            picCaramera.DoubleClick += picCaramera_DoubleClick;
            // 
            // pnlFillBottom
            // 
            pnlFillBottom.Controls.Add(lblFrameInfo);
            pnlFillBottom.Dock = DockStyle.Bottom;
            pnlFillBottom.Location = new Point(0, 555);
            pnlFillBottom.Name = "pnlFillBottom";
            pnlFillBottom.Size = new Size(696, 31);
            pnlFillBottom.TabIndex = 2;
            // 
            // lblFrameInfo
            // 
            lblFrameInfo.ContextMenuStrip = cmsFrameInfor;
            lblFrameInfo.Dock = DockStyle.Fill;
            lblFrameInfo.Location = new Point(0, 0);
            lblFrameInfo.Name = "lblFrameInfo";
            lblFrameInfo.Padding = new Padding(10, 0, 0, 0);
            lblFrameInfo.Size = new Size(696, 31);
            lblFrameInfo.TabIndex = 2;
            lblFrameInfo.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // cmsFrameInfor
            // 
            cmsFrameInfor.Items.AddRange(new ToolStripItem[] { tsmiResolution, tsmiThroughput, tsmiThrowFrameCount, tsmiRequestResendPacketCount, tsmiResendPacketCount });
            cmsFrameInfor.Name = "cmsFrameInfor";
            cmsFrameInfor.ShowCheckMargin = true;
            cmsFrameInfor.ShowImageMargin = false;
            cmsFrameInfor.Size = new Size(149, 114);
            // 
            // tsmiResolution
            // 
            tsmiResolution.Checked = true;
            tsmiResolution.CheckOnClick = true;
            tsmiResolution.CheckState = CheckState.Checked;
            tsmiResolution.Name = "tsmiResolution";
            tsmiResolution.Size = new Size(148, 22);
            tsmiResolution.Text = "分辨率";
            // 
            // tsmiThroughput
            // 
            tsmiThroughput.Checked = true;
            tsmiThroughput.CheckOnClick = true;
            tsmiThroughput.CheckState = CheckState.Checked;
            tsmiThroughput.Name = "tsmiThroughput";
            tsmiThroughput.Size = new Size(148, 22);
            tsmiThroughput.Text = "带宽";
            // 
            // tsmiThrowFrameCount
            // 
            tsmiThrowFrameCount.Checked = true;
            tsmiThrowFrameCount.CheckState = CheckState.Checked;
            tsmiThrowFrameCount.Name = "tsmiThrowFrameCount";
            tsmiThrowFrameCount.Size = new Size(148, 22);
            tsmiThrowFrameCount.Text = "丢包数";
            // 
            // tsmiRequestResendPacketCount
            // 
            tsmiRequestResendPacketCount.CheckOnClick = true;
            tsmiRequestResendPacketCount.Name = "tsmiRequestResendPacketCount";
            tsmiRequestResendPacketCount.Size = new Size(148, 22);
            tsmiRequestResendPacketCount.Text = "请求重发包数";
            // 
            // tsmiResendPacketCount
            // 
            tsmiResendPacketCount.CheckOnClick = true;
            tsmiResendPacketCount.Name = "tsmiResendPacketCount";
            tsmiResendPacketCount.Size = new Size(148, 22);
            tsmiResendPacketCount.Text = "重发包数";
            // 
            // pnlFillTop
            // 
            pnlFillTop.AutoSize = true;
            pnlFillTop.Controls.Add(tsCaramera);
            pnlFillTop.Dock = DockStyle.Top;
            pnlFillTop.Location = new Point(0, 0);
            pnlFillTop.Name = "pnlFillTop";
            pnlFillTop.Size = new Size(696, 33);
            pnlFillTop.TabIndex = 0;
            // 
            // tsCaramera
            // 
            tsCaramera.Dock = DockStyle.Fill;
            tsCaramera.Items.AddRange(new ToolStripItem[] { tsbStartGrabbing, tsbStopGrabbing, tsbCapture, tsbRecording });
            tsCaramera.Location = new Point(0, 0);
            tsCaramera.Name = "tsCaramera";
            tsCaramera.Size = new Size(696, 33);
            tsCaramera.TabIndex = 1;
            tsCaramera.Text = "toolStrip1";
            // 
            // tsbStartGrabbing
            // 
            tsbStartGrabbing.AutoSize = false;
            tsbStartGrabbing.DisplayStyle = ToolStripItemDisplayStyle.Image;
            tsbStartGrabbing.Image = Properties.Resources.play;
            tsbStartGrabbing.ImageTransparentColor = Color.Magenta;
            tsbStartGrabbing.Margin = new Padding(0, 1, 0, 0);
            tsbStartGrabbing.Name = "tsbStartGrabbing";
            tsbStartGrabbing.Size = new Size(32, 32);
            tsbStartGrabbing.Text = "开始采集";
            tsbStartGrabbing.Click += tsbGrabbing_Click;
            // 
            // tsbStopGrabbing
            // 
            tsbStopGrabbing.AutoSize = false;
            tsbStopGrabbing.DisplayStyle = ToolStripItemDisplayStyle.Image;
            tsbStopGrabbing.Image = Properties.Resources.stop;
            tsbStopGrabbing.ImageTransparentColor = Color.Magenta;
            tsbStopGrabbing.Margin = new Padding(0, 1, 0, 0);
            tsbStopGrabbing.Name = "tsbStopGrabbing";
            tsbStopGrabbing.Size = new Size(32, 32);
            tsbStopGrabbing.Text = "停止采集";
            tsbStopGrabbing.Visible = false;
            tsbStopGrabbing.Click += tsbGrabbing_Click;
            // 
            // tsbCapture
            // 
            tsbCapture.AutoSize = false;
            tsbCapture.DisplayStyle = ToolStripItemDisplayStyle.Image;
            tsbCapture.Enabled = false;
            tsbCapture.Image = Properties.Resources.camera;
            tsbCapture.ImageTransparentColor = Color.Magenta;
            tsbCapture.Margin = new Padding(0, 1, 0, 0);
            tsbCapture.Name = "tsbCapture";
            tsbCapture.Size = new Size(32, 32);
            tsbCapture.Text = "抓怕图像";
            tsbCapture.ToolTipText = "抓怕图像";
            tsbCapture.Click += tsbCapture_Click;
            // 
            // tsbRecording
            // 
            tsbRecording.AutoSize = false;
            tsbRecording.DisplayStyle = ToolStripItemDisplayStyle.Image;
            tsbRecording.DropDownItems.AddRange(new ToolStripItem[] { tsmiRecording, tsmiCapture });
            tsbRecording.Enabled = false;
            tsbRecording.Image = Properties.Resources.video;
            tsbRecording.ImageTransparentColor = Color.Magenta;
            tsbRecording.Margin = new Padding(0, 1, 0, 0);
            tsbRecording.Name = "tsbRecording";
            tsbRecording.Size = new Size(32, 32);
            tsbRecording.Text = "开始录像";
            tsbRecording.ToolTipText = "开始录像";
            tsbRecording.ButtonClick += tsbRecording_ButtonClick;
            // 
            // tsmiRecording
            // 
            tsmiRecording.Image = Properties.Resources.video;
            tsmiRecording.Name = "tsmiRecording";
            tsmiRecording.Size = new Size(148, 22);
            tsmiRecording.Text = "开始录像";
            tsmiRecording.Visible = false;
            tsmiRecording.Click += tsmiRecording_Click;
            // 
            // tsmiCapture
            // 
            tsmiCapture.Image = Properties.Resources.capture;
            tsmiCapture.Name = "tsmiCapture";
            tsmiCapture.Size = new Size(148, 22);
            tsmiCapture.Text = "自动抓拍图像";
            tsmiCapture.ToolTipText = "自动抓拍图像";
            tsmiCapture.Click += tsmiCapture_Click;
            // 
            // tabRight
            // 
            tabRight.Controls.Add(tabPage0);
            tabRight.Dock = DockStyle.Fill;
            tabRight.Location = new Point(0, 0);
            tabRight.Name = "tabRight";
            tabRight.SelectedIndex = 0;
            tabRight.Size = new Size(288, 586);
            tabRight.TabIndex = 2;
            tabRight.Selected += tabRight_SelectedAsync;
            // 
            // tabPage0
            // 
            tabPage0.Controls.Add(dgvProperty);
            tabPage0.Location = new Point(4, 26);
            tabPage0.Name = "tabPage0";
            tabPage0.Padding = new Padding(3);
            tabPage0.Size = new Size(280, 556);
            tabPage0.TabIndex = 0;
            tabPage0.UseVisualStyleBackColor = true;
            // 
            // dgvProperty
            // 
            dgvProperty.AllowUserToAddRows = false;
            dgvProperty.AllowUserToDeleteRows = false;
            dgvProperty.BackgroundColor = SystemColors.Control;
            dgvProperty.BorderStyle = BorderStyle.None;
            dgvProperty.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvProperty.Columns.AddRange(new DataGridViewColumn[] { colKey, colName, colValue, colRefresh });
            dataGridViewCellStyle1.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle1.BackColor = SystemColors.Window;
            dataGridViewCellStyle1.Font = new Font("Microsoft YaHei UI", 9F);
            dataGridViewCellStyle1.ForeColor = SystemColors.ControlText;
            dataGridViewCellStyle1.SelectionBackColor = SystemColors.Highlight;
            dataGridViewCellStyle1.SelectionForeColor = SystemColors.HighlightText;
            dataGridViewCellStyle1.WrapMode = DataGridViewTriState.False;
            dgvProperty.DefaultCellStyle = dataGridViewCellStyle1;
            dgvProperty.Location = new Point(6, 72);
            dgvProperty.Name = "dgvProperty";
            dgvProperty.RowHeadersVisible = false;
            dgvProperty.ScrollBars = ScrollBars.Horizontal;
            dgvProperty.Size = new Size(264, 203);
            dgvProperty.TabIndex = 3;
            dgvProperty.Visible = false;
            dgvProperty.CellClick += dgvProperty_CellClick;
            dgvProperty.CellContentClick += dgvProperty_CellContentClick;
            dgvProperty.CellValueChanged += dgvProperty_CellValueChanged;
            dgvProperty.CurrentCellDirtyStateChanged += dgvProperty_CurrentCellDirtyStateChanged;
            // 
            // colKey
            // 
            colKey.HeaderText = "键";
            colKey.Name = "colKey";
            colKey.Visible = false;
            // 
            // colName
            // 
            colName.HeaderText = "属性";
            colName.Name = "colName";
            colName.ReadOnly = true;
            colName.SortMode = DataGridViewColumnSortMode.NotSortable;
            colName.Width = 120;
            // 
            // colValue
            // 
            colValue.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colValue.HeaderText = "值";
            colValue.Name = "colValue";
            colValue.SortMode = DataGridViewColumnSortMode.NotSortable;
            // 
            // colRefresh
            // 
            colRefresh.HeaderText = "刷新";
            colRefresh.Name = "colRefresh";
            colRefresh.Visible = false;
            colRefresh.Width = 55;
            // 
            // timerTriggerAuto
            // 
            timerTriggerAuto.Interval = 1000;
            timerTriggerAuto.Tick += timerTriggerAuto_Tick;
            // 
            // timerParameter
            // 
            timerParameter.Interval = 1000;
            timerParameter.Tick += timerParameter_Tick;
            // 
            // FormDevice
            // 
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(988, 586);
            Controls.Add(splitContainer);
            Name = "FormDevice";
            Text = "FormDevice";
            FormClosing += FormDevice_FormClosing;
            splitContainer.Panel1.ResumeLayout(false);
            splitContainer.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitContainer).EndInit();
            splitContainer.ResumeLayout(false);
            pnlFill.ResumeLayout(false);
            pnlFill.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)picCaramera).EndInit();
            pnlFillBottom.ResumeLayout(false);
            cmsFrameInfor.ResumeLayout(false);
            pnlFillTop.ResumeLayout(false);
            pnlFillTop.PerformLayout();
            tsCaramera.ResumeLayout(false);
            tsCaramera.PerformLayout();
            tabRight.ResumeLayout(false);
            tabPage0.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvProperty).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private SplitContainer splitContainer;
        private Panel pnlFill;
        private PictureBox picCaramera;
        private Panel pnlFillBottom;
        private Panel pnlFillTop;
        private ToolStrip tsCaramera;
        private ToolStripButton tsbStartGrabbing;
        private ToolStripButton tsbStopGrabbing;
        private ToolStripButton tsbCapture;
        private ToolStripSplitButton tsbRecording;
        private ToolStripMenuItem tsmiRecording;
        private ToolStripMenuItem tsmiCapture;
        private TabControl tabRight;
        private TabPage tabPage0;
        private DataGridView dgvProperty;
        private DataGridViewTextBoxColumn colKey;
        private DataGridViewTextBoxColumn colName;
        private DataGridViewTextBoxColumn colValue;
        private DataGridViewTextBoxColumn colRefresh;
        private System.Windows.Forms.Timer timerTriggerAuto;
        private System.Windows.Forms.Timer timerParameter;
        private Label lblFrameInfo;
        private ContextMenuStrip cmsFrameInfor;
        private ToolStripMenuItem tsmiResolution;
        private ToolStripMenuItem tsmiThroughput;
        private ToolStripMenuItem tsmiThrowFrameCount;
        private ToolStripMenuItem tsmiRequestResendPacketCount;
        private ToolStripMenuItem tsmiResendPacketCount;
    }
}