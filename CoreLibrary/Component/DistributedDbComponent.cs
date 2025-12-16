using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using SqlSugar;
using System.Collections.Concurrent;
using System.Data;
using System.Text;
using System.Timers;

namespace CoreLibrary.Component
{
    /// <summary>
    /// 分布式数据库组件
    /// </summary>
    public class DistributedDbComponent : Class.Component
    {
        /// <summary>
        /// 数据库组件(汇聚缓存)
        /// </summary>
        public DbComponent? Converge { get; set; }

        /// <summary>
        /// 数据库组件集合
        /// </summary>
        public ConcurrentDictionary<string, DbComponent>? Database { get; set; }

        /// <summary>
        /// 缓存数据
        /// </summary>
        private ConcurrentDictionary<string, object> Cache { get; set; } = new ConcurrentDictionary<string, object>();

        /// <summary>
        /// 标识字段
        /// </summary>
        public string GUID { get; set; } = "guid";

        /// <summary>
        /// 时间戳字段
        /// </summary>
        public string TIMESTAMP { get; set; } = "timestamp";

        /// <summary>
        /// 汇聚表
        /// </summary>
        public string CONVERGE_TABLE { get; set; } = "converge";

        /// <summary>
        /// TDENGINE汇聚表TAGS标签
        /// </summary>
        public string TDENGINE_TAGS { get; set; } = "db";

        /// <summary>
        /// 计时器
        /// </summary>
        private System.Timers.Timer Timer = new System.Timers.Timer()
        {
            Interval = 10 * 1000 // 10s
        };

        /// <summary>
        /// 是否运行中
        /// </summary>
        private bool isRunning { get; set; }

        /// <summary>
        /// 生命周期(默认10m)
        /// </summary>
        public static long SessionTimeOut = 10 * 60 * 1000;

        /// <summary>
        /// 挂起监控
        /// </summary>
        private System.Threading.Timer? suspendTime { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        public DistributedDbComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public DistributedDbComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

        /// <summary>
        /// 初始化
        /// </summary>
        public override void Initial()
        {
            try
            {
                base.Initial();

                // 组件配置
                if (Body is not null && Body.ComponentSetting is not null)
                {
                    // 关联DB组件
                    ComponentSetting? setting = GetComponentSetting("DBComponent");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        // 实例化数据库组件集合
                        Database = new ConcurrentDictionary<string, DbComponent>();

                        foreach (string item in setting.Body!.Value.Split(';'))
                        {
                            if (Line!.Component.ContainsKey(item))
                            {
                                Database.TryAdd(item, (DbComponent)Line!.Component[item]);
                            }
                        }
                    }

                    // 数据库组件(汇聚缓存)
                    setting = GetComponentSetting("Converge");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        if (Line!.Component.ContainsKey(setting.Body!.Value))
                        {
                            Converge = Line!.Component[setting.Body!.Value] as DbComponent;
                        }
                    }

                    // 标识字段
                    setting = GetComponentSetting("Guid");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        GUID = setting.Body!.Value;
                    }

                    // 时间戳字段
                    setting = GetComponentSetting("Timestamp");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        TIMESTAMP = setting.Body!.Value;
                    }

                    // 时钟频率
                    setting = GetComponentSetting("Interval");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Timer.Interval = double.Parse(setting.Body!.Value);
                    }

