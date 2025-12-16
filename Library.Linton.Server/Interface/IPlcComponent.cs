using System.Collections.Concurrent;

namespace Library.Linton.DaLian.Interface
{
    /// <summary>
    /// PLC组件接口
    /// </summary>
    public interface IPlcComponent
    {
        /// <summary>
        /// 设定监视点位标签
        /// </summary>
        /// <param name="tag">标签</param>
        public void Monit(List<string> tag);

        /// <summary>
        /// 设备信息
        /// </summary>
        public CoreLibrary.Models.TerminalInformation? Terminal { get; set; }

        /// <summary>
        /// PLC读取值
        /// </summary>
        public ConcurrentDictionary<int, object> Values { get; set; }

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="obj">对象</param>
        /// <param name="db">DB块</param>
        /// <param name="body">写入内容<点位, 值></param>
        public void Write(object obj, int db, IDictionary<string, object> body);
        public Task WriteAsync(object obj, int db, IDictionary<string, object> body);

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="obj">对象</param>
        /// <param name="body">写入内容<点位, 值></param>
        public void Write(object obj, IDictionary<string, object> body);
        public Task WriteAsync(object obj, IDictionary<string, object> body);

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="obj">实体</param>
        /// <param name="db">DB块</param>
        /// <param name="field">点位</param>
        /// <param name="value">值</param>
        public void Write(object obj, int db, string field, object value);
        public Task WriteAsync(object obj, int db, string field, object value);

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="obj">实体</param>
        /// <param name="field">点位</param>
        /// <param name="value">值</param>
        public void Write(object obj, string field, object value);
        public Task WriteAsync(object obj, string field, object value);

        /// <summary>
        /// 获取点位值
        /// </summary>
        /// <param name="point">点位</param>
        /// <param name="tag">标签</param>
        /// <returns>点位值</returns>
        public object? GetValue(object point, string tag);
    }
}
