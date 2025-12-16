using CoreLibrary.Component;
using Microsoft.AspNetCore.Mvc;
using MirrorHA.Common;
using MirrorHA.Module;
using System.Net;

namespace MirrorHA.Controllers
{
    [ApiController]
    //[Route("[controller]")]
    public class ServiceController : ControllerBase
    {
        /// <summary>
        /// 日志
        /// </summary>
        private static ILogger? log { get; set; }

        /// <summary>
        /// 构造方法
        /// </summary>
        /// <param name="logger">Logger</param>
        public ServiceController(ILogger<ServiceController> logger)
        {
            // 日志
            log = logger;
        }

        /// <summary>
        /// 健康
        /// </summary>
        /// <returns></returns>
        [HttpGet("Health")]
        public bool Health()
        {
            return true;
        }

        /// <summary>
        /// 取得当前服务时间
        /// </summary>
        /// <returns>Json</returns>
        [HttpGet("Now")]
        public IActionResult GetNow()
        {
            DateTime time = DateTime.Now;

            return new JsonResult(new
            {
                Now = time,
                UtcNow = time.ToUniversalTime(),
                time.Year,
                time.Month,
                time.Day,
                time.Hour,
                time.Minute,
                time.Second,
                time.Millisecond
            });
        }

        /// <summary>
        /// 是否处于活动状态
        /// </summary>
        /// <returns>是否处于活动状态</returns>
        [HttpGet("Actived")]
        public bool GetActived() => Unities.IsActived ?? false;

        /// <summary>
        /// 是否启动完成
        /// </summary>
        /// <returns>是否启动完成</returns>
        [HttpGet("Started")]
        public bool GetStarted() => (Unities.FileWatcher.RunningState < 2) && Unities.Monitor.IsStarted;

        /// <summary>
        /// 设置活动状态
        /// </summary>
        [HttpPatch("Actived")]
        public bool ChangeActived()
        {
            // 开始
            log?.BeginTrace();

            bool result = Unities.Heartbeat!.ChangeActived();

            // 结束
            log?.EndTrace();

            return result;
        }

        private bool changeActived()
        {
            if (Unities.Heartbeat != null)
            {
                if (!Unities.Heartbeat.IsActived)
                {
                    throw new Exception("当前心跳为停止状态");
                }
            }
            else
            {
                throw new Exception("未配置心跳");
            }

            return Unities.Heartbeat!.ChangeActived();
        }

        /// <summary>
        /// 设置活动状态
        /// </summary>
        /// <param name="check">检查是否允许设置</param>
        /// <returns>状态</returns>
        [HttpPatch("Actived/{check}")]
        public IActionResult ChangeActived(bool check)
        {
            // 开始
            log?.BeginTrace();

            // 主机是否启动完成
            bool started = CheckStarted();
            // 活动状态
            bool acitved = Unities.IsActived ?? false;

            if (started)
            {
                // 开始
                Unities.Monitor.IsStarted = false;

                // 本机
                IPEndPoint local = Unities.Heartbeat!.Connector.Binding!;

                System.Net.Sockets.Socket? socket = (from c in Unities.Heartbeat!.Connector.Sockets
                                                     where c.Key != "Server"
                                                     select c.Value).FirstOrDefault();

                if (socket != null)
                {
                    // 远程
                    IPEndPoint? remote = socket.RemoteEndPoint as IPEndPoint;
                    if (remote != null)
                    {
                        // 远程主机是否启动完成
                        started = string.IsNullOrEmpty(Unities.Config?.Heartbeat?.RemoteStarted) ? true :
                            CheckStarted(Unities.Config?.Heartbeat?.RemoteStarted);
                    }
                }

                // 检查主机是否启动完成
                if (!check || started)
                {
                    // 设置活动状态
                    acitved = changeActived();
                }

                // 完成
                Unities.Monitor.IsStarted = true;
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 主机是否启动完成
                Started = started,
                // 活动状态
                Actived = acitved
            });
        }

        /// <summary>
        /// 取得当前线程
        /// </summary>
        /// <returns>线程数</returns>
        [HttpGet("/Threads")]
        public IActionResult CountThreads()
        {
            ThreadPool.GetMinThreads(out int MinWorkerThreads, out int MinCompletionPortThreads);
            ThreadPool.GetMaxThreads(out int MaxWorkerThreads, out int MaxCompletionPortThreads);
            ThreadPool.GetAvailableThreads(out int WorkThreadCount, out int CompletionThreadCount);

            return new JsonResult(new
            {
                MinWorkerThreads,
                MinCompletionPortThreads,
                MaxWorkerThreads,
                MaxCompletionPortThreads,
                WorkThreadCount,
                CompletionThreadCount,
                ThreadPool.ThreadCount,
                ThreadPool.PendingWorkItemCount,
                ThreadPool.CompletedWorkItemCount
            });
        }

