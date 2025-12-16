using SharpAvi;
using SharpAvi.Output;
using System.Drawing;
using System.Drawing.Imaging;

namespace MvHelperPlus
{
    /// <summary>
    /// 虚拟录像
    /// </summary>
    public class VirtualRecord
    {
        /// <summary>
        /// 文件路径
        /// </summary>
        public string? Path { get; set; }

        /// <summary>
        /// 写入器
        /// </summary>
        public AviWriter? AviWriter { get; set; }

        /// <summary>
        /// 视频流
        /// </summary>
        private IAviVideoStream? StreamVideo { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        public VirtualRecord() { }

        /// <summary>
        /// 开始录像
        /// </summary>
        /// <param name="path">文件路径</param>
        /// <returns></returns>
        public void StartRecord(string path)
        {
            // 文件路径
            Path = path;
            // 实例化
            AviWriter = new AviWriter(path)
            {
                FramesPerSecond = 1,
                EmitIndex1 = true
            };
        }

        /// <summary>
        /// 停止录像
        /// </summary>
        public void StopRecord()
        {
            AviWriter?.Close();
            AviWriter = null;
            StreamVideo = null;
        }

        /// <summary>
        /// 写入录像
        /// </summary>
        /// <param name="image">帧图像</param>
        public void InputOneFrame(Image image)
        {
            if (StreamVideo == null)
            {
                if (AviWriter != null)
                {
                    StreamVideo = AviWriter.AddVideoStream();
                    StreamVideo.Width = image.Width;
                    StreamVideo.Height = image.Height;
                    StreamVideo.Codec = CodecIds.MotionJpeg;
                    StreamVideo.BitsPerPixel = BitsPerPixel.Bpp8;
                }
                else
                {
                    throw new Exception("函数调用顺序有误");
                }
            }

            using (Bitmap frame = new Bitmap((Image)image.Clone()))
            {
                using (MemoryStream memoryStream = new MemoryStream())
                {
                    frame.Save(memoryStream, ImageFormat.Jpeg);
                    byte[] bytes = memoryStream.ToArray();
                    StreamVideo!.WriteFrame(true, bytes.AsSpan());
                }
            }
        }
    }
}
