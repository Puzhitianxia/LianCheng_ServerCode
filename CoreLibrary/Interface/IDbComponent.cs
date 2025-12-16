namespace CoreLibrary.Interface
{
    /// <summary>
    /// 数据库组件接口
    /// </summary>
    public interface IDbComponent
    {
        /// <summary>
        /// 类型转换
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">对象</param>
        /// <returns>转换实体</returns>
        public List<TEntity>? ConvertTo<TEntity>(List<object> list);

        /// <summary>
        /// 取得表的件数
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <returns>件数</returns>
        public int GetCount(string entity, string? where = null);
        public Task<int> GetCountAsync(string entity, string? where = null);

        /// <summary>
        /// 分页获取数据
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <param name="page">页数</param>
        /// <param name="size">每页记录数</param>
        /// <returns>(总件数，记录)</returns>
        public (int, List<object>?) GetPage(string entity, string? where = null, string? orderby = null, int page = 1, int size = 100);
        public Task<(int, List<object>?)> GetPageAsync(string entity, string? where = null, string? orderby = null, int page = 1, int size = 100);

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
        public (int, int, List<object>?, string?) Get(string entity, string? where = null, int top = 0, int lines = 999, string? orderby = null, string? nextPageLink = null, bool isCache = true);
        public Task<(int, int, List<object>?, string?)> GetAsync(string entity, string? where = null, int top = 0, int lines = 999, string? orderby = null, string? nextPageLink = null, bool isCache = true);

        /// <summary>
        /// 获取数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <returns>记录</returns>
        public List<object> GetRecode(string entity, string? where = null, string? orderby = null);
        public Task<List<object>> GetRecodeAsync(string entity, string? where = null, string? orderby = null);

        /// <summary>
        /// 获取一条数据
        /// </summary>
        /// <param name="entity">表</param>
        /// <param name="where">条件</param>
        /// <param name="orderby">排序</param>
        /// <returns>记录</returns>
        public object? GetFirst(string entity, string? where = null, string? orderby = null);
        public Task<object> GetFirstAsync(string entity, string? where = null, string? orderby = null);

        /// <summary>
        /// SQL文检索
        /// </summary>
        /// <param name="sql">SQL文集</param>
        /// <param name="top">跳过件数</param>
        /// <param name="lines">每页记录数</param>
        /// <param name="nextPageLink">下一页指针</param>
        /// <param name="isCache">是否缓存</param>
        /// <returns>(总件数，页数，记录, 下一页指针)</returns>
        public (int, int, List<object>?, string?) Fetch(string[] sql, int top = 0, int lines = 999, string? nextPageLink = null, bool isCache = true);
        public Task<(int, int, List<object>?, string?)> FetchAsync(string[] sql, int top = 0, int lines = 999, string? nextPageLink = null, bool isCache = true);

        /// <summary>
        /// 插入记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="list">记录<字段, 值></param>
        /// <param name="isReturnIdentity">True: 返回自增列; False: 返回件数</param>
        /// <returns>自增列/件数</returns>
        public int Insert(string entity, List<Dictionary<string, object>> list, bool isReturnIdentity = false);
        public Task<int> InsertAsync(string entity, List<Dictionary<string, object>> list, bool isReturnIdentity = false);

        /// <summary>
        /// 插入记录(有实体)
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">记录</param>
        /// <param name="isReturnIdentity">True: 返回自增列; False: 返回件数</param>
        /// <returns>自增列/件数</returns>
        public int Insert<TEntity>(List<TEntity> list, bool isReturnIdentity = false) where TEntity : class, new();
        public Task<int> InsertAsync<TEntity>(List<TEntity> list, bool isReturnIdentity = false) where TEntity : class, new();

        /// <summary>
        /// 更新记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="sets">更新内容</param>
        /// <param name="where">条件</param>
        /// <returns>件数</returns>
        public int Update(string entity, Dictionary<string, object> sets, List<string> where);
        public Task<int> UpdateAsync(string entity, Dictionary<string, object> sets, List<string> where);

        /// <summary>
        /// 更新记录(无实体)
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="list">更新内容</param>
        /// <param name="whereColumns">条件</param>
        /// <returns>件数</returns>
        public int Update(string entity, List<Dictionary<string, object>> list, List<string> whereColumns);
        public Task<int> UpdateAsync(string entity, List<Dictionary<string, object>> list, List<string> whereColumns);

        /// <summary>
        /// 更新记录(有实体)
        /// </summary>
        /// <typeparam name="TEntity">泛型</typeparam>
        /// <param name="list">记录</param>
        /// <returns>件数</returns>
        public int Update<TEntity>(List<TEntity> list) where TEntity : class, new();
        public Task<int> UpdateAsync<TEntity>(List<TEntity> list) where TEntity : class, new();

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="whereColumns">条件<字段, 值></param>
        /// <returns>件数</returns>
        public int Delete(string entity, List<Dictionary<string, object>> whereColumns);
        public Task<int> DeleteAsync(string entity, List<Dictionary<string, object>> whereColumns);

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="entity">表名</param>
        /// <param name="where">条件</param>
        /// <returns>件数</returns>
        public int Delete(string entity, List<string> where);
        public Task<int> DeleteAsync(string entity, List<string> where);

        /// <summary>
        /// 执行SQL处理
        /// </summary>
        /// <param name="sql">SQL文</param>
        /// <returns>被处理件数</returns>
        public int Execute(string[] sql);
        public Task<int> ExecuteAsync(string[] sql);

        /// <summary>
        /// 批处理
        /// </summary>
        /// <param name="sqls">SQL文集</param>
        /// <returns>被处理件数</returns>
        public int Batch(List<string> sqls);
        public Task<int> BatchAsync(List<string> sqls);

        /// <summary>
        /// 批处理
        /// </summary>
        /// <param name="tasks">处理任务列表</param>
        /// <returns>被处理件数</returns>
        public int Batch(List<object> tasks);
        public Task<int> BatchAsync(List<object> tasks);

        /// <summary>
        /// 是否健康
        /// </summary>
        /// <returns>是否健康</returns>
        public bool Health();
        public Task<bool> HealthAsync();
    }
}
