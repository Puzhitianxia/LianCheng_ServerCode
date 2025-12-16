using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;

namespace Library.Linton.DaLian
{
    /// <summary>
    /// Redis组件
    /// </summary>
    public class RedisComponent : CoreLibrary.Component.RedisComponent
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        public RedisComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public RedisComponent(IComponent body, CoreLibrary.Class.ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }
    }
}
