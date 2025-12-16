using System.ComponentModel.DataAnnotations;

namespace PlcAPI
{
    /// <summary>
    /// 请求内容
    /// </summary>
    public class WriteBody
    {
        /// <summary>
        /// 设备
        /// </summary>
        [Required(ErrorMessage = "必须项")]
        public PlcBody? Terminal { get; set; }

        /// <summary>
        /// 项目值
        /// </summary>
        public List<PointBody>? Point { get; set; }

        /// <summary>
        /// 项目值
        /// </summary>
        public string? Context { get; set; }
    }

    /// <summary>
    /// PLC 请求内容
    /// </summary>
    public class PlcBody
    {
        /// <summary>
        /// 设备
        /// </summary>
        [Required(ErrorMessage = "必须项")]
        public string? Terminal { get; set; }

        /// <summary>
        /// 地址
        /// </summary>
        public string? Ip { get; set; }

        /// <summary>
        /// 端口
        /// </summary>
        public int? Port { get; set; }

        /// <summary>
        /// 类型
        /// </summary>
        public string? Type { get; set; }

        /// <summary>
        /// DB块
        /// </summary>
        public int Db { get; set; }

        /// <summary>
        /// 模块
        /// </summary>
        public string? Module { get; set; }

        /// <summary>
        /// 存储区
        /// </summary>
        public string? Area { get; set; }

        /// <summary>
        /// 模式(标签: Tag; 地址: #Tag)
        /// </summary>
        public string? Mode { get; set; }
    }

    /// <summary>
    /// 点位
    /// </summary>
    public class PointBody
    {
        /// <summary>
        /// 类型
        /// </summary>
        public string Type { get; set; } = "BOOL";

        /// <summary>
        /// 名称
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 偏移量
        /// </summary>
        public float Offset { get; set; }

        /// <summary>
        /// 地址
        /// </summary>
        public string Address { get; set; } = string.Empty;

        /// <summary>
        /// 下标
        /// </summary>
        public string Index { get; set; } = string.Empty;

        /// <summary>
        /// 长度
        /// </summary>
        public int Length { get; set; }

        /// <summary>
        /// 值
        /// </summary>
        public string? Value { get; set; }
    }

    /// <summary>
    /// 任务请求内容
    /// </summary>
    public class PlcJob
    {
        /// <summary>
        /// 任务名称
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 任务描述
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// 时间间隔（刷新频率）
        /// </summary>
        public double Interval { get; set; }

        /// <summary>
        /// 持续时间（保存频率）
        ///    Duration             IsOnChanged     
        ///       0                       False                与Interval相同频率只保存到缓存中不保存到DB
        ///       0                       True                 只变更时保存
        ///      <0                       False                不保存
        ///      <0                       True                 只变更时只保存到缓存中不保存到DB
        ///      >0                       False                达到Duration间隔时保存
        ///      >0                       True                 达到Duration间隔或发生变更时保存
        /// </summary>
        public double Duration { get; set; }

        /// <summary>
        /// 任务是否可用
        /// </summary>
        public bool Enabled { get; set; } = false;

        /// <summary>
        /// 数据变更时保存
        /// </summary>
        public bool IsOnChanged { get; set; } = false;

        /// <summary>
        ///  执行状态
        /// </summary>
        public bool State { get; set; } = false;

        /// <summary>
        /// 是否被初始化过
        /// </summary>
        public bool IsInitialized { get; set; } = false;

        /// <summary>
        /// 任务内容
        /// </summary>
        public List<PlcBody> Content { get; set; } = new();

        /// <summary>
        /// 是否删除任务
        /// </summary>
        public bool Remove { get; set; } = false;

        /// <summary>
        /// 下一个刷新周期
        /// </summary>
        public DateTime NextInterval = DateTime.MinValue;

        /// <summary>
        /// 下一个保存周期
        /// </summary>
        public DateTime NextDuration = DateTime.MinValue;
    }
}
