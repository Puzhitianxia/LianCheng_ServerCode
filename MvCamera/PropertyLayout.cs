namespace HikVisionCamera
{
    /// <summary>
    /// 显示属性表格
    /// </summary>
    public class PropertyLayout
    {
        /// <summary>
        /// 属性
        /// </summary>
        public Dictionary<string, ShowProperty>? Property { get; set; }

        /// <summary>
        /// 显示内容
        /// </summary>
        public List<ShowLayout>? Layout { get; set; }
    }

    /// <summary>
    /// 显示内容
    /// </summary>
    public class ShowLayout
    {
        /// <summary>
        /// 名称
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 鼠标悬停文字
        /// </summary>
        public string? ToolTipText { get; set; }

        /// <summary>
        /// 显示属性
        /// </summary>
        public List<string>? Property { get; set; }
    }

    /// <summary>
    /// 显示属性
    /// </summary>
    public class ShowProperty
    {
        /// <summary>
        /// 名称
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 别名
        /// </summary>
        public string? Alias { get; set; }

        /// <summary>
        /// 只读
        /// </summary>
        public bool IsReadonly { get; set; }

        /// <summary>
        /// 显示
        /// </summary>
        public bool IsVisible { get; set; } = true;

        /// <summary>
        /// 值
        /// </summary>
        public object? Value { get; set; }

        /// <summary>
        /// 控件
        /// </summary>
        public object? Controller { get; set; }

        /// <summary>
        /// 备注
        /// </summary>
        public object? Note { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        public ShowProperty() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="name">名称</param>
        /// <param name="alias">别名</param>
        /// <param name="isReadonly">只读</param>
        /// <param name="isVisible">显示</param>
        /// <param name="controller">控件</param>
        public ShowProperty(string name, string? alias = null, object? value = null, bool isReadonly = false, bool isVisible = true, object? controller = null, object? note = null)
        {
            Name = name;
            Alias = alias;
            Value = value;
            IsReadonly = isReadonly;
            IsVisible = isVisible;
            Controller = controller;
            Note = note;
        }
    }
}
