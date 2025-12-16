namespace HikVisionCamera
{
    /// <summary>
    /// 自动处理
    /// </summary>
    internal class Automation
    {
        /// <summary>
        /// 地址
        /// </summary>
        public string? IpAddress { get; set; }

        /// <summary>
        /// 用户自定义名称
        /// </summary>
        public string? UserDefinedName { get; set; }

        /// <summary>
        /// 型号
        /// </summary>
        public string? ModelName { get; set; }

        /// <summary>
        /// 序列号
        /// </summary>
        public string? SerialNumber { get; set; }

        /// <summary>
        /// 配置内容
        /// </summary>
        public string[]? Settings { get; set; }

        /// <summary>
        /// 是否有效
        /// </summary>
        public bool Enabled { get; set; }
    }
}
