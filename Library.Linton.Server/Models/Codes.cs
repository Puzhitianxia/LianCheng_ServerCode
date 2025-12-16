using SqlSugar;

namespace Library.Linton.DaLian.Models
{
    /// <summary>
    /// 编码转换
    /// </summary>
    [SugarTable("Codes", TableDescription = "编码转换")]
    [Serializable]
    public class Codes
    {
        /// <summary>
        /// 种类
        /// </summary>
        [SugarColumn(IsPrimaryKey = true)]
        public string? Category { get; set; }

        /// <summary>
        /// 库位编号
        /// </summary>
        [SugarColumn(IsPrimaryKey = true)]
        public string? Code { get; set; }

        /// <summary>
        /// 名称
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 表示顺序
        /// </summary>
        public int Seq { get; set; }

        /// <summary>
        /// 备注
        /// </summary>
        public string? Notes { get; set; }
    }
}
