namespace CoreLibrary.Models
{
    /// <summary>
    /// 点位
    /// </summary>
    public class PointBody
    {
        /// <summary>
        /// 类型
        /// </summary>
        public string Type { get; set; } = "BOOL";

        /// <summary>
        /// 名称
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 偏移量
        /// </summary>
        public float Offset { get; set; }

        /// <summary>
        /// 地址
        /// </summary>
        public string Address { get; set; } = string.Empty;

        /// <summary>
        /// 下标
        /// </summary>
        public string Index { get; set; } = string.Empty;

        /// <summary>
        /// 长度
        /// </summary>
        public int Length { get; set; }

        /// <summary>
        /// 值
        /// </summary>
        public string? Value { get; set; }
    }
}
