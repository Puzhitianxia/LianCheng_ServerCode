namespace CoreLibrary.Interface
{
    /// <summary>
    /// 点位监视接口
    /// </summary>
    public interface IMonitor
    {
        /// <summary>
        /// 监视项目
        /// </summary>
        public List<string>? Monitor { get; set; }
    }
}