        /// <summary>
        /// 获取配置信息
        /// </summary>
        /// <returns>配置信息</returns>
        [HttpGet("Heartbeat/Config")]
        public IActionResult GetHeartbeatConfig()
        {
            return new JsonResult(Unities.Config?.Heartbeat);
        }

        /// <summary>
        /// 设置心跳配置
        /// </summary>
        /// <param name="config">心跳配置</param>
        [HttpPut("Heartbeat/Config")]
        public IActionResult SetHeartbeatConfig([FromBody] HeartbeatConfig config)
        {
            if (Unities.Config != null)
            {
                if (Unities.Config.Heartbeat == null && string.IsNullOrEmpty(config.Binding))
                {
                    ;
                }
                // 设置心跳配置
                else if (Unities.Config.Heartbeat == null)
                {
                    Unities.Heartbeat = new Heartbeat();

                    // 检查配置是否有效
                    List<string> error = Unities.Heartbeat.CheckConfig(config);

                    if (error.Any())
                    {
                        Unities.Monitor.Log?.Error(error.ConvertJosn());
                        return BadRequest(error);
                    }

                    // 更新配置
                    Unities.Config.Heartbeat = config;

                    // 持久化配置
                    Unities.Config.WriteJson(Unities.ConfigPath);

                    // 实例化心跳
                    Unities.Heartbeat.Instance();

                    if (Unities.Config.Automation)
                    {
                        // 启动心跳
                        Unities.Heartbeat.Start();
                    }
                }
                // 删除配置
                else if (string.IsNullOrEmpty(config.Binding))
                {
                    // 心跳停止
                    Unities.Heartbeat!.Stop();
                    // 删除心跳配置
                    Unities.Config.Heartbeat = null;
                    // 持久化配置
                    Unities.Config.WriteJson(Unities.ConfigPath);
                }
                // 更新配置
                else
                {
                    // 检查配置是否有效
                    List<string> error = Unities.Heartbeat!.CheckConfig(config);

                    if (error.Any())
                    {
                        Unities.Monitor.Log?.Error(error.ConvertJosn());
                        return BadRequest(error);
                    }

                    bool isChanged = false;
                    bool isActived = Unities.Heartbeat!.IsActived;

                    for (int i = 0; i < 2; i++)
                    {
                        if (isChanged)
                        {
                            // 心跳停止
                            Unities.Heartbeat!.Stop();
                        }

                        // 绑定地址
                        if (Unities.Config.Heartbeat.Binding != config.Binding)
                        {
                            if (!isChanged)
                            {
                                isChanged = true;
                                continue;
                            }
                            else
                            {
                                Unities.Config.Heartbeat.Binding = config.Binding;
                            }
                        }

                        // 连接地址
                        if (Unities.Config.Heartbeat.Connection != config.Connection)
                        {
                            if (!isChanged)
                            {
                                isChanged = true;
                                continue;
                            }
                            else
                            {
                                Unities.Config.Heartbeat.Connection = config.Connection;
                            }
                        }

                        // 验证接口
                        if (!Unities.ListCompare(Unities.Config.Heartbeat.Verify, config.Verify, true))
                        {
                            Unities.Config.Heartbeat.Verify = config.Verify;
                        }

                        // 远程活动状态接口
                        if (!Unities.StringCompare(Unities.Config.Heartbeat.RemoteActived, config.RemoteActived))
                        {
                            Unities.Config.Heartbeat.RemoteActived = config.RemoteActived;
                        }

                        // 心跳频率
                        if ((Unities.Config.Heartbeat.Interval ?? Unities.Heartbeat?.Interval) != (config.Interval ?? Unities.Heartbeat?.Interval))
                        {
                            Unities.Config.Heartbeat.Interval = config.Interval;
                        }

                        if (!isChanged)
                        {
                            break;
                        }
                    }

                    // 持久化配置
                    Unities.Config.WriteJson(Unities.ConfigPath);

                    if (isChanged)
                    {
                        if (isActived)
                        {
                            // 还原心跳
                            Unities.Heartbeat!.Start();
                        }
                    }
                }
            }

            return new JsonResult(Unities.Config?.Heartbeat);
        }

        /// <summary>
        /// 心跳启动
        /// </summary>
        /// <returns>状态</returns>
        [HttpPost("Heartbeat/Start")]
        public bool Start()
        {
            bool result = false;

            if (Unities.Heartbeat != null && !Unities.Heartbeat.IsActived)
            {
                if (!Unities.Heartbeat.IsInstanced())
                {
                    // 心跳
                    Unities.Heartbeat.Instance();
                }

                if (!Unities.Database.IsInstanced())
                {
                    // 数据库监控
                    Unities.Database.Instance();
                }

                if (!Unities.FileWatcher.IsInstanced())
                {
                    // 文件监视
                    Unities.FileWatcher.Instance();
                }

                if (!Unities.Monitor.IsInstanced())
                {
                    // 进程监控
                    Unities.Monitor.Instance();
                }

                // 心跳启动
                Unities.Heartbeat.Start();

                // 数据库监控启动
                Unities.Database.Start();

                Thread.Sleep(1000);
                result = Unities.Heartbeat.IsActived;
            }

            return result;
        }

