using CoreLibrary.Interface;
using SqlSugar;
using System.Text.Json.Serialization;

namespace Library.Linton.DaLian.Models
{
    /// <summary>
    /// 库位表
    /// </summary>
    [SugarTable("Storehouse", TableDescription = "仓库")]
    [Serializable]
    public class Storehouse : IEntity
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonIgnore]
        [SugarColumn(IsIgnore = true)]
        public long Id { get => ID; set => ID = ID == 0 ? value : ID; }

        /// <summary>
        /// 库位ID
        /// </summary>
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public long ID { get; set; }

        /// <summary>
        /// 库位编号
        /// </summary>
        public string? Code { get; set; }

        /// <summary>
        /// 名称
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 区域
        /// </summary>
        public string? Area { get; set; }

        /// <summary>
        /// 类型
        /// </summary>
        public string? Type { get; set; }

        /// <summary>
        /// 容量(可容纳量)
        /// </summary>
        public int Capacity { get; set; }

        /// <summary>
        /// 数量(当前数量)
        /// </summary>
        public int Count { get; set; }

        /// <summary>
        /// 是否启用
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// 是否为空
        /// </summary>
        public bool IsEmpty { get; set; }

        /// <summary>
        /// 是否锁定
        /// </summary>
        public bool IsLock { get; set; }

        /// <summary>
        /// 优先级
        /// </summary>
        public int Priority { get; set; }

        /// <summary>
        /// 行号
        /// </summary>
        public int RowNo { get; set; }

        /// <summary>
        /// 列号
        /// </summary>
        public int ColumnNo { get; set; }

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
