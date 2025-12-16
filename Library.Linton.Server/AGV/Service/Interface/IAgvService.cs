using Library.Linton.Server.Models;

namespace Library.Linton.Server.AGV.Service.Interface
{
    /// <summary>
    /// 客户端调用AGV服务接口
    /// </summary>
    public interface IAgvService
    {
        /// <summary>
        /// 获取当前全部任务
        /// </summary>
        /// <returns></returns>
        Task<HandleResponse> List(RequestAgvJob request);
        /// <summary>
        /// 修改任务
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        Task<HandleResponse> Update(Agvtask entity);
        /// <summary>
        /// 删除任务
        /// </summary>
        /// <param name="jobs"></param>
        /// <returns></returns>
        Task<HandleResponse> Delete(List<string> jobs);
        /// <summary>
        /// 清空全部任务
        /// </summary>
        /// <returns></returns>
        Task<HandleResponse> Clear();
        /// <summary>
        /// 初始化
        /// </summary>
        /// <returns></returns>
        Task<bool> Init();
        /// <summary>
        /// 清理内存
        /// </summary>
        /// <returns></returns>
        void CleanAgvJobs();
        /// <summary>
        /// 历史记录
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<HandleResponse> History(RequestAgvJob request);
        /// <summary>
        /// 错误信息
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<HandleResponse> Trace(TraceRequest request);
        /// <summary>
        /// 重放错误请求
        /// </summary>
        /// <param name="traces"></param>
        /// <returns></returns>
        Task<HandleResponse> TraceReplay(List<int> traces);
        /// <summary>
        /// 数据分析
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<HandleResponse> DataAnalysis(RequestAgvJob request);
    }
}
