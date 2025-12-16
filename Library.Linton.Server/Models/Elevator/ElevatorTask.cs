/*************************************************************************************
 * 文 件 名: ElevatorTask
 * 描    述: 电梯任务
 * 创 建 者: clark.yang
 * 创建时间: 2024.12.24
 *************************************************************************************/

using SqlSugar;

namespace Library.Linton.DaLian.Models
{
    /// <summary>
    /// 电梯任务
    /// </summary>
    [SugarTable("ElevatorTask", TableDescription = "电梯任务")]
    [Serializable]
    public class ElevatorTask
    {
        /// <summary>
        /// 主键
        /// </summary>
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public long Id { get; set; }
        /// <summary>
        /// 任务编号，基因算法JobId+ElevatorNo+随机数
        /// </summary>
        public string? TaskNo {  get; set; }
        /// <summary>
        /// 电梯编号
        /// </summary>
        public string? ElevatorNo { get; set; }
        /// <summary>
        /// 起点楼层
        /// </summary>
        public int? FromFloor { get; set; }
        /// <summary>
        /// 终点楼层
        /// </summary>
        public int? ToFloor { get; set; }
        /// <summary>
        /// 电梯任务是1->2 up/2->1 down
        /// </summary>
        public string? Direction { get; set; }
        /// <summary>
        /// AGV任务编号(当前)
        /// </summary>
        public string? JobId {  get; set; }
        /// <summary>
        /// 第一段AGV任务编号
        /// </summary>
        public string? FirstJobId { get; set; }
        /// <summary>
        /// 最终位置
        /// </summary>
        public string? FinalPoint { get; set; }
        /// <summary>
        /// 任务状态
        /// </summary>
        public int Status { get; set; } = 0;
        /// <summary>
        /// 优先级
        /// </summary>
        public int? Priority { get; set; }
        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime? CreateTime { get; set; }

        /// <summary>
        /// 业务端IP
        /// </summary>
        public string? Ip { get; set; }
        /// <summary>
        /// 业务端口
        /// </summary>
        public int? Port { get; set; }
        /// <summary>
        /// 业务产线
        /// </summary>
        public int? Line { get; set; }
        /// <summary>
        /// 作业单元
        /// </summary>
        public string? WorkUnit {  get; set; }
    }
}
