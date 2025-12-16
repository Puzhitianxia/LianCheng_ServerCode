using CoreLibrary.Interface;
using SqlSugar;
using System.Text.Json.Serialization;

namespace Library.Linton.DaLian.Models
{
    /// <summary>
    /// 产品
    /// </summary>
    [SugarTable("Products", TableDescription = "产品")]
    [Serializable]
    public class Products : IEntity
    {
        /// <summary>
        /// ID
        /// </summary>
        [JsonIgnore]
        [SugarColumn(IsIgnore = true)]
        public long Id { get => ID; set => ID = ID == 0 ? value : ID; }

        /// <summary>
        /// ID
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
        /// 种类
        /// </summary>
        public string? Category { get; set; }

        /// <summary>
        /// 位置编码
        /// </summary>
        public string? PositionCode { get; set; }

        /// <summary>
        /// 位置类型
        /// </summary>
        public string? PositionType { get; set; }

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
        /// 长度
        /// </summary>
        public float Length { get; set; }

        /// <summary>
        /// 是否锁定
        /// </summary>
        public bool IsLock { get; set; }

        /// <summary>
        /// 状态
        /// </summary>
        public string? Status { get; set; }

        /// <summary>
        /// 等级
        /// </summary>
        public string? Grade { get; set; }

        /// <summary>
        /// 入库记录ID
        /// </summary>
        public long? WarehouseID { get; set; }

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
