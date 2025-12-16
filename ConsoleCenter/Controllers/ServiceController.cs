using log4net;
using Microsoft.AspNetCore.Mvc;

namespace ConsoleCenter.Controllers
{
    [ApiController]
    //[Route("[controller]")]
    public class ServiceController : ControllerBase
    {
        /// <summary>
        /// 日志
        /// </summary>
        private ILog? log => Unities.Log;

        /// <summary>
        /// 构造方法
        /// </summary>
        /// <param name="logger">Logger</param>
        public ServiceController(ILogger<ServiceController> logger) { }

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
        /// 当前ServiceAPI Url
        /// </summary>
        /// <returns>ServiceAPI Url</returns>
        [HttpGet("ServiceUrl")]
        public IActionResult GetServiceUrl(string? db = null)
        {
            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = 200,
                Message = "正常",
                Url = Unities.GetServiceUrl(db)
            });
        }

        /// <summary>
        /// 设置ServiceAPI Url
        /// </summary>
        /// <param name="url">地址</param>
        /// <returns>状态</returns>
        [HttpPut("ServiceUrl")]
        public IActionResult SetServiceUrl(string url, string? db = null)
        {
            log?.LogDebug($"ServiceUrl: {url}");
            Unities.SetServiceUrl(db ?? "Default", url);

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = 200,
                Message = "正常"
            });
        }

        /// <summary>
        /// 当前PlcAPI Url
        /// </summary>
        /// <returns>PlcAPI Url</returns>
        [HttpGet("PlcUrl")]
        public IActionResult GetPlcUrl()
        {
            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = 200,
                Message = "正常",
                Url = Unities.PlcUrl
            });
        }

        /// <summary>
        /// 设置PlcAPI Url
        /// </summary>
        /// <param name="url">地址</param>
        /// <returns>状态</returns>
        [HttpPut("PlcUrl")]
        public IActionResult SetPlcUrl(string url)
        {
            log?.LogDebug($"PlcUrl: {url}");
            Unities.PlcUrl = url;

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = 200,
                Message = "正常"
            });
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
                // 最小空闲辅助线程数
                MinWorkerThreads,
                // 最小空闲异步I/O线程数
                MinCompletionPortThreads,
                // 最大空闲辅助线程数
                MaxWorkerThreads,
                // 最大空闲异步 I/O 线程数
                MaxCompletionPortThreads,
                // 可启动的工作线程数
                WorkThreadCount,
                // 可启动的I/O线程数
                CompletionThreadCount,
                // 线程池内线程数
                ThreadPool.ThreadCount,
                // 排队线程数
                ThreadPool.PendingWorkItemCount,
                // 已处理程数
                ThreadPool.CompletedWorkItemCount
            });
        }

        /// <summary>
        /// 设定最小线程数
        /// </summary>
        /// <param name="MinWorkerThreads">最小空闲辅助线程数</param>
        /// <param name="MinCompletionPortThreads">最小空闲异步I/O线程数</param>
        /// <returns></returns>
        [HttpPut]
        [Route("/MinThreads")]
        public IActionResult SetMinThreads(int MinWorkerThreads, int MinCompletionPortThreads)
        {
            bool result = ThreadPool.SetMinThreads(MinWorkerThreads, MinCompletionPortThreads);

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = result ? 200 : 500,
                Message = result ? "成功" : "失败"
            });
        }

        /// <summary>
        /// 设定最小线程数
        /// </summary>
        /// <param name="MaxWorkerThreads">最大空闲辅助线程数</param>
        /// <param name="MaxCompletionPortThreads">最大空闲异步I/O线程数</param>
        /// <returns></returns>
        [HttpPut]
        [Route("/MaxThreads")]
        public IActionResult SetMaxThreads(int MaxWorkerThreads, int MaxCompletionPortThreads)
        {
            bool result = ThreadPool.SetMaxThreads(MaxWorkerThreads, MaxCompletionPortThreads);

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = result ? 200 : 500,
                Message = result ? "成功" : "失败"
            });
        }
    }
}
