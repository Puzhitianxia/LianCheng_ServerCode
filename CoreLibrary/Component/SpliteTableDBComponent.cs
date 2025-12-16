using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using SqlSugar;
using System.Reflection;
using System.Text;

namespace CoreLibrary.Component
{
    /// <summary>
    /// 分表数据库组件
    /// </summary>
    public class SpliteTableDBComponent : DbComponent
    {
        /// <summary>
        /// 分表格式
        /// </summary>
        public string Schema { get; set; } = "{year}{month}{day}_{entity}";

        /// <summary>
        /// 创建时间字段
        /// </summary>
        public string CreateTime { get; set; } = "CreateTime";

        /// <summary>
        /// 更新时间字段
        /// </summary>
        public string UpdateTime { get; set; } = "UpdateTime";

        /// <summary>
        /// 分表单位
        ///   1y1m1d
        /// </summary>
        public string Increment { get; set; } = "1y";

        /// <summary>
        /// 默认开始范围
        /// </summary>
        private DateTime DefaultStart => new DateTime(DateTime.Now.Year, 1, 1);

        /// <summary>
        /// 默认结束范围
        /// </summary>
        private DateTime DefaultEnd => new DateTime(DateTime.Now.Year, 12, 31);

        /// <summary>
        /// 构造函数
        /// </summary>
        public SpliteTableDBComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public SpliteTableDBComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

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
                    // 分表格式
                    ComponentSetting? setting = GetComponentSetting("Schema");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Schema = setting.Body!.Value;
                    }

