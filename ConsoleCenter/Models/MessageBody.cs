using System.ComponentModel.DataAnnotations;

namespace ConsoleCenter.Models
{
    /// <summary>
    /// 消息通信结构体
    /// </summary>
    public class MessageBody
    {
        /// <summary>
        /// 发送源产线信息
        /// </summary>
        public ProductLineBody? Sender { get; set; }

        /// <summary>
        /// 目标产线
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "必须项")]
        public int Line { get; set; }

        /// <summary>
        /// 目标作业单无
        /// </summary>
        [Required(ErrorMessage = "必须项")]
        public string? Workunit { get; set; }

        /// <summary>
        /// 消息内容
        /// </summary>
        public string? Message { get; set; }
    }
}
