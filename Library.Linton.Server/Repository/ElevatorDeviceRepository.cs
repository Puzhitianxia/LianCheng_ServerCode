using log4net;

namespace Library.Linton.DaLian.Repository
{
    /// <summary>
    /// 电梯设备仓库
    /// </summary>
    public class ElevatorDeviceRepository : BaseRepository
    {
        /// <summary>
        /// 表名
        /// </summary>
        private const string entity = "ElevatorDevice";

        /// <summary>
        /// 构造函数
        /// </summary>
        public ElevatorDeviceRepository(ILog? log = null) : base(entity, log) { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="db">数据库组件</param>
        public ElevatorDeviceRepository(DbComponent db, ILog? log = null) : base(db, entity, log) => DB = db;
    }
}