                    // 创建时间字段
                    setting = GetComponentSetting("CreateTime");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        CreateTime = setting.Body!.Value;
                    }

                    // 更新时间字段
                    setting = GetComponentSetting("UpdateTime");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        UpdateTime = setting.Body!.Value;
                    }

                    // 分表单位
                    setting = GetComponentSetting("Increment");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Increment = setting.Body!.Value;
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
        /// 取得表的件数
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <returns>件数</returns>
        public override int GetCount(string entity, string? where = null)
            => GetCount(entity, where, null, null);

        /// <summary>
        /// 取得表的件数
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="start">开始范围</param>
        /// <param name="end">结束范围</param>
        /// <returns>件数</returns>
        public virtual int GetCount(string entity, string? where = null, object? start = null, object? end = null)
        {
            DateTime from = ConvertSplitField(start) ?? DefaultStart;
            DateTime to = ConvertSplitField(end) ?? DefaultEnd;
            List<(string, int)> tasks = new List<(string, int)>();
            string? schema = null;
            SqlSugarClient client = Client;

            // 装配任务
            for (DateTime dt = from; dt < to.AddDays(1); dt = IncrementDT(dt))
            {
                string format = FromatSchema(entity, dt);
                if (format != schema)
                {
                    tasks.Add((format, 0));
                    schema = format;
                }
            }
            // 分表获取件数
            for (int i = 0; i < tasks.Count; i++)
            {
                tasks[i] = (tasks[i].Item1, client.Queryable<dynamic>().AS(tasks[i].Item1).Where(where).Count());
            }

            return tasks.Sum(t => t.Item2);
        }
        public virtual async Task<int> GetCountAsync(string entity, string? where = null, object? start = null, object? end = null)
            => await Task.Run(() => GetCount(entity, where, start, end)).ConfigureAwait(false);

        /// <summary>
        /// 分页获取数据
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="page">页数</param>
        /// <param name="size">每页记录数</param>
        /// <returns>(总件数，记录)</returns>
        public override (int, List<object>?) GetPage(string entity, string? where = null, string? orderby = null, int page = 1, int size = 100)
            => base.GetPage(FromatSchema(entity), where, orderby, page, size);

        /// <summary>
        /// 分页获取数据
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="page">页数</param>
        /// <param name="size">每页记录数</param>
        /// <param name="start">开始范围</param>
        /// <param name="end">结束范围</param>
        /// <returns>(总件数，记录)</returns>
        public virtual (int, List<object>?) GetPage(string entity, string? where = null, string? orderby = null, int page = 1, int size = 100, object? start = null, object? end = null)
        {
            List<object>? result = null;
            DateTime from = ConvertSplitField(start) ?? DefaultStart;
            DateTime to = ConvertSplitField(end) ?? DefaultEnd;
            StringBuilder query = new StringBuilder();
            string? schema = null;

            for (DateTime dt = from; dt < to.AddDays(1); dt = IncrementDT(dt))
            {
                string format = FromatSchema(entity, dt);
                if (format != schema)
                {
                    if (!string.IsNullOrEmpty(schema))
                    {
                        query.Append($" union ");
                    }

                    query.Append($"select * from {format}");
                    query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");
                    query.Append($" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}");
                    schema = format;
                }
            }

            StringBuilder sql = new StringBuilder();
            sql.Append($"select * from (");
            sql.Append(query.ToString());
            sql.Append($") `$temp%records`");
            sql.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");
            sql.Append($" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}");
            sql.Append($" limit {(page - 1) * size}, {size}");

            result = query.Length > 0 ? Client.Ado.SqlQuery<dynamic>(string.Join(Environment.NewLine, sql)) : null;
            return (result?.Count ?? 0, result);
        }
        public virtual async Task<(int, List<object>?)> GetPageAsync(string entity, string? where = null, string? orderby = null, int page = 1, int size = 100, object? start = null, object? end = null)
            => await Task.Run(() => GetPage(entity, where, orderby, page, size, start, end)).ConfigureAwait(false);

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
        public override (int, int, List<object>?, string?) Get(string entity, string? where = null, int top = 0, int lines = 999, string? orderby = null, string? nextPageLink = null, bool isCache = true)
            => base.Get(FromatSchema(entity), where, top, lines, orderby, nextPageLink, isCache);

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
        /// <param name="start">开始范围</param>
        /// <param name="end">结束范围</param>
        /// <returns>(总件数，页数，记录, 下一页指针)</returns>
        public virtual (int, int, List<object>?, string?) Get(string entity, string? where = null, int top = 0, int lines = 999, string? orderby = null, string? nextPageLink = null, bool isCache = true, object? start = null, object? end = null)
        {
            DateTime from = ConvertSplitField(start) ?? DefaultStart;
            DateTime to = ConvertSplitField(end) ?? DefaultEnd;
            List<DateTime> dates = new List<DateTime>();
            StringBuilder query = new StringBuilder();
            string? schema = null;

            for (DateTime dt = from; dt < to.AddDays(1); dt = IncrementDT(dt))
            {
                string format = FromatSchema(entity, dt);
                if (format != schema)
                {
                    if (!string.IsNullOrEmpty(schema))
                    {
                        query.Append($" union ");
                    }

                    query.Append($"select * from {format}");
                    query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");
                    query.Append($" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}");
                    schema = format;
                }
            }

            StringBuilder sql = new StringBuilder();
            sql.Append($"select * from (");
            sql.Append(query.ToString());
            sql.Append($") `$temp%records`");
            sql.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");
            sql.Append($" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}");

            return query.Length > 0 ? base.Fetch([sql.ToString()], top, lines, nextPageLink, isCache) : (0, 0, null, null);
        }
        public virtual async Task<(int, int, List<object>?, string?)> GetAsync(string entity, string? where = null, int top = 0, int lines = 999, string? orderby = null, string? nextPageLink = null, bool isCache = true, object? start = null, object? end = null)
            => await Task.Run(() => Get(entity, where, top, lines, orderby, nextPageLink, isCache, start, end)).ConfigureAwait(false);

        /// <summary>
        /// 获取数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <returns>记录</returns>
        public override List<object> GetRecode(string entity, string? where = null, string? orderby = null)
            => base.GetRecode(FromatSchema(entity), where, orderby);

        /// <summary>
        /// 获取数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="start">开始范围</param>
        /// <param name="end">结束范围</param>
        /// <returns>记录</returns>
        public virtual List<object> GetRecode(string entity, string? where = null, string? orderby = null, object? start = null, object? end = null)
        {
            DateTime from = ConvertSplitField(start) ?? DefaultStart;
            DateTime to = ConvertSplitField(end) ?? DefaultEnd;
            StringBuilder query = new StringBuilder();
            string? schema = null;

            for (DateTime dt = from; dt < to.AddDays(1); dt = IncrementDT(dt))
            {
                string format = FromatSchema(entity, dt);
                if (format != schema)
                {
                    if (!string.IsNullOrEmpty(schema))
                    {
                        query.Append($" union ");
                    }

                    query.Append($"select * from {format}");
                    query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");
                    query.Append($" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}");
                    schema = format;
                }
            }

            StringBuilder sql = new StringBuilder();
            sql.Append($"select * from (");
            sql.Append(query.ToString());
            sql.Append($") `$temp%records`");
            sql.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");
            sql.Append($" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}");

            return query.Length > 0 ? Client.Ado.SqlQuery<dynamic>(string.Join(Environment.NewLine, sql)) : new List<object>();
        }
        public virtual async Task<List<object>> GetRecodeAsync(string entity, string? where = null, string? orderby = null, object? start = null, object? end = null)
            => await Task.Run(() => GetRecode(entity, where, orderby, start, end)).ConfigureAwait(false);

        /// <summary>
        /// 获取一条数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <returns>记录</returns>
        public override object? GetFirst(string entity, string? where = null, string? orderby = null)
            => base.GetFirst(FromatSchema(entity), where, orderby);
        public override async Task<object> GetFirstAsync(string entity, string? where = null, string? orderby = null)
            => await base.GetFirstAsync(FromatSchema(entity), where, orderby).ConfigureAwait(false);

        /// <summary>
        /// 获取一条数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="start">开始范围</param>
        /// <param name="end">结束范围</param>
        /// <returns>记录</returns>
        public virtual object? GetFirst(string entity, string? where = null, string? orderby = null, object? start = null, object? end = null)
        {
            object? result = null;
            DateTime from = ConvertSplitField(start) ?? DefaultStart;
            DateTime to = ConvertSplitField(end) ?? DefaultEnd;
            string? schema = null;

            for (DateTime dt = from; dt < to.AddDays(1); dt = IncrementDT(dt))
            {
                string format = FromatSchema(entity, dt);
                if (format != schema)
                {
                    object? obj = base.GetFirst(format, where, orderby);
                    if (obj != result)
                    {
                        result = obj;
                        break;
                    }
                }
            }
            return result;
        }
        public virtual async Task<object?> GetFirstAsync(string entity, string? where = null, string? orderby = null, object? start = null, object? end = null)
            => await Task.Run(() => GetFirst(entity, where, orderby, start, end)).ConfigureAwait(false);

        /// <summary>
        /// 插入记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="list">记录<字段, 值></param>
        /// <param name="isReturnIdentity">True: 返回自增列; False: 返回件数</param>
        /// <returns>件数</returns>
        public override int Insert(string entity, List<Dictionary<string, object>> list, bool isReturnIdentity = false)
            => insert(entity, list, isReturnIdentity: isReturnIdentity);
        public override async Task<int> InsertAsync(string entity, List<Dictionary<string, object>> list, bool isReturnIdentity = false)
            => await Task.Run(() => insert(entity, list, isReturnIdentity: isReturnIdentity)).ConfigureAwait(false);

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
            int result = 0;

            if (client == null)
            {
                client = Client;
            }

            try
            {
                DateTime now = DateTime.Now;

                // 事务开始
                client.Ado.BeginTran();

                foreach (Dictionary<string, object> item in list)
                {
                    if (!item.TryGetValue(CreateTime, out object? dtField))
                    {
                        dtField = now;
                        item.Add(CreateTime, now);
                    }

                    IInsertable<Dictionary<string, object>> insert = client.Insertable(item).AS(FromatSchema(entity, ConvertSplitField(dtField)));

                    if (isReturnIdentity)
                    {
                        if (result == 0)
                        {
                            result = insert.ExecuteReturnIdentity();
                        }
                        else
                        {
                            _ = insert.ExecuteReturnIdentity();
                        }
                    }
                    else
                    {
                        result += insert.ExecuteCommand();
                    }
                }

                // 事务提交
                client.Ado.CommitTran();
            }
            catch (Exception ex)
            {
                client.Ado.RollbackTran();

                if (retry > 0)
                {
                    Thread.Sleep(1000);
                    result = insert(entity, list, client, isReturnIdentity, retry - 1);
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
        /// 插入记录(有实体)
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">记录</param>
        /// <returns>件数</returns>
        public override int Insert<TEntity>(List<TEntity> list, bool isReturnIdentity = false)
            => insert(list, isReturnIdentity: isReturnIdentity);
        public override async Task<int> InsertAsync<TEntity>(List<TEntity> list, bool isReturnIdentity = false)
            => await Task.Run(() => insert(list, isReturnIdentity: isReturnIdentity)).ConfigureAwait(false);

        /// <summary>
        /// 插入记录(有实体)
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">记录</param>
        /// <param name="isReturnIdentity">True: 返回自增列; False: 返回件数</param>
        /// <param name="retry">重试次数</param>
        /// <returns>件数</returns>
        private int insert<TEntity>(List<TEntity> list, bool isReturnIdentity = false, int retry = 3)
        {
            // 获取实体类型
            Type type = typeof(TEntity);
            // 获取表名
            SugarTable? tableAttribute = type.GetCustomAttribute<SugarTable>();
            string entity = tableAttribute != null ? tableAttribute.TableName : type.Name;

            List<Dictionary<string, object>> records = new List<Dictionary<string, object>>();

            // 获取项目
            PropertyInfo[] properties = type.GetProperties();

            for (int i = 0; i < list.Count; i++)
            {
                Dictionary<string, object> record = new Dictionary<string, object>();
                foreach (PropertyInfo property in properties)
                {
                    // 获取列名
                    SugarColumn? attribut = property.GetCustomAttribute<SugarColumn>();
                    string column = attribut != null ? attribut.ColumnName : property.Name;
                    // 获取值
                    object? value = property.GetValue(list[i]);

                    if (value != null)
                    {
                        // 跳过为空的自增项目
                        if (attribut != null && attribut.IsIdentity)
                        {
                            if ($"{value}" == "0")
                            {
                                continue;
                            }
                        }
                        // 跳过最小时间项目
                        else if (value is DateTime datetime && datetime == DateTime.MinValue)
                        {
                            continue;
                        }
                        // 追加插入值
                        record.Add(column, value);
                    }
                }
                records.Add(record);
            }
            return insert(entity, records, isReturnIdentity: isReturnIdentity);
        }

        /// <summary>
        /// 更新记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="sets">更新内容</param>
        /// <param name="where">条件</param>
        /// <returns>件数</returns>
        public override int Update(string entity, Dictionary<string, object> sets, List<string> where)
            => Update(entity, sets, where, null, null);
        public override async Task<int> UpdateAsync(string entity, Dictionary<string, object> sets, List<string> where)
            => await UpdateAsync(entity, sets, where, null, null).ConfigureAwait(false);

        /// <summary>
        /// 更新记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="sets">更新内容</param>
        /// <param name="where">条件</param>
        /// <param name="start">开始范围</param>
        /// <param name="end">结束范围</param>
        /// <returns>件数</returns>
        public virtual int Update(string entity, Dictionary<string, object> sets, List<string> where, object? start = null, object? end = null)
        {
            DateTime from = ConvertSplitField(start) ?? DefaultStart;
            DateTime to = ConvertSplitField(end) ?? DefaultEnd;
            List<object> tasks = new List<object>();
            string? schema = null;
            DateTime now = DateTime.Now;

            // 装配任务
            for (DateTime dt = from; dt < to.AddDays(1); dt = IncrementDT(dt))
            {
                string format = FromatSchema(entity, dt);
                if (format != schema)
                {
                    if (!string.IsNullOrEmpty(UpdateTime))
                    {
                        // 获取更新时间
                        _ = sets.TryGetValue(UpdateTime, out object? update);

                        if (update == null)
                        {
                            update = now;
                        }
                        sets[UpdateTime] = update;
                    }

                    tasks.Add(("update", format, sets, where));
                }
            }
            // 执行批处理
            return base.Batch(tasks);
        }
        public virtual async Task<int> UpdateAsync(string entity, Dictionary<string, object> sets, List<string> where, object? start = null, object? end = null)
            => await Task.Run(() => Update(entity, sets, where, start, end)).ConfigureAwait(false);

        /// <summary>
        /// 更新记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="list">更新内容</param>
        /// <param name="whereColumns">条件</param>
        /// <returns>件数</returns>
        public override int Update(string entity, List<Dictionary<string, object>> list, List<string> whereColumns)
        {
            List<object> tasks = new List<object>();
            DateTime now = DateTime.Now;

            foreach (Dictionary<string, object> record in list)
            {
                if (!string.IsNullOrEmpty(UpdateTime))
                {
                    // 更新时间
                    _ = record.TryGetValue(UpdateTime, out object? update);

                    if (update == null)
                    {
                        update = now;
                    }
                    record[UpdateTime] = update;
                }

                // 时间戳
                if (!record.TryGetValue(CreateTime, out object? create))
                {
                    if (create == null)
                    {
                        create = now;
                    }
                    record[CreateTime] = create;
                }
                if (!whereColumns.Contains(CreateTime))
                {
                    whereColumns.Add(CreateTime);
                }

                string format = FromatSchema(entity, create is string str ? DateTime.Parse(str) : (DateTime)create);
                tasks.Add(("update", format, new List<Dictionary<string, object>> { record }, whereColumns));
            }

            // 执行批处理
            return base.Batch(tasks);
        }
        public override async Task<int> UpdateAsync(string entity, List<Dictionary<string, object>> list, List<string> whereColumns)
            => await Task.Run(() => Update(entity, list, whereColumns)).ConfigureAwait(false);

        /// <summary>
        /// 更新记录(有实体)
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">记录</param>
        /// <returns>件数</returns>
        public override int Update<TEntity>(List<TEntity> list)
        {
            // 获取实体类型
            Type type = typeof(TEntity);
            // 获取表名
            SugarTable? tableAttribute = type.GetCustomAttribute<SugarTable>();
            string schema = tableAttribute != null ? tableAttribute.TableName : type.Name;
            // 获取项目
            PropertyInfo[] properties = type.GetProperties();
            List<object> tasks = new List<object>();
            DateTime now = DateTime.Now;

            for (int i = 0; i < list.Count; i++)
            {
                string entity = FromatSchema(schema);
                Dictionary<string, object> sets = new Dictionary<string, object>();
                List<string> whereColumns = new List<string>();

                foreach (PropertyInfo property in properties)
                {
                    // 获取列名
                    SugarColumn? attribut = property.GetCustomAttribute<SugarColumn>();
                    string column = attribut != null ? attribut.ColumnName : property.Name;
                    // 获取值
                    object? value = property.GetValue(list[i]);

                    // 时间戳
                    if (column.Equals(CreateTime, StringComparison.OrdinalIgnoreCase))
                    {
                        whereColumns.Add(column);
                        if (value != null)
                        {
                            entity = FromatSchema(schema, (DateTime)value);
                        }
                    }
                    // 更新时间
                    else if (column.Equals(UpdateTime, StringComparison.OrdinalIgnoreCase))
                    {
                        value = value ?? now;
                    }

                    if (value != null)
                    {
                        // 主键
                        if ((attribut?.IsPrimaryKey ?? false))
                        {
                            whereColumns.Add(column);
                        }

                        // 跳过最小时间项目
                        if (value is DateTime datetime && datetime == DateTime.MinValue)
                        {
                            continue;
                        }

                        // 追加变更值
                        sets.Add(column, value);
                    }
                }
                tasks.Add(("update", entity, new List<Dictionary<string, object>> { sets }, whereColumns));
            }
            // 批处理执行插入记录
            return base.Batch(tasks);
        }
        public override async Task<int> UpdateAsync<TEntity>(List<TEntity> list)
            => await Task.Run(() => Update(list)).ConfigureAwait(false);

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="whereColumns">条件<字段, 值></param>
        /// <returns>件数</returns>
        public override int Delete(string entity, List<Dictionary<string, object>> whereColumns)
            => Delete(entity, whereColumns, null, null);
        public override async Task<int> DeleteAsync(string entity, List<Dictionary<string, object>> whereColumns)
            => await DeleteAsync(entity, whereColumns, null, null).ConfigureAwait(false);

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="whereColumns">条件<字段, 值></param>
        /// <param name="start">开始范围</param>
        /// <param name="end">结束范围</param>
        /// <returns>件数</returns>
        public virtual int Delete(string entity, List<Dictionary<string, object>> whereColumns, object? start = null, object? end = null)
        {
            DateTime from = ConvertSplitField(start) ?? DefaultStart;
            DateTime to = ConvertSplitField(end) ?? DefaultEnd;
            List<object> tasks = new List<object>();
            string? schema = null;
            DateTime now = DateTime.Now;

            foreach (Dictionary<string, object> where in whereColumns)
            {
                // 时间戳
                if (where.TryGetValue(CreateTime, out object? create))
                {
                    string format = FromatSchema(entity, create is string str ? DateTime.Parse(str) : (DateTime)create);
                    tasks.Add(("delete", format, new List<Dictionary<string, object>> { where }));
                }
                else
                {
                    // 装配任务
                    for (DateTime dt = from; dt < to.AddDays(1); dt = IncrementDT(dt))
                    {
                        string format = FromatSchema(entity, dt);
                        if (format != schema)
                        {
                            tasks.Add(("delete", format, new List<Dictionary<string, object>> { where }));
                        }
                    }
                }
            }

            // 执行批处理
            return base.Batch(tasks);
        }
        public virtual async Task<int> DeleteAsync(string entity, List<Dictionary<string, object>> whereColumns, object? start = null, object? end = null)
            => await Task.Run(() => Delete(entity, whereColumns, start, end)).ConfigureAwait(false);

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <returns>件数</returns>
        public override int Delete(string entity, List<string> where)
            => Delete(FromatSchema(entity), where, null, null);
        public override async Task<int> DeleteAsync(string entity, List<string> where)
            => await DeleteAsync(entity, where, null, null).ConfigureAwait(false);

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="start">开始范围</param>
        /// <param name="end">结束范围</param>
        /// <returns>件数</returns>
        public virtual int Delete(string entity, List<string> where, object? start = null, object? end = null)
        {
            DateTime from = ConvertSplitField(start) ?? DefaultStart;
            DateTime to = ConvertSplitField(end) ?? DefaultEnd;
            List<object> tasks = new List<object>();
            string? schema = null;

            // 装配任务
            for (DateTime dt = from; dt < to.AddDays(1); dt = IncrementDT(dt))
            {
                string format = FromatSchema(entity, dt);
                if (format != schema)
                {
                    tasks.Add(("delete", format, where));
                }
            }
            // 执行批处理
            return base.Batch(tasks);
        }
        public virtual async Task<int> DeleteAsync(string entity, List<string> where, object? start = null, object? end = null)
            => await Task.Run(() => Delete(entity, where)).ConfigureAwait(false);

        /// <summary>
        /// 格式化表名
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="date">时间戳</param>
        /// <returns>表名</returns>
        public virtual string FromatSchema(string entity, DateTime? date = null)
        {
            DateTime now = date ?? DateTime.Now;
            string year = now.ToString("yyyy");
            string month = now.ToString("MM");
            string day = now.ToString("dd");
            return Schema
                .Replace("{year}", year, StringComparison.OrdinalIgnoreCase)
                .Replace("{month}", month, StringComparison.OrdinalIgnoreCase)
                .Replace("{day}", day, StringComparison.OrdinalIgnoreCase)
                .Replace("{entity}", entity, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 分表字段转换
        /// </summary>
        /// <param name="dt">分表字段</param>
        /// <returns></returns>
        private DateTime? ConvertSplitField(object? dt)
        {
            DateTime? field = null;

            if (dt is DateTime date)
            {
                field = date;
            }
            else if (dt is string str)
            {
                _ = DateTime.TryParse(str, out DateTime parse);
                field = parse;
            }
            return field;
        }

        /// <summary>
        ///  自增时间
        /// </summary>
        /// <param name="dt">时间</param>
        /// <returns></returns>
        private DateTime IncrementDT(DateTime dt)
        {
            // 提取数值和单位
            var matches = System.Text.RegularExpressions.Regex.Matches(Increment.ToLower(), @"(\d+)\s*([ymd])");

            foreach (System.Text.RegularExpressions.Match match in matches)
            {
                if (match.Success)
                {
                    _ = int.TryParse(match.Groups[1].Value, out int dec);
                    string unit = match.Groups[2].Value;

                    switch (unit)
                    {
                        case "y":
                            dt = dt.AddYears(dec);
                            break;
                        case "m":
                            dt = dt.AddMinutes(dec);
                            break;
                        case "d":
                            dt = dt.AddDays(dec);
                            break;
                    }
                }
            }
            return dt;
        }
    }
}
