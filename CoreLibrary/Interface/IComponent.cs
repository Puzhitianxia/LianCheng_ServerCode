namespace CoreLibrary.Interface
{
    /// <summary>
    /// 组件
    /// </summary>
    public interface IComponent
    {
        /// <summary>
        /// 项目
        /// </summary>
        public string? Component { get; set; }

        /// <summary>
        /// 名称
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 引用项
        /// </summary>
        public string? Reference { get; set; }

        /// <summary>
        /// 描述
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// 是否可用
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// 组件配置
        /// </summary>
        public List<IComponentSetting> ComponentSetting { get; }
    }
}
