using CoreLibrary.Interface;

namespace CoreLibrary.Models
{
    /// <summary>
    /// PLC值变更值
    /// </summary>
    public class ChangedValue : IChangedValue
    {
        /// <summary>
        /// 变更前
        /// </summary>
        public string? Source { get; set; }

        /// <summary>
        /// 变更后
        /// </summary>
        public string Target { get; set; } = string.Empty;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="source">变更前</param>
        /// <param name="target">变更后</param>
        public ChangedValue(string? source, string target)
        {
            Source = source;
            Target = target;
        }
    }
}
