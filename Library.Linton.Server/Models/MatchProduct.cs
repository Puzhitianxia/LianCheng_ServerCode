using CoreLibrary.Class;
using CoreLibrary.Interface;
using SqlSugar;
using System.Text.Json.Serialization;

namespace Library.Linton.DaLian.Models
{
    /// <summary>
    /// 配棒记录
    /// </summary>
    [SugarTable("MatchProduct", TableDescription = "配棒记录")]
    [Serializable]
    public class MatchProduct : IEntity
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
        /// 晶编1
        /// </summary>
        public string? Code1 { get; set; }

        /// <summary>
        /// 晶编2
        /// </summary>
        public string? Code2 { get; set; }

        /// <summary>
        /// 产线
        /// </summary>
        public int? Line { get; set; }

        /// <summary>
        /// 配棒类型
        /// </summary>
        public string? Type { get; set; }

        /// <summary>
        /// 设备ID
        /// </summary>
        public int? DeviceId { get; set; }

        /// <summary>
        /// 配棒时间
        /// </summary>
        public DateTime? DateTime { get; set; }
    }
}
