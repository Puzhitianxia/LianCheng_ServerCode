/*************************************************************************************
 * 文 件 名:HandleResponse
 * 描    述:客户端通用返回实体
 * 创 建 者:clark.yang
 * 创建时间:2024.08.23
*************************************************************************************/

namespace Library.Linton.Server.Models
{
    /// <summary>
    /// 客户端通用返回实体
    /// </summary>
    public class HandleResponse
    {
        /// <summary>
        /// 200正常，其他异常
        /// </summary>
        public int StatusCode { get; set; } = 200;
        /// <summary>
        /// 异常消息
        /// </summary>
        public string? Message { get; set; } = string.Empty;
        /// <summary>
        /// 业务数据
        /// </summary>
        public object? Result { get; set; }
    }

    /// <summary>
    /// 分页返回数据格式
    /// </summary>
    public class ResultPageModel<T>
    {
        /// <summary>
        /// 数据源
        /// </summary>
        public List<T>? List { get; set; }

        /// <summary>
        /// 总条目数
        /// </summary>
        public int Total { get; set; }

        /// <summary>
        /// 每页显示条目个数
        /// </summary>
        public int PageSize { get; set; }

        /// <summary>
        /// 当前页数
        /// </summary>
        public int CurrentPage { get; set; }
    }
}
