using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using MQHelper;
using Newtonsoft.Json;

namespace CoreLibrary.Component
{
    public class HikAGVMQComponent : HttpComponent
    {
        public Action<HikCallBackEntity>? callback;

        string? MQParam;
        /// <summary>
        /// HttpClientHandler
        /// </summary>
        private static readonly HttpClientHandler httpClientHandler = new()
        {
            // 最大并发连接数
            MaxConnectionsPerServer = 512
        };

        /// <summary>
        /// HttpClient
        /// </summary>
        public static readonly HttpClient Client = new(httpClientHandler)
        {
            // 超时设置
            Timeout = TimeSpan.FromSeconds(60 * 60)
        };

        public HikAGVMQComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }


        /// <summary>
        /// 初始化
        /// </summary>
        public override void Initial()
        {
            // 重试次数
            ComponentSetting? setting = GetComponentSetting("MQParam");
            if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
            {
                MQParam = setting.Body!.Value;
            }
        }

        /// <summary>
        /// 启动
        /// </summary>
        public override void Start()
        {
            base.Start();

            Action<string> action = CallBack;
            // 启动SignalR     
            Rabbit.ConsumeQueue($"{MQParam}", Line?.Body?.Id, WorkUnit?.Body?.WorkUnit, action);
        }

        public override void Stop()
        {
            base.Stop();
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
        /// 创建AGV任务
        /// </summary>
        /// <param name="body"></param>
        /// <returns></returns>
        public bool CreateTask(CreateTaskEntity body)
        {
            body.JobId = $"J{DateTime.Now.ToString("yyyyMMddHHmmssfff")}";
            body.Line = Line?.Body?.Id;
            body.WorkUnit = WorkUnit?.Body?.WorkUnit;

            return IsOK(Request(HttpMethod.Post, $"{Url}/AGV/CreateTask", body));
        }

        /// <summary>
        /// 继续AGV任务
        /// </summary>
        /// <param name="body"></param>
        /// <returns></returns>
        public bool ContinueTask(ContinueTaskEntity body)
        {
            return IsOK(Request(HttpMethod.Post, $"{Url}/AGV/ContinueTask", body));
        }

        /// <summary>
        /// 更新服务端Job
        /// </summary>
        /// <param name="body"></param>
        /// <returns></returns>
        public bool Save(CreateTaskEntity body)
        {
            return IsOK(Request(HttpMethod.Post, $"{Url}/AGV/UpdateTask", body));
        }

        /// <summary>
        /// 取消AGV任务
        /// </summary>
        /// <param name="body"></param>
        /// <returns></returns>
        public bool CancelTask(CancelTaskEntity body)
        {
            return IsOK(Request(HttpMethod.Post, $"{Url}/AGV/CancelTask", body));
        }

        /// <summary>
        /// 回调方法
        /// </summary>
        public virtual void CallBack(string msg)
        {
            Log?.Info(msg);
            HikCallBackEntity? commonCallBackEntity = JsonConvert.DeserializeObject<HikCallBackEntity>(msg);
            if (callback != null)
                callback(commonCallBackEntity!);
        }
    }
}
