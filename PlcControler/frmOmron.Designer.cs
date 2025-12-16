namespace PlcController
{
    partial class frmOmron
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            DataGridViewCellStyle dataGridViewCellStyle1 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle2 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle3 = new DataGridViewCellStyle();
            pnlTop = new Panel();
            btnBatch = new Button();
            txtAddress = new TextBox();
            btnSetValue = new Button();
            cmbValueType = new ComboBox();
            cmbDisplayType = new ComboBox();
            lblDisplayType = new Label();
            chkAllTerminal = new CheckBox();
            cmbTerminal = new ComboBox();
            cmbBatch = new ComboBox();
            lblDbBlock = new Label();
            cmbDbBlock = new ComboBox();
            cmbType = new ComboBox();
            lblType = new Label();
            txtName = new TextBox();
            lblName = new Label();
            btnSearch = new Button();
            btnWrite = new Button();
            btnRead = new Button();
            lblTerminal = new Label();
            pnlBottom = new Panel();
            pnlBottomRight = new Panel();
            progressBar = new ProgressBar();
            lblActive = new Label();
            lblConsuming = new Label();
            pnlBottomLeft = new Panel();
            lblCount = new Label();
            pnlFill = new Panel();
            chkAll = new CheckBox();
            dgvFill = new DataGridView();
            timer = new System.Windows.Forms.Timer(components);
            colCheck = new DataGridViewCheckBoxColumn();
            colColumn = new DataGridViewTextBoxColumn();
            colName = new DataGridViewTextBoxColumn();
            colType = new DataGridViewComboBoxColumn();
            colOffset = new DataGridViewTextBoxColumn();
            colSize = new DataGridViewTextBoxColumn();
            colValue = new DataGridViewTextBoxColumn();
            colSourceValue = new DataGridViewTextBoxColumn();
            colTimestamp = new DataGridViewTextBoxColumn();
            colUpdateCount = new DataGridViewTextBoxColumn();
            colAdd = new DataGridViewButtonColumn();
            colRemove = new DataGridViewButtonColumn();
            pnlTop.SuspendLayout();
            pnlBottom.SuspendLayout();
            pnlBottomRight.SuspendLayout();
            pnlBottomLeft.SuspendLayout();
            pnlFill.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvFill).BeginInit();
            SuspendLayout();
            // 
            // pnlTop
            // 
            pnlTop.Controls.Add(btnBatch);
            pnlTop.Controls.Add(txtAddress);
            pnlTop.Controls.Add(btnSetValue);
            pnlTop.Controls.Add(cmbValueType);
            pnlTop.Controls.Add(cmbDisplayType);
            pnlTop.Controls.Add(lblDisplayType);
            pnlTop.Controls.Add(chkAllTerminal);
            pnlTop.Controls.Add(cmbTerminal);
            pnlTop.Controls.Add(cmbBatch);
            pnlTop.Controls.Add(lblDbBlock);
            pnlTop.Controls.Add(cmbDbBlock);
            pnlTop.Controls.Add(cmbType);
            pnlTop.Controls.Add(lblType);
            pnlTop.Controls.Add(txtName);
            pnlTop.Controls.Add(lblName);
            pnlTop.Controls.Add(btnSearch);
            pnlTop.Controls.Add(btnWrite);
            pnlTop.Controls.Add(btnRead);
            pnlTop.Controls.Add(lblTerminal);
            pnlTop.Dock = DockStyle.Top;
            pnlTop.Location = new Point(0, 0);
            pnlTop.Name = "pnlTop";
            pnlTop.Size = new Size(966, 94);
            pnlTop.TabIndex = 1;
            // 
            // btnBatch
            // 
            btnBatch.Location = new Point(887, 11);
            btnBatch.Name = "btnBatch";
            btnBatch.Size = new Size(75, 33);
            btnBatch.TabIndex = 7;
            btnBatch.Text = "批处理(&B)";
            btnBatch.UseVisualStyleBackColor = true;
            btnBatch.Visible = false;
            btnBatch.Click += btnBatch_Click;
            // 
            // txtAddress
            // 
            txtAddress.Location = new Point(84, 16);
            txtAddress.Name = "txtAddress";
            txtAddress.Size = new Size(164, 23);
            txtAddress.TabIndex = 19;
            txtAddress.Visible = false;
            // 
            // btnSetValue
            // 
            btnSetValue.Location = new Point(600, 50);
            btnSetValue.Name = "btnSetValue";
            btnSetValue.Size = new Size(75, 33);
            btnSetValue.TabIndex = 12;
            btnSetValue.Text = "设置值(&S)";
            btnSetValue.UseVisualStyleBackColor = true;
            btnSetValue.Click += btnSetValue_Click;
            // 
            // cmbValueType
            // 
            cmbValueType.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbValueType.FormattingEnabled = true;
            cmbValueType.Items.AddRange(new object[] { "初始值", "最大值", "自动" });
            cmbValueType.Location = new Point(519, 54);
            cmbValueType.Name = "cmbValueType";
            cmbValueType.Size = new Size(75, 25);
            cmbValueType.TabIndex = 11;
            // 
            // cmbDisplayType
            // 
            cmbDisplayType.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbDisplayType.FormattingEnabled = true;
            cmbDisplayType.Items.AddRange(new object[] { "Char", "Hex", "Dec", "String" });
            cmbDisplayType.Location = new Point(794, 54);
            cmbDisplayType.Name = "cmbDisplayType";
            cmbDisplayType.Size = new Size(75, 25);
            cmbDisplayType.TabIndex = 13;
            cmbDisplayType.SelectedIndexChanged += cmbDisplayType_SelectedIndexChanged;
            // 
            // lblDisplayType
            // 
            lblDisplayType.AutoSize = true;
            lblDisplayType.Location = new Point(720, 59);
            lblDisplayType.Name = "lblDisplayType";
            lblDisplayType.Size = new Size(68, 17);
            lblDisplayType.TabIndex = 18;
            lblDisplayType.Text = "表示类型：";
            // 
            // chkAllTerminal
            // 
            chkAllTerminal.AutoSize = true;
            chkAllTerminal.Location = new Point(794, 17);
            chkAllTerminal.Name = "chkAllTerminal";
            chkAllTerminal.Size = new Size(87, 21);
            chkAllTerminal.TabIndex = 6;
            chkAllTerminal.Text = "全设备写入";
            chkAllTerminal.UseVisualStyleBackColor = true;
            chkAllTerminal.Visible = false;
            // 
            // cmbTerminal
            // 
            cmbTerminal.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTerminal.FormattingEnabled = true;
            cmbTerminal.Location = new Point(84, 15);
            cmbTerminal.Name = "cmbTerminal";
            cmbTerminal.Size = new Size(164, 25);
            cmbTerminal.TabIndex = 1;
            cmbTerminal.SelectedIndexChanged += cmbTerminal_SelectedIndexChanged;
            // 
            // cmbBatch
            // 
            cmbBatch.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbBatch.FormattingEnabled = true;
            cmbBatch.Items.AddRange(new object[] { "批量标签处理", "单个标签处理", "实时监控处理" });
            cmbBatch.Location = new Point(681, 15);
            cmbBatch.Name = "cmbBatch";
            cmbBatch.Size = new Size(97, 25);
            cmbBatch.TabIndex = 5;
            cmbBatch.SelectedIndexChanged += cmbBatch_SelectedIndexChanged;
            // 
            // lblDbBlock
            // 
            lblDbBlock.AutoSize = true;
            lblDbBlock.Font = new Font("Microsoft YaHei UI", 10F);
            lblDbBlock.Location = new Point(254, 17);
            lblDbBlock.Name = "lblDbBlock";
            lblDbBlock.Size = new Size(57, 20);
            lblDbBlock.TabIndex = 17;
            lblDbBlock.Text = "DB块：";
            // 
            // cmbDbBlock
            // 
            cmbDbBlock.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbDbBlock.FormattingEnabled = true;
            cmbDbBlock.Location = new Point(311, 15);
            cmbDbBlock.Name = "cmbDbBlock";
            cmbDbBlock.Size = new Size(202, 25);
            cmbDbBlock.TabIndex = 2;
            cmbDbBlock.SelectedIndexChanged += cmbDbBlock_SelectedIndexChanged;
            // 
            // cmbType
            // 
            cmbType.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbType.FormattingEnabled = true;
            cmbType.ItemHeight = 17;
            cmbType.Items.AddRange(new object[] { "", "BOOL", "BYTE", "CHAR", "INT", "SINT", "DINT", "LINT", "UINT", "USINT", "UDINT", "ULINT", "REAL", "LREAL", "WORD", "DWORD", "LWORD", "STRING", "DATE", "TIME", "DATETIME", "DTL" });
            cmbType.Location = new Point(311, 54);
            cmbType.Name = "cmbType";
            cmbType.Size = new Size(121, 25);
            cmbType.TabIndex = 9;
            // 
            // lblType
            // 
            lblType.AutoSize = true;
            lblType.Font = new Font("Microsoft YaHei UI", 10F);
            lblType.Location = new Point(260, 56);
            lblType.Name = "lblType";
            lblType.Size = new Size(51, 20);
            lblType.TabIndex = 15;
            lblType.Text = "类型：";
            // 
            // txtName
            // 
            txtName.Font = new Font("Microsoft YaHei UI", 10F);
            txtName.Location = new Point(84, 54);
            txtName.Name = "txtName";
            txtName.Size = new Size(164, 24);
            txtName.TabIndex = 8;
            // 
            // lblName
            // 
            lblName.AutoSize = true;
            lblName.Font = new Font("Microsoft YaHei UI", 10F);
            lblName.Location = new Point(27, 56);
            lblName.Name = "lblName";
            lblName.Size = new Size(51, 20);
            lblName.TabIndex = 13;
            lblName.Text = "标签：";
            // 
            // btnSearch
            // 
            btnSearch.Location = new Point(438, 50);
            btnSearch.Name = "btnSearch";
            btnSearch.Size = new Size(75, 33);
            btnSearch.TabIndex = 10;
            btnSearch.Text = "检索";
            btnSearch.UseVisualStyleBackColor = true;
            btnSearch.Click += btnSearch_Click;
            // 
            // btnWrite
            // 
            btnWrite.Location = new Point(600, 11);
            btnWrite.Name = "btnWrite";
            btnWrite.Size = new Size(75, 33);
            btnWrite.TabIndex = 4;
            btnWrite.Text = "写入(&W)";
            btnWrite.UseVisualStyleBackColor = true;
            btnWrite.Click += btnWrite_Click;
            // 
            // btnRead
            // 
            btnRead.Location = new Point(519, 11);
            btnRead.Name = "btnRead";
            btnRead.Size = new Size(75, 33);
            btnRead.TabIndex = 3;
            btnRead.Text = "读取(&R)";
            btnRead.UseVisualStyleBackColor = true;
            btnRead.Click += btnRead_Click;
            // 
            // lblTerminal
            // 
            lblTerminal.AutoSize = true;
            lblTerminal.Font = new Font("Microsoft YaHei UI", 10F);
            lblTerminal.Location = new Point(27, 17);
            lblTerminal.Name = "lblTerminal";
            lblTerminal.Size = new Size(51, 20);
            lblTerminal.TabIndex = 5;
            lblTerminal.Text = "设备：";
            // 
            // pnlBottom
            // 
            pnlBottom.Controls.Add(pnlBottomRight);
            pnlBottom.Controls.Add(pnlBottomLeft);
            pnlBottom.Dock = DockStyle.Bottom;
            pnlBottom.Location = new Point(0, 529);
            pnlBottom.Name = "pnlBottom";
            pnlBottom.Size = new Size(966, 31);
            pnlBottom.TabIndex = 3;
            // 
            // pnlBottomRight
            // 
            pnlBottomRight.Controls.Add(progressBar);
            pnlBottomRight.Controls.Add(lblActive);
            pnlBottomRight.Controls.Add(lblConsuming);
            pnlBottomRight.Dock = DockStyle.Right;
            pnlBottomRight.Location = new Point(533, 0);
            pnlBottomRight.Name = "pnlBottomRight";
            pnlBottomRight.Size = new Size(433, 31);
            pnlBottomRight.TabIndex = 2;
            // 
            // progressBar
            // 
            progressBar.Dock = DockStyle.Fill;
            progressBar.Location = new Point(98, 0);
            progressBar.Name = "progressBar";
            progressBar.Size = new Size(169, 31);
            progressBar.TabIndex = 6;
            // 
            // lblActive
            // 
            lblActive.Dock = DockStyle.Left;
            lblActive.Location = new Point(0, 0);
            lblActive.Name = "lblActive";
            lblActive.RightToLeft = RightToLeft.Yes;
            lblActive.Size = new Size(98, 31);
            lblActive.TabIndex = 5;
            lblActive.TextAlign = ContentAlignment.MiddleLeft;
            lblActive.TextChanged += lblActive_TextChanged;
            // 
            // lblConsuming
            // 
            lblConsuming.Dock = DockStyle.Right;
            lblConsuming.Location = new Point(267, 0);
            lblConsuming.Name = "lblConsuming";
            lblConsuming.Size = new Size(166, 31);
            lblConsuming.TabIndex = 3;
            lblConsuming.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // pnlBottomLeft
            // 
            pnlBottomLeft.Controls.Add(lblCount);
            pnlBottomLeft.Dock = DockStyle.Left;
            pnlBottomLeft.Location = new Point(0, 0);
            pnlBottomLeft.Name = "pnlBottomLeft";
            pnlBottomLeft.Size = new Size(200, 31);
            pnlBottomLeft.TabIndex = 1;
            // 
            // lblCount
            // 
            lblCount.Dock = DockStyle.Fill;
            lblCount.Location = new Point(0, 0);
            lblCount.Name = "lblCount";
            lblCount.Size = new Size(200, 31);
            lblCount.TabIndex = 2;
            lblCount.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // pnlFill
            // 
            pnlFill.Controls.Add(chkAll);
            pnlFill.Controls.Add(dgvFill);
            pnlFill.Dock = DockStyle.Fill;
            pnlFill.Location = new Point(0, 94);
            pnlFill.Name = "pnlFill";
            pnlFill.Size = new Size(966, 435);
            pnlFill.TabIndex = 7;
            // 
            // chkAll
            // 
            chkAll.AutoSize = true;
            chkAll.Location = new Point(39, 7);
            chkAll.Name = "chkAll";
            chkAll.Size = new Size(15, 14);
            chkAll.TabIndex = 8;
            chkAll.TabStop = false;
            chkAll.UseVisualStyleBackColor = true;
            chkAll.CheckedChanged += chkAll_CheckedChanged;
            // 
            // dgvFill
            // 
            dgvFill.AllowUserToAddRows = false;
            dgvFill.AllowUserToDeleteRows = false;
            dataGridViewCellStyle1.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dataGridViewCellStyle1.BackColor = SystemColors.Control;
            dataGridViewCellStyle1.Font = new Font("Microsoft YaHei UI", 9F);
            dataGridViewCellStyle1.ForeColor = SystemColors.WindowText;
            dataGridViewCellStyle1.SelectionBackColor = SystemColors.Highlight;
            dataGridViewCellStyle1.SelectionForeColor = SystemColors.HighlightText;
            dataGridViewCellStyle1.WrapMode = DataGridViewTriState.True;
            dgvFill.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
            dgvFill.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvFill.Columns.AddRange(new DataGridViewColumn[] { colCheck, colColumn, colName, colType, colOffset, colSize, colValue, colSourceValue, colTimestamp, colUpdateCount, colAdd, colRemove });
            dgvFill.Dock = DockStyle.Fill;
            dgvFill.Location = new Point(0, 0);
            dgvFill.Name = "dgvFill";
            dgvFill.RowHeadersWidth = 30;
            dgvFill.Size = new Size(966, 435);
            dgvFill.TabIndex = 30;
            dgvFill.TabStop = false;
            dgvFill.CellContentClick += dgvFill_CellContentClick;
            dgvFill.CellValidating += dgvFill_CellValidating;
            dgvFill.CellValueChanged += dgvFill_CellValueChanged;
            dgvFill.CurrentCellChanged += dgvFill_CurrentCellChanged;
            dgvFill.RowPostPaint += dgvFill_RowPostPaint;
            dgvFill.RowsAdded += dgvFill_RowsAdded;
            dgvFill.RowsRemoved += dgvFill_RowsRemoved;
            dgvFill.KeyDown += dgvFill_KeyDown;
            // 
            // timer
            // 
            timer.Interval = 1000;
            timer.Tick += timer_Tick;
            // 
            // colCheck
            // 
            colCheck.HeaderText = "";
            colCheck.MinimumWidth = 8;
            colCheck.Name = "colCheck";
            colCheck.Resizable = DataGridViewTriState.False;
            colCheck.Width = 30;
            // 
            // colColumn
            // 
            colColumn.HeaderText = "标签";
            colColumn.MinimumWidth = 8;
            colColumn.Name = "colColumn";
            colColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
            colColumn.Width = 300;
            // 
            // colName
            // 
            colName.HeaderText = "名称";
            colName.MinimumWidth = 8;
            colName.Name = "colName";
            colName.ReadOnly = true;
            colName.Visible = false;
            colName.Width = 150;
            // 
            // colType
            // 
            colType.HeaderText = "类型";
            colType.Items.AddRange(new object[] { "BOOL", "BYTE", "CHAR", "INT", "SINT", "DINT", "LINT", "UINT", "USINT", "UDINT", "ULINT", "REAL", "LREAL", "WORD", "DWORD", "LWORD", "STRING", "DATE", "TIME", "DATETIME", "DTL" });
            colType.MinimumWidth = 8;
            colType.Name = "colType";
            colType.ReadOnly = true;
            colType.Width = 150;
            // 
            // colOffset
            // 
            colOffset.HeaderText = "偏移量";
            colOffset.MinimumWidth = 8;
            colOffset.Name = "colOffset";
            colOffset.ReadOnly = true;
            colOffset.SortMode = DataGridViewColumnSortMode.NotSortable;
            colOffset.Visible = false;
            colOffset.Width = 70;
            // 
            // colSize
            // 
            colSize.HeaderText = "长度";
            colSize.MinimumWidth = 8;
            colSize.Name = "colSize";
            colSize.ReadOnly = true;
            // 
            // colValue
            // 
            colValue.HeaderText = "值";
            colValue.MinimumWidth = 8;
            colValue.Name = "colValue";
            colValue.SortMode = DataGridViewColumnSortMode.NotSortable;
            colValue.Width = 300;
            // 
            // colSourceValue
            // 
            colSourceValue.HeaderText = "原值";
            colSourceValue.MinimumWidth = 8;
            colSourceValue.Name = "colSourceValue";
            colSourceValue.Visible = false;
            colSourceValue.Width = 150;
            // 
            // colTimestamp
            // 
            colTimestamp.HeaderText = "时间戳";
            colTimestamp.Name = "colTimestamp";
            colTimestamp.ReadOnly = true;
            // 
            // colUpdateCount
            // 
            colUpdateCount.HeaderText = "更新";
            colUpdateCount.Name = "colUpdateCount";
            colUpdateCount.ReadOnly = true;
            colUpdateCount.Width = 60;
            // 
            // colAdd
            // 
            dataGridViewCellStyle2.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dataGridViewCellStyle2.NullValue = "插入";
            colAdd.DefaultCellStyle = dataGridViewCellStyle2;
            colAdd.HeaderText = "";
            colAdd.MinimumWidth = 8;
            colAdd.Name = "colAdd";
            colAdd.Resizable = DataGridViewTriState.False;
            colAdd.Visible = false;
            colAdd.Width = 50;
            // 
            // colRemove
            // 
            dataGridViewCellStyle3.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dataGridViewCellStyle3.NullValue = "删除";
            colRemove.DefaultCellStyle = dataGridViewCellStyle3;
            colRemove.HeaderText = "";
            colRemove.MinimumWidth = 8;
            colRemove.Name = "colRemove";
            colRemove.Resizable = DataGridViewTriState.False;
            colRemove.Visible = false;
            colRemove.Width = 50;
            // 
            // frmOmron
            // 
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(966, 560);
            Controls.Add(pnlFill);
            Controls.Add(pnlBottom);
            Controls.Add(pnlTop);
            Name = "frmOmron";
            Text = "PLC";
            Load += frmMain_Load;
            pnlTop.ResumeLayout(false);
            pnlTop.PerformLayout();
            pnlBottom.ResumeLayout(false);
            pnlBottomRight.ResumeLayout(false);
            pnlBottomLeft.ResumeLayout(false);
            pnlFill.ResumeLayout(false);
            pnlFill.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)dgvFill).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private Panel pnlTop;
        private ComboBox cmbType;
        private Label lblType;
        private TextBox txtName;
        private Label lblName;
        private Button btnSearch;
        private Button btnWrite;
        private Button btnRead;
        private Label lblTerminal;
        private ComboBox cmbDbBlock;
        private Label lblDbBlock;
        private Panel pnlBottom;
        private Panel pnlBottomRight;
        private ProgressBar progressBar;
        private Label lblActive;
        private Label lblConsuming;
        private Panel pnlBottomLeft;
        private Label lblCount;
        private Panel pnlFill;
        private CheckBox chkAll;
        private DataGridView dgvFill;
        private ComboBox cmbBatch;
        private ComboBox cmbTerminal;
        private Button btnBatch;
        private CheckBox chkAllTerminal;
        private ComboBox cmbDisplayType;
        private Label lblDisplayType;
        private ComboBox cmbValueType;
        private Button btnSetValue;
        private TextBox txtAddress;
        private System.Windows.Forms.Timer timer;
        private DataGridViewCheckBoxColumn colCheck;
        private DataGridViewTextBoxColumn colColumn;
        private DataGridViewTextBoxColumn colName;
        private DataGridViewComboBoxColumn colType;
        private DataGridViewTextBoxColumn colOffset;
        private DataGridViewTextBoxColumn colSize;
        private DataGridViewTextBoxColumn colValue;
        private DataGridViewTextBoxColumn colSourceValue;
        private DataGridViewTextBoxColumn colTimestamp;
        private DataGridViewTextBoxColumn colUpdateCount;
        private DataGridViewButtonColumn colAdd;
        private DataGridViewButtonColumn colRemove;
    }
}