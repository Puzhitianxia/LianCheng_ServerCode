namespace CoreLibrary.Interface
{
    /// <summary>
    /// 作业单元配置
    /// </summary>
    public interface IComponentSetting
    {
        /// <summary>
        /// 项目
        /// </summary>
        public string? Key { get; set; }

        /// <summary>
        /// 名称
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 值
        /// </summary>
        public string? Value { get; set; }

        /// <summary>
        /// 描述
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// 是否可用
        /// </summary>
        public bool IsEnabled { get; set; }
    }
}
