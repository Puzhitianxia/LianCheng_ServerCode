namespace CoreLibrary.Models
{
    /// <summary>
    /// DB块
    /// </summary>
    public class DBBlock
    {
        /// <summary>
        /// DB块
        /// </summary>
        public int DB { get; set; }

        /// <summary>
        /// 类型
        /// </summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>
        /// 名称
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 标签
        /// </summary>
        public string Node { get; set; } = string.Empty;

        /// <summary>
        /// 存储区
        /// </summary>
        public string? Area { get; set; }

        /// <summary>
        /// 模式(标签: Tag; 地址: #Tag)
        /// </summary>
        public string Mode { get; set; } = string.Empty;
    }
}
