using CoreLibrary.Class;
using log4net;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace ConsoleCenter.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class SignalRController : ControllerBase
    {
        /// <summary>
        /// 日志
        /// </summary>
        private ILog? log => Unities.Log;

        /// <summary>
        /// 构造方法
        /// </summary>
        /// <param name="logger">Logger</param>
        public SignalRController(ILogger<SignalRController> logger) { }

        /// <summary>
        /// 获取用户信息
        /// </summary>
        /// <returns></returns>
        [HttpGet("User")]
        public IActionResult GetUser(string? user = null)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?user={user}");

            object? result = null;

            if (!string.IsNullOrEmpty(user))
            {
                // 返回指定用户或连接ID
                result = Common.SignalRIdentifiers.FirstOrDefault(i => user.Equals(i.Value.User, StringComparison.OrdinalIgnoreCase) || user == i.Key).Value;
            }
            else
            {
                // 返回全部用户
                result = Common.SignalRIdentifiers.Select(i => i.Value);
            }

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常
                StatusCode = 200,
                Message = "正常",
                User = result
            });
        }

        /// <summary>
        /// 获取组信息
        /// </summary>
        /// <returns></returns>
        [HttpGet("Group")]
        public IActionResult GetGroup(string? group = null)
        {
            // 开始
            log?.BeginTrace();
            log?.Debug($"Param: ?group={group}");

            object? result = result = Common.SignalRIdentifiers.Values
                // 分组
                .SelectMany(i => i.Group.Select(g => new { Group = g, User = new { i.Id, i.User } })).GroupBy(v => v.Group)
                // 指定组作为条件
                .Where(g => !string.IsNullOrEmpty(group) ? g.Key.Equals(group, StringComparison.OrdinalIgnoreCase) : true)
                // 各组下的用户
                .Select(g => new { Group = g.Key, Users = g.Select(x => x.User) });

            // 结束
            log?.EndTrace();

            return new ObjectResult(new
            {
                // 200: 正常
                StatusCode = 200,
                Message = "正常",
                Group = result
            });
        }
    }
}
