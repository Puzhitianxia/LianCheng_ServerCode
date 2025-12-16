using CoreLibrary.Class;
using CoreLibrary.Interface;
using SqlSugar;
using System.Text.Json.Serialization;

namespace Library.Linton.DaLian.Models
{
    /// <summary>
    /// 设备
    /// </summary>
    [SugarTable("Device", TableDescription = "设备")]
    [Serializable]
    public class Device : IEntity
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonIgnore]
        [SugarColumn(IsIgnore = true)]
        public long Id { get => ID; set => ID = ID == 0 ? value : ID; }

        /// <summary>
        /// 种类
        /// </summary>
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public long ID { get; set; }

        /// <summary>
        /// 编号
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// 子编号
        /// </summary>
        public string? SubCode { get; set; }

        /// <summary>
        /// 名称
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 种类
        /// </summary>
        public string? Category { get; set; }

        /// <summary>
        /// 区域
        /// </summary>
        public string? Area { get; set; }

        /// <summary>
        /// 设备产线
        /// </summary>
        public int? DeviceLine { get; set; }

        /// <summary>
        /// 设备地址
        /// </summary>
        public string? IP { get; set; }

        /// <summary>
        /// 是否启用
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// 是否活动
        /// </summary>
        public bool IsActived { get; set; }

        /// <summary>
        /// 型号
        /// </summary>
        public string? Model { get; set; }

        /// <summary>
        /// 规格
        /// </summary>
        public string? Spec { get; set; }

        /// <summary>
        /// 子规格
        /// </summary>
        public string? SubSpec { get; set; }

        /// <summary>
        /// 等级
        /// </summary>
        public string? Grade { get; set; }

        /// <summary>
        /// 启用时间
        /// </summary>
        public DateTime? StartTime { get; set; }

        /// <summary>
        /// 加工时间
        /// </summary>
        public DateTime? ProcessingTime { get; set; }

        /// <summary>
        /// 状态
        /// </summary>
        public string? Status { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime? CreateTime { get; set; }

        /// <summary>
        /// 变更时间
        /// </summary>
        public DateTime? ModifyTime { get; set; }
    }
}
