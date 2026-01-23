namespace CoreLibrary.Interface
{
    /// <summary>
    /// 产线
    /// </summary>
    public interface IProductLine
    {
        /// <summary>
        /// ID
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 名称
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 描述
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// 区域
        /// </summary>
        public string? Area { get; set; }

        /// <summary>
        /// 类别
        /// </summary>
        public string? Category { get; set; }

        /// <summary>
        /// IP地址
        /// </summary>
        public string? IP { get; set; }

        /// <summary>
        /// 端口
        /// </summary>
        public int? Port { get; set; }

        /// <summary>
        /// 目录
        /// </summary>
        public string? Directory { get; set; }

        /// <summary>
        /// 引用
        /// </summary>
        public string? Reference { get; set; }

        /// <summary>
        /// 程序集
        /// </summary>
        public List<string> Assembly { get; set; }

        /// <summary>
        /// 作业单元
        /// </summary>
        public List<IWorkUnit> WorkUnit { get; }

        /// <summary>
        /// 公共组件
        /// </summary>
        public List<IComponent> Component { get; }
    }
}
