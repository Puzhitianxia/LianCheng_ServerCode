using ConsoleCenter.Models;
using CoreLibrary.Class;
using log4net;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Concurrent;
using System.Text;
using System.Xml.Linq;

namespace ConsoleCenter.Controllers
{
    /// <summary>
    /// 产线
    /// </summary>
    [ApiController]
    [Route("[controller]")]
    public class ProductLineController : ControllerBase
    {
        /// <summary>
        /// 日志
        /// </summary>
        private ILog? log => Unities.Log;

        /// <summary>
        /// 构造方法
        /// </summary>
        /// <param name="logger">Logger</param>
        public ProductLineController(ILogger<ProductLineController> logger) { }

        /// <summary>
        /// 创建产线
        /// </summary>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPost("Create")]
        public IActionResult Create([FromBody] ProductLineBody body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            DateTime now = DateTime.Now;

            try
            {
                // 追加产线
                Unities.Append(new List<ProductLineBody>() { body }, now, isAppendLog: true);
                // 持久化产线
                Unities.SaveProductLine();
            }
            catch (Exception ex)
            {
                string message = ex.ToMessage();
                error.Append(message);
                log?.LogError(message);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                // 登录件数
                Count = 1
            });
        }

        /// <summary>
        /// 追加产线
        /// </summary>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPost("Append")]
        public IActionResult Append([FromBody] List<ProductLineBody> body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();

            try
            {
                // 追加产线
                Unities.Append(body, isAppendLog: true);
                // 持久化产线
                Unities.SaveProductLine();
            }
            catch (Exception ex)
            {
                string message = ex.ToMessage();
                error.Append(message);
                log?.LogError(message);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                // 追加件数
                Count = error.Length > 0 ? 0 : body.Count
            });
        }

        /// <summary>
        /// 更新产线
        /// </summary>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPatch("Update")]
        public IActionResult Update([FromBody] ProductLineBody body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            DateTime now = DateTime.Now;

            try
            {
                // 获取产线
                ProductLine source = Unities.Find<ProductLine>(body.Id);

                // 活动中的产线不能更新
                if (source.IsActived)
                {
                    throw new Exception($"产线 {body.Id} 正在运行中");
                }
                else if (source.Body != null)
                {
                    // 更新产线
                    ((ProductLineBody)source.Body).Update(body, now, true);
                }
                else
                {
                    throw new Exception($"产线 {body.Id} 不存在");
                }

                // 持久化产线
                Unities.SaveProductLine();
            }
            catch (Exception ex)
            {
                string message = ex.ToMessage();
                error.Append(message);
                log?.LogError(message);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                // 更新件数
                Count = error.Length > 0 ? 0 : 1
            });
        }

        /// <summary>
        /// 删除产线
        /// </summary>
        /// <param name="line">产线</param>
        /// <returns>结果</returns>
        [HttpDelete("Remove")]
        public IActionResult Remove(int line)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}");

            StringBuilder error = new StringBuilder();
            string path = $"产线 {line}";

            try
            {
                // 检查产线是否存在
                if (line > 0 && Unities.ProductLines.ContainsKey(line))
                {
                    // 删除产线
                    if (!Unities.ProductLines.TryRemove(line, value: out ProductLine? removeLine))
                    {
                        throw new Exception($"{path} 删除失败");
                    }
                    removeLine.Dispose();

                    // 删除程序集
                    removeLine.Assemblies = null;
                    Unities.AssemblyLoadContexts[line].Unload();
                    Unities.AssemblyLoadContexts.Remove(line, out _);

                    // 删除log4net配置
                    Unities.LogConfig.Update($"Line{line}");
                }
                else
                {
                    throw new Exception($"{path} 不存在");
                }

                // 持久化产线
                Unities.SaveProductLine();
            }
            catch (Exception ex)
            {
                string message = ex.ToMessage();
                error.Append(message);
                log?.LogError(message);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                // 删除件数
                Count = error.Length > 0 ? 0 : 1
            });
        }

        /// <summary>
        /// 查询产线信息
        /// </summary>
        /// <param name="id">ID</param>
        /// <param name="name">名称</param>
        /// <param name="area">区域</param>
        /// <param name="category">类别</param>
        /// <param name="dir">目录</param>
        /// <param name="reference">引用</param>
        /// <param name="ip">IP地址</param>
        /// <param name="isHealth">是否健康</param>
        /// <param name="isActived">是否活动</param>
        /// <param name="suspending">挂起状态</param>
        /// <returns>产线信息</returns>
        [HttpGet]
        public IActionResult Get(int id, string? name, string? area, string? category, string? dir, string? reference, string? ip, bool? isHealth, bool? isActived, int? suspending)
        {
            // 开始
            log?.BeginTrace();
            StringBuilder error = new StringBuilder();
            IEnumerable<dynamic>? result = null;

            try
            {
                result = get(id, name?.Trim(), area?.Trim(), category?.Trim(), dir?.Trim(), reference?.Trim(), ip?.Trim(), isHealth, isActived, suspending);
            }
            catch (Exception ex)
            {
                string message = ex.ToMessage();
                error.Append(message);
                log?.LogError(message);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                // 查询产线数
                Count = result is null ? 0 : result.Count(),
                // 产线
                ProductLines = result
            });
        }

        [HttpPost]
        public IActionResult Get([FromBody] ProductLineRequest body)
        {
            // 开始
            log?.BeginTrace();
            StringBuilder error = new StringBuilder();
            IEnumerable<dynamic>? result = null;

            try
            {
                result = get(body.Id, body.Name?.Trim(), body.Area?.Trim(), body.Category?.Trim(), body.Directory?.Trim(), body.Reference?.Trim(), body.IP?.Trim(), body.IsHealth, body.IsActived, body.Suspending);
            }
            catch (Exception ex)
            {
                string message = ex.ToMessage();
                error.Append(message);
                log?.LogError(message);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                // 查询产线数
                Count = result is null ? 0 : result.Count(),
                // 产线
                ProductLines = result
            });
        }

        /// <summary>
        /// 导出产线
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="filename">文件名</param>
        /// <returns></returns>
        [HttpGet("Download")]
        public IActionResult Download(int line, string? filename)
        {
            if (line > 0)
            {
                // 获取产线内容
                object? file = Unities.DownloadProductLine(line).FirstOrDefault();

                // 保持文件
                byte[] byteArray = Encoding.UTF8.GetBytes(file == null ? $"未找到产线 {line}" : file.ConvertJosn());
                MemoryStream stream = new MemoryStream(byteArray);
                FileStreamResult fileContent = new FileStreamResult(stream, "application/octet-stream");
                fileContent.FileDownloadName = filename ?? $"{line}.json";
                return fileContent;
            }
            else
            {
                return BadRequest();
            }
        }

        /// <summary>
        /// 启动产线
        /// </summary>
        /// <param name="line">产线</param>
        /// <returns>结果</returns>
        [HttpPost("Start/{line}")]
        public IActionResult Start(int line)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Start/{line}");

            StringBuilder error = new StringBuilder();
            string? startTime = null;

            try
            {
                // 启动产线
                ProductLine? productLine = Unities.Find<ProductLine>(line);
                if (productLine != null)
                {
                    productLine.Start();
                    startTime = productLine.StartTime;

                    //if ($"{productLine?.State}".Contains("异常"))
                    //{
                    //    error.Append(productLine?.State);
                    //}
                }
            }
            catch (Exception ex)
            {
                string message = ex.ToMessage();
                error.Append(message);
                log?.LogError(message);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                // 启动时间
                StartTime = startTime,
            });
        }

        /// <summary>
        /// 启动产线
        /// </summary>
        /// <param name="lines">产线(分号分隔产线ID、或All为全部产线)</param>
        /// <returns>结果</returns>
        [HttpPost("Run/{lines}")]
        public IActionResult Start(string lines)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Run/{lines}");

            //(StringBuilder error, int count) = lines.Equals("All", StringComparison.OrdinalIgnoreCase)
            //    ? start(Unities.ProductLines.Keys.ToArray())
            //    : start(lines.Split(',').Select(int.Parse).ToArray());

            // 包含"-"时为范围，例: 1-5 -> 1,2,3,4,5
            (StringBuilder error, int count) = lines.Equals("All", StringComparison.OrdinalIgnoreCase)
                ? start(Unities.ProductLines.Keys.ToArray())
                : start(lines.Split(',').SelectMany(s => s.Contains('-') ? Enumerable.Range(int.Parse(s.Split('-')[0]), int.Parse(s.Split('-')[1]) - int.Parse(s.Split('-')[0]) + 1) : [int.Parse(s)]).ToArray());

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                // 启动件数
                Count = count
            });
        }

        /// <summary>
        /// 启动产线
        /// </summary>
        /// <param name="lines">产线</param>
        /// <returns>结果</returns>
        [HttpPost("Start")]
        public IActionResult Start(int[] lines)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Body: {string.Join(", ", lines)}");

            (StringBuilder error, int count) = start(lines);

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                // 启动件数
                Count = count
            });
        }

        private (StringBuilder, int) start(int[] lines)
        {
            StringBuilder error = new StringBuilder();
            int count = 0;

            // 是否并发启动
            if (Unities.IsParallelStart)
            {
                _ = Parallel.ForEach(lines, line =>
                {
                    try
                    {
                        // 启动产线
                        ProductLine? productLine = Unities.Find<ProductLine>(line);
                        if (productLine != null)
                        {
                            productLine.Start();
                            count++;
                        }
                    }
                    catch (Exception ex)
                    {
                        string message = ex.ToMessage();
                        error.AppendLine(message);
                        log?.LogError(message);
                    }
                });
            }
            else
            {
                foreach (int line in lines)
                {
                    try
                    {
                        // 启动产线
                        ProductLine? productLine = Unities.Find<ProductLine>(line);
                        if (productLine != null)
                        {
                            productLine.Start();
                            count++;
                        }
                    }
                    catch (Exception ex)
                    {
                        string message = ex.ToMessage();
                        error.AppendLine(message);
                        log?.LogError(message);
                    }
                }
            }

            return (error, count);
        }

        /// <summary>
        /// 停止产线
        /// </summary>
        /// <param name="line">产线</param>
        /// <returns>结果</returns>
        [HttpPost("Stop/{line}")]
        public IActionResult Stop(int line)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Stop/{line}");

            StringBuilder error = new StringBuilder();
            string? stopTime = null;

            try
            {
                // 停止产线
                ProductLine? productLine = Unities.Find<ProductLine>(line);
                if (productLine != null)
                {
                    productLine.Stop();
                    stopTime = productLine.StopTime;
                }
            }
            catch (Exception ex)
            {
                string message = ex.ToMessage();
                error.Append(message);
                log?.LogError(message);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                // 停止时间
                StopTime = stopTime,
            });
        }

        /// <summary>
        /// 停止产线
        /// </summary>
        /// <param name="lines">产线</param>
        /// <returns>结果</returns>
        [HttpPost("Stop")]
        public IActionResult Stop(int[] lines)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Body: {string.Join(", ", lines)}");

            StringBuilder error = new StringBuilder();
            int count = 0;

            _ = Parallel.ForEach(lines, line =>
            {
                try
                {
                    // 停止产线
                    ProductLine? productLine = Unities.Find<ProductLine>(line);
                    if (productLine != null)
                    {
                        productLine.Stop();
                        count++;
                    }
                }
                catch (Exception ex)
                {
                    string message = ex.ToMessage();
                    error.AppendLine(message);
                    log?.LogError(message);
                }
            });

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                // 停止件数
                Count = count
            });
        }

        /// <summary>
        /// 挂起产线
        /// </summary>
        /// <param name="line">产线</param>
        /// <returns>结果</returns>
        [HttpPost("Suspend/{line}")]
        public IActionResult Suspend(int line)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Suspend/{line}");

            StringBuilder error = new StringBuilder();

            try
            {
                // 挂起产线
                ProductLine? productLine = Unities.Find<ProductLine>(line);
                if (productLine != null)
                {
                    productLine.Suspend();
                }
            }
            catch (Exception ex)
            {
                string message = ex.ToMessage();
                error.Append(message);
                log?.LogError(message);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常"
            });
        }

        /// <summary>
        /// 获取最新节拍信息
        /// </summary>
        /// <param name="body">请求内容<产线, 作业单元></param>
        /// <returns>节拍信息</returns>
        [HttpPost("TaktTime")]
        public IActionResult GetTaktTime(Dictionary<int, string> body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            ConcurrentDictionary<int, object> result = new ConcurrentDictionary<int, object>();

            try
            {
                _ = Parallel.ForEach(body, line =>
                {
                    // 获取产线
                    ProductLine? productLine = Unities.Find<ProductLine>(line.Key);
                    // 产线存在，或活动中
                    if (productLine != null && productLine.IsActived && productLine.WorkUnit.Any())
                    {
                        Dictionary<string, object?> takt = new Dictionary<string, object?>();

                        foreach (KeyValuePair<string, WorkUnit> workunit in productLine.WorkUnit.Where(x => $";{line.Value};".Contains($";{x.Key};") || string.IsNullOrEmpty(line.Value)))
                        {
                            // 获取最新节拍
                            _ = takt.TryAdd(workunit.Key, workunit.Value.GetTaktTime(1));
                        }

                        result.TryAdd(line.Key, takt);
                    }
                });
            }
            catch (Exception ex)
            {
                string message = ex.ToMessage();
                error.Append(message);
                log?.LogError(message);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                // 作业单元
                WorkUnits = result is null ? new object() : result
            });
        }

        /// <summary>
        /// 获取日志节点
        /// </summary>
        /// <param name="line">产线</param>
        /// <returns>节点内容</returns>
        [HttpGet]
        [Route("/LogConfig")]
        public IActionResult GetLog4NetConfig(int? line)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}");

            Log4Net? log4net = null;
            LoggerHelper helper = Unities.LogConfig;
            StringBuilder error = new StringBuilder();

            try
            {
                if (line == null || line == 0)
                {
                    // 获取节点
                    log4net = helper.GetNode();
                }
                else
                {
                    // 获取产线
                    ProductLine productLine = Unities.Find<ProductLine>(line ?? 0);
                    // 获取节点
                    log4net = helper.GetNode($"Line{line}");
                }
            }
            catch (Exception ex)
            {
                string message = ex.ToMessage();
                error.Append(message);
                log?.LogError(message);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                Log4Net = log4net
            });
        }

        /// <summary>
        /// 更新日志节点
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="body">Appender</param>
        /// <returns>结果</returns>
        [HttpPost]
        [Route("/LogConfig")]
        public IActionResult UpdateLog4NetConfig(int line, [FromBody] Appender body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line} Body: {body}");

            StringBuilder error = new StringBuilder();

            try
            {
                if (line < 1 && !Unities.LogConfig.Update($"Line{line}", body))
                {
                    error.Append($"更新失败");
                }
            }
            catch (Exception ex)
            {
                string message = ex.ToMessage();
                error.Append(message);
                log?.LogError(message);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常"
            });
        }

        /// <summary>
        /// 重置日志配置
        /// </summary>
        /// <returns>结果</returns>
        [HttpPut]
        [Route("/ResetLogConfig")]
        public IActionResult ResetLog4NetConfig()
        {
            // 开始
            log?.BeginTrace();

            StringBuilder error = new StringBuilder();

            try
            {
                // 实例化
                LoggerHelper helper = new LoggerHelper()
                {
                    Configuration = new Log4NetConfiguration()
                };
                // 初始化
                helper.Initial();

                // 根据产线创建节点
                foreach (ProductLine item in Unities.ProductLines.Values.OrderBy(x => x.Body?.Id))
                {
                    helper.Append(helper.Create($"Line{item.Body!.Id}", item.Body!.Directory ?? string.Empty));
                }

                // 更新配置
                Unities.LogConfig = helper;

                // 保存
                helper.Save();
            }
            catch (Exception ex)
            {
                string message = ex.ToMessage();
                error.Append(message);
                log?.LogError(message);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常"
            });
        }

        /// <summary>
        /// 上传文件
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="file">文件</param>
        /// <param name="filename">变更文件名</param>
        /// <returns>结果</returns>
        [HttpPost]
        [Route("/UploadFile/{line}")]
        public async Task<IActionResult> UploadFileAsync(int line, IFormFile file, string? filename)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"UploadFile/{line}");

            StringBuilder error = new StringBuilder();

            try
            {
                // 查找产线
                ProductLine? productLine = Unities.Find<ProductLine>(line);

                if (productLine != null)
                {
                    using (FileStream stream = new FileStream(Path.Combine(Unities.Cwd, productLine.Body!.Directory!, filename ?? file.FileName), FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }
                }
            }
            catch (Exception ex)
            {
                string message = ex.ToMessage();
                error.Append(message);
                log?.LogError(message);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
            });
        }

        /// <summary>
        /// 查询产线信息
        /// </summary>
        /// <param name="id">ID</param>
        /// <param name="name">名称</param>
        /// <param name="area">区域</param>
        /// <param name="category">类别</param>
        /// <param name="dir">目录</param>
        /// <param name="reference">引用</param>
        /// <param name="ip">IP地址</param>
        /// <param name="isHealth">是否健康</param>
        /// <param name="isActived">是否活动</param>
        /// <param name="suspending">挂起状态</param>
        /// <returns>产线信息</returns>
        private IEnumerable<dynamic> get(int id, string? name, string? area, string? category, string? dir, string? reference, string? ip, bool? isHealth, bool? isActived, int? suspending)
        {
            log?.Debug($"Param: ?id={id}&name={name}&area={area}&category={category}&dir={dir}&reference={reference}&&ip={ip}&ishealth={isHealth}&isactived={isActived}&suspending={suspending}");

            IEnumerable <dynamic> result =
                from l in Unities.ProductLines
                where (id > 0 ? l.Key == id : true) &&
                      l.Value.Body != null &&
                      // 名称
                      (string.IsNullOrEmpty(name) || (l.Value.Body.Name?.Contains(name) ?? false)) &&
                      // 区域
                      (string.IsNullOrEmpty(area) || (l.Value.Body.Area?.Contains(area) ?? false)) &&
                      // 类别
                      (string.IsNullOrEmpty(category) || (l.Value.Body.Category?.Contains(category) ?? false)) &&
                      // 目录
                      (string.IsNullOrEmpty(dir) || (l.Value.Body.Directory?.Contains(dir) ?? false)) &&
                      // 引用
                      (string.IsNullOrEmpty(reference) ||
                        (reference.ToLower() == "null" ||
                         reference == "ProductLine" ? l.Value.Body.Reference is null : false) ||
                        (l.Value.Body.Reference?.Contains(reference) ?? false)
                      ) &&
                      // IP地址
                      (!string.IsNullOrEmpty(ip) ? l.Value.Body.IP == ip : true) &&
                      // 是否健康
                      (isHealth != null ? !$"{l.Value.State}".Contains("异常") : true) &&
                      // 是否活动
                      (isActived != null ? l.Value.IsActived == isActived : true) &&
                      // 是否挂起中
                      (suspending != null ? l.Value.Suspending == suspending : true)
                orderby l.Value.Body?.Id
                select new
                {
                    // ID
                    l.Value.Body!.Id,
                    // 名称
                    l.Value.Body.Name,
                    // 描述
                    l.Value.Body.Description,
                    // 区域
                    l.Value.Body.Area,
                    // 类别
                    l.Value.Body.Category,
                    // IP地址
                    l.Value.Body.IP,
                    // 端口
                    l.Value.Body.Port,
                    // 目录
                    l.Value.Body.Directory,
                    // 引用
                    l.Value.Body.Reference,
                    // 依赖
                    ((ProductLineBody)l.Value.Body).Assembly,
                    // 作业单元
                    //((ProductLineBody)l.Value.Body).WorkUnits,
                    // 公共组件
                    //((ProductLineBody)l.Value.Body).Components,
                    // 创建时间
                    ((ProductLineBody)l.Value.Body).CreateTime,
                    // 变更时间
                    ((ProductLineBody)l.Value.Body).ModifyTime,
                    // 是否活动
                    l.Value.IsActived,
                    // 挂起状态(0: 无 1: 挂起中 2: 挂起)
                    l.Value.Suspending,
                    // 开始时间
                    l.Value.StartTime,
                    // 停止时间
                    l.Value.StopTime,
                    // 运行时间
                    l.Value.ActiveTime,
                    // 状态
                    l.Value.State,
                    // 是否健康
                    IsHealth = !$"{l.Value.State}".Contains("异常")
                };

            return result;
        }
    }
}
