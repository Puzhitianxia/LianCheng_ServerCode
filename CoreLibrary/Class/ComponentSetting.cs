using CoreLibrary.Interface;

namespace CoreLibrary.Class
{
    /// <summary>
    /// 组件配置
    /// </summary>
    public class ComponentSetting
    {
        /// <summary>
        /// 结构体
        /// </summary>
        public IComponentSetting? Body { get; set; }

        /// <summary>
        /// 组件
        /// </summary>
        public Component? Component { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        public ComponentSetting() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="component">组件</param>
        public ComponentSetting(IComponentSetting body, Component? component)
        {
            // 结构体
            Body = body;
            // 组件
            Component = component;
        }
    }
}
