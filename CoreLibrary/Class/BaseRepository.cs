using CoreLibrary.Interface;
using log4net;

namespace CoreLibrary.Class
{
    /// <summary>
    /// 数据查询基类
    /// </summary>
    public class BaseRepository
    {
        /// <summary>
        /// 表名
        /// </summary>
        private string Entity { get; set; } = "";

        /// <summary>
        /// 日志
        /// </summary>
        public ILog? Log { get; set; }

        /// <summary>
        /// 数据库组件
        /// </summary>
        public IDbComponent? DB { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="log">日志</param>
        public BaseRepository(string entity, ILog? log = null)
        {
            Entity = entity;
            Log = log;
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="db">数据库组件</param>
        /// <param name="entity">表名</param>
        /// <param name="log">日志</param>
        public BaseRepository(IDbComponent db, string entity, ILog? log = null)
        {
            DB = db;
            Entity = entity;
            Log = log;
        }

        /// <summary>
        /// 类型转换
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">对象集</param>
        /// <returns>转换实体</returns>
        public List<TEntity>? ConvertTo<TEntity>(List<object> list)
            => DB == null ? null : DB.ConvertTo<TEntity>(list);

        /// <summary>
        /// 取得表的件数
        /// </summary>
        /// <param name="where">条件</param>
        /// <returns>件数</returns>
        public int GetCount(string? where = null)
            => DB == null ? -1 : DB.GetCount(Entity, where);
        public Task<int> GetCountAsync(string? where = null)
            => DB == null ? Task.FromResult(-1) : DB.GetCountAsync(Entity, where);

        /// <summary>
        /// 分页获取数据
        /// </summary>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="page">页数</param>
        /// <param name="size">每页记录数</param>
        /// <returns>(总件数，记录)</returns>
        public (int, List<object>?) GetPage(string? where = null, string? orderby = null, int page = 1, int size = 100)
            => DB == null ? (-1, null) : DB.GetPage(Entity, where, orderby, page, size);
        public Task<(int, List<object>?)> GetPageAsync(string? where = null, string? orderby = null, int page = 1, int size = 100)
            => DB == null ? Task.FromResult<(int, List<object>?)>((-1, null)) : DB.GetPageAsync(Entity, where, orderby, page, size);

        /// <summary>
        /// 分页获取数据
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="page">页数</param>
        /// <param name="size">每页记录数</param>
        /// <returns>(总件数，记录)</returns>
        public (int, List<TEntity>?) GetPage<TEntity>(string? where = null, string? orderby = null, int page = 1, int size = 100)
        {
            // 获取数据
            (int total, List<object>? records) = GetPage(where, orderby, page, size);
            // 返回值
            return (total, records == null ? null : ConvertTo<TEntity>(records));
        }
        public Task<(int, List<TEntity>?)> GetPageAsync<TEntity>(string? where = null, string? orderby = null, int page = 1, int size = 100)
            => Task.Run(() => DB == null ? (-1, null) : GetPage<TEntity>(where, orderby, page, size));

        /// <summary>
        /// 获取数据
        /// </summary>
        /// <param name="where">条件</param>
        /// <param name="top">跳过件数</param>
        /// <param name="lines">每页记录数</param>
        /// <param name="orderby">排序</param>
        /// <param name="nextPageLink">下一页指针</param>
        /// <param name="isCache">是否缓存</param>
        /// <returns>(总件数，页数，记录, 下一页指针)</returns>
        public (int, int, List<object>?, string?) Get(string? where = null, int top = 0, int lines = 999, string? orderby = null, string? nextPageLink = null, bool isCache = true)
            => DB == null ? (-1, -1, null, null) : DB.Get(Entity, where, top, lines, orderby, nextPageLink, isCache);
        public Task<(int, int, List<object>?, string?)> GetAsync(string? where = null, int top = 0, int lines = 999, string? orderby = null, string? nextPageLink = null, bool isCache = true)
            => DB == null ? Task.FromResult<(int, int, List<object>?, string?)>((-1, -1, null, null)) : DB.GetAsync(Entity, where, top, lines, orderby, nextPageLink, isCache);

        /// <summary>
        /// 获取数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <returns>记录</returns>
        public List<object> GetRecode(string entity, string? where = null, string? orderby = null)
            => DB == null ? new List<object>() : DB.GetRecode(Entity, where, orderby);
        public Task<List<object>> GetRecodeAsync(string entity, string? where = null, string? orderby = null)
            => DB == null ? Task.FromResult(new List<object>()) : DB.GetRecodeAsync(Entity, where, orderby);

        /// <summary>
        /// 获取一条数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <returns>记录</returns>
        public dynamic? GetFirst(string entity, string? where = null, string? orderby = null)
            => DB == null ? default : DB.GetFirst(Entity, where, orderby);
        public Task<dynamic> GetFirstAsync(string entity, string? where = null, string? orderby = null)
            => DB == null ? Task.FromResult(default(dynamic)) : DB.GetFirstAsync(Entity, where, orderby);

        /// <summary>
        /// 获取数据
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="where">条件</param>
        /// <param name="top">跳过件数</param>
        /// <param name="lines">每页记录数</param>
        /// <param name="orderby">排序</param>
        /// <param name="nextPageLink">下一页指针</param>
        /// <param name="isCache">是否缓存</param>
        /// <returns>(总件数，页数，记录, 下一页指针)</returns>
        public (int, int, List<TEntity>?, string?) Get<TEntity>(string? where = null, int top = 0, int lines = 999, string? orderby = null, string? nextPageLink = null, bool isCache = true)
        {
            // 获取数据
            (int total, int page, List<object>? records, nextPageLink) = Get(where, top, lines, orderby, nextPageLink, isCache);
            // 返回值
            return (total, page, records == null ? null : ConvertTo<TEntity>(records), nextPageLink);
        }
        public Task<(int, int, List<TEntity>?, string?)> GetAsync<TEntity>(string? where = null, int top = 0, int lines = 999, string? orderby = null, string? nextPageLink = null, bool isCache = true)
            => Task.Run(() => DB == null ? (-1, -1, null, null) : Get<TEntity>(where, top, lines, orderby, nextPageLink, isCache));

        /// <summary>
        /// 获取数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <returns>记录</returns>
        public List<TEntity>? GetRecode<TEntity>(string? where = null, string? orderby = null)
        {
            return DB == null ? null : ConvertTo<TEntity>(DB.GetRecode(Entity, where, orderby));
        }
        public Task<List<TEntity>?> GetRecodeAsync<TEntity>(string? where = null, string? orderby = null)
        {
            return Task.Run(async () => ConvertTo<TEntity>(new List<object>() { await GetRecodeAsync(Entity, where, orderby) }));
        }

        /// <summary>
        /// 获取一条数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <returns>记录</returns>
        public TEntity? GetFirst<TEntity>(string? where = null, string? orderby = null)
            => ConvertTo<TEntity>(new List<object>() { GetFirst(Entity, where, orderby) })![0];
        public Task<TEntity?> GetFirstAsync<TEntity>(string? where = null, string? orderby = null)
            => Task.Run<TEntity?>(async () => ConvertTo<TEntity>(new List<object>() { await GetFirstAsync(Entity, where, orderby) })![0]);

        /// <summary>
        /// SQL文检索
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <param name="top">跳过件数</param>
        /// <param name="lines">每页记录数</param>
        /// <param name="nextPageLink">下一页指针</param>
        /// <param name="isCache">是否缓存</param>
        /// <returns>(总件数，页数，记录, 下一页指针)</returns>
        public (int, int, List<object>?, string?) Fetch(string[] sql, int top = 0, int lines = 999, string? nextPageLink = null, bool isCache = true)
            => DB == null ? (-1, -1, null, null) : DB.Fetch(sql, top, lines, nextPageLink, isCache);
        public Task<(int, int, List<object>?, string?)> FetchAsync(string[] sql, int top = 0, int lines = 999, string? nextPageLink = null, bool isCache = true)
            => DB == null ? Task.FromResult<(int, int, List<object>?, string?)>((-1, -1, null, null)) : DB.FetchAsync(sql, top, lines, nextPageLink, isCache);

        /// <summary>
        /// SQL文检索
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="sql">SQL文</param>
        /// <param name="top">跳过件数</param>
        /// <param name="lines">每页记录数</param>
        /// <param name="nextPageLink">下一页指针</param>
        /// <param name="isCache">是否缓存</param>
        /// <returns>(总件数，页数，记录, 下一页指针)</returns>
        public (int, int, List<TEntity>?, string?) Fetch<TEntity>(string[] sql, int top = 0, int lines = 999, string? nextPageLink = null, bool isCache = true)
        {
            // 获取数据
            (int total, int page, List<object>? records, nextPageLink) = Fetch(sql, top, lines, nextPageLink, isCache);
            // 返回值
            return (total, page, records == null ? null : ConvertTo<TEntity>(records), nextPageLink);
        }
        public Task<(int, int, List<TEntity>?, string?)> FetchAsync<TEntity>(string[] sql, int top = 0, int lines = 999, string? nextPageLink = null, bool isCache = true)
            => Task.Run(() => DB == null ? (-1, -1, null, null) : Fetch<TEntity>(sql, top, lines, nextPageLink, isCache));

        /// <summary>
        /// 插入记录(无实体)
        /// </summary>
        /// <param name="list">记录<字段, 值></param>
        /// <param name="isReturnIdentity">True: 返回自增列; False: 返回件数</param>
        /// <returns>自增列/件数</returns>
        public int Insert(List<Dictionary<string, object>> list, bool isReturnIdentity = false)
            => DB == null ? -1 : DB.Insert(Entity, list, isReturnIdentity);
        public Task<int> InsertAsync(List<Dictionary<string, object>> list, bool isReturnIdentity = false)
            => DB == null ? Task.FromResult(-1) : DB.InsertAsync(Entity, list, isReturnIdentity);

        /// <summary>
        /// 插入记录(有实体)
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">记录<字段, 值></param>
        /// <param name="isReturnIdentity">True: 返回自增列; False: 返回件数</param>
        /// <returns>自增列/件数</returns>
        public int Insert<TEntity>(List<TEntity> list, bool isReturnIdentity = false) where TEntity : class, new()
            => DB == null ? -1 : DB.Insert(list, isReturnIdentity);
        public Task<int> InsertAsync<TEntity>(List<TEntity> list, bool isReturnIdentity = false) where TEntity : class, new()
            => DB == null ? Task.FromResult(-1) : DB.InsertAsync(list, isReturnIdentity);

        /// <summary>
        /// 更新记录(无实体)
        /// </summary>
        /// <param name="sets">更新内容</param>
        /// <param name="where">条件</param>
        /// <returns>件数</returns>
        public int Update(Dictionary<string, object> sets, List<string> where)
            => DB == null ? -1 : DB.Update(Entity, sets, where);
        public Task<int> UpdateAsync(Dictionary<string, object> sets, List<string> where)
            => DB == null ? Task.FromResult(-1) : DB.UpdateAsync(Entity, sets, where);

        /// <summary>
        /// 更新记录(无实体)
        /// </summary>
        /// <param name="list">更新内容</param>
        /// <param name="whereColumns">条件</param>
        /// <returns>件数</returns>
        public int Update(List<Dictionary<string, object>> list, List<string> whereColumns)
            => DB == null ? -1 : DB.Update(Entity, list, whereColumns);
        public Task<int> UpdateAsync(List<Dictionary<string, object>> list, List<string> whereColumns)
            => DB == null ? Task.FromResult(-1) : DB.UpdateAsync(Entity, list, whereColumns);

        /// <summary>
        /// 更新记录(有实体)
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">记录</param>
        /// <returns>件数</returns>
        public int Update<TEntity>(List<TEntity> list) where TEntity : class, new()
            => DB == null ? -1 : DB.Update(list);
        public Task<int> UpdateAsync<TEntity>(List<TEntity> list) where TEntity : class, new()
            => DB == null ? Task.FromResult(-1) : DB.UpdateAsync(list);

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="list">条件<字段, 值></param>
        /// <returns>件数</returns>
        public int Delete(List<Dictionary<string, object>> list)
            => DB == null ? -1 : DB.Delete(Entity, list);
        public Task<int> DeleteAsync(List<Dictionary<string, object>> list)
            => DB == null ? Task.FromResult(-1) : DB.DeleteAsync(Entity, list);

        /// <summary>
        /// 执行SQL处理
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <returns>被处理件数</returns>
        public int Execute(string[] sql)
            => DB == null ? -1 : DB.Execute(sql);
        public Task<int> ExecuteAsync(string[] sql)
            => DB == null ? Task.FromResult(-1) : DB.ExecuteAsync(sql);

        /// <summary>
        /// 批处理
        /// </summary>
        /// <param name="sqls">SQL文集</param>
        /// <returns>被处理件数</returns>
        public int Batch(List<string> sqls)
            => DB == null ? -1 : DB.Batch(sqls);
        public Task<int> BatchAsync(List<string> sqls)
            => DB == null ? Task.FromResult(-1) : DB.BatchAsync(sqls);
    }
}
