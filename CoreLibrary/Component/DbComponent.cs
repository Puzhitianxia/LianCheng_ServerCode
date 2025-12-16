using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using Newtonsoft.Json;
using SqlSugar;
using System.Collections.Concurrent;
using System.Text;
using System.Timers;

namespace CoreLibrary.Component
{
    /// <summary>
    /// 数据库组件
    /// </summary>
    public class DbComponent : Class.Component, IDbComponent
    {
        /// <summary>
        /// SqlSugar
        /// </summary>
        private SqlSugarClient? db;
        private ConnectionConfig? config;
        public SqlSugarClient Client { get => db!.CopyNew(); }

        /// <summary>
        /// 连接字符串
        /// </summary>
        public string? ConnectionString { get; set; }
        private string? connectionString { get; set; }

        /// <summary>
        /// DB类型
        /// </summary>
        public DbType DbType { get; set; } = DbType.MySql;
        private DbType dbType { get; set; } = DbType.MySql;

        /// <summary>
        /// 是否自动关闭连接
        /// </summary>
        public bool IsAutoCloseConnection { get; set; } = true;
        private bool isAutoCloseConnection { get; set; } = true;

        /// <summary>
        /// 集控检索缓存 <NextPageLink, (Count, Page, Lines, Records, SessionTimeOut)>
        /// </summary>
        public ConcurrentDictionary<string, (int, int, int, List<object>, DateTime)> Cache { get; set; } = new ConcurrentDictionary<string, (int, int, int, List<object>, DateTime)>();

        /// <summary>
        /// 计时器
        /// </summary>
        private System.Timers.Timer Timer = new System.Timers.Timer()
        {
            Interval = 60 * 1000 // 1m
        };

        /// <summary>
        /// 默认10 m
        /// </summary>
        public static long SessionTimeOut = 10 * 60 * 1000;

        /// <summary>
        /// 构造函数
        /// </summary>
        public DbComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public DbComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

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
                    // 连接字符串
                    ComponentSetting? setting = GetComponentSetting("ConnectionString");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        ConnectionString = setting.Body!.Value;
                    }

