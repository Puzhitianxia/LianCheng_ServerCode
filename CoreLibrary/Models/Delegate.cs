using CoreLibrary.Interface;

namespace CoreLibrary.Models
{
    /// <summary>
    /// 委托发送消息事件
    /// </summary>
    /// <param name="senderWorkUnit">来源任务单元</param>
    /// <param name="line">产线</param>
    /// <param name="workunit">作业单元</param>
    /// <param name="message">消息</param>
    public delegate void MessageDelegate(Class.WorkUnit senderWorkUnit, int line, string workunit, object message);

    /// <summary>
    /// Socket事件
    /// </summary>
    /// <param name="component">组件</param>
    /// <param name="socket">套接字</param>
    /// <param name="args">参数</param>
    /// <param name="state">状态(0: 正常;1: 异常;2: 警告)</param>
    public delegate void SocketHandler(object component, System.Net.Sockets.Socket? socket, object args, int state = 0);

    /// <summary>
    /// 解码响应事件
    /// </summary>
    /// <param name="obj">实体</param>
    /// <param name="request">解码请求</param>
    /// <param name="product">物料</param>
    public delegate void DecodeResponsed(object obj, bool request, IProductObject? product = null);
}
