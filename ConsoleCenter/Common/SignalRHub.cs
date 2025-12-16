using ConsoleCenter.Models;
using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Specialized;

namespace ConsoleCenter
{
    /// <summary>
    /// 中心类
    /// </summary>
    public class SignalRHub : CoreLibrary.Class.SignalRHub
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        public SignalRHub()
        {
            if (Log == null)
            {
                Log = LogManager.GetLogger($"SignalRHub");
            }
        }

        /// <summary>
        /// GET 请求
        /// </summary>
        /// <param name="method">方法</param>
        /// <param name="to">目标</param>
        /// <param name="callback">回调函数</param>
        /// <param name="agrs">参数</param>
        /// <returns></returns>
        public override async Task Invoke(string method, string to, string callback, object? agrs)
        {
            try
            {
                // 取得当前服务时间
                if (method.StartsWith("Now", StringComparison.OrdinalIgnoreCase))
                {
                    Log?.Debug($"Method: Now [{GetUserName(Context.ConnectionId)}] -> {(string.IsNullOrEmpty(to) ? "" : $"[{to}] ")}{callback}");

                    DateTime time = DateTime.Now;
                    await base.Message(to, callback, new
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
                // 取得当前线程
                else if (method.StartsWith("Threads", StringComparison.OrdinalIgnoreCase))
                {
                    Log?.Debug($"Method: Threads [{GetUserName(Context.ConnectionId)}] -> {(string.IsNullOrEmpty(to) ? "" : $"[{to}] ")}{callback}");
                    ThreadPool.GetMinThreads(out int MinWorkerThreads, out int MinCompletionPortThreads);
                    ThreadPool.GetMaxThreads(out int MaxWorkerThreads, out int MaxCompletionPortThreads);
                    ThreadPool.GetAvailableThreads(out int WorkThreadCount, out int CompletionThreadCount);

                    await base.Message(to, callback, new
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
                // 查询产线信息
                else if (method.StartsWith("ProductLine", StringComparison.OrdinalIgnoreCase))
                {
                    Log?.Debug($"Method: ProductLine [{GetUserName(Context.ConnectionId)}] -> {(string.IsNullOrEmpty(to) ? "" : $"[{to}] ")}{callback}");
                    // 解析参数
                    NameValueCollection paras = System.Web.HttpUtility.ParseQueryString(!string.IsNullOrEmpty($"{agrs}") ? $"{agrs}" : "id=0");
                    // 是否分件返回
                    _ = bool.TryParse(paras["isSplit"], out bool isSplit);
                    // 产线ID
                    int id = int.Parse($"{paras["id"] ?? "0"}");
                    // 名称
                    string? name = paras["name"];
                    // 区域
                    string? area = paras["area"];
                    // 类别
                    string? category = paras["category"];
                    // 目录
                    string? dir = paras["dir"];
                    // 引用
                    string? reference = paras["reference"];
                    // IP地址
                    string? ip = paras["ip"];
                    // 是否健康
                    bool? isHealth = paras["isHealth"] == null ? null : bool.Parse($"{paras["isHealth"]}");
                    // 是否活动
                    bool? isActived = paras["isActived"] == null ? null : bool.Parse($"{paras["isActived"]}");
                    // 挂起状态
                    int? suspending = paras["suspending"] == null ? null : int.Parse($"{paras["suspending"]}");

                    IEnumerable<dynamic> result =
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

                    if (isSplit)
                    {
                        foreach (object item in result)
                        {
                            await base.Message(to, callback, item);
                        }
                    }
                    else
                    {
                        await base.Message(to, callback, result);
                    }
                }
                // 消息通信
                else if (method.StartsWith("Message", StringComparison.OrdinalIgnoreCase))
                {
                    Log?.Debug($"Method: Message [{GetUserName(Context.ConnectionId)}] -> {(string.IsNullOrEmpty(to) ? "" : $"[{to}] ")}{callback}");
                    MessageBody? body = null;

                    // 解析参数(没有返回)
                    try
                    {
                        body = System.Text.Json.JsonSerializer.Deserialize<MessageBody>($"{agrs}",
                        new System.Text.Json.JsonSerializerOptions()
                        {
                            PropertyNameCaseInsensitive = true
                        });
                    }
                    catch
                    {
                        ;
                    }

                    if (body == null)
                    {
                        NameValueCollection paras = System.Web.HttpUtility.ParseQueryString($"{agrs}");

                        body = new MessageBody()
                        {
                            Line = int.Parse(paras["Line"] ?? "0"),
                            Workunit = paras["Workunit"],
                            Message = paras["message"],
                        };
                    }

                    if (body != null && body.Line > 0 && body.Workunit != null)
                    {
                        // 给目标作业单元发送消息
                        Unities.SendMessage(null, body.Line, body.Workunit!, $"{body.Message}");
                    }
                    else
                    {
                        throw new ArgumentNullException($"参数有误 {agrs}");
                    }
                }
                // SignalR消息
                else if (method.StartsWith("SendMessage", StringComparison.OrdinalIgnoreCase))
                {
                    Log?.Debug($"Method: SendMessage [{GetUserName(Context.ConnectionId)}] -> {(string.IsNullOrEmpty(to) ? "" : $"[{to}] ")}{callback}");
                    await Message(to, callback, agrs);
                }
                // 获取作业单元当前处理状况
                else if (method.StartsWith("Processing", StringComparison.OrdinalIgnoreCase))
                {
                    Log?.Debug($"Method: Processing [{GetUserName(Context.ConnectionId)}] -> {(string.IsNullOrEmpty(to) ? "" : $"[{to}] ")}{callback}");
                    // 解析参数
                    NameValueCollection paras = System.Web.HttpUtility.ParseQueryString($"{agrs}");
                    _ = int.TryParse(paras["line"], out int line);
                    string? workunit = paras["workunit"];

                    // 获取产线
                    ProductLine productLine = Unities.Find<ProductLine>(line)!;
                    IEnumerable<dynamic>? result =
                        from w in productLine.WorkUnit.Values
                        where (w is IProcessing) &&
                              // 作业单元
                              (string.IsNullOrEmpty(workunit) || (w.Body?.WorkUnit?.Contains(workunit) ?? false))
                        select new
                        {
                            w.Body?.WorkUnit,
                            // 阶段状态
                            Processing = ((IProcessing)w).Get()
                        };

                    await base.Message(to, callback, result);
                }
                // 查询信息
                else if (method.StartsWith("Retrieve", StringComparison.OrdinalIgnoreCase))
                {
                    Log?.Debug($"Method: Retrieve [{GetUserName(Context.ConnectionId)}] -> {(string.IsNullOrEmpty(to) ? "" : $"[{to}] ")}{callback}");
                    // 解析参数
                    NameValueCollection paras = System.Web.HttpUtility.ParseQueryString($"{agrs}");
                    _ = int.TryParse(paras["line"], out int line);
                    string? workunit = paras["workunit"];
                    // 是否分件返回
                    _ = bool.TryParse(paras["isSplit"], out bool isSplit);
                    paras.Remove("line");
                    paras.Remove("workunit");
                    paras.Remove("isSplit");

                    // 获取作业单元
                    WorkUnit workUnit = Unities.Find<WorkUnit>(line, workunit);
                    // 查询信息
                    object? result = workUnit.Retrieve(Array.ConvertAll(paras.AllKeys, key => $"{key}={paras[key]}"));

                    if (result is IEnumerable<object> obj)
                    {
                        if (isSplit)
                        {
                            foreach (object item in obj)
                            {
                                await base.Message(to, callback, item);
                            }
                        }
                        else
                        {
                            await base.Message(to, callback, result);
                        }
                    }
                    else
                    {
                        await base.Message(to, callback, result);
                    }
                }
                // 服务器响应
                else if (method.StartsWith("OnPost", StringComparison.OrdinalIgnoreCase))
                {
                    Log?.Debug($"Method: OnPost [{GetUserName(Context.ConnectionId)}] -> {(string.IsNullOrEmpty(to) ? "" : $"[{to}] ")}{callback}");
                    object? param = null;
                    object? result = null;
                    string? workunit = null;
                    bool isSplit = false;

                    try
                    {
                        Newtonsoft.Json.Linq.JObject? jObject = Newtonsoft.Json.JsonConvert.DeserializeObject<Newtonsoft.Json.Linq.JObject>($"{agrs}");

                        if (jObject != null)
                        {
                            // 作业单元
                            workunit = $"{jObject?.GetValue("Workunit", StringComparison.OrdinalIgnoreCase)}";
                            jObject!.Property("Workunit", StringComparison.OrdinalIgnoreCase)?.Remove();
                            // 是否分件返回
                            _ = bool.TryParse($"{jObject?.GetValue("isSplit", StringComparison.OrdinalIgnoreCase)}", out isSplit);
                            jObject!.Property("isSplit", StringComparison.OrdinalIgnoreCase)?.Remove();

                            param = jObject;
                        }
                    }
                    catch
                    {
                        ;
                    }

                    if (string.IsNullOrEmpty(workunit))
                    {
                        // 解析参数
                        NameValueCollection paras = System.Web.HttpUtility.ParseQueryString($"{agrs}");
                        // 作业单元
                        workunit = paras["workunit"];
                        // 是否分件返回
                        _ = bool.TryParse(paras["isSplit"], out isSplit);

                        param = paras.ToString();
                    }

                    if (string.IsNullOrEmpty(workunit))
                    {
                        throw new ArgumentNullException($"未指定作业单元");
                    }

                    // 获取作业单元
                    WorkUnit? workUnit = Unities.ProductLines.Values.FirstOrDefault(x => x.GetWorkUnit(workunit) != null)?.GetWorkUnit(workunit);

                    if (workUnit != null && workUnit is IPOST)
                    {
                        // 请求信息
                        result = ((IPOST)workUnit).OnPost(param!);

                        if (result is IEnumerable<object> obj)
                        {
                            if (isSplit)
                            {
                                // 分件返回
                                foreach (object item in obj)
                                {
                                    await base.Message(to, callback, item);
                                }
                            }
                            else
                            {
                                await base.Message(to, callback, result);
                            }
                        }
                        else
                        {
                            await base.Message(to, callback, result);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync(callback, ex.ToString());
            }
        }

        /// <summary>
        /// 消息
        /// </summary>
        /// <param name="to">目标</param>
        /// <param name="callback">回调函数</param>
        /// <param name="message">消息内容</param>
        /// <returns></returns>
        public override async Task Message(string to, string callback, object? message)
        {
            await base.Message(to, callback, message);
        }
    }
}
