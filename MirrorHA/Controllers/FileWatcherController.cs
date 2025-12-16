using Microsoft.AspNetCore.Mvc;
using MirrorHA.Common;
using MirrorHA.Module;

namespace MirrorHA.Controllers
{
    /// <summary>
    /// 文件监视
    /// </summary>
    [ApiController]
    [Route("[controller]")]
    public class FileWatcherController : ControllerBase
    {
        /// <summary>
        /// 日志
        /// </summary>
        private ILogger? log { get; set; }

        /// <summary>
        /// 构造方法
        /// </summary>
        /// <param name="logger">Logger</param>
        public FileWatcherController(ILogger<FileWatcherController> logger)
        {
            log = logger;
        }

        /// <summary>
        /// 获取任务队列内容
        /// </summary>
        /// <returns>任务</returns>
        [HttpGet()]
        public IActionResult Queue()
        {
            return new JsonResult(Unities.FileWatcher.GetQueue());
        }

        /// <summary>
        /// 获取时钟频率
        /// </summary>
        /// <returns>时钟频率</returns>
        [HttpGet("Interval")]
        public double GetInterval()
        {
            CoreLibrary.Component.FileWatcherComponent? watcher = Unities.FileWatcher.Watchers.FirstOrDefault();
            return watcher == null ? -1 : watcher.Interval;
        }

        /// <summary>
        /// 设置时钟频率
        /// </summary>
        /// <param name="interval">时钟频率</param>
        [HttpPut("Interval")]
        public double SetInterval(double interval)
        {
            foreach (CoreLibrary.Component.FileWatcherComponent watcher in Unities.FileWatcher.Watchers)
            {
                watcher.Interval = interval;
            }

            return GetInterval();
        }

        /// <summary>
        /// 获取时钟频率(全部扫描任务)
        /// </summary>
        /// <returns>时钟频率</returns>
        [HttpGet("ScanInterval")]
        public double GetScanInterval()
        {
            double interval = -1;

            CoreLibrary.Component.FileWatcherComponent? watcher = Unities.FileWatcher.Watchers.FirstOrDefault();
            if (watcher != null)
            {
                interval = watcher.ScanInterval;
            }

            return interval;
        }

        /// <summary>
        /// 设置时钟频率(全部扫描任务)
        /// </summary>
        /// <param name="interval">时钟频率</param>
        [HttpPut("ScanInterval")]
        public double SetScanInterval(double interval)
        {
            foreach (CoreLibrary.Component.FileWatcherComponent watcher in Unities.FileWatcher.Watchers)
            {
                watcher.ScanInterval = interval;
            }

            return GetScanInterval();
        }

        /// <summary>
        /// 获取缓存大小
        /// </summary>
        /// <returns>缓存大小</returns>
        [HttpGet("BufferSize")]
        public int GetBufferSize()
        {
            int size = -1;

            CoreLibrary.Component.FileWatcherComponent? watcher = Unities.FileWatcher.Watchers.FirstOrDefault();
            if (watcher != null)
            {
                size = watcher.BufferSize;
            }

            return size;
        }

        /// <summary>
        /// 设置缓存大小
        /// </summary>
        /// <param name="size">缓存大小</param>
        [HttpPut("BufferSize")]
        public void SetBufferSize(int size)
        {
            foreach (CoreLibrary.Component.FileWatcherComponent watcher in Unities.FileWatcher.Watchers)
            {
                watcher.BufferSize = size;
            }
        }

        /// <summary>
        /// 获取配置
        /// </summary>
        /// <returns>配置</returns>
        [HttpGet("Config")]
        public IActionResult GetConfig()
        {
            return new JsonResult(Unities.Config?.FileWatcher);
        }

        /// <summary>
        /// 设置配置
        /// </summary>
        /// <param name="config">配置</param>
        [HttpPut("Config")]
        public IActionResult SetConfig([FromBody] List<FileWatcherConfig> config)
        {
            // 检查配置是否有效
            List<string> error = Unities.FileWatcher.CheckConfig(config);

            if (error.Any())
            {
                Unities.FileWatcher.Log?.Error(error.ConvertJosn());
                return BadRequest(error);
            }

            if (Unities.FileWatcher.IsActived)
            {
                // 配置是否有更新
                if (Unities.Config != null)
                {
                    // 文件监视
                    Unities.FileWatcher.Stop();
                }
            }

            // 配置是否有更新
            if (Unities.Config != null)
            {
                //if (Unities.Heartbeat != null && Unities.Heartbeat.Connector.Sockets.Any(x => x.Key != "Server"))
                //{
                //    // 同步配置
                //    Unities.Database.Log?.Debug($"Send: {Heartbeat.Instruction.Synchronize}#Database#{config.ConvertJosn()}");
                //    Unities.Heartbeat.Connector.Send($"{Heartbeat.Instruction.Synchronize}#Database#{config.ConvertJosn()}");
                //}

                // 更新配置
                Unities.Config.FileWatcher = config;

                // 持久化配置
                Unities.Config.WriteJson(Unities.ConfigPath);

                // 重新实例化文件监视
                Unities.FileWatcher.Watchers.Clear();
                Unities.FileWatcher.Instance();
            }

            return new JsonResult(Unities.Config?.FileWatcher);
        }
    }
}
