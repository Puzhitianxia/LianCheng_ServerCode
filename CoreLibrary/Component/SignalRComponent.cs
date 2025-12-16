using CoreLibrary.Class;
using CoreLibrary.Interface;
using CoreLibrary.Models;
using log4net;
using Microsoft.AspNetCore.SignalR.Client;
using System.Collections.Concurrent;
using System.Collections.Specialized;
using System.Timers;
using System.Web;

namespace CoreLibrary.Component
{
    /// <summary>
    /// SignalR组件
    /// </summary>
    public class SignalRComponent : Class.Component
    {
        /// <summary>
        /// 连接
        /// </summary>
        private HubConnection? connection { get; set; }

        /// <summary>
        /// 断开连接事件
        /// </summary>
        public event Func<Exception?, Task>? Closed;

        /// <summary>
        /// 重新连接事件
        /// </summary>
        public event Func<Exception?, Task>? Reconnecting;

        /// <summary>
        /// 重连成功事件
        /// </summary>
        public event Func<string?, Task>? Reconnected;

        /// <summary>
        /// 用户
        /// </summary>
        private SignalRUser user = new SignalRUser();
        public SignalRUser User => user;

        /// <summary>
        /// 未发送消息队列<time, method, to, callback, agrs>
        /// </summary>
        public ConcurrentQueue<(DateTime, string, string, string, object?)> QueueMessage = new ConcurrentQueue<(DateTime, string, string, string, object?)>();
        private object lockQueueMessage = new object();

        /// <summary>
        /// 请求地址
        /// </summary>
        public string? Url { get; set; }

        /// <summary>
        /// 服务超时时间(ms)
        /// </summary>
        public double? ServerTimeout { get; set; }

        /// <summary>
        /// 握手超时时间(ms)
        /// </summary>
        public double? HandshakeTimeout { get; set; }

        /// <summary>
        /// 心跳时间(ms)
        /// </summary>
        public double? KeepAliveInterval { get; set; }

        /// <summary>
        /// 消息队列周期
        ///  < 0: 队列不可用
        ///  = 0: 无限制
        ///  > 0: 生命周期(m)
        /// </summary>
        public int QueueMessagePeriod { get; set; } = -1;

        /// <summary>
        /// 时钟
        /// </summary>
        private System.Timers.Timer timer { get; set; } = new System.Timers.Timer() { Enabled = false };

        /// <summary>
        /// 挂起监控
        /// </summary>
        private System.Threading.Timer? suspendTime { get; set; }

        /// <summary>
        /// 是否运行中
        /// </summary>
        private bool isRunning { get; set; }

        /// <summary>
        /// 连接状态
        /// </summary>
        public int? ConnectionState => (int?)connection?.State;

        /// <summary>
        /// 构造函数
        /// </summary>
        public SignalRComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public SignalRComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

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
                    // Url
                    ComponentSetting? setting = GetComponentSetting("Url");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        // 解析URL
                        Uri uri = new Uri(setting.Body!.Value);
                        Url = uri.GetLeftPart(UriPartial.Path);
                        // 解析参数
                        NameValueCollection paras = HttpUtility.ParseQueryString($"{uri.Query}");
                        // 用户
                        user.User = paras["User"];
                        // 组
                        string? group = paras["group"];
                        if (!string.IsNullOrEmpty(group))
                        {
                            user.Group = group.Split(";").ToList();
                        }

                        // 创建连接
                        connection = new HubConnectionBuilder()
                            .WithUrl(Url)
                            .WithAutomaticReconnect()
                            .Build();

                        // 服务超时时间(ms)
                        setting = GetComponentSetting("ServerTimeout");
                        if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                        {
                            ServerTimeout = double.Parse(setting.Body!.Value);
                        }

                        // 握手超时时间(ms)
                        setting = GetComponentSetting("HandshakeTimeout");
                        if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                        {
                            HandshakeTimeout = double.Parse(setting.Body!.Value);
                        }

