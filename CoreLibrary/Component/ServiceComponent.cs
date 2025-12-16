using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SqlSugar;
using System.Reflection;

namespace CoreLibrary.Component
{
    /// <summary>
    /// ServiceApi组件
    /// </summary>
    public class ServiceComponent : HttpComponent, IDbComponent
    {
        /// <summary>
        /// Request URL
        /// </summary>
        public new string? Url
        {
            get
            {
                string? url = base.Url;
                if (string.IsNullOrEmpty(url))
                {
                    url = Common.GetServiceUrl(Name);
                }

                return url;
            }
            set => base.Url = value;
        }

        /// <summary>
        /// 数据库名称
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 日期变换格式
        /// </summary>
        public string DateTimeFormatString { get; set; } = "yyyy-MM-dd HH:mm:ss.fff";

        /// <summary>
        /// 构造函数
        /// </summary>
        public ServiceComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public ServiceComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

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
                    // 数据库名称
                    ComponentSetting? setting = GetComponentSetting("Name");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Name = setting.Body!.Value;
                    }

                    // 日期变换格式
                    setting = GetComponentSetting("DateTimeFormatString");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        DateTimeFormatString = setting.Body!.Value;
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
        /// 类型转换
        /// </summary>
        /// <param name="list">对象集</param>
        /// <returns>转换实体</returns>
        public virtual List<TEntity>? ConvertTo<TEntity>(List<object> list)
        {
            List<TEntity>? result = new List<TEntity>();

            try
            {
                list.ForEach(t =>
                {
                    result.Add((TEntity)JsonConvert.DeserializeObject($"{t}", typeof(TEntity))!);
                });
            }
            catch
            {
                result = null;
            }

            return result;
        }

