namespace CoreLibrary.Interface
{
    /// <summary>
    /// 作业单元
    /// </summary>
    public interface IWorkUnit
    {
        /// <summary>
        /// 作业单元
        /// </summary>
        public string? WorkUnit { get; set; }

        /// <summary>
        /// 名称
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 描述
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// 引用项
        /// </summary>
        public string? Reference { get; set; }

        /// <summary>
        /// 是否可用
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// 作业单元配置
        /// </summary>
        public List<IWorkUnitSetting> WorkUnitSetting { get; }

        /// <summary>
        /// 组件
        /// </summary>
        public List<IComponent> Component { get; }
    }
}
