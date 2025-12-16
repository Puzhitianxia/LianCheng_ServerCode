using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library.Linton.Server.Models.Agv
{
    /// <summary>
    /// 通用AGV回调实体
    /// </summary>
    public class CommonCallBackEntity
    {
        /// <summary>
        /// 当前点位
        /// </summary>
        public string? CurrentPosition { get; set; }
        /// <summary>
        /// 当前方法
        /// </summary>
        public string? Method { get; set; }
        /// <summary>
        /// 任务编号
        /// </summary>
        public string? JobId { get; set; }
        /// <summary>
        /// 原始json
        /// </summary>
        public string? Json { get; set; }
        /// <summary>
        /// 任务实体
        /// </summary>
        public Agvtask? Job { get; set; }
    }
}
