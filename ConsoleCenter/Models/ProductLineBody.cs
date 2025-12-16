using CoreLibrary.Interface;
using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;

namespace ConsoleCenter.Models
{
    /// <summary>
    /// 产线结构体
    /// </summary>
    public class ProductLineBody : IProductLine
    {
        /// <summary>
        /// ID
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "必须项")]
        public int Id { get; set; }

        /// <summary>
        /// 名称
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 描述
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// 区域
        /// </summary>
        public string? Area { get; set; }

        /// <summary>
        /// 类别
        /// </summary>
        public string? Category { get; set; }

        /// <summary>
        /// IP地址
        /// </summary>
        [Required(ErrorMessage = "必须项")]
        public string? IP { get; set; }

        /// <summary>
        /// 端口
        /// </summary>
        [Required(ErrorMessage = "必须项")]
        [Range(1024, 49151, ErrorMessage = "有效范围：1024 - 49151")]
        public int? Port { get; set; }

        /// <summary>
        /// 基目录
        /// </summary>
        public string? Directory { get; set; }

        /// <summary>
        /// 引用
        /// </summary>
        public string? Reference { get; set; }

        /// <summary>
        /// 程序集
        /// </summary>
        [Required(ErrorMessage = "必须项")]
        [MinimumElements(1, ErrorMessage = "必须项")]
        public List<string> Assembly { get; set; } = new List<string>();

        /// <summary>
        /// 作业单元
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore, Newtonsoft.Json.JsonIgnore]
        public ConcurrentDictionary<string, WorkUnitBody> DictWorkUnit { get; set; } = new ConcurrentDictionary<string, WorkUnitBody>();
        public List<WorkUnitBody> WorkUnits
        {
            get
            {
                // 获取作业单元列表
                return DictWorkUnit.Values.ToList();
            }

            set
            {
                if (value != null && value.Any())
                {
                    // 更新作业单元列表
                    DictWorkUnit.Update(0, value, isModify: false);
                }
            }
        }

        [System.Text.Json.Serialization.JsonIgnore, Newtonsoft.Json.JsonIgnore]
        public List<IWorkUnit> WorkUnit => WorkUnits.ToList<IWorkUnit>();

        /// <summary>
        /// 公共组件
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore, Newtonsoft.Json.JsonIgnore]
        public ConcurrentDictionary<string, ComponentBody> DictComponent { get; set; } = new ConcurrentDictionary<string, ComponentBody>();
        public List<ComponentBody> Components
        {
            get
            {
                // 获取作业单元列表
                return DictComponent.Values.ToList();
            }

            set
            {
                if (value != null && value.Any())
                {
                    // 更新作业单元列表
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
        public string? CreateTime
        {
            get
            {
                return CreateDateTime?.ToString("yyyy/MM/dd HH:mm:ss.fff");
            }

            set
            {
                CreateDateTime = Convert.ToDateTime(value);
            }
        }

        /// <summary>
        /// 变更时间
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore, Newtonsoft.Json.JsonIgnore]
        public DateTime? ModifyDateTime { get; set; }
        public string? ModifyTime
        {
            get
            {
                return ModifyDateTime?.ToString("yyyy/MM/dd HH:mm:ss.fff");
            }

            set
            {
                ModifyDateTime = value == null ? null : Convert.ToDateTime(value);
            }
        }
    }
}
