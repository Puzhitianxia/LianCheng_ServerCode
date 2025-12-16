using ConsoleCenter.Models;
using CoreLibrary.Class;
using log4net;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Concurrent;
using System.Text;

namespace ConsoleCenter.Controllers
{
    /// <summary>
    /// 作业单元配置
    /// </summary>
    [ApiController]
    [Route("[controller]")]
    public class WorkUnitSettingController : ControllerBase
    {
        /// <summary>
        /// 日志
        /// </summary>
        private ILog? log => Unities.Log;

        /// <summary>
        /// 构造方法
        /// </summary>
        /// <param name="logger">Logger</param>
        public WorkUnitSettingController(ILogger<WorkUnitSettingController> logger) { }

        /// <summary>
        /// 创建作业单元配置
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPost("Create")]
        public IActionResult Create(int line, string workunit, [FromBody] WorkUnitSettingBody body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}&workunit={workunit} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            DateTime now = DateTime.Now;

            try
            {
                // 创建时间
                body.AttachTime(now, false);

                // 获取作业单元
                WorkUnitBody workUnit = Unities.Find<WorkUnitBody>(line, workunit);

                // 追加作业单元配置
                if (!workUnit.DictWorkUnitSetting.TryAdd(body.Key!, body))
                {
                    throw new Exception($"产线 {line}/作业单元 {workunit}/配置 {body.Key} 追加失败");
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

            return new ObjectResult(
                new
                {
                    // 200: 正常  500：异常
                    StatusCode = error.Length > 0 ? 500 : 200,
                    Message = error.Length > 0 ? error.ToString() : "正常",
                    // 登录件数
                    Count = 1
                });
        }

        /// <summary>
        /// 追加作业单元配置
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPost("Append")]
        public IActionResult Append(int line, string workunit, [FromBody] List<WorkUnitSettingBody> body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}&workunit={workunit} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            DateTime now = DateTime.Now;

            try
            {
                // 获取作业单元
                WorkUnitBody workUnit = Unities.Find<WorkUnitBody>(line, workunit)!;

                // 克隆作业单元配置
                ConcurrentDictionary<string, WorkUnitSettingBody> dict = workUnit.DictWorkUnitSetting.Clone();

                // 追加作业单元配置
                foreach (WorkUnitSettingBody item in body)
                {
                    // 创建时间
                    item.AttachTime(now, false);

                    // 追加作业单元配置
                    if (!dict.TryAdd(item.Key!, item))
                    {
                        throw new Exception($"产线 {line}/作业单元 {workunit}/配置 {item.Key} 重复");
                    }
                }

                // 设置作业单元配置
                workUnit.DictWorkUnitSetting = dict;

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

            return new ObjectResult(
                new
                {
                    // 200: 正常  500：异常
                    StatusCode = error.Length > 0 ? 500 : 200,
                    Message = error.Length > 0 ? error.ToString() : "正常",
                    // 追加件数
                    Count = error.Length > 0 ? 0 : body.Count
                });
        }

