using Microsoft.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO.Compression;

namespace ScreenCaptureHelper
{
    /// <summary>
    /// 截屏
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Interoperability", "CA1416:验证平台兼容性", Justification = "<挂起>")]
    public class Screenshot
    {
        /// <summary>
        /// 是否包含鼠标
        /// </summary>
        public bool HasCursor { get; set; } = false;

        /// <summary>
        /// 图片格式
        /// </summary>
        public string ImageCode = "jpeg";

        /// <summary>
        /// 大小
        /// </summary>
        public Size? Size { get; set; }

        /// <summary>
        /// 缩放比
        /// </summary>
        public float Zoom { get; set; } = 1;

        /// <summary>
        /// 全屏截取
        /// </summary>
        /// <returns></returns>
        public Bitmap CaptureFullScreen(out int screenWidth, out int screenHeight)
        {
            // 获取桌面窗口的句柄
            IntPtr handle = DllImport.GetDesktopWindow();
            // 获取窗口区域
            _ = DllImport.GetWindowRect(handle, out RECT rect);
            // 获取屏幕原始宽度
            screenWidth = rect.Width;
            // 获取屏幕原始高度
            screenHeight = rect.Height;
            // 区域截取
            return Size != null ? ResizeImage(CaptureRectangle(handle, rect, HasCursor)!, Size.Value.Width, Size.Value.Height) :
                   Zoom != 1 ? ResizeImage(CaptureRectangle(handle, rect, HasCursor)!, Zoom) :
                   CaptureRectangle(handle, rect, HasCursor)!;
        }

