using CoreLibrary.Component;
using Library.Linton.Server.Models;

namespace Library.Linton.Server.AGV.Service.Interface
{
    /// <summary>
    /// agv命令接口
    /// </summary>
    public interface IAGVCommandService
    {
        /// <summary>
        /// 创建任务
        /// </summary>
        /// <returns></returns>
        Task<HandleResponse> CreateTask(Agvtask request);

        /// <summary>
        /// 取消任务
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<HandleResponse> CancelTask(CancelTaskEntity request);

        /// <summary>
        /// 继续任务
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<HandleResponse> ContinueTask(ContinueTaskEntity request);

        /// <summary>
        /// 更新任务
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<HandleResponse> UpdateTask(Agvtask request);

        /// <summary>
        /// AGV回调
        /// </summary>
        /// <param name="msg"></param>
        /// <returns></returns>
        Task<HandleResponse> AgvCallBack(string msg);
    }
}
