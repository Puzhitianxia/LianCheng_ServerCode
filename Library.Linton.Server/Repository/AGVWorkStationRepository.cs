using CoreLibrary.Interface;
using Library.Linton.DaLian.Models;
using log4net;

namespace Library.Linton.DaLian.Repository
{
    /// <summary>
    /// AGV工位仓库
    /// </summary>
    public class AGVWorkStationRepository : BaseRepository
    {
        /// <summary>
        /// 表名
        /// </summary>
        private const string entity = "AGVWorkStation";

        /// <summary>
        /// 数据库组件
        /// </summary>
        public new CoreLibrary.Interface.IDbComponent? DB
        {
            get => base.DB;
            set
            {
                base.DB = value;
            }
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="log">日志</param>
        public AGVWorkStationRepository(ILog? log = null) : base(entity, log) { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="db">数据库组件</param>
        /// <param name="log">日志</param>
        public AGVWorkStationRepository(IDbComponent db, ILog? log = null) : base(db, entity, log) { }

        /// <summary>
        /// 获取可用的AGV工作站集合
        /// </summary>
        /// <returns></returns>
        public async Task<(int, int, List<AGVWorkStation>?, string?)> GetEnabledWorkStationsAsync(int top = 0, int lines = 999, string? orderby = null, string? nextPageLink = null, bool isCache = true)
        {
            try
            {
                return await GetAsync<AGVWorkStation>(where: "IsEnabled = 1", top: top, lines: lines, orderby: orderby, nextPageLink: nextPageLink, isCache: isCache);
            }
            catch (Exception ex)
            {
                Log?.Error($"获取可用AGV工作站异常: {ex}");
                throw;
            }
        }
    }
}
