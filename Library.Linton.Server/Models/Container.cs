using CoreLibrary.Class;
using CoreLibrary.Interface;
using SqlSugar;
using System.Text.Json.Serialization;

namespace Library.Linton.DaLian.Models
{
    /// <summary>
    /// 容器
    /// </summary>
    [SugarTable("Container", TableDescription = "容器")]
    [Serializable]
    public class Container : IEntity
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
        /// 名称
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 种类
        /// </summary>
        public string? Category { get; set; }

        /// <summary>
        /// 位置
        /// </summary>
        public string? Location { get; set; }

        /// <summary>
        /// 是否启用
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// 是否锁定
        /// </summary>
        public bool IsLock { get; set; }

        /// <summary>
        /// 容量(可容纳量)
        /// </summary>
        public int Capacity { get; set; }

        /// <summary>
        /// 数量(当前数量)
        /// </summary>
        public int Count { get; set; }

        /// <summary>
        /// 时间
        /// </summary>
        [JsonConverter(typeof(DateTimeConverter))]
        public DateTime? DateTime { get; set; }
    }
}
