using CoreLibrary.Component;
using CoreLibrary.Models;
using log4net;
using MirrorHA.Module;
using Newtonsoft.Json.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Timers;

namespace MirrorHA.Common
{
    /// <summary>
    /// 心跳
    /// </summary>
    public class Heartbeat
    {
        /// <summary>
        /// 日志
        /// </summary>
        public ILog? Log { get; set; }

        /// <summary>
        /// Socket连接组件
        /// </summary>
        public SocketComponent Connector { get; set; } = new SocketComponent()
        {
            // 重试次数(无限制)
            Retry = -1,
            // 字符编码
            Encoding = Encoding.UTF8
        };

        /// <summary>
        /// HTTP通信组件
        /// </summary>
        public HttpComponent Http { get; set; } = new HttpComponent()
        {
            // 重试次数(不重试)
            Retry = 0,
        };

        /// <summary>
        /// 间隔时间
        /// </summary>
        public double Interval { get; set; } = 500;

        /// <summary>
        /// 时钟
        /// </summary>
        private System.Timers.Timer timer { get; set; } = new System.Timers.Timer() { Enabled = false };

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
        /// 是否请求连接服务端
        /// </summary>
        private bool isServerRequest { get; set; } = false;

        /// <summary>
        /// 是否连接
        /// </summary>
        private bool isConnected { get; set; } = false;

        /// <summary>
        /// 是否活动
        /// </summary>
        public bool IsActived { get; set; } = false;

        /// <summary>
        /// 是否切换活动状态(利用停止Socket的方式，让另一端心跳获得活动时用)
        /// </summary>
        private bool isChangeActived { get; set; } = false;

        /// <summary>
        /// 判断是否有连接
        /// </summary>
        public bool HasConnected => Connector.Sockets.Any(x => x.Key != "Server" && x.Value.Connected);

