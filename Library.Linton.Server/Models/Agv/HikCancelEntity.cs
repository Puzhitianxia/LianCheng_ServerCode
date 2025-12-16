using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library.Linton.Server.Models.Agv
{
    /// <summary>
    /// 海康取消请求实体
    /// </summary>
    public class HikCancelEntity
    {
        /// <summary>
        /// 唯一识别号，每次不可相同
        /// </summary>
        public string? reqCode { get; set; }
        /// <summary>
        /// 请求时间 yyyy-MM-dd HH:mm:ss
        /// </summary>
        public string? reqTime { get; set; }

        /// <summary>
        /// 系统任务号
        /// </summary>
        public string? taskCode { get; set; }
    }
}
