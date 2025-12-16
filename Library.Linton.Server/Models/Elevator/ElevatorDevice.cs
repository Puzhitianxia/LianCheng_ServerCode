/*************************************************************************************
 * 文 件 名: ElevatorDevice
 * 描    述: 电梯设备信息
 * 创 建 者: clark.yang
 * 创建时间: 2024.12.24
 *************************************************************************************/

using SqlSugar;

namespace Library.Linton.DaLian.Models
{
    [SugarTable("ElevatorDevice", TableDescription = "电梯")]
    [Serializable]
    /// <summary>
    /// 电梯设备信息
    /// </summary>
    public class ElevatorDevice
    {
        /// <summary>
        /// 主键
        /// </summary>
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public long Id { get; set; }
        /// <summary>
        /// 电梯编号
        /// </summary>
        public string? ElevatorNo {  get; set; }
        /// <summary>
        /// 电梯是否启用
        /// </summary>
        public bool IsEnable { get; set; } = true;
        /// <summary>
        /// 电梯故障
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public bool IsPLCStopped { get; set; } = false;        
        /// <summary>
        /// 是否运行中
        /// </summary>
        public bool IsRunning { get; set; } = false;
        /// <summary>
        /// 能力，可到达层数
        /// </summary>
        //public List<int> Ability { get; set; } = new List<int> { 1, 2 };
        /// <summary>
        /// 当前楼层
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public int? CurrentFloor {  get; set; }
        /// <summary>
        /// 上次任务时间
        /// </summary>
        public DateTime? LastRunningTime { get; set; }
        /// <summary>
        /// 执行中+预约任务
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public List<string> ElevatorTask { get; set; } = new List<string>();
        /// <summary>
        /// 当前任务
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public string? CurrentElevatorTask { get; set; }
        /// <summary>
        /// 预约的位置
        /// </summary>
        public string? ReservePoint { get; set; }
        /// <summary>
        /// 进入的位置
        /// </summary>
        public string? FromFloorInPoint { get; set; }
        /// <summary>
        /// 送货进入车出来关门位置
        /// </summary>
        public string? FromFloorOutPoint { get; set; }
        /// <summary>
        /// 到达指定楼层位置
        /// </summary>
        public string? ToFloorInPoint { get; set; }
        /// <summary>
        /// 接货小车出来关门的位置
        /// </summary>
        public string? ToFloorOutPoint { get; set; }

    }
}
