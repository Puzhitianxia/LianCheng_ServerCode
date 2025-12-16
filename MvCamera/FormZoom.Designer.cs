namespace HikVisionCamera
{
    partial class FormZoom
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
            picZoom = new PictureBox();
            ((System.ComponentModel.ISupportInitialize)picZoom).BeginInit();
            SuspendLayout();
            // 
            // picZoom
            // 
            picZoom.Location = new Point(104, 73);
            picZoom.Name = "picZoom";
            picZoom.Size = new Size(891, 531);
            picZoom.SizeMode = PictureBoxSizeMode.Zoom;
            picZoom.TabIndex = 0;
            picZoom.TabStop = false;
            picZoom.DoubleClick += picZoom_DoubleClick;
            picZoom.MouseDown += picZoom_MouseDown;
            picZoom.MouseMove += picZoom_MouseMove;
            picZoom.MouseUp += picZoom_MouseUp;
            // 
            // FormZoom
            // 
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1140, 707);
            Controls.Add(picZoom);
            DoubleBuffered = true;
            Name = "FormZoom";
            Text = "FormZoom";
            FormClosing += FormZoom_FormClosing;
            Load += FormZoom_Load;
            SizeChanged += FormZoom_SizeChanged;
            ((System.ComponentModel.ISupportInitialize)picZoom).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private PictureBox picZoom;
    }
}