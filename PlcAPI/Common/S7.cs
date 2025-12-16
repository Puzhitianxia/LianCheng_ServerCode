using Newtonsoft.Json;
using S7.Net;
using S7Helper;
using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json.Serialization;
using PLC = S7Helper.S7;

namespace PlcAPI.Common
{
    public static class S7
    {
        /// <summary>
        /// 日志
        /// </summary>
        public static ILogger<object>? Logger => Unities.Logger;

        /// <summary>
        /// 程序集
        /// </summary>
        public static ConcurrentDictionary<string, AssemblyLoadContext> AssemblyLoadContexts => Unities.AssemblyLoadContexts;
        public static ConcurrentDictionary<string, Assembly> Assemblies => Unities.Assemblies;
        public static ConcurrentDictionary<string, object> AssemblyLock => Unities.AssemblyLock;

        /// <summary>
        /// 点位信息路径
        /// </summary>
        public static string? PointPath => Unities.PointPath;

        /// <summary>
        /// 配置文件路径
        /// </summary>
        public static string Cwd => Unities.Cwd;

        /// <summary>
        /// 模拟PLC
        /// </summary>
        public static bool IsSimulator => Unities.IsSimulator;

        /// <summary>
        /// MySql存储时最大值
        /// </summary>
        private static readonly float? _RealMaxValue = null; //3.4028233E+38f;

        /// <summary>
        /// 默认端口
        /// </summary>
        private static int DefaultPort => 102;

        /// <summary>
        /// 表缓存 <Terminal, <DB, Record>>
        /// </summary>
        public static ConcurrentDictionary<string, ConcurrentDictionary<int, object>> EntityBuffer { get; set; } = new ConcurrentDictionary<string, ConcurrentDictionary<int, object>>();

        /// <summary>
        ///  PLC点位集<文件名, 配置信息>
        /// </summary>
        public static ConcurrentDictionary<string, List<PlcPoint>> PlcPoints { get; set; } = new ConcurrentDictionary<string, List<PlcPoint>>();

        /// <summary>
        /// BOOL数组锁
        ///   BitArray元素写入时，防止同时写入(1 byte为8 bit)
        /// </summary>
        private static object objBitArrayLock = new object();

        /// <summary>
        /// 初始化锁
        /// </summary>
        private static object initLock { get; set; } = new object();

        /// <summary>
        /// 初始化PLC
        /// </summary>
        /// <param name="body">设备信息</param>
        public static void Initial(List<PlcBody> body)
        {
            lock (initLock)
            {
                // 初始化PLC
                foreach (PlcBody item in body)
                {
                    var plc = PLC.Connect(item.Ip!, item.Port ?? DefaultPort, item.Terminal!, Enum.Parse<CpuType>(item!.Type ?? "S71500"));
                    if (!plc.IsConnected)
                    {
                        throw new Exception($"Terminal: {item.Terminal} Ip: {item.Ip} Port: {item.Port} 连接失败");
                    }
                }
            }
        }

        /// <summary>
        /// 根据DB读取PCL内容
        /// </summary>
        /// <param name="body">读取项目</param>
        /// <param name="isParallel">是否并发处理</param>
        /// <param name="isLog">是否打日志</param>
        /// <returns>PLC内容</returns>
        public static List<byte[]> Read(List<PlcBody> body, bool isParallel = true, bool isLog = false)
        {
            // 开始时间
            DateTime start = DateTime.Now;

            byte[][] result = new byte[body.Count][];

            // 并发处理
            if (isParallel)
            {
                Parallel.For(0, body.Count, i =>
                {
                    result[i] = Read(body[i]);
                });
            }
            // 批处理
            else
            {
                for (int i = 0; i < body.Count; i++)
                {
                    result[i] = Read(body[i]);
                }
            }

            // 结束时间
            DateTime end = DateTime.Now;
            if (isLog)
            {
                Logger?.LogDebug($"[Read] consuming: {(end - start).TotalMilliseconds} ms.");
            }

            return result.ToList();
        }

        /// <summary>
        /// 根据DB读取PCL内容（异步处理）
        /// </summary>
        /// <param name="body">读取项目</param>
        /// <param name="isParallel">是否并发处理</param>
        /// <param name="isLog">是否打日志</param>
        /// <returns>PLC内容</returns>
        public static async Task<List<byte[]>> ReadAsync(List<PlcBody> body, bool isParallel = true, bool isLog = false)
            => await Task.Run(() => Read(body, isParallel, isLog)).ConfigureAwait(false);

