using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using Newtonsoft.Json.Linq;

namespace CoreLibrary.Component
{
    /// <summary>
    /// 消息通信组件
    /// </summary>
    public class MessageComponent : HttpComponent
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        public MessageComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public MessageComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

        /// <summary>
        /// 发送消息
        /// </summary>
        /// <param name="line">目标产线</param>
        /// <param name="workunit">目标作业单元</param>
        /// <param name="message">消息</param>
        public virtual void Send(int line, string workunit, object message)
        {
            if (!string.IsNullOrEmpty(Url))
            {
                // 发送源产线信息
                object? sender = WorkUnit != null ? new
                {
                    WorkUnit.Line?.Body?.Id,
                    WorkUnit.Line?.Body?.IP,
                    WorkUnit.Line?.Body?.Port,
                    Assembly = new List<string>(),
                    WorkUnits = new[]
                    {
                        new
                        {
                            WorkUnit?.Body?.WorkUnit,
                            Reference = ""
                        }
                    }
                } : null;

                // 消息通信结构体
                object body = new
                {
                    // 发送源产线信息
                    Sender = sender,
                    // 目标产线
                    Line = line,
                    // 目标作业单无
                    WorkUnit = workunit,
                    // 消息内容
                    Message = message
                };

                // POST请求
                if (!IsOK(Request(HttpMethod.Post, $"{Url}/Message", body)))
                {
                    // 状态
                    State = "异常";

                    // 异常发给作业单元
                    if (WorkUnit != null)
                    {
                        WorkUnit.State = State;
                    }
                    // 异常发给产线
                    if (Line != null)
                    {
                        Line.State = State;
                    }
                }
            }
        }

        /// <summary>
        /// 查询信息
        /// </summary>
        /// <param name="line">目标产线</param>
        /// <param name="workunit">目标作业单元</param>
        /// <param name="args">参数</param>
        /// <returns>信息</returns>
        public virtual object? Retrieve(int line, string workunit, string[] args)
        {
            object? result = null;

            if (!string.IsNullOrEmpty(Url))
            {
                string url = $"{Url}/Retrieve?line={line}&workunit={workunit}";

                // POST请求
                JObject? responed = Request(HttpMethod.Post, $"{url}", args);

                if (!IsOK(responed))
                {
                    // 状态
                    State = "异常";

                    // 异常发给作业单元
                    if (WorkUnit != null)
                    {
                        WorkUnit.State = State;
                    }
                    // 异常发给产线
                    if (Line != null)
                    {
                        Line.State = State;
                    }
                }
                else
                {
                    result = responed!.GetValue("Result");
                }
            }

            return result;
        }
    }
}
