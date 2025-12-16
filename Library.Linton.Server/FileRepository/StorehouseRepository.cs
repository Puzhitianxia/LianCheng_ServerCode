using CoreLibrary.Class;
using Library.Linton.DaLian.Models;

namespace Library.Linton.DaLian.FileRepository
{
    /// <summary>
    /// 库位
    /// </summary>
    public class StorehouseRepository
    {
        /// <summary>
        /// 文件
        /// </summary>
        public FileRepository<Storehouse>? FileRepository { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="name">名称</param>
        /// <param name="comment">注释</param>
        /// <param name="reference">引用</param>
        /// <param name="autoflush">自动保存</param>
        public StorehouseRepository(string name = "", string comment = "", string reference = "", bool autoflush = true)
        {
            FileRepository = FileRepository<Storehouse>.CreateInstance(name, comment, reference, autoflush);
        }

        /// <summary>
        /// 释放
        /// </summary>
        public void Dispose() => FileRepository?.Dispose();

        /// <summary>
        /// 获取记录
        /// </summary>
        /// <param name="index">索引</param>
        /// <returns>实体</returns>
        public Storehouse Get(int index) => FileRepository?.Get(index)!;

        /// <summary>
        /// 获取记录
        /// </summary>
        /// <returns>所有记录</returns>
        public List<Storehouse> Get() => FileRepository?.Get()!;

        /// <summary>
        /// 追加记录
        /// </summary>
        /// <param name="entity">实体</param>
        public void Add(Storehouse entity) => FileRepository?.Add(entity);

        /// <summary>
        /// 追加记录
        /// </summary>
        /// <param name="entities">实体集</param>
        public void Append(List<Storehouse> entities) => FileRepository?.Append(entities);

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="entity">实体</param>
        public void Remove(Storehouse entity) => FileRepository?.Remove(entity);

        /// <summary>
        /// 更新记录
        /// </summary>
        /// <param name="entity"></param>
        public void Update(Storehouse entity) => FileRepository?.Update(entity);

        /// <summary>
        /// 保存到文件
        /// </summary>
        public void Save() => FileRepository?.Save();
    }
}
