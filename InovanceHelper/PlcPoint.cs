namespace InovanceHelper
{
    public class PlcPoint
    {
        /// <summary>
        /// 名称
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 偏移地址
        /// </summary>
        public string Offset { get; set; } = string.Empty;

        /// <summary>
        /// 类型
        /// </summary>
        public string Type { get; set; } = "BOOL";

        /// <summary>
        /// 长度
        /// </summary>
        public int? Length { get; set; }

        /// <summary>
        /// 值
        /// </summary>
        public object? Value { get; set; }

        /// <summary>
        /// 备注
        /// </summary>
        public string? Note { get; set; }
    }
}
