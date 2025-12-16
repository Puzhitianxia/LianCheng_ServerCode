using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library.Linton.Server.Models.Agv
{
    /// <summary>
    /// 海康回调事件实体
    /// </summary>
    public class CallBackEntity
    {
        /// <summary>
        /// 当前点位
        /// </summary>
        public string currentPositionCode { get; set; }
        /// <summary>
        /// 当前方法
        /// </summary>
        public string method { get; set; }
        /// <summary>
        /// 任务编号
        /// </summary>
        public string taskCode { get; set; }
        /// <summary>
        /// AGV编号
        /// </summary>
        public string? robotCode { get; set; }
        /// <summary>
        /// 其他内容
        /// </summary>
        public object? data { get; set; }
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="taskCode"></param>
        /// <param name="currentPositionCode"></param>
        /// <param name="method"></param>
        public CallBackEntity(string taskCode, string currentPositionCode, string method)
        {
            this.taskCode = taskCode;
            this.currentPositionCode = currentPositionCode;
            this.method = method;
        }
    }
}
