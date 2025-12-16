using SqlSugar;

namespace Library.Linton.DaLian.Models
{
    /// <summary>
    /// AGV位置对应表
    /// </summary>
    [SugarTable("AGVLocationMapping", TableDescription = "AGV位置对应表")]
    [Serializable]
    public class AGVLocationMapping
    {
        /// <summary>
        /// 位置
        /// </summary>
        public string? Location { get; set; }

        /// <summary>
        /// AGV点位
        /// </summary>
        public string? AGVPosition { get; set; }
    }
}
