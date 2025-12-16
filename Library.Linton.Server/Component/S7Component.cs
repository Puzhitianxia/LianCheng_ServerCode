using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using S7Helper;
using System.Reflection;
using System.Text.Json.Serialization;

namespace Library.Linton.DaLian
{
    /// <summary>
    /// 西门子S7 PLC连接组件
    /// </summary>
    public class S7Component : CoreLibrary.Component.S7Component, Interface.IPlcComponent
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        public S7Component() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public S7Component(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="obj">对象</param>
        /// <param name="db">DB块</param>
        /// <param name="body">写入内容<点位, 值></param>
        /// <exception cref="Exception">异常</exception>
        public void Write(object obj, int db, IDictionary<string, object> body)
        {
            if (!IsActived) return;

            foreach (KeyValuePair<string, object> item in body)
            {
                Write(obj, db, item.Key, item.Value);
            }
        }
        public async Task WriteAsync(object obj, int db, IDictionary<string, object> body)
            => await Task.Run(() =>
            {
                if (!IsActived) return;
                foreach (KeyValuePair<string, object> item in body)
                {
                    Write(obj, db, item.Key, item.Value);
                }
            }).ConfigureAwait(false);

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
        /// <param name="obj">对象</param>
        /// <param name="db">DB块</param>
        /// <param name="field">点位</param>
        /// <param name="value">值</param>
        public void Write(object obj, int db, string field, object value)
        {
            if (!IsActived) return;

            // 获取类型
            Type type = obj is string ? Values[db].GetType() : obj.GetType();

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

            try
            {
                // 获取偏移量属性
                Attribute attirbute = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == "PlcOffsetAttribute")!;
                // 获取属性类型
                Type typeAttribute = attirbute.GetType();
                // 获取偏移量值
                PropertyInfo propertyInfo = attirbute.GetType().GetProperty("Offset")!;
                object? offset = propertyInfo.GetValue(attirbute);

                if (string.IsNullOrEmpty($"{offset}"))
                {
                    throw new Exception($"点位 {field} 偏移量未设定");
                }

                // 长度
                int size = 0;

                // 获取S7String特性类型
                Type? typeS7String = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "S7StringAttribute")?.AttributeType;

                if (typeS7String != null)
                {
                    // 获取S7String特性
                    Attribute? attributeS7String = property.GetCustomAttribute(typeS7String!);
                    // 获取长度
                    size = (int?)attributeS7String?.GetValue("ReservedLength") ?? 0;
                }

                // 写入点位值
                base.Write(property!.PropertyType.ConvertType(), db, $"{offset}", size, $"{value}");
            }
            catch
            {
                throw new Exception($"点位 {field} 有误");
            }
        }
        public async Task WriteAsync(object obj, int db, string field, object value)
            => await Task.Run(() => { Write(obj, db, field, value); }).ConfigureAwait(false);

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
            => await Task.Run(() => { Write(obj, field, value); }).ConfigureAwait(false);

        /// <summary>
        /// 获取点位值
        /// </summary>
        /// <param name="point">点位</param>
        /// <param name="tag">标签</param>
        /// <returns>点位值</returns>
        public object? GetValue(object point, string tag)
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
