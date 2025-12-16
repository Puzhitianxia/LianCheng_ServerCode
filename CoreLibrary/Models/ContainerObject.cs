namespace CoreLibrary.Models
{
    /// <summary>
    /// 容器
    /// </summary>
    public class ContainerObject
    {
        /// <summary>
        /// 编号
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// 名称
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 类型
        /// </summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>
        /// 位置
        /// </summary>
        public string Position { get; set; } = string.Empty;

        /// <summary>
        /// 子位置
        /// </summary>
        public string SubPosition { get; set; } = string.Empty;

        /// <summary>
        /// 状态
        /// </summary>
        public string State { get; set; } = string.Empty;
        public int StateCode { get; set; }
    }
}
