using CoreLibrary.Models;
using log4net;
using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;

namespace CoreLibrary.Class
{
    /// <summary>
    /// 中心类
    /// </summary>
    public class SignalRHub : Hub
    {
        /// <summary>
        /// 日志
        /// </summary>
        public ILog? Log { get; set; }

        /// <summary>
        /// 用户标识
        /// </summary>
        public ConcurrentDictionary<string, SignalRUser> Identifiers => Common.SignalRIdentifiers;

        /// <summary>
        /// 连接事件
        /// </summary>
        /// <returns></returns>
        public override Task OnConnectedAsync()
        {
            Log?.Info($"新建连接 {Context.ConnectionId}");

            // 添加用户标识
            UserIdentifier(Context.GetHttpContext()?.Request.QueryString);
            return Task.CompletedTask;
        }

        /// <summary>
        /// 断开连接事件
        /// </summary>
        /// <param name="exception"></param>
        /// <returns></returns>
        public override Task OnDisconnectedAsync(Exception? exception)
        {
            // 删除用户标识
            string id = Context.ConnectionId;
            Identifiers.Remove(id, out SignalRUser? user);

            Log?.Info($"断开连接 {(!string.IsNullOrEmpty(user!.User) ? user!.User : id)}");
            return Task.CompletedTask;
        }

        /// <summary>
        /// 添加用户标识
        /// </summary>
        /// <returns></returns>
        public virtual Task UserIdentifier(object? agrs)
        {
            string id = Context.ConnectionId;

            // 解析参数
            System.Collections.Specialized.NameValueCollection paras = System.Web.HttpUtility.ParseQueryString($"{agrs}");
            // 组
            string? group = paras["group"];

            // 更新用户标识
            _ = Identifiers.Remove(id, out SignalRUser? older);
            SignalRUser newer = new SignalRUser
            {
                Id = id,
                User = paras["user"]
            };

            if (!string.IsNullOrEmpty(group))
            {
                newer.Group = group.Split(';').ToList();
            }

            Identifiers[id] = newer;

            IEnumerable<string> addGroups = older != null ? newer.Group.Except(older.Group) : newer.Group;
            IEnumerable<string> removeGroups = older != null ? older.Group.Except(newer.Group) : [];

            if (addGroups.Any() || removeGroups.Any())
            {
                // 添加用户到组
                foreach (string item in addGroups)
                {
                    Log?.Info($"添加用户 {newer.User}[{newer.Id}] 到组 {item}");
                    _ = Groups.AddToGroupAsync(Context.ConnectionId, item);
                }
                // 从组中删除用户
                foreach (string item in removeGroups)
                {
                    Log?.Info($"从组 {item} 中删除用户 {older!.User ?? older.Id}");
                    _ = Groups.RemoveFromGroupAsync(Context.ConnectionId, item);
                }
            }
            else if (older != null)
            {
                Log?.Info($"更新用户 {newer.ConvertJosn()}");
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// GET 请求
        /// </summary>
        /// <param name="method">方法</param>
        /// <param name="to">目标</param>
        /// <param name="callback">回调函数</param>
        /// <param name="agrs">参数</param>
        /// <returns></returns>
        public virtual Task Invoke(string method, string to, string callback, object? agrs)
        {
            return Task.CompletedTask;
        }

        /// <summary>
        /// 消息
        /// </summary>
        /// <param name="to">目标</param>
        /// <param name="callback">回调函数</param>
        /// <param name="message">消息内容</param>
        /// <returns></returns>
        public virtual Task Message(string to, string callback, object? message)
        {
            // Caller
            if (string.IsNullOrEmpty(to))
            {
                return Clients.Caller.SendAsync(callback, message);
            }
            // All
            else if (to == "*")
            {
                return Clients.All.SendAsync(callback, message);
            }
            else
            {
                foreach (string target in to.Split('+'))
                {
                    // ID
                    if (Identifiers.TryGetValue(target, out SignalRUser? user))
                    {
                        return Clients.User(user.Id).SendAsync(callback, message);
                    }

                    // Group^Except User
                    string[] split = target.Split('^');

                    // 组
                    if (split.Length > 1)
                    {
                        string? group = split[0];
                        string except = $";{split[1]};";

                        // 判断组
                        user = Identifiers.FirstOrDefault(u => u.Value.Group.Any() && u.Value.Group.Any(g => g.Equals(group, StringComparison.OrdinalIgnoreCase))).Value;
                        if (!user.Group.Any())
                        {
                            _ = Clients.Caller.SendAsync(callback, $"组不存在 {split[0]}");
                        }

                        // 查找Except用户
                        IEnumerable<string> excepts = Identifiers
                            .Where(u => except.Contains($";{u.Value.Id};", StringComparison.OrdinalIgnoreCase) ||
                                        u.Value.User != null && except.Contains($";{u.Value.User};", StringComparison.OrdinalIgnoreCase))
                            .Select(u => u.Key);

                        group = user.Group.Find(g => g.Equals(group, StringComparison.OrdinalIgnoreCase))!;
                        _ = Clients.GroupExcept(group, excepts.ToList()).SendAsync(callback, message);
                    }

                    // 查找用户
                    user = Identifiers.FirstOrDefault(u => !string.IsNullOrEmpty(u.Value.User) && string.Equals(u.Value.User, target, StringComparison.OrdinalIgnoreCase) ||
                                                           u.Value.Group.Any() && u.Value.Group.Any(g => g.Equals(target, StringComparison.OrdinalIgnoreCase))).Value;

                    if (user != null)
                    {
                        // 用户
                        if (string.Equals(user.Id, target, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(user.User, target, StringComparison.OrdinalIgnoreCase))
                        {
                            _ = Clients.Client(user.Id).SendAsync(callback, message);
                        }
                        // 组
                        else
                        {
                            string group = user.Group.Find(g => g.Equals(target, StringComparison.OrdinalIgnoreCase))!;
                            _ = Clients.Group(group).SendAsync(callback, message);
                        }
                    }
                    else
                    {
                        _ = Clients.Caller.SendAsync(callback, $"用户或组不存在 {target}");
                    }
                }

                return Task.CompletedTask;
            }
        }

        /// <summary>
        /// 获取用户名
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public virtual string? GetUserName(string id)
        {
            string? result = null;
            if (Identifiers.TryGetValue(id, out SignalRUser? user))
            {
                result = user.ToString();
            }

            return result;
        }
    }
}
