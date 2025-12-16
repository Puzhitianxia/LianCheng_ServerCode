using CoreLibrary.Class;
using CoreLibrary.Interface;

namespace CoreLibrary.Models
{
    /// <summary>
    /// 产品
    /// </summary>
    public class ProductObject : IProductObject
    {
        /// <summary>
        /// 所在作业单元
        /// </summary>
        public WorkUnit? WorkUnit { get; set; }

        /// <summary>
        /// 编号
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// 名称
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 种类
        /// </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary>
        /// 型号
        /// </summary>
        public string Model { get; set; } = string.Empty;

        /// <summary>
        /// 规格
        /// </summary>
        public string Spec { get; set; } = string.Empty;

        /// <summary>
        /// 子规格
        /// </summary>
        public string SubSpec { get; set; } = string.Empty;

        /// <summary>
        /// 全长
        /// </summary>
        public float EntireLength { get; set; }

        /// <summary>
        /// 有效长度
        /// </summary>
        public float Length { get; set; }

        /// <summary>
        /// 状态
        /// </summary>
        public string State { get; set; } = string.Empty;
        public int StateCode { get; set; }

        /// <summary>
        /// 容器
        /// </summary>
        public ContainerObject Container { get; set; } = new ContainerObject();

        /// <summary>
        /// 是否锁定
        /// </summary>
        public bool IsLock { get; set; }
    }
}
