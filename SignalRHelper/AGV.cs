using Microsoft.AspNetCore.SignalR.Client;

namespace SignalRHelper
{
    public class AGV
    {
        /// <summary>
        /// SignalR连接
        /// </summary>
        HubConnection? _hubConnection;

        /// <summary>
        /// 停止连接
        /// </summary>
        public async void Stop()
        {
            if (_hubConnection is not null) 
            {
                await _hubConnection.StopAsync();
            }          
        }

        /// <summary>
        /// 启动连接
        /// </summary>
        /// <param name="url">服务端Url</param>
        /// <param name="line">产线编号</param>
        /// <param name="workunit">作业单元编号</param>
        /// <param name="callback">回调方法</param>
        public async void Start(string url,int? line,string? workunit,Action<string> callback)
        {
            TimeSpan[] timeSpans = { TimeSpan.FromSeconds(0), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(300) };
            // 构建连接
            _hubConnection = new HubConnectionBuilder()
                .WithUrl(url,
                options =>
                {
                    options.Headers.Add("bus", $"{workunit}_{line}");
                })
                .WithAutomaticReconnect(timeSpans)
                .Build();
            // 结束服务端消息
            _hubConnection.On<string>("AGVMessage", callback);
            // 关闭重连
            _hubConnection.Closed += async (error) =>
            {
                //等待10s后重新创建连接
                await Task.Delay(10 * 1000);
                await _hubConnection.StartAsync();
            };
            // 开启服务
            await _hubConnection.StartAsync();
        }
    }
}
