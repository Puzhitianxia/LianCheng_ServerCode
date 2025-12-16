namespace CoreLibrary.Interface
{
    /// <summary>
    /// 物料信息
    /// </summary>
    public interface IProductObject
    {
        /// <summary>
        /// 编号
        /// </summary>
        public string Code { get; set; }

        /// <summary>
        /// 名称
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 类型
        /// </summary>
        public string Category { get; set; }

        /// <summary>
        /// 型号
        /// </summary>
        public string Model { get; set; }

        /// <summary>
        /// 规格
        /// </summary>
        public string Spec { get; set; }

        /// <summary>
        /// 子规格
        /// </summary>
        public string SubSpec { get; set; }

        /// <summary>
        /// 全长
        /// </summary>
        public float EntireLength { get; set; }

        /// <summary>
        /// 有效长度
        /// </summary>
        public float Length { get; set; }

        /// <summary>
        /// 是否锁定
        /// </summary>
        public bool IsLock { get; set; }
    }
}
