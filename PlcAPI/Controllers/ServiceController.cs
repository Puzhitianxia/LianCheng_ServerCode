using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace PlcAPI.Controllers
{
    [ApiController]
    public class ServiceController : ControllerBase
    {
        /// <summary>
        /// 日志
        /// </summary>
        private ILogger? log => Unities.Logger;

        /// <summary>
        /// 构造方法
        /// </summary>
        /// <param name="logger">日志</param>
        public ServiceController(ILogger<PlcController> logger, IConfiguration configuration)
        {
            Unities.Logger = Unities.Logger ?? logger;
            Unities.Configuration = Unities.Configuration ?? configuration;
        }

        /// <summary>
        /// 取得当前服务时间
        /// </summary>
        /// <returns>Json</returns>
        [HttpGet]
        [Route("Now")]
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
        /// 加载程序集
        /// </summary>
        /// <param name="body">引用</param>
        /// <returns>结果</returns>
        [HttpPatch("Load")]
        public IActionResult Load(List<string> body)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();

            try
            {
                // 加载程序集
                Unities.LoadAssembly(body);
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.ToString());
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                // 登录件数
                body.Count
            });
        }

        /// <summary>
        /// 卸载程序集
        /// </summary>
        /// <param name="body">引用</param>
        /// <returns>结果</returns>
        [HttpDelete("Unload")]
        public IActionResult Unload(List<string> body)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();

            try
            {
                // 卸载程序集
                Unities.UnloadAssembly(body);
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.ToString());
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                // 登录件数
                body.Count
            });
        }

        /// <summary>
        /// 获取被引用的程序集
        /// </summary>
        /// <param name="reference">引用</param>
        /// <returns>程序集</returns>
        [HttpGet("Reference")]
        public IActionResult Reference(string? reference)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: {reference}");
            StringBuilder error = new StringBuilder();

            List<string> result = new List<string>();

            if (string.IsNullOrEmpty(reference))
            {
                result.AddRange(Unities.Assemblies.Keys);
            }
            else
            {
                IEnumerable<string> list = Unities.Assemblies.Keys.Where(x => x.Contains(reference, StringComparison.OrdinalIgnoreCase));
                if (list.Any())
                {
                    result.AddRange(list);
                }
                else
                {
                    error.Append($"{reference} 未加载");
                }
            }
            //Unities.Assemblies[reference]

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                Reference = result
            });
        }

        /// <summary>
        /// 设置模拟器状态
        /// </summary>
        /// <param name="simulator">是否使用模拟器</param>
        /// <returns>True: 采用模拟器</returns>
        [HttpPut("Simulator/{simulator}")]
        public IActionResult SetSimulator(bool simulator)
        {
            Unities.IsSimulator = simulator;
            return new JsonResult(Unities.IsSimulator);
        }

        /// <summary>
        /// 获取模拟器状态
        /// </summary>
        /// <returns>True: 采用模拟器</returns>
        [HttpGet("Simulator")]
        public IActionResult IsSimulator()
        {
            return new JsonResult(Unities.IsSimulator);
        }

        /// <summary>
        /// 取得当前线程
        /// </summary>
        /// <returns>线程数</returns>
        [HttpGet]
        [Route("/Threads")]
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
        /// 健康
        /// </summary>
        /// <returns></returns>
        [HttpGet("Health")]
        public bool Health() => true;
    }
}