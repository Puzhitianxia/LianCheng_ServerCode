namespace CoreLibrary.Interface
{
    /// <summary>
    /// 仓库接口
    /// </summary>
    public interface IRepository<TEntity> where TEntity : class, IEntity
    {
        /// <summary>
        /// 名称
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 注释
        /// </summary>
        public string Comment { get; set; }

        /// <summary>
        /// 引用
        /// </summary>
        public string Reference { get; set; }

        /// <summary>
        /// 实体
        /// </summary>
        public List<TEntity> Entity { get; set; }
    }
}
