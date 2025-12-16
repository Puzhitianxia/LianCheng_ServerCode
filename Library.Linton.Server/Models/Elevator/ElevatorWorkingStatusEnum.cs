/*************************************************************************************
 * 文 件 名: ElevatorWorkingStatusEnum
 * 描    述: 电梯状态
 * 创 建 者: clark.yang
 * 创建时间: 2024.12.24
 *************************************************************************************/

namespace Library.Linton.DaLian.Models
{
    /// <summary>
    /// 电梯状态
    /// </summary>
    public enum ElevatorWorkingStatusEnum
    {
        /// <summary>
        /// 0.默认预约状态
        /// </summary>
        Reserve = 0,
        /// <summary>
        /// 1.呼叫电梯
        /// </summary>
        Call = 1,
        /// <summary>
        /// 2.电梯到达
        /// </summary>
        CallArrived,
        /// <summary>
        /// 3.准备进入电梯(在电梯前点位)
        /// </summary>
        ReadyInto,
        /// <summary>
        /// 4.进入电梯完成(小车离开电梯，关闭门)
        /// </summary>
        IntoComplated,
        /// <summary>
        /// 5.开始运输
        /// </summary>
        Transit,
        /// <summary>
        /// 6.运输到达楼层
        /// </summary>
        TransitArrived,
        /// <summary>
        /// 7.运输完成
        /// </summary>
        TransitComplated,
        /// <summary>
        /// 8.出箱完成
        /// </summary>
        ComeOutComplated,
        /// <summary>
        /// 完成，取消
        /// </summary>
        Closed
    }
}
