using log4net;

namespace Library.Linton.DaLian.Repository
{
    /// <summary>
    /// 电梯任务仓库
    /// </summary>
    public class ElevatorTaskRepository : BaseRepository
    {
        /// <summary>
        /// 表名
        /// </summary>
        private const string entity = "ElevatorTask";

        /// <summary>
        /// 构造函数
        /// </summary>
        public ElevatorTaskRepository(ILog? log = null) : base(entity, log) { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="db">数据库组件</param>
        public ElevatorTaskRepository(DbComponent db, ILog? log = null) : base(db, entity, log) => DB = db;
    }
}
