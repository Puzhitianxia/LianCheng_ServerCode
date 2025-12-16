using SqlSugar;

namespace Library.Linton.DaLian.Models
{
    /// <summary>
    /// AGV工作站对应表
    /// </summary>
    [SugarTable("AGVWorkStation", TableDescription = "AGV工作站对应表")]
    [Serializable]
    public class AGVWorkStation
    {
        /// <summary>
        /// 工位ID
        /// </summary>
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public int WorkStationID { get; set; }

        /// <summary>
        /// 工位编号
        /// </summary>
        public string? WorkStationNo { get; set; }

        /// <summary>
        /// 车间/区域
        /// </summary>
        public string? WorkArea { get; set; }

        /// <summary>
        /// 工位类型（加工工位、上料工位、下料工位、上下料工位）
        /// </summary>
        public string? WorkStationType { get; set; }
        /// <summary>
        /// 是否可用
        /// </summary>
        public bool? IsEnabled { get; set; }
        /// <summary>
        /// 是否是空的,占用状态
        /// </summary>
        public bool? IsEmpty { get; set; }


        /// <summary>
        ///自动锁定
        /// </summary>
        public bool? AutoLock { get; set; }
        /// <summary>
        /// 是否锁定，作业过程中锁定
        /// </summary>
        public bool? IsLock { get; set; }

        /// <summary>
        /// 是否被预约，作业过程中锁定
        /// </summary>
        public bool? Isordered { get; set; }
        /// <summary>
        /// 预约时间
        /// </summary>
        public DateTime? OrderTime { get; set; }
        /// <summary>
        /// 预约前半任务ID
        /// </summary>
        public string? FirstJobID { get; set; }
        /// <summary>
        /// 预约后半任务ID
        /// </summary>
        public string? SecondID { get; set; }
        /// <summary>
        /// 优先级
        /// </summary>
        public int? Priority { get; set; }

        /// <summary>
        /// 关联产线
        /// </summary>
        public string? ProductLine { get; set; }

        /// <summary>
        /// 关联设备
        /// </summary>
        public string? DeviceNo { get; set; }

        /// <summary>
        /// 叫料请求
        /// </summary>
        public bool? LoadRequest { get; set; }
        /// <summary>
        /// 叫料时间
        /// </summary>
        public DateTime? LoadRequestTime { get; set; }

        /// <summary>
        /// 上料响应
        /// </summary>
        public bool? LoadResponse { get; set; }

        /// <summary>
        /// 下料请求
        /// </summary>
        public bool? UnLoadRequest { get; set; }
        /// <summary>
        /// 下料请求时间
        /// </summary>
        public DateTime? UnLoadRequestTime { get; set; }
        /// <summary>
        /// 下料响应
        /// </summary>
        public bool? UnLoadResponse { get; set; }

        /// <summary>
        /// 备注1
        /// </summary>
        public string? Remark1 { get; set; }
        /// <summary>
        /// 备注2
        /// </summary>
        public string? Remark2 { get; set; }
        /// <summary>
        /// / 备注3
        /// </summary>
        public string? Remark3 { get; set; }
        /// <summary>
        /// / 备注4
        /// </summary>
        public string? Remark4 { get; set; }
        /// <summary>
        /// / 备注5
        /// </summary>
        public string? Remark5 { get; set; }
        /// <summary>
        /// 当前工序
        /// </summary>
        public string? TheProcess { get; set; }
        /// <summary>
        /// 下游工序
        /// </summary>
        public string? NextProcess { get; set; }
    }
}
