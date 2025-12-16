
using MQTTnet.Server;

namespace MQTTHelper
{
    /// <summary>
    /// 服务端类
    /// </summary>
    public class Servers
    {
        /// <summary>
        /// 服务端
        /// </summary>
        public MqttServer? Server { get; set; }

        /// <summary>
        /// 通信息超时
        /// </summary>
        public int TimeOut { get; set; } = 100;

        /// <summary>
        /// 构造函数
        /// </summary>
        public Servers() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="ip">地址</param>
        /// <param name="port">端口</param>
        public Servers(string ip, int port)
        {
            MqttServerOptions options = new MqttServerOptionsBuilder()
                .WithDefaultEndpointBoundIPAddress(System.Net.IPAddress.Parse(ip))
                .WithDefaultEndpointPort(port)
                .WithDefaultCommunicationTimeout(TimeSpan.FromMilliseconds(TimeOut))
                .Build();
            // 创建服务器实例
            Server = new MqttServerFactory().CreateMqttServer(options);
            // 应用消息加入或丢弃事件
            Server.ApplicationMessageEnqueuedOrDroppedAsync += ApplicationMessageEnqueuedOrDroppedAsync;
            // 应用消息未被消费事件
            Server.ApplicationMessageNotConsumedAsync += ApplicationMessageNotConsumedAsync;
            // 客户端确认发布数据包事件
            Server.ClientAcknowledgedPublishPacketAsync += ClientAcknowledgedPublishPacketAsync;
            // 客户端连接事件
            Server.ClientConnectedAsync += ClientConnectedAsync;
            // 客户端断开事件
            Server.ClientDisconnectedAsync += ClientDisconnectedAsync;
            // 客户端订阅主题事件
            Server.ClientSubscribedTopicAsync += ClientSubscribedTopicAsync;
            // 加入消息队列事件
            Server.InterceptingClientEnqueueAsync += InterceptingClientEnqueueAsync;
            // 入站数据包事件
            Server.InterceptingInboundPacketAsync += InterceptingInboundPacketAsync;
            // 出站数据包事件
            Server.InterceptingOutboundPacketAsync += InterceptingOutboundPacketAsync;
            // 发布消息事件
            Server.InterceptingPublishAsync += InterceptingPublishAsync;
            // 订阅主题事件
            Server.InterceptingSubscriptionAsync += InterceptingSubscriptionAsync;
            // 退订主题事件
            Server.ClientUnsubscribedTopicAsync += ClientUnsubscribedTopicAsync;
            // 加载保留消息事件
            Server.LoadingRetainedMessageAsync += LoadingRetainedMessageAsync;
            // 准备会话事件
            Server.PreparingSessionAsync += PreparingSessionAsync;
            // 覆盖队列消息事件
            Server.QueuedApplicationMessageOverwrittenAsync += QueuedApplicationMessageOverwrittenAsync;
            // 保留消息变更事件
            Server.RetainedMessageChangedAsync += RetainedMessageChangedAsync;
            // 保留消息清除事件
            Server.RetainedMessagesClearedAsync += RetainedMessagesClearedAsync;
            // 删除会话事件
            Server.SessionDeletedAsync += SessionDeletedAsync;
            // 服务启动事件
            Server.StartedAsync += StartedAsync;
            // 服务停止事件
            Server.StoppedAsync += StoppedAsync;
            // 校验客户端事件
            Server.ValidatingConnectionAsync += ValidatingConnectionAsync;
        }

        /// <summary>
        /// 启动服务端
        /// </summary>
        /// <returns></returns>
        public virtual Task StartAsync()
        {
            Server?.StartAsync();
            return Task.CompletedTask;
        }

        /// <summary>
        /// 停止服务端
        /// </summary>
        /// <returns></returns>
        public virtual Task StopAsync()
        {
            Server?.StopAsync();
            return Task.CompletedTask;
        }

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
        public virtual Task ValidatingConnectionAsync(ValidatingConnectionEventArgs e)
        {
            e.ReasonCode = MQTTnet.Protocol.MqttConnectReasonCode.Success;
            return Task.CompletedTask;
        }
    }
}
