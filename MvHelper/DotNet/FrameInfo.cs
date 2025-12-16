namespace MvHelper
{
    /// <summary>
    /// 帧信息
    /// </summary>
    public class FrameInfo
    {
        /// <summary>
        /// 图像宽
        /// </summary>
        public ushort Width { get; set; }

        /// <summary>
        /// 图像高
        /// </summary>
        public ushort Height { get; set; }

        /// <summary>
        /// 像素格式
        /// </summary>
        public uint PixelType { get; set; }
        /// <summary>
        /// 帧号
        /// </summary>
        public uint FrameNum { get; set; }

        /// <summary>
        /// 帧的长度
        /// </summary>
        public uint FrameLen { get; set; }

        /// <summary>
        /// 总帧数
        /// </summary>
        public uint FrameCounter { get; set; }

        /// <summary>
        /// 帧率
        /// </summary>
        public float FrameRate { get; set; } = 15;

        /// <summary>
        /// 接收帧数
        /// </summary>
        public uint RecvFrameCount { get; set; }

        /// <summary>
        /// 丢帧数量
        /// </summary>
        public int ThrowFrameCount { get; set; }

        /// <summary>
        /// 请求重发包数
        /// </summary>
        public long RequestResendPacketCount { get; set; }

        /// <summary>
        /// 重发包数
        /// </summary>
        public long ResendPacketCount { get; set; }

        /// <summary>
        /// 码率
        /// </summary>
        public uint BitRate { get; set; } = 3000;

        /// <summary>
        /// 时间戳高32位
        /// </summary>
        public uint DevTimeStampHigh { get; set; }

        /// <summary>
        /// 时间戳低32位
        /// </summary>
        public uint DevTimeStampLow { get; set; }

        /// <summary>
        /// 主机生成的时间戳
        /// </summary>
        public long HostTimeStamp { get; set; }

        /// <summary>
        /// 秒数
        /// </summary>
        public uint SecondCount { get; set; }

        /// <summary>
        /// 周期数
        /// </summary>
        public uint CycleCount { get; set; }

        /// <summary>
        /// 周期偏移量
        /// </summary>
        public uint CycleOffset { get; set; }

        /// <summary>
        /// 增益
        /// </summary>
        public float Gain { get; set; }

        /// <summary>
        /// 曝光时间
        /// </summary>
        public float ExposureTime { get; set; }

        /// <summary>
        /// 平均亮度
        /// </summary>
        public uint AverageBrightness { get; set; }

        /// <summary>
        /// 红色
        /// </summary>
        public uint Red { get; set; }

        /// <summary>
        /// 绿色
        /// </summary>
        public uint Green { get; set; }

        /// <summary>
        /// 蓝色
        /// </summary>
        public uint Blue { get; set; }

        /// <summary>
        /// 触发计数
        /// </summary>
        public uint TriggerIndex { get; set; }

        /// <summary>
        /// Line 输入/输出
        /// </summary>
        public uint Input { get; set; }

        /// <summary>
        /// 输出
        /// </summary>
        public uint Output { get; set; }

        /// <summary>
        /// 水平偏移量
        /// </summary>
        public ushort OffsetX { get; set; }

        /// <summary>
        /// 垂直偏移量
        /// </summary>
        public ushort OffsetY { get; set; }

        /// <summary>
        /// Chunk宽
        /// </summary>
        public ushort ChunkWidth { get; set; }

        /// <summary>
        /// Chunk高
        /// </summary>
        public ushort ChunkHeight { get; set; }

        /// <summary>
        /// 丢包数
        /// </summary>
        public uint LostPacket { get; set; }

        /// <summary>
        /// 未解析的块数
        /// </summary>
        public uint UnparsedChunkNum { get; set; }

        /// <summary>
        /// 内容指针
        /// </summary>
        public IntPtr Data { get; set; }

        /// <summary>
        /// 图像
        /// </summary>
        public System.Drawing.Image? Image { get; set; }
    }
}
