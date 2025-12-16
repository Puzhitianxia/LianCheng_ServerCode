using ConsoleCenter.Models;
using CoreLibrary.Class;
using log4net;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Concurrent;
using System.Text;

namespace ConsoleCenter.Controllers
{
    /// <summary>
    /// 组件配置
    /// </summary>
    [ApiController]
    [Route("[controller]")]
    public class ComponentSettingController : ControllerBase
    {
        /// <summary>
        /// 日志
        /// </summary>
        private ILog? log => Unities.Log;

        /// <summary>
        /// 构造方法
        /// </summary>
        /// <param name="logger">Logger</param>
        public ComponentSettingController(ILogger<ComponentSettingController> logger) { }

        /// <summary>
        /// 创建组件配置
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="component">组件</param>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPost("Create")]
        public IActionResult Create(int line, string? workunit, string component, [FromBody] ComponentSettingBody body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}&workunit={workunit}&component={component} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            DateTime now = DateTime.Now;

            try
            {
                // 创建时间
                body.AttachTime(now, false);

                // 获取作业单元组件
                ComponentBody componentBody = Unities.FindComponent<ComponentBody>(line, workunit, component);

                // 追加组件配置
                if (!componentBody.DictComponentSetting.TryAdd(body.Key!, body))
                {
                    // 公共组件的场合
                    if (string.IsNullOrEmpty(workunit))
                    {
                        throw new Exception($"产线 {line}/公共组件 {component}/配置 {body.Key} 追加失败");
                    }
                    else
                    {
                        throw new Exception($"产线 {line}/作业单元 {workunit}/组件 {component}/配置 {body.Key} 追加失败");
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
        /// 追加组件配置
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="component">组件</param>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPost("Append")]
        public IActionResult Append(int line, string? workunit, string component, [FromBody] List<ComponentSettingBody> body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}&workunit={workunit}&component={component} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            DateTime now = DateTime.Now;

            try
            {
                // 获取组件
                ComponentBody componentBody = Unities.FindComponent<ComponentBody>(line, workunit, component);

                // 克隆组件配置
                ConcurrentDictionary<string, ComponentSettingBody> dict = componentBody.DictComponentSetting.Clone();

                // 追加组件配置
                foreach (ComponentSettingBody item in body)
                {
                    // 创建时间
                    item.AttachTime(now, false);

                    // 追加组件配置
                    if (!dict.TryAdd(item.Key!, item))
                    {
                        // 公共组件的场合
                        if (string.IsNullOrEmpty(workunit))
                        {
                            throw new Exception($"产线 {line}/公共组件 {component}/配置 {item.Key} 重复");
                        }
                        else
                        {
                            throw new Exception($"产线 {line}/作业单元 {workunit}/组件 {component}/配置 {item.Key} 重复");
                        }
                    }
                }

                // 设置组件配置
                componentBody.DictComponentSetting = dict;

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
        /// 更新组件配置
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="component">组件</param>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPatch("Update")]
        public IActionResult Update(int line, string? workunit, string component, [FromBody] ComponentSettingBody body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}&workunit={workunit}&component={component} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            DateTime now = DateTime.Now;

            try
            {
                // 获取组件配置
                ComponentSettingBody source = Unities.FindComponent<ComponentSettingBody>(line, workunit, component, body.Key);

                // 更新组件配置
                source.Update(body);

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
        /// 删除组件配置
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="component">组件</param>
        /// <param name="key">项目</param>
        /// <returns></returns>
        [HttpDelete("Remove")]
        public IActionResult Remove(int line, string? workunit, string component, string key)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}&workunit={workunit}&component={component}&key={key}");

            StringBuilder error = new StringBuilder();

            try
            {
                // 获取组件配置
                ComponentSetting componentSetting = Unities.FindComponent<ComponentSetting>(line, workunit, component, key);

                // 删除组件配置
                if (componentSetting.Component != null && !componentSetting.Component.Remove(componentSetting))
                {
                    if (componentSetting.Component.WorkUnits.Any())
                    {
                        throw new Exception($"产线 {line}/公共组件 {component}/配置 {key} 删除失败");
                    }
                    else
                    {
                        throw new Exception($"产线 {line}/作业单元 {workunit}/组件 {component}/配置 {key} 删除失败");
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
                // 删除件数
                Count = error.Length > 0 ? 0 : 1
            });
        }

        /// <summary>
        /// 查询组件配置信息
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="key">项目</param>
        /// <param name="name">名称</param>
        /// <param name="isEnabled">是否可用</param>
        /// <returns>组件配置信息</returns>
        [HttpGet]
        public IActionResult Get(int line, string? workunit, string component, string? key, string? name, bool? isEnabled)
        {
            // 开始
            log?.BeginTrace();

            StringBuilder error = new StringBuilder();
            IEnumerable<dynamic>? result = null;

            try
            {
                result = get(line, workunit?.Trim(), component, key?.Trim(), name?.Trim(), isEnabled);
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
                // 查询组件配置数
                Count = result is null ? 0 : result.Count(),
                // 组件配置
                ComponentSettings = result is null ? new object() : result
            });
        }

        [HttpPost]
        public IActionResult Get([FromBody] ComponentSettingRequest body)
        {
            // 开始
            log?.BeginTrace();

            StringBuilder error = new StringBuilder();
            IEnumerable<dynamic>? result = null;

            try
            {
                result = get(body.Line, body.WorkUnit?.Trim(), body.Component!, body.Key?.Trim(), body.Name?.Trim(), body.IsEnabled);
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
                // 查询组件配置数
                Count = result is null ? 0 : result.Count(),
                // 组件配置
                ComponentSettings = result is null ? new object() : result
            });
        }

        /// <summary>
        /// 查询组件配置信息
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="key">项目</param>
        /// <param name="name">名称</param>
        /// <param name="isEnabled">是否可用</param>
        /// <returns>组件配置信息</returns>
        private IEnumerable<dynamic> get(int line, string? workunit, string component, string? key, string? name, bool? isEnabled)
        {
            log?.Debug($"Param: ?&line={line}&workunit={workunit}&key={key}&name={name}&isenabled={isEnabled}");

            // 获取组件
            ComponentBody componentBody = Unities.FindComponent<ComponentBody>(line, workunit, component)!;

            IEnumerable<dynamic> result =
                from l in componentBody.DictComponentSetting
                where // 项目
                      (string.IsNullOrEmpty(key) || (l.Value.Key?.Contains(key) ?? false)) &&
                      // 名称
                      (string.IsNullOrEmpty(name) || (l.Value.Name?.Contains(name) ?? false)) &&
                      // 是否可用
                      (isEnabled != null ? l.Value.IsEnabled == isEnabled : true)
                select l.Value;

            return result;
        }
    }
}