        /// <summary>
        /// 获取表的件数
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        public virtual int GetCount(string entity, string? where = null)
        {
            int result = 0;

            if (!string.IsNullOrEmpty(Url))
            {
                string url = $"{Url}/api/Count/{entity}?where={where}&db={Name}";
                JObject? request = Request(url);

                if (IsOK(request))
                {
                    result = int.Parse($"{request!.GetValue("Count")}");
                }
                else
                {
                    if (request != null)
                    {
                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {request?.ConvertJosn()}");
                    }
                    // 状态
                    State = "异常";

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

            return result;
        }
        public virtual Task<int> GetCountAsync(string entity, string? where = null)
            => Task.Run(() => GetCount(entity, where));

        /// <summary>
        /// 分页获取数据
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="page">页数</param>
        /// <param name="size">每页记录数</param>
        /// <returns>(总件数，记录>)</returns>
        public virtual (int, List<object>?) GetPage(string entity, string? where = null, string? orderby = null, int page = 1, int size = 100)
        {
            // 总件数
            int total = 0;

            // 返回结果
            List<object>? records = new List<object>();

            if (!string.IsNullOrEmpty(Url))
            {
                string url = $"{Url}/api/GetPage/{entity}?where={where}&orderby={orderby}&page={page}&size={size}&db={Name}";
                JObject? request = Request(url);

                if (IsOK(request))
                {
                    // 总件数
                    total = int.Parse($"{request!.GetValue("Total")}");
                    // 记录
                    records = request.GetValue("Records")!.ToList<object>();
                }
                else
                {
                    if (request != null)
                    {
                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {request?.ConvertJosn()}");
                    }
                    // 状态
                    State = "异常";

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

            return (total, records!);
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
        /// <returns>(总件数，页数，记录, 下一页指针>)</returns>
        public virtual (int, int, List<object>?, string?) Get(string entity, string? where = null, int top = 0, int lines = 999, string? orderby = null, string? nextPageLink = null, bool isCache = true)
        {
            // 返回结果
            List<object>? records = null;

            int total = 0;
            int page = 1;

            if (!string.IsNullOrEmpty(Url))
            {
                string url = $"{Url}/api/Get/{entity}?where={where}&orderby={orderby}&top={top}&lines={lines}&nextPageLink={nextPageLink}&isCache={isCache}&db={Name}";
                JObject? request = Request(url);

                if (IsOK(request))
                {
                    // 总件数
                    total = int.Parse($"{request!.GetValue("Total")}");
                    // 页数
                    page = int.Parse($"{request.GetValue("Page")}");
                    // 记录
                    records = request.GetValue("Records")!.ToList<object>();
                    // 下一页指针
                    nextPageLink = $"{request.GetValue("NextPageLink")}";
                }
                else
                {
                    if (request != null)
                    {
                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {request?.ConvertJosn()}");
                    }

                    // 状态
                    State = "异常";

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

            return (total, page, records, string.IsNullOrEmpty(nextPageLink) ? null : nextPageLink);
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
            // 返回结果
            List<object>? records = null;

            if (!string.IsNullOrEmpty(Url))
            {
                string url = $"{Url}/api/GetRecord/{entity}?where={where}&orderby={orderby}&db={Name}";
                JObject? request = Request(url);

                if (IsOK(request))
                {
                    // 记录
                    records = request!.GetValue("Records")!.ToList<object>();
                }
                else
                {
                    if (request != null)
                    {
                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {request?.ConvertJosn()}");
                    }

                    // 状态
                    State = "异常";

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

            return records ?? new List<object>();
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
            // 返回结果
            object? record = null;

            if (!string.IsNullOrEmpty(Url))
            {
                string url = $"{Url}/api/GetFirst/{entity}?where={where}&orderby={orderby}&db={Name}";
                JObject? request = Request(url);

                if (IsOK(request))
                {
                    // 记录
                    record = request!.GetValue("Record");
                }
                else
                {
                    if (request != null)
                    {
                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {request?.ConvertJosn()}");
                    }

                    // 状态
                    State = "异常";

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

            return record;
        }
        public virtual async Task<object> GetFirstAsync(string entity, string? where = null, string? orderby = null)
        {
            List<object> record = await GetRecodeAsync(entity, where, orderby);
            return record.Any() ? record[0] : Task.FromResult(default(dynamic));
        }

        /// <summary>
        /// SQL文检索
        /// </summary>
        /// <param name="sql">SQL文集</param>
        /// <param name="top">跳过件数</param>
        /// <param name="lines">每页记录数</param>
        /// <param name="nextPageLink">下一页指针</param>
        /// <param name="isCache">是否缓存</param>
        /// <param name="where">条件</param>
        /// <returns>(总件数，页数，记录, 下一页指针>)</returns>
        public virtual (int, int, List<object>?, string?) Fetch(string[] sql, int top = 0, int lines = 999, string? nextPageLink = null, bool isCache = true)
        {
            // 返回结果
            List<object>? records = null;

            int total = 0;
            int page = 1;

            if (!string.IsNullOrEmpty(Url))
            {
                string url = $"{Url}/api/Fetch?top={top}&lines={lines}&nextPageLink={nextPageLink}&isCache={isCache}&db={Name}";
                JObject? request = Request(HttpMethod.Post, url, sql);

                if (IsOK(request))
                {
                    // 总件数
                    total = int.Parse($"{request!.GetValue("Total")}");
                    // 页数
                    page = int.Parse($"{request.GetValue("Page")}");
                    // 记录
                    records = request.GetValue("Records")!.ToList<object>();
                    // 下一页指针
                    nextPageLink = $"{request.GetValue("NextPageLink")}";
                }
                else
                {
                    if (request != null)
                    {
                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {request?.ConvertJosn()}");
                    }

                    // 状态
                    State = "异常";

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
            else
            {
                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 未指定请求地址");

                // 状态
                State = "异常";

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

            return (total, page, records, string.IsNullOrEmpty(nextPageLink) ? null : nextPageLink);
        }
        public virtual async Task<(int, int, List<object>?, string?)> FetchAsync(string[] sql, int top = 0, int lines = 999, string? nextPageLink = null, bool isCache = true)
            => await Task.Run(() => Fetch(sql, top, lines, nextPageLink, isCache)).ConfigureAwait(false);

        /// <summary>
        /// 插入记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="list">记录<字段, 值></param>
        /// <param name="isReturnIdentity">True: 返回自增列; False: 返回件数</param>
        /// <returns>自增列/件数</returns>
        public virtual int Insert(string entity, List<Dictionary<string, object>> list, bool isReturnIdentity = false)
        {
            int count = 0;

            if (!string.IsNullOrEmpty(Url))
            {
                string url = $"{Url}/api/Insert/{entity}?isReturnIdentity={isReturnIdentity}&db={Name}";
                JObject? request = Request(HttpMethod.Put, url, list);

                if (IsOK(request))
                {
                    // 自增列/件数
                    count = int.Parse($"{request!.GetValue("Result")}");
                }
                else
                {
                    if (request != null)
                    {
                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {request?.ConvertJosn()}");
                    }

                    // 状态
                    State = "异常";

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
            else
            {
                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 未指定请求地址");

                // 状态
                State = "异常";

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

            return count;
        }
        public virtual async Task<int> InsertAsync(string entity, List<Dictionary<string, object>> list, bool isReturnIdentity = false)
            => await Task.Run(() => Insert(entity, list, isReturnIdentity)).ConfigureAwait(false);

        /// <summary>
        /// 插入记录(有实体)
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">记录<字段, 值></param>
        /// <param name="isReturnIdentity">True: 返回自增列; False: 返回件数</param>
        /// <returns>自增列/件数</returns>
        public virtual int Insert<TEntity>(List<TEntity> list, bool isReturnIdentity = false) where TEntity : class, new()
        {
            List<Dictionary<string, object>> recordes = new List<Dictionary<string, object>>();

            // 获取类型
            Type type = typeof(TEntity);

            // 请求内容解析
            PropertyInfo[] propertyInfo = type.GetProperties();

            // 遍历所有记录
            foreach (TEntity record in list)
            {
                // 项目集合
                Dictionary<string, object> dict = new Dictionary<string, object>();

                // 遍历所有属性
                foreach (PropertyInfo property in propertyInfo)
                {
                    // 获取偏移量属性
                    Attribute? attirbute = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == "SugarColumn");

                    if (attirbute != null)
                    {
                        // 获取IsIgnore属性
                        PropertyInfo? isIgnoreProperty = attirbute.GetType().GetProperties().FirstOrDefault(x => x.Name == "IsIgnore");
                        if (isIgnoreProperty != null)
                        {
                            // 获取IsIgnore属性值
                            object? isIgnore = isIgnoreProperty.GetValue(attirbute);

                            // 判断项目是否被忽略
                            if (isIgnore != null && (bool)isIgnore)
                            {
                                continue;
                            }

                        }
                    }

                    // 获取属性值 
                    object? value = property.GetValue(record);

                    if (value != null)
                    {
                        if (value.GetType() == typeof(DateTime))
                        {
                            dict.Add(property.Name, ((DateTime)value).ToString(DateTimeFormatString));
                        }
                        else if (value.GetType() == typeof(bool))
                        {
                            dict.Add(property.Name, (bool)value ? 1 : 0);
                        }
                        else
                        {
                            dict.Add(property.Name, value);
                        }
                    }
                }

                if (dict.Any())
                {
                    recordes.Add(dict);
                }
            }

            return Insert(type.Name, recordes, isReturnIdentity);
        }
        public virtual async Task<int> InsertAsync<TEntity>(List<TEntity> list, bool isReturnIdentity = false) where TEntity : class, new()
            => await Task.Run(() => Insert(list, isReturnIdentity)).ConfigureAwait(false);

        /// <summary>
        /// 更新记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="sets">更新内容</param>
        /// <param name="where">条件</param>
        /// <returns>件数</returns>
        public virtual int Update(string entity, Dictionary<string, object> sets, List<string> where)
        {
            List<Dictionary<string, object>> body = new List<Dictionary<string, object>>()
            {
                new Dictionary<string, object>()
                {
                    { "SetColumns", sets },
                    { "Where",where }
                }
            };

            return update(entity, body);
        }
        public virtual async Task<int> UpdateAsync(string entity, Dictionary<string, object> sets, List<string> where)
            => await Task.Run(() => Update(entity, sets, where)).ConfigureAwait(false);

        /// <summary>
        /// 更新记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="list">更新内容</param>
        /// <param name="whereColumns">条件</param>
        /// <returns>件数</returns>
        public virtual int Update(string entity, List<Dictionary<string, object>> list, List<string> whereColumns)
        {
            List<Dictionary<string, object>> body = new List<Dictionary<string, object>>()
            {
                new Dictionary<string, object>()
                {
                    { "SetColumns", list },
                    { "WhereColumns",whereColumns }
                }
            };

            return update(entity, body);
        }
        public virtual async Task<int> UpdateAsync(string entity, List<Dictionary<string, object>> list, List<string> whereColumns)
            => await Task.Run(() => Update(entity, list, whereColumns)).ConfigureAwait(false);

        /// <summary>
        /// 更新记录(有实体)
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">记录<字段, 值></param>
        /// <returns>件数</returns>
        public virtual int Update<TEntity>(List<TEntity> list) where TEntity : class, new()
        {
            List<Dictionary<string, object>> recordes = new List<Dictionary<string, object>>();
            List<string> whereColumns = new List<string>();

            // 获取类型
            Type type = typeof(TEntity);

            // 请求内容解析
            PropertyInfo[] propertyInfo = type.GetProperties();

            // 遍历所有记录
            foreach (TEntity record in list)
            {
                // 项目集合
                Dictionary<string, object> dict = new Dictionary<string, object>();

                // 遍历所有属性
                foreach (PropertyInfo property in propertyInfo)
                {
                    // 获取偏移量属性
                    Attribute? attirbute = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == "SugarColumn");

                    if (attirbute != null)
                    {
                        // 获取IsIgnore属性
                        PropertyInfo? isIgnoreProperty = attirbute.GetType().GetProperties().FirstOrDefault(x => x.Name == "IsIgnore");
                        if (isIgnoreProperty != null)
                        {
                            // 获取IsIgnore属性值
                            object? isIgnore = isIgnoreProperty.GetValue(attirbute);

                            // 判断项目是否被忽略
                            if (isIgnore != null && (bool)isIgnore)
                            {
                                continue;
                            }
                        }

                        // 获取IsPrimaryKey属性
                        PropertyInfo? isPrimaryKeyProperty = attirbute.GetType().GetProperties().FirstOrDefault(x => x.Name == "IsPrimaryKey");
                        if (isPrimaryKeyProperty != null && !whereColumns.Any(x => x == property.Name))
                        {
                            whereColumns.Add(property.Name);
                        }
                    }

                    // 获取属性值 
                    object? value = property.GetValue(record);

                    if (value != null)
                    {
                        if (value.GetType() == typeof(DateTime))
                        {
                            dict.Add(property.Name, ((DateTime)value).ToString(DateTimeFormatString));
                        }
                        //else if (value.GetType() == typeof(bool))
                        //{
                        //    dict.Add(property.Name, (bool)value ? 1 : 0);
                        //}
                        else
                        {
                            dict.Add(property.Name, value);
                        }
                    }
                }

                if (dict.Any())
                {
                    recordes.Add(dict);
                }
            }

            List<Dictionary<string, object>> body = new List<Dictionary<string, object>>()
            {
                new Dictionary<string, object>()
                {
                    { "SetColumns", recordes },
                    { "WhereColumns",whereColumns }
                }
            };

            return update(type.Name, body);
        }
        public virtual async Task<int> UpdateAsync<TEntity>(List<TEntity> list) where TEntity : class, new()
            => await Task.Run(() => Update(list)).ConfigureAwait(false);

        /// <summary>
        /// 更新记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="list">更新内容</param>
        /// <returns>件数</returns>
        private int update(string entity, List<Dictionary<string, object>> list)
        {
            int count = 0;

            if (!string.IsNullOrEmpty(Url))
            {
                string url = $"{Url}/api/Update/{entity}?db={Name}";
                JObject? request = Request(HttpMethod.Patch, url, list);

                if (IsOK(request))
                {
                    // 件数
                    count = int.Parse($"{request!.GetValue("Count")}");
                }
                else
                {
                    if (request != null)
                    {
                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {request?.ConvertJosn()}");
                    }

                    // 状态
                    State = "异常";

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

            return count;
        }

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="whereColumns">条件<字段, 值></param>
        /// <returns>件数</returns>
        public virtual int Delete(string entity, List<Dictionary<string, object>> whereColumns)
        {
            int count = 0;

            if (!string.IsNullOrEmpty(Url))
            {
                string url = $"{Url}/api/Delete/{entity}?db={Name}";
                JObject? request = Request(HttpMethod.Delete, url, whereColumns);

                if (IsOK(request))
                {
                    // 件数
                    count = int.Parse($"{request!.GetValue("Count")}");
                }
                else
                {
                    if (request != null)
                    {
                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {request?.ConvertJosn()}");
                    }

                    // 状态
                    State = "异常";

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

            return count;
        }
        public virtual async Task<int> DeleteAsync(string entity, List<Dictionary<string, object>> list)
            => await Task.Run(() => Delete(entity, list)).ConfigureAwait(false);

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <returns>件数</returns>
        public virtual int Delete(string entity, List<string> where)
        {
            int count = 0;

            if (!string.IsNullOrEmpty(Url))
            {
                string url = $"{Url}/api/Delete/{entity}?db={Name}";

                List<Dictionary<string, object>> whereColumns = new List<Dictionary<string, object>>();

                for (int i = 0; i < where.Count; i++)
                {
                    whereColumns.Add(new Dictionary<string, object>()
                    {
                        { $"#{i}", where[i] }
                    });
                }

                JObject? request = Request(HttpMethod.Delete, url, whereColumns);

                if (IsOK(request))
                {
                    // 件数
                    count = int.Parse($"{request!.GetValue("Count")}");
                }
                else
                {
                    if (request != null)
                    {
                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {request?.ConvertJosn()}");
                    }

                    // 状态
                    State = "异常";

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

            return count;
        }
        public virtual async Task<int> DeleteAsync(string entity, List<string> where)
            => await Task.Run(() => Delete(entity, where)).ConfigureAwait(false);

        /// <summary>
        /// 执行SQL处理
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <returns>被处理件数</returns>
        public virtual int Execute(string[] sql)
        {
            int count = 0;

            if (!string.IsNullOrEmpty(Url))
            {
                string url = $"{Url}/api/Execute?db={Name}";
                JObject? request = Request(HttpMethod.Post, url, sql);

                if (IsOK(request))
                {
                    // 件数
                    count = int.Parse($"{request!.GetValue("Count")}");
                }
                else
                {
                    if (request != null)
                    {
                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {request?.ConvertJosn()}");
                    }

                    // 状态
                    State = "异常";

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

            return count;
        }
        public virtual async Task<int> ExecuteAsync(string[] sql)
            => await Task.Run(() => Execute(sql)).ConfigureAwait(false);

        /// <summary>
        /// 执行SQL处理
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <returns>被处理件数</returns>
        public virtual int Batch(List<string> sqls)
        {
            int count = 0;

            if (!string.IsNullOrEmpty(Url))
            {
                string url = $"{Url}/api/Batch?db={Name}";
                JObject? request = Request(HttpMethod.Post, url, sqls);

                if (IsOK(request))
                {
                    // 件数
                    count = int.Parse($"{request!.GetValue("Count")}");
                }
                else
                {
                    if (request != null)
                    {
                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {request?.ConvertJosn()}");
                    }

                    // 状态
                    State = "异常";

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

            return count;
        }
        public virtual async Task<int> BatchAsync(List<string> sqls)
            => await Task.Run(() => Batch(sqls)).ConfigureAwait(false);

        /// <summary>
        /// 批处理
        /// </summary>
        /// <param name="tasks">处理任务列表</param>
        /// <returns>被处理件数</returns>
        public virtual int Batch(List<object> tasks)
        {
            int count = 0;

            if (!string.IsNullOrEmpty(Url))
            {
                List<object> body = new List<object>();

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
                            case "delete":
                                body.Add(new
                                {
                                    Command = command,
                                    Entity = entity,
                                    Body = list
                                });
                                break;
                        }
                    }
                    else if (task is (string, string, Dictionary<string, object>, List<string>))
                    {
                        (string command, string entity, Dictionary<string, object> sets, List<string> where) = ((string, string, Dictionary<string, object>, List<string>))task;

                        switch (command.ToLower())
                        {
                            case "update":
                                body.Add(new
                                {
                                    Command = command,
                                    Entity = entity,
                                    Body = new Dictionary<string, object>()
                                    {
                                        { "SetColumns", sets },
                                        { "Where",where }
                                    }
                                });
                                break;
                        }
                    }
                    else if (task is (string, string, List<Dictionary<string, object>>, List<string>))
                    {
                        (string command, string entity, List<Dictionary<string, object>> list, List<string> whereColumns) = ((string, string, List<Dictionary<string, object>>, List<string>))task;

                        switch (command.ToLower())
                        {
                            case "update":
                                body.Add(new
                                {
                                    Command = command,
                                    Entity = entity,
                                    Body = new Dictionary<string, object>()
                                    {
                                        { "SetColumns", list },
                                        { "WhereColumns",whereColumns }
                                    }
                                });
                                break;
                        }
                    }
                    else if (task is (string, string, List<string>))
                    {
                        (string command, string entity, List<string> where) = ((string, string, List<string>))task;

                        switch (command.ToLower())
                        {
                            case "delete":
                                List<Dictionary<string, object>> list = new List<Dictionary<string, object>>();

                                for (int i = 0; i < where.Count; i++)
                                {
                                    list.Add(new Dictionary<string, object>()
                                    {
                                        { $"#{i}", where[i] }
                                    });
                                }

                                body.Add(new
                                {
                                    Command = command,
                                    Entity = entity,
                                    Body = list
                                });
                                break;
                        }
                    }
                });

                string url = $"{Url}/api/Batch?db={Name}";
                JObject? request = Request(HttpMethod.Patch, url, body);

                if (IsOK(request))
                {
                    // 件数
                    count = int.Parse($"{request!.GetValue("Count")}");
                }
                else
                {
                    if (request != null)
                    {
                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {request?.ConvertJosn()}");
                    }

                    // 状态
                    State = "异常";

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

            return count;
        }
        public virtual async Task<int> BatchAsync(List<object> tasks)
            => await Task.Run(() => Batch(tasks)).ConfigureAwait(false);

        /// <summary>
        /// 是否健康
        /// </summary>
        /// <returns>是否健康</returns>
        public virtual bool Health()
        {
            bool result = false;

            if (!string.IsNullOrEmpty(Url))
            {
                string url = $"{Url}/Health";
                JObject? request = Request(url);

                if (IsOK(request))
                {
                    result = true;
                }
                else
                {
                    if (request != null)
                    {
                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {  request?.ConvertJosn()}");
                    }
                    // 状态
                    State = "异常";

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

            return result;
        }
        public virtual async Task<bool> HealthAsync() => await Task.Run(() => Health());
    }
}
