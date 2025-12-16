using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library.Linton.Server.Models
{
    /// <summary>
    /// AGV请求实体
    /// </summary>
    public class RequestAgvJob
    {
        /// <summary>
        /// 任务编号
        /// </summary>
        public string? JobId { get; set; }
        /// <summary>
        /// 起点
        /// </summary>
        public string? FromPoint { get; set; }
        /// <summary>
        /// 终点
        /// </summary>
        public string? ToPoint { get; set; }
        /// <summary>
        /// 任务模板
        /// </summary>
        public string? TaskType { get; set; }
        /// <summary>
        /// AGV编号
        /// </summary>
        public string? AgvNo { get; set; }
        /// <summary>
        /// 产线
        /// </summary>
        public int Line { get; set; }
        /// <summary>
        /// 作业单元编号
        /// </summary>
        public string? WorkUnit { get; set; }
        /// <summary>
        /// 当前点位
        /// </summary>
        public string? CurrentPoint { get; set; }
        /// <summary>
        /// 当前方法
        /// </summary>
        public string? CurrentMethod { get; set; }
        /// <summary>
        /// 产线服务器IP
        /// </summary>
        public string? IP { get; set; }
        /// <summary>
        /// 产线服务器端口
        /// </summary>
        public int? Port { get; set; }
        /// <summary>
        /// 任务状态 1待处理 200成功 500失败
        /// </summary>
        public int? Status { get; set; }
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
    }
}
