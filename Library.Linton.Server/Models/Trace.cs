using CoreLibrary.Class;
using CoreLibrary.Interface;
using SqlSugar;
using System.Text.Json.Serialization;

namespace Library.Linton.DaLian.Models
{
    /// <summary>
    /// 过站记录
    /// </summary>
    [SugarTable("Trace", TableDescription = "过站记录")]
    [Serializable]
    public class Trace : IEntity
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
        /// 过站类型
        /// </summary>
        public string? Type { get; set; }

        /// <summary>
        /// 物料晶编
        /// </summary>
        public string? ProductCode { get; set; }

        /// <summary>
        /// 物料名称
        /// </summary>
        public string? ProductName { get; set; }

        /// <summary>
        /// 物料种类
        /// </summary>
        public string? ProductCategory { get; set; }

        /// <summary>
        /// 物料型号
        /// </summary>
        public string? ProductModel { get; set; }

        /// <summary>
        /// 物料规格
        /// </summary>
        public string? ProductSpec { get; set; }

        /// <summary>
        /// 物料子规格
        /// </summary>
        public string? ProductSubSpec { get; set; }

        /// <summary>
        /// 物料长度
        /// </summary>
        public float ProductLength { get; set; }

        /// <summary>
        /// 物料等级
        /// </summary>
        public string? ProductGrade { get; set; }

        /// <summary>
        /// 位置编码
        /// </summary>
        public string? PositionCode { get; set; }

        /// <summary>
        /// 位置类型
        /// </summary>
        public string? PositionType { get; set; }

        /// <summary>
        /// 时间
        /// </summary>
        public DateTime? DateTime { get; set; }

        /// <summary>
        /// 方向标识
        /// </summary>
        public string? Identify { get; set; }

        /// <summary>
        /// 标记
        /// </summary>
        public int? Mark { get; set; }

        /// <summary>
        /// 备注1
        /// </summary>
        public string? Note1 { get; set; }

        /// <summary>
        /// 备注2
        /// </summary>
        public string? Note2 { get; set; }

        /// <summary>
        /// 备注3
        /// </summary>
        public string? Note3 { get; set; }

        /// <summary>
        /// 备注4
        /// </summary>
        public string? Note4 { get; set; }

        /// <summary>
        /// 备注5
        /// </summary>
        public string? Note5 { get; set; }

        /// <summary>
        /// 索引器
        /// </summary>
        /// <param name="index">下标</param>
        /// <returns>备注</returns>
        [JsonIgnore]
        [SugarColumn(IsIgnore = true)]
        public string? this[int index]
        {
            get
            {
                string? note = null;

                switch (index)
                {
                    case 1:
                        note = Note1;
                        break;
                    case 2:
                        note = Note2;
                        break;
                    case 3:
                        note = Note3;
                        break;
                    case 4:
                        note = Note4;
                        break;
                    case 5:
                        note = Note5;
                        break;
                }

                return note;
            }

            set
            {
                switch (index)
                {
                    case 1:
                        Note1 = value;
                        break;
                    case 2:
                        Note2 = value;
                        break;
                    case 3:
                        Note3 = value;
                        break;
                    case 4:
                        Note4 = value;
                        break;
                    case 5:
                        Note5 = value;
                        break;
                }
            }
        }
    }
}
