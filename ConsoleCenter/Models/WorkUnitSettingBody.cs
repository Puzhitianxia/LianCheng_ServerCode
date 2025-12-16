using CoreLibrary.Interface;
using System.ComponentModel.DataAnnotations;

namespace ConsoleCenter.Models
{
    /// <summary>
    /// 作业单元配置结构体
    /// </summary>
    public class WorkUnitSettingBody : IWorkUnitSetting
    {
        /// <summary>
        /// 项目
        /// </summary>
        [Required(ErrorMessage = "必须项")]
        public string? Key { get; set; }

        /// <summary>
        /// 名称
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 值
        /// </summary>
        [Required(ErrorMessage = "必须项")]
        public string? Value { get; set; }

        /// <summary>
        /// 描述
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// 是否可用
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore, Newtonsoft.Json.JsonIgnore]
        public DateTime? CreateDateTime { get; set; }
        public string? CreateTime => CreateDateTime?.ToString("yyyy/MM/dd HH:mm:ss.fff");

        /// <summary>
        /// 变更时间
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore, Newtonsoft.Json.JsonIgnore]
        public DateTime? ModifyDateTime { get; set; }
        public string? ModifyTime => ModifyDateTime?.ToString("yyyy/MM/dd HH:mm:ss.fff");

        /// <summary>
        /// 是否被删除
        /// </summary>
        public bool IsRemoved { get; set; } = false;
    }
}
