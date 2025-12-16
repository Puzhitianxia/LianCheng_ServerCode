namespace CoreLibrary.Interface
{
    /// <summary>
    /// 过程接口
    /// </summary>
    public interface IProcessing
    {
        /// <summary>
        /// 前一阶段
        /// </summary>
        public string LastStep { get; set; }

        /// <summary>
        /// 当前阶段
        /// </summary>
        public string CurrentStep { get; set; }

        /// <summary>
        /// 获取当前阶段状态
        /// </summary>
        /// <returns>结果</returns>
        public IProcessing Get();
    }
}
