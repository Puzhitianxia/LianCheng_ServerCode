namespace CoreLibrary.Interface
{
    /// <summary>
    /// 解码请求
    /// </summary>
    public interface IDecodeRequest
    {
        /// <summary>
        /// 调用
        /// </summary>
        /// <param name="code">晶编</param>
        /// <returns>物料</returns>
        public IProductObject? Invoke(string code);
    }
}
