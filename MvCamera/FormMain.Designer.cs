namespace HikVisionCamera
{
    partial class FormMain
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
            Menu = new MenuStrip();
            tsmiOperate = new ToolStripMenuItem();
            tsmiFindDevice = new ToolStripMenuItem();
            tsmiOpenDevice = new ToolStripMenuItem();
            tsmiCloseDevice = new ToolStripMenuItem();
            tsmiExit = new ToolStripMenuItem();
            tsmiOption = new ToolStripMenuItem();
            pnlTop = new Panel();
            pnlBottom = new Panel();
            splFill = new SplitContainer();
            splLeft = new SplitContainer();
            treeLeft = new TreeView();
            pnlDeviceInfo = new Panel();
            txtDeviceVersion = new TextBox();
            txtSerialNumber = new TextBox();
            txtModelName = new TextBox();
            txtManufacturerName = new TextBox();
            txtGateWay = new TextBox();
            txtSubnetMask = new TextBox();
            txtIP = new TextBox();
            txtMac = new TextBox();
            txtUserDefinedName = new TextBox();
            lblDeviceVersion = new Label();
            lblSerialNumber = new Label();
            lblModelName = new Label();
            lblManufacturerName = new Label();
            lblGateWay = new Label();
            lblSubnetMask = new Label();
            lblIP = new Label();
            lblMac = new Label();
            lblUserDefinedName = new Label();
            lblDeviceInfo = new Label();
            timerDeviceList = new System.Windows.Forms.Timer(components);
            Menu.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splFill).BeginInit();
            splFill.Panel1.SuspendLayout();
            splFill.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splLeft).BeginInit();
            splLeft.Panel1.SuspendLayout();
            splLeft.Panel2.SuspendLayout();
            splLeft.SuspendLayout();
            pnlDeviceInfo.SuspendLayout();
            SuspendLayout();
            // 
            // Menu
            // 
            Menu.Items.AddRange(new ToolStripItem[] { tsmiOperate, tsmiOption });
            Menu.Location = new Point(0, 0);
            Menu.Name = "Menu";
            Menu.Size = new Size(1277, 25);
            Menu.TabIndex = 0;
            Menu.Text = "menuStrip1";
            // 
            // tsmiOperate
            // 
            tsmiOperate.DropDownItems.AddRange(new ToolStripItem[] { tsmiFindDevice, tsmiOpenDevice, tsmiCloseDevice, tsmiExit });
            tsmiOperate.Name = "tsmiOperate";
            tsmiOperate.Size = new Size(44, 21);
            tsmiOperate.Text = "操作";
            // 
            // tsmiFindDevice
            // 
            tsmiFindDevice.Name = "tsmiFindDevice";
            tsmiFindDevice.ShortcutKeys = Keys.Control | Keys.F;
            tsmiFindDevice.Size = new Size(174, 22);
            tsmiFindDevice.Text = "查找设备";
            tsmiFindDevice.Click += tsmiFindDevice_Click;
            // 
            // tsmiOpenDevice
            // 
            tsmiOpenDevice.Name = "tsmiOpenDevice";
            tsmiOpenDevice.ShortcutKeys = Keys.Control | Keys.F1;
            tsmiOpenDevice.Size = new Size(174, 22);
            tsmiOpenDevice.Text = "打开设备";
            tsmiOpenDevice.Click += tsmiOpenDevice_Click;
            // 
            // tsmiCloseDevice
            // 
            tsmiCloseDevice.Name = "tsmiCloseDevice";
            tsmiCloseDevice.ShortcutKeys = Keys.Control | Keys.F2;
            tsmiCloseDevice.Size = new Size(174, 22);
            tsmiCloseDevice.Text = "关闭设备";
            tsmiCloseDevice.Click += tsmiCloseDevice_Click;
            // 
            // tsmiExit
            // 
            tsmiExit.Name = "tsmiExit";
            tsmiExit.ShortcutKeys = Keys.Control | Keys.Q;
            tsmiExit.Size = new Size(174, 22);
            tsmiExit.Text = "退出";
            // 
            // tsmiOption
            // 
            tsmiOption.Name = "tsmiOption";
            tsmiOption.Size = new Size(44, 21);
            tsmiOption.Text = "设置";
            // 
            // pnlTop
            // 
            pnlTop.Dock = DockStyle.Top;
            pnlTop.Location = new Point(0, 25);
            pnlTop.Name = "pnlTop";
            pnlTop.Size = new Size(1277, 37);
            pnlTop.TabIndex = 1;
            pnlTop.Visible = false;
            // 
            // pnlBottom
            // 
            pnlBottom.Dock = DockStyle.Bottom;
            pnlBottom.Location = new Point(0, 710);
            pnlBottom.Name = "pnlBottom";
            pnlBottom.Size = new Size(1277, 31);
            pnlBottom.TabIndex = 3;
            // 
            // splFill
            // 
            splFill.Dock = DockStyle.Fill;
            splFill.Location = new Point(0, 62);
            splFill.Name = "splFill";
            // 
            // splFill.Panel1
            // 
            splFill.Panel1.Controls.Add(splLeft);
            splFill.Size = new Size(1277, 648);
            splFill.SplitterDistance = 271;
            splFill.TabIndex = 4;
            // 
            // splLeft
            // 
            splLeft.BorderStyle = BorderStyle.FixedSingle;
            splLeft.Dock = DockStyle.Fill;
            splLeft.Location = new Point(0, 0);
            splLeft.Name = "splLeft";
            splLeft.Orientation = Orientation.Horizontal;
            // 
            // splLeft.Panel1
            // 
            splLeft.Panel1.Controls.Add(treeLeft);
            // 
            // splLeft.Panel2
            // 
            splLeft.Panel2.Controls.Add(pnlDeviceInfo);
            splLeft.Size = new Size(271, 648);
            splLeft.SplitterDistance = 378;
            splLeft.TabIndex = 4;
            // 
            // treeLeft
            // 
            treeLeft.BackColor = SystemColors.Control;
            treeLeft.BorderStyle = BorderStyle.None;
            treeLeft.Dock = DockStyle.Fill;
            treeLeft.Location = new Point(0, 0);
            treeLeft.Name = "treeLeft";
            treeLeft.ShowNodeToolTips = true;
            treeLeft.Size = new Size(269, 376);
            treeLeft.TabIndex = 4;
            treeLeft.AfterSelect += treeLeft_AfterSelect;
            treeLeft.NodeMouseDoubleClick += treeLeft_NodeMouseDoubleClick;
            // 
            // pnlDeviceInfo
            // 
            pnlDeviceInfo.BackColor = SystemColors.Control;
            pnlDeviceInfo.Controls.Add(txtDeviceVersion);
            pnlDeviceInfo.Controls.Add(txtSerialNumber);
            pnlDeviceInfo.Controls.Add(txtModelName);
            pnlDeviceInfo.Controls.Add(txtManufacturerName);
            pnlDeviceInfo.Controls.Add(txtGateWay);
            pnlDeviceInfo.Controls.Add(txtSubnetMask);
            pnlDeviceInfo.Controls.Add(txtIP);
            pnlDeviceInfo.Controls.Add(txtMac);
            pnlDeviceInfo.Controls.Add(txtUserDefinedName);
            pnlDeviceInfo.Controls.Add(lblDeviceVersion);
            pnlDeviceInfo.Controls.Add(lblSerialNumber);
            pnlDeviceInfo.Controls.Add(lblModelName);
            pnlDeviceInfo.Controls.Add(lblManufacturerName);
            pnlDeviceInfo.Controls.Add(lblGateWay);
            pnlDeviceInfo.Controls.Add(lblSubnetMask);
            pnlDeviceInfo.Controls.Add(lblIP);
            pnlDeviceInfo.Controls.Add(lblMac);
            pnlDeviceInfo.Controls.Add(lblUserDefinedName);
            pnlDeviceInfo.Controls.Add(lblDeviceInfo);
            pnlDeviceInfo.Dock = DockStyle.Fill;
            pnlDeviceInfo.Location = new Point(0, 0);
            pnlDeviceInfo.Name = "pnlDeviceInfo";
            pnlDeviceInfo.Size = new Size(269, 264);
            pnlDeviceInfo.TabIndex = 0;
            // 
            // txtDeviceVersion
            // 
            txtDeviceVersion.BackColor = SystemColors.Control;
            txtDeviceVersion.BorderStyle = BorderStyle.None;
            txtDeviceVersion.Location = new Point(92, 234);
            txtDeviceVersion.Name = "txtDeviceVersion";
            txtDeviceVersion.Size = new Size(170, 16);
            txtDeviceVersion.TabIndex = 1;
            // 
            // txtSerialNumber
            // 
            txtSerialNumber.BackColor = SystemColors.Control;
            txtSerialNumber.BorderStyle = BorderStyle.None;
            txtSerialNumber.Location = new Point(92, 209);
            txtSerialNumber.Name = "txtSerialNumber";
            txtSerialNumber.Size = new Size(170, 16);
            txtSerialNumber.TabIndex = 1;
            // 
            // txtModelName
            // 
            txtModelName.BackColor = SystemColors.Control;
            txtModelName.BorderStyle = BorderStyle.None;
            txtModelName.Location = new Point(92, 184);
            txtModelName.Name = "txtModelName";
            txtModelName.Size = new Size(170, 16);
            txtModelName.TabIndex = 1;
            // 
            // txtManufacturerName
            // 
            txtManufacturerName.BackColor = SystemColors.Control;
            txtManufacturerName.BorderStyle = BorderStyle.None;
            txtManufacturerName.Location = new Point(92, 159);
            txtManufacturerName.Name = "txtManufacturerName";
            txtManufacturerName.Size = new Size(170, 16);
            txtManufacturerName.TabIndex = 1;
            // 
            // txtGateWay
            // 
            txtGateWay.BackColor = SystemColors.Control;
            txtGateWay.BorderStyle = BorderStyle.None;
            txtGateWay.Location = new Point(92, 134);
            txtGateWay.Name = "txtGateWay";
            txtGateWay.Size = new Size(170, 16);
            txtGateWay.TabIndex = 1;
            // 
            // txtSubnetMask
            // 
            txtSubnetMask.BackColor = SystemColors.Control;
            txtSubnetMask.BorderStyle = BorderStyle.None;
            txtSubnetMask.Location = new Point(92, 109);
            txtSubnetMask.Name = "txtSubnetMask";
            txtSubnetMask.Size = new Size(170, 16);
            txtSubnetMask.TabIndex = 1;
            // 
            // txtIP
            // 
            txtIP.BackColor = SystemColors.Control;
            txtIP.BorderStyle = BorderStyle.None;
            txtIP.Location = new Point(92, 84);
            txtIP.Name = "txtIP";
            txtIP.Size = new Size(170, 16);
            txtIP.TabIndex = 1;
            // 
            // txtMac
            // 
            txtMac.BackColor = SystemColors.Control;
            txtMac.BorderStyle = BorderStyle.None;
            txtMac.Location = new Point(92, 59);
            txtMac.Name = "txtMac";
            txtMac.Size = new Size(170, 16);
            txtMac.TabIndex = 1;
            // 
            // txtUserDefinedName
            // 
            txtUserDefinedName.BackColor = SystemColors.Control;
            txtUserDefinedName.BorderStyle = BorderStyle.None;
            txtUserDefinedName.Location = new Point(92, 34);
            txtUserDefinedName.Name = "txtUserDefinedName";
            txtUserDefinedName.Size = new Size(170, 16);
            txtUserDefinedName.TabIndex = 1;
            // 
            // lblDeviceVersion
            // 
            lblDeviceVersion.AutoSize = true;
            lblDeviceVersion.Location = new Point(29, 234);
            lblDeviceVersion.Name = "lblDeviceVersion";
            lblDeviceVersion.Size = new Size(56, 17);
            lblDeviceVersion.TabIndex = 0;
            lblDeviceVersion.Text = "设备版本";
            // 
            // lblSerialNumber
            // 
            lblSerialNumber.AutoSize = true;
            lblSerialNumber.Location = new Point(30, 209);
            lblSerialNumber.Name = "lblSerialNumber";
            lblSerialNumber.Size = new Size(44, 17);
            lblSerialNumber.TabIndex = 0;
            lblSerialNumber.Text = "序列号";
            // 
            // lblModelName
            // 
            lblModelName.AutoSize = true;
            lblModelName.Location = new Point(30, 184);
            lblModelName.Name = "lblModelName";
            lblModelName.Size = new Size(32, 17);
            lblModelName.TabIndex = 0;
            lblModelName.Text = "型号";
            // 
            // lblManufacturerName
            // 
            lblManufacturerName.AutoSize = true;
            lblManufacturerName.Location = new Point(30, 159);
            lblManufacturerName.Name = "lblManufacturerName";
            lblManufacturerName.Size = new Size(32, 17);
            lblManufacturerName.TabIndex = 0;
            lblManufacturerName.Text = "厂商";
            // 
            // lblGateWay
            // 
            lblGateWay.AutoSize = true;
            lblGateWay.Location = new Point(30, 134);
            lblGateWay.Name = "lblGateWay";
            lblGateWay.Size = new Size(32, 17);
            lblGateWay.TabIndex = 0;
            lblGateWay.Text = "网关";
            // 
            // lblSubnetMask
            // 
            lblSubnetMask.AutoSize = true;
            lblSubnetMask.Location = new Point(30, 109);
            lblSubnetMask.Name = "lblSubnetMask";
            lblSubnetMask.Size = new Size(56, 17);
            lblSubnetMask.TabIndex = 0;
            lblSubnetMask.Text = "子网掩码";
            // 
            // lblIP
            // 
            lblIP.AutoSize = true;
            lblIP.Location = new Point(30, 84);
            lblIP.Name = "lblIP";
            lblIP.Size = new Size(43, 17);
            lblIP.TabIndex = 0;
            lblIP.Text = "IP地址";
            // 
            // lblMac
            // 
            lblMac.AutoSize = true;
            lblMac.Location = new Point(30, 59);
            lblMac.Name = "lblMac";
            lblMac.Size = new Size(56, 17);
            lblMac.TabIndex = 0;
            lblMac.Text = "物理地址";
            // 
            // lblUserDefinedName
            // 
            lblUserDefinedName.AutoSize = true;
            lblUserDefinedName.Location = new Point(30, 34);
            lblUserDefinedName.Name = "lblUserDefinedName";
            lblUserDefinedName.Size = new Size(56, 17);
            lblUserDefinedName.TabIndex = 0;
            lblUserDefinedName.Text = "设备名称";
            // 
            // lblDeviceInfo
            // 
            lblDeviceInfo.AutoSize = true;
            lblDeviceInfo.Location = new Point(4, 6);
            lblDeviceInfo.Name = "lblDeviceInfo";
            lblDeviceInfo.Size = new Size(56, 17);
            lblDeviceInfo.TabIndex = 0;
            lblDeviceInfo.Text = "设备信息";
            // 
            // timerDeviceList
            // 
            timerDeviceList.Interval = 3000;
            timerDeviceList.Tick += timerDeviceList_Tick;
            // 
            // FormMain
            // 
            AutoScaleDimensions = new SizeF(7F, 17F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1277, 741);
            Controls.Add(splFill);
            Controls.Add(pnlBottom);
            Controls.Add(pnlTop);
            Controls.Add(Menu);
            MainMenuStrip = Menu;
            Name = "FormMain";
            Text = "MvCaramera";
            FormClosed += FormMain_FormClosed;
            Load += FormMain_Load;
            Menu.ResumeLayout(false);
            Menu.PerformLayout();
            splFill.Panel1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splFill).EndInit();
            splFill.ResumeLayout(false);
            splLeft.Panel1.ResumeLayout(false);
            splLeft.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splLeft).EndInit();
            splLeft.ResumeLayout(false);
            pnlDeviceInfo.ResumeLayout(false);
            pnlDeviceInfo.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private MenuStrip Menu;
        private ToolStripMenuItem tsmiOperate;
        private ToolStripMenuItem tsmiFindDevice;
        private Panel pnlTop;
        private Panel pnlBottom;
        private SplitContainer splFill;
        private SplitContainer splLeft;
        private TreeView treeLeft;
        private Panel pnlDeviceInfo;
        private Label lblDeviceInfo;
        private Label lblUserDefinedName;
        private Label lblMac;
        private Label lblSubnetMask;
        private Label lblIP;
        private Label lblGateWay;
        private Label lblManufacturerName;
        private Label lblModelName;
        private Label lblSerialNumber;
        private Label lblDeviceVersion;
        private TextBox txtDeviceVersion;
        private TextBox txtSerialNumber;
        private TextBox txtModelName;
        private TextBox txtManufacturerName;
        private TextBox txtGateWay;
        private TextBox txtSubnetMask;
        private TextBox txtIP;
        private TextBox txtMac;
        private TextBox txtUserDefinedName;
        private ToolStripMenuItem tsmiOpenDevice;
        private ToolStripMenuItem tsmiCloseDevice;
        private ToolStripMenuItem tsmiExit;
        private ToolStripMenuItem tsmiOption;
        private System.Windows.Forms.Timer timerDeviceList;
    }
}