        /// <summary>
        /// 指令集
        /// </summary>
        public enum Instruction
        {
            /// <summary>
            /// 同步数据
            /// </summary>
            Synchronize,
            /// <summary>
            /// 是否活动
            /// </summary>
            IsActived,
            /// <summary>
            /// 切换活动状态
            /// </summary>
            ChangeActived,
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        public Heartbeat()
        {
            Log = LogManager.GetLogger($"Heartbeat");
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="bind">绑定地址</param>
        /// <param name="connection">连接地址</param>
        public Heartbeat(string bind, string? connection = null)
        {
            Log = LogManager.GetLogger($"Heartbeat");

            // 实例化
            Connector = instance(bind, connection);
        }

        /// <summary>
        /// 实例化
        /// </summary>
        public void Instance()
        {
            if (Unities.Config != null && Unities.Config.Heartbeat != null)
            {
                // 实例化
                Connector = instance(Unities.Config.Heartbeat.Binding, Unities.Config.Heartbeat.Connection);
            }
        }

        /// <summary>
        /// 是否被实例化
        /// </summary>
        /// <returns></returns>
        public bool IsInstanced() => Connector.Binding != null;

        /// <summary>
        /// 实例化
        /// </summary>
        /// <param name="bind">绑定地址</param>
        /// <param name="connection">连接地址</param>
        private SocketComponent instance(string? bind, string? connection = null)
        {
            SocketComponent connector = new SocketComponent()
            {
                // 日志
                Log = Log,
                // 重试次数
                Retry = Connector.Retry,
                // 字符编码
                Encoding = Connector.Encoding,
            };

            // 绑定地址
            if (!string.IsNullOrEmpty(bind))
            {
                string[] str = bind.Split(':');

                // 地址
                IPAddress ip = IPAddress.Any;
                if (IPAddress.TryParse(str[0], out IPAddress? addr))
                {
                    ip = addr;
                }
                // 端口
                int port = int.Parse(str[1]);
                // 绑定地址
                connector.Binding = new IPEndPoint(ip, port);
            }

            // 连接地址
            if (!string.IsNullOrEmpty(connection))
            {
                string[] str = connection.Split(':');
                // 地址
                IPAddress ip = IPAddress.Any;
                if (IPAddress.TryParse(str[0], out IPAddress? addr))
                {
                    ip = addr;
                }
                // 端口
                int port = int.Parse(str[1]);
                // 追加连接地址
                connector.Connections.Add(new IPEndPoint(ip, port));
            }

            return connector;
        }

        /// <summary>
        /// 启动
        /// </summary>
        public void Start()
        {
            if (IsActived) return;

            Log?.Debug($"启动");
            IsActived = true;

            // 服务端
            if (!Connector.Connections.Any())
            {
                // 关联请求事件
                if (Accept != null)
                {
                    Connector.Accept += Accept;
                }
                else
                {
                    Connector.Accept += OnAccept;
                }
            }
            else
            {
                // 关联连接事件
                if (Connect != null)
                {
                    Connector.Connect += Connect;
                }
                else
                {
                    Connector.Connect += OnConnect;
                }
            }

            // 关联接受消息事件
            if (Receive != null)
            {
                Connector.Receive += Receive;
            }
            else
            {
                Connector.Receive += OnReceive;
            }

            // 开始套接字连接
            Connector.Begin();

            // 任务事件
            timer.Elapsed += Timer_Elapsed;

            // 服务端
            if (!Connector.Connections.Any())
            {
                // 为了让客户端请求生效
                Thread.Sleep(2000);

                // 开始心跳监测
                if (Unities.Config?.Heartbeat?.Interval == null)
                {
                    // 默认值
                    timer.Interval = Interval;
                }
                else if (Unities.Config?.Heartbeat?.Interval <= 0)
                {
                    // 默认值
                    timer.Interval = Interval;
                }
                else
                {
                    timer.Interval = Unities.Config?.Heartbeat.Interval ?? Interval;
                }

                timer.Start();
            }
        }

        /// <summary>
        /// 停止
        /// </summary>
        public void Stop()
        {
            if (!IsActived) return;

            // 停止心跳监测
            timer.Stop();
            // 任务事件
            timer.Elapsed -= Timer_Elapsed;

            // 解除接受消息事件
            if (Receive != null)
            {
                Connector.Receive -= Receive;
            }
            else
            {
                Connector.Receive -= OnReceive;
            }

            // 解除请求事件
            if (Accept != null)
            {
                Connector.Accept -= Accept;
            }
            else
            {
                Connector.Accept -= OnAccept;
            }

            // 解除连接事件
            if (Connect != null)
            {
                Connector.Connect -= Connect;
            }
            else
            {
                Connector.Connect -= OnConnect;
            }

            // 结束套接字连接
            Connector.End();
            Unities.IsActived = false;
            IsActived = false;
            isConnected = false;

            Log?.Debug($"停止");
        }

        /// <summary>
        /// 心跳任务
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void Timer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            try
            {
                elapsed();
            }
            catch (Exception ex)
            {
                Log?.Error(ex.ToString());
            }
        }

        private void elapsed()
        {
            timer.Stop();

            // 客户端
            if (Connector.Connections.Any())
            {
                KeyValuePair<string, Socket> server = Connector.Sockets.FirstOrDefault();

                if (server.Value != null)
                {
                    // 断开连接
                    if (!server.Value.Connected)
                    {
                        // 如果断开连接，套接字组件会尝试重新连接
                        // 未请求时，再次请求连接服务器
                        if (!isServerRequest)
                        {
                            if (Connect != null)
                            {
                                Connect?.Invoke(this, server.Value, $"{server.Key} 断开连接", 1);
                            }
                            else
                            {
                                Log?.Error($"{server.Key} 断开连接");
                            }

                            isServerRequest = true;
                            Connector.Begin();

                            // 验证
                            if (!Verify())
                            {
                                // 设为活动
                                SetActived();
                            }
                            else
                            {
                                Thread.Sleep(2000);
                            }
                        }
                        else
                        {
                            // 验证
                            if (!Verify())
                            {
                                // 设为活动
                                SetActived();
                            }
                            else
                            {
                                Thread.Sleep(2000);
                            }
                        }
                    }
                    else
                    {
                        isServerRequest = false;
                    }
                }
                else if (IsActived && !(Unities.IsActived ?? false) && !isChangeActived)
                {
                    // 设为活动
                    SetActived();
                    isConnected = true;
                }
            }
            // 服务端
            else
            {
                // 是否存在连接的客户端
                bool hasConected = false;

                // 遍历客户端
                foreach (KeyValuePair<string, Socket> client in Connector.Sockets.Where(x => x.Key != "Server"))
                {
                    // 连接的场合
                    if (client.Value.Connected)
                    {
                        hasConected = true;
                        break;
                    }
                    // 断开的场合
                    else if (!isConnected)
                    {
                        if (Connect == null)
                        {
                            Log?.Warn($"{client.Key} 断开连接");
                            // 播放系统警告声音
                            //SystemSounds.Exclamation.Play();
                        }
                        else
                        {
                            Connect?.Invoke(this, client.Value, $"{client.Key} 断开连接", 1);
                        }
                    }
                }

                if (IsActived && !(Unities.IsActived ?? false) && !isConnected && !isChangeActived)
                {
                    // 设置活动状态
                    SetActived(!hasConected);
                    isConnected = true;
                }
            }

            timer.Start();
        }