        /// <summary>
        /// 区域截取
        /// </summary>
        /// <param name="handle">句柄</param>
        /// <param name="rect">区域</param>
        /// <param name="hasCursor">是否包含鼠标</param>
        /// <returns>位图</returns>
        public Bitmap? CaptureRectangle(IntPtr handle, Rectangle rect, bool hasCursor = false)
        {
            if (rect.Width == 0 || rect.Height == 0)
            {
                return null;
            }

            // 获取窗口设备环境
            IntPtr hdcSrc = DllImport.GetWindowDC(handle);
            // 创建设备环境
            IntPtr hdcDest = DllImport.CreateCompatibleDC(hdcSrc);
            // 创建设备环境位图
            IntPtr hBitmap = DllImport.CreateCompatibleBitmap(hdcSrc, rect.Width, rect.Height);
            // 选择设备环境对象
            IntPtr hOld = DllImport.SelectObject(hdcDest, hBitmap);
            // 像素转换
            _ = DllImport.BitBlt(hdcDest, 0, 0, rect.Width, rect.Height, hdcSrc, rect.X, rect.Y, CopyPixelOperation.SourceCopy | CopyPixelOperation.CaptureBlt);

            if (hasCursor)
            {
                try
                {
                    Cursor cursor = new Cursor();
                    cursor.DrawCursor(hdcDest, rect.Location);
                }
                catch (Exception ex)
                {
                    ;
                }
            }

            // 选择设备环境对象
            DllImport.SelectObject(hdcDest, hOld);
            // 删除设备环境
            DllImport.DeleteDC(hdcDest);
            // 释放设备环境
            DllImport.ReleaseDC(handle, hdcSrc);
            // 创建位图
            Bitmap bmp = Image.FromHbitmap(hBitmap);
            // 删除设备环境对象
            DllImport.DeleteObject(hBitmap);

            return bmp;
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="bitmap">位图</param>
        /// <param name="encoder">格式</param>
        /// <param name="quality">质量</param>
        /// <returns>字节数组</returns>
        public byte[] ConvertToBytes(Bitmap bitmap, string? encoder = null, long quality = 0)
        {
            MemoryStream stream = ConverToStream(bitmap, encoder, quality);
            return stream.ToArray();
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="bitmap">位图</param>
        /// <param name="encoder">格式</param>
        /// <param name="quality">质量</param>
        /// <returns></returns>
        /// <exception cref="ArgumentException"></exception>
        public MemoryStream ConverToStream(Bitmap bitmap, string? encoder = null, long quality = 0)
        {
            RecyclableMemoryStreamManager recyclableMemoryStreamManager = new RecyclableMemoryStreamManager();
            MemoryStream stream = recyclableMemoryStreamManager.GetStream();
            ImageCodecInfo? imageCodecInfo = GetImageCoderInfo(encoder ?? ImageCode);

            if (imageCodecInfo == null)
            {
                throw new ArgumentException($"编码格式无效 {encoder}");
            }

            EncoderParameters? param = null;
            if (quality > 0)
            {
                param = new EncoderParameters();
                param.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
            }
            bitmap.Save(stream, imageCodecInfo, param);
            return stream;
        }

        /// <summary>
        /// 保持到文件
        /// </summary>
        /// <param name="bitmap">位图</param>
        /// <param name="path"></param>
        /// <param name="encoder">格式</param>
        /// <param name="quality">质量</param>
        /// <returns>是否成功</returns>
        public bool Save(Bitmap bitmap, string path, string? encoder = null, long quality = 0)
        {
            bool result = false;

            ImageCodecInfo? imageCodecInfo = GetImageCoderInfo(encoder ?? ImageCode);
            if (imageCodecInfo != null)
            {
                EncoderParameters? param = null;
                if (quality > 0)
                {
                    param = new EncoderParameters();
                    param.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
                }
                bitmap.Save(path, imageCodecInfo, param);
                result = true;
            }

            return result;
        }

        /// <summary>
        /// 获取图像编码信息
        /// </summary>
        /// <param name="encoder">编码</param>
        /// <returns>编码信息</returns>
        public ImageCodecInfo? GetImageCoderInfo(string encoder)
        {
            if (encoder.Equals("jpg", StringComparison.OrdinalIgnoreCase))
            {
                encoder = "jpeg";
            }
            return ImageCodecInfo.GetImageEncoders().FirstOrDefault(x => $"image/{encoder}".Equals(x.MimeType, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// 压缩处理
        /// </summary>
        /// <param name="source">源</param>
        /// <returns>目标</returns>
        public byte[] Compress(byte[] source)
        {
            using (MemoryStream desc = new MemoryStream())
            {
                using (GZipStream gzip = new GZipStream(desc, CompressionMode.Compress))
                {
                    gzip.Write(source, 0, source.Length);
                    gzip.Close();
                    return desc.ToArray();
                }
            }
        }

        /// <summary>
        /// 解压处理
        /// </summary>
        /// <param name="source">源</param>
        /// <returns>目标</returns>
        public byte[] Decompress(byte[] source)
        {
            using (MemoryStream stream = new MemoryStream(source))
            {
                using (GZipStream gzip = new GZipStream(stream, CompressionMode.Decompress))
                {
                    using (MemoryStream output = new MemoryStream())
                    {
                        gzip.CopyTo(output);
                        gzip.Close();
                        return output.ToArray();
                    }
                }
            }
        }

        /// <summary>
        /// 调整画面大小
        /// </summary>
        /// <param name="bitmap">图像</param>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <returns>调整后图像</returns>
        public Bitmap ResizeImage(Bitmap bitmap, int width, int height)
        {
            Bitmap result = new Bitmap(width, height);
            using (Graphics g = Graphics.FromImage(result))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.DrawImage(bitmap, 0, 0, width, height);
            }
            return result;
        }

        /// <summary>
        /// 调整画面比例
        /// </summary>
        /// <param name="bitmap">图像</param>
        /// <param name="zoom">缩放比</param>
        /// <returns>调整后图像</returns>
        public Bitmap ResizeImage(Bitmap bitmap, float zoom)
            => ResizeImage(bitmap, (int)(bitmap.Width * zoom), (int)(bitmap.Height * zoom));
    }
}