        /// <summary>
        /// 根据DB读取PCL内容
        /// </summary>
        /// <param name="body">读取项目</param>
        /// <param name="isSave">是否保存</param>
        /// <returns>PLC内容</returns>
        private static byte[] Read(PlcBody body)
        {
            byte[] bytes;

            try
            {
                // 统一大写
                //body.Terminal = body.Terminal.ToUpper();

                if (body.Module!.StartsWith('#'))
                {
                    // 存储区域类型
                    DataType area = S7Helper.Unities.GetDataType(body.Area);
                    // {start}.{size}
                    string[] address = body.Module[1..].Split('.');
                    // 获取起始地址
                    int start = int.Parse(address[0]);
                    // 获取字节长度
                    int size = int.Parse(address[1]);
                    // 读取 PLC 内容
                    bytes = PLC.Read(body.Terminal!, body.Ip!, body.Port ?? DefaultPort, area, body.Db, start, size - start);
                }
                else
                {
                    // 获取类型
                    Type? type = Assemblies.Values.GetExportedType(body.Module!);

                    // 实体类型
                    if (type != null)
                    {
                        // 实例化
                        object db = Activator.CreateInstance(type!)!;

                        if (!IsSimulator)
                        {
                            // 存储区域类型
                            DataType area = S7Helper.Unities.GetDataType(body.Area);
                            // 获取起始地址
                            int start = db!.GetStartByteAddress();
                            // 获取字节长度
                            int size = db!.GetByteLength();
                            // 读取 PLC 内容
                            bytes = PLC.Read(body.Terminal!, body.Ip!, body.Port ?? DefaultPort, area, body.Db, start, size - start);
                        }
                        else
                        {
                            // 设备不存在的场合，追加设备记录
                            if (!EntityBuffer.ContainsKey(body.Terminal!))
                            {
                                _ = EntityBuffer.TryAdd(body.Terminal!, new ConcurrentDictionary<int, object>());
                            }

                            // 设备缓存
                            ConcurrentDictionary<int, object> terminalBuffer = EntityBuffer[body.Terminal!];

                            // DB块不存在的场合，追加DB块记录
                            if (!terminalBuffer.ContainsKey(body.Db!))
                            {
                                bytes = PLC.SupplyInstance(db).ToBytes();
                                // 追加DB块记录
                                _ = terminalBuffer.TryAdd(body.Db!, bytes);
                            }
                            else
                            {
                                // 更新DB块缓存
                                bytes = (byte[])terminalBuffer[body.Db!];
                                terminalBuffer[body.Db!] = bytes;
                            }
                        }
                    }
                    // 配置文件类型
                    else
                    {
                        if (!PlcPoints.TryGetValue(body.Module!, out List<PlcPoint>? list))
                        {
                            // 获取点位配置
                            list = GetPoint(body.Module!);

                            if (list != null)
                            {
                                PlcPoints.TryAdd(body.Module!, list);
                            }
                        }

                        if (list != null)
                        {
                            if (!IsSimulator)
                            {
                                // 存储区域类型
                                DataType area = S7Helper.Unities.GetDataType(body.Area);
                                // 获取起始地址
                                int start = list.GetStartByteAddress();
                                // 获取字节长度
                                int size = list.GetByteLength();
                                // 读取点位内容
                                bytes = PLC.Read(body.Terminal!, body.Ip!, body.Port ?? DefaultPort, area, body.Db, start, size - start);
                            }
                            else
                            {
                                // 设备不存在的场合，追加设备记录
                                if (!EntityBuffer.ContainsKey(body.Terminal!))
                                {
                                    _ = EntityBuffer.TryAdd(body.Terminal!, new ConcurrentDictionary<int, object>());
                                }

                                // 设备缓存
                                ConcurrentDictionary<int, object> terminalBuffer = EntityBuffer[body.Terminal!];

                                // DB块存在的场合，获取DB块缓存
                                if (terminalBuffer.ContainsKey(body.Db!))
                                {
                                    bytes = (byte[])terminalBuffer[body.Db!];
                                }
                                else
                                {
                                    List<PlcPoint> points = list.Clone<List<PlcPoint>>();
                                    bytes = points.ToBytes();
                                }
                            }
                        }
                        else
                        {
                            bytes = [];
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger?.LogError($"terminal: {body.Terminal} db: {body.Db}: {ex}");
                throw;
            }

            return bytes;
        }

        /// <summary>
        /// 写入PCL内容
        /// </summary>
        /// <param name="body">请求内容</param>
        /// <param name="isParallel">是否并发处理</param>
        /// <param name="isLog">是否打日志</param>
        public static void Write(List<WriteBody> body, bool isParallel = true, bool isLog = false)
        {
            // 开始时间
            DateTime start = DateTime.Now;

            // 并发处理
            if (isParallel)
            {
                _ = Parallel.ForEach(body, Write);
            }
            // 批处理
            else
            {
                foreach (WriteBody item in body)
                {
                    Write(item);
                }
            }

            // 结束时间
            DateTime end = DateTime.Now;
            if (isLog)
            {
                Logger?.LogDebug($"[Write] consuming: {(end - start).TotalMilliseconds} ms.");
            }
        }

        /// <summary>
        /// 写入PCL内容
        /// </summary>
        /// <param name="body">请求内容</param>
        public static void Write(WriteBody body)
        {
            if (body.Terminal != null)
            {
                // 按点位写入
                if (body.Point != null && body.Point.Any())
                {
                    try
                    {
                        if (IsSimulator)
                        {
                            // 设备不存在的场合，追加设备记录
                            if (!EntityBuffer.ContainsKey(body.Terminal.Terminal!))
                            {
                                _ = EntityBuffer.TryAdd(body.Terminal.Terminal!, new ConcurrentDictionary<int, object>());
                            }

                            // 设备缓存
                            ConcurrentDictionary<int, object> terminalBuffer = EntityBuffer[body.Terminal.Terminal!];

                            // 实例化
                            Type? type = Assemblies.Values.GetExportedType(body.Terminal.Module!);

                            // 实体类型
                            if (type != null)
                            {
                                object db = Activator.CreateInstance(type!)!;

                                // DB块存在的场合，获取DB块缓存
                                if (terminalBuffer.ContainsKey(body.Terminal.Db!))
                                {
                                    PLC.FromBytes(db, (byte[])terminalBuffer[body.Terminal.Db!]);
                                }
                                else
                                {
                                    PLC.SupplyInstance(db);
                                }

                                // 请求内容解析
                                PropertyInfo[] propertyInfo = type!.GetProperties();
                                // 异常信息
                                StringBuilder error = new StringBuilder();

                                // 设定项目值
                                _ = Parallel.ForEach(body.Point, point =>
                                //foreach (PointBody point in body.Point)
                                {
                                    try
                                    {
                                        PropertyInfo? property = null;
                                        // 按标签写入
                                        if (!string.IsNullOrEmpty(point.Name))
                                        {
                                            // 根据名称查找属性
                                            property = propertyInfo.FirstOrDefault(x => x.Name == point.Name);

                                            if (property == null)
                                            {
                                                // 获取名称特性类型
                                                Type typeName = typeof(JsonPropertyNameAttribute);
                                                // 根据标签查找属性
                                                property = propertyInfo.FirstOrDefault(x => x.GetCustomAttribute(typeName)?.GetValue("Name")?.ToString() == point.Name);
                                            }
                                        }
                                        // 按偏移量写入
                                        if (property == null && (point.Offset > 0 || (point.Type.ToUpper() == "BOOL" && point.Offset == 0)))
                                        {
                                            // 获取偏移量特性类型
                                            Type typeOffset = Assemblies.Values.GetExportedType("PlcOffsetAttribute")!;
                                            // 根据偏移量查找属性
                                            property = propertyInfo.FirstOrDefault(
                                                x => x.GetCustomAttribute(typeOffset) != null &&
                                                float.Parse($"{x.GetCustomAttribute(typeOffset)!.GetValue("Offset")}") == point.Offset);
                                        }

                                        if (property == null && !string.IsNullOrEmpty(point.Name))
                                        {
                                            throw new ArgumentException($"{point.Name} 地址 {point.Offset} 有误");
                                        }

                                        // 写入值
                                        object? value = PLC.ChangeType($"{point.Value}", point.Type.ToUpper(), 2, point.Length);

                                        if (property != null)
                                        {
                                            if (property.PropertyType.IsArray)
                                            {
                                                // 数组值
                                                if (value is Array array)
                                                {
                                                    // 获取数组元素类型
                                                    Type elementType = property.PropertyType.GetElementType()!;
                                                    // 获取写入值
                                                    object write = property.GetValue(db)!;

                                                    if (property.PropertyType.Namespace == "System")
                                                    {
                                                        for (int i = 0; i < point.Length; i++)
                                                        {
                                                            // 获取数组元素值
                                                            object read = array.GetValue(i)!;

                                                            if (read is BOOL || read is BYTE)
                                                            {
                                                                // 写入点位值
                                                                ((Array)write).SetValue(read.GetType().GetProperty("Value")!.GetValue(read), i);
                                                            }
                                                            else
                                                            {
                                                                // 写入点位值
                                                                ((Array)write).SetValue(read.GetType().GetProperty("Dec")!.GetValue(read), i);
                                                            }
                                                        }
                                                    }
                                                    // S7Helper类型
                                                    else
                                                    {
                                                        for (int i = 0; i < point.Length; i++)
                                                        {
                                                            // 实例化数组元素
                                                            object element = Activator.CreateInstance(elementType)!;
                                                            // 获取数组元素值
                                                            object read = array.GetValue(i)!;
                                                            // 写入点位值
                                                            elementType.GetProperty("Value")!.SetValue(element, read.GetType().GetProperty("Value")!.GetValue(read));
                                                            ((Array)write).SetValue(element, i);
                                                        }
                                                    }
                                                }
                                                // 数组元素值
                                                else
                                                {
                                                    // 获取偏移量特性类型
                                                    Type typeOffset = Assemblies.Values.GetExportedType("PlcOffsetAttribute")!;
                                                    // 获取地址
                                                    float offset = float.Parse($"{property.GetCustomAttribute(typeOffset)!.GetValue("Offset")!}");
                                                    // 获取数组元素值字节长度
                                                    int length = PLC.GetByteLength(value);

                                                    if (point.Type == "BOOL")
                                                    {
                                                        // 分割偏移地址
                                                        string[] split = $"{point.Offset}".Split('.');

                                                        if (split[0] == $"{(int)offset}")
                                                        {
                                                            // 防止多个BOOL数组元素同时写入
                                                            lock (objBitArrayLock)
                                                            {
                                                                // 获取数组值
                                                                Array read = property.PropertyType.Namespace == "System" ?
                                                                    (Array)property.GetValue(db)!.ChangeType(property)! :
                                                                    (Array)property.GetValue(db)!;

                                                                if (property.PropertyType.Namespace == "System")
                                                                {
                                                                    // 写入点位值
                                                                    read.SetValue(value, split.Length > 1 ? int.Parse(split[1]) : 0);
                                                                    _ = S7Helper.Unities.SetValue(property, db, read);
                                                                }
                                                                // S7Helper类型
                                                                else
                                                                {
                                                                    // 获取数组源
                                                                    object element = read.GetValue(split.Length > 1 ? int.Parse(split[1]) : 0)!;
                                                                    // 写入点位值
                                                                    _ = S7Helper.Unities.SetValue(
                                                                        element.GetType().GetProperty("Value")!,
                                                                        element, value.GetType().GetProperty("Value")!.GetValue(value)!);
                                                                }
                                                            }
                                                        }
                                                        else
                                                        {
                                                            throw new ArgumentException($"{property.Name} 地址 {point.Offset} 有误");
                                                        }
                                                    }
                                                    else
                                                    {
                                                        // 获取数组值
                                                        Array read = property.PropertyType.Namespace == "System" ?
                                                            (Array)property.GetValue(db)!.ChangeType(property)! :
                                                            (Array)property.GetValue(db)!;

                                                        if (((point.Offset - offset) % length) == 0)
                                                        {
                                                            if (property.PropertyType.Namespace == "System")
                                                            {
                                                                // 写入点位值
                                                                read.SetValue(value, (int)(point.Offset - offset) / length);
                                                                _ = S7Helper.Unities.SetValue(property, db, read, _RealMaxValue);
                                                            }
                                                            // S7Helper类型
                                                            else
                                                            {
                                                                // 获取数组元素
                                                                object element = read.GetValue((int)(point.Offset - offset) / length)!;
                                                                // 写入点位值
                                                                element.GetType().GetProperty("Value")!.SetValue(element, value.GetType().GetProperty("Value")!.GetValue(value));
                                                            }
                                                        }
                                                        else
                                                        {
                                                            throw new ArgumentException($"{property.Name} 地址 {point.Offset} 有误");
                                                        }
                                                    }
                                                }
                                            }
                                            else if (property.PropertyType.Namespace == "System")
                                            {
                                                // 写入点位值
                                                _ = S7Helper.Unities.SetValue(property, db, value, _RealMaxValue);
                                            }
                                            // S7Helper类型
                                            else
                                            {
                                                // 写入点位值
                                                property.PropertyType.GetProperty("Value")!.SetValue(
                                                    property.GetValue(db)!, value.GetType().GetProperty("Value")!.GetValue(value)!);
                                            }
                                        }
                                        // 可能为数组元素值(未指定属性名)
                                        else if (!value.GetType().IsArray)
                                        {
                                            // 获取偏移量特性类型
                                            Type typeOffset = Assemblies.Values.GetExportedType("PlcOffsetAttribute")!;

                                            // 根据偏移量查找属性
                                            float closest = -1;

                                            // 遍历所有数组属性
                                            foreach (PropertyInfo item in propertyInfo.Where(x => x.PropertyType.IsArray))
                                            {
                                                // 获取属性地址
                                                float offset = float.Parse($"{item.GetCustomAttribute(typeOffset)!.GetValue("Offset")!}");
                                                // 查找数组的起始地址
                                                if (closest < offset && offset <= point.Offset)
                                                {
                                                    property = item;
                                                    closest = offset;
                                                }
                                            }

                                            if (property != null)
                                            {
                                                // 获取地址
                                                float offset = float.Parse($"{property.GetCustomAttribute(typeOffset)!.GetValue("Offset")!}");
                                                // 获取数组元素值字节长度
                                                int length = PLC.GetByteLength(value);

                                                if (point.Type == "BOOL")
                                                {
                                                    // 分割偏移地址
                                                    string[] split = $"{point.Offset}".Split('.');

                                                    if (split[0] == $"{(int)offset}")
                                                    {
                                                        // 防止多个BOOL数组元素同时写入
                                                        lock (objBitArrayLock)
                                                        {
                                                            // 获取数组值
                                                            Array read = property.PropertyType.Namespace == "System" ?
                                                                    (Array)property.GetValue(db)!.ChangeType(property)! :
                                                                    (Array)property.GetValue(db)!;

                                                            if (property.PropertyType.Namespace == "System")
                                                            {
                                                                // 写入点位值
                                                                read.SetValue(value, int.Parse(split[1]));
                                                                _ = S7Helper.Unities.SetValue(property, db, read);
                                                            }
                                                            // S7Helper类型
                                                            else
                                                            {
                                                                // 获取数组源
                                                                object element = read.GetValue(split.Length > 1 ? int.Parse(split[1]) : 0)!;
                                                                // 写入点位值
                                                                element.GetType().GetProperty("Value")!.SetValue(element, value.GetType().GetProperty("Value")!.GetValue(value));
                                                            }
                                                        }
                                                    }
                                                    else
                                                    {
                                                        throw new ArgumentException($"{property.Name} 地址 {point.Offset} 有误");
                                                    }
                                                }
                                                else
                                                {
                                                    // 获取数组值
                                                    Array read = property.PropertyType.Namespace == "System" ?
                                                            (Array)property.GetValue(db)!.ChangeType(property)! :
                                                            (Array)property.GetValue(db)!;

                                                    if (((point.Offset - offset) % length) == 0)
                                                    {
                                                        if (property.PropertyType.Namespace == "System")
                                                        {
                                                            // 写入点位值
                                                            read.SetValue(value, (int)(point.Offset - offset) / length);
                                                            _ = S7Helper.Unities.SetValue(property, db, read, _RealMaxValue);
                                                        }
                                                        // S7Helper类型
                                                        else
                                                        {
                                                            // 获取数组源
                                                            object element = read.GetValue((int)(point.Offset - offset) / length)!;
                                                            // 写入点位值
                                                            element.GetType().GetProperty("Value")!.SetValue(element, value.GetType().GetProperty("Value")!.GetValue(value));
                                                        }
                                                    }
                                                    else
                                                    {
                                                        throw new ArgumentException($"{property.Name} 地址 {point.Offset} 有误");
                                                    }
                                                }

                                            }
                                            else
                                            {
                                                throw new ArgumentException($"地址 {point.Offset} 有误");
                                            }
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        error.AppendLine(ex.ToString());
                                    }
                                });

                                if (error.Length > 0)
                                {
                                    throw new ArgumentException(error.ToString());
                                }

                                // DB块不存在的场合
                                if (!terminalBuffer.ContainsKey(body.Terminal.Db!))
                                {
                                    // 追加DB块记录
                                    _ = terminalBuffer.TryAdd(body.Terminal.Db!, db.ToBytes());
                                }
                                else
                                {
                                    // 更新DB块记录
                                    terminalBuffer[body.Terminal.Db!] = db.ToBytes();
                                }
                            }
                            // 配置文件类型
                            else
                            {
                                if (!PlcPoints.TryGetValue(body.Terminal.Module!, out List<PlcPoint>? list))
                                {
                                    // 获取点位配置
                                    list = GetPoint(body.Terminal.Module!);

                                    if (list != null)
                                    {
                                        PlcPoints.TryAdd(body.Terminal.Module!, list);
                                    }
                                }

                                if (list != null)
                                {
                                    // 异常信息
                                    StringBuilder error = new StringBuilder();
                                    // 复制配置信息
                                    string json = JsonConvert.SerializeObject(list);
                                    List<PlcPoint> db = JsonConvert.DeserializeObject<List<PlcPoint>>(json)!;
                                    db.FromBytes(terminalBuffer.ContainsKey(body.Terminal.Db!) ?
                                        (byte[])terminalBuffer[body.Terminal.Db!] :
                                        new byte[db.GetByteLength()]);

                                    Parallel.ForEach(body.Point, item =>
                                    {
                                        try
                                        {
                                            PlcPoint? point = null;
                                            string type = item.Type.ToUpper();

                                            // 按标签写入
                                            if (!string.IsNullOrEmpty(item.Name))
                                            {
                                                // 根据标签查找点位
                                                point = db.FirstOrDefault(p => p.Name == item.Name);
                                            }
                                            // 按偏移量写入
                                            if (point == null && (item.Offset > 0 || (type == "BOOL" && item.Offset == 0)))
                                            {
                                                // 根据偏移量查找点位
                                                point = db.FirstOrDefault(p => float.Parse(p.Offset) == item.Offset);
                                            }

                                            if (point == null && !string.IsNullOrEmpty(item.Name))
                                            {
                                                throw new ArgumentException($"{item.Name} 地址 {item.Offset} 有误");
                                            }

                                            // 写入值
                                            object? value = PLC.ChangeType($"{item.Value}", type, 2, item.Length);

                                            if (point != null)
                                            {
                                                if (point.Value is Array array)
                                                {
                                                    // 数组值
                                                    if (value is Array)
                                                    {
                                                        point.Value = value;
                                                    }
                                                    // 数组元素值
                                                    else
                                                    {
                                                        // 获取地址
                                                        float offset = float.Parse(point.Offset);

                                                        if (type == "BOOL")
                                                        {
                                                            // 分割偏移地址
                                                            string[] split = $"{item.Offset}".Split('.');

                                                            if (split[0] == $"{(int)offset}")
                                                            {
                                                                // 防止多个BOOL数组元素同时写入
                                                                lock (objBitArrayLock)
                                                                {
                                                                    // 写入点位
                                                                    array.SetValue(value, split.Length > 1 ? int.Parse(split[1]) : 0);
                                                                }
                                                            }
                                                            else
                                                            {
                                                                throw new ArgumentException($"{item.Name} 地址 {point.Offset} 有误");
                                                            }
                                                        }
                                                        else
                                                        {
                                                            // 获取数组元素值字节长度
                                                            int length = PLC.GetByteLength(value);
                                                            // 写入点位
                                                            array.SetValue(value, (int)(item.Offset - offset) / length);
                                                        }
                                                    }
                                                }
                                                else
                                                {
                                                    point.Value = value;
                                                }
                                            }
                                            // 可能为数组元素值(未指定标签名)
                                            else if (!value.GetType().IsArray)
                                            {
                                                // 根据偏移量查找属性
                                                float closest = -1;

                                                // 遍历所有数组点位信息
                                                foreach (PlcPoint info in db.Where(p => p.Length > 0 && p.Type.ToUpper() != "STRING"))
                                                {
                                                    // 获取属性地址
                                                    float offset = float.Parse($"{info.Offset}");
                                                    // 查找数组的起始地址
                                                    if (closest < offset && offset <= item.Offset)
                                                    {
                                                        point = info;
                                                        closest = offset;
                                                    }
                                                }

                                                if (point != null)
                                                {
                                                    // 数组元素值
                                                    if (point.Value is Array array)
                                                    {
                                                        // 获取地址
                                                        float offset = float.Parse(point.Offset);

                                                        if (type == "BOOL")
                                                        {
                                                            // 分割偏移地址
                                                            string[] split = $"{item.Offset}".Split('.');

                                                            if (split[0] == $"{(int)offset}")
                                                            {
                                                                // 防止多个BOOL数组元素同时写入
                                                                lock (objBitArrayLock)
                                                                {
                                                                    // 写入点位
                                                                    array.SetValue(value, split.Length > 1 ? int.Parse(split[1]) : 0);
                                                                }
                                                            }
                                                            else
                                                            {
                                                                throw new ArgumentException($"{item.Name} 地址 {point.Offset} 有误");
                                                            }
                                                        }
                                                        else
                                                        {
                                                            // 获取数组元素值字节长度
                                                            int length = PLC.GetByteLength(value);
                                                            // 写入点位
                                                            array.SetValue(value, (int)(item.Offset - offset) / length);
                                                        }
                                                    }
                                                    else
                                                    {
                                                        point.Value = value;
                                                    }
                                                }
                                                else
                                                {
                                                    throw new ArgumentException($"地址 {item.Offset} 有误");
                                                }
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            error.AppendLine(ex.ToString());
                                        }
                                    });

                                    if (error.Length > 0)
                                    {
                                        throw new ArgumentException(error.ToString());
                                    }

                                    // DB块不存在的场合
                                    if (!terminalBuffer.ContainsKey(body.Terminal.Db!))
                                    {
                                        // 追加DB块记录
                                        _ = terminalBuffer.TryAdd(body.Terminal.Db!, db.ToBytes());
                                    }
                                    else
                                    {
                                        // 更新DB块记录
                                        terminalBuffer[body.Terminal.Db!] = db.ToBytes();
                                    }
                                }
                            }
                        }
                        else
                        {
                            // 存储区域类型
                            DataType area = S7Helper.Unities.GetDataType(body.Terminal.Area);

                            // 写入 PLC
                            //_ = Parallel.ForEach(body.Point, point =>
                            // 必须保证写入顺序
                            foreach (PointBody point in body.Point)
                            {
                                PLC.Write(
                                    terminal: body.Terminal.Terminal!,
                                    ip: body.Terminal.Ip!,
                                    port: body.Terminal.Port ?? DefaultPort,
                                    area: area,
                                    db: body.Terminal.Db,
                                    offset: $"{point.Offset}",
                                    value: PLC.ChangeType(point.Value ?? "\0", point.Type.ToUpper(), 2, point.Length));
                            }//);
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger?.LogError($"terminal: {body.Terminal}: {ex}");
                        throw;
                    }
                }
                // 按类写入
                else if (!string.IsNullOrEmpty(body.Context))
                {
                    // 反序列化
                    byte[] bytes = Convert.FromBase64String(body.Context);

                    if (body.Terminal.Module!.StartsWith('#'))
                    {
                        // 存储区域类型
                        DataType area = S7Helper.Unities.GetDataType(body.Terminal.Area);
                        // 写入 PLC
                        string[] address = body.Terminal.Module[1..].Split('.');
                        PLC.Write(body.Terminal.Terminal!, body.Terminal.Ip!, body.Terminal.Port ?? DefaultPort, area, body.Terminal.Db, bytes, int.Parse(address[0]));
                    }
                    else
                    {
                        // 获取类型
                        Type? type = Assemblies.Values.GetExportedType(body.Terminal.Module!);

                        // 实体类型
                        if (type != null)
                        {
                            if (IsSimulator)
                            {
                                // 设备不存在的场合，追加设备记录
                                if (!EntityBuffer.ContainsKey(body.Terminal.Terminal!))
                                {
                                    _ = EntityBuffer.TryAdd(body.Terminal.Terminal!, new ConcurrentDictionary<int, object>());
                                }

                                // 设备缓存
                                ConcurrentDictionary<int, object> terminalBuffer = EntityBuffer[body.Terminal.Terminal!];

                                // DB块不存在的场合，追加DB块记录
                                if (!terminalBuffer.ContainsKey(body.Terminal.Db!))
                                {
                                    _ = terminalBuffer.TryAdd(body.Terminal.Db!, bytes);
                                }
                                else
                                {
                                    // 更新DB块缓存
                                    terminalBuffer[body.Terminal.Db!] = bytes;
                                }
                            }
                            else
                            {
                                // 实例化
                                object db = Activator.CreateInstance(type!)!;
                                // 存储区域类型
                                DataType area = S7Helper.Unities.GetDataType(body.Terminal.Area);
                                // 写入 PLC
                                PLC.Write(body.Terminal.Terminal!, body.Terminal.Ip!, body.Terminal.Port ?? DefaultPort, area, body.Terminal.Db, bytes, db.GetStartByteAddress());
                            }
                        }
                        // 配置文件类型
                        else
                        {
                            if (!PlcPoints.TryGetValue(body.Terminal.Module!, out List<PlcPoint>? list))
                            {
                                // 获取点位配置
                                list = GetPoint(body.Terminal.Module!);

                                if (list != null)
                                {
                                    PlcPoints.TryAdd(body.Terminal.Module!, list);
                                }
                            }

                            if (list != null)
                            {
                                if (IsSimulator)
                                {
                                    // 设备不存在的场合，追加设备记录
                                    if (!EntityBuffer.ContainsKey(body.Terminal.Terminal!))
                                    {
                                        _ = EntityBuffer.TryAdd(body.Terminal.Terminal!, new ConcurrentDictionary<int, object>());
                                    }

                                    // 设备缓存
                                    ConcurrentDictionary<int, object> terminalBuffer = EntityBuffer[body.Terminal.Terminal!];

                                    // DB块不存在的场合，追加DB块记录
                                    if (!terminalBuffer.ContainsKey(body.Terminal.Db!))
                                    {
                                        _ = terminalBuffer.TryAdd(body.Terminal.Db!, bytes);
                                    }
                                    else
                                    {
                                        // 更新DB块缓存
                                        terminalBuffer[body.Terminal.Db!] = bytes;
                                    }
                                }
                                else
                                {
                                    // 存储区域类型
                                    DataType area = S7Helper.Unities.GetDataType(body.Terminal.Area);
                                    // 写入 PLC
                                    PLC.Write(body.Terminal.Terminal!, body.Terminal.Ip!, body.Terminal.Port ?? DefaultPort, area, body.Terminal.Db, bytes, list.GetStartByteAddress());
                                }
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 转换记录
        /// </summary>
        /// <param name="body">请求内容</param>
        /// <param name="read">PLC读取值</param>
        /// <param name="isCompress"></param>
        /// <param name="display">显示类型0: Char、1: Hex、2: Dec、3: String</param>
        /// <returns>记录</returns>
        public static Dictionary<string, Dictionary<string, object>> ConvertToRecords(PlcBody[] body, List<byte[]> read, bool isCompress = false, int display = -1)
        {
            Dictionary<string, Dictionary<string, object>>? records = new Dictionary<string, Dictionary<string, object>>();

            //for (int i = 0; i < body.Length; i++)
            Parallel.For(0, body.Length, i =>
            {
                PlcBody item = body[i];

                if (!records.ContainsKey(item.Terminal!))
                {
                    records.Add(item.Terminal!, new Dictionary<string, object>());
                }

                if (read[i].Any())
                {
                    // 获取返回模块内容
                    Dictionary<string, object> value = records[item.Terminal!];

                    // 转换忽略项目只输出值
                    if (isCompress || item.Module!.StartsWith('#'))
                    {
                        if (value.ContainsKey(item.Module!))
                        {
                            value.Add(item.Module!, read[i]);
                        }
                        else
                        {
                            value[item.Module!] = read[i];
                        }
                    }
                    else
                    {
                        // 重新格式化输出显示
                        Dictionary<string, object> entity = new Dictionary<string, object>();

                        // 获取类型
                        Type? type = Assemblies.Values.GetExportedType(item.Module!);

                        if (type != null)
                        {
                            // 实例化
                            object db = Activator.CreateInstance(type)!;
                            // 反序列化
                            db.FromBytes(read[i]);

                            foreach (PropertyInfo property in type.GetProperties())
                            {
                                // 获取属性名特性
                                JsonPropertyNameAttribute? attribute = property.GetCustomAttribute(typeof(JsonPropertyNameAttribute)) as JsonPropertyNameAttribute;
                                string name = !string.IsNullOrEmpty(attribute?.Name) ? attribute.Name : property.Name;
                                entity.Add(name, property.GetValue(db)!.ChangeType(property)!.ToString(display));
                            }
                        }
                        else
                        {
                            // 复制配置信息
                            List<PlcPoint> db = PlcPoints[item.Module!].Clone<List<PlcPoint>>();
                            // 反序列化
                            db.FromBytes(read[i]);
                            foreach (PlcPoint point in db)
                            {
                                entity.Add(point.Name, point.Value!.ToString(display));
                            }
                        }

                        if (value.ContainsKey(item.Module!))
                        {
                            value.Add(item.Module!, entity);
                        }
                        else
                        {
                            value[item.Module!] = entity;
                        }
                    }
                }
            });

            return records;
        }

        /// <summary>
        /// 转换忽略项目只输出值
        /// </summary>
        /// <param name="source">对象</param>
        /// <param name="separator">项目分隔符</param>
        /// <returns>值</returns>
        public static string ConvertToValues(this object source, string separator = ",")
        {
            List<string> list = new();

            // 取得DB块项目
            PropertyInfo[] propertyInfo = source.GetType().GetProperties();

            // 获取偏移量特性类型
            Type typeOffset = Unities.Assemblies.Values.GetExportedType("PlcOffsetAttribute")!;

            foreach (PropertyInfo property in propertyInfo)
            {
                // 获取偏移量特性
                Attribute? attribute = property.GetCustomAttribute(typeOffset!);

                if (attribute != null)
                {
                    if (property.PropertyType.Namespace == "System")
                    {
                        string value = property.PropertyType.IsArray ? $"{property.GetValue(source)?.ConvertJosn()}" : $"{property.GetValue(source)}";

                        // Boolean、True：1、False：0
                        if (property.PropertyType == typeof(bool))
                        {
                            list.Add(bool.Parse(value) ? "1" : "0");
                        }
                        else
                        {
                            list.Add(value);
                        }
                    }
                }
                else
                {
                    list.Add("");
                }
            }

            return string.Join(separator, list);
        }

        /// <summary>
        /// 获取点位配置
        /// </summary>
        /// <param name="path">路径</param>
        /// <returns>点位配置</returns>
        public static List<PlcPoint>? GetPoint(string path)
        {
            List<PlcPoint>? result = null;

            // 点位信息路径是否为绝对路径
            bool isAbsolutePath = Path.IsPathRooted(PointPath);

            // 读取配置信息
            path = isAbsolutePath ?
                Path.Combine($"{PointPath}", @$"{path}") :
                Path.Combine(Cwd, Path.Combine($"{PointPath}", @$"{path}"));
            string? json = Unities.ReadJson($"{path}");

            if (!string.IsNullOrEmpty(json))
            {
                // 解析返回结果
                result = JsonConvert.DeserializeObject<List<PlcPoint>>(json);
            }

            return result;
        }
    }
}
