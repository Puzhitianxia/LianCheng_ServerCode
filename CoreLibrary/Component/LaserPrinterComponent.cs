using CoreLibrary.Class;
using CoreLibrary.Interface;
using CoreLibrary.Models;
using log4net;
using System.Net.Sockets;

namespace CoreLibrary.Component
{
    /// <summary>
    /// 诺亚激光打码机组件
    /// </summary>
    public class LaserPrinterComponent : SocketComponent
    {
        /// <summary>
        /// 打印类型
        /// </summary>
        public List<string>? Type { get; set; }

        /// <summary>
        /// 连接事件
        /// </summary>
        public new event SocketHandler? Connect;

        /// <summary>
        /// 接受消息事件
        /// </summary>
        public new event SocketHandler? Receive;

        /// <summary>
        /// 构造函数
        /// </summary>
        public LaserPrinterComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public LaserPrinterComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

        /// <summary>
        /// 初始化
        /// </summary>
        public override void Initial()
        {
            try
            {
                base.Initial();

                // 组件配置
                if (Body is not null && Body.ComponentSetting is not null)
                {
                    // 打印类型
                    ComponentSetting? setting = GetComponentSetting("Type");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Type = setting.Body!.Value.Split(';').ToList();
                    }
                }
            }
            catch
            {
                // 状态
                State = "初始化异常";
                throw;
            }
        }

        /// <summary>
        /// 启动
        /// </summary>
        public override void Start()
        {
            // 打印机连接事件
            base.Connect += Connect ?? PrinterConnect;
            // 接收信息事件
            base.Receive += Receive ?? PrinterReceive;

            base.Start();
        }

        /// <summary>
        /// 停止
        /// </summary>
        public override void Stop()
        {
            base.Stop();

            // 打印机连接事件
            base.Connect -= Connect ?? PrinterConnect;
            // 接收信息事件
            base.Receive -= Receive ?? PrinterReceive;
        }

        /// <summary>
        /// 打印机连接事件
        /// </summary>
        /// <param name="component">组件</param>
        /// <param name="socket">套接字</param>
        /// <param name="message">信息</param>
        /// <param name="state">状态</param>
        public virtual void PrinterConnect(object component, Socket? socket, object message, int state)
        {
            // 正常
            if (state == 0)
            {
                Log?.Debug($"打码机: {message}");
            }
            // 警告
            else if (state == 2)
            {
                Log?.Warn($"打码机: {message}");
            }
            // 异常
            else
            {
                Log?.Error($"打码机: {message}");
            }
        }

        /// <summary>
        /// 接收信息事件
        /// </summary>
        /// <param name="component">组件</param>
        /// <param name="socket">套接字</param>
        /// <param name="message">信息</param>
        /// <param name="state">状态</param>
        public virtual void PrinterReceive(object component, Socket? socket, object message, int state)
        {
            // 正常
            if (state == 0)
            {
                Log?.Debug($"打码机: {message}");

            }
            // 警告
            else if (state == 2)
            {
                Log?.Warn($"打码机: {message}");
            }
            // 异常
            else
            {
                Log?.Error($"打码机: {message}");
            }
        }

        /// <summary>
        /// 打印
        /// </summary>
        /// <param name="data">打印内容</param>
        /// <param name="type">打印类型</param>
        /// <returns>是否成功</returns>
        public virtual bool Print(string data, string? type = null)
        {
            bool result = true;

            // 符合打印类型的设备
            List<System.Net.IPEndPoint> connections = Connections;
            List<int> needed = new List<int>();

            if (Type != null && Type.Any() && !string.IsNullOrEmpty(type))
            {
                // 根据类型转换对应下标
                needed = Type.Select((t, i) => new { t, i })
                      .Where(x => $"{type}".Contains($"{x.t}", StringComparison.OrdinalIgnoreCase))
                      .Select(x => x.i)
                      .ToList();

                // 根据下标获取符合打印类型的设备
                connections = new List<System.Net.IPEndPoint>();
                needed.ForEach(x =>
                {
                    connections.Add(Connections[x]);
                });

                // 打印
                _ = Parallel.ForEach(connections, point =>
                {
                    if (Send($"{point.Address}:{point.Port}", data) < 1)
                    {
                        result = false;
                    }
                });
            }
            else
            {
                // 全设备打印
                result = Send(data);
            }

            return result;
        }
    }
}
