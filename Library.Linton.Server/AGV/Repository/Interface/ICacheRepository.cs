/*************************************************************************************
 * 文 件 名: ICacheRepository
 * 描    述: 任务缓存接口
 * 创 建 者: clark.yang
 * 创建时间: 2024.10.12
 *************************************************************************************/

using Library.Linton.Server.Models;

namespace Library.Linton.Server.AGV.Repository.Interface
{
    /// <summary>
    /// 任务缓存接口
    /// </summary>
    public interface ICacheRepository
    {
        /// <summary>
        /// 添加任务
        /// </summary>
        /// <param name="entity"></param>
        public bool Create(Agvtask entity);
        /// <summary>
        /// 修改任务
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        public Agvtask Update(Agvtask entity);
        /// <summary>
        /// 删除任务
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        public int Delete(Agvtask entity);
        /// <summary>
        /// 清空
        /// </summary>
        public void Clear();
        /// <summary>
        /// 批量删除
        /// </summary>
        /// <param name="jobs"></param>
        /// <returns></returns>
        public int Delete(List<string> jobs);
        /// <summary>
        /// 获取任务详情
        /// </summary>
        /// <param name="JobId"></param>
        /// <returns></returns>
        public Agvtask? Get(string JobId);
        /// <summary>
        /// 获取全部
        /// </summary>
        /// <returns></returns>
        public List<Agvtask> All();
        /// <summary>
        /// 获取任务列表
        /// </summary>
        /// <returns></returns>
        public (List<Agvtask>, int) List(RequestAgvJob request);
        /// <summary>
        /// 服务启动，从持久化获取进行中的任务
        /// </summary>
        /// <param name="list"></param>
        public void Init(List<Agvtask> list);
        /// <summary>
        /// 进行中的任务是否已存在
        /// </summary>
        /// <param name="jobId"></param>
        /// <returns></returns>
        public bool IsJobExist(string jobId);
        /// <summary>
        /// 1.未完成的任务
        /// 2.任务出现多次取最后一次记录
        /// 3.任务发起时间距今小于360分钟
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        public bool CheckJobRunning(Agvtask entity);
    }
}