        /// <summary>
        /// 请求事件
        /// </summary>
        /// <param name="component">组件</param>
        /// <param name="socket">套接字</param>
        /// <param name="args">信息</param>
        /// <param name="state">状态</param>
        public void OnAccept(object component, Socket? socket, object args, int state)
        {
            if (state == 1)
            {
                Log?.Error($"{args}");
            }
            else if (state == 2)
            {
                Log?.Warn($"{args}");
            }
            else
            {
                Log?.Debug($"{args}");
            }

            // 活动状态时
            if (state == 0 && Unities.Config != null)
            {
                string body = $"{Unities.IsActived ?? false}";

                // 向请求连接的客户端同步活动状态信息
                Log?.Debug($"Send: {Instruction.IsActived}#{body}");
                Connector.Send($"{Instruction.IsActived}#{body}");
            }
        }

        /// <summary>
        /// 连接事件
        /// </summary>
        /// <param name="component">组件</param>
        /// <param name="socket">套接字</param>
        /// <param name="args">信息</param>
        /// <param name="state">状态</param>
        public void OnConnect(object component, Socket? socket, object args, int state)
        {
            if (state == 1)
            {
                Log?.Error($"Connect: {args}");
            }
            else if (state == 2)
            {
                Log?.Warn($"Connect: {args}");
            }
            else
            {
                Log?.Debug($"Connect: {args}");
            }

            // 首次连接
            if (!isConnected && !isChangeActived)
            {
                if (state != 0)
                {
                    // 设为活动
                    SetActived(true);
                }
                isConnected = true;

                // 为了让活动状态同步完成
                Thread.Sleep(2000);
            }

            // 客户端
            if (Connector.Connections.Any() && state == 0)
            {
                isChangeActived = false;

                // 开始心跳监测
                timer.Interval = Unities.Config?.Heartbeat?.Interval ?? Interval;
                timer.Start();
            }

            // 活动状态时
            if (state == 0 && Unities.Config != null)
            {
                string body = $"{Unities.IsActived ?? false}";

                // 向被请求的服务端同步活动状态信息
                Log?.Debug($"Send: {Instruction.IsActived}#{body}");
                Connector.Send($"{Instruction.IsActived}#{body}");
            }
        }