        /// <summary>
        /// 更新作业单元配置
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="body">请求内容</param>
        /// <returns>结果</returns>
        [HttpPatch("Update")]
        public IActionResult Update(int line, string workunit, [FromBody] WorkUnitSettingBody body)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}&workunit={workunit} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            DateTime now = DateTime.Now;

            try
            {
                // 获取作业单元配置
                WorkUnitSettingBody source = Unities.Find<WorkUnitSettingBody>(line, workunit, body.Key);

                // 更新作业单元配置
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

            return new ObjectResult(
                new
                {
                    // 200: 正常  500：异常
                    StatusCode = error.Length > 0 ? 500 : 200,
                    Message = error.Length > 0 ? error.ToString() : "正常",
                    // 更新件数
                    Count = error.Length > 0 ? 0 : 1
                });
        }

        /// <summary>
        /// 删除作业单元配置
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="key">项目</param>
        /// <returns></returns>
        [HttpDelete("Remove")]
        public IActionResult Remove(int line, string workunit, string key)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?line={line}&workunit={workunit}&key={key}");

            StringBuilder error = new StringBuilder();

            try
            {
                // 获取作业单元配置
                WorkUnitSetting workUnitSetting = Unities.Find<WorkUnitSetting>(line, workunit, key);

                // 删除组件配置
                if (workUnitSetting.WorkUnit != null && !workUnitSetting.WorkUnit.Remove(workUnitSetting))
                {
                    throw new Exception($"产线 {line}/作业单元 {workunit}/配置 {key} 删除失败");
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

            return new ObjectResult(
                new
                {
                    // 200: 正常  500：异常
                    StatusCode = error.Length > 0 ? 500 : 200,
                    Message = error.Length > 0 ? error.ToString() : "正常",
                    // 更新件数
                    Count = error.Length > 0 ? 0 : 1
                });
        }

        /// <summary>
        /// 查询作业单元配置信息
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="key">项目</param>
        /// <param name="name">名称</param>
        /// <param name="isEnabled">是否可用</param>
        /// <returns>作业单元配置信息</returns>
        [HttpGet]
        public IActionResult Get(int line, string workunit, string? key, string? name, bool? isEnabled)
        {
            // 开始
            log?.BeginTrace();

            StringBuilder error = new StringBuilder();
            IEnumerable<dynamic>? result = null;

            try
            {
                result = get(line, workunit.Trim(), key?.Trim(), name?.Trim(), isEnabled);
            }
            catch (Exception ex)
            {
                string message = ex.ToMessage();
                error.Append(message);
                log?.LogError(message);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(
                new
                {
                    // 200: 正常  500：异常
                    StatusCode = error.Length > 0 ? 500 : 200,
                    Message = error.Length > 0 ? error.ToString() : "正常",
                    // 查询作业单元配置数
                    Count = result is null ? 0 : result.Count(),
                    // 作业单元配置
                    WorkUnitSettings = result is null ? new object() : result
                });
        }

        [HttpPost]
        public IActionResult Get([FromBody] WorkUnitSettingRequest body)
        {
            // 开始
            log?.BeginTrace();

            StringBuilder error = new StringBuilder();
            IEnumerable<dynamic>? result = null;

            try
            {
                result = get(body.Line, body.WorkUnit!, body.Key?.Trim(), body.Name?.Trim(), body.IsEnabled);
            }
            catch (Exception ex)
            {
                string message = ex.ToMessage();
                error.Append(message);
                log?.LogError(message);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(
                new
                {
                    // 200: 正常  500：异常
                    StatusCode = error.Length > 0 ? 500 : 200,
                    Message = error.Length > 0 ? error.ToString() : "正常",
                    // 查询作业单元配置数
                    Count = result is null ? 0 : result.Count(),
                    // 作业单元配置
                    WorkUnitSettings = result is null ? new object() : result
                });
        }

        /// <summary>
        /// 查询作业单元配置信息
        /// </summary>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="key">项目</param>
        /// <param name="name">名称</param>
        /// <param name="isEnabled">是否可用</param>
        /// <returns>作业单元配置信息</returns>
        private IEnumerable<dynamic> get(int line, string workunit, string? key, string? name, bool? isEnabled)
        {
            log?.Debug($"Param: ?&line={line}&workunit={workunit}&key={key}&name={name}&isenabled={isEnabled}");

            // 获取作业单元
            WorkUnitBody workUnit = Unities.Find<WorkUnitBody>(line, workunit)!;

            IEnumerable<dynamic> result =
                from l in workUnit.DictWorkUnitSetting.Values
                where // 项目
                      (string.IsNullOrEmpty(key) || (l.Key?.Contains(key) ?? false)) &&
                      // 名称
                      (string.IsNullOrEmpty(name) || (l.Name?.Contains(name) ?? false)) &&
                      // 是否可用
                      (isEnabled != null ? l.IsEnabled == isEnabled : true)
                select new
                {
                    // 项目
                    l.Key,
                    // 名称
                    l.Name,
                    // 值
                    l.Value,
                    // 描述
                    l.Description,
                    // 是否可用
                    l.IsEnabled,
                    // 创建时间
                    l.CreateTime,
                    // 变更时间
                    l.ModifyTime
                };

            return result;
        }
    }
}
