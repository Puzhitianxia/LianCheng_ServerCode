using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;

namespace Library.Linton.DaLian
{
    /// <summary>
    /// 消息通信组件
    /// </summary>
    public class MessageComponent : CoreLibrary.Component.MessageComponent
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        public MessageComponent() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public MessageComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }
    }
}
