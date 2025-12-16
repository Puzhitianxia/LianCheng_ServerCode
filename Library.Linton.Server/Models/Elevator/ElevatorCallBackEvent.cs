/*************************************************************************************
 * 文 件 名: ElevatorCallBackEvent
 * 描    述: 电梯事件回调
 * 创 建 者: clark.yang
 * 创建时间: 2024.12.24
 *************************************************************************************/

namespace Library.Linton.DaLian.Models
{
    /// <summary>
    /// 电梯事件回调
    /// </summary>
    public class ElevatorCallBackEvent
    {
        /// <summary>
        /// 任务编号，基因算法JobId+ElevatorNo+随机数
        /// </summary>
        public string? TaskNo { get; set; }
        /// <summary>
        /// AGV任务编号
        /// </summary>
        public string? JobId { get; set; }
        /// <summary>
        /// 电梯编号
        /// </summary>
        public string? ElevatorNo { get; set; }
        /// <summary>
        /// 出发楼层电梯内点位(电梯属性)
        /// </summary>
        public string? FromFloorInPoint { get; set; }
        /// <summary>
        /// 目标楼层电梯内点位(电梯属性)
        /// </summary>
        public string? ToFloorInPoint { get; set; }
        /// <summary>
        /// 最终位置(随实际业务变化)
        /// </summary>
        public string? FinalPoint { get; set; }
        /// <summary>
        /// 状态 8个
        /// </summary>
        public int Status { get; set; } = 0;
    }
}
