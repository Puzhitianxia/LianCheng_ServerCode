/*************************************************************************************
 * 文 件 名:ErrorRequest
 * 描    述:AGV异常请求实体(查询条件)
 * 创 建 者:clark.yang
 * 创建时间:2024.10.24
*************************************************************************************/

namespace Library.Linton.Server.Models
{
    /// <summary>
    /// AGV异常请求实体(查询条件)
    /// </summary>
    public class TraceRequest
    {
        /// <summary>
        /// 任务编号
        /// </summary>
        public string? JobId { get; set; }
        /// <summary>
        /// 活动
        /// </summary>
        public string? ActionType { get; set; }
        /// <summary>
        /// 开始范围
        /// </summary>
        public DateTime? StartTime { get; set; }
        /// <summary>
        /// 结束范围
        /// </summary>
        public DateTime? EndTime { get; set; }
        /// <summary>
        /// 分页信息
        /// </summary>
        public PageInfo Page { get; set; } = new PageInfo() { CurrentPage = 1, PageSize = 10 };
        /// <summary>
        /// 是否支持重放（API返回失败）
        /// </summary>
        public bool? IsReplay { get; set; }
        /// <summary>
        /// 主键列表
        /// </summary>
        public List<int> ids { get; set; } = new List<int>();
    }
}
