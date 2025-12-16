using SqlSugar;
using System.Text.Json.Serialization;

namespace Library.Linton.DaLian.Models
{
    /// <summary>
    /// 规则配置
    /// </summary>
    [SugarTable("Rules", TableDescription = "规则配置")]
    [Serializable]
    public class Rules
    {
        /// <summary>
        /// 类型
        /// </summary>
        public string? Type { get; set; }

        /// <summary>
        /// 是否启用
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// 优先级
        /// </summary>
        public int Priority { get; set; }

        /// <summary>
        /// 条件1
        /// </summary>
        public string? Condition1 { get; set; }

        /// <summary>
        /// 条件2
        /// </summary>
        public string? Condition2 { get; set; }

        /// <summary>
        /// 条件3
        /// </summary>
        public string? Condition3 { get; set; }

        /// <summary>
        /// 条件4
        /// </summary>
        public string? Condition4 { get; set; }

        /// <summary>
        /// 条件5
        /// </summary>
        public string? Condition5 { get; set; }

        /// <summary>
        /// 条件6
        /// </summary>
        public string? Condition6 { get; set; }

        /// <summary>
        /// 条件7
        /// </summary>
        public string? Condition7 { get; set; }

        /// <summary>
        /// 条件8
        /// </summary>
        public string? Condition8 { get; set; }

        /// <summary>
        /// 条件9
        /// </summary>
        public string? Condition9 { get; set; }

        /// <summary>
        /// 条件10
        /// </summary>
        public string? Condition10 { get; set; }

        /// <summary>
        /// 索引器
        /// </summary>
        /// <param name="index">下标</param>
        /// <returns>条件</returns>
        [JsonIgnore]
        [SugarColumn(IsIgnore = true)]
        public string? this[int index]
        {
            get
            {
                string? condition = null;

                switch (index)
                {
                    case 1:
                        condition = Condition1;
                        break;
                    case 2:
                        condition = Condition2;
                        break;
                    case 3:
                        condition = Condition3;
                        break;
                    case 4:
                        condition = Condition4;
                        break;
                    case 5:
                        condition = Condition5;
                        break;
                    case 6:
                        condition = Condition6;
                        break;
                    case 7:
                        condition = Condition7;
                        break;
                    case 8:
                        condition = Condition8;
                        break;
                    case 9:
                        condition = Condition9;
                        break;
                    case 10:
                        condition = Condition10;
                        break;
                }

                return condition;
            }

            set
            {
                switch (index)
                {
                    case 1:
                        Condition1 = value;
                        break;
                    case 2:
                        Condition2 = value;
                        break;
                    case 3:
                        Condition3 = value;
                        break;
                    case 4:
                        Condition4 = value;
                        break;
                    case 5:
                        Condition5 = value;
                        break;
                    case 6:
                        Condition6 = value;
                        break;
                    case 7:
                        Condition7 = value;
                        break;
                    case 8:
                        Condition8 = value;
                        break;
                    case 9:
                        Condition9 = value;
                        break;
                    case 10:
                        Condition10 = value;
                        break;
                }
            }
        }
    }
}
