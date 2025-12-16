using CoreLibrary.Interface;
using Library.Linton.Server.Models;

namespace Library.Linton.Server.AGV.Repository.Interface
{
    /// <summary>
    /// 泛型基类接口
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public interface IEntityBaseRepository<T> where T : class, new()
    {
        /// <summary>
        /// 设置DB组件
        /// </summary>
        /// <param name="db"></param>
        void SetDB(IDbComponent db);

        IDbComponent GetDB();
        /// <summary>
        /// 添加
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        Task<int> Add(List<T> entity);

        /// <summary>
        /// 删除
        /// </summary>
        /// <param name="list"></param>
        /// <returns></returns>
        Task<int> Delete(List<T> list);

        /// <summary>
        /// 修改
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        Task<int> Update(List<T> entity);

        /// <summary>
        /// 检索分页
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<PagedResponse> GetPage(PagedRequest<T> request);

        /// <summary>
        /// 检索
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<List<T>?> Get(T request);

        /// <summary>
        /// 获取一个对象
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        Task<T?> Single(T request);
    }
}
