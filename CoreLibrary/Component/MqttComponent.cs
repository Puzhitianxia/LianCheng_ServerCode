using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using MQTTnet;
using MQTTnet.Server;
using Newtonsoft.Json;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace CoreLibrary.Component
{
    /// <summary>
    /// MQTT组件
    /// </summary>
    public class MqttComponent : Class.Component
    {
        /// <summary>
        /// 类型 0: Client; 1: Server
        /// </summary>
        public int Type { get; set; } = 0;

        /// <summary>
        /// 服务端
        /// </summary>
        public MqttServer? Server { get; set; }

        /// <summary>
        /// 服务端配置信息
        /// </summary>
        public MqttServerOptions? ServerOptions { get; set; }

        /// <summary>
        /// 客户端
        /// </summary>
        public MqttClient? Client { get; set; }

        /// <summary>
        /// 客户端配置信息
        /// </summary>
        public MqttClientOptions? ClientOptions { get; set; }

        /// <summary>
        /// 校验信息<user, password>
        /// </summary>
        public List<ValidatingSetting>? Validating { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        public MqttComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public MqttComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

        /// <summary>
        /// 初始化
        /// </summary>
        public override void Initial()
        {
            try
            {
                base.Initial();

                // 组件配置
                if (Body != null && Body.ComponentSetting != null && Body.ComponentSetting.Any())
                {
                    // 类型
                    ComponentSetting? setting = GetComponentSetting("Type");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Type = setting.Body!.Value.Equals("Server", StringComparison.OrdinalIgnoreCase) || setting.Body!.Value == "1" ? 1 : 0;
                    }

                    // 服务端
                    if (Type == 1 && ServerOptions == null)
                    {
                        MqttServerOptionsBuilder server = new MqttServerOptionsBuilder();

                        // 地址
                        setting = GetComponentSetting("Ip");
                        if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                        {
                            server = server.WithDefaultEndpointBoundIPAddress(IPAddress.Parse(setting.Body!.Value));
                        }
                        else
                        {
                            server = server.WithDefaultEndpoint();
                        }

                        // 端口
                        setting = GetComponentSetting("Port");
                        if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                        {
                            server = server.WithDefaultEndpointPort(int.Parse(setting.Body!.Value));
                        }

                        // 通信超时
                        setting = GetComponentSetting("TimeOut");
                        if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                        {
                            server = server.WithDefaultCommunicationTimeout(TimeSpan.FromMilliseconds(double.Parse(setting.Body!.Value)));
                        }

                        ServerOptions = server.Build();

                        // 凭证
                        setting = GetComponentSetting("Credentials");
                        if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                        {
                            // 点位信息路径是否为绝对路径
                            bool isAbsolutePath = Path.IsPathRooted(setting.Body!.Value);

                            // 读取配置信息
                            Validating = Common.ReadJson<List<ValidatingSetting>>(
                                isAbsolutePath ? setting.Body!.Value : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"{Line?.Body?.Directory}", $"{setting.Body!.Value}"));
                        }
                    }
                    // 客户端
                    else if (Type == 0 && ClientOptions == null)
                    {
                        MqttClientOptionsBuilder client = new MqttClientOptionsBuilder();

                        // 地址
                        setting = GetComponentSetting("Uri");
                        if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                        {
                            client = client.WithConnectionUri(setting.Body!.Value);
                        }

                        // 是否清除会话
                        setting = GetComponentSetting("CleanSession");
                        if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                        {
                            client = client.WithCleanSession(bool.Parse(setting.Body!.Value));
                        }

                        // 客户端ID
                        setting = GetComponentSetting("ClientId");
                        if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                        {
                            client = client.WithClientId(setting.Body!.Value);
                        }

                        // 凭证
                        setting = GetComponentSetting("Credentials");
                        if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                        {
                            string[] credentials = setting.Body!.Value.Split('@');
                            client = client.WithCredentials(credentials[0], credentials[1]);
                        }

                        // 用户属性
                        setting = GetComponentSetting("UserProperty");
                        if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                        {
                            // {key 1}={value 1};...;{key n}={value n}
                            string[] properties = setting.Body!.Value.Split(';');
                            foreach (string property in properties)
                            {
                                string[] item = property.Split('=');
                                client = client.WithUserProperty(item[0], item[1]);
                            }
                        }

                        // 协议包的发送间隔
                        setting = GetComponentSetting("KeepAlive");
                        if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                        {
                            client = client.WithKeepAlivePeriod(TimeSpan.FromMilliseconds(double.Parse(setting.Body!.Value)));
                        }

                        // 通信超时
                        setting = GetComponentSetting("TimeOut");
                        if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                        {
                            client = client.WithTimeout(TimeSpan.FromMilliseconds(double.Parse(setting.Body!.Value)));
                        }

                        ClientOptions = client.Build();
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

            base.Start();

            // 服务端
            if (Type == 1)
            {
                if (Server == null)
                {
                    // 创建服务器实例
                    Server = new MqttServerFactory().CreateMqttServer(ServerOptions);
                }

                // 启动服务端
                StartServerAsync().Wait();
                if (!Server.IsStarted)
                {
                    MqttServerTcpEndpointBaseOptions endpoint = ServerOptions!.DefaultEndpointOptions;
                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] IP: {endpoint.BoundInterNetworkAddress.MapToIPv4} Port: {endpoint.Port} 连接失败");
                    Stop();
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
            // 客户端
            else
            {
                if (Client == null)
                {
                    // 创建服务器实例
                    Client = new MqttClientFactory().CreateMqttClient() as MqttClient;
                }

                // 启动客户端连接
                StartClientAsync().Wait();
                if (Client == null || !Client.IsConnected)
                {
                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {GetComponentSetting("Uri")!.Body!.Value} 连接失败");
                    Stop();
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
        }

        /// <summary>
        /// 停止
        /// </summary>
        public override void Stop()
        {
            if (IsActived)
            {
                if (Type == 1)
                {
                    // 停止服务端
                    _ = StopServerAsync();
                }
                else
                {
                    // 停止客户端连接
                    _ = StopClientAsync();
                }
            }

            base.Stop();
        }

        /// <summary>
        /// 启动服务端
        /// </summary>
        /// <returns></returns>
        public virtual async Task StartServerAsync()
        {
            if (Server != null)
            {
                if (!Server.IsStarted)
                {
                    try
                    {
                        await Server.StartAsync();
                        MqttServerTcpEndpointBaseOptions endpoint = ServerOptions!.DefaultEndpointOptions;
                        Log?.Debug($"启动服务 [{endpoint.BoundInterNetworkAddress}:{endpoint.Port}] {ServerOptions} {Server.IsStarted}");
                    }
                    catch (Exception ex)
                    {
                        Log?.Debug(ex.ToString());
                    }
                }
            }
            else
            {
                Log?.Warn($"服务未被实例化");
            }
        }

        /// <summary>
        /// 停止服务端
        /// </summary>
        /// <returns></returns>
        public virtual async Task StopServerAsync()
        {
            if (Server != null)
            {
                await Server.StopAsync();
                Log?.Debug($"停止服务 {Server.IsStarted}");
                Server.Dispose();
                Server = null;
            }
            else
            {
                Log?.Warn($"服务端未被实例化");
            }
        }

        /// <summary>
        /// 启动客户端连接
        /// </summary>
        /// <returns></returns>
        public virtual async Task StartClientAsync()
        {
            if (Client != null)
            {
                if (!Client.IsConnected)
                {
                    try
                    {
                        // 连接服务
                        _ = await Client.ConnectAsync(ClientOptions);
                        // 订阅主题
                        await SubscribeAsync();
                        Log?.Debug($"连接服务 {Client.Options.ClientId} {Client.IsConnected}");
                    }
                    catch (Exception ex)
                    {
                        Log?.Debug(ex.ToString());
                    }
                }
            }
            else
            {
                Log?.Warn($"客户端未被实例化");
            }
        }

        /// <summary>
        /// 停止客户端连接
        /// </summary>
        /// <returns></returns>
        public virtual async Task StopClientAsync()
        {
            if (Client != null)
            {
                await Client.DisconnectAsync();
                Log?.Debug($"停止客户端连接 {Client.IsConnected}");
                Client.Dispose();
                Client = null;
            }
            else
            {
                Log?.Warn($"服务端未被实例化");
            }
        }

        /// <summary>
        /// 订阅主题
        /// </summary>
        /// <returns></returns>
        public virtual async Task SubscribeAsync()
        {
            MqttTopicFilterBuilder topicFilter = new MqttTopicFilterBuilder();
            if (WorkUnits.Any())
            {
                foreach (WorkUnit item in WorkUnits.Values)
                {
                    // {line id}/{workunit name}/{topic}
                    topicFilter = topicFilter.WithTopic($"$SYS/{item.Line!.Body!.Id}/{item.Body!.WorkUnit}/#");
                    _ = await Client!.SubscribeAsync(topicFilter.Build());
                }
            }
            else if (WorkUnit != null)
            {
                // {line id}/{workunit name}/{topic}
                topicFilter = topicFilter.WithTopic($"$SYS/{Line!.Body!.Id}/{WorkUnit.Body!.WorkUnit}/#");
                _ = await Client!.SubscribeAsync(topicFilter.Build());
            }

            ComponentSetting? setting = GetComponentSetting("Topic");
            if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
            {
                string[] topics = setting.Body!.Value.Split(';');

                if (topics.Any())
                {
                    foreach (string topic in topics)
                    {
                        topicFilter = topicFilter.WithTopic(topic);
                        _ = await Client!.SubscribeAsync(topicFilter.Build());
                    }
                }
            }
        }

        /// <summary>
        /// 持久化凭证信息
        /// </summary>
        /// <returns>是否成功</returns>
        public virtual bool PersistCredentials()
        {
            bool result = false;

            if (Validating != null && Validating.Any())
            {
                ComponentSetting? setting = GetComponentSetting("Credentials");
                if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                {
                    // 点位信息路径是否为绝对路径
                    bool isAbsolutePath = Path.IsPathRooted(setting.Body!.Value);

                    result = Validating.WriteJson(isAbsolutePath ? setting.Body!.Value : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"{Line?.Body?.Directory}", $"{setting.Body!.Value}"));
                }
            }

            return result;
        }

        /// <summary>
        /// 校验配置
        /// </summary>
        public class ValidatingSetting
        {
            /// <summary>
            /// 用户
            /// </summary>
            [Required(ErrorMessage = "必须项")]
            public string? User { get; set; }

            /// <summary>
            /// 密码
            /// </summary>
            public string? Password { get; set; }

            /// <summary>
            /// 更新密码
            /// </summary>
            public string? NewPassword { get; set; }

            /// <summary>
            /// 是否可用
            /// </summary>
            public bool IsEnabled { get; set; }
        }
    }
}