                    // DB类型
                    setting = GetComponentSetting("Type");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        DbType = (DbType)Enum.Parse(typeof(DbType), setting.Body!.Value);
                    }

                    // 是否自动关闭连接
                    setting = GetComponentSetting("AutoCloseConnection");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        IsAutoCloseConnection = bool.Parse(setting.Body!.Value);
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
        /// 重置
        /// </summary>
        public override void Reset()
        {
            base.Reset();
            Initial();

            // 数据库连接改变时
            if ((ConnectionString != connectionString || DbType != dbType) && !string.IsNullOrEmpty(ConnectionString))
            {
                // 重新连接DB
                StartDB();
            }
            // 是否自动关闭连接
            else if (db != null && IsAutoCloseConnection != isAutoCloseConnection)
            {
                db.CurrentConnectionConfig.IsAutoCloseConnection = IsAutoCloseConnection;
            }
        }

        /// <summary>
        /// 启动
        /// </summary>
        public override void Start()
        {
            if (IsActived) return;

            base.Start();

            // 必须指定ConnectionString
            if (!string.IsNullOrEmpty(ConnectionString))
            {
                try
                {
                    StartDB();
                }
                catch
                {
                    State = "启动异常";

                    // 异常发给作业单元
                    if (WorkUnit != null)
                    {
                        WorkUnit.State = State;
                    }
                    // 异常发给产线
                    if (Line != null)
                    {
                        Line.State = State;
                    }
                    throw;
                }
            }
            else
            {
                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 未指定连接字符串");
                State = "启动异常";

                // 异常发给作业单元
                if (WorkUnit != null)
                {
                    WorkUnit.State = State;
                }
                // 异常发给产线
                if (Line != null)
                {
                    Line.State = State;
                }
            }
        }

        /// <summary>
        /// 启动DB
        /// </summary>
        public void StartDB()
        {
            // 连接DB
            config = new ConnectionConfig()
            {
                ConnectionString = ConnectionString,
                DbType = DbType,
                IsAutoCloseConnection = IsAutoCloseConnection,
                MoreSettings = new ConnMoreSettings()
                {
                    PgSqlIsAutoToLower = false,
                    PgSqlIsAutoToLowerCodeFirst = false,
                }
            };

            SqlSugarClient? oldDB = db;

            // 新建DB连接
            SqlSugarClient newDb = new SqlSugarClient(config,
                db =>
                {
                    // SQL异常事件
                    db.Aop.OnError = OnError;
                    // SQL执行前事件
                    db.Aop.OnLogExecuting = OnLogExecuting;
                    // SQL执行完事件
                    db.Aop.OnLogExecuted = OnLogExecuted;
                    // 修改SQL和参数的值事件
                    db.Aop.OnExecutingChangeSql = OnExecutingChangeSql;
                });
            // 更新DB
            db = newDb;

            // 删除旧DB连接
            if (oldDB != null)
            {
                oldDB.Close();
                oldDB.Dispose();
                oldDB = null;
            }
        }

        /// <summary>
        /// SQL异常事件
        /// </summary>
        /// <param name="ex">异常</param>
        public virtual void OnError(SqlSugarException ex) { }

        /// <summary>
        /// SQL执行前事件
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <param name="pars">参数</param>
        public virtual void OnLogExecuting(string sql, SugarParameter[] pars) { }

        /// <summary>
        /// SQL执行完事件
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <param name="pars">参数</param>
        public virtual void OnLogExecuted(string sql, SugarParameter[] pars) { }

        /// <summary>
        /// 修改SQL和参数的值事件
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <param name="pars">参数</param>
        /// <returns>修改后SQL和参数</returns>
        public virtual KeyValuePair<string, SugarParameter[]> OnExecutingChangeSql(string sql, SugarParameter[] pars)
            => new KeyValuePair<string, SugarParameter[]>(sql, pars);

        /// <summary>
        /// 清除组件
        /// </summary>
        public override void Dispose()
        {
            // 停止
            Stop();

            if (db != null)
            {
                db.Close();
                db.Dispose();
                db = null;
            }

            // 清除组件
            base.Dispose();
        }

        /// <summary>
        /// 类型转换
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">对象集</param>
        /// <returns>转换实体</returns>
        public virtual List<TEntity>? ConvertTo<TEntity>(List<object> list)
        {
            string json = list.ConvertJosn();
            return (List<TEntity>?)JsonConvert.DeserializeObject(json, typeof(List<TEntity>));
        }

        /// <summary>
        /// 取得表的件数
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <returns>件数</returns>
        public virtual int GetCount(string entity, string? where = null)
        {
            int count = Client.Queryable<dynamic>().AS(entity).Where(where).Count();
            return count;
        }
        public virtual async Task<int> GetCountAsync(string entity, string? where = null)
            => await Task.Run(() => GetCount(entity, where)).ConfigureAwait(false);

        /// <summary>
        /// 分页获取数据
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="page">页数</param>
        /// <param name="size">每页记录数</param>
        /// <returns>(总件数，记录)</returns>
        public virtual (int, List<object>?) GetPage(string entity, string? where = null, string? orderby = null, int page = 1, int size = 100)
        {
            // 总件数
            int total = 0;
            // 返回结果
            List<object>? result = result = getPage(entity, where, orderby, page, size, ref total);
            return (total, result);
        }
        public virtual async Task<(int, List<object>?)> GetPageAsync(string entity, string? where = null, string? orderby = null, int page = 1, int size = 100)
            => await Task.Run(() => GetPage(entity, where, orderby, page, size)).ConfigureAwait(false);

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
        /// <returns>(总件数，页数，记录, 下一页指针)</returns>
        public virtual (int, int, List<object>?, string?) Get(string entity, string? where = null, int top = 0, int lines = 999, string? orderby = null, string? nextPageLink = null, bool isCache = true)
        {
            StringBuilder query = new StringBuilder();
            query.Append($"select * from {entity}");
            query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");
            query.Append($" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}");
            return fetch([query.ToString()], top, lines, nextPageLink, isCache);
        }
        public virtual async Task<(int, int, List<object>?, string?)> GetAsync(string entity, string? where = null, int top = 0, int lines = 999, string? orderby = null, string? nextPageLink = null, bool isCache = true)
            => await Task.Run(() => Get(entity, where, top, lines, orderby, nextPageLink, isCache)).ConfigureAwait(false);

        /// <summary>
        /// 获取数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <returns>记录</returns>
        public virtual List<object> GetRecode(string entity, string? where = null, string? orderby = null)
        {
            string[] query =
            [
                $"select * from {entity}",
                $" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}",
                $" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}"
            ];
            return fetch(query);
        }
        public virtual async Task<List<object>> GetRecodeAsync(string entity, string? where = null, string? orderby = null)
            => await Task.Run(() => GetRecode(entity, where, orderby)).ConfigureAwait(false);

        /// <summary>
        /// 获取一条数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <returns>记录</returns>
        public virtual object? GetFirst(string entity, string? where = null, string? orderby = null)
        {
            StringBuilder query = new StringBuilder();
            query.Append($"select * from {entity}");
            query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");
            query.Append($" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}");
            return Client.Ado.SqlQuerySingle<dynamic>(query.ToString());
        }
        public virtual async Task<object> GetFirstAsync(string entity, string? where = null, string? orderby = null)
        {
            StringBuilder query = new StringBuilder();
            query.Append($"select * from {entity}");
            query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");
            query.Append($" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}");
            return await Client.Ado.SqlQuerySingleAsync<dynamic>(query.ToString());
        }

        /// <summary>
        /// SQL文检索
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <param name="top">跳过件数</param>
        /// <param name="lines">每页记录数</param>
        /// <param name="nextPageLink">下一页指针</param>
        /// <param name="isCache">是否缓存</param>
        /// <returns>(总件数，页数，记录, 下一页指针)</returns>
        public virtual (int, int, List<object>?, string?) Fetch(string[] sql, int top = 0, int lines = 999, string? nextPageLink = null, bool isCache = true)
            => fetch(sql, top, lines, nextPageLink, isCache);
        public virtual async Task<(int, int, List<object>?, string?)> FetchAsync(string[] sql, int top = 0, int lines = 999, string? nextPageLink = null, bool isCache = true)
            => await Task.Run(() => fetch(sql, top, lines, nextPageLink, isCache)).ConfigureAwait(false);

        /// <summary>
        /// 插入记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="list">记录<字段, 值></param>
        /// <param name="isReturnIdentity">True: 返回自增列; False: 返回件数</param>
        /// <returns>自增列/件数</returns>
        public virtual int Insert(string entity, List<Dictionary<string, object>> list, bool isReturnIdentity = false)
            => insert(entity, list, isReturnIdentity: isReturnIdentity);
        public virtual async Task<int> InsertAsync(string entity, List<Dictionary<string, object>> list, bool isReturnIdentity = false)
            => await Task.Run(() => insert(entity, list, isReturnIdentity: isReturnIdentity)).ConfigureAwait(false);

        /// <summary>
        /// 插入记录(有实体)
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">记录</param>
        /// <param name="isReturnIdentity">True: 返回自增列; False: 返回件数</param>
        /// <returns>自增列/件数</returns>
        public virtual int Insert<TEntity>(List<TEntity> list, bool isReturnIdentity = false) where TEntity : class, new()
            => insert(list, isReturnIdentity);
        public virtual async Task<int> InsertAsync<TEntity>(List<TEntity> list, bool isReturnIdentity = false) where TEntity : class, new()
            => await Task.Run(() => insert(list, isReturnIdentity)).ConfigureAwait(false);

        /// <summary>
        /// 插入记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="list">记录<字段, 值></param>
        /// <param name="client">客户端</param>
        /// <param name="isReturnIdentity">True: 返回自增列; False: 返回件数</param>
        /// <param name="retry">重试次数</param>
        /// <returns>自增列/件数</returns>
        private int insert(string entity, List<Dictionary<string, object>> list, SqlSugarClient? client = null, bool isReturnIdentity = false, int retry = 3)
        {
            int result = -1;

            try
            {
                IInsertable<Dictionary<string, object>> insert = (client ?? Client).Insertable(list).AS(entity);
                result = isReturnIdentity ? insert.ExecuteReturnIdentity() : insert.ExecuteCommand();
            }
            catch (Exception ex)
            {
                if (retry > 1)
                {
                    Thread.Sleep(1000);
                    result = insert(entity, list, client, isReturnIdentity, retry - 1);
                }
                else
                {
                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                }
            }

            return result;
        }

        /// <summary>
        /// 插入记录(有实体)
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">记录</param>
        /// <param name="isReturnIdentity">True: 返回自增列; False: 返回件数</param>
        /// <param name="retry">重试次数</param>
        /// <returns>件数</returns>
        private int insert<TEntity>(List<TEntity> list, bool isReturnIdentity = false, int retry = 3) where TEntity : class, new()
        {
            int result = -1;

            try
            {
                IInsertable<TEntity> insert = Client.Insertable(list);
                result = isReturnIdentity ? insert.ExecuteReturnIdentity() : insert.ExecuteCommand();
            }
            catch (Exception ex)
            {
                if (retry > 0)
                {
                    Thread.Sleep(1000);
                    result = insert(list, isReturnIdentity, retry - 1);
                }
                else
                {
                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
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
        /// <returns>件数</returns>
        public virtual int Update(string entity, Dictionary<string, object> sets, List<string> where)
            => update(entity, sets, where);
        public virtual async Task<int> UpdateAsync(string entity, Dictionary<string, object> sets, List<string> where)
            => await Task.Run(() => update(entity, sets, where)).ConfigureAwait(false);

        /// <summary>
        /// 更新记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="list">更新内容</param>
        /// <param name="whereColumns">条件</param>
        /// <returns>件数</returns>
        public virtual int Update(string entity, List<Dictionary<string, object>> list, List<string> whereColumns)
            => update(entity, list, whereColumns);
        public virtual async Task<int> UpdateAsync(string entity, List<Dictionary<string, object>> list, List<string> whereColumns)
            => await Task.Run(() => update(entity, list, whereColumns)).ConfigureAwait(false);

        /// <summary>
        /// 更新记录(有实体)
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">记录</param>
        /// <returns>件数</returns>
        public virtual int Update<TEntity>(List<TEntity> list) where TEntity : class, new()
            => update(list);
        public virtual async Task<int> UpdateAsync<TEntity>(List<TEntity> list) where TEntity : class, new()
            => await Task.Run(() => update(list)).ConfigureAwait(false);

        /// <summary>
        /// 更新记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="columns">更新内容</param>
        /// <param name="where">条件</param>
        /// <param name="client">客户端</param>
        /// <param name="retry">重试次数</param>
        /// <returns>件数</returns>
        private int update(string entity, Dictionary<string, object> columns, List<string> where, SqlSugarClient? client = null, int retry = 3)
        {
            int result = -1;

            try
            {
                IUpdateable<object> query = (client ?? Client).Updateable<object>().AS(entity);

                // 更新项
                foreach (string key in columns.Keys)
                {
                    query = query.SetColumns(key, columns[key]);
                }

                // 更新条件
                foreach (string item in where)
                {
                    query = query.Where($"{item}");
                }

                // 执行
                result = query.ExecuteCommand();
            }
            catch (Exception ex)
            {
                if (retry > 0)
                {
                    Thread.Sleep(1000);
                    result = update(entity, columns, where, client, retry - 1);
                }
                else
                {
                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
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
        /// <param name="client">客户端</param>
        /// <param name="retry">重试次数</param>
        /// <returns>件数</returns>
        private int update(string entity, List<Dictionary<string, object>> list, List<string> whereColumns, SqlSugarClient? client = null, int retry = 3)
        {
            int result = -1;

            try
            {
                // 执行
                result = (client ?? Client).Updateable(list).AS(entity).WhereColumns(whereColumns.ToArray()).ExecuteCommand();
            }
            catch (Exception ex)
            {
                if (retry > 0)
                {
                    Thread.Sleep(1000);
                    result = update(entity, list, whereColumns, client, retry - 1);
                }
                else
                {
                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                }
            }

            return result;
        }

        /// <summary>
        /// 更新记录(有实体)
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">记录</param>
        /// <param name="retry">重试次数</param>
        /// <returns>件数</returns>
        private int update<TEntity>(List<TEntity> list, int retry = 3) where TEntity : class, new()
        {
            int result = -1;

            try
            {
                result = Client.Updateable(list).ExecuteCommand();
            }
            catch (Exception ex)
            {
                if (retry > 0)
                {
                    Thread.Sleep(1000);
                    result = update(list, retry - 1);
                }
                else
                {
                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                }
            }

            return result;
        }

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="whereColumns">条件<字段, 值></param>
        /// <returns>件数</returns>
        public virtual int Delete(string entity, List<Dictionary<string, object>> whereColumns) => delete(entity, whereColumns);
        public virtual async Task<int> DeleteAsync(string entity, List<Dictionary<string, object>> whereColumns)
            => await Task.Run(() => delete(entity, whereColumns)).ConfigureAwait(false);

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <returns>件数</returns>
        public virtual int Delete(string entity, List<string> where) => delete(entity, where);
        public virtual async Task<int> DeleteAsync(string entity, List<string> where)
            => await Task.Run(() => delete(entity, where)).ConfigureAwait(false);

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="client">客户端</param>
        /// <param name="retry">重试次数</param>
        /// <returns>件数</returns>
        private int delete(string entity, List<string> where, SqlSugarClient? client = null, int retry = 3)
        {
            int result = -1;

            try
            {
                if (!where.Any())
                {
                    result = (client ?? Client).Deleteable<object>().AS(entity).ExecuteCommand();
                }
                else
                {
                    result = (client ?? Client).Deleteable<object>().AS(entity).Where(string.Join(" and ", where)).ExecuteCommand();
                }
            }
            catch (Exception ex)
            {
                if (retry > 0)
                {
                    Thread.Sleep(1000);
                    result = delete(entity, where, client, retry - 1);
                }
                else
                {
                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                }
            }

            return result;
        }

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="whereColumns">条件<字段, 值></param>
        /// <param name="client">客户端</param>
        /// <param name="retry">重试次数</param>
        /// <returns>件数</returns>
        private int delete(string entity, List<Dictionary<string, object>> whereColumns, SqlSugarClient? client = null, int retry = 3)
        {
            int result = -1;

            try
            {
                result = (client ?? Client).Deleteable<object>().AS(entity).WhereColumns(whereColumns).ExecuteCommand();
            }
            catch (Exception ex)
            {
                if (retry > 0)
                {
                    Thread.Sleep(1000);
                    result = delete(entity, whereColumns, client, retry - 1);
                }
                else
                {
                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                }
            }

            return result;
        }

        /// <summary>
        /// 执行SQL处理
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <returns>被处理件数</returns>
        public virtual int Execute(string[] sql)
        {
            return execute(sql);
        }
        public virtual async Task<int> ExecuteAsync(string[] sql)
            => await Task.Run(() => Execute(sql)).ConfigureAwait(false);

        /// <summary>
        /// 执行SQL处理
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <param name="retry">重试次数</param>
        /// <returns>被处理件数</returns>
        private int execute(string[] sql, int retry = 3)
        {
            int result = -1;

            try
            {
                result = Client.Ado.ExecuteCommand(string.Join(Environment.NewLine, sql));
            }
            catch (Exception ex)
            {
                if (retry > 0)
                {
                    Thread.Sleep(1000);
                    result = execute(sql, retry - 1);
                }
                else
                {
                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                }
            }

            return result;
        }

        /// <summary>
        /// 批处理
        /// </summary>
        /// <param name="sqls">SQL文集</param>
        /// <returns>被处理件数</returns>
        public virtual int Batch(List<string> sqls)
        {
            return batch(sqls);
        }
        public virtual async Task<int> BatchAsync(List<string> sqls)
            => await Task.Run(() => Batch(sqls)).ConfigureAwait(false);

        /// <summary>
        /// 批处理
        /// </summary>
        /// <param name="tasks">任务列表</param>
        /// <returns>被处理件数</returns>
        public virtual int Batch(List<object> tasks)
        {
            return batch(tasks);
        }
        public virtual async Task<int> BatchAsync(List<object> tasks)
            => await Task.Run(() => Batch(tasks)).ConfigureAwait(false);

        /// <summary>
        /// 批处理
        /// </summary>
        /// <param name="sqls">SQL文集</param>
        /// <param name="retry">重试次数</param>
        /// <returns>被处理件数</returns>
        private int batch(List<string> sqls, int retry = 3)
        {
            IAdo ado = Client.Ado;
            int result = 0;

            try
            {
                // 事务开始
                ado.BeginTran();

                // 批处理执行
                sqls.ForEach(sql =>
                {
                    result += ado.ExecuteCommand(string.Join(Environment.NewLine, sql));
                });

                // 事务提交
                ado.CommitTran();
            }
            catch (Exception ex)
            {
                ado.RollbackTran();

                if (retry > 0)
                {
                    Thread.Sleep(1000);
                    result = batch(sqls, retry - 1);
                }
                else
                {
                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                }
            }

            return result;
        }

        /// <summary>
        /// 批处理
        /// </summary>
        /// <param name="tasks">任务列表</param>
        /// <param name="retry">重试次数</param>
        /// <returns>被处理件数</returns>
        private int batch(List<object> tasks, int retry = 3)
        {
            SqlSugarClient client = Client;
            int result = 0;

            try
            {
                // 事务开始
                client.Ado.BeginTran();

                // 批处理执行
                tasks.ForEach(task =>
                {
                    // 拆箱
                    if (task is (string, string, List<object>))
                    {
                        (string command, string entity, List<object> list) = ((string, string, List<object>))task;

                        if (list.Any())
                        {
                            if (list[0] is Dictionary<string, object>)
                            {
                                List<Dictionary<string, object>> items = new List<Dictionary<string, object>>();
                                list.ForEach(item =>
                                {
                                    items.Add((Dictionary<string, object>)item);
                                });
                                task = (command, entity, items);
                            }
                            else if (list[0] is string)
                            {
                                List<string> items = new List<string>();
                                list.ForEach(item =>
                                {
                                    items.Add((string)item);
                                });
                                task = (command, entity, items);
                            }
                        }
                    }

                    // 根据拆箱类型进行增删改
                    if (task is (string, string, List<Dictionary<string, object>>))
                    {
                        (string command, string entity, List<Dictionary<string, object>> list) = ((string, string, List<Dictionary<string, object>>))task;

                        switch (command.ToLower())
                        {
                            case "insert":
                                result += insert(entity, list, client);
                                break;
                            case "delete":
                                result += delete(entity, list, client);
                                break;
                        }
                    }
                    else if (task is (string, string, Dictionary<string, object>, List<string>))
                    {
                        (string command, string entity, Dictionary<string, object> sets, List<string> where) = ((string, string, Dictionary<string, object>, List<string>))task;

                        switch (command.ToLower())
                        {
                            case "update":
                                result += update(entity, sets, where, client);
                                break;
                        }
                    }
                    else if (task is (string, string, List<Dictionary<string, object>>, List<string>))
                    {
                        (string command, string entity, List<Dictionary<string, object>> list, List<string> whereColumns) = ((string, string, List<Dictionary<string, object>>, List<string>))task;

                        switch (command.ToLower())
                        {
                            case "update":
                                result += update(entity, list, whereColumns, client);
                                break;
                        }
                    }
                    else if (task is (string, string, List<string>))
                    {
                        (string command, string entity, List<string> where) = ((string, string, List<string>))task;

                        switch (command.ToLower())
                        {
                            case "delete":
                                result += delete(entity, where, client);
                                break;
                        }
                    }
                });

                // 事务提交
                client.Ado.CommitTran();
            }
            catch (Exception ex)
            {
                client.Ado.RollbackTran();

                if (retry > 0)
                {
                    Thread.Sleep(1000);
                    result = batch(tasks, retry - 1);
                }
                else
                {
                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                    result = -1;
                }
            }

            return result;
        }

        /// <summary>
        /// 是否健康
        /// </summary>
        /// <returns>是否健康</returns>
        public virtual bool Health()
        {
            bool result = false;

            try
            {
                if (db != null)
                {
                    result = Client.Ado.GetInt("SELECT 1") > 0;
                }
            }
            catch { }

            return result;
        }
        public virtual async Task<bool> HealthAsync()
        {
            bool result = false;

            try
            {
                if (db != null)
                {
                    result = await Client.Ado.GetIntAsync("SELECT 1") > 0;
                }
            }
            catch { }

            return result;
        }

        /// <summary>
        /// 定时器
        /// </summary>
        /// <param name="sender">对象</param>
        /// <param name="e">事件</param>
        private void Timer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            DateTime timeout = DateTime.Now.AddMilliseconds(SessionTimeOut * -1);

            List<string> listRemove = new List<string>();

            foreach (string nextPageLink in Cache.Keys)
            {
                // 取得缓存记录
                (_, _, _, _, DateTime timestamp) = Cache[nextPageLink];

                // 判断是否超出期限范围
                if (timestamp < timeout)
                {
                    listRemove.Add(nextPageLink);
                }
            }

            if (listRemove.Any())
            {
                // 删除超出期限范围的记录
                foreach (string nextPageLink in listRemove)
                {
                    _ = Cache.TryRemove(nextPageLink, out _);
                }

                if (listRemove.Count == 0)
                {
                    // 停止
                    Timer.Enabled = false;
                    Timer.Elapsed -= Timer_Elapsed;
                }
            }
        }

        /// <summary>
        /// SQL文检索
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <param name="top">跳过件数</param>
        /// <param name="lines">每页记录数</param>
        /// <param name="nextPageLink">下一页指针</param>
        /// <param name="isCache">是否缓存</param>
        /// <returns>(总件数，页数，记录, 下一页指针)</returns>
        private (int, int, List<object>?, string?) fetch(string[] sql, int top, int lines, string? nextPageLink = null, bool isCache = true)
        {
            // 返回结果
            List<object>? records = null;

            int total = 0;
            int page = 1;

            // 获取下一页
            if (!string.IsNullOrEmpty(nextPageLink))
            {
                // 从缓存取分页记录
                if (Cache.ContainsKey(nextPageLink))
                {
                    // 从缓存中取得记录
                    (total, page, lines, List<object> record, _) = Cache[nextPageLink];
                    // 删除前页缓存
                    _ = Cache.TryRemove(nextPageLink, out _);

                    // 从缓存中获取
                    if (isCache)
                    {
                        if (record.Count > lines)
                        {
                            // 生成下一页
                            nextPageLink = Guid.NewGuid().ToString();
                            _ = Cache.TryAdd(nextPageLink, (total, page + 1, lines, record.Skip(lines).ToList(), DateTime.Now));
                        }
                        else
                        {
                            nextPageLink = null;
                        }

                        // 返回记录
                        records = record.Take(lines).ToList();
                    }
                    else if (total > page * lines)
                    {
                        // 生成下一页
                        nextPageLink = Guid.NewGuid().ToString();

                        // 返回记录
                        records = fetch(sql, 0, page, lines, ref total);
                        _ = Cache.TryAdd(nextPageLink, (total, page + 1, lines, new List<object>(), DateTime.Now));
                    }
                }
                else
                {
                    nextPageLink = null;
                    records = new List<object>();
                }
            }

            // 无数据的场合
            if (records == null)
            {
                DateTime start = DateTime.Now;
                var query = isCache ?
                    fetch(sql).Skip(top + ((page - 1) * lines)) :
                    fetch(sql, top, page, lines, ref total);

                // 首页的场合
                if (nextPageLink is null && isCache)
                {
                    total = query.Count();
                }

                // 分页
                if (total > page * lines)
                {
                    nextPageLink = Guid.NewGuid().ToString();
                    _ = Cache.TryAdd(nextPageLink, (total, page + 1, lines, isCache ? query.Skip(lines).ToList() : new List<object>(), DateTime.Now));
                }
                // 最终页
                else
                {
                    nextPageLink = null;
                    lines = total - (page - 1) * lines;
                }

                // 返回记录
                records = (isCache ? query.Take(lines) : query).ToList();
            }

            if (Timer.Enabled)
            {
                if (Cache.Count == 0)
                {
                    // 停止
                    Timer.Enabled = false;
                    Timer.Elapsed -= Timer_Elapsed;
                }
            }
            else if (Cache.Count > 0)
            {
                // 启动
                Timer.Elapsed += Timer_Elapsed;
                Timer.Enabled = true;
            }

            return (total, page, records, nextPageLink);
        }

        /// <summary>
        /// SQL文检索
        /// </summary>
        /// <param name="sql">SQL</param>
        /// <returns>结果</returns>
        private List<object> fetch(string[] sql)
            => Client.Ado.SqlQuery<dynamic>(string.Join(Environment.NewLine, sql));

        /// <summary>
        /// SQL文检索
        /// </summary>
        /// <param name="sql">SQL</param>
        /// <param name="top">跳过件数</param>
        /// <param name="page">页数</param>
        /// <param name="size">每页记录数</param>
        /// <param name="total">总件数</param>
        /// <returns></returns>
        private List<object> fetch(string[] sql, int top, int page, int size, ref int total)
            => Client.SqlQueryable<dynamic>(string.Join(Environment.NewLine, sql)).Skip(top).ToPageList(page, size, ref total);

        /// <summary>
        /// 分页检索
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="page">页数</param>
        /// <param name="size">每页记录数</param>
        /// <param name="total">总件数</param>
        /// <returns>结果</returns>
        private List<object> getPage(string entity, string? where, string? orderby, int page, int size, ref int total)
            => string.IsNullOrEmpty(orderby) ?
                Client.Queryable<dynamic>().AS(entity).Where(where).ToPageList(page, size, ref total) :
                Client.Queryable<dynamic>().AS(entity).Where(where).OrderBy($"{orderby}").ToPageList(page, size, ref total);
    }
}
