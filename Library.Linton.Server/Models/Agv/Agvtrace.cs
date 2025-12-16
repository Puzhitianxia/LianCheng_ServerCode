/*************************************************************************************
 * 文 件 名:Agvtrace
 * 描    述:追踪实体
 * 创 建 者:clark.yang
 * 创建时间:2024.10.18
*************************************************************************************/

using SqlSugar;

namespace Library.Linton.Server.Models
{
    /// <summary>
    /// 追踪实体
    /// </summary>
    [SugarTable("Agvtrace")]
    public class Agvtrace
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]//数据库是自增才配自增
        public int Id { get; set; }
        /// <summary>
        /// 业务信息
        /// </summary>
        public string? Key { get; set; }
        /// <summary>
        /// 活动类型
        /// </summary>
        public string? ActionType { get; set; }
        /// <summary>
        /// 追踪消息
        /// </summary>
        public string? Content { get; set; }
        /// <summary>
        /// 异常信息等
        /// </summary>
        public string? Message { get; set; }
        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime Created { get; set; }
        /// <summary>
        /// 是否支持重放（API返回失败）
        /// </summary>
        public bool? IsReplay { get; set; }
        /// <summary>
        /// URL
        /// </summary>
        public string? APIUrl { get; set; }
        /// <summary>
        /// 重放结果
        /// </summary>
        public string? ReplayResult { get; set; }
    }
}
