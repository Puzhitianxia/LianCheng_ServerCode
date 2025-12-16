using CoreLibrary.Class;
using CoreLibrary.Interface;
using CoreLibrary.Models;
using log4net;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace CoreLibrary.Component
{
    /// <summary>
    /// Socket连接组件
    /// </summary>
    public class SocketComponent : Class.Component
    {
        /// <summary>
        /// 通信连接<IP, Socket>
        /// </summary>
        public ConcurrentDictionary<string, Socket> Sockets { get; set; } = new ConcurrentDictionary<string, Socket>();

        /// <summary>
        /// 绑定地址
        /// </summary>
        public IPEndPoint? Binding { get; set; }

        /// <summary>
        /// 可排队等待接受的传入连接数
        /// </summary>
        public int Listen { get; set; } = 10;

        /// <summary>
        /// 连接地址(用于客户端)
        /// </summary>
        public List<IPEndPoint> Connections { get; set; } = new List<IPEndPoint>();

        /// <summary>
        /// 接收信息长度
        /// </summary>
        public int BufferSize { get; set; } = 1024;

        /// <summary>
        /// 重试次数
        /// </summary>
        public int Retry { get; set; } = 3;

        /// <summary>
        /// 重试间隔时间
        /// </summary>
        public int RetryInterval { get; set; } = 1000 * 3;

        /// <summary>
        /// 字符编码
        /// </summary>
        public Encoding Encoding { get; set; } = Encoding.ASCII;

        /// <summary>
        /// 请求事件
        /// </summary>
        public event SocketHandler? Accept;

        /// <summary>
        /// 连接事件
        /// </summary>
        public event SocketHandler? Connect;

        /// <summary>
        /// 接受消息事件
        /// </summary>
        public event SocketHandler? Receive;

        /// <summary>
        /// 构造函数
        /// </summary>
        public SocketComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public SocketComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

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
                    // 绑定地址
                    ComponentSetting? setting = GetComponentSetting("Bind");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        string[] bind = setting.Body!.Value.Split(':');

                        // 地址
                        IPAddress ip = IPAddress.Any;
                        if (IPAddress.TryParse(bind[0], out IPAddress? addr))
                        {
                            ip = addr;
                        }
                        // 端口
                        int port = int.Parse(bind[1]);
                        // 服务绑定地址
                        Binding = new IPEndPoint(ip, port);
                    }

                    // 连接地址
                    setting = GetComponentSetting("Connection");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        string[] connection = setting.Body!.Value.Split(';');
                        foreach (string item in connection)
                        {
                            string[] addr = item.Split(':');
                            // 地址
                            IPAddress.TryParse(addr[0], out IPAddress? ip);
                            if (ip != null)
                            {
                                // 端口
                                if (int.TryParse(addr[1], out int port))
                                {
                                    // 追加连接地址
                                    Connections.Add(new IPEndPoint(ip, port));
                                }
                            }
                        }
                    }

                    // 连接数
                    setting = GetComponentSetting("Listen");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        int value = int.Parse(setting.Body!.Value);
                        if (value > 0)
                        {
                            Listen = value;
                        }
                    }

                    // 接收信息长度
                    setting = GetComponentSetting("BufferSize");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        int value = int.Parse(setting.Body!.Value);
                        if (value > 0)
                        {
                            BufferSize = value;
                        }
                    }

                    // 重试次数
                    setting = GetComponentSetting("Retry");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Retry = int.Parse(setting.Body!.Value);
                    }

                    // 重试间隔时间
                    setting = GetComponentSetting("RetryInterval");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        RetryInterval = int.Parse(setting.Body!.Value);
                    }

                    // 字符编码
                    setting = GetComponentSetting("Encoding");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        try
                        {
                            Encoding = Encoding.GetEncoding(setting.Body!.Value);
                        }
                        catch
                        {
                            // 注册编码集
                            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                            // 再次获取字符编码
                            Encoding = Encoding.GetEncoding(setting.Body!.Value);
                        }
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
        /// 重置
        /// </summary>
        public override void Reset()
        {
            base.Reset();
            Initial();
        }

        /// <summary>
        /// 启动
        /// </summary>
        public override void Start()
        {
            if (IsActived) return;

            if (Binding is null)
            {
                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 未指定绑定地址");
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
            else
            {
                base.Start();

                if (IsActived)
                {
                    try
                    {
                        // 创建套接字连接
                        Begin();
                    }
                    catch
                    {
                        base.Stop();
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
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// 停止
        /// </summary>
        public override void Stop()
        {
            // 活动状态
            if (IsActived)
            {
                // 结束套接字连接
                End();

                // 清空连接地址
                Connections = new List<IPEndPoint>();

                // 清空通信连接
                Sockets = new ConcurrentDictionary<string, Socket>();

                base.Stop();
            }
        }

        /// <summary>
        /// 开始套接字连接
        /// </summary>
        public void Begin()
        {
            // 服务端
            if (!Connections.Any())
            {
                if (!Sockets.ContainsKey("Server"))
                {
                    // 定义套接字
                    Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                    // 启用端口复用
                    socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);

                    if (Binding != null)
                    {
                        // 解除前回绑定
                        if (socket.Blocking)
                        {
                            socket.Blocking = false;
                        }
                        // 绑定监听的网络节点
                        socket.Bind(Binding);
                    }

                    // 监听队列长度
                    socket.Listen(Listen);
                    // 监听客户端的请求
                    socket.BeginAccept(new AsyncCallback(AcceptCallBack), socket);
                    // 追加通信连接
                    Sockets.TryAdd("Server", socket);

                    IPEndPoint? point = socket.LocalEndPoint as IPEndPoint;
                    Log?.Info($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 启动Socket服务: {point?.Address}:{point?.Port}");
                }
            }
            // 客户端
            else
            {
                Connections.ForEach(x =>
                {
                    string address = $"{x.Address}:{x.Port}";

                    // 定义套接字
                    Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

                    // 启用端口复用
                    socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);

                    if (Binding != null)
                    {
                        // 绑定监听的网络节点
                        socket.Bind(Binding);
                    }

                    StateObject state = new StateObject()
                    {
                        Socket = socket,
                        Point = x,
                        Retry = Retry,
                        State = "连接"
                    };

                    // 连接服务端
                    socket.BeginConnect(x, new AsyncCallback(ConnectCallBack), state);

                    //if (!Sockets.ContainsKey(address))
                    //{
                    //    // 定义套接字
                    //    Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

                    //    // 启用端口复用
                    //    socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);

                    //    if (Binding != null)
                    //    {
                    //        // 绑定监听的网络节点
                    //        socket.Bind(Binding);
                    //    }

                    //    StateObject state = new StateObject()
                    //    {
                    //        Socket = socket,
                    //        Point = x,
                    //        Retry = Retry,
                    //        State = "连接"
                    //    };

                    //    // 连接服务端
                    //    socket.BeginConnect(x, new AsyncCallback(ConnectCallBack), state);
                    //}
                    //else
                    //{
                    //    // 获取套接字
                    //    Socket socket = Sockets[address];

                    //    StateObject state = new StateObject()
                    //    {
                    //        Socket = socket,
                    //        Point = x,
                    //        Retry = Retry,
                    //        State = "连接"
                    //    };

                    //    // 连接服务端
                    //    socket.BeginConnect(x, new AsyncCallback(ConnectCallBack), state);
                    //}
                });
            }
        }

        /// <summary>
        /// 结束套接字连接
        /// </summary>
        public void End()
        {
            // 连接客户端的套接字
            List<string> clients = Sockets.Where(x => x.Key != "Server").Select(x => x.Key).ToList();

            clients.ForEach(key =>
            {
                Socket socket = Sockets[key];

                if (socket.Connected)
                {
                    socket.Blocking = false;
                    socket.Shutdown(SocketShutdown.Both);
                    socket.Close();
                    socket.Dispose();
                    Sockets.TryRemove(key, out _);

                    Connect?.Invoke(this, socket, $"关闭连接 {key}", 2);
                }
            });

            // 服务器
            if (!Connections.Any())
            {
                Socket socket = Sockets["Server"];
                socket.Blocking = false;
                //socket.Shutdown(SocketShutdown.Send);
                socket.Close();
                socket.Dispose();
                Sockets.TryRemove("Server", out _);

                Accept?.Invoke(this, socket, $"关闭连接 {Binding}", 2);
            }
        }

        /// <summary>
        /// 回调服务端连接
        /// </summary>
        /// <param name="result">回调内容</param>
        private void ConnectCallBack(IAsyncResult result)
        {
            // 连接信息
            StateObject? state = result.AsyncState as StateObject;
            //Log?.Debug($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] State: {state?.State}");

            try
            {
                if (state != null)
                {
                    // 连接地址
                    IPEndPoint? point = state.Point;

                    if (point != null)
                    {
                        // 服务端网络结点地址
                        string address = $"{point.Address}:{point.Port}";

                        if (state.Socket != null)
                        {
                            if (state.Socket.Connected)
                            {
                                if (!Sockets.ContainsKey(address))
                                {
                                    // 追加通信连接
                                    Sockets.TryAdd(address, state.Socket);
                                }
                                else
                                {
                                    Sockets[address] = state.Socket;
                                }
                                //Log?.Debug($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 连接请求 {address}");
                                Connect?.Invoke(this, state.Socket, $"请求连接 {address} 成功");

                                // 接收服务端信息
                                state = new StateObject()
                                {
                                    Socket = state.Socket,
                                    Point = state.Point,
                                    Buffer = new byte[BufferSize],
                                    Retry = Retry
                                };
                                state.Socket.BeginReceive(state.Buffer, 0, BufferSize, SocketFlags.None, new AsyncCallback(ReceiveCallBack), state);
                            }
                            // 重试次数 < 0时，无限重连
                            else if (state.Retry != 0)
                            {
                                if (Sockets.ContainsKey(address))
                                {
                                    if (Sockets[address].Connected)
                                    {
                                        return;
                                    }
                                }

                                string error = $"未建立连接，重新求连接 {point.Address}:{point.Port}";
                                if (Connect == null)
                                {
                                    Log?.Warn($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {error}");
                                }
                                else
                                {
                                    Connect?.Invoke(this, state.Socket, error, 2);
                                }

                                // 延迟
                                Thread.Sleep(RetryInterval);

                                // 重试次数
                                state!.Retry--;
                                state.State = "重试";

                                // 连接服务端
                                state.Socket.BeginConnect(point, new AsyncCallback(ConnectCallBack), state);
                            }
                            else
                            {
                                throw new Exception($"连接请求 {address} 失败");
                            }
                        }
                        else
                        {
                            throw new Exception($"连接请求 {address} 失败");
                        }
                    }
                    else
                    {
                        throw new Exception($"未设置连接地址");
                    }
                }
            }
            catch (Exception ex)
            {
                Stop();
                State = "异常";
                Connect?.Invoke(this, state?.Socket, ex.ToString(), 1);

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
        /// 回调客户端请求
        /// </summary>
        /// <param name="result">回调内容</param>
        private void AcceptCallBack(IAsyncResult result)
        {
            // 获取服务套接字
            Socket? sender = result.AsyncState as Socket;

            try
            {
                if (sender != null)
                {
                    Socket client;
                    try
                    {
                        // 检查是否被关闭
                        client = sender.EndAccept(result);
                    }
                    catch
                    {
                        return;
                    }

                    // 获取客户请求的套接字
                    // 客户端网络结点
                    IPEndPoint? point = client.RemoteEndPoint as IPEndPoint;

                    if (point != null)
                    {
                        // 客户端网络结点地址
                        string address = $"{point.Address}:{point.Port}";

                        if (!Sockets.ContainsKey(address))
                        {
                            // 追加通信连接
                            Sockets.TryAdd(address, client);
                            //Log?.Debug($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 收到 {address} 连接请求");
                            Accept?.Invoke(this, client, $"收到 {address} 连接请求");
                        }
                        else
                        {
                            Sockets[address] = client;
                            Accept?.Invoke(this, client, $"收到 {address} 连接请求");
                        }

                        // 接收客户端信息
                        StateObject state = new StateObject()
                        {
                            Socket = client,
                            Buffer = new byte[BufferSize]
                        };
                        client.BeginReceive(state.Buffer, 0, BufferSize, SocketFlags.None, new AsyncCallback(ReceiveCallBack), state);
                    }

                    // 监听客户端的请求
                    sender.BeginAccept(new AsyncCallback(AcceptCallBack), sender);
                }
            }
            catch (Exception ex)
            {
                Stop();
                State = "异常";
                Accept?.Invoke(this, sender, ex.ToString(), 1);
                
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
        /// 回调客户端信息
        /// </summary>
        /// <param name="result">回调内容</param>
        private void ReceiveCallBack(IAsyncResult result)
        {
            // 接收客户端信息
            StateObject? state = result.AsyncState as StateObject;

            try
            {
                if (state != null && state.Socket != null)
                {
                    if (state.Socket.Connected)
                    {
                        // 数据长度
                        int size = state.Socket.EndReceive(result, out SocketError error);

                        // 正常的场合
                        if (size > 0)
                        {
                            // 获取接收的信息
                            string value = Encoding.GetString(state.Buffer!, 0, size);
                            Task.Run(() =>
                            {
                                try
                                {
                                    Receive?.Invoke(this, state.Socket, value);
                                }
                                catch (Exception ex)
                                {
                                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                                }
                            });

                            // 接收客户端信息
                            state.Buffer = new byte[BufferSize];
                            state.Socket?.BeginReceive(state.Buffer, 0, BufferSize, SocketFlags.None, new AsyncCallback(ReceiveCallBack), state);
                        }
                        // 连接断开
                        else
                        {
                            // 客户端网络结点
                            IPEndPoint? point = state.Socket?.RemoteEndPoint as IPEndPoint;

                            if (point != null)
                            {
                                // 客户端网络结点号
                                string address = $"{point.Address}:{point.Port}";

                                // 移除客户端连接
                                if (Sockets.TryRemove(address, out Socket? socket))
                                {
                                    if (Receive == null)
                                    {
                                        Log?.Warn($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 连接断开 {address}");
                                    }
                                    else
                                    {
                                        Receive?.Invoke(this, socket, $"连接断开 {address}", 2);
                                    }
                                }

                            }
                            // 关闭连接
                            state.Socket?.Shutdown(SocketShutdown.Both);
                            state.Socket?.Close();
                            state.Socket?.Dispose();

                            Begin();
                        }
                    }
                    // 连接断开(服务端)
                    else if (!Connections.Any())
                    {
                        // 客户端异常断开时，移除客户端连接，Close后不能获取结点
                        try
                        {
                            // 客户端网络结点
                            IPEndPoint? point = state.Socket?.RemoteEndPoint as IPEndPoint;

                            if (point != null)
                            {
                                // 客户端网络结点号
                                string address = $"{point.Address}:{point.Port}";

                                // 移除客户端连接
                                if (Sockets.TryRemove(address, out Socket? socket))
                                {
                                    if (Receive == null)
                                    {
                                        Log?.Warn($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 连接断开 {address}");
                                    }
                                    else
                                    {
                                        Receive?.Invoke(this, socket, $"连接断开 {address}", 2);
                                    }
                                }
                                // 关闭连接
                                state.Socket?.Shutdown(SocketShutdown.Both);
                                state.Socket?.Close();
                                state.Socket?.Dispose();
                            }
                        }
                        catch
                        {
                            ;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                State = "异常";
                Receive?.Invoke(this, state?.Socket, ex.ToString(), 1);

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
        /// 发送消息
        /// </summary>
        /// <param name="data">内容</param>
        /// <returns>全部连接是否发送成功</returns>
        public virtual bool Send(string data)
        {
            bool result = true;
            int size = 0;

            _ = Parallel.ForEach(Sockets.Keys.Where(x => x != "Server"), socket =>
            {
                int send = Send(socket, data);
                if (send == 0)
                {
                    result = false;
                }
                else
                {
                    size += send;
                }
            });

            return result && size > 0;
        }

        /// <summary>
        /// 发送消息
        /// </summary>
        /// <param name="address">地址</param>
        /// <param name="data">内容</param>
        /// <returns>发送字节数</returns>
        public virtual int Send(string address, string data)
        {
            int result = 0;

            // 根据地址获取套接字
            if (Sockets.ContainsKey(address))
            {
                result = Send(Sockets[address], data);
            }

            return result;
        }

        /// <summary>
        /// 发送消息
        /// </summary>
        /// <param name="socket">套接字</param>
        /// <param name="data">内容</param>
        /// <returns>发送字节数</returns>
        public virtual int Send(Socket socket, string data)
        {
            int result = 0;
            byte[] buffer = Encoding.GetBytes(data);

            // 获取远程地址
            IPEndPoint? point = socket.RemoteEndPoint as IPEndPoint;

            if (socket.Connected)
            {
                result = socket.Send(buffer);
            }
            else
            {
                // 未获取远程地址时,检索地址
                if (point == null)
                {
                    string? address = Sockets.Where(x => x.Value == socket).Select(x => x.Key).FirstOrDefault();

                    if (address != null)
                    {
                        string[] addr = address.Split(':');
                        // 地址
                        IPAddress.TryParse(addr[0], out IPAddress? ip);
                        if (ip != null)
                        {
                            // 端口
                            if (int.TryParse(addr[1], out int port))
                            {
                                point = new IPEndPoint(ip, port);
                            }
                        }
                    }
                }

                // 获取到远程地址时,重新连接
                if (point != null)
                {
                    //Log?.Warn($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 连接 {point.Address}:{point.Port} 中断");
                    Connect?.Invoke(this, socket, $"连接 {point.Address}:{point.Port} 中断", 1);

                    for (int retry = 0; retry <= Retry; retry++)
                    {
                        //Log?.Warn($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 重新请求连接 {point.Address}:{point.Port}");
                        Connect?.Invoke(this, socket, $"重新请求连接 {point.Address}:{point.Port}", 2);

                        try
                        {
                            // 定义套接字
                            socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

                            if (Binding != null)
                            {
                                // 启用端口复用
                                socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                                // 绑定监听的网络节点
                                socket.Bind(Binding);
                            }

                            // 连接服务端
                            socket.Connect(point);

                            if (socket.Connected)
                            {
                                // 接收客户端信息
                                StateObject state = new StateObject()
                                {
                                    Socket = socket,
                                    Buffer = new byte[BufferSize]
                                };
                                socket.BeginReceive(state.Buffer, 0, BufferSize, SocketFlags.None, new AsyncCallback(ReceiveCallBack), state);

                                // 再次发送
                                result = socket.Send(buffer);
                                break;
                            }
                        }
                        catch
                        {
                            socket.Blocking = false;
                            socket.Close();
                            Thread.Sleep(RetryInterval);
                        }
                        
                    }
                }
            }

            if (result == 0)
            {
                //Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 信息发送失败 {point?.Address}:{point?.Port}");
                Receive?.Invoke(this, socket, $"信息发送失败 {point?.Address}:{point?.Port}", 1);
            }

            return result;
        }
    }

    /// <summary>
    /// 状态对象类
    /// </summary>
    internal class StateObject
    {
        /// <summary>
        /// 套接字
        /// </summary>
        public Socket? Socket { get; set; }

        /// <summary>
        /// 地址
        /// </summary>
        public IPEndPoint? Point { get; set; }

        /// <summary>
        /// 接收值
        /// </summary>
        public byte[]? Buffer { get; set; }

        /// <summary>
        /// 重试次数
        /// </summary>
        public int Retry { get; set; }

        /// <summary>
        /// 状态
        /// </summary>
        public string State { get; set; } = string.Empty;
    }
}