        /// <summary>
        /// 接收信息事件
        /// </summary>
        /// <param name="component">组件</param>
        /// <param name="socket">套接字</param>
        /// <param name="args">信息</param>
        /// <param name="state">状态</param>
        public void OnReceive(object component, Socket? socket, object args, int state)
        {
            if (state == 1)
            {
                Log?.Error($"Receive: {args}");
            }
            else if (state == 2)
            {
                Log?.Warn($"Receive: {args}");
            }
            else
            {
                Log?.Debug($"Receive: {args}");
            }

            // 服务端
            if (state != 0 && !(Unities.IsActived ?? false) && !Connector.Connections.Any())
            {
                // 验证
                List<string>? verify = Unities.Config?.Heartbeat?.Verify;

                if (verify != null && verify.Any())
                {
                    bool isVerify = false;

                    foreach (string url in verify)
                    {
                        if (!string.IsNullOrEmpty(url))
                        {
                            JObject? request = Http.Request(url);
                            if (Http.IsOK(request))
                            {
                                isVerify = true;
                                break;
                            }
                        }
                    }

                    if (!isVerify)
                    {
                        // 设为活动
                        SetActived();
                    }
                }
            }

            else if (state == 0)
            {
                string message = $"{args}";

                // 同步数据
                if (message.StartsWith($"{Instruction.Synchronize}#"))
                {
                    string synchronize = message.Substring($"{Instruction.Synchronize}#".Length);

                    // 同步监控进程配置
                    if (synchronize.StartsWith("Monitor#"))
                    {
                        //string body = synchronize.Substring($"Monitor#".Length);

                        //List<MonitorConfig>? config = Newtonsoft.Json.JsonConvert.DeserializeObject<List<MonitorConfig>>(body);
                        //if (config != null)
                        //{
                        //    if (Unities.Config!.Monitor == null || !Unities.Config!.Monitor.Any())
                        //    {
                        //        // 更新配置
                        //        Unities.Config!.Monitor = config;

                        //        // 持久化配置
                        //        Unities.Config.WriteJson(Unities.ConfigPath);
                        //    }
                        //}
                    }
                    // 同步数据库配置
                    else if (synchronize.StartsWith("Database#"))
                    {
                        //string body = synchronize.Substring($"Database#".Length);

                        //List<DataBaseConfig>? config = Newtonsoft.Json.JsonConvert.DeserializeObject<List<DataBaseConfig>>(body);

                        //if (config != null)
                        //{
                        //    if (Unities.Config!.DataBase == null || !Unities.Config!.DataBase.Any())
                        //    {
                        //        // 更新配置
                        //        Unities.Config!.DataBase = config;

                        //        // 持久化配置
                        //        Unities.Config.WriteJson(Unities.ConfigPath);
                        //    }
                        //}
                    }
                    // 文件同步监视配置
                    else if (synchronize.StartsWith("FileWatcher#"))
                    {
                        //string body = synchronize.Substring($"FileWatcher#".Length);

                        //List<FileWatcherConfig>? config = Newtonsoft.Json.JsonConvert.DeserializeObject<List<FileWatcherConfig>>(body);

                        //if (config != null)
                        //{
                        //    if (Unities.Config!.FileWatcher == null || !Unities.Config!.FileWatcher.Any())
                        //    {
                        //        // 更新配置
                        //        Unities.Config!.FileWatcher = config;

                        //        // 持久化配置
                        //        Unities.Config.WriteJson(Unities.ConfigPath);
                        //    }
                        //}
                    }
                }
                // 活动状态
                else if (message.StartsWith($"{Instruction.IsActived}#") && Unities.IsActived is null)
                {
                    isConnected = true;
                    string body = message.Substring($"{Instruction.IsActived}#".Length);
                    SetActived(!bool.Parse(body));
                }
                // 切换活动状态
                else if (message.StartsWith($"{Instruction.ChangeActived}#"))
                {
                    // 利用停止Socket的方式，让另一端心跳获得活动
                    // -----------------------------------------
                    //isServerRequest = true;
                    //Connector.Log = null;

                    //// 结束套接字连接
                    //Connector.Stop();

                    //// 非活动状态
                    //SetActived(false);

                    //// 再次套接字连接
                    //Connector.Log = Log;
                    //Connector.Start();
                    // -----------------------------------------

                    string[] cmd = message.Split("#");
                    if (cmd.Length > 1)
                    {
                        bool isActived = bool.Parse(cmd[1]);

                        // 变更活动状态
                        SetActived(isActived);

                        // 处于非活动状态
                        if (!isActived)
                        {
                            // 杀掉全部进程
                            Unities.Monitor.KillAll();

                            // 删除监控地址
                            Unities.Monitor.RemoveAddress();

                            // 切换时间
                            Unities.Database.ChangeActiveDateTime = DateTime.Now;
                        }
                        else
                        {
                            // 切换时间
                            Unities.Database.ChangeActiveDateTime = DateTime.MinValue;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 设置活动状态
        /// </summary>
        /// <param name="actived">活动状态</param>
        public void SetActived(bool actived = true)
        {
            Log?.Debug($"设置活动状态: {Unities.IsActived ?? false} -> {actived}");
            if (Unities.IsActived == actived) return;

            Unities.IsActived = actived;

            if (!actived)
            {
                // 移除网络地址
                Unities.Database.RemoveAddress();

                // 启动文件监视
                Unities.FileWatcher.Start();

                // 停止进程监控
                Unities.Monitor.Stop();
            }
            else
            {
                // 停止文件监视
                Unities.FileWatcher.Stop();

                // 启动进程监控
                //Task.Run(() => Unities.Monitor.Start());
                Unities.Monitor.Start();
            }
        }

        /// <summary>
        /// 获取活动状态
        /// </summary>
        /// <returns>活动状态</returns>
        public bool GetActived() => Unities.IsActived ?? false;

        /// <summary>
        /// 变更活动状态
        /// </summary>
        /// <returns>变更结果</returns>
        public bool ChangeActived()
        {
            // 变更结果
            bool result = false;
            // 检查是否有连接
            bool connected = false;

            if (!IsActived) return result;

            _ = Parallel.ForEach(Connector.Sockets.Keys.Where(x => x != "Server"), key =>
            {
                if (Connector.Sockets[key].Connected)
                {
                    connected = true;
                }
            });

            if (connected)
            {
                // 处于活动状态
                if (Unities.IsActived ?? false)
                {
                    // 有连接的场合
                    if (Connector.Sockets.Any(x => x.Key != "Server"))
                    {
                        // 利用停止Socket的方式，让另一端心跳获得活动
                        // -----------------------------------------
                        //Connector.Log = null;
                        //isChangeActived = true;

                        //// 停止(会等待TIME_WAIT结束，Tcp协议规定)
                        //Connector.End();

                        //// 非活动状态
                        //SetActived(false);

                        //// 启动
                        //Connector.Log = Log;
                        //Connector.Begin();

                        //if (Connector.Connections.Any())
                        //{
                        //    Task.Run(() =>
                        //    {
                        //        // 等待TIME_WAIT结束
                        //        Thread.Sleep(20000);
                        //        // 防止当TIME_WAIT时，发生断联时，无法获取活动状态
                        //        isChangeActived = false;
                        //    });
                        //}
                        // -----------------------------------------

                        // 变更活动状态
                        SetActived(false);

                        // 杀掉全部进程
                        Unities.Monitor.KillAll();

                        // 切换时间
                        Unities.Database.ChangeActiveDateTime = DateTime.Now;

                        // 变更另一侧心跳的状态
                        Log?.Debug($"Send: {Instruction.IsActived}#{true}");
                        Connector.Send($"{Instruction.ChangeActived}#{true}");
                    }
                }
                else
                {
                    // 变更另一侧心跳的状态
                    Log?.Debug($"Send: {Instruction.IsActived}#{false}");
                    Connector.Send($"{Instruction.ChangeActived}#{false}");

                    // 等待消息到达
                    Thread.Sleep(2000);

                    // 变更活动状态
                    SetActived(true);

                    // 切换时间
                    Unities.Database.ChangeActiveDateTime = DateTime.MinValue;

                    result = true;
                }
            }
            else
            {
                result = true;
            }

            return result;
        }

        /// <summary>
        /// 检查配置是否有效
        /// </summary>
        /// <returns>检查结果</returns>
        public List<string> CheckConfig(HeartbeatConfig? config = null)
        {
            List<string> result = new List<string>();

            if (config != null)
            {
                // 绑定地址
                if (string.IsNullOrEmpty(config.Binding))
                {
                    result.Add($"未设置绑定地址");
                }
                else
                {
                    string[] address = config.Binding!.Split(':');

                    if (address.Length == 2)
                    {
                        // 检查绑定地址是否正确
                        if (IPAddress.TryParse(address[0], out IPAddress? ip))
                        {
                            // 检查端口是否正确
                            if (int.TryParse(address[1], out int port))
                            {
                                try
                                {
                                    _ = new IPEndPoint(ip, port);
                                }
                                catch
                                {
                                    result.Add($"绑定地址有误: {config.Binding}");
                                }
                            }
                            else
                            {
                                result.Add($"绑定地址有误: {config.Binding}");
                            }
                        }
                        else
                        {
                            result.Add($"绑定地址有误: {config.Binding}");
                        }
                    }
                    else
                    {
                        result.Add($"绑定地址有误: {config.Binding}");
                    }
                }

                // 连接地址
                if (!string.IsNullOrEmpty(config.Connection))
                {
                    string[] address = config.Connection!.Split(':');

                    if (address.Length == 2)
                    {
                        // 检查连接地址是否正确
                        if (IPAddress.TryParse(address[0], out IPAddress? ip))
                        {
                            // 检查端口是否正确
                            if (int.TryParse(address[1], out int port))
                            {
                                try
                                {
                                    _ = new IPEndPoint(ip, port);
                                }
                                catch
                                {
                                    result.Add($"连接地址有误: {config.Connection}");
                                }
                            }
                            else
                            {
                                result.Add($"连接地址有误: {config.Connection}");
                            }
                        }
                        else
                        {
                            result.Add($"连接地址有误: {config.Connection}");
                        }
                    }
                    else
                    {
                        result.Add($"连接地址有误: {config.Connection}");
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 检查是配置是否有变更
        /// </summary>
        /// <param name="config">变更配置</param>
        /// <returns>变更项</returns>
        public Dictionary<string, List<string>> ChangedConfig(HeartbeatConfig config)
        {
            // 变更项
            Dictionary<string, List<string>> result = new Dictionary<string, List<string>>();

            if (Unities.Config?.Heartbeat != null)
            {
                List<string> list = new List<string>();
                HeartbeatConfig heartbeat = Unities.Config?.Heartbeat!;

                // 验证接口
                if (!Unities.ListCompare(config.Verify, heartbeat.Verify))
                {
                    list.Add("Verify");
                }

                // 是否有效变更
                if (config.IsVerifyAddress != heartbeat.IsVerifyAddress)
                {
                    list.Add("IsVerifyAddress");
                }

                // 远程活动状态接口
                if (!Unities.StringCompare(config.RemoteActived, heartbeat.RemoteActived))
                {
                    list.Add("RemoteActived");
                }

                // 心跳频率
                if (config.Interval != heartbeat.Interval)
                {
                    list.Add("Interval");
                }
            }

            return result;
        }

        /// <summary>
        /// 验证有效性
        /// </summary>
        /// <param name="isVerifyAddress">是否校验地址</param>
        /// <returns>结果</returns>
        private bool Verify()
        {
            bool result = false;

            // 根据指定的验证接口进行校验
            List<string>? verify = Unities.Config?.Heartbeat?.Verify;
            if (verify != null && verify.Any())
            {
                foreach (string url in verify)
                {
                    if (!string.IsNullOrEmpty(url))
                    {
                        JObject? request = Http.Request(url);
                        if (Http.IsOK(request))
                        {
                            result = true;
                            break;
                        }
                    }
                }
            }
            // 根据虚拟地址进行校验
            else if (Unities.Config?.Heartbeat?.IsVerifyAddress ?? false)
            {
                bool isVerify = false;
                NetworkComponent network = new NetworkComponent();

                // 监控进程配置
                if (Unities.Config?.Monitor != null && !isVerify)
                {
                    foreach (MonitorConfig monitor in Unities.Config?.Monitor!)
                    {
                        if (!string.IsNullOrEmpty(monitor.IP))
                        {
                            // 验证地址是否
                            isVerify = network.IsOnlineHost(monitor.IP, 0);
                            if (isVerify) break;
                        }
                    }
                }

                // 数据库配置
                if (Unities.Config?.Database != null && !isVerify)
                {
                    foreach (DatabaseConfig database in Unities.Config?.Database!)
                    {
                        if (!string.IsNullOrEmpty(database.IP))
                        {
                            // 验证地址是否
                            isVerify = network.IsOnlineHost(database.IP, 0);
                            if (isVerify) break;
                        }
                    }
                }
            }

            return result;
        }
    } 
}
