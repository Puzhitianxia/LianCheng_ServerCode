using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MvHelperPlus
{
    public static class Unities
    {
        /// <summary>
        /// 绘制图像
        /// </summary>
        /// <param name="handle">控件</param>
        /// <param name="image">图像</param>
        /// <param name="width">宽</param>
        /// <param name="height">高</param>
        /// <param name="isJoinImage">是否关联图像属性</param>
        /// <param name="sizeMode">关联图像属性时有效</param>
        public static void DrawImage(IntPtr handle, Image image, int? width = null, int? height = null, bool isJoinImage = false, uint sizeMode = 1u)
        {
            // 查找控件
            Control? control = Control.FromHandle(handle);

            if (control != null)
            {
                if (control is PictureBox pic)
                {
                    Image img = (Image)image.Clone();

                    if (width != null || height != null)
                    {
                        img = ResizeImage(image, width ?? image.Width, height ?? image.Height);
                    }

                    if (isJoinImage)
                    {
                        if (pic.InvokeRequired)
                        {
                            pic.SizeMode = (PictureBoxSizeMode)sizeMode;
                            pic.Image?.Dispose();
                            pic.Image = img;
                        }
                    }
                    else
                    {
                        // 缩放时略微闪烁
                        using (Graphics g = pic.CreateGraphics())
                        {
                            try
                            {
                                //g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                                //g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                                //g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                                //g.DrawImage(img, 0, 0, pic.Width, pic.Height);

                                using (BufferedGraphicsContext context = BufferedGraphicsManager.Current)
                                {
                                    using (BufferedGraphics buffer = context.Allocate(g, pic.DisplayRectangle))
                                    {
                                        pic.Image?.Dispose();
                                        buffer.Graphics.DrawImage(img, 0, 0, pic.Width, pic.Height);
                                        buffer.Render(g);
                                    }
                                }

                                img.Dispose();
                            }
                            catch
                            {

                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="data">输入图片</param>
        /// <returns>位图</returns>
        public static Bitmap ConvertToBitmap(this IntPtr data, uint length)
        {
            byte[] buffer = new byte[(int)length!];
            Marshal.Copy(data!, buffer, 0, (int)length!);
            Marshal.FreeHGlobal(data);
            return buffer.ConvertToBitmap();
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="bytes">输入图片</param>
        /// <returns>位图</returns>
        public static Bitmap ConvertToBitmap(this byte[] bytes) => new Bitmap(new MemoryStream(bytes));

        /// <summary>
        /// 变更图像大小
        /// </summary>
        /// <param name="image">图像</param>
        /// <param name="width">宽</param>
        /// <param name="height">高</param>
        /// <returns>变更后图像</returns>
        public static Image ResizeImage(Image image, int width, int height)
        {
            var resizedImage = new Bitmap(width, height);
            using (var g = Graphics.FromImage(resizedImage))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(image, 0, 0, width, height);
                image.Dispose();
            }
            return resizedImage;
        }
    }
}
