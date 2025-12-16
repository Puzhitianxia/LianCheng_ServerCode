using CoreLibrary.Class;
using CoreLibrary.Interface;
using Library.Linton.DaLian.Interface;
using log4net;
using Opc.Ua;
using System.Reflection;
using System.Text.Json.Serialization;

namespace Library.Linton.DaLian
{
    /// <summary>
    /// OpcUa协议连接组件
    /// </summary>
    public class OpcUaComponent : CoreLibrary.Component.OpcUaComponent, IPlcComponent
    {
        /// <summary>
        /// 写入锁
        /// </summary>
        //public object lockWrite { get; set; } = new object();

        /// <summary>
        /// 构造函数
        /// </summary>
        public OpcUaComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public OpcUaComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="obj">对象</param>
        /// <param name="db">DB块</param>
        /// <param name="body">写入内容<点位, 值></param>
        /// <returns>(标签, 写入值)</returns>
        /// <exception cref="Exception"></exception>
        private (List<string>, List<object>) write(object obj, int db, IDictionary<string, object> body)
        {
            // 获取标签
            ReferenceDescriptionCollection descriptions = References[db];

            // 标签
            List<string> tags = new List<string>();

            // 写入值
            List<object> values = new List<object>();

            // 获取类型
            Type type = (obj is string or null) ? body.GetType() : obj.GetType();

            // 根节点
            string root = $"{Terminal?.DBBlock.FirstOrDefault(x => x.DB == db)?.Node}".TrimEnd('.');

            // 有实体的场合
            if (type != typeof(Dictionary<string, object>))
            {
                foreach (string field in body.Keys)
                {
                    // 获取属性
                    PropertyInfo? property = type.GetProperty(field);

                    // 未获取到的场合
                    if (property == null)
                    {
                        // 根据特性获取
                        property = type.GetProperties().Where(x => (x.GetCustomAttribute(typeof(JsonPropertyNameAttribute)) as JsonPropertyNameAttribute)?.Name == field).FirstOrDefault();
                    }

                    // 未获取到的场合
                    if (property == null)
                    {
                        throw new Exception($"点位 {field} 有误");
                    }

                    // 获取特性
                    JsonPropertyNameAttribute? attribute = property.GetCustomAttribute(typeof(JsonPropertyNameAttribute)) as JsonPropertyNameAttribute;

                    ExpandedNodeId? node = null;

                    if (attribute != null)
                    {
                        // 根据特性名产找结点
                        node = descriptions.Where(x => $"{x.NodeId}" == $"{(string.IsNullOrEmpty(root) ? "" : $"{root}.")}{attribute.Name}").FirstOrDefault()?.NodeId;
                    }
                    else
                    {
                        // 获取结点
                        node = descriptions.Where(x => $"{x.NodeId}" == $"{(string.IsNullOrEmpty(root) ? "" : $"{root}.")}{field}").FirstOrDefault()?.NodeId;
                    }

                    if (node != null)
                    {
                        tags.Add($"{node}");
                        values.Add(body[field]);
                    }
                    else
                    {
                        throw new Exception($"点位 {field} 有误");
                    }
                }
            }
            // 无实体的场合
            else
            {
                foreach (string field in body.Keys)
                {
                    // 获取结点
                    ExpandedNodeId? node = descriptions.Where(x => $"{x.NodeId}" == $"{(string.IsNullOrEmpty(root) ? "" : $"{root}.")}{field}").FirstOrDefault()?.NodeId;

                    if (node != null)
                    {
                        tags.Add($"{node}");
                        values.Add(body[field]);
                    }
                    else
                    {
                        throw new Exception($"点位 {field} 有误");
                    }
                }
            }

            return (tags, values);
        }

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="obj">对象</param>
        /// <param name="db">DB块</param>
        /// <param name="body">写入内容<点位, 值></param>
        /// <exception cref="Exception">异常</exception>
        public virtual void Write(object obj, int db, IDictionary<string, object> body)
        {
            if (!IsActived) return;
            if (!References.ContainsKey(db)) throw new Exception($"DB块 {db} 有误");

            (List<string> tags, List<object> values) = write(obj, db, body);

            bool responsed = true;
            Exception? exception = null;
            if (tags.Any() && values.Any() && tags.Count() == values.Count())
            {
                //lock (lockWrite)
                {
                    // 写入 PLC
                    (responsed, exception) = Write(tags.ToArray(), values.ToArray());
                }
            }

            if (exception != null)
            {
                Log?.Error($"未全部写入成功：{exception}");
                throw new Exception($"未全部写入成功");
            }
        }
        public virtual async Task WriteAsync(object obj, int db, IDictionary<string, object> body)
        {
            if (!IsActived) return;
            if (!References.ContainsKey(db)) throw new Exception($"DB块 {db} 有误");

            (List<string> tags, List<object> values) = write(obj, db, body);

            bool responsed = true;
            Exception? exception = null;
            if (tags.Any() && values.Any() && tags.Count() == values.Count())
            {
                // 写入 PLC
                (responsed, exception) = await WriteAsync(tags.ToArray(), values.ToArray()).ConfigureAwait(false);
            }

            if (exception != null)
            {
                Log?.Error($"未全部写入成功：{exception}");
                throw new Exception($"未全部写入成功");
            }
        }

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="obj">对象</param>
        /// <param name="body">写入内容<点位, 值></param>
        /// <exception cref="Exception">异常</exception>
        public void Write(object obj, IDictionary<string, object> body)
        {
            if (!IsActived) return;

            if (Terminal != null && Terminal.DBBlock.Any())
            {
                int db = Terminal.DBBlock[0].DB;
                Write(obj, db, body);
            }
        }
        public async Task WriteAsync(object obj, IDictionary<string, object> body)
            => await Task.Run(() => { Write(obj, body); }).ConfigureAwait(false);

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="obj">实体</param>
        /// <param name="db">DB块</param>
        /// <param name="field">点位</param>
        /// <param name="value">值</param>
        public virtual void Write(object obj, int db, string field, object value)
        {
            Write(obj, db, new Dictionary<string, object>() { { field, value } });
        }
        public virtual async Task WriteAsync(object obj, int db, string field, object value)
        {
            await WriteAsync(obj, db, new Dictionary<string, object>() { { field, value } }).ConfigureAwait(false);
        }

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="obj">实体</param>
        /// <param name="field">点位</param>
        /// <param name="value">值</param>
        public void Write(object obj, string field, object value)
        {
            if (!IsActived) return;

            if (Terminal != null && Terminal.DBBlock.Any())
            {
                int db = Terminal.DBBlock[0].DB;
                Write(obj, db, field, value);
            }
        }
        public async Task WriteAsync(object obj, string field, object value)
            => await Task.Run(() => { Write(obj, new Dictionary<string, object>() { { field, value } }); }).ConfigureAwait(false);

        /// <summary>
        /// 获取点位值
        /// </summary>
        /// <param name="point">点位</param>
        /// <param name="tag">标签</param>
        /// <returns>点位值</returns>
        public virtual object? GetValue(object point, string tag)
        {
            // 获取类型
            Type type = point.GetType();
            // 获取属性
            PropertyInfo? property = type.GetProperty(tag);

            // 未获取到值的场合
            if (property == null)
            {
                // 根据特性获取
                property = type.GetProperties().Where(x => (x.GetCustomAttribute(typeof(JsonPropertyNameAttribute)) as JsonPropertyNameAttribute)?.Name == tag).FirstOrDefault();
            }

            // 获取值返回
            return property?.GetValue(point);
        }
    }
}
