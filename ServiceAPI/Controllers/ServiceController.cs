using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json.Linq;
using ServiceAPI.Common;
using SqlSugar;
using System.Collections.Concurrent;
using System.Text;
using System.Timers;

namespace ServiceAPI.Controllers
{
    [ApiController]
    [Route("api")]
    public class ServiceController : ControllerBase
    {
        /// <summary>
        /// 日志
        /// </summary>
        private ILogger? log { get; set; }

        /// <summary>
        /// DB连接
        /// </summary>
        //private SqlSugarClient db => Unities.GetDb().CopyNew();

        /// <summary>
        /// 集控检索缓存 <NextPageLink, (Count, Page, Lines, Records, SessionTimeOut)>
        /// </summary>
        public static ConcurrentDictionary<string, (int, int, int, List<object>, DateTime)> Cache { get; set; } = new ConcurrentDictionary<string, (int, int, int, List<object>, DateTime)>();

        /// <summary>
        /// 计时器
        /// </summary>
        public static System.Timers.Timer Timer = new System.Timers.Timer()
        {
            Interval = 60 * 1000 // 1m
        };

        /// <summary>
        /// 默认10 m
        /// </summary>
        public static long SessionTimeOut = 10 * 60 * 1000;

        /// <summary>
        /// 构造方法
        /// </summary>
        /// <param name="logger">Logger</param>
        public ServiceController(ILogger<ServiceController> logger)
        {
            log = logger;
        }

        /// <summary>
        /// 取得当前服务时间
        /// </summary>
        /// <returns>当前时间</returns>
        [HttpGet("Now")]
        public IActionResult GetNow()
        {
            DateTime time = DateTime.Now;

            return new JsonResult(new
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

        /// <summary>
        /// 获取DB连接信息
        /// </summary>
        /// <param name="db">名称(Name:Type)</param>
        /// <returns></returns>
        [HttpGet("DbConnection")]
        public IActionResult GetDbConnection(string? db = null)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: ?db={db}");

            StringBuilder error = new StringBuilder();
            List<object> result = new List<object>();

            try
            {
                result = Unities.GetDbConnection(db);
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.Message);
                log?.LogError(ex.StackTrace);
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                Connection = result
            });
        }

        /// <summary>
        /// 取得表的件数
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="db">数据库名</param>
        /// <returns>件数</returns>
        [HttpGet("Count/{entity}")]
        public IActionResult GetCount(string entity, string? where = null, string? db = null)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: ?entity={entity}&where={where}&db={db}");

            StringBuilder error = new StringBuilder();
            int count = 0;

