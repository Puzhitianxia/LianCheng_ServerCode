using CoreLibrary.Class;
using CoreLibrary.Interface;
using CoreLibrary.Models;
using Library.Linton.DaLian.Interface;
using log4net;
using S7Helper;
using System.Reflection;
using System.Text.Json.Serialization;

namespace Library.Linton.DaLian
{
    /// <summary>
    /// PLC API连接组件
    /// </summary>
    public class PlcComponent : CoreLibrary.Component.PlcComponent, IPlcComponent
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        public PlcComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public PlcComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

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

            string typeName;

            // 点位信息
            List<PointBody> point = new List<PointBody>();

            if (obj is string && !string.IsNullOrEmpty($"{obj}"))
            {
                typeName = $"{obj}";

                foreach (string field in body.Keys)
                {
                    // 点位信息
                    point.Add(new PointBody
                    {
                        // 类型
                        Type = body[field].GetType().ConvertType(),
                        // 名称
                        Name = field,
                        // 值
                        Value = body[field]?.ToString()
                    });
                }
            }
            else
            {
                // 获取类型
                Type type = obj is string ? Values[db].GetType() : obj.GetType();
                typeName = type.Name;

                foreach (string field in body.Keys)
                {
                    // 获取属性
                    PropertyInfo? property = type.GetProperty(field);

                    if (property == null)
                    {
                        // 根据名称特性获取属性
                        property = type.GetProperties().Where(x => x.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name == field).FirstOrDefault();
                    }

                    if (property == null)
                    {
                        throw new Exception($"点位 {field} 有误");
                    }

                    // 获取偏移量属性
                    Attribute? offsetAttribute = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == "PlcOffsetAttribute")!;

                    if (offsetAttribute != null)
                    {
                        // 获取属性类型
                        Type typeAttribute = offsetAttribute.GetType();
                        // 获取偏移量值
                        PropertyInfo? propertyInfo = offsetAttribute.GetType().GetProperty("Offset");

                        if (propertyInfo != null)
                        {
                            object? offset = propertyInfo.GetValue(offsetAttribute);

                            if (offset == null)
                            {
                                throw new Exception($"点位 {field} 偏移量未设定");
                            }

                            // 获取S7String特性类型
                            Type? typeS7String = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "S7StringAttribute")?.AttributeType;
                            // 长度
                            int length = 0;

                            if (typeS7String != null)
                            {
                                // 获取S7String特性
                                Attribute? attributeS7String = property.GetCustomAttribute(typeS7String!);
                                // 获取长度
                                length = (int?)attributeS7String?.GetValue("ReservedLength") ?? 0;
                            }

                            // 点位信息
                            point.Add(new PointBody
                            {
                                // 类型
                                Type = property.PropertyType.ConvertType(),
                                // 偏移量
                                Offset = float.Parse($"{offset}"),
                                // 长度
                                Length = length,
                                // 值
                                Value = body[field]?.ToString()
                            });
                        }
                        else
                        {
                            throw new Exception($"点位 {field} 偏移量未设定");
                        }
                    }
                    else
                    {
                        // 获取名称特性
                        JsonPropertyNameAttribute? nameAttribute = property.GetCustomAttribute<JsonPropertyNameAttribute>();
                        if (nameAttribute != null && !string.IsNullOrEmpty(nameAttribute.Name))
                        {
                            // 点位信息
                            point.Add(new PointBody
                            {
                                // 类型
                                Type = property.PropertyType.ConvertType(),
                                // 名称
                                Name = field,
                                // 值
                                Value = body[field]?.ToString()
                            });
                        }
                        else
                        {
                            throw new Exception($"点位 {field} 偏移量或名称未设定");
                        }
                    }
                }
            }

            if (point.Any())
            {
                // 写入 PLC
                Write(db: db, module: typeName, point: point);
            }
        }
        public async Task WriteAsync(object obj, int db, IDictionary<string, object> body)
            => await Task.Run(() => { Write(obj, db, body); }).ConfigureAwait(false);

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
        public void Write(object obj, int db, string field, object value)
        {
            if (!IsActived) return;

            Write(obj, db, new Dictionary<string, object>() { { field, value } });
        }
        public async Task WriteAsync(object obj, int db, string field, object value)
            => await Task.Run(() => { Write(obj, db, new Dictionary<string, object>() { { field, value } }); }).ConfigureAwait(false);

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
