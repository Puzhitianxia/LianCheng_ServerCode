/*************************************************************************************
 * 文 件 名:PortalListResponse
 * 描    述:运维端列表实体
 * 创 建 者:clark.yang
 * 创建时间:2024.10.9
*************************************************************************************/

namespace Library.Linton.Server.Models
{
    /// <summary>
    /// 运维端列表实体
    /// </summary>
    public class PagedResponse : PageInfo
    {
        /// <summary>
        /// 200正常，其他异常
        /// </summary>
        public int StatusCode { get; set; } = 200;
        /// <summary>
        /// 业务数据
        /// </summary>
        public object? Data { get; set; }
        /// <summary>
        /// 错误消息
        /// </summary>
        public string? Message { get; set; }

    }

    /// <summary>
    /// 分页类
    /// </summary>
    public class PageInfo
    {
        /// <summary>
        /// 总记录数
        /// </summary>
        public int Total { get; set; }
        /// <summary>
        /// 每页记录数
        /// </summary>
        public int PageSize { get; set; }
        /// <summary>
        /// 当前页码从1开始
        /// </summary>
        public int CurrentPage { get; set; }
    }
}
