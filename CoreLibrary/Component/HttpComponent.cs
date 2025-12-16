using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using Newtonsoft.Json.Linq;

namespace CoreLibrary.Component
{
    /// <summary>
    /// HTTP通信组件
    /// </summary>
    public class HttpComponent : Class.Component
    {
        /// <summary>
        /// HttpClientHandler
        /// </summary>
        private readonly HttpClientHandler httpClientHandler = new HttpClientHandler()
        {
            // 最大并发连接数
            MaxConnectionsPerServer = 512
        };

        /// <summary>
        /// HttpClient
        /// </summary>
        private HttpClient? client { get; set; }

        /// <summary>
        /// Request URL
        /// </summary>
        public string? Url { get; set; }

        /// <summary>
        /// 重试次数
        /// </summary>
        public int Retry { get; set; } = 3;

        /// <summary>
        /// 超时时间
        /// </summary>
        public double Timeout { get; set; } = 60 * 60;

        /// <summary>
        /// 构造函数
        /// </summary>
        public HttpComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public HttpComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

        /// <summary>
        /// 初始化
        /// </summary>
        public override void Initial()
        {
            try
            {
                base.Initial();

                if (client == null)
                {
                    client = new HttpClient(httpClientHandler)
                    {
                        // 超时设置
                        Timeout = TimeSpan.FromSeconds(Timeout)
                    };
                }

                // 组件配置
                if (Body is not null && Body.ComponentSetting is not null)
                {
                    // Url
                    ComponentSetting? setting = GetComponentSetting("Url");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Url = setting.Body!.Value;
                    }

                    // 最大并发连接数
                    setting = GetComponentSetting("MaxConnectionsPerServer");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        httpClientHandler.MaxConnectionsPerServer = int.Parse(setting.Body!.Value);
                    }

                    // 超时设置(秒)
                    setting = GetComponentSetting("Timeout");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        client.Timeout = TimeSpan.FromSeconds(int.Parse(setting.Body!.Value) * 60);
                    }

                    // 重试次数
                    setting = GetComponentSetting("Retry");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Retry = int.Parse(setting.Body!.Value);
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

            if (!string.IsNullOrEmpty(Url))
            {
                base.Start();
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
        /// 重置
        /// </summary>
        public override void Reset()
        {
            base.Reset();
            Initial();
        }

        /// <summary>
        /// 请求
        /// </summary>
        /// <param name="method">请求方法</param>
        /// <param name="url">请求地址</param>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        public virtual JObject? Request(HttpMethod method, string url, object? body = null)
        {
            if (client == null)
            {
                client = new HttpClient(httpClientHandler)
                {
                    // 超时设置
                    Timeout = TimeSpan.FromSeconds(Timeout)
                };
            }

            return client.Request(method, url, body ?? new object(), Retry, Log);
        }

        /// <summary>
        /// 请求
        /// </summary>
        /// <param name="url">请求地址</param>
        /// <returns>结果</returns>
        public JObject? Request(string url)
        {
            if (client == null)
            {
                client = new HttpClient(httpClientHandler)
                {
                    // 超时设置
                    Timeout = TimeSpan.FromSeconds(Timeout)
                };
            }

            return client.Request(url, Retry, Log);
        }

        /// <summary>
        /// 判断结果是否正常
        /// </summary>
        /// <param name="obj">JObject</param>
        /// <returns>是否正常</returns>
        public virtual bool IsOK(JObject? obj)
        {
            return $"{obj?.GetValue("StatusCode", StringComparison.OrdinalIgnoreCase)}" == "200";
        }
    }
}
