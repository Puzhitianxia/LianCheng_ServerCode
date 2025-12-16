using CoreLibrary.Component;
using CoreLibrary.Interface;
using CoreLibrary.Models;
using log4net;
using MQTTnet;
using MQTTnet.Protocol;
using MQTTnet.Server;
using Newtonsoft.Json;
using System.Security.Cryptography;
using System.Text;

namespace CoreLibrary.Class
{
    /// <summary>
    /// MQTT 作业单元
    /// </summary>
    public class MqttWorkUnit : WorkUnit
    {
        /// <summary>
        /// PLC组件
        /// </summary>
        private MqttComponent? mqtt { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">作业单元</param>
        /// <param name="line">产线</param>
        /// <param name="log">日志</param>
        public MqttWorkUnit(IWorkUnit body, ProductLine line, ILog? log, MessageDelegate? sender = null) : base(body, line, log, sender) { }

        /// <summary>
        /// 初始化
        /// </summary>
        public override void Initial()
        {
            try
            {
                base.Initial();
                string componentName = "Mqtt";

                // 作业单元配置
                if (Body is not null && Body.WorkUnitSetting is not null)
                {
                    // 获取组件名
                    WorkUnitSetting? setting = GetWorkUnitSetting("Name");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        componentName = setting.Body!.Value;
                    }
                }

                if (Component.Any())
                {
                    if (Component.ContainsKey(componentName))
                    {
                        // MQTT 组件
                        mqtt = (MqttComponent)Component[componentName];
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

            if (IsActived)
            {
                if (mqtt != null && mqtt.IsActived)
                {
                    // 服务端
                    if (mqtt.Type == 1)
                    {
                        // 注册服务端事件
                        AddServerEvent(mqtt);
                    }
                    // 客户端
                    else
                    {
                        // 注册客户端事件
                        AddClientEvent(mqtt);
                    }
                }
                else
                {
                    // 状态
                    State = "启动异常";
                    IsActived = false;
                }
            }
        }

        /// <summary>
        /// 注册服务端事件
        /// </summary>
        /// <param name="component">组件</param>
        public virtual void AddServerEvent(MqttComponent component)
        {
            if (component.Server != null)
            {
                // 应用消息加入或丢弃事件
                component.Server.ApplicationMessageEnqueuedOrDroppedAsync += ApplicationMessageEnqueuedOrDroppedAsync;
                // 应用消息未被消费事件
                component.Server.ApplicationMessageNotConsumedAsync += ApplicationMessageNotConsumedAsync;
                // 客户端确认发布数据包事件
                component.Server.ClientAcknowledgedPublishPacketAsync += ClientAcknowledgedPublishPacketAsync;
                // 客户端连接事件
                component.Server.ClientConnectedAsync += ClientConnectedAsync;
                // 客户端断开事件
                component.Server.ClientDisconnectedAsync += ClientDisconnectedAsync;
                // 客户端订阅主题事件
                component.Server.ClientSubscribedTopicAsync += ClientSubscribedTopicAsync;
                // 加入消息队列事件
                component.Server.InterceptingClientEnqueueAsync += InterceptingClientEnqueueAsync;
                // 入站数据包事件
                component.Server.InterceptingInboundPacketAsync += InterceptingInboundPacketAsync;
                // 出站数据包事件
                component.Server.InterceptingOutboundPacketAsync += InterceptingOutboundPacketAsync;
                // 发布消息事件
                component.Server.InterceptingPublishAsync += interceptingPublishAsync;
                // 订阅主题事件
                component.Server.InterceptingSubscriptionAsync += InterceptingSubscriptionAsync;
                // 退订主题事件
                component.Server.ClientUnsubscribedTopicAsync += ClientUnsubscribedTopicAsync;
                // 加载保留消息事件
                component.Server.LoadingRetainedMessageAsync += LoadingRetainedMessageAsync;
                // 准备会话事件
                component.Server.PreparingSessionAsync += PreparingSessionAsync;
                // 覆盖队列消息事件
                component.Server.QueuedApplicationMessageOverwrittenAsync += QueuedApplicationMessageOverwrittenAsync;
                // 保留消息变更事件
                component.Server.RetainedMessageChangedAsync += RetainedMessageChangedAsync;
                // 保留消息清除事件
                component.Server.RetainedMessagesClearedAsync += RetainedMessagesClearedAsync;
                // 删除会话事件
                component.Server.SessionDeletedAsync += SessionDeletedAsync;
                // 服务启动事件
                component.Server.StartedAsync += StartedAsync;
                // 服务停止事件
                component.Server.StoppedAsync += StoppedAsync;
                // 校验客户端事件
                component.Server.ValidatingConnectionAsync += validatingConnectionAsync;
            }
        }

        /// <summary>
        /// 注册客户端事件
        /// </summary>
        /// <param name="component">组件</param>
        public virtual void AddClientEvent(MqttComponent component)
        {
            if (component.Client != null)
            {
                // 客户端连接事件
                component.Client.ConnectedAsync += ClientConnectedAsync;
                // 客户端断开连接事件
                component.Client.DisconnectedAsync += ClientDisconnectedAsync;
                // 客户端接收消息事件
                component.Client.ApplicationMessageReceivedAsync += ApplicationMessageReceivedAsync;
            }
        }

        #region Server Event
        /// <summary>
        /// 应用消息加入或丢弃事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task ApplicationMessageEnqueuedOrDroppedAsync(ApplicationMessageEnqueuedEventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 应用消息未被消费事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task ApplicationMessageNotConsumedAsync(ApplicationMessageNotConsumedEventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 客户端确认发布数据包事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task ClientAcknowledgedPublishPacketAsync(ClientAcknowledgedPublishPacketEventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 客户连接事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task ClientConnectedAsync(ClientConnectedEventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 客户断开事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task ClientDisconnectedAsync(ClientDisconnectedEventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 客户端订阅事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task ClientSubscribedTopicAsync(ClientSubscribedTopicEventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 加入消息队列事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task InterceptingClientEnqueueAsync(InterceptingClientApplicationMessageEnqueueEventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 入站数据包事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task InterceptingInboundPacketAsync(InterceptingPacketEventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 出站数据包事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task InterceptingOutboundPacketAsync(InterceptingPacketEventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 发布消息事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        private Task interceptingPublishAsync(InterceptingPublishEventArgs e)
        {
            Task result = Task.CompletedTask;

            // 更新密码
            if (e.ApplicationMessage.Topic == "$SYS/password")
            {
                string json = Encoding.UTF8.GetString(e.ApplicationMessage.Payload);
                List<MqttComponent.ValidatingSetting>? list = JsonConvert.DeserializeObject<List<MqttComponent.ValidatingSetting>>(json);

                if (list != null && list.Any())
                {
                    if (mqtt!.Validating == null)
                    {
                        mqtt.Validating = new List<MqttComponent.ValidatingSetting>();
                    }

                    using (SHA256 sha256 = SHA256.Create())
                    {
                        foreach (MqttComponent.ValidatingSetting setting in list)
                        {
                            string password = string.IsNullOrEmpty(setting.Password) ? string.Empty : Convert.ToBase64String(sha256.ComputeHash(Encoding.UTF8.GetBytes(setting.Password)));
                            MqttComponent.ValidatingSetting? user = mqtt?.Validating.FirstOrDefault(u => u.User == e.UserName);

                            if (user != null)
                            {
                                // 校验密码
                                if (user.Password == password)
                                {
                                    // 更新可用
                                    user.IsEnabled = setting.IsEnabled;
                                    // 更新密码
                                    string newPassword = string.IsNullOrEmpty(setting.NewPassword) ? string.Empty : Convert.ToBase64String(sha256.ComputeHash(Encoding.UTF8.GetBytes(setting.NewPassword)));
                                    user.Password = newPassword;

                                    // 持久化凭证
                                    _ = mqtt!.PersistCredentials();
                                }
                            }
                            else
                            {
                                // 追加用户
                                string newPassword = string.IsNullOrEmpty(setting.NewPassword) ? string.Empty : Convert.ToBase64String(sha256.ComputeHash(Encoding.UTF8.GetBytes(setting.NewPassword)));
                                mqtt!.Validating.Add(new MqttComponent.ValidatingSetting() { User = e.UserName, Password = newPassword });

                                // 持久化凭证
                                _ = mqtt!.PersistCredentials();
                            }
                        }
                    }
                }
            }
            else
            {
                result = InterceptingPublishAsync(e);
            }

            return result;
        }
        public virtual Task InterceptingPublishAsync(InterceptingPublishEventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 订阅主题事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task InterceptingSubscriptionAsync(InterceptingSubscriptionEventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 退订主题事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task ClientUnsubscribedTopicAsync(ClientUnsubscribedTopicEventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 加载保留消息事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task LoadingRetainedMessageAsync(LoadingRetainedMessagesEventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 准备会话事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task PreparingSessionAsync(EventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 覆盖队列消息事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task QueuedApplicationMessageOverwrittenAsync(QueueMessageOverwrittenEventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 保留消息变更事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task RetainedMessageChangedAsync(RetainedMessageChangedEventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 保留消息清除事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task RetainedMessagesClearedAsync(EventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 删除会话事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task SessionDeletedAsync(SessionDeletedEventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 启动服务事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task StartedAsync(EventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 停止服务事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task StoppedAsync(EventArgs e) => Task.CompletedTask;

        /// <summary>
        /// 校验客户端事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        private Task validatingConnectionAsync(ValidatingConnectionEventArgs e)
        {
            if (mqtt?.Validating != null && mqtt.Validating.Any())
            {
                using (SHA256 sha256 = SHA256.Create())
                {
                    string password = string.IsNullOrEmpty(e.Password) ? string.Empty : Convert.ToBase64String(sha256.ComputeHash(Encoding.UTF8.GetBytes(e.Password)));

                    if (!mqtt.Validating.Any(u => u.IsEnabled && u.User == e.UserName && password == u.Password))
                    {
                        e.ReasonCode = MqttConnectReasonCode.BadUserNameOrPassword;
                    }
                }
            }
            return ValidatingConnectionAsync(e);
        }
        public virtual Task ValidatingConnectionAsync(ValidatingConnectionEventArgs e) => Task.CompletedTask;
        #endregion Server Event

        #region Client Event
        /// <summary>
        /// 客户端连接事件(重连)
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual async Task ClientConnectedAsync(MqttClientConnectedEventArgs e)
        {
            // 订阅主题
            await mqtt!.SubscribeAsync();
        }

        /// <summary>
        /// 客户端断开连接事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task ClientDisconnectedAsync(MqttClientDisconnectedEventArgs e)
        {
            if (mqtt?.IsActived ?? false)
            {
                // 重连
                mqtt.Client.ReconnectAsync();
            }
            return Task.CompletedTask;
        }

        /// <summary>
        /// 客户端接收消息事件
        /// </summary>
        /// <param name="e">参数</param>
        /// <returns></returns>
        public virtual Task ApplicationMessageReceivedAsync(MqttApplicationMessageReceivedEventArgs e)
        {
            if (this is IMessage sender)
            {
                string topic = e.ApplicationMessage.Topic;
                string prefix = $"$SYS/{Line!.Body!.Id}/{Body!.WorkUnit}";

                // {line id}/{workunit name}/{topic}/#
                if (MqttTopicFilterComparer.Compare(e.ApplicationMessage.Topic, $"{prefix}/#") == MqttTopicFilterCompareResult.IsMatch)
                {
                    e.ApplicationMessage.Topic = topic[(prefix.Length + 1)..];
                    sender.Receive(null, e);
                }
            }
            return Task.CompletedTask;
        }

        #endregion Client Event
    }
}
