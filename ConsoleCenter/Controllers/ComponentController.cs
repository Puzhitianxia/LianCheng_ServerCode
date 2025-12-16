using ConsoleCenter.Models;
using CoreLibrary.Class;
using log4net;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using Component = CoreLibrary.Class.Component;

namespace ConsoleCenter.Controllers
{
    /// <summary>
    /// 组件
    /// </summary>
    [ApiController]
    [Route("[controller]")]
    public class ComponentController : ControllerBase
    {
        /// <summary>
        /// 日志
        /// </summary>
        private ILog? log => Unities.Log;

        /// <summary>
        /// 构造方法
        /// </summary>
        /// <param name="logger">Logger</param>
        public ComponentController(ILogger<ComponentController> logger) { }

        /// <summary>
        /// 创建组件
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPost("Create")]
        public IActionResult Create(int line, string? workunit, [FromBody] ComponentBody body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}&workunit={workunit} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            DateTime now = DateTime.Now;
            string path = $"产线 {line}";

            try
            {
                // 创建时间
                body.AttachTime(now, false);

                // 获取产线
                ProductLine productLine = Unities.Find<ProductLine>(line);

                if (productLine.Assemblies != null && productLine.Assemblies.Any() && productLine.Body != null)
                {
                    // 查找组件类型
                    Type? type = productLine.Assemblies.GetExportedType(body.Reference!);

                    if (type != null)
                    {
                        if (string.IsNullOrEmpty(workunit))
                        {
                            path += $"/公共组件 {body.Component}";

                            // 实例化公共组件
                            Component? component = Activator.CreateInstance(type, body, productLine, null, log) as Component;

                            if (component != null)
                            {
                                // 加载结构体
                                ((ProductLineBody)productLine.Body).DictComponent.TryAdd(body.Component!, body);
                            }
                            else
                            {
                                throw new Exception($"实例化 {path} 失败");
                            }
                        }
                        else
                        {
                            // 获取作业单元
                            WorkUnit? workUnit = productLine.GetWorkUnit(workunit);
                            path += $"/作业单元 {workunit}";

                            if (workUnit == null || workUnit.Body == null)
                            {
                                throw new Exception($"{path} 不存在");
                            }

                            // 公共组件
                            if (productLine.Component.ContainsKey(body.Component!))
                            {
                                // 获取公共组件
                                Component? component = productLine.Component[body.Component!];

                                // 关联作业单元
                                component.WorkUnits.TryAdd(workunit, workUnit);
                                workUnit.Component.TryAdd(body.Component!, component);

                                // 加载结构体
                                _ = ((WorkUnitBody)workUnit.Body).DictComponent.TryAdd(body.Component!, body);
                            }
                            // 作业单元组件
                            else
                            {
                                path += $"/组件 {body.Component}";

                                // 实例化组件
                                Component? component = Activator.CreateInstance(type, body, productLine, workUnit, log) as Component;

                                if (component != null)
                                {
                                    // 加载结构体
                                    _ = ((WorkUnitBody)workUnit.Body).DictComponent.TryAdd(body.Component!, body);
                                }
                                else
                                {
                                    throw new Exception($"实例化 {path} 失败");
                                }
                            }
                        }
                    }
                    else
                    {
                        throw new Exception($"未找到该组件: {body.Reference}");
                    }

                    // 持久化产线
                    Unities.SaveProductLine();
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
                // 登录件数
                Count = 1
            });
        }

        /// <summary>
        /// 追加组件
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPost("Append")]
        public IActionResult Append(int line, string? workunit, [FromBody] List<ComponentBody> body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}&workunit={workunit} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            DateTime now = DateTime.Now;
            string path = $"产线 {line}";

            try
            {
                // 获取产线
                ProductLine productLine = Unities.Find<ProductLine>(line);

                if (productLine.Assemblies != null && productLine.Assemblies.Any() && productLine.Body != null)
                {
                    // 公共组件的场合
                    if (string.IsNullOrEmpty(workunit))
                    {
                        foreach (ComponentBody item in body)
                        {
                            // 创建时间
                            item.AttachTime(now, false);

                            // 查找组件类型
                            Type? type = productLine.Assemblies.GetExportedType(item.Reference!);

                            if (type != null)
                            {
                                // 实例化公共组件
                                Component? component = Activator.CreateInstance(type, item, productLine, null, log) as Component;

                                if (component != null)
                                {
                                    // 加载结构体
                                    ((ProductLineBody)productLine.Body).DictComponent.TryAdd(item.Component!, item);
                                }
                                else
                                {
                                    throw new Exception($"实例化 {path}/公共组件 {item.Component} 失败");
                                }
                            }
                            else
                            {
                                throw new Exception($"未找到该组件: {item.Reference}");
                            }
                        }
                    }
                    else
                    {
                        // 获取作业单元
                        WorkUnit? workUnit = productLine.GetWorkUnit(workunit);
                        path += $"/作业单元 {workunit}";

                        if (workUnit == null || workUnit.Body == null)
                        {
                            throw new Exception($"{path} 不存在");
                        }

                        // 遍历组件
                        foreach (ComponentBody item in body)
                        {
                            // 创建时间
                            item.AttachTime(now, false);

                            // 查找组件类型
                            Type? type = productLine.Assemblies.GetExportedType(item.Reference!);

                            if (type != null)
                            {
                                // 公共组件
                                if (productLine.Component.ContainsKey(item.Component!))
                                {
                                    // 获取公共组件
                                    Component? component = productLine.Component[item.Component!];

                                    // 关联作业单元
                                    component.WorkUnits.TryAdd(workunit, workUnit);
                                    workUnit.Component.TryAdd(item.Component!, component);

                                    // 加载结构体
                                    _ = ((WorkUnitBody)workUnit.Body).DictComponent.TryAdd(item.Component!, item);
                                }
                                else
                                {
                                    // 实例化作业单元组件
                                    Component? component = Activator.CreateInstance(type, item, productLine, workUnit, log) as Component;

                                    if (component != null)
                                    {
                                        // 加载结构体
                                        ((WorkUnitBody)workUnit.Body).DictComponent.TryAdd(item.Component!, item);
                                    }
                                    else
                                    {
                                        throw new Exception($"实例化 {path}/组件 {item.Component} 失败");
                                    }
                                }
                            }
                            else
                            {
                                throw new Exception($"未找到该组件: {item.Reference}");
                            }
                        }
                    }

                    // 持久化产线
                    Unities.SaveProductLine();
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
                // 追加件数
                Count = error.Length > 0 ? 0 : body.Count
            });
        }

        /// <summary>
        /// 更新组件
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPatch("Update")]
        public IActionResult Update(int line, string? workunit, [FromBody] ComponentBody body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}&workunit={workunit} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            DateTime now = DateTime.Now;

            try
            {
                // 获取组件
                Component source = Unities.FindComponent<Component>(line, workunit, body.Component!);

                // 活动中的组件不能更新
                if (source.IsActived)
                {
                    throw new Exception($"产线 {line}/作业单元 {workunit}/组件 {body.Component} 正在运行中");
                }
                else if (source.Body != null)
                {
                    // 被删除
                    if (body.IsRemoved)
                    {
                        // 清除组件
                        source.Dispose();
                    }
                    else
                    {
                        // 更新组件
                        ((ComponentBody)source.Body).Update(body, line, workunit, now, false);
                    }
                }
                else
                {
                    if (source.WorkUnits.Any())
                    {
                        throw new Exception($"产线 {line}/公共组件 {body.Component} 不存在");
                    }
                    else
                    {
                        throw new Exception($"产线 {line}/作业单元 {workunit}/组件 {body.Component} 不存在");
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
                // 更新件数
                Count = error.Length > 0 ? 0 : 1
            });
        }

        /// <summary>
        /// 删除组件
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="component">项目</param>
        /// <returns>结果</returns>
        [HttpDelete("Remove")]
        public IActionResult Remove(int line, string? workunit, string component)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}&workunit={workunit}&component={component}");

            StringBuilder error = new StringBuilder();

            try
            {
                // 获取组件
                Component comp = Unities.FindComponent<Component>(line, workunit, component);

                // 公共组件
                if (string.IsNullOrEmpty(workunit))
                {
                    if (comp.WorkUnits.Any())
                    {
                        List<string> list = new List<string>();

                        foreach (string item in comp.WorkUnits.Keys)
                        {
                            list.Add(item);
                        }

                        throw new Exception($"产线 {line}/公共组件 {component} 删除失败，请先删除关联作业单元: {string.Join(", ", list.ToArray())}");
                    }
                    // 删除公共组件
                    else if (comp.Line != null && !comp.Line.Remove(comp))
                    {
                        throw new Exception($"产线 {line}/公共组件 {component} 删除失败");
                    }
                }
                // 公共组件
                else if (comp.WorkUnit == null)
                {
                    // 删除关联作业单元
                    _ = comp.WorkUnits.TryRemove(workunit, out WorkUnit? workUnit);

                    if (workUnit != null && workUnit.Remove(comp))
                    {
                        // 删除成功
                    }
                    else
                    {
                        throw new Exception($"产线 {line}/作业单元 {workunit}/组件 {component} 删除失败");
                    }
                }
                // 删除作业单元组件
                else if(!comp.WorkUnit.Remove(comp))
                {
                    throw new Exception($"产线 {line}/作业单元 {workunit}/组件 {component} 删除失败");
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
        /// 重置组件配置
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <returns>结果</returns>
        [HttpPatch("Reset")]
        public IActionResult Reset(int line, string? workunit, string component)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}&workunit={workunit}&component={component}");

            StringBuilder error = new StringBuilder();

            try
            {
                // 获取组件
                Component comp = Unities.FindComponent<Component>(line, workunit, component);

                // 重置组件
                comp.Reset();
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
        /// 查询组件信息
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="component">项目</param>
        /// <param name="name">名称</param>
        /// <param name="reference">引用</param>
        /// <param name="isEnabled">是否可用</param>
        /// <param name="isActive">是否活动</param>
        /// <param name="suspending">挂起状态</param>
        /// <returns>组件信息</returns>
        [HttpGet]
        public IActionResult Get(int line, string? workunit, string? component, string? name, string? reference, bool? isEnabled, bool? isActive, int? suspending)
        {
            // 开始
            log?.BeginTrace();

            StringBuilder error = new StringBuilder();
            IEnumerable<dynamic>? result = null;

            try
            {
                result = get(line, workunit?.Trim(), component?.Trim(), name?.Trim(), reference?.Trim(), isEnabled, isActive, suspending);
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
                // 查询组件数
                Count = result is null ? 0 : result.Count(),
                // 组件
                Components = result is null ? new object() : result
            });
        }

        [HttpPost]
        public IActionResult Get([FromBody] ComponentRequest body)
        {
            // 开始
            log?.BeginTrace();

            StringBuilder error = new StringBuilder();
            IEnumerable<dynamic>? result = null;

            try
            {
                result = get(body.Line, body.WorkUnit?.Trim(), body.Component?.Trim(), body.Name?.Trim(), body.Reference?.Trim(), body.IsEnabled, body.IsActived, body.Suspending);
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
                // 查询组件数
                Count = result is null ? 0 : result.Count(),
                // 组件
                Components = result is null ? new object() : result
            });
        }

        /// <summary>
        /// 查询组件信息
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="component">组件</param>
        /// <param name="name">名称</param>
        /// <param name="reference">引用</param>
        /// <param name="isEnabled">是否可用</param>
        /// <param name="isActive">是否活动</param>
        /// <param name="suspending">挂起状态</param>
        /// <returns>组件信息</returns>
        private IEnumerable<dynamic> get(int line, string? workunit, string? component, string? name, string? reference, bool? isEnabled, bool? isActive, int? suspending)
        {
            log?.Debug($"Param: ?&line={line}&workunit={workunit}&component={component}&name={name}&reference={reference}&isenabled={isEnabled}&isactive={isActive}&suspending={suspending}");

            IEnumerable<dynamic> result;

            // 公共组件
            if (string.IsNullOrEmpty(workunit))
            {
                // 获取产线
                ProductLine productLine = Unities.Find<ProductLine>(line)!;

                result =
                    from l in productLine.Component.Values
                    where l.Body != null &&
                          // 组件
                          (string.IsNullOrEmpty(component) || (l.Body.Component?.Contains(component) ?? false)) &&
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
                        // 组件
                        l.Body?.Component,
                        // 名称
                        l.Body?.Name,
                        // 描述
                        l.Body?.Description,
                        // 引用
                        l.Body?.Reference,
                        // 是否可用
                        l.Body?.IsEnabled,
                        // 创建时间
                        (l.Body as ComponentBody)?.CreateTime,
                        // 变更时间
                        (l.Body as ComponentBody)?.ModifyTime,
                        // 是否活动
                        l.IsActived,
                        // 挂起状态(0: 无 1: 挂起中 2: 挂起)
                        l.Suspending,
                        // 状态
                        l.State,
                        // 是否健康
                        IsHealth = !$"{l.State}".Contains("异常")
                    };
            }
            else
            {
                // 获取作业单元
                WorkUnit workUnit = Unities.Find<WorkUnit>(line, workunit)!;

                result =
                    from l in workUnit.Component.Values
                    where l.Body != null &&
                          // 组件
                          (string.IsNullOrEmpty(component) || (l.Body.Component?.Contains(component) ?? false)) &&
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
                        // 组件
                        l.Body?.Component,
                        // 名称
                        l.Body?.Name,
                        // 描述
                        l.Body?.Description,
                        // 引用
                        l.Body?.Reference,
                        // 是否可用
                        l.Body?.IsEnabled,
                        // 创建时间
                        (l.Body as ComponentBody)?.CreateTime,
                        // 变更时间
                        (l.Body as ComponentBody)?.ModifyTime,
                        // 是否活动
                        l.IsActived,
                        // 状态
                        l.State,
                        // 挂起状态(0: 无 1: 挂起中 2: 挂起)
                        l.Suspending,
                        // 是否健康
                        IsHealth = !$"{l.State}".Contains("异常"),
                        // 是否是公共组件
                        IsCommon = l.WorkUnit == null
                    };
            }

            return result;
        }
    }
}
