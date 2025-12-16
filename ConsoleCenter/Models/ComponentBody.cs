using CoreLibrary.Interface;
using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;

namespace ConsoleCenter.Models
{
    /// <summary>
    /// 组件结构体
    /// </summary>
    public class ComponentBody : IComponent
    {
        /// <summary>
        /// 组件
        /// </summary>
        [Required(ErrorMessage = "必须项")]
        public string? Component { get; set; }

        /// <summary>
        /// 名称
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 描述
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// 引用项
        /// </summary>
        public string? Reference { get; set; }

        /// <summary>
        /// 是否可用
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// 组件配置
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore, Newtonsoft.Json.JsonIgnore]
        public ConcurrentDictionary<string, ComponentSettingBody> DictComponentSetting { get; set; } = new ConcurrentDictionary<string, ComponentSettingBody>();
        public List<ComponentSettingBody> ComponentSettings
        {
            get
            {
                // 获取作业单元列表配置
                return DictComponentSetting.Values.ToList();
            }

            set
            {
                if (value != null && value.Any())
                {
                    // 更新作业单元列表配置
                    DictComponentSetting.Update(value, isModify: false);
                }
            }
        }

        [System.Text.Json.Serialization.JsonIgnore, Newtonsoft.Json.JsonIgnore]
        public List<IComponentSetting> ComponentSetting => ComponentSettings.ToList<IComponentSetting>();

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