        /// <summary>
        /// 心跳停止
        /// </summary>
        /// <returns>状态</returns>
        [HttpPost("Heartbeat/Stop")]
        public bool Stop()
        {
            bool result = false;

            if (Unities.Heartbeat != null && Unities.Heartbeat.IsActived)
            {
                // 心跳停止
                Unities.Heartbeat.Stop();
                Unities.Heartbeat.IsActived = false;
                result = Unities.Heartbeat.IsActived;

                // 停止文件监视
                Unities.FileWatcher.Stop();

                // 停止进程监控
                Unities.Monitor.Stop();

                // 停止数据库监控
                Unities.Database.Stop();
            }

            return result;
        }

        /// <summary>
        /// 获取网络接口
        /// </summary>
        /// <param name="name">网络接口名称</param>
        /// <returns>网络接口信息</returns>
        [HttpGet("NetworkInterfaces")]
        public IActionResult GetNetworkInterfaces(string? name = null)
        {
            return new JsonResult(new NetworkComponent().GetNetworkInterfaces(string.IsNullOrEmpty(name) ? null : new string[] { name }));
        }

        /// <summary>
        /// 判断主机是否在线
        /// </summary>
        /// <param name="host">主机</param>
        /// <returns>是否在线</returns>
        [HttpGet("IsOnline")]
        public bool IsOnline(string host)
        {
            return new NetworkComponent().IsOnlineHost(host, 0);
        }

        /// <summary>
        /// 是否有连接
        /// </summary>
        /// <returns>状态</returns>
        [HttpGet("HasConnected")]
        public bool HasConnected() => Unities.Heartbeat!.HasConnected;

        /// <summary>
        /// 获取连接信息
        /// </summary>
        /// <returns>结果</returns>
        [HttpGet("Connected")]
        public IActionResult GetConnected()
        {
            var query = from c in Unities.Heartbeat!.Connector.Sockets
                        where c.Key != "Server"
                        select new
                        {
                            Name = c.Key,
                            c.Value.Connected
                        };

            return new JsonResult(query);
        }

        /// <summary>
        /// 获取信息
        /// </summary>
        /// <returns>信息</returns>

        [HttpGet("Infomation")]
        public IActionResult GetInformation()
        {
            object result;

            // 本机
            IPEndPoint local = Unities.Heartbeat!.Connector.Binding!;

            System.Net.Sockets.Socket? socket = (from c in Unities.Heartbeat!.Connector.Sockets
                                                 where c.Key != "Server"
                                                 select c.Value).FirstOrDefault();

            if (socket != null)
            {
                // 远程
                IPEndPoint? remote = socket.RemoteEndPoint as IPEndPoint;
                if (remote != null)
                {
                    result = new
                    {
                        Local = $"{local.Address}:{local.Port}",
                        Actived = Unities.IsActived ?? false,
                        Started = CheckStarted(),
                        Remote = $"{remote.Address}:{remote.Port}",
                        RemoteActived = CheckActived(Unities.Config?.Heartbeat?.RemoteActived),
                        RemoteStarted = string.IsNullOrEmpty(Unities.Config?.Heartbeat?.RemoteStarted) ? true : CheckStarted(Unities.Config?.Heartbeat?.RemoteStarted)
                    };
                }
                else
                {
                    result = new
                    {
                        Local = $"{local.Address}:{local.Port}",
                        Actived = Unities.IsActived ?? false,
                        Started = CheckStarted(),
                        Remote = "",
                        RemoteActived = false,
                        RemoteStarted = true
                    };
                }
            }
            else
            {
                result = new
                {
                    Local = $"{local.Address}:{local.Port}",
                    Actived = Unities.IsActived ?? false,
                    Started = CheckStarted(),
                    Remote = "",
                    RemoteActived = false,
                    RemoteStarted = true
                };
            }

            return new JsonResult(result);
        }

        /// <summary>
        /// 检查远程活动状态
        /// </summary>
        /// <param name="url">远程地址</param>
        /// <returns>活动状态</returns>
        private bool CheckActived(string? url)
        {
            bool result = false;

            if (!string.IsNullOrEmpty(url))
            {
                HttpComponent httpComponent = new HttpComponent()
                {
                    Timeout = 1
                };
                result = httpComponent.IsOK(httpComponent.Request(url));
            }

            return result;
        }

        /// <summary>
        /// 检查主机是否启动完成
        /// </summary>
        /// <param name="url">主机地址</param>
        /// <returns></returns>
        private bool CheckStarted(string? url = null)
        {
            bool result = false;

            // 本机
            if (string.IsNullOrEmpty(url))
            {
                result = GetStarted();
            }
            // 远程主机
            else
            {
                HttpComponent httpComponent = new HttpComponent()
                {
                    Timeout = 1
                };
                result = httpComponent.IsOK(httpComponent.Request(url));
            }

            return result;
        }
    }
}