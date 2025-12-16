using MvHelper;

namespace HikVisionCamera
{
    /// <summary>
    /// 图像缩放
    /// </summary>
    public partial class FormZoom : Form
    {
        /// <summary>
        /// 设备
        /// </summary>
        public DeviceInfo? Device
        {
            get => device;
            set
            {
                device = value;
                ImageZoom();
            }
        }
        public DeviceInfo? device { get; set; }

        /// <summary>
        /// 增量
        /// </summary>
        public float ZoomIncrement = 0.1f;

        /// <summary>
        /// 图像控件句柄
        /// </summary>
        public IntPtr ImageHandle => picZoom.Handle;

        /// <summary>
        /// 默认大小
        /// </summary>
        private Size DefaultImageSize = new Size(891, 531);

        /// <summary>
        /// 构造函数
        /// </summary>
        public FormZoom()
        {
            InitializeComponent();

            // 默认大小
            picZoom.Size = DefaultImageSize;

            // 添加鼠标滚轮事件
            MouseWheel += picZoom_MouseWheel;
            picZoom.MouseWheel += picZoom_MouseWheel;
        }

        /// <summary>
        /// 窗体加载事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void FormZoom_Load(object sender, EventArgs e)
        {
            SetStyle(ControlStyles.DoubleBuffer | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            DoubleBuffered = true;

            // 设置图像位置
            ResetLocation();
        }

        /// <summary>
        /// 窗体关闭事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void FormZoom_FormClosing(object sender, FormClosingEventArgs e)
        {
            Hide();
            e.Cancel = true;
        }

        /// <summary>
        /// 鼠标滚轮事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void picZoom_MouseWheel(object? sender, MouseEventArgs e)
        {
            // 缩放比例
            Size size = picZoom.Size;

            if (device?.FrameInfo != null)
            {
                // 放大
                if (e.Delta > 0 && size.Width < (device.FrameInfo.Width * 5) && size.Height < (device.FrameInfo.Height * 5))
                {
                    size.Width = (int)(size.Width * (1f + ZoomIncrement));
                    size.Height = (int)(size.Height * (1f + ZoomIncrement));
                }
                // 缩小
                else if (e.Delta < 0 && size.Width >= 100 && size.Height >= 100)
                {
                    size.Width = (int)(size.Width * (1f - ZoomIncrement));
                    size.Height = (int)(size.Height * (1f - ZoomIncrement));
                    isOriginal = false;
                }

                picZoom.Size = size;

                // 设置图像位置
                ResetLocation();
            }
        }
        private bool isOriginal = false;

        /// <summary>
        /// 窗体大小变更事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void FormZoom_SizeChanged(object sender, EventArgs e)
        {
            // 设置图像位置
            ResetLocation();
        }

        /// <summary>
        /// 图像控件鼠标按下事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void picZoom_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ImagePoint = new Point(e.X, e.Y);
            }
        }
        private Point ImagePoint = Point.Empty;

        /// <summary>
        /// 图像控件鼠标移动事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void picZoom_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (!ImagePoint.IsEmpty)
                {
                    picZoom.Left += e.X - ImagePoint.X;
                    picZoom.Top += e.Y - ImagePoint.Y;
                }
            }
        }

        /// <summary>
        /// 图像控件鼠标抬起事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void picZoom_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ImagePoint = Point.Empty;
            }
        }

        /// <summary>
        /// 图像控件鼠标双击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void picZoom_DoubleClick(object sender, EventArgs e)
        {
            if (device?.FrameInfo != null)
            {
                if (picZoom.Width < Width || picZoom.Height < Height)
                {
                    // 正常大小
                    picZoom.Width = device.FrameInfo.Width;
                    picZoom.Height = device.FrameInfo.Height;
                }
                else
                {
                    // 默认大小
                    picZoom.Size = DefaultImageSize;
                }

                // 设置图像位置
                ResetLocation();
            }
        }

        /// <summary>
        /// 缩放
        /// </summary>
        private void ImageZoom()
        {
            Task.Run(() =>
            {
                if (!isZoom && device != null)
                {
                    isZoom = true;

                    BufferedGraphicsContext context = BufferedGraphicsManager.Current;

                    if (!device.IsVirtualDevice)
                    {
                        // 获取图片
                        int code = device.GetImage(out IntPtr data, out uint length);
                        if (code == 0)
                        {
                            if (picZoom.InvokeRequired)
                            {
                                // 缩放比较丝滑
                                picZoom.Invoke(() => { picZoom.Image = data.ConvertToBitmap(length); });
                            }

                            //// 缩放略微闪烁
                            //using (Bitmap bitmap = data.ConvertToBitmap(length))
                            //{
                            //    using (Graphics g = picZoom.CreateGraphics())
                            //    {
                            //        g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                            //        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                            //        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                            //        //g.DrawImage(bitmap, 0, 0, picZoom.Width, picZoom.Height);

                            //        BufferedGraphics buffer = context.Allocate(g, picZoom.DisplayRectangle);
                            //        //buffer.Graphics.Clear(picZoom.BackColor);
                            //        buffer.Graphics.DrawImage(bitmap, 0, 0, picZoom.Width, picZoom.Height);
                            //        buffer.Render(g);
                            //        buffer.Dispose();
                            //    }
                            //}
                        }

                        // 释放输出图片
                        device.FreeImage(data);
                    }
                    else if (device.FrameInfo != null)
                    {
                        if (picZoom.InvokeRequired)
                        {
                            // 缩放比较丝滑
                            picZoom.Invoke(() => { picZoom.Image = device.FrameInfo.Image; });
                        }
                    }
                    isZoom = false;
                }
            });
        }
        private bool isZoom = false;

        /// <summary>
        /// 重新设置图像位置
        /// </summary>
        private void ResetLocation()
        {
            Point point = picZoom.Location;

            //if (point.X >= ClientRectangle.X && (point.X + picZoom.Width) < ClientSize.Width &&
            //    point.Y >= ClientRectangle.Y && (point.Y + picZoom.Height) < ClientSize.Height)
            {
                CenterImage();
            }

            Text = $"{picZoom.Width} X {picZoom.Height}";
        }

        /// <summary>
        /// 设置图像在窗体中心
        /// </summary>
        private void CenterImage()
        {
            picZoom.Location = new Point((ClientSize.Width - picZoom.Width) / 2, (ClientSize.Height - picZoom.Height) / 2);
        }
    }
}