                    // 汇聚表
                    setting = GetComponentSetting("ConvergeTable");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        CONVERGE_TABLE = setting.Body!.Value;
                    }

                    // TDENGINE汇聚表TAGS标签
                    setting = GetComponentSetting("TDengineTags");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        TDENGINE_TAGS = setting.Body!.Value;
                    }
                }
            }
            catch
            {
                // 状态
                State = "初始化异常";
                throw;
            }
        }

        /// <summary>
        /// 启动
        /// </summary>
        public override void Start()
        {
            if (IsActived) return;
            base.Start();

            if (Converge != null && !Converge.IsActived)
            {
                Converge.Initial();
                Converge.Start();

                if (Converge.DbType == SqlSugar.DbType.MySql)
                {
                    _ = Converge.Execute(["SET GLOBAL local_infile=1"]);
                }
            }
        }

        /// <summary>
        /// 挂起
        /// </summary>
        public override void Suspend()
        {
            // 活动状态
            if (Body != null && IsActived && Suspending == 0)
            {
                // 状态
                State = "挂起中";
                Log?.Info($"{(WorkUnit == null ? "公共" : "")}组件: {Body.Name}[{Body.Component}] {State}");
                Suspending = 1;

                // 防止多次执行
                bool isRemoving = false;

                // 等待所有执行的任务都结束后挂起
                suspendTime = new System.Threading.Timer((state) =>
                {
                    if (!isRunning && !WorkUnits.Values.Any(x => x.Suspending == 1))
                    {
                        Timer.Stop();

                        // 删除缓存数据(不能在Stop中处理，数据库组件可能已经被停止)
                        if (Cache.Any() && !isRemoving)
                        {
                            // 防止多次触发
                            isRemoving = true;

                            if (Converge!.DbType == SqlSugar.DbType.TDengine)
                            {
                                foreach (string key in Cache.Keys)
                                {
                                    _ = Converge.Execute([$"DROP TABLE IF EXISTS `{key}`"]);
                                }
                            }
                            else
                            {
                                foreach (string key in Cache.Keys)
                                {
                                    (_, string entity, _) = ((DateTime, string, object))Cache[key];
                                    _ = Converge.Delete(entity, [$"{GUID} = '{key}'"]);
                                }
                            }

                            // 初始化缓存数据
                            Cache = new ConcurrentDictionary<string, object>();
                        }

                        suspendTime!.Dispose();
                        Suspending = 2;
                        State = "挂起";
                        Log?.Info($"{(WorkUnit == null ? "公共" : "")}组件: {Body.Name}[{Body.Component}] {State}");
                    }
                }, null, dueTime: 0, period: 1000);
            }
        }

        /// <summary>
        /// 重置
        /// </summary>
        public override void Reset()
        {
            base.Reset();
            Initial();
        }

        /// <summary>
        /// 定时器
        /// </summary>
        /// <param name="sender">对象</param>
        /// <param name="e">事件</param>
        private void Timer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            Timer.Stop();

            if (Cache.Any())
            {
                // 开始
                isRunning = true;

                DateTime timeout = DateTime.Now.AddMilliseconds(SessionTimeOut * -1);
                List<string> listRemove = new List<string>();

                // 获取超出期限范围的数据
                foreach (string key in Cache.Keys)
                {
                    // 取得时间戳
                    (DateTime timestamp, string entity, _) = ((DateTime, string, object))Cache[key];

                    // 判断是否超出期限范围
                    if (timestamp < timeout)
                    {
                        listRemove.Add(key);
                    }

                    // 删除超出期限范围的云聚层缓存数据
                    if (Converge!.DbType == SqlSugar.DbType.TDengine)
                    {
                        _ = Converge.Execute([$"DROP TABLE IF EXISTS `{key}`"]);
                    }
                    else
                    {
                        _ = Converge.Delete(entity, [$"{TIMESTAMP} < '{timeout}'"]);
                    }
                }
                // 删除缓存信息
                foreach (string item in listRemove)
                {
                    _ = Cache.TryRemove(item, out _);
                }

                // 结束
                isRunning = false;
            }

            if (Cache.Any() && Suspending == 0)
            {
                Timer.Start();
            }
        }

        /// <summary>
        /// 取得表的件数
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="db">库</param>
        /// <returns>件数</returns>
        public virtual int GetCount(string entity, string? where = null, string? db = null)
        {
            int result = 0;

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    ConcurrentDictionary<string, int> dict = new ConcurrentDictionary<string, int>();

                    Parallel.ForEach(Database.Keys, key =>
                    {
                        dict[key] = Database[key].GetCount(entity, where);
                    });
                    result = dict.Sum(x => x.Value);
                }
                else
                {
                    result = Database[db].GetCount(entity, where);
                }
            }

            return result;
        }
        public virtual async Task<int> GetCountAsync(string entity, string? where = null, string? db = null)
            => await Task.Run(() => GetCount(entity, where, db)).ConfigureAwait(false);

        /// <summary>
        /// 分页获取数据
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="page">页数</param>
        /// <param name="size">每页记录数</param>
        /// <param name="nextPageLink">下一页指针</param>
        /// <param name="db">库</param>
        /// <returns>(总件数，记录, 下一页指针)</returns>
        public virtual (int, List<object>?, string?) GetPage(string entity, string? where = null, string? orderby = null, int page = 1, int size = 100, string? nextPageLink = null, string? db = null)
        {
            // 总件数
            int total = 0;
            // 返回结果
            List<object>? result = null;

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    if (string.IsNullOrEmpty(nextPageLink))
                    {
                        DateTime now = DateTime.Now;
                        nextPageLink = Guid.NewGuid().ToString();

                        StringBuilder query = new StringBuilder();
                        // 标识
                        query.Append($"select '{nextPageLink}' as {GUID},");
                        // 时间戳
                        query.Append($"  '{now.ToString($"yyyy-MM-dd HH:mm:ss")}' as {TIMESTAMP},");
                        // 其余项
                        query.Append($"  {entity}.*");
                        query.Append($" from {entity}");
                        query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");

                        if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                        {
                            // 汇聚缓存
                            SqlSugarClient client = Converge!.Client;
                            foreach (string item in Database.Keys)
                            {
                                DataTable data = Database[item].Client.Ado.GetDataTable(query.ToString());

                                if (data.Rows.Count > 0)
                                {
                                    List<DbColumnInfo> column = client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                    client.Aop.OnExecutingChangeSql = OnQuestDBChangeSql;

                                    if (data.Rows.Count == 1)
                                    {
                                        _ = client.Ado.ExecuteCommand(ConverToQuestDBInsert($"`{CONVERGE_TABLE}.{entity}`", data, column));
                                    }
                                    else
                                    {
                                        _ = client.Insertable(ConverToQuestDBRecords(data, column)).AS($"{CONVERGE_TABLE}.{entity}").ExecuteCommand();
                                    }
                                }
                            }
                        }
                        else
                        {
                            Parallel.ForEach(Database.Keys, item =>
                            {
                                DataTable data = Database[item].Client.Ado.GetDataTable(query.ToString());

                                if (data.Rows.Count > 0)
                                {
                                    SqlSugarClient client = Converge!.Client;
                                    if (Converge!.DbType == SqlSugar.DbType.TDengine)
                                    {
                                        client.Aop.OnExecutingChangeSql = OnTDengineBulkCopyChangeSql;
                                        _ = client.Ado.ExecuteCommand($"CREATE TABLE IF NOT EXISTS `{nextPageLink}` USING {CONVERGE_TABLE}(`{TDENGINE_TAGS}`, `{GUID}`) TAGS ('{entity}', '{nextPageLink}')");
                                        _ = client.Fastest<object>().AS(nextPageLink).BulkCopy(data);
                                    }
                                    // WAL会导致延迟，getPageConverge时不能获取最新数据，关闭WAL不能使用并发处理
                                    //else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                                    //{
                                    //    List<DbColumnInfo> column = client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                    //    client.Aop.OnExecutingChangeSql = OnQuestDBChangeSql;
                                    //    _ = client.Insertable(ConverToQuestDBRecords(data, column)).AS($"{CONVERGE_TABLE}.{entity}").ExecuteCommand();
                                    //}
                                    else
                                    {
                                        // bug: mysql bit型 0被存成1了，解决: bit(1) -> tinyint(1)
                                        _ = client.Fastest<object>().AS(entity).BulkCopy(data);
                                    }
                                }
                            });
                        }

                        // 缓存信息
                        object info = (orderby, page + 1, size);
                        Cache.TryAdd(nextPageLink, (DateTime.Now, entity, info));
                    }
                    else if (Cache.ContainsKey(nextPageLink))
                    {
                        (DateTime timestamp, entity, object info) = ((DateTime, string, object))Cache[nextPageLink];
                        (orderby, page, size) = ((string?, int, int))info;
                        info = (orderby, page + 1, size);
                        Cache[nextPageLink] = (timestamp, entity, info);
                    }
                    else
                    {
                        nextPageLink = null;
                    }

                    if (!string.IsNullOrEmpty(nextPageLink))
                    {
                        if (Converge!.DbType == SqlSugar.DbType.TDengine)
                        {
                            result = getPageConverge(nextPageLink, null, orderby, page, size, [GUID, TIMESTAMP], ref total);

                            if (result == null || !result.Any() || result.Count < size)
                            {
                                // 删除缓存信息
                                _ = Cache.TryRemove(nextPageLink, out _);
                                _ = Converge.Execute([$"DROP TABLE IF EXISTS `{nextPageLink}`"]);
                                nextPageLink = null;
                            }
                        }
                        else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                        {
                            result = getPageConverge($"`{CONVERGE_TABLE}.{entity}`", $"{GUID} = '{nextPageLink}'", orderby, page, size, [GUID, TIMESTAMP], ref total);

                            if (result == null || !result.Any() || result.Count < size)
                            {
                                // 删除缓存信息
                                _ = Cache.TryRemove(nextPageLink, out _);
                                // QuestDB利用TTL清除记录，不另行删除
                                nextPageLink = null;
                            }
                        }
                        else
                        {
                            result = getPageConverge(entity, $"{GUID} = '{nextPageLink}'", orderby, page, size, [GUID, TIMESTAMP], ref total);

                            if (result == null || !result.Any() || result.Count < size)
                            {
                                // 删除缓存信息
                                _ = Cache.TryRemove(nextPageLink, out _);
                                _ = Converge.Delete(entity, [$"{GUID} = '{nextPageLink}'"]);
                                nextPageLink = null;
                            }
                        }
                    }

                    if (Timer.Enabled)
                    {
                        if (!Cache.Any())
                        {
                            // 停止
                            Timer.Enabled = false;
                            Timer.Elapsed -= Timer_Elapsed;
                        }
                    }
                    else if (Cache.Any())
                    {
                        // 启动
                        Timer.Elapsed += Timer_Elapsed;
                        Timer.Enabled = true;
                    }
                }
                else
                {
                    (total, result) = Database[db].GetPage(entity, where, orderby, page, size);
                }   
            }
            return (total, result, nextPageLink);
        }
        public virtual async Task<(int, List<object>?, string?)> GetPageAsync(string entity, string? where = null, string? orderby = null, int page = 1, int size = 100, string? nextPageLink = null, string? db = null)
        {
            // 总件数
            int total = 0;
            // 返回结果
            List<object>? result = null;

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    if (string.IsNullOrEmpty(nextPageLink))
                    {
                        DateTime now = DateTime.Now;
                        nextPageLink = Guid.NewGuid().ToString();

                        StringBuilder query = new StringBuilder();
                        // 标识
                        query.Append($"select '{nextPageLink}' as {GUID},");
                        // 时间戳
                        query.Append($"  '{now.ToString($"yyyy-MM-dd HH:mm:ss")}' as {TIMESTAMP},");
                        // 其余项
                        query.Append($"  {entity}.*");
                        query.Append($" from {entity}");
                        query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");

                        if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                        {
                            // 汇聚缓存
                            SqlSugarClient client = Converge!.Client;
                            foreach (string item in Database.Keys)
                            {
                                DataTable data = Database[item].Client.Ado.GetDataTable(query.ToString());

                                if (data.Rows.Count > 0)
                                {
                                    List<DbColumnInfo> column = client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                    client.Aop.OnExecutingChangeSql = OnQuestDBChangeSql;

                                    if (data.Rows.Count == 1)
                                    {
                                        await client.Ado.ExecuteCommandAsync(ConverToQuestDBInsert($"`{CONVERGE_TABLE}.{entity}`", data, column)).ConfigureAwait(false);
                                    }
                                    else
                                    {
                                        await client.Insertable(ConverToQuestDBRecords(data, column)).AS($"{CONVERGE_TABLE}.{entity}").ExecuteCommandAsync().ConfigureAwait(false);
                                    }
                                }
                            }
                        }
                        else
                        {
                            // 汇聚缓存
                            await Parallel.ForEachAsync(Database.Keys, async (item, _) =>
                            {
                                DataTable data = await Database[item].Client.Ado.GetDataTableAsync(query.ToString()).ConfigureAwait(false);

                                if (data.Rows.Count > 0)
                                {
                                    SqlSugarClient client = Converge!.Client;
                                    if (Converge!.DbType == SqlSugar.DbType.TDengine)
                                    {
                                        client.Aop.OnExecutingChangeSql = OnTDengineBulkCopyChangeSql;
                                        await client.Ado.ExecuteCommandAsync($"CREATE TABLE IF NOT EXISTS `{nextPageLink}` USING {CONVERGE_TABLE}(`{TDENGINE_TAGS}`, `{GUID}`) TAGS ('{entity}', '{nextPageLink}')").ConfigureAwait(false);
                                        await client.Fastest<object>().AS(nextPageLink).BulkCopyAsync(data).ConfigureAwait(false);
                                    }
                                    // WAL会导致延迟，getPageConverge时不能获取数据，关闭WAL不能使用并发处理
                                    //else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                                    //{
                                    //    List<DbColumnInfo> column = client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                    //    client.Aop.OnExecutingChangeSql = OnQuestDBChangeSql;
                                    //    await client.Insertable(ConverToQuestDBRecords(data, column)).AS($"{CONVERGE_TABLE}.{entity}").ExecuteCommandAsync().ConfigureAwait(false);
                                    //}
                                    else
                                    {
                                        // bug: mysql bit型 0被存成1了，解决: bit(1) -> tinyint(1)
                                        await client.Fastest<object>().AS(entity).BulkCopyAsync(data).ConfigureAwait(false);
                                    }
                                }
                            }).ConfigureAwait(false);
                        }

                        // 缓存信息
                        object info = (orderby, page + 1, size);
                        Cache.TryAdd(nextPageLink, (DateTime.Now, entity, info));
                    }
                    else if (Cache.ContainsKey(nextPageLink))
                    {
                        (DateTime timestamp, entity, object info) = ((DateTime, string, object))Cache[nextPageLink];
                        (orderby, page, size) = ((string?, int, int))info;
                        info = (orderby, page + 1, size);
                        Cache[nextPageLink] = (timestamp, entity, info);
                    }
                    else
                    {
                        nextPageLink = null;
                    }

                    if (!string.IsNullOrEmpty(nextPageLink))
                    {
                        if (Converge!.DbType == SqlSugar.DbType.TDengine)
                        {
                            result = await Task.Run(() => getPageConverge(nextPageLink, null, orderby, page, size, [GUID, TIMESTAMP], ref total)).ConfigureAwait(false);

                            if (result == null || !result.Any() || result.Count < size)
                            {
                                // 删除缓存信息
                                _ = Cache.TryRemove(nextPageLink, out _);
                                _ = Converge.ExecuteAsync([$"DROP TABLE IF EXISTS `{nextPageLink}`"]);
                                nextPageLink = null;
                            }
                        }
                        else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                        {
                            result = await Task.Run(() => getPageConverge($"`{CONVERGE_TABLE}.{entity}`", $"{GUID} = '{nextPageLink}'", orderby, page, size, [GUID, TIMESTAMP], ref total)).ConfigureAwait(false);

                            if (result == null || !result.Any() || result.Count < size)
                            {
                                // 删除缓存信息
                                _ = Cache.TryRemove(nextPageLink, out _);
                                // QuestDB利用TTL清除记录，不另行删除
                                nextPageLink = null;
                            }
                        }
                        else
                        {
                            result = await Task.Run(() => getPageConverge(entity, $"{GUID} = '{nextPageLink}'", orderby, page, size, [GUID, TIMESTAMP], ref total)).ConfigureAwait(false);

                            if (result == null || !result.Any() || result.Count < size)
                            {
                                // 删除缓存信息
                                _ = Cache.TryRemove(nextPageLink, out _);
                                _ = Converge.DeleteAsync(entity, [$"{GUID} = '{nextPageLink}'"]);
                                nextPageLink = null;
                            }
                        }
                    }

                    if (Timer.Enabled)
                    {
                        if (!Cache.Any())
                        {
                            // 停止
                            Timer.Enabled = false;
                            Timer.Elapsed -= Timer_Elapsed;
                        }
                    }
                    else if (Cache.Any())
                    {
                        // 启动
                        Timer.Elapsed += Timer_Elapsed;
                        Timer.Enabled = true;
                    }
                }
                else
                {
                    (total, result) = await Database[db].GetPageAsync(entity, where, orderby, page, size).ConfigureAwait(false);
                }
            }
            return (total, result, nextPageLink);
        }

        /// <summary>
        /// 获取数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="top">跳过件数</param>
        /// <param name="lines">每页记录数</param>
        /// <param name="orderby">排序</param>
        /// <param name="nextPageLink">下一页指针</param>
        /// <param name="isCache">是否缓存</param>
        /// <param name="db">库</param>
        /// <returns>(总件数，页数，记录, 下一页指针)</returns>
        public virtual (int, int, List<object>?, string?) Get(string entity, string? where = null, int top = 0, int lines = 999, string? orderby = null, string? nextPageLink = null, bool isCache = true, string? db = null)
        {
            // 返回结果
            List<object>? result = null;
            int total = 0;
            int page = 0;

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    if (string.IsNullOrEmpty(nextPageLink))
                    {
                        DateTime now = DateTime.Now;
                        nextPageLink = Guid.NewGuid().ToString();

                        StringBuilder query = new StringBuilder();
                        // 标识
                        query.Append($"select '{nextPageLink}' as {GUID},");
                        // 时间戳
                        query.Append($"  '{now.ToString($"yyyy-MM-dd HH:mm:ss")}' as {TIMESTAMP},");
                        // 其余项
                        query.Append($"  {entity}.*");
                        query.Append($" from {entity}");
                        query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");

                        ConcurrentDictionary<string, int> count = new ConcurrentDictionary<string, int>();

                        if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                        {
                            // 汇聚缓存
                            SqlSugarClient client = Converge!.Client;
                            foreach (string item in Database.Keys)
                            {
                                DataTable data = Database[item].Client.Ado.GetDataTable(query.ToString());

                                if (data.Rows.Count > 0)
                                {
                                    List<DbColumnInfo> column = client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                    client.Aop.OnExecutingChangeSql = OnQuestDBChangeSql;

                                    if (data.Rows.Count == 1)
                                    {
                                        count[item] = client.Ado.ExecuteCommand(ConverToQuestDBInsert($"`{CONVERGE_TABLE}.{entity}`", data, column));
                                    }
                                    else
                                    {
                                        count[item] = client.Insertable(ConverToQuestDBRecords(data, column)).AS($"{CONVERGE_TABLE}.{entity}").ExecuteCommand();
                                    }
                                }
                            }
                        }
                        else
                        {
                            // 汇聚缓存
                            Parallel.ForEach(Database.Keys, item =>
                            {
                                DataTable data = Database[item].Client.Ado.GetDataTable(query.ToString());

                                if (data.Rows.Count > 0)
                                {
                                    SqlSugarClient client = Converge!.Client;
                                    if (Converge!.DbType == SqlSugar.DbType.TDengine)
                                    {
                                        client.Aop.OnExecutingChangeSql = OnTDengineBulkCopyChangeSql;
                                        _ = client.Ado.ExecuteCommand($"CREATE TABLE IF NOT EXISTS `{nextPageLink}` USING {CONVERGE_TABLE}(`{TDENGINE_TAGS}`, `{GUID}`) TAGS ('{entity}', '{nextPageLink}')");
                                        count[item] = client.Fastest<object>().AS(nextPageLink).BulkCopy(data);
                                    }
                                    // WAL会导致延迟，selectConverge不能获取最新数据，关闭WAL不能使用并发处理
                                    //else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                                    //{
                                    //    List<DbColumnInfo> column = client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                    //    client.Aop.OnExecutingChangeSql = OnQuestDBChangeSql;
                                    //    count[item] = client.Insertable(ConverToQuestDBRecords(data, column)).AS($"{CONVERGE_TABLE}.{entity}").ExecuteCommand();
                                    //}
                                    else
                                    {
                                        // bug: mysql bit型 0被存成1了，解决: bit(1) -> tinyint(1)
                                        count[item] = client.Fastest<object>().AS(entity).BulkCopy(data);
                                    }
                                }
                            });
                        }

                        // 计算总件数
                        total = count.Sum(c => c.Value);
                        if (total <= top)
                        {
                            total = 0;
                        }
                        // 缓存信息
                        object info = (orderby, top, page + 1, lines, total);
                        Cache.TryAdd(nextPageLink, (DateTime.Now, entity, info));
                    }
                    else if (Cache.ContainsKey(nextPageLink))
                    {
                        (DateTime timestamp, entity, object info) = ((DateTime, string, object))Cache[nextPageLink];
                        (orderby, top, page, lines, total) = ((string ?, int, int, int, int))info;
                        info = (orderby, top, page + 1, lines, total);
                        Cache[nextPageLink] = (timestamp, entity, info);
                    }
                    else
                    {
                        nextPageLink = null;
                    }

                    if (total > 0 && !string.IsNullOrEmpty(nextPageLink))
                    {
                        if (Converge!.DbType == SqlSugar.DbType.TDengine)
                        {
                            result = selectConverge(nextPageLink, null, orderby, top + lines * page, lines, [GUID, TIMESTAMP]);

                            if (result == null || !result.Any() || result.Count < lines)
                            {
                                // 删除缓存信息
                                _ = Cache.TryRemove(nextPageLink, out _);
                                _ = Converge.Execute([$"DROP TABLE IF EXISTS `{nextPageLink}`"]);
                                nextPageLink = null;
                            }
                        }
                        else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                        {
                            result = selectConverge($"`{CONVERGE_TABLE}.{entity}`", $"{GUID} = '{nextPageLink}'", orderby, top + lines * page, lines, [GUID, TIMESTAMP]);

                            if (result == null || !result.Any() || result.Count < lines)
                            {
                                // 删除缓存信息
                                _ = Cache.TryRemove(nextPageLink, out _);
                                // QuestDB利用TTL清除记录，不另行删除
                                nextPageLink = null;
                            }
                        }
                        else
                        {
                            result = selectConverge(entity, $"{GUID} = '{nextPageLink}'", orderby, top + lines * page, lines, [GUID, TIMESTAMP]);

                            if (result == null || !result.Any() || result.Count < lines)
                            {
                                // 删除缓存信息
                                _ = Cache.TryRemove(nextPageLink, out _);
                                _ = Converge.Delete(entity, [$"{GUID} = '{nextPageLink}'"]);
                                nextPageLink = null;
                            }
                        }
                    }

                    if (Timer.Enabled)
                    {
                        if (!Cache.Any())
                        {
                            // 停止
                            Timer.Enabled = false;
                            Timer.Elapsed -= Timer_Elapsed;
                        }
                    }
                    else if (Cache.Any())
                    {
                        // 启动
                        Timer.Elapsed += Timer_Elapsed;
                        Timer.Enabled = true;
                    }
                }
                else
                {
                    (total, page, result, nextPageLink) = Database[db].Get(entity, where, top, lines, orderby, nextPageLink, isCache);
                }
            }
            return (total, page + 1, result, nextPageLink);
        }
        public virtual async Task<(int, int, List<object>?, string?)> GetAsync(string entity, string? where = null, int top = 0, int lines = 999, string? orderby = null, string? nextPageLink = null, bool isCache = true, string? db = null)
        {
            {
                // 返回结果
                List<object>? result = null;
                int total = 0;
                int page = 0;

                if (Database != null && Database.Any())
                {
                    if (string.IsNullOrEmpty(db))
                    {
                        if (string.IsNullOrEmpty(nextPageLink))
                        {
                            DateTime now = DateTime.Now;
                            nextPageLink = Guid.NewGuid().ToString();

                            StringBuilder query = new StringBuilder();
                            // 标识
                            query.Append($"select '{nextPageLink}' as {GUID},");
                            // 时间戳
                            query.Append($"  '{now.ToString($"yyyy-MM-dd HH:mm:ss")}' as {TIMESTAMP},");
                            // 其余项
                            query.Append($"  {entity}.*");
                            query.Append($" from {entity}");
                            query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");

                            ConcurrentDictionary<string, int> count = new ConcurrentDictionary<string, int>();

                            if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                            {
                                // 汇聚缓存
                                SqlSugarClient client = Converge!.Client;
                                foreach (string item in Database.Keys)
                                {
                                    DataTable data = Database[item].Client.Ado.GetDataTable(query.ToString());

                                    if (data.Rows.Count > 0)
                                    {
                                        List<DbColumnInfo> column = client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                        client.Aop.OnExecutingChangeSql = OnQuestDBChangeSql;

                                        if (data.Rows.Count == 1)
                                        {
                                            count[item] = await client.Ado.ExecuteCommandAsync(ConverToQuestDBInsert($"`{CONVERGE_TABLE}.{entity}`", data, column)).ConfigureAwait(false);
                                        }
                                        else
                                        {
                                            count[item] = await client.Insertable(ConverToQuestDBRecords(data, column)).AS($"{CONVERGE_TABLE}.{entity}").ExecuteCommandAsync().ConfigureAwait(false);
                                        }
                                    }
                                }
                            }
                            else
                            {
                                // 汇聚缓存
                                await Parallel.ForEachAsync(Database.Keys, async (item, _) =>
                                {
                                    DataTable data = await Database[item].Client.Ado.GetDataTableAsync(query.ToString()).ConfigureAwait(false);

                                    if (data.Rows.Count > 0)
                                    {
                                        SqlSugarClient client = Converge!.Client;
                                        if (Converge!.DbType == SqlSugar.DbType.TDengine)
                                        {
                                            client.Aop.OnExecutingChangeSql = OnTDengineBulkCopyChangeSql;
                                            await client.Ado.ExecuteCommandAsync($"CREATE TABLE IF NOT EXISTS `{nextPageLink}` USING {CONVERGE_TABLE}(`{TDENGINE_TAGS}`, `{GUID}`) TAGS ('{entity}', '{nextPageLink}')").ConfigureAwait(false);
                                            count[item] = await client.Fastest<object>().AS(nextPageLink).BulkCopyAsync(data).ConfigureAwait(false);
                                        }
                                        // WAL会导致延迟，selectConverge不能获取最新数据，关闭WAL不能使用并发处理
                                        //else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                                        //{
                                        //    List<DbColumnInfo> column = client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                        //    client.Aop.OnExecutingChangeSql = OnQuestDBChangeSql;
                                        //    count[item] = await client.Insertable(ConverToQuestDBRecords(data, column)).AS($"{CONVERGE_TABLE}.{entity}").ExecuteCommandAsync().ConfigureAwait(false);
                                        //}
                                        else
                                        {
                                            // bug: mysql bit型 0被存成1了，解决: bit(1) -> tinyint(1)
                                            count[item] = await client.Fastest<object>().AS(entity).BulkCopyAsync(data).ConfigureAwait(false);
                                        }
                                    }
                                }).ConfigureAwait(false);
                            }

                            // 计算总件数
                            total = count.Sum(c => c.Value);
                            if (total <= top)
                            {
                                total = 0;
                            }

                            // 缓存信息
                            object info = (orderby, top, page + 1, lines, total);
                            Cache.TryAdd(nextPageLink, (DateTime.Now, entity, info));
                        }
                        else if (Cache.ContainsKey(nextPageLink))
                        {
                            (DateTime timestamp, entity, object info) = ((DateTime, string, object))Cache[nextPageLink];
                            (orderby, top, page, lines, total) = ((string?, int, int, int, int))info;
                            info = (orderby, top, page + 1, lines, total);
                            Cache[nextPageLink] = (timestamp, entity, info);
                        }
                        else
                        {
                            nextPageLink = null;
                        }

                        if (total > 0 && !string.IsNullOrEmpty(nextPageLink))
                        {
                            if (Converge!.DbType == SqlSugar.DbType.TDengine)
                            {
                                result = await Task.Run(() => selectConverge(nextPageLink, null, orderby, top + lines * page, lines, [GUID, TIMESTAMP])).ConfigureAwait(false);

                                if (result == null || !result.Any() || result.Count < lines)
                                {
                                    // 删除缓存信息
                                    _ = Cache.TryRemove(nextPageLink, out _);
                                    _ = Converge.ExecuteAsync([$"DROP TABLE IF EXISTS `{nextPageLink}`"]);
                                    nextPageLink = null;
                                }
                            }
                            else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                            {
                                result = await Task.Run(() => selectConverge($"`{CONVERGE_TABLE}.{entity}`", $"{GUID} = '{nextPageLink}'", orderby, top + lines * page, lines, [GUID, TIMESTAMP])).ConfigureAwait(false);

                                if (result == null || !result.Any() || result.Count < lines)
                                {
                                    // 删除缓存信息
                                    _ = Cache.TryRemove(nextPageLink, out _);
                                    // QuestDB利用TTL清除记录，不另行删除
                                    nextPageLink = null;
                                }
                            }
                            else
                            {
                                result = await Task.Run(() => selectConverge(entity, $"{GUID} = '{nextPageLink}'", orderby, top + lines * page, lines, [GUID, TIMESTAMP])).ConfigureAwait(false);

                                if (result == null || !result.Any() || result.Count < lines)
                                {
                                    // 删除缓存信息
                                    _ = Cache.TryRemove(nextPageLink, out _);
                                    _ = Converge.DeleteAsync(entity, [$"{GUID} = '{nextPageLink}'"]);
                                    nextPageLink = null;
                                }
                            }
                        }

                        if (Timer.Enabled)
                        {
                            if (!Cache.Any())
                            {
                                // 停止
                                Timer.Enabled = false;
                                Timer.Elapsed -= Timer_Elapsed;
                            }
                        }
                        else if (Cache.Any())
                        {
                            // 启动
                            Timer.Elapsed += Timer_Elapsed;
                            Timer.Enabled = true;
                        }
                    }
                    else
                    {
                        (total, page, result, nextPageLink) = await Database[db].GetAsync(entity, where, top, lines, orderby, nextPageLink, isCache).ConfigureAwait(false);
                    }
                }
                return (total, page + 1, result, nextPageLink);
            }
        }

        /// <summary>
        /// 获取数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="db">库</param>
        /// <returns>记录</returns>
        public virtual List<object> GetRecode(string entity, string? where = null, string? orderby = null, string? db = null)
        {
            // 返回结果
            List<object> result = [];

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    DateTime now = DateTime.Now;
                    string nextPageLink = Guid.NewGuid().ToString();

                    StringBuilder query = new StringBuilder();
                    // 标识
                    query.Append($"select '{nextPageLink}' as {GUID},");
                    // 时间戳
                    query.Append($"  '{now.ToString($"yyyy-MM-dd HH:mm:ss")}' as {TIMESTAMP},");
                    // 其余项
                    query.Append($"  {entity}.*");
                    query.Append($" from {entity}");
                    query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");

                    if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                    {
                        // 汇聚缓存
                        SqlSugarClient client = Converge!.Client;
                        foreach (string item in Database.Keys)
                        {
                            DataTable data = Database[item].Client.Ado.GetDataTable(query.ToString());

                            if (data.Rows.Count > 0)
                            {
                                List<DbColumnInfo> column = client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                client.Aop.OnExecutingChangeSql = OnQuestDBChangeSql;

                                if (data.Rows.Count == 1)
                                {
                                    _ = client.Ado.ExecuteCommand(ConverToQuestDBInsert($"`{CONVERGE_TABLE}.{entity}`", data, column));
                                }
                                else
                                {
                                    _ = client.Insertable(ConverToQuestDBRecords(data, column)).AS($"{CONVERGE_TABLE}.{entity}").ExecuteCommand();
                                }
                            }
                        }
                    }
                    else
                    {
                        // 汇聚缓存
                        Parallel.ForEach(Database.Keys, item =>
                        {
                            DataTable data = Database[item].Client.Ado.GetDataTable(query.ToString());

                            if (data.Rows.Count > 0)
                            {
                                SqlSugarClient client = Converge!.Client;
                                if (Converge!.DbType == SqlSugar.DbType.TDengine)
                                {
                                    client.Aop.OnExecutingChangeSql = OnTDengineBulkCopyChangeSql;
                                    _ = client.Ado.ExecuteCommand($"CREATE TABLE IF NOT EXISTS `{nextPageLink}` USING {CONVERGE_TABLE}(`{TDENGINE_TAGS}`, `{GUID}`) TAGS ('{entity}', '{nextPageLink}')");
                                    _ = client.Fastest<object>().AS(nextPageLink).BulkCopy(data);
                                }
                                // WAL会导致延迟，selectConverge不能获取最新数据，关闭WAL不能使用并发处理
                                //else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                                //{
                                //    List<DbColumnInfo> column = client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                //    client.Aop.OnExecutingChangeSql = OnQuestDBChangeSql;
                                //    _ = client.Insertable(ConverToQuestDBRecords(data, column)).AS($"{CONVERGE_TABLE}.{entity}").ExecuteCommand();
                                //}
                                else
                                {
                                    // bug: mysql bit型 0被存成1了，解决: bit(1) -> tinyint(1)
                                    _ = client.Fastest<object>().AS(entity).BulkCopy(data);
                                }
                            }
                        });
                    }

                    if (Converge!.DbType == SqlSugar.DbType.TDengine)
                    {
                        // 获取缓存信息
                        result = selectConverge(nextPageLink, null, orderby, null, null, [GUID, TIMESTAMP]);
                        // 删除缓存信息
                        _ = Converge.Execute([$"DROP TABLE IF EXISTS `{nextPageLink}`"]);
                    }
                    else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                    {
                        // 获取缓存信息
                        result = selectConverge($"`{CONVERGE_TABLE}.{entity}`", $"{GUID} = '{nextPageLink}'", orderby, null, null, [GUID, TIMESTAMP]);
                        // QuestDB利用TTL清除记录，不另行删除
                    }
                    else
                    {
                        // 获取缓存信息
                        result = selectConverge(entity, $"{GUID} = '{nextPageLink}'", orderby, null, null, [GUID, TIMESTAMP]);
                        // 删除缓存信息
                        _ = Converge.Delete(entity, [$"{GUID} = '{nextPageLink}'"]);
                    }
                }
                else
                {
                    result = Database[db].GetRecode(entity, where, orderby);
                }
            }

            return result;
        }
        public virtual async Task<List<object>> GetRecodeAsync(string entity, string? where = null, string? orderby = null, string? db = null)
        {
            // 返回结果
            List<object> result = [];
            DateTime now = DateTime.Now;
            string nextPageLink = Guid.NewGuid().ToString();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    StringBuilder query = new StringBuilder();
                    // 标识
                    query.Append($"select '{nextPageLink}' as {GUID},");
                    // 时间戳
                    query.Append($"  '{now.ToString($"yyyy-MM-dd HH:mm:ss")}' as {TIMESTAMP},");
                    // 其余项
                    query.Append($"  {entity}.*");
                    query.Append($" from {entity}");
                    query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");

                    if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                    {
                        // 汇聚缓存
                        SqlSugarClient client = Converge!.Client;
                        foreach (string item in Database.Keys)
                        {
                            DataTable data = Database[item].Client.Ado.GetDataTable(query.ToString());

                            if (data.Rows.Count > 0)
                            {
                                List<DbColumnInfo> column = client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                client.Aop.OnExecutingChangeSql = OnQuestDBChangeSql;

                                if (data.Rows.Count == 1)
                                {
                                    await client.Ado.ExecuteCommandAsync(ConverToQuestDBInsert($"`{CONVERGE_TABLE}.{entity}`", data, column)).ConfigureAwait(false);
                                }
                                else
                                {
                                    await client.Insertable(ConverToQuestDBRecords(data, column)).AS($"{CONVERGE_TABLE}.{entity}").ExecuteCommandAsync().ConfigureAwait(false);
                                }
                            }
                        }
                    }
                    else
                    {
                        // 汇聚缓存
                        await Parallel.ForEachAsync(Database.Keys, async (item, _) =>
                        {
                            DataTable data = await Database[item].Client.Ado.GetDataTableAsync(query.ToString()).ConfigureAwait(false);

                            if (data.Rows.Count > 0)
                            {
                                SqlSugarClient client = Converge!.Client;
                                if (Converge!.DbType == SqlSugar.DbType.TDengine)
                                {
                                    client.Aop.OnExecutingChangeSql = OnTDengineBulkCopyChangeSql;
                                    await client.Ado.ExecuteCommandAsync($"CREATE TABLE IF NOT EXISTS `{nextPageLink}` USING {CONVERGE_TABLE}(`{TDENGINE_TAGS}`, `{GUID}`) TAGS ('{entity}', '{nextPageLink}')").ConfigureAwait(false);
                                    await client.Fastest<object>().AS(nextPageLink).BulkCopyAsync(data).ConfigureAwait(false);
                                }
                                // WAL会导致延迟，selectConverge不能获取最新数据，关闭WAL不能使用并发处理
                                //else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                                //{
                                //    List<DbColumnInfo> column = client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                //    client.Aop.OnExecutingChangeSql = OnQuestDBChangeSql;
                                //    await client.Insertable(ConverToQuestDBRecords(data, column)).AS($"{CONVERGE_TABLE}.{entity}").ExecuteCommandAsync().ConfigureAwait(false);
                                //}
                                else
                                {
                                    // bug: mysql bit型 0被存成1了，解决: bit(1) -> tinyint(1)
                                    await client.Fastest<object>().AS(entity).BulkCopyAsync(data).ConfigureAwait(false);
                                }
                            }
                        }).ConfigureAwait(false);
                    }

                    if (Converge!.DbType == SqlSugar.DbType.TDengine)
                    {
                        // 获取缓存信息
                        result = await Task.Run(() => selectConverge(nextPageLink, null, orderby, null, null, [GUID, TIMESTAMP])).ConfigureAwait(false);
                        // 删除缓存信息
                        _ = Converge.ExecuteAsync([$"DROP TABLE IF EXISTS `{nextPageLink}`"]);
                    }
                    else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                    {
                        // 获取缓存信息
                        result = await Task.Run(() => selectConverge(nextPageLink, null, orderby, null, null, [GUID, TIMESTAMP])).ConfigureAwait(false);
                        // QuestDB利用TTL清除记录，不另行删除
                    }
                    else
                    {
                        // 获取缓存信息
                        result = await Task.Run(() => selectConverge(entity, $"{GUID} = '{nextPageLink}'", orderby, null, null, [GUID, TIMESTAMP])).ConfigureAwait(false);
                        // 删除缓存信息
                        _ = Converge.DeleteAsync(entity, [$"{GUID} = '{nextPageLink}'"]);
                    }
                }
                else
                {
                    result = await Database[db].GetRecodeAsync(entity, where, orderby).ConfigureAwait(false); ;
                }
            }

            return result;
        }

        /// <summary>
        /// 获取一条数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="db">库</param>
        /// <returns>记录</returns>
        public virtual object? GetFirst(string entity, string? where = null, string? orderby = null, string? db = null)
        {
            // 返回结果
            object? result = null;

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    DateTime now = DateTime.Now;
                    string nextPageLink = Guid.NewGuid().ToString();

                    if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                    {
                        // 汇聚缓存
                        SqlSugarClient converge = Converge!.Client;
                        List<DbColumnInfo> column = converge.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");

                        foreach (string item in Database.Keys)
                        {
                            SqlSugarClient client = Database[item].Client;

                            if (Database[item].DbType == SqlSugar.DbType.SqlServer)
                            {
                                client.Aop.OnExecutingChangeSql = OnSqlServerChangeSql;
                            }

                            StringBuilder query = new StringBuilder();
                            query.Append($"select * from {entity}");
                            query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");
                            query.Append($" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}");
                            object? data = client.Ado.SqlQuerySingle<object>(query.ToString());

                            if (data != null)
                            {
                                IDictionary<string, object> dict = (IDictionary<string, object>)data;
                                dict[GUID] = nextPageLink;
                                dict[TIMESTAMP] = now;
                                _ = converge.Ado.ExecuteCommand(ConverToQuestDBInsert($"`{CONVERGE_TABLE}.{entity}`", data, column));
                            }
                        }
                    }
                    else
                    {
                        // 汇聚缓存
                        Parallel.ForEach(Database.Keys, item =>
                        {
                            SqlSugarClient client = Database[item].Client;

                            if (Database[item].DbType == SqlSugar.DbType.SqlServer)
                            {
                                client.Aop.OnExecutingChangeSql = OnSqlServerChangeSql;
                            }

                            StringBuilder query = new StringBuilder();
                            query.Append($"select * from {entity}");
                            query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");
                            query.Append($" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}");
                            object? data = client.Ado.SqlQuerySingle<object>(query.ToString());

                            if (data != null)
                            {
                                IDictionary<string, object> dict = (IDictionary<string, object>)data;
                                dict[GUID] = nextPageLink;
                                dict[TIMESTAMP] = now;

                                client = Converge!.Client;
                                if (Converge!.DbType == SqlSugar.DbType.TDengine)
                                {
                                    client.Aop.OnExecutingChangeSql = OnTDengineBulkCopyChangeSql;
                                    _ = client.Ado.ExecuteCommand($"CREATE TABLE IF NOT EXISTS `{nextPageLink}` USING {CONVERGE_TABLE}(`{TDENGINE_TAGS}`, `{GUID}`) TAGS ('{entity}', '{nextPageLink}')");
                                    _ = client.Fastest<object>().AS(nextPageLink).BulkCopy(client.Utilities.DictionaryListToDataTable([new Dictionary<string, object>(dict)]));
                                }
                                // WAL会导致延迟，selectConverge不能获取最新数据，关闭WAL不能使用并发处理
                                //else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                                //{
                                //    List<DbColumnInfo> column = Converge!.Client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                //    _ = client.Ado.ExecuteCommand(ConverToQuestDBInsert($"`{CONVERGE_TABLE}.{entity}`", data, column));
                                //}
                                else
                                {
                                    _ = client.Fastest<object>().AS(entity).BulkCopy(client.Utilities.DictionaryListToDataTable([new Dictionary<string, object>(dict)]));
                                }
                            }
                        });
                    }

                    if (Converge!.DbType == SqlSugar.DbType.TDengine)
                    {
                        // 获取缓存信息
                        result = selectConverge(nextPageLink, null, orderby, null, null, [GUID, TIMESTAMP]).FirstOrDefault();
                        // 删除缓存信息
                        _ = Converge.Execute([$"DROP TABLE IF EXISTS `{nextPageLink}`"]);
                    }
                    else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                    {
                        // 获取缓存信息
                        result = selectConverge($"`{CONVERGE_TABLE}.{entity}`", $"{GUID} = '{nextPageLink}'", orderby, null, null, [GUID, TIMESTAMP]).FirstOrDefault();
                        // QuestDB利用TTL清除记录，不另行删除
                    }
                    else
                    {
                        // 获取缓存信息
                        result = selectConverge(entity, $"{GUID} = '{nextPageLink}'", orderby, null, null, [GUID, TIMESTAMP]).FirstOrDefault();
                        // 删除缓存信息
                        _ = Converge.Delete(entity, [$"{GUID} = '{nextPageLink}'"]);
                    }
                }
                else
                {
                    result = Database[db].GetFirst(entity, where, orderby);
                }
            }

            return result;
        }
        public virtual async Task<object?> GetFirstAsync(string entity, string? where = null, string? orderby = null, string? db = null)
        {
            // 返回结果
            object? result = null;

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    DateTime now = DateTime.Now;
                    string nextPageLink = Guid.NewGuid().ToString();

                    if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                    {
                        // 汇聚缓存
                        SqlSugarClient converge = Converge!.Client;
                        List<DbColumnInfo> column = converge.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");

                        foreach (string item in Database.Keys)
                        {
                            SqlSugarClient client = Database[item].Client;

                            if (Database[item].DbType == SqlSugar.DbType.SqlServer)
                            {
                                client.Aop.OnExecutingChangeSql = OnSqlServerChangeSql;
                            }

                            StringBuilder query = new StringBuilder();
                            query.Append($"select * from {entity}");
                            query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");
                            query.Append($" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}");
                            object? data = await client.Ado.SqlQuerySingleAsync<object>(query.ToString()).ConfigureAwait(false);

                            if (data != null)
                            {
                                IDictionary<string, object> dict = (IDictionary<string, object>)data;
                                dict[GUID] = nextPageLink;
                                dict[TIMESTAMP] = now;
                                await converge.Ado.ExecuteCommandAsync(ConverToQuestDBInsert($"`{CONVERGE_TABLE}.{entity}`", data, column)).ConfigureAwait(false);
                            }
                        }
                    }
                    else
                    {
                        // 汇聚缓存
                        await Parallel.ForEachAsync(Database.Keys, async (item, _) =>
                        {
                            SqlSugarClient client = Database[item].Client;

                            if (Database[item].DbType == SqlSugar.DbType.SqlServer)
                            {
                                client.Aop.OnExecutingChangeSql = OnSqlServerChangeSql;
                            }

                            StringBuilder query = new StringBuilder();
                            query.Append($"select * from {entity}");
                            query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");
                            query.Append($" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}");
                            object? data = await client.Ado.SqlQuerySingleAsync<object>(query.ToString()).ConfigureAwait(false);

                            if (data != null)
                            {
                                IDictionary<string, object> dict = (IDictionary<string, object>)data;
                                dict[GUID] = nextPageLink;
                                dict[TIMESTAMP] = now;

                                client = Converge!.Client;

                                if (Converge!.DbType == SqlSugar.DbType.TDengine)
                                {
                                    client.Aop.OnExecutingChangeSql = OnTDengineBulkCopyChangeSql;
                                    await client.Ado.ExecuteCommandAsync($"CREATE TABLE IF NOT EXISTS `{nextPageLink}` USING {CONVERGE_TABLE}(`{TDENGINE_TAGS}`, `{GUID}`) TAGS ('{entity}', '{nextPageLink}')").ConfigureAwait(false);
                                    await client.Fastest<object>().AS(nextPageLink).BulkCopyAsync(client.Utilities.DictionaryListToDataTable([new Dictionary<string, object>(dict)])).ConfigureAwait(false);
                                }
                                // WAL会导致延迟，selectConverge不能获取最新数据，关闭WAL不能使用并发处理
                                //else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                                //{
                                //    List<DbColumnInfo> column = Converge!.Client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                //    await client.Ado.ExecuteCommandAsync(ConverToQuestDBInsert($"`{CONVERGE_TABLE}.{entity}`", data, column)).ConfigureAwait(false);
                                //}
                                else
                                {
                                    await client.Fastest<object>().AS(entity).BulkCopyAsync(client.Utilities.DictionaryListToDataTable([new Dictionary<string, object>(dict)])).ConfigureAwait(false);
                                }
                            }
                        }).ConfigureAwait(false);
                    }

                    if (Converge!.DbType == SqlSugar.DbType.TDengine)
                    {
                        // 获取缓存信息
                        result = await Task.Run(() => selectConverge(nextPageLink, null, orderby, null, null, [GUID, TIMESTAMP]).FirstOrDefault()).ConfigureAwait(false);
                        // 删除缓存信息
                        _ = Converge.ExecuteAsync([$"DROP TABLE IF EXISTS `{nextPageLink}`"]);
                    }
                    else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                    {
                        // 获取缓存信息
                        result = await Task.Run(() => selectConverge($"`{CONVERGE_TABLE}.{entity}`", $"{GUID} = '{nextPageLink}'", orderby, null, null, [GUID, TIMESTAMP]).FirstOrDefault()).ConfigureAwait(false);
                        // QuestDB利用TTL清除记录，不另行删除
                    }
                    else
                    {
                        // 获取缓存信息
                        result = await Task.Run(() => selectConverge(entity, $"{GUID} = '{nextPageLink}'", orderby, null, null, [GUID, TIMESTAMP]).FirstOrDefault()).ConfigureAwait(false);
                        // 删除缓存信息
                        _ = Converge.DeleteAsync(entity, [$"{GUID} = '{nextPageLink}'"]);
                    }
                }
                else
                {
                    result = await Database[db].GetFirstAsync(entity, where, orderby);
                }
            }

            return result;
        }

        /// <summary>
        /// SQL文检索
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <param name="entity">临时表</param>
        /// <param name="orderby">排序</param>
        /// <param name="top">跳过件数</param>
        /// <param name="lines">每页记录数</param>
        /// <param name="nextPageLink">下一页指针</param>
        /// <param name="isCache">是否缓存</param>
        /// <param name="db">库</param>
        /// <returns>(总件数，页数，记录, 下一页指针)</returns>
        public virtual (int, int, List<object>?, string?) Fetch(string[] sql, string entity, string? orderby = null, int top = 0, int lines = 999, string? nextPageLink = null, bool isCache = true, string? db = null)
        {
            // 返回结果
            List<object>? result = null;
            int total = 0;
            int page = 0;

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    if (string.IsNullOrEmpty(nextPageLink))
                    {
                        DateTime now = DateTime.Now;
                        nextPageLink = Guid.NewGuid().ToString();

                        StringBuilder query = new StringBuilder();
                        // 标识
                        query.Append($"select '{nextPageLink}' as {GUID},");
                        // 时间戳
                        query.Append($"  '{now.ToString($"yyyy-MM-dd HH:mm:ss")}' as {TIMESTAMP},");
                        // 其余项
                        query.Append($"  _t_e_m_p_t_a_b_l_e_.*");
                        query.Append($" from ({string.Join(Environment.NewLine, sql)}) _t_e_m_p_t_a_b_l_e_");

                        ConcurrentDictionary<string, int> count = new ConcurrentDictionary<string, int>();

                        if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                        {
                            // 汇聚缓存
                            SqlSugarClient client = Converge!.Client;
                            foreach (string item in Database.Keys)
                            {
                                DataTable data = Database[item].Client.Ado.GetDataTable(query.ToString());

                                if (data.Rows.Count > 0)
                                {
                                    List<DbColumnInfo> column = client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                    client.Aop.OnExecutingChangeSql = OnQuestDBChangeSql;

                                    if (data.Rows.Count == 1)
                                    {
                                        count[item] = client.Ado.ExecuteCommand(ConverToQuestDBInsert($"`{CONVERGE_TABLE}.{entity}`", data, column));
                                    }
                                    else
                                    {
                                        count[item] = client.Insertable(ConverToQuestDBRecords(data, column)).AS($"{CONVERGE_TABLE}.{entity}").ExecuteCommand();
                                    }
                                }
                            }
                        }
                        else
                        {
                            // 汇聚缓存
                            Parallel.ForEach(Database.Keys, item =>
                            {
                                DataTable data = Database[item].Client.Ado.GetDataTable(query.ToString());

                                if (data.Rows.Count > 0)
                                {
                                    SqlSugarClient client = Converge!.Client;
                                    if (Converge!.DbType == SqlSugar.DbType.TDengine)
                                    {
                                        client.Aop.OnExecutingChangeSql = OnTDengineBulkCopyChangeSql;
                                        _ = client.Ado.ExecuteCommand($"CREATE TABLE IF NOT EXISTS `{nextPageLink}` USING {CONVERGE_TABLE}(`{TDENGINE_TAGS}`, `{GUID}`) TAGS ('{entity}', '{nextPageLink}')");
                                        count[item] = client.Fastest<object>().AS(nextPageLink).BulkCopy(data);
                                    }
                                    // WAL会导致延迟，selectConverge不能获取最新数据，关闭WAL不能使用并发处理
                                    //else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                                    //{
                                    //    List<DbColumnInfo> column = client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                    //    client.Aop.OnExecutingChangeSql = OnQuestDBChangeSql;
                                    //    count[item] = client.Insertable(ConverToQuestDBRecords(data, column)).AS($"{CONVERGE_TABLE}.{entity}").ExecuteCommand();
                                    //}
                                    else
                                    {
                                        // bug: mysql bit型 0被存成1了，解决: bit(1) -> tinyint(1)
                                        count[item] = client.Fastest<object>().AS(entity).BulkCopy(data);
                                    }
                                }
                            });
                        }

                        // 计算总件数
                        total = count.Sum(c => c.Value);
                        if (total <= top)
                        {
                            total = 0;
                        }
                        // 缓存信息
                        object info = (sql, orderby, top, page + 1, lines, total);
                        Cache.TryAdd(nextPageLink, (DateTime.Now, entity, info));
                    }
                    else if (Cache.ContainsKey(nextPageLink))
                    {
                        (DateTime timestamp, entity, object info) = ((DateTime, string, object))Cache[nextPageLink];
                        (sql, orderby, top, page, lines, total) = ((string[], string, int, int, int, int))info;
                        info = (sql, orderby, top, page + 1, lines, total);
                        Cache[nextPageLink] = (timestamp, entity, info);
                    }
                    else
                    {
                        nextPageLink = null;
                    }

                    if (total > 0 && !string.IsNullOrEmpty(nextPageLink))
                    {
                        if (Converge!.DbType == SqlSugar.DbType.TDengine)
                        {
                            result = selectConverge(nextPageLink, null, orderby: orderby, top: top + lines * page, lines: lines, ignore: [GUID, TIMESTAMP]);

                            if (result == null || !result.Any() || result.Count < lines)
                            {
                                // 删除缓存信息
                                _ = Cache.TryRemove(nextPageLink, out _);
                                _ = Converge.Execute([$"DROP TABLE IF EXISTS `{nextPageLink}`"]);
                                nextPageLink = null;
                            }
                        }
                        else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                        {
                            result = selectConverge($"`{CONVERGE_TABLE}.{entity}`", $"{GUID} = '{nextPageLink}'", orderby: orderby, top: top + lines * page, lines: lines, ignore: [GUID, TIMESTAMP]);

                            if (result == null || !result.Any() || result.Count < lines)
                            {
                                // 删除缓存信息
                                _ = Cache.TryRemove(nextPageLink, out _);
                                // QuestDB利用TTL清除记录，不另行删除
                                nextPageLink = null;
                            }
                        }
                        else
                        {
                            result = selectConverge(entity, $"{GUID} = '{nextPageLink}'", orderby: orderby, top: top + lines * page, lines: lines, ignore: [GUID, TIMESTAMP]);

                            if (result == null || !result.Any() || result.Count < lines)
                            {
                                // 删除缓存信息
                                _ = Cache.TryRemove(nextPageLink, out _);
                                _ = Converge.Delete(entity, [$"{GUID} = '{nextPageLink}'"]);
                                nextPageLink = null;
                            }
                        }
                    }

                    if (Timer.Enabled)
                    {
                        if (!Cache.Any())
                        {
                            // 停止
                            Timer.Enabled = false;
                            Timer.Elapsed -= Timer_Elapsed;
                        }
                    }
                    else if (Cache.Any())
                    {
                        // 启动
                        Timer.Elapsed += Timer_Elapsed;
                        Timer.Enabled = true;
                    }
                }
                else
                {
                    (total, page, result, nextPageLink) = Database[db].Fetch(sql, top, lines, nextPageLink, isCache);
                }
            }

            return (total, page, result, nextPageLink);
        }
        public virtual async Task<(int, int, List<object>?, string?)> FetchAsync(string[] sql, string entity, string? orderby = null, int top = 0, int lines = 999, string? nextPageLink = null, bool isCache = true, string? db = null)
        {
            // 返回结果
            List<object>? result = null;
            int total = 0;
            int page = 0;

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    if (string.IsNullOrEmpty(nextPageLink))
                    {
                        DateTime now = DateTime.Now;
                        nextPageLink = Guid.NewGuid().ToString();

                        StringBuilder query = new StringBuilder();
                        // 标识
                        query.Append($"select '{nextPageLink}' as {GUID},");
                        // 时间戳
                        query.Append($"  '{now.ToString($"yyyy-MM-dd HH:mm:ss")}' as {TIMESTAMP},");
                        // 其余项
                        query.Append($"  _t_e_m_p_t_a_b_l_e_.*");
                        query.Append($" from ({string.Join(Environment.NewLine, sql)}) _t_e_m_p_t_a_b_l_e_");

                        ConcurrentDictionary<string, int> count = new ConcurrentDictionary<string, int>();

                        if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                        {
                            // 汇聚缓存
                            SqlSugarClient client = Converge!.Client;
                            foreach (string item in Database.Keys)
                            {
                                DataTable data = Database[item].Client.Ado.GetDataTable(query.ToString());

                                if (data.Rows.Count > 0)
                                {
                                    List<DbColumnInfo> column = client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                    client.Aop.OnExecutingChangeSql = OnQuestDBChangeSql;

                                    if (data.Rows.Count == 1)
                                    {
                                        count[item] = await client.Ado.ExecuteCommandAsync(ConverToQuestDBInsert($"`{CONVERGE_TABLE}.{entity}`", data, column)).ConfigureAwait(false);
                                    }
                                    else
                                    {
                                        count[item] = await client.Insertable(ConverToQuestDBRecords(data, column)).AS($"{CONVERGE_TABLE}.{entity}").ExecuteCommandAsync().ConfigureAwait(false);
                                    }
                                }
                            }
                        }
                        else
                        {
                            // 汇聚缓存
                            await Parallel.ForEachAsync(Database.Keys, async (item, _) =>
                            {
                                DataTable data = await Database[item].Client.Ado.GetDataTableAsync(query.ToString()).ConfigureAwait(false);

                                if (data.Rows.Count > 0)
                                {
                                    SqlSugarClient client = Converge!.Client;
                                    if (Converge!.DbType == SqlSugar.DbType.TDengine)
                                    {
                                        client.Aop.OnExecutingChangeSql = OnTDengineBulkCopyChangeSql;
                                        await client.Ado.ExecuteCommandAsync($"CREATE TABLE IF NOT EXISTS `{nextPageLink}` USING {CONVERGE_TABLE}(`{TDENGINE_TAGS}`, `{GUID}`) TAGS ('{entity}', '{nextPageLink}')").ConfigureAwait(false);
                                        count[item] = await client.Fastest<object>().AS(nextPageLink).BulkCopyAsync(data).ConfigureAwait(false);
                                    }
                                    // WAL会导致延迟，selectConverge不能获取最新数据，关闭WAL不能使用并发处理
                                    //else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                                    //{
                                    //    List<DbColumnInfo> column = client.DbMaintenance.GetColumnInfosByTableName($"`{CONVERGE_TABLE}.{entity}`");
                                    //    client.Aop.OnExecutingChangeSql = OnQuestDBChangeSql;
                                    //    count[item] = await client.Insertable(ConverToQuestDBRecords(data, column)).AS($"{CONVERGE_TABLE}.{entity}").ExecuteCommandAsync().ConfigureAwait(false);
                                    //}
                                    else
                                    {
                                        // bug: mysql bit型 0被存成1了，解决: bit(1) -> tinyint(1)
                                        count[item] = await client.Fastest<object>().AS(entity).BulkCopyAsync(data).ConfigureAwait(false);
                                    }
                                }
                            }).ConfigureAwait(false);
                        }

                        // 计算总件数
                        total = count.Sum(c => c.Value);
                        if (total <= top)
                        {
                            total = 0;
                        }
                        // 缓存信息
                        object info = (sql, orderby, top, page + 1, lines, total);
                        Cache.TryAdd(nextPageLink, (DateTime.Now, entity, info));
                    }
                    else if (Cache.ContainsKey(nextPageLink))
                    {
                        (DateTime timestamp, entity, object info) = ((DateTime, string, object))Cache[nextPageLink];
                        (sql, orderby, top, page, lines, total) = ((string[], string, int, int, int, int))info;
                        info = (sql, orderby, top, page + 1, lines, total);
                        Cache[nextPageLink] = (timestamp, entity, info);
                    }
                    else
                    {
                        nextPageLink = null;
                    }

                    if (total > 0 && !string.IsNullOrEmpty(nextPageLink))
                    {
                        if (Converge!.DbType == SqlSugar.DbType.TDengine)
                        {
                            result = await Task.Run(() => selectConverge(nextPageLink, null, orderby: orderby, top: top + lines * page, lines: lines, ignore: [GUID, TIMESTAMP])).ConfigureAwait(false);

                            if (result == null || !result.Any() || result.Count < lines)
                            {
                                // 删除缓存信息
                                _ = Cache.TryRemove(nextPageLink, out _);
                                _ = Converge.ExecuteAsync([$"DROP TABLE IF EXISTS `{nextPageLink}`"]);
                                nextPageLink = null;
                            }
                        }
                        else if (Converge!.DbType == SqlSugar.DbType.QuestDB)
                        {
                            result = await Task.Run(() => selectConverge($"`{CONVERGE_TABLE}.{entity}`", $"{GUID} = '{nextPageLink}'", orderby, top + lines * page, lines, [GUID, TIMESTAMP])).ConfigureAwait(false);

                            if (result == null || !result.Any() || result.Count < lines)
                            {
                                // 删除缓存信息
                                _ = Cache.TryRemove(nextPageLink, out _);
                                // QuestDB利用TTL清除记录，不另行删除
                                nextPageLink = null;
                            }
                        }
                        else
                        {
                            result = await Task.Run(() => selectConverge(entity, $"{GUID} = '{nextPageLink}'", orderby: orderby, top: top + lines * page, lines: lines, ignore: [GUID, TIMESTAMP])).ConfigureAwait(false);

                            if (result == null || !result.Any() || result.Count < lines)
                            {
                                // 删除缓存信息
                                _ = Cache.TryRemove(nextPageLink, out _);
                                _ = Converge.DeleteAsync(entity, [$"{GUID} = '{nextPageLink}'"]);
                                nextPageLink = null;
                            }
                        }
                    }

                    if (Timer.Enabled)
                    {
                        if (!Cache.Any())
                        {
                            // 停止
                            Timer.Enabled = false;
                            Timer.Elapsed -= Timer_Elapsed;
                        }
                    }
                    else if (Cache.Any())
                    {
                        // 启动
                        Timer.Elapsed += Timer_Elapsed;
                        Timer.Enabled = true;
                    }
                }
                else
                {
                    (total, page, result, nextPageLink) = await Database[db].FetchAsync(sql, top, lines, nextPageLink, isCache).ConfigureAwait(false);
                }
            }

            return (total, page, result, nextPageLink);
        }

        /// <summary>
        /// 插入记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="list">记录<字段, 值></param>
        /// <param name="isReturnIdentity">True: 返回自增列(指定库时有效); False: 返回件数</param>
        /// <param name="db">库</param>
        /// <returns>自增列/件数</returns>
        public virtual Dictionary<string, int> Insert(string entity, List<Dictionary<string, object>> list, bool isReturnIdentity = false, string? db = null)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    Parallel.ForEach(Database.Keys, item =>
                    {
                        result[item] = Database[item].Insert(entity, list);
                    });
                }
                else
                {
                    result[db] = Database[db].Insert(entity, list, isReturnIdentity);
                }
            }
            
            return result;
        }
        public virtual async Task<Dictionary<string, int>> InsertAsync(string entity, List<Dictionary<string, object>> list, bool isReturnIdentity = false, string? db = null)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    await Parallel.ForEachAsync(Database.Keys, async (item, _) =>
                    {
                        result[item] = await Database[item].InsertAsync(entity, list);
                    });
                }
                else
                {
                    result[db] = await Database[db].InsertAsync(entity, list, isReturnIdentity);
                }
            }

            return result;
        }

        /// <summary>
        /// 插入记录(有实体)
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">记录</param>
        /// <param name="isReturnIdentity">True: 返回自增列(指定库时有效); False: 返回件数</param>
        /// <param name="db">库</param>
        /// <returns>自增列/件数</returns>
        public virtual Dictionary<string, int> Insert<TEntity>(List<TEntity> list, bool isReturnIdentity = false, string? db = null) where TEntity : class, new()
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    Parallel.ForEach(Database.Keys, item =>
                    {
                        result[item] = Database[item].Insert(list);
                    });
                }
                else
                {
                    result[db] = Database[db].Insert(list, isReturnIdentity);
                }
            }

            return result;
        }
        public virtual async Task<Dictionary<string, int>> InsertAsync<TEntity>(List<TEntity> list, bool isReturnIdentity = false, string? db = null) where TEntity : class, new()
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    await Parallel.ForEachAsync(Database.Keys, async (item, _) =>
                    {
                        result[item] = await Database[item].InsertAsync(list);
                    });
                }
                else
                {
                    result[db] = await Database[db].InsertAsync(list, isReturnIdentity);
                }
            }

            return result;
        }

        /// <summary>
        /// 更新记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="sets">更新内容</param>
        /// <param name="where">条件</param>
        /// <param name="db">库</param>
        /// <returns>件数</returns>
        public virtual Dictionary<string, int> Update(string entity, Dictionary<string, object> sets, List<string> where, string? db = null)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    Parallel.ForEach(Database.Keys, item =>
                    {
                        result[item] = Database[item].Update(entity, sets, where);
                    });
                }
                else
                {
                    result[db] = Database[db].Update(entity, sets, where);
                }
            }

            return result;
        }
        public virtual async Task<Dictionary<string, int>> UpdateAsync(string entity, Dictionary<string, object> sets, List<string> where, string? db = null)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    await Parallel.ForEachAsync(Database.Keys, async (item, _) =>
                    {
                        result[item] = await Database[item].UpdateAsync(entity, sets, where);
                    });
                }
                else
                {
                    result[db] = await Database[db].UpdateAsync(entity, sets, where);
                }
            }

            return result;
        }

        /// <summary>
        /// 更新记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="list">更新内容</param>
        /// <param name="whereColumns">条件</param>
        /// <param name="db">库</param>
        /// <returns>件数</returns>
        public virtual Dictionary<string, int> Update(string entity, List<Dictionary<string, object>> list, List<string> whereColumns, string? db = null)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    Parallel.ForEach(Database.Keys, item =>
                    {
                        result[item] = Database[item].Update(entity, list, whereColumns);
                    });
                }
                else
                {
                    result[db] = Database[db].Update(entity, list, whereColumns);
                }
            }

            return result;
        }
        public virtual async Task<Dictionary<string, int>> UpdateAsync(string entity, List<Dictionary<string, object>> list, List<string> whereColumns, string? db = null)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    await Parallel.ForEachAsync(Database.Keys, async (item, _) =>
                    {
                        result[item] = await Database[item].UpdateAsync(entity, list, whereColumns);
                    });
                }
                else
                {
                    result[db] = await Database[db].UpdateAsync(entity, list, whereColumns);
                }
            }

            return result;
        }

        /// <summary>
        /// 更新记录(有实体)
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">记录</param>
        /// <param name="db">库</param>
        /// <returns>件数</returns>
        public virtual Dictionary<string, int> Update<TEntity>(List<TEntity> list, string? db = null) where TEntity : class, new()
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    Parallel.ForEach(Database.Keys, item =>
                    {
                        result[item] = Database[item].Update(list);
                    });
                }
                else
                {
                    result[db] = Database[db].Update(list);
                }
            }

            return result;
        }
        public virtual async Task<Dictionary<string, int>> UpdateAsync<TEntity>(List<TEntity> list, string? db = null) where TEntity : class, new()
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    await Parallel.ForEachAsync(Database.Keys, async (item, _) =>
                    {
                        result[item] = await Database[item].UpdateAsync(list);
                    });
                }
                else
                {
                    result[db] = await Database[db].UpdateAsync(list);
                }
            }

            return result;
        }

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="whereColumns">条件<字段, 值></param>
        /// <param name="db">库</param>
        /// <returns>件数</returns>
        public virtual Dictionary<string, int> Delete(string entity, List<Dictionary<string, object>> whereColumns, string? db = null)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    Parallel.ForEach(Database.Keys, item =>
                    {
                        result[item] = Database[item].Delete(entity, whereColumns);
                    });
                }
                else
                {
                    result[db] = Database[db].Insert(entity, whereColumns);
                }
            }

            return result;
        }
        public virtual async Task<Dictionary<string, int>> DeleteAsync(string entity, List<Dictionary<string, object>> whereColumns, string? db = null)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    await Parallel.ForEachAsync(Database.Keys, async (item, _) =>
                    {
                        result[item] = await Database[item].DeleteAsync(entity, whereColumns);
                    });
                }
                else
                {
                    result[db] = await Database[db].DeleteAsync(entity, whereColumns);
                }
            }

            return result;
        }

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="db">库</param>
        /// <returns>件数</returns>
        public virtual Dictionary<string, int> Delete(string entity, List<string> where, string? db = null)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    Parallel.ForEach(Database.Keys, item =>
                    {
                        result[item] = Database[item].Delete(entity, where);
                    });
                }
                else
                {
                    result[db] = Database[db].Delete(entity, where);
                }
            }

            return result;
        }
        public virtual async Task<Dictionary<string, int>> DeleteAsync(string entity, List<string> where, string? db = null)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    await Parallel.ForEachAsync(Database.Keys, async (item, _) =>
                    {
                        result[item] = await Database[item].DeleteAsync(entity, where);
                    });
                }
                else
                {
                    result[db] = await Database[db].DeleteAsync(entity, where);
                }
            }

            return result;
        }

        /// <summary>
        /// 执行SQL处理
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <param name="db">库</param>
        /// <returns>被处理件数</returns>
        public virtual Dictionary<string, int> Execute(string[] sql, string? db = null)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    Parallel.ForEach(Database.Keys, item =>
                    {
                        result[item] = Database[item].Execute(sql);
                    });
                }
                else
                {
                    result[db] = Database[db].Execute(sql);
                }
            }

            return result;
        }
        public virtual async Task<Dictionary<string, int>> ExecuteAsync(string[] sql, string? db = null)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    await Parallel.ForEachAsync(Database.Keys, async (item, _) =>
                    {
                        result[item] = await Database[item].ExecuteAsync(sql);
                    });
                }
                else
                {
                    result[db] = await Database[db].ExecuteAsync(sql);
                }
            }

            return result;
        }

        /// <summary>
        /// 批处理
        /// </summary>
        /// <param name="sqls">SQL文集</param>
        /// <param name="db">库</param>
        /// <returns>被处理件数</returns>
        public virtual Dictionary<string, int> Batch(List<string> sqls, string? db = null)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    Parallel.ForEach(Database.Keys, item =>
                    {
                        result[item] = Database[item].Batch(sqls);
                    });
                }
                else
                {
                    result[db] = Database[db].Batch(sqls);
                }
            }

            return result;
        }
        public virtual async Task<Dictionary<string, int>> BatchAsync(List<string> sqls, string? db = null)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    await Parallel.ForEachAsync(Database.Keys, async (item, _) =>
                    {
                        result[item] = await Database[item].BatchAsync(sqls);
                    });
                }
                else
                {
                    result[db] = await Database[db].BatchAsync(sqls);
                }
            }

            return result;
        }

        /// <summary>
        /// 批处理
        /// </summary>
        /// <param name="tasks">任务列表</param>
        /// <param name="db">库</param>
        /// <returns>被处理件数</returns>
        public virtual Dictionary<string, int> Batch(List<object> tasks, string? db = null)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    Parallel.ForEach(Database.Keys, item =>
                    {
                        result[item] = Database[item].Batch(tasks);
                    });
                }
                else
                {
                    result[db] = Database[db].Batch(tasks);
                }
            }

            return result;
        }
        public virtual async Task<Dictionary<string, int>> BatchAsync(List<object> tasks, string? db = null)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    await Parallel.ForEachAsync(Database.Keys, async (item, _) =>
                    {
                        result[item] = await Database[item].BatchAsync(tasks);
                    });
                }
                else
                {
                    result[db] = await Database[db].BatchAsync(tasks);
                }
            }

            return result;
        }

        /// <summary>
        /// 是否健康
        /// </summary>
        /// <param name="db">库</param>
        /// <returns>是否健康</returns>
        public virtual Dictionary<string, bool> Health(string? db = null)
        {
            Dictionary<string, bool> result = new Dictionary<string, bool>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    Parallel.ForEach(Database.Keys, item =>
                    {
                        result[item] = Database[item].Health();
                    });
                }
                else
                {
                    result[db] = Database[db].Health();
                }
            }

            return result;
        }
        public virtual async Task<Dictionary<string, bool>> HealthAsync(string? db = null)
        {
            Dictionary<string, bool> result = new Dictionary<string, bool>();

            if (Database != null && Database.Any())
            {
                if (string.IsNullOrEmpty(db))
                {
                    await Parallel.ForEachAsync(Database.Keys, async (item, _) =>
                    {
                        result[item] = await Database[item].HealthAsync();
                    });
                }
                else
                {
                    result[db] = await Database[db].HealthAsync();
                }
            }

            return result;
        }

        /// <summary>
        /// 分页检索
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="page">页数</param>
        /// <param name="size">每页记录数</param>
        /// <param name="ignore">忽略字段</param>
        /// <param name="total">总件数</param>
        /// <returns>结果</returns>
        private List<object> getPageConverge(string entity, string? where, string? orderby, int page, int size, string[] ignore, ref int total)
        {
            List<SqlSugar.DbType> compare = new List<SqlSugar.DbType>()
            {
                SqlSugar.DbType.MySql, SqlSugar.DbType.TDengine
            };

            string left = compare.Contains(Converge!.DbType) ? "`" : Converge!.DbType == SqlSugar.DbType.SqlServer ? "[" : "";
            string right = compare.Contains(Converge!.DbType) ? "`" : Converge!.DbType == SqlSugar.DbType.SqlServer ? "]" : "";

            // 检索
            ISugarQueryable<dynamic> list = Converge!.Client.Queryable<dynamic>().AS(entity).Where(where);
            // 排序
            if (!string.IsNullOrEmpty(orderby))
            {
                list = list.OrderBy(orderby);
            }
            // 忽略字段
            if (ignore.Any())
            {
                IEnumerable<string> columns = Converge!.Client.DbMaintenance.GetColumnInfosByTableName(entity, true)
                .Where(c => !ignore.Contains(c.DbColumnName, StringComparer.OrdinalIgnoreCase))
                .Select(c => $"{left}{c.DbColumnName}{right}");

                list = list.Select(string.Join(',', columns));
            }
            return list.ToOffsetPage(page, size, ref total);
        }

        /// <summary>
        /// 检索
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="top">跳过件数</param>
        /// <param name="lines">每页记录数</param>
        /// <returns>记录</returns>
        private List<object> selectConverge(string entity, string? where, string? orderby, int? top, int? lines, string[] ignore)
        {
            List<SqlSugar.DbType> compare = new List<SqlSugar.DbType>()
            {
                SqlSugar.DbType.MySql, SqlSugar.DbType.TDengine
            };

            string left = compare.Contains(Converge!.DbType) ? "`" : Converge!.DbType == SqlSugar.DbType.SqlServer ? "[" : "";
            string right = compare.Contains(Converge!.DbType) ? "`" : Converge!.DbType == SqlSugar.DbType.SqlServer ? "]" : "";

            // 检索
            ISugarQueryable<dynamic> list = Converge!.Client.Queryable<dynamic>().AS(entity).Where(where);
            // 排序
            if (!string.IsNullOrEmpty(orderby))
            {
                list = list.OrderBy(orderby);
            }
            // 忽略字段
            if (ignore.Any())
            {
                IEnumerable<string> columns = Converge!.Client.DbMaintenance.GetColumnInfosByTableName(entity, true)
                .Where(c => !ignore.Contains(c.DbColumnName, StringComparer.OrdinalIgnoreCase))
                .Select(c => $"{left}{c.DbColumnName}{right}");

                list = list.Select(string.Join(',', columns));
            }
            // 跳过件数
            if (top != null)
            {
                list = list.Skip(top ?? 0);
            }
            // 每页记录数
            if (lines != null)
            {
                list = list.Take(lines ?? 0);
            }
            return list.ToList();
        }

        /// <summary>
        /// 将数据转换为QuestDB数据
        /// </summary>
        /// <param name="source">数据源</param>
        /// <param name="column">字段</param>
        /// <returns></returns>
        private List<Dictionary<string, object>> ConverToQuestDBRecords(object source, List<DbColumnInfo> column)
        {
            List<Dictionary<string, object>> result = new List<Dictionary<string, object>>();

            if (source is DataTable table)
            {
                foreach (DataRow row in table.Rows)
                {
                    Dictionary<string, object> record = new Dictionary<string, object>();

                    foreach (DbColumnInfo info in column)
                    {
                        if (table.Columns.IndexOf(info.DbColumnName) != -1 && row[info.DbColumnName] != null && row[info.DbColumnName] != DBNull.Value)
                        {
                            if (info.DataType == "BOOLEAN")
                            {
                                record.Add(info.DbColumnName, $"{row[info.DbColumnName]}" == "1" || $"{row[info.DbColumnName]}".Equals("true", StringComparison.OrdinalIgnoreCase));
                            }
                            else if (info.DataType == "DATE")
                            {
                                record.Add(info.DbColumnName, DateTime.Parse($"{row[info.DbColumnName]}").ToString("yyyy-MM-dd"));
                            }
                            else
                            {
                                record.Add(info.DbColumnName, row[info.DbColumnName]);
                            }
                        }
                    }
                    result.Add(record);
                }
            }
            else if (source is IDictionary<string, object> dict)
            {
                Dictionary<string, object> record = new Dictionary<string, object>();

                foreach (DbColumnInfo info in column)
                {
                    if (dict.TryGetValue(info.DbColumnName, out object? value))
                    {
                        if (value != null && value != DBNull.Value)
                        {
                            if (info.DataType == "BOOLEAN")
                            {
                                record.Add(info.DbColumnName, $"{value}" == "1" || $"{value}".Equals("true", StringComparison.OrdinalIgnoreCase));
                            }
                            else if (info.DataType == "DATE")
                            {
                                record.Add(info.DbColumnName, DateTime.Parse($"{value}").ToString("yyyy-MM-dd"));
                            }
                            else if (value is ushort ushortValue)
                            {
                                record.Add(info.DbColumnName, (int)ushortValue);
                            }
                            else if (value is uint uintValue)
                            {
                                record.Add(info.DbColumnName, (long)uintValue);
                            }
                            else
                            {
                                record.Add(info.DbColumnName, value);
                            }
                        }
                    }
                }
                result.Add(record);
            }

            return result;
        }

        /// <summary>
        /// 将数据转换为QuestDB插入SQL
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="source">数据源</param>
        /// <param name="column">字段</param>
        /// <returns>插入SQL</returns>
        private string ConverToQuestDBInsert(string entity, object source, List<DbColumnInfo> column)
        {
            string result = string.Empty;
            List<string> fileds = new List<string>();
            List<string> values = new List<string>();

            if (source is DataTable table)
            {
                for (int i = 0; i < table.Rows.Count; i++)
                {
                    DataRow row = table.Rows[i];
                    List<string> record = new List<string>();
                    
                    foreach (DbColumnInfo info in column)
                    {
                        if (table.Columns.IndexOf(info.DbColumnName) != -1 && row[info.DbColumnName] != null && row[info.DbColumnName] != DBNull.Value)
                        {
                            if (i < 1)
                            {
                                fileds.Add($"'{info.DbColumnName}'");
                            }

                            if (info.DataType == "BOOLEAN")
                            {
                                record.Add($"{($"{row[info.DbColumnName]}" == "1" || $"{row[info.DbColumnName]}".Equals("true", StringComparison.OrdinalIgnoreCase))}");
                            }
                            else if (info.DataType == "STRING")
                            {
                                record.Add($"'{$"{row[info.DbColumnName]}".Replace("'", "''")}'");
                            }
                            else if (info.DataType == "DATE")
                            {
                                record.Add($"'{DateTime.Parse($"{row[info.DbColumnName]}").ToString("yyyy-MM-dd")}'");
                            }
                            else if (info.DataType == "TIMESTAMP")
                            {
                                record.Add($"'{DateTime.Parse($"{row[info.DbColumnName]}").ToString("yyyy-MM-dd HH:mm:ss")}'");
                            }
                            else
                            {
                                record.Add($"'{row[info.DbColumnName]}'");
                            }
                        }
                    }

                    values.Add($"({string.Join(',', record)})");
                }

                result = $"INSERT INTO {entity} ({string.Join(',', fileds)}) VALUES {string.Join(',', values)}";
            }
            else if (source is IDictionary<string, object> dict)
            {
                foreach (DbColumnInfo info in column)
                {
                    if (dict.TryGetValue(info.DbColumnName, out object? value))
                    {
                        if (value != null && value != DBNull.Value)
                        {
                            fileds.Add($"'{info.DbColumnName}'");

                            if (info.DataType == "BOOLEAN")
                            {
                                values.Add($"{($"{value}" == "1" || $"{value}".Equals("true", StringComparison.OrdinalIgnoreCase))}");
                            }
                            else if (info.DataType == "STRING")
                            {
                                values.Add($"'{$"{value}".Replace("'", "''")}'");
                            }
                            else if (info.DataType == "DATE")
                            {
                                values.Add($"'{DateTime.Parse($"{value}").ToString("yyyy-MM-dd")}'");
                            }
                            else if (info.DataType == "TIMESTAMP")
                            {
                                values.Add($"'{DateTime.Parse($"{value}").ToString("yyyy-MM-dd HH:mm:ss")}'");
                            }
                            else
                            {
                                values.Add($"'{value}'");
                            }
                        }
                    }
                }

                result = $"INSERT INTO {entity} ({string.Join(',', fileds)}) VALUES ({string.Join(',', values)})";
            }

            return result;
        }

        /// <summary>
        /// TDengine批量写入SQL变换字段加``
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <param name="pars">参数</param>
        /// <returns>变换后SQL文</returns>
        public virtual KeyValuePair<string, SqlSugar.SugarParameter[]> OnTDengineBulkCopyChangeSql(string sql, SqlSugar.SugarParameter[] pars)
        {
            // BulkCopy
            // 匹配括号内的字段列表部分
            //string pattern = @"\((.*?)\) VALUES";
            string pattern = @"^(INSERT INTO `.*?`\s*)\((.*?)\)(\s*VALUES.*)$";
            System.Text.RegularExpressions.Regex regex = new System.Text.RegularExpressions.Regex(pattern);
            System.Text.RegularExpressions.Match match = regex.Match(sql);
            if (match.Success)
            {
                // 分割字段
                string[] columns = match.Groups[2].Value.Split(',');
                // 整形字段
                Parallel.For(0, columns.Length, i =>
                {
                    columns[i] = $"`{columns[i].Trim(['`', ' '])}`";
                });
                sql = $"{match.Groups[1].Value} ({string.Join(",", columns)}) {match.Groups[3].Value}";
            }

            return new KeyValuePair<string, SqlSugar.SugarParameter[]>(sql, pars);
        }

        /// <summary>
        /// SqlServer将字段两侧的``改为[]
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <param name="pars">参数</param>
        /// <returns>变换后SQL文</returns>
        public virtual KeyValuePair<string, SqlSugar.SugarParameter[]> OnSqlServerChangeSql(string sql, SqlSugar.SugarParameter[] pars)
        {
            StringBuilder result = new StringBuilder();
            bool flag = true;

            foreach (char c in sql)
            {
                if (c == '`')
                {
                    if (flag)
                    {
                        result.Append('[');
                    }
                    else
                    {
                        result.Append(']');
                    }
                    flag = !flag;
                }
                else
                {
                    result.Append(c);
                }
            }
            return new KeyValuePair<string, SqlSugar.SugarParameter[]>(result.ToString(), pars);
        }

        /// <summary>
        /// QuestDB将表"{CONVERGE_TABLE}"."{entity}"改为"{CONVERGE_TABLE}.{entity}"
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <param name="pars">参数</param>
        /// <returns>变换后SQL文</returns>
        public virtual KeyValuePair<string, SqlSugar.SugarParameter[]> OnQuestDBChangeSql(string sql, SqlSugar.SugarParameter[] pars)
        {
            int index = sql.IndexOf("\".\"");
            if (index != -1)
            {
                sql = string.Concat(sql.AsSpan(0, index), ".", sql.AsSpan(index + 3));
            }
            return new KeyValuePair<string, SugarParameter[]>(sql, pars);
        }
    }
}