                        // 心跳时间(ms)
                        setting = GetComponentSetting("KeepAliveInterval");
                        if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                        {
                            KeepAliveInterval = double.Parse(setting.Body!.Value);
                        }

                        // 消息队列周期(m)
                        setting = GetComponentSetting("QueueMessagePeriod");
                        if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                        {
                            QueueMessagePeriod = int.Parse(setting.Body!.Value);
                        }

                        if (QueueMessagePeriod > 0)
                        {
                            timer.Interval = QueueMessagePeriod * 1000 * 60;
                        }
                    }

                    // 用户
                    setting = GetComponentSetting("User");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        user.User = setting.Body!.Value;
                    }

                    // 组
                    setting = GetComponentSetting("Group");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        user.Group = setting.Body!.Value.Split(';').ToList();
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
            if (IsActived) return;

            if (connection != null)
            {
                try
                {
                    // 断开连接事件
                    connection.Closed += Closed ?? OnClosed;
                    // 重新连接事件
                    connection.Reconnecting += Reconnecting ?? OnReconnecting;
                    // 重连成功事件
                    connection.Reconnected += Reconnected ?? OnReconnected;

                    // 设置服务超时时间
                    if (ServerTimeout != null)
                    {
                        connection.ServerTimeout = TimeSpan.FromSeconds(ServerTimeout ?? 30);
                    }

                    // 设置握手超时时间
                    if (HandshakeTimeout != null)
                    {
                        connection.HandshakeTimeout = TimeSpan.FromSeconds(HandshakeTimeout ?? 15);
                    }

                    // 心跳时间
                    if (KeepAliveInterval != null)
                    {
                        connection.KeepAliveInterval = TimeSpan.FromSeconds(KeepAliveInterval ?? 15);
                    }

                    // 连接请求
                    if (Connect())
                    {
                        base.Start();
                    }
                    else
                    {
                        throw new Exception($"启动异常");
                    }

                    // 任务事件
                    timer.Elapsed += Timer_Elapsed;
                }
                catch (Exception ex)
                {
                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                    State = "启动异常";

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
            else
            {
                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 未指定请求地址");
                State = "启动异常";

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

        /// <summary>
        /// 停止
        /// </summary>
        public override void Stop()
        {
            if (IsActived && !string.IsNullOrEmpty(Url))
            {
                if (connection != null)
                {
                    // 重新连接事件
                    connection.Reconnecting -= Reconnecting ?? OnReconnecting;
                    // 重连成功事件
                    connection.Reconnected -= Reconnected ?? OnReconnected;

                    // 断开连接
                    connection.StopAsync().Wait();
                    // 断开连接事件
                    connection.Closed -= Closed ?? OnClosed;
                }

                // 清除任务事件
                timer.Elapsed -= Timer_Elapsed;

                // 清除未发送消息队列
                QueueMessage = new ConcurrentQueue<(DateTime, string, string, string, object?)>();

                base.Stop();
            }
        }

        /// <summary>
        /// 挂起
        /// </summary>
        public override void Suspend()
        {
            // 活动状态
            if (Body != null && IsActived && Suspending == 0)
            {
                // 状态
                State = "挂起中";
                Log?.Info($"{(WorkUnit == null ? "公共" : "")}组件: {Body.Name}[{Body.Component}] {State}");
                Suspending = 1;

                // 等待所有执行的任务都结束后挂起
                suspendTime = new System.Threading.Timer((state) =>
                {
                    if (!isRunning &&
                        !WorkUnits.Values.Any(x => x.Suspending == 1 || !x.CheckTaktTime()) &&
                        !(WorkUnit != null && (WorkUnit.Suspending == 1 || !WorkUnit.CheckTaktTime())))
                    {
                        timer.Stop();
                        suspendTime!.Dispose();
                        Suspending = 2;
                        State = "挂起";
                        Log?.Info($"{(WorkUnit == null ? "公共" : "")}组件: {Body.Name}[{Body.Component}] {State}");
                    }
                }, null, dueTime: 0, period: 1000);
            }
        }

        /// <summary>
        /// 重置
        /// </summary>
        public override void Reset()
        {
            base.Reset();
            Initial();
        }

        /// <summary>
        /// 连接请求
        /// </summary>
        /// <returns>是否成功</returns>
        private bool Connect()
        {
            bool result = false;

            // 请求连接
            connection?.StartAsync().Wait();

            if (connection?.State == HubConnectionState.Connected)
            {
                user.Id = connection.ConnectionId!;
                connection.SendAsync("UserIdentifier", $"id={user.Id}&user={user.User}&group={string.Join(';', user.Group)}");
                result = true;

                Log?.Info($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 连接成功: {user.ConvertJosn()}");
            }
            return result;
        }

        /// <summary>
        /// 断开连接事件
        /// </summary>
        /// <param name="ex">异常</param>
        /// <returns></returns>
        public virtual Task OnClosed(Exception? ex)
        {
            if (ex is OperationCanceledException)
            {
                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 断开连接, 请求重新连接...{ex.ToString()}");

                bool isConnected = false;
                do
                {
                    Thread.Sleep(3000);
                    try
                    {
                        isConnected = Connect();
                    }
                    catch { }
                }
                while (!isConnected);
                OnReconnected(connection?.ConnectionId);

                if (State == "#异常")
                {
                    State = "启动";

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
            else if (ex != null)
            {
                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 断开连接 {ex.ToString()}");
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
                // 清除用户信息
                user = new SignalRUser();
            }
            else
            {
                Log?.Info($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 断开连接 {user.ConvertJosn()}");
                // 清除用户信息
                user = new SignalRUser();
            }
            return Task.CompletedTask;
        }

        /// <summary>
        /// 重新连接事件
        /// </summary>
        /// <param name="ex">异常</param>
        /// <returns></returns>
        public virtual Task OnReconnecting(Exception? ex)
        {
            if (ex != null)
            {
                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                Log?.Warn($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 请求重新连接...{user.ConvertJosn()}");
                State = "#异常";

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
            return Task.CompletedTask;
        }

        /// <summary>
        /// 重连成功事件
        /// </summary>
        /// <param name="id">连接ID</param>
        /// <returns></returns>
        public virtual Task OnReconnected(string? id)
        {
            Log?.Warn($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 重连成功 {id}");
            connection?.SendAsync("UserIdentifier", $"id={user.Id}&user={user.User}&group={string.Join(';', user.Group)}").Wait();
            user.Id = id!;

            // 结束任务
            timer.Stop();

            // 发送未完成消息
            if (QueueMessage.Any())
            {
                Log?.Debug($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 发送未完成消息 开始");
                DateTime? limit = QueueMessagePeriod > 0 ? DateTime.Now.AddMinutes(-1 * QueueMessagePeriod) : null;

                // 与Timer_Elapsed互斥
                lock (lockQueueMessage)
                {
                    while (QueueMessage.TryDequeue(out (DateTime time, string method, string to, string callback, object? agrs) task))
                    {
                        if (limit != null && task.time <= limit)
                        {
                            continue;
                        }

                        if (task.method.Equals("Message", StringComparison.OrdinalIgnoreCase))
                        {
                            Send(task.to, task.callback, task.agrs);
                        }
                        else
                        {
                            Send(task.method, task.to, task.callback, task.agrs);
                        }
                    }
                }
                Log?.Debug($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 发送未完成消息 结束");
            }

            if (State == "#异常")
            {
                State = "启动";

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

            return Task.CompletedTask;
        }

        /// <summary>
        /// 发送消息
        /// </summary>
        /// <param name="method">方法</param>
        /// <param name="to">目标</param>
        /// <param name="callback">回调函数</param>
        /// <param name="agrs">参数</param>
        public virtual void Send(string method, string to, string callback, object? agrs)
        {
            // Connected
            if (ConnectionState == 1)
            {
                _ = connection?.SendAsync(method, to, callback, agrs);
            }
            else
            {
                // 加入消息队列(只能通过用户发送，Id会在重连时改变)
                EnqueueQueueMessage(method, to, callback, agrs);
            }
        }

        /// <summary>
        /// 发送消息
        /// </summary>
        /// <param name="to">目标</param>
        /// <param name="callback">回调函数</param>
        /// <param name="agrs">参数</param>
        public virtual void Send(string to, string callback, object? agrs)
        {
            // Connected
            if (ConnectionState == 1)
            {
                _ = connection?.SendAsync("Message", to, callback, agrs);
            }
            else
            {
                // 加入消息队列(只能通过用户发送，Id会在重连时改变)
                EnqueueQueueMessage("Message", to, callback, agrs);
            }
        }

        /// <summary>
        /// 发送消息(同组用户)
        /// </summary>
        /// <param name="callback">回调函数</param>
        /// <param name="agrs">参数</param>
        public virtual void Send(string callback, object? agrs)
        {
            if (user.Group.Any())
            {
                string group = string.Join('+', user.Group);

                // Connected
                if (ConnectionState == 1)
                {
                    _ = connection?.SendAsync("Message", group, callback, agrs);
                }
                else
                {
                    // 加入消息队列
                    EnqueueQueueMessage("Message", group, callback, agrs);
                }
            }
            else if (string.IsNullOrEmpty(user.Id))
            {
                // Connected
                if (ConnectionState == 1)
                {
                    _ = connection?.SendAsync("Message", user.Id, callback, agrs);
                }
                else
                {
                    // 加入消息队列(只能通过用户发送，Id会在重连时改变)
                    EnqueueQueueMessage("Message", user.ToString(), callback, agrs);
                }
            }
        }

        /// <summary>
        /// 加入消息队列
        /// </summary>
        /// <param name="method">方法</param>
        /// <param name="to">目标</param>
        /// <param name="callback">回调函数</param>
        /// <param name="agrs">参数</param>
        private void EnqueueQueueMessage(string method, string to, string callback, object? agrs)
        {
            if (QueueMessagePeriod != 0)
            {
                QueueMessage.Enqueue((DateTime.Now, method, to, callback, agrs));

                if (!timer.Enabled && QueueMessagePeriod >= 0)
                {
                    // 启动任务
                    timer.Start();
                }
            }
        }

        /// <summary>
        /// 定时器
        /// </summary>
        /// <param name="sender">对象</param>
        /// <param name="e">事件</param>
        private void Timer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            if (QueueMessage.Any())
            {
                DateTime limit = DateTime.Now.AddMinutes(-1 * QueueMessagePeriod);

                // 为了防止Peek与Dequeue之间，插入OnReconnected的Dequeue处理
                lock (lockQueueMessage)
                {
                    while (QueueMessage.TryPeek(out (DateTime, string, string, string, object?) item))
                    {
                        // 判断是否过期
                        if (item.Item1 <= limit)
                        {
                            _ = QueueMessage.TryDequeue(out _);
                        }
                        else
                        {
                            break;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 注册事件
        /// </summary>
        /// <param name="method">事件</param>
        /// <param name="action">委托</param>
        public void On(string method, Action<string> action)
            => connection?.On(method, action);

        /// <summary>
        /// 注册事件
        /// </summary>
        /// <typeparam name="T">泛型</typeparam>
        /// <param name="method">事件</param>
        /// <param name="action">委托</param>
        public void On<T>(string method, Action<T> action)
            => connection?.On(method, action);

        /// <summary>
        /// 删除事件
        /// </summary>
        /// <param name="method">事件</param>
        public void Remove(string method)
            => connection?.Remove(method);
    }
}
