using CoreLibrary.Interface;
using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;

namespace ConsoleCenter.Models
{
    /// <summary>
    /// 作业单元结构体
    /// </summary>
    public class WorkUnitBody : IWorkUnit
    {
        /// <summary>
        /// 作业单元
        /// </summary>
        [Required(ErrorMessage = "必须项")]
        public string? WorkUnit { get; set; }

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
        /// 作业单元配置
        /// </summary>[System.Text.Json.Serialization.JsonIgnore]
        [System.Text.Json.Serialization.JsonIgnore, Newtonsoft.Json.JsonIgnore]
        public ConcurrentDictionary<string, WorkUnitSettingBody> DictWorkUnitSetting { get; set; } = new ConcurrentDictionary<string, WorkUnitSettingBody>();
        public List<WorkUnitSettingBody> WorkUnitSettings
        {
            get
            {
                // 获取作业单元列表配置
                return DictWorkUnitSetting.Values.ToList();
            }

            set
            {
                if (value != null && value.Any())
                {
                    // 更新作业单元列表配置
                    DictWorkUnitSetting.Update(value, isModify: false);
                }
            }
        }

        [System.Text.Json.Serialization.JsonIgnore, Newtonsoft.Json.JsonIgnore]
        public List<IWorkUnitSetting> WorkUnitSetting => WorkUnitSettings.ToList<IWorkUnitSetting>();

        /// <summary>
        /// 组件
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore, Newtonsoft.Json.JsonIgnore]
        public ConcurrentDictionary<string, ComponentBody> DictComponent = new ConcurrentDictionary<string, ComponentBody>();
        public List<ComponentBody> Components
        {
            get
            {
                // 获取组件列表配置
                return DictComponent.Values.ToList();
            }

            set
            {
                if (value != null && value.Any())
                {
                    // 更新组件列表配置
                    DictComponent.Update(value, isModify: false);
                }
            }
        }

        [System.Text.Json.Serialization.JsonIgnore, Newtonsoft.Json.JsonIgnore]
        public List<IComponent> Component => Components.ToList<IComponent>();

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
