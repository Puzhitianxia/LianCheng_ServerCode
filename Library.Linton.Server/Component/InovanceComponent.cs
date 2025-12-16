using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;

namespace Library.Linton.DaLian
{
    /// <summary>
    /// 汇川PLC连接组件
    /// </summary>
    public class InovanceComponent : OpcUaComponent
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        public InovanceComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public InovanceComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }
    }
}
