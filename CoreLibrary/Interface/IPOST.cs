namespace CoreLibrary.Interface
{
    /// <summary>
    /// 通信接口
    /// </summary>
    public interface IPOST
    {
        /// <summary>
        /// POST事件
        /// </summary>
        /// <param name="args">参数</param>
        /// <returns>响应</returns>
        public object OnPost(object args);
    }
}
