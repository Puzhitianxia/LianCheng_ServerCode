using CoreLibrary.Interface;
using Newtonsoft.Json;
using System.Runtime.Serialization;
using System.Xml;

namespace CoreLibrary.Class
{
    /// <summary>
    /// 文件型仓库
    /// </summary>
    /// <typeparam name="TEntity">泛型</typeparam>
    public sealed class FileRepository<TEntity> : IRepository<TEntity>, IDisposable where TEntity : class, IEntity
    {
        /// <summary>
        /// 延迟实例化
        /// </summary>
        private static readonly Lazy<FileRepository<TEntity>> lazy =
           new Lazy<FileRepository<TEntity>>(() => new FileRepository<TEntity>());
        private static FileRepository<TEntity> instance { get { return lazy.Value; } }

        /// <summary>
        /// 名称
        /// </summary>
        private string name = string.Empty;
        public string Name { get => name; set => name = string.IsNullOrEmpty(name) ? value : name; }

        /// <summary>
        /// 注释
        /// </summary>
        private string comment = string.Empty;
        public string Comment
        {
            get => comment;
            set
            {
                if (comment != value)
                {
                    comment = value;
                    flush(IsAutoFlush);
                }
            }
        }

        /// <summary>
        /// 引用
        /// </summary>
        public string Reference { get; set; } = string.Empty;

        /// <summary>
        /// 实体
        /// </summary>
        public List<TEntity> Entity { get; set; } = new List<TEntity>();
        private object lockEntity { get; set; } = new object();

        /// <summary>
        /// 文件流
        /// </summary>
        private FileStream? fileStream { get; set; }

        /// <summary>
        /// 二进制写文件
        /// </summary>
        private BinaryWriter? binaryWriter { get; set; }
        private object lockStream { get; set; } = new object();

        /// <summary>
        /// 是否自动保存
        /// </summary>
        public bool IsAutoFlush { get; set; }

        /// <summary>
        /// 是否有要保存内容
        /// </summary>
        private bool hasFlush { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        private FileRepository() { }

        /// <summary>
        /// 实例化（单例模式）
        /// </summary>
        /// <param name="name">名称</param>
        /// <param name="comment">注释</param>
        /// <param name="reference">引用</param>
        /// <param name="autoflush">自动保存</param>
        public static FileRepository<TEntity> CreateInstance(string name = "", string comment = "", string reference = "", bool autoflush = true)
        {
            instance.IsAutoFlush = autoflush;
            instance.name = string.IsNullOrEmpty(name) ? typeof(TEntity).Name : name;
            instance.Reference = reference;
            instance.read();

            // 注释没有从文件中取得场合
            if (string.IsNullOrEmpty(instance.Comment))
            {
                instance.Comment = comment;
            }

            return instance;
        }

        /// <summary>
        /// 释放
        /// </summary>
        public void Dispose()
        {
            lock (lockStream)
            {
                binaryWriter?.Dispose();
                fileStream?.Close();
                fileStream?.Dispose();

                binaryWriter = null;
                fileStream = null;
            }
        }

        /// <summary>
        /// 获取记录
        /// </summary>
        /// <param name="index">索引</param>
        /// <returns>实体</returns>
        public TEntity Get(int index)
        {
            return Get()[index];
        }

        /// <summary>
        /// 获取记录
        /// </summary>
        /// <returns>所有记录</returns>
        public List<TEntity> Get()
        {
            string? json = JsonConvert.SerializeObject(Entity);
            return JsonConvert.DeserializeObject<List<TEntity>>(json)!;
        }

        /// <summary>
        /// 追加记录
        /// </summary>
        /// <param name="entity">实体</param>
        public void Add(TEntity entity)
        {
            lock (lockEntity)
            {
                // ID自增
                if (entity.Id == 0)
                {
                    entity.Id = Entity.Last().Id + 1;
                }

                Entity.Add(entity);
                flush(IsAutoFlush);
            }
        }

        /// <summary>
        /// 追加记录
        /// </summary>
        /// <param name="entities">实体集</param>
        public void Append(List<TEntity> entities)
        {
            lock (lockEntity)
            {
                entities.ForEach(x =>
                {
                    // ID自增
                    if (x.Id == 0)
                    {
                        x.Id = Entity.Last().Id + 1;
                    }

                    Entity.Add(x);
                });
                flush(IsAutoFlush);
            }   
        }

        /// <summary>
        /// 删除记录
        /// </summary>
        /// <param name="entity">实体</param>
        public void Remove(TEntity entity)
        {
            lock (lockEntity)
            {
                Entity.Remove(entity);
                flush(IsAutoFlush);
            }
        }

        /// <summary>
        /// 更新记录
        /// </summary>
        /// <param name="entity"></param>
        public void Update(TEntity entity)
        {
            // 根据ID查找位置
            int index = Entity.FindIndex(x => x.Id == entity.Id);

            if (index >= 0)
            {
                // 替换记录
                Entity[index] = entity;
                flush(IsAutoFlush);
            }
        }

        /// <summary>
        /// 读取文件
        /// </summary>
        private bool read()
        {
            bool result = false;

            try
            {
                lock (lockStream)
                {
                    // 文件名
                    string path = string.IsNullOrEmpty(Reference) ? $"{Name}.dat" : Reference;

                    // 创建读取文件流
                    using (FileStream stream = new FileStream($"{path}", FileMode.OpenOrCreate))
                    {
                        // 读取注释
                        comment = (new BinaryReader(stream)).ReadString();

                        // 读取实体
                        XmlDictionaryReader reader = XmlDictionaryReader.CreateTextReader(stream, new XmlDictionaryReaderQuotas());
                        DataContractSerializer serializer = new DataContractSerializer(typeof(List<TEntity>));
                        Entity = (List<TEntity>)serializer.ReadObject(reader, true)!;

                        // 关闭文件
                        stream.Close();

                        // 读取成功
                        result = true;
                    }
                }   
            }
            catch
            {

            }

            return result;
        }

        /// <summary>
        /// 保存到文件
        /// </summary>
        /// <param name="isSave"></param>
        private void flush(bool isSave = false)
        {
            try
            {
                lock (lockStream)
                {
                    hasFlush = true;
                    if (!isSave) return;

                    if (fileStream == null)
                    {
                        // 文件名
                        string path = string.IsNullOrEmpty(Reference) ? $"{Name}.dat" : Reference;

                        // 创建写入文件流
                        fileStream = new FileStream($"{path}", FileMode.Create);
                    }

                    if (binaryWriter == null)
                    {
                        binaryWriter = new BinaryWriter(fileStream);
                    }

                    // 清空文件
                    fileStream.SetLength(0);

                    // 写入注释
                    binaryWriter?.Write(Comment);

                    // 写入实体
                    DataContractSerializer serializer = new DataContractSerializer(typeof(List<TEntity>));
                    serializer.WriteObject(fileStream, Entity);

                    // 写入文件
                    fileStream?.Flush();
                    hasFlush = false;
                }   
            }
            catch
            {
                throw;
            }
        }

        /// <summary>
        /// 保存到文件
        /// </summary>
        public void Save()
        {
            lock (lockStream)
            {
                if (hasFlush)
                {
                    flush(true);
                }
            }
        }
    }
}
