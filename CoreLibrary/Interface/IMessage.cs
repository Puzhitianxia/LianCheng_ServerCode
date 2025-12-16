using CoreLibrary.Class;
using CoreLibrary.Models;

namespace CoreLibrary.Interface
{
    /// <summary>
    /// 通信接口
    /// </summary>
    public interface IMessage
    {
        /// <summary>
        /// 委托发送消息事件
        /// </summary>
        public MessageDelegate? Message { get; set; }

        /// <summary>
        /// 发送消息
        /// </summary>
        /// <param name="line">目标产线</param>
        /// <param name="workunit">目标作业单元</param>
        /// <param name="message">消息</param>
        public void Send(int line, string workunit, object message);

        /// <summary>
        /// 接收消息
        /// </summary>
        /// <param name="sender">来源作业单元</param>
        /// <param name="message">消息</param>
        public void Receive(WorkUnit? sender, object message);
    }
}
