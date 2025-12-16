using ConsoleCenter.Models;
using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace ConsoleCenter.Controllers
{
    /// <summary>
    /// 作业单元
    /// </summary>
    [ApiController]
    [Route("[controller]")]
    public class WorkUnitController : ControllerBase
    {
        /// <summary>
        /// 日志
        /// </summary>
        private ILog? log => Unities.Log;

        /// <summary>
        /// 构造方法
        /// </summary>
        /// <param name="logger">Logger</param>
        public WorkUnitController(ILogger<WorkUnitController> logger) { }

        /// <summary>
        /// 创建作业单元
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPost("Create")]
        public IActionResult Create(int line, [FromBody] WorkUnitBody body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            DateTime now = DateTime.Now;

            try
            {
                // 创建时间
                body.AttachTime(now, false);

                // 获取产线
                ProductLine productLine = Unities.ProductLines.Find(line);

                if (productLine.Assemblies != null && productLine.Assemblies.Any() && productLine.Body != null && body.Reference != null)
                {
                    // 查找组件类型
                    Type? type = productLine.Assemblies.GetExportedType(body.Reference);

                    if (type != null)
                    {
                        // 实例化作业单元
                        WorkUnit? workUnit = Activator.CreateInstance(type, body, productLine, log, Unities.MessageDelegate) as WorkUnit;

                        if (workUnit != null)
                        {
                            // 加载结构体
                            ((ProductLineBody)productLine.Body).DictWorkUnit.TryAdd(body.WorkUnit!, body);
                        }
                        else
                        {
                            throw new Exception($"实例化 产线 {line}/作业单元 {body.WorkUnit} 失败");
                        }
                    }
                    else
                    {
                        throw new Exception($"未找到该作业单元: {body.Reference}");
                    }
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
                // 登录件数
                Count = 1
            });
        }

        /// <summary>
        /// 追加作业单元
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPost("Append")]
        public IActionResult Append(int line, [FromBody] List<WorkUnitBody> body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            DateTime now = DateTime.Now;

            try
            {
                // 获取产线
                ProductLine productLine = Unities.Find<ProductLine>(line);

                if (productLine.Assemblies != null && productLine.Assemblies.Any() && productLine.Body != null)
                {
                    foreach (WorkUnitBody item in body)
                    {
                        // 查找组件类型
                        Type? type = productLine.Assemblies.GetExportedType(item.Reference!);

                        if (type != null)
                        {
                            // 实例化作业单元
                            WorkUnit? workUnit = Activator.CreateInstance(type, item, productLine, log) as WorkUnit;

                            if (workUnit != null)
                            {
                                // 加载结构体
                                ((ProductLineBody)productLine.Body).DictWorkUnit.TryAdd(item.WorkUnit!, item);
                            }
                            else
                            {
                                throw new Exception($"实例化 产线 {line}/作业单元 {item.WorkUnit} 失败");
                            }
                        }
                    }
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
                // 追加件数
                Count = error.Length > 0 ? 0 : body.Count
            });
        }

        /// <summary>
        /// 更新作业单元
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPatch("Update")]
        public IActionResult Update(int line, [FromBody] WorkUnitBody body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            DateTime now = DateTime.Now;

            try
            {
                // 获取作业单元
                WorkUnit source = Unities.Find<WorkUnit>(line, body.WorkUnit!);

                // 活动中的作业单元不能更新
                if (source.IsActived)
                {
                    throw new Exception($"产线 {line}/作业单元 {body.Component} 正在运行中");
                }
                else if (source.Body != null)
                {
                    // 被删除
                    if (body.IsRemoved)
                    {
                        // 清除组件
                        source.Dispose();
                    }
                    // 被禁用
                    else if (!body.IsEnabled)
                    {
                        // 停止
                        source.Stop();
                        // 更新作业单元
                        ((WorkUnitBody)source.Body).Update(body, line, now, false);
                    }
                    else
                    {
                        // 更新作业单元
                        ((WorkUnitBody)source.Body).Update(body, line, now, false);
                    }
                }
                else
                {
                    throw new Exception($"产线 {line}/作业单元 {body.Component} 不存在");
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
        /// 删除作业单元
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <returns>结果</returns>
        [HttpDelete("Remove")]
        public IActionResult Remove(int line, string workunit)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}&workunit={workunit}");

            StringBuilder error = new StringBuilder();

            try
            {
                // 获取作业单元
                WorkUnit workUnit = Unities.Find<WorkUnit>(line, workunit);

                // 删除作业单元
                if (!(workUnit.Line != null && workUnit.Line.Remove(workUnit)))
                {
                    throw new Exception($"产线 {line}/作业单元 {workunit} 删除失败");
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
        /// 重置作业单元配置
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <returns>结果</returns>
        [HttpPatch("Reset")]
        public IActionResult Reset(int line, string workunit)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}&workunit={workunit}");

            StringBuilder error = new StringBuilder();

            try
            {
                // 获取作业单元
                WorkUnit workUnit = Unities.Find<WorkUnit>(line, workunit);

                // 重置作业单元
                workUnit.Reset();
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
        /// 查询作业单元信息
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="name">名称</param>
        /// <param name="reference">引用</param>
        /// <param name="isEnabled">是否可用</param>
        /// <param name="isActive">是否活动</param>
        /// <param name="suspending">挂起状态</param>
        /// <param name="count">节拍件数</param>
        /// <returns>作业单元信息</returns>
        [HttpGet]
        public IActionResult Get(int line, string? workunit, string? name, string? reference, bool? isEnabled, bool? isActive, int? suspending, int? count)
        {
            // 开始
            log?.BeginTrace();

            StringBuilder error = new StringBuilder();
            IEnumerable<dynamic>? result = null;

            try
            {
                result = get(line, workunit?.Trim(), name?.Trim(), reference?.Trim(), isEnabled, isActive, suspending, count);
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
                // 查询作业单元数
                Count = result is null ? 0 : result.Count(),
                // 作业单元
                WorkUnits = result is null ? new object() : result
            });
        }

        [HttpPost]
        public IActionResult Get([FromBody] WorkUnitRequest body)
        {
            // 开始
            log?.BeginTrace();

            StringBuilder error = new StringBuilder();
            IEnumerable<dynamic>? result = null;

            try
            {
                result = get(body.Line, body.WorkUnit?.Trim(), body.Name?.Trim(), body.Reference?.Trim(), body.IsEnabled, body.IsActived, body.Suspending, body.Count);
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
                // 查询作业单元数
                Count = result is null ? 0 : result.Count(),
                // 作业单元
                WorkUnits = result is null ? new object() : result
            });
        }

        /// <summary>
        /// 查询作业单元信息
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="name">名称</param>
        /// <param name="reference">引用</param>
        /// <param name="isEnabled">是否可用</param>
        /// <param name="isActive">是否活动</param>
        /// <param name="suspending">挂起状态</param>
        /// <param name="count">节拍件数</param>
        /// <returns>作业单元信息</returns>
        private IEnumerable<dynamic> get(int line, string? workunit, string? name, string? reference, bool? isEnabled, bool? isActive, int? suspending, int? count)
        {
            log?.Debug($"Param: ?line={line}&workunit={workunit}&name={name}&reference={reference}&isenabled={isEnabled}&isactive={isActive}&suspending={suspending}&count={count}");

            // 获取产线
            ProductLine productLine = Unities.Find<ProductLine>(line)!;

            IEnumerable<dynamic> result =
                from l in productLine.WorkUnit.Values
                where l.Body != null &&
                      // 作业单元
                      (string.IsNullOrEmpty(workunit) || (l.Body.WorkUnit?.Contains(workunit) ?? false)) &&
                      // 名称
                      (string.IsNullOrEmpty(name) || (l.Body.Name?.Contains(name) ?? false)) &&
                      // 引用
                      (string.IsNullOrEmpty(reference) || (l.Body.Reference?.Contains(reference) ?? false)) &&
                      // 是否可用
                      (isEnabled != null ? (l.Body.IsEnabled == isEnabled) : true) &&
                      // 是否活动
                      (isActive != null ? (l.IsActived == isActive) : true) &&
                      // 挂起状态
                      (suspending != null ? l.Suspending == suspending : true)
                select new
                {
                    // 作业单元
                    l.Body?.WorkUnit,
                    // 名称
                    l.Body?.Name,
                    // 描述
                    l.Body?.Description,
                    // 引用
                    l.Body?.Reference,
                    // 是否可用
                    l.Body?.IsEnabled,
                    // 创建时间
                    (l.Body as WorkUnitBody)?.CreateTime,
                    // 变更时间
                    (l.Body as WorkUnitBody)?.ModifyTime,
                    // 是否活动
                    l.IsActived,
                    // 挂起状态(0: 无 1: 挂起中 2: 挂起)
                    l.Suspending,
                    // 状态
                    l.State,
                    // 是否健康
                    IsHealth = !$"{l.State}".Contains("异常"),
                    // 节拍
                    TaktTime = l.GetTaktTime(count ?? 1)
                };

            return result;
        }

        /// <summary>
        /// 消息通信
        /// </summary>
        /// <param name="body">请求内容</param>
        /// <returns>状态</returns>
        [HttpPost("Message")]
        public IActionResult Message([FromBody] MessageBody body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();

            try
            {
                if (body.Sender != null)
                {
                    // 创建外来产线
                    ProductLine productLine = new ProductLine()
                    {
                        Body = body.Sender,
                        WorkUnit = new System.Collections.Concurrent.ConcurrentDictionary<string, WorkUnit>()
                    };
                    // 创建外来作业单元
                    WorkUnit sender = new WorkUnit()
                    {
                        Body = body.Sender.WorkUnit.FirstOrDefault(),
                        Line = productLine
                    };
                    // 产线关联作业单元
                    productLine.WorkUnit.TryAdd(sender.Body!.WorkUnit!, sender);
                    // 给目标作业单元发送消息
                    Unities.SendMessage(sender, body.Line, body.Workunit!, $"{body.Message}");
                }
                else
                {
                    // 给目标作业单元发送消息
                    Unities.SendMessage(null, body.Line, body.Workunit!, $"{body.Message}");
                }
            }
            catch (Exception ex)
            {
                string errorMessage = ex.ToMessage();
                error.Append(errorMessage);
                log?.LogError(errorMessage);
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
        /// 获取作业单元当前处理状况
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <returns>结果</returns>
        [HttpGet("Processing")]
        public IActionResult Processing(int line, string? workunit)
        {
            // 开始
            log?.BeginTrace();

            StringBuilder error = new StringBuilder();
            IEnumerable<dynamic>? result = null;

            try
            {
                // 获取产线
                ProductLine productLine = Unities.Find<ProductLine>(line)!;

                result = from w in productLine.WorkUnit.Values
                         where (w is IProcessing) &&
                               // 作业单元
                               (string.IsNullOrEmpty(workunit) || (w.Body?.WorkUnit?.Contains(workunit) ?? false))
                         select new
                         {
                             w.Body?.WorkUnit,
                             // 阶段状态
                             Processing = ((IProcessing)w).Get()
                         };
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
                // 当前阶段状态
                Processing = result is null ? new List<string>() : result
            });
        }

        /// <summary>
        /// 查询信息
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="args">参数</param>
        /// <returns>信息</returns>
        [HttpPost("Retrieve")]
        public IActionResult Retrieve(int line, string workunit, string[] args)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}&workunit={workunit} Body: {args.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            object? result = null;

            try
            {
                // 获取作业单元
                WorkUnit workUnit = Unities.Find<WorkUnit>(line, workunit);
                // 查询信息
                result = workUnit.Retrieve(args);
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
                // 查询信息
                Result = result
            });
        }

        /// <summary>
        /// 服务器响应
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <returns>响应</returns>
        [HttpPost]
        [Route("/Server/{workunit}")]
        public IActionResult Server(int line, string workunit, object args)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Body: {args.ToString()}");

            StringBuilder error = new StringBuilder();
            object? result = null;

            try
            {
                // 获取作业单元
                WorkUnit? workUnit = line > 0 ?
                    Unities.Find<WorkUnit>(line, workunit) :
                    Unities.ProductLines.Values.FirstOrDefault(x => x.GetWorkUnit(workunit) != null)?.GetWorkUnit(workunit);

                if (workUnit != null && workUnit is IPOST)
                {
                    // 请求信息
                    result = ((IPOST)workUnit).OnPost(args);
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

            return result is (byte[] bytes, string contentType, string fileDownloadName) ?
                File(bytes, contentType, string.IsNullOrEmpty(fileDownloadName) ? DateTime.Now.ToString("yyyyMMdd_HHmmss.dat") : fileDownloadName) :
                new ObjectResult(result);
        }
    }
}