            try
            {
                count = Unities.GetDb(db).Queryable<dynamic>().AS(entity).Where(where).Count();
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.Message);
                log?.LogError(ex.StackTrace);
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                Count = count
            });
        }

        /// <summary>
        /// 分页获取数据
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="page">页数</param>
        /// <param name="size">每页记录数</param>
        /// <param name="db">数据库名</param>
        /// <returns>结果集</returns>
        [HttpGet("GetPage/{entity}")]
        public IActionResult GetPage(string entity, string? where = null, string? orderby = null, int page = 1, int size = 100, string? db = null)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: ?entity={entity}&where={where}&page={page}&size={size}&db={db}");

            StringBuilder error = new StringBuilder();
            int total = 0;

            // 返回结果
            List<object>? result = null;

            try
            {
                result = Unities.GetPage(entity, where, orderby, page, size, ref total, db);
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.Message);
                log?.LogError(ex.StackTrace);
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                Total = total,
                Page = page,
                result!.Count,
                Records = result,
            });
        }

        /// <summary>
        /// 获取数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="top">跳过件数</param>
        /// <param name="lines">每页记录数</param>
        /// <param name="nextPageLink">下一页指针</param>
        /// <param name="isCache">是否缓存</param>
        /// <param name="db">数据库名</param>
        /// <returns>结果集</returns>
        [HttpGet("Get/{entity}")]
        public IActionResult Get(string entity, string? where = null, string? orderby = null, int top = 0, int lines = 999, string? nextPageLink = null, bool isCache = true, string? db = null)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: ?entity={entity}&where={where}&orderby={orderby}&top={top}&lines={lines}&nextPageLink={nextPageLink}&isCache={isCache}&db={db}");

            StringBuilder error = new StringBuilder();

            // 返回结果
            List<object>? result = null;

            int total = 0;
            int page = 0;

            try
            {
                string[] sql;

                if (isCache)
                {
                    StringBuilder query = new StringBuilder();
                    query.Append($"select * from {entity}");
                    query.Append($" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}");
                    query.Append($" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}");

                    sql = new string[] { query.ToString() };
                }
                // 无缓存时与GetPage相同
                else
                {
                    sql = new string[] { entity };
                }

                // 检索
                (total, page, result, nextPageLink) = fetch(sql, top, lines, nextPageLink, isCache, where, orderby, db);
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.Message);
                log?.LogError(ex.StackTrace);
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                Total = total,
                Page = page,
                result!.Count,
                Records = result,
                NextPageLink = nextPageLink
            });
        }

        /// <summary>
        /// 获取数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="db">数据库名</param>
        /// <returns>结果集</returns>
        [HttpGet("GetRecord/{entity}")]
        public IActionResult Get(string entity, string? where = null, string? orderby = null, string? db = null)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: ?entity={entity}&where={where}&orderby={orderby}&db={db}");

            StringBuilder error = new StringBuilder();

            // 返回结果
            List<object>? result = null;

            try
            {
                string[] query = new string[]
                {
                    $"select * from {entity}",
                    $" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}",
                    $" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}",

                };
                result = Unities.Fetch(query, db);
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.Message);
                log?.LogError(ex.StackTrace);
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                Records = result
            });
        }

        /// <summary>
        /// 获取数据(一条记录)
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="db">数据库名</param>
        /// <returns>结果</returns>
        [HttpGet("GetFirst/{entity}")]
        public IActionResult GetFirst(string entity, string? where = null, string? orderby = null, string? db = null)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: ?entity={entity}&where={where}&orderby={orderby}&db={db}");

            StringBuilder error = new StringBuilder();

            // 返回结果
            object? result = null;

            try
            {
                string[] query = new string[]
                {
                    $"select * from {entity}",
                    $" {(string.IsNullOrEmpty(where) ? "" : $"where {where}")}",
                    $" {(string.IsNullOrEmpty(orderby) ? "" : $"order by {orderby}")}",

                };
                result = Unities.First(query, db);
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.Message);
                log?.LogError(ex.StackTrace);
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                Record = result
            });
        }

        /// <summary>
        /// SQL文检索
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <param name="top">跳过件数</param>
        /// <param name="lines">每页记录数</param>
        /// <param name="nextPageLink">下一页指针</param>
        /// <param name="isCache">是否缓存</param>
        /// <param name="db">数据库名</param>
        /// <returns>结果</returns>
        [HttpPost("Fetch")]
        public IActionResult Fetch(string[] sql, int top = 0, int lines = 999, string? nextPageLink = null, bool isCache = true, string? db = null)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: ?top={top}&lines={lines}&nextPageLink={nextPageLink}&isCache={isCache}&db={db} Body: {sql.ConvertJosn()}");

            StringBuilder error = new StringBuilder();

            // 返回结果
            List<object>? result = null;

            int total = 0;
            int page = 0;

            try
            {
                (total, page, result, nextPageLink) = fetch(sql, top, lines, nextPageLink, isCache, db: db);
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.Message);
                log?.LogError(ex.StackTrace);
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                Total = total,
                Page = page,
                result?.Count,
                Records = result,
                NextPageLink = nextPageLink
            });
        }

        /// <summary>
        /// 插入记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="body">记录</param>
        /// <param name="db">数据库名</param>
        /// <param name="isReturnIdentity">True: 返回自增列; False: 返回件数</param>
        /// <returns>结果</returns>
        [HttpPut("Insert/{entity}")]
        public IActionResult Insert(string entity, [FromBody] List<Dictionary<string, object>> body, bool isReturnIdentity = false, string? db = null)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: /{entity}?isReturnIdentity{isReturnIdentity}&db={db} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            int result = 0;

            try
            {
                SqlSugarClient client = Unities.GetDb(db);

                if (client.CurrentConnectionConfig.DbType == DbType.SqlServer)
                {
                    // 删除ID项(SqlServer: 标识列插入时不能为显式值)
                    int index = body.FindIndex(x => x.ContainsKey("ID"));
                    if (index >= 0)
                    {
                        body[index].Remove("ID");
                    }
                }

                IInsertable<Dictionary<string, object>> insert = Unities.GetDb(db).Insertable(body).AS(entity);
                result = isReturnIdentity ? insert.ExecuteReturnIdentity() : insert.ExecuteCommand();
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.Message);
                log?.LogError(ex.StackTrace);
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                Result = result
            });
        }

        /// <summary>
        /// 更新记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="body">记录
        ///   { SetColumns = Dictionary<string, object> },
        ///   { Where = List<string> }
        ///   or
        ///   { SetColumns = List<Dictionary<string, object>> },
        ///   { WhereColumns = List<string> }
        /// </param>
        /// <param name="db">数据库名</param>
        /// <returns>结果</returns>
        [HttpPatch("Update/{entity}")]
        public IActionResult Update(string entity, [FromBody] List<Dictionary<string, object>> body, string? db = null)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: ?entity={entity}&db={db} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            SqlSugarClient client = Unities.GetDb(db);
            IAdo ado = client.Ado;
            int result = 0;

            try
            {
                // 事务开始
                ado.BeginTran();

                // 批处理执行
                body.ForEach(record =>
                {
                    if (record.ContainsKey("Where"))
                    {
                        // 更新内容
                        if (record.ContainsKey("SetColumns"))
                        {
                            IUpdateable<object> query = client.Updateable<object>().AS(entity);
                            Dictionary<string, object>? columns = record["SetColumns"].ConvertTo<Dictionary<string, object>>();

                            if (columns != null)
                            {
                                // 更新项
                                foreach (string key in columns.Keys)
                                {
                                    query = query.SetColumns(key, columns[key]);
                                }

                                List<string>? where = record["Where"].ConvertTo<List<string>>();

                                if (where != null)
                                {
                                    // 更新条件
                                    foreach (string item in where)
                                    {
                                        query = query.Where($"{item}");
                                    }

                                    // 执行
                                    result += query.ExecuteCommand();
                                }
                            }
                        }
                    }
                    else if (record.ContainsKey("WhereColumns"))
                    {
                        List<Dictionary<string, object>>? columns = record["SetColumns"].ConvertTo<List<Dictionary<string, object>>>();

                        if (columns != null)
                        {
                            IUpdateable<Dictionary<string, object>> query = client.Updateable(columns).AS(entity);

                            List<string>? where = record["WhereColumns"].ConvertTo<List<string>>();

                            if (where != null)
                            {
                                // 更新条件
                                query = query.WhereColumns(where.ToArray());
                            }

                            // 执行
                            result += query.ExecuteCommand();
                        }
                    }
                });

                // 事务提交
                ado.CommitTran();
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.Message);
                log?.LogError(ex.StackTrace);

                ado.RollbackTran();
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                Count = result
            });
        }

        /// <summary>
        /// 插入记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="body">记录</param>
        /// <param name="db">数据库名</param>
        /// <returns>结果</returns>
        [HttpDelete("Delete/{entity}")]
        public IActionResult Delete(string entity, [FromBody] List<Dictionary<string, object>> body, string? db = null)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: ?entity={entity}&db={db} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            SqlSugarClient client = Unities.GetDb(db);
            IAdo ado = client.Ado;
            int result = 0;

            try
            {
                // 事务开始
                ado.BeginTran();

                if (body.Any())
                {
                    if (body[0].Keys.First().StartsWith('#'))
                    {
                        foreach (Dictionary<string, object> dict in body)
                        {
                            result += client.Deleteable<object>().AS(entity).Where(string.Join(" and ", dict.Values)).ExecuteCommand();
                        }
                    }
                    else
                    {
                        result += client.Deleteable<object>().AS(entity).WhereColumns(body).ExecuteCommand();
                    }
                }

                result = Unities.GetDb(db).Deleteable<object>().AS(entity).WhereColumns(body).ExecuteCommand();

                // 事务提交
                ado.CommitTran();
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.Message);
                log?.LogError(ex.StackTrace);

                ado.RollbackTran();
            }

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                Count = result
            });
        }

        /// <summary>
        /// 执行SQL处理
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <param name="db">数据库名</param>
        /// <returns>结果</returns>
        [HttpPost("Execute")]
        public IActionResult Execute(string[] sql, string? db = null)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: ?db={db} Body: {sql.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            int result = 0;

            try
            {
                result = Unities.GetDb(db).Ado.ExecuteCommand(string.Join("\r\n", sql));
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.Message);
                log?.LogError(ex.StackTrace);
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                Count = result
            });
        }

        /// <summary>
        /// 批处理
        /// </summary>
        /// <param name="sqls">SQL文集</param>
        /// <param name="db">数据库名</param>
        /// <returns>结果</returns>
        [HttpPost("Batch")]
        public IActionResult Batch(List<string> sqls, string? db = null)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: ?db={db} Body: {sqls.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            IAdo ado = Unities.GetDb(db).Ado;
            int result = 0;

            try
            {
                // 事务开始
                ado.BeginTran();

                // 批处理执行
                sqls.ForEach(sql =>
                {
                    result += ado.ExecuteCommand(string.Join("\r\n", sql));
                });

                // 事务提交
                ado.CommitTran();
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.Message);
                log?.LogError(ex.StackTrace);

                ado.RollbackTran();
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                Count = result
            });
        }

        /// <summary>
        /// 执行SQL处理
        /// </summary>
        /// <param name="body">任务列表</param>
        /// <param name="db">数据库名</param>
        /// <returns>结果</returns>
        [HttpPatch("Batch")]
        public IActionResult Batch([FromBody] List<Dictionary<string, object>> body, string? db = null)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: ?db={db} Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();
            SqlSugarClient client = Unities.GetDb(db);
            IAdo ado = client.Ado;
            int result = 0;

            try
            {
                // 事务开始
                ado.BeginTran();

                // 批处理执行
                body.ForEach(item =>
                {
                    if (item.ContainsKey("Command") && item.ContainsKey("Entity") && item.ContainsKey("Body"))
                    {
                        string command = $"{item["Command"]}";
                        string entity = $"{item["Entity"]}";

                        switch (command.ToLower())
                        {
                            case "insert":
                                List<Dictionary<string, object>> insert = item["Body"].ConvertTo<List<Dictionary<string, object>>>()!;

                                if (client.CurrentConnectionConfig.DbType == DbType.SqlServer)
                                {
                                    // 删除ID项(SqlServer: 标识列插入时不能为显式值)
                                    int index = insert.FindIndex(x => x.ContainsKey("ID"));
                                    if (index >= 0)
                                    {
                                        insert[index].Remove("ID");
                                    }
                                }

                                result += client.Insertable(insert).AS(entity).ExecuteCommand();
                                break;
                            case "update":
                                Dictionary<string, object> update = item["Body"].ConvertTo<Dictionary<string, object>>()!;

                                if (update.ContainsKey("SetColumns") && update.ContainsKey("Where"))
                                {
                                    IUpdateable<object> query = client.Updateable<object>().AS(entity);
                                    List<string> where = new List<string>();

                                    // 更新项
                                    foreach (JProperty property in (update["SetColumns"] as JObject)!.Properties())
                                    {
                                        query = query.SetColumns(property.Name, property.Value.ToObject<object>());
                                    }
                                    // 更新条件
                                    foreach (JValue obj in (update["Where"] as JArray)!)
                                    {
                                        query = query.Where($"{obj}");
                                    }

                                    // 执行
                                    result += query.ExecuteCommand();
                                }
                                else if (update.ContainsKey("SetColumns") && update.ContainsKey("WhereColumns"))
                                {
                                    Dictionary<string, object> sets = new Dictionary<string, object>();
                                    List<string> whereColumns = new List<string>();

                                    // 更新项
                                    foreach (JObject obj in (update["SetColumns"] as JArray)!)
                                    {
                                        foreach (JProperty property in obj.Properties())
                                        {
                                            sets.Add(property.Name, property.Value.ToObject<object>()!);
                                        }
                                    }
                                    // 更新条件
                                    foreach (JValue obj in (update["WhereColumns"] as JArray)!)
                                    {
                                        whereColumns.Add($"{obj}");
                                    }

                                    result += client.Updateable(new List<Dictionary<string, object>>() { sets }).AS(entity).WhereColumns("id").ExecuteCommand();
                                }
                                break;
                            case "delete":
                                List<Dictionary<string, object>> delete = item["Body"].ConvertTo<List<Dictionary<string, object>>>()!;

                                if (delete.Any())
                                {
                                    if (delete[0].Keys.First().StartsWith('#'))
                                    {
                                        foreach (Dictionary<string, object> dict in delete)
                                        {
                                            result += client.Deleteable<object>().AS(entity).Where(string.Join(" and ", dict.Values)).ExecuteCommand();
                                        }
                                    }
                                    else
                                    {
                                        result += client.Deleteable<object>().AS(entity).WhereColumns(delete).ExecuteCommand();
                                    }
                                }

                                break;
                        }
                    }
                });

                // 事务提交
                ado.CommitTran();
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.Message);
                log?.LogError(ex.StackTrace);

                ado.RollbackTran();
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                Count = result
            });
        }

        /// <summary>
        /// 取得当前线程
        /// </summary>
        /// <returns>线程数</returns>
        [HttpGet]
        [Route("/Threads")]
        public IActionResult CountThreads()
        {
            ThreadPool.GetMinThreads(out int MinWorkerThreads, out int MinCompletionPortThreads);
            ThreadPool.GetMaxThreads(out int MaxWorkerThreads, out int MaxCompletionPortThreads);
            ThreadPool.GetAvailableThreads(out int WorkThreadCount, out int CompletionThreadCount);

            return new JsonResult(new
            {
                MinWorkerThreads,
                MinCompletionPortThreads,
                MaxWorkerThreads,
                MaxCompletionPortThreads,
                WorkThreadCount,
                CompletionThreadCount,
                ThreadPool.ThreadCount,
                ThreadPool.PendingWorkItemCount,
                ThreadPool.CompletedWorkItemCount
            });
        }

        /// <summary>
        /// 定时器
        /// </summary>
        /// <param name="sender">对象</param>
        /// <param name="e">事件</param>
        private static void Timer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            DateTime time = DateTime.Now;

            List<string> listCache = new List<string>();

            foreach (string nextPageLink in Cache.Keys)
            {
                // 取得缓存记录
                (_, _, _, _, DateTime timeOut) = Cache[nextPageLink];

                // 判断是否超出期限范围
                if (timeOut.AddMilliseconds(SessionTimeOut) > time)
                {
                    listCache.Add(nextPageLink);
                }
            }

            if (listCache.Count > 0)
            {
                // 删除超出期限范围的记录
                foreach (string nextPageLink in listCache)
                {
                    _ = Cache.TryRemove(nextPageLink, out _);
                }

                if (listCache.Count == 0)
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
        /// <param name="sql">SQL文集</param>
        /// <param name="top">跳过件数</param>
        /// <param name="lines">每页记录数</param>
        /// <param name="nextPageLink">下一页指针</param>
        /// <param name="isCache">是否缓存</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="db">数据库名</param>
        /// <returns>(总件数，页数，记录, 下一页指针>)</returns>
        private (int, int, List<object>, string?) fetch(string[] sql, int top, int lines, string? nextPageLink = null, bool isCache = true, string? where = null, string? orderby = null, string? db = null)
        {
            // 返回结果
            List<object>? result = null;

            int total = 0;
            int page = 1;

            // 获取下一页
            if (nextPageLink != null)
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
                        result = record.Take(lines).ToList();
                    }
                    else if (total > page * lines)
                    {
                        // 生成下一页
                        nextPageLink = Guid.NewGuid().ToString();

                        // 返回记录
                        result = Unities.GetPage(sql.FirstOrDefault()!, where, orderby, page, lines, ref total, db).ToList();
                        _ = Cache.TryAdd(nextPageLink, (total, page + 1, lines, new List<object>(), DateTime.Now));
                    }
                }
                else
                {
                    nextPageLink = null;
                    result = new List<object>();
                }
            }

            // 无数据的场合
            if (result == null)
            {
                DateTime start = DateTime.Now;
                var query = isCache ?
                    Unities.Fetch(sql, db).Skip(top + ((page - 1) * lines)) :
                    Unities.GetPage(sql.FirstOrDefault()!, where, orderby, page, lines, ref total, db);

                // 首页的场合
                if (nextPageLink is null)
                {
                    total = query.Count();
                }

                // 分页
                if (isCache && total > page * lines)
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
                result = (isCache ? query.Take(lines) : query).ToList();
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

            return (total, page, result!, nextPageLink);
        }

        /// <summary>
        /// 加载程序集
        /// </summary>
        /// <param name="body">引用</param>
        /// <returns>结果</returns>
        [HttpPatch("Load")]
        public IActionResult Load(List<string> body)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();

            try
            {
                // 加载程序集
                Unities.LoadAssembly(body);
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.ToString());
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                // 登录件数
                body.Count
            });
        }

        /// <summary>
        /// 卸载程序集
        /// </summary>
        /// <param name="body">引用</param>
        /// <returns>结果</returns>
        [HttpDelete("Unload")]
        public IActionResult Unload(List<string> body)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Body: {body.ConvertJosn()}");

            StringBuilder error = new StringBuilder();

            try
            {
                // 卸载程序集
                Unities.UnloadAssembly(body);
            }
            catch (Exception ex)
            {
                error.Append(ex.Message);
                log?.LogError(ex.ToString());
            }

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                // 登录件数
                body.Count
            });
        }

        /// <summary>
        /// 获取被引用的程序集
        /// </summary>
        /// <param name="reference">引用</param>
        /// <returns>程序集</returns>
        [HttpGet("Reference")]
        public IActionResult Reference(string? reference)
        {
            // 开始
            log?.BeginTrace();
            log?.LogTrace($"Param: {reference}");
            StringBuilder error = new StringBuilder();

            List<string> result = new List<string>();

            if (string.IsNullOrEmpty(reference))
            {
                result.AddRange(Unities.Assemblies.Keys);
            }
            else
            {
                IEnumerable<string> list = Unities.Assemblies.Keys.Where(x => x.Contains(reference, StringComparison.OrdinalIgnoreCase));
                if (list.Any())
                {
                    result.AddRange(list);
                }
                else
                {
                    error.Append($"{reference} 未加载");
                }
            }
            //Unities.Assemblies[reference]

            // 结束
            log?.EndTrace();

            return new JsonResult(new
            {
                // 200: 正常  500：异常
                StatusCode = error.Length > 0 ? 500 : 200,
                Message = error.Length > 0 ? error.ToString() : "正常",
                Reference = result
            });
        }

        /// <summary>
        /// 健康
        /// </summary>
        /// <param name="db">数据库名</param>
        /// <returns>状态</returns>
        [HttpGet("Health")]
        public async Task<bool> Health(string? db = null)
        {
            bool health = true;

            try
            {
                SqlSugarClient client = Unities.GetDb(db);
                health = client != null ? await client.Ado.GetIntAsync("SELECT 1") > 0 : false;
            }
            catch (Exception ex)
            {
                log?.LogError($"Health: {ex}");
                health = false;
            }

            return health;
        }
    }
}