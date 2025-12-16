using S7.Net;
using S7.Net.Types;
using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;

namespace S7Helper
{
    public static class S7
    {
        /// <summary>
        /// 设备列表
        /// </summary>
        private static readonly ConcurrentDictionary<string, Plc> plc = new();

        /// <summary>
        /// 读取等待时间(ms)
        /// </summary>
        private static readonly int _readTimeout = 100;
        private static int readTimeout => _readTimeout;

        /// <summary>
        /// 连接等待时间(ms)
        /// </summary>
        private static readonly int _waitOpen = 500;
        private static int waitOpen => _waitOpen;

        /// <summary>
        /// 连接锁
        /// </summary>
        private static object lockOpen = new object();
        public static bool IsLockOpen { get; set; } = false;

        /// <summary>
        /// 偏移地址特性名称
        /// </summary>
        public static string OffsetAttributeName = "PlcOffsetAttribute";

        /// <summary>
        /// 分段特性名称
        /// </summary>
        public static string SegmentAttributeName = "SegmentAttribute";

        /// <summary>
        /// 取得设备
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <returns>PLC对象</returns>
        public static Plc Connect(string terminal)
        {
            Plc result = plc[terminal];
            return result.IsConnected ? result : Connect(result.IP, result.Port, terminal, result.CPU);
        }

        /// <summary>
        /// 创建设备
        /// </summary>
        /// <param name="ip">地址</param>
        /// <param name="port">端口</param>
        /// <param name="terminal">设备</param>
        /// <param name="cpu">CPU类型</param>
        /// <returns>PLC对象</returns>
        public static Plc Connect(string ip, int port, string terminal, CpuType cpu = CpuType.S71500)
        {
            Plc s7;

            if (IsLockOpen)
            {
                lock (lockOpen)
                {
                    // 连接PLC设备
                    s7 = connect(ip, port, terminal, cpu);
                }
            }
            else
            {
                // 连接PLC设备
                s7 = connect(ip, port, terminal, cpu);
            }

            // 返回PLC对象
            return s7;
        }

        /// <summary>
        /// 创建设备
        /// </summary>
        /// <param name="ip">地址</param>
        /// <param name="port">端口</param>
        /// <param name="terminal">设备</param>
        /// <param name="type">CPU类型</param>
        /// <returns>PLC对象</returns>
        private static Plc connect(string ip, int port, string terminal, CpuType cpu)
        {
            // S7-PLCSIM Advanced 重连时Open、OpenAsync有时会报异常，原因不明。
            // 解决: try catch { 再次连接 }
            Plc? s7;

            if (port <= 0)
            {
                port = 102;
            }

            // 设备列表中不存在的场合
            if (!plc.ContainsKey(terminal))
            {
                // 连接PLC设备
                //Console.WriteLine($"S7: [{terminal}] {ip}:{port} Connecting...");
                s7 = new Plc(cpu, ip, port, 0, 1);
                try
                {
                    s7.OpenAsync().Wait(waitOpen);
                }
                catch
                {
                    Thread.Sleep(2000);
                    s7.OpenAsync().Wait(waitOpen);
                }
                s7.ReadTimeout = readTimeout;
                _ = plc.TryAdd(terminal, s7);
                //Console.WriteLine($"S7 [{terminal}].IsConnected: {s7.IsConnected}");
            }
            else
            {
                // 设备列表中存在的场合，取得设备
                s7 = plc[terminal];

                // 设备信息不一致的场合，重新连接
                if (s7!.IP != ip || s7!.Port != port)
                {
                    //Console.WriteLine($"S7: {ip}:{port} Update & Reconnecting...");
                    s7.Close();
                    s7 = new Plc(cpu, ip, port, 0, 1);
                    try
                    {
                        s7.OpenAsync().Wait(waitOpen);
                    }
                    catch
                    {
                        Thread.Sleep(2000);
                        s7.OpenAsync().Wait(waitOpen);
                    }
                    s7.ReadTimeout = readTimeout;
                    plc[terminal] = s7;
                }
                else
                {
                    // 连接断开的场合，重新连接
                    if (!s7.IsConnected)
                    {
                        //Console.WriteLine($"S7: {ip}:{port} Reconnecting...");
                        s7.Close();
                        s7 = new Plc(cpu, ip, port, 0, 1);
                        try
                        {
                            s7.OpenAsync().Wait(waitOpen);
                        }
                        catch
                        {
                            Thread.Sleep(2000);
                            s7.OpenAsync().Wait(waitOpen);
                        }
                        s7.ReadTimeout = readTimeout;
                        plc[terminal] = s7;
                        //Console.WriteLine($"S7 [{ip}:{port}].IsConnected: {s7.IsConnected}");
                    }
                }
            }

            // 返回PLC对象
            return s7;
        }

        /// <summary>
        /// 断开设备连接
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <returns>null：无指定设备
        ///                (Ip, Port)：设备地址与端口
        ///  </returns>
        public static (string, int)? Close(string terminal)
        {
            Plc? s7 = null;

            // 移除设备
            if (plc.TryRemove(terminal, out s7))
            {
                // 断开连接
                s7.Close();
            }

            return s7 is null ? null : (s7.IP, s7.Port);
        }

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="db">DB块</param>
        /// <param name="type">数据类型</param>
        /// <param name="offset">偏移量</param>
        /// <param name="size">长度</param>
        /// <returns>PLC数据</returns>
        /// <exception cref="Exception">异常</exception>
        public static object? Read(string terminal, string ip, int port, int db, VarType type, string offset, int size = 1)
            => Read(terminal, ip, port, DataType.DataBlock, db, type, offset, size);
        public static async Task<object?> ReadAsync(string terminal, string ip, int port, int db, VarType type, string offset, int size = 1)
            => await ReadAsync(terminal, ip, port, DataType.DataBlock, db, type, offset, size).ConfigureAwait(false);

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="db">DB块</param>
        /// <param name="type"></param>
        /// <param name="offset">偏移量</param>
        /// <param name="size">长度</param>
        /// <returns>PLC数据</returns>
        /// <exception cref="Exception">异常</exception>
        public static object? Read(string terminal, string ip, int port, int db, Type type, string offset, int size = 1)
            => Read(terminal, ip, port, DataType.DataBlock, db, type, offset, size);
        public static async Task<object?> ReadAsync(string terminal, string ip, int port, int db, Type type, string offset, int size = 1)
            => await ReadAsync(terminal, ip, port, DataType.DataBlock, db, type, offset, size).ConfigureAwait(false);

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="db">DB块</param>
        /// <param name="startByteAdr">起始地址</param>
        /// <param name="size">长度</param>
        /// <returns>PLC数据</returns>
        public static byte[] Read(string terminal, string ip, int port, int db, int startByteAdr, int size)
            => Read(terminal, ip, port, DataType.DataBlock, db, startByteAdr, size);
        public static async Task<byte[]> ReadAsync(string terminal, string ip, int port, int db, int startByteAdr, int size)
            => await ReadAsync(terminal, ip, port, DataType.DataBlock, db, startByteAdr, size).ConfigureAwait(false);

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="buffer">存储空间</param>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="db">DB块</param>
        /// <param name="startByteAdr">起始地址</param>
        public static void Read(Span<byte> buffer, string terminal, string ip, int port, int db, int startByteAdr)
            => Read(buffer, terminal, ip, port, DataType.DataBlock, db, startByteAdr);
        // 不能在异步方法中使用Span<byte>

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="address">地址</param>
        /// <returns>PLC数据</returns>
        public static object? Read(string terminal, string ip, int port, string address)
        {
            Plc client = !plc.ContainsKey(terminal) ? Connect(ip, port, terminal) : Connect(terminal);
            return client.Read(address);
        }
        public static async Task<object?> ReadAsync(string terminal, string ip, int port, string address)
            => await Task.Run(() => Read(terminal, ip, port, address)).ConfigureAwait(false);

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="area">存储区域</param>
        /// <param name="db">DB块</param>
        /// <param name="type">数据类型</param>
        /// <param name="offset">偏移量</param>
        /// <param name="size">长度</param>
        /// <returns>PLC数据</returns>
        /// <exception cref="Exception">异常</exception>
        public static object? Read(string terminal, string ip, int port, DataType area, int db, VarType type, string offset, int size = 1)
        {
            string[] addr = offset.Split('.');
            if (!int.TryParse(addr.Length > 0 ? addr[0] : "", out int startByteAdr) ||
                !byte.TryParse(addr.Length > 1 ? addr[1] : "0", out byte bitAdr))
            {
                throw new Exception("偏移量有误.");
            }

            Plc client = !plc.ContainsKey(terminal) ? Connect(ip, port, terminal) : Connect(terminal);
            object? result = client.Read(area, area == DataType.DataBlock ? db : 0, startByteAdr, type, size, bitAdr);
            return result;
        }
        public static async Task<object?> ReadAsync(string terminal, string ip, int port, DataType area, int db, VarType type, string offset, int size = 1)
            => await Task.Run(() => Read(terminal, ip, port, area, db, type, offset, size)).ConfigureAwait(false);

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="area">存储区域</param>
        /// <param name="db">DB块</param>
        /// <param name="type"></param>
        /// <param name="offset">偏移量</param>
        /// <param name="size">长度</param>
        /// <returns>PLC数据</returns>
        /// <exception cref="Exception">异常</exception>
        public static object? Read(string terminal, string ip, int port, DataType area, int db, Type type, string offset, int size = 1)
        {
            string[] addr = offset.Split('.');
            if (!int.TryParse(addr.Length > 0 ? addr[0] : "", out int startByteAdr) ||
                !byte.TryParse(addr.Length > 1 ? addr[1] : "0", out byte bitAdr))
            {
                throw new Exception("偏移量有误.");
            }

            object? result = null;
            Plc client = !plc.ContainsKey(terminal) ? Connect(ip, port, terminal) : Connect(terminal);

            // 数组的场合
            if (size > 1 && type != typeof(STRING))
            {
                Type typeArray = Assembly.GetExecutingAssembly().GetType($"{type.FullName}[]")!;
                // 创建实例
                result = Activator.CreateInstance(typeArray, size)!;

                if (type == typeof(BOOL))
                {
                    // 读取值
                    byte[] bytes = client.ReadBytes(area, area == DataType.DataBlock ? db : 0, startByteAdr, size / 8 + 1);

                    for (int i = 0; i < bytes.Length; i++)
                    {
                        byte[] bits = Convert.ToString(bytes[i], 2).PadLeft(size, '0').Select(b => byte.Parse(b.ToString())).Reverse().ToArray();
                        for (int j = 0; j < bits.Length; j++)
                        {
                            // 实例化数组元素
                            object element = Activator.CreateInstance(type)!;
                            // 设定值
                            type.GetProperty("Value")!.SetValue(element, bits[j] == 1);
                            // 设定数组元素值
                            ((Array)result).SetValue(element, (i * 8) + j);
                        }
                    }
                }
                else if (type == typeof(BYTE) || type == typeof(CHAR) || type == typeof(SINT) || type == typeof(USINT))
                {
                    // 读取值
                    byte[] bytes = client.ReadBytes(area, area == DataType.DataBlock ? db : 0, startByteAdr, size);

                    for (int i = 0; i < size; i++)
                    {
                        // 实例化数组元素
                        object element = Activator.CreateInstance(type)!;
                        // 设定值
                        type.GetProperty("Value")!.SetValue(element, type == typeof(SINT) ? (sbyte)bytes[i] : bytes[i]);
                        // 设定数组元素值
                        ((Array)result).SetValue(element, i);
                    }
                }
                else
                {
                    // 实例化数组元素
                    object element = Activator.CreateInstance(type)!;
                    // 获取字节数
                    int length = ((byte[])type.GetProperty("Value")!.GetValue(element)!).Length;
                    // 读取值
                    byte[] bytes = client.ReadBytes(area, area == DataType.DataBlock ? db : 0, startByteAdr, size * length);
                    byte[][] read = Enumerable.Range(0, bytes.Length / length).Select(i => bytes.Skip(i * length).Take(length).ToArray()).ToArray();

                    for (int i = 0; i < size; i++)
                    {
                        if (i > 0)
                        {
                            // 实例化数组元素
                            element = Activator.CreateInstance(type)!;
                        }

                        // 设定值
                        type.GetProperty("Value")!.SetValue(element, read[i]);
                        // 设定数组元素值
                        ((Array)result).SetValue(element, i);
                    }
                }
            }
            else if (type == typeof(STRING))
            {
                // 创建实例
                result = new STRING()
                {
                    Size = size
                };
                // 读取值
                byte[] bytes = client.ReadBytes(area, area == DataType.DataBlock ? db : 0, startByteAdr, size + 2);
                // 设定值
                type.GetProperty("Value")!.SetValue(result, bytes);
            }
            else
            {
                // 创建实例
                result = Activator.CreateInstance(type);

                if (type == typeof(BOOL))
                {
                    // 读取值
                    object? bit = client.Read(area, area == DataType.DataBlock ? db : 0, startByteAdr, VarType.Bit, 1, bitAdr);
                    // 设定值
                    type.GetProperty("Value")!.SetValue(result, bit);
                }
                else if (type == typeof(BYTE) || type == typeof(CHAR) || type == typeof(SINT) || type == typeof(USINT))
                {
                    // 读取值
                    byte[] bytes = client.ReadBytes(area, area == DataType.DataBlock ? db : 0, startByteAdr, size);
                    // 设定值
                    type.GetProperty("Value")!.SetValue(result, type == typeof(SINT) ? (sbyte)bytes[0] : bytes[0]);
                }
                else
                {
                    // 获取字节数
                    int length = ((byte[])type.GetProperty("Value")!.GetValue(result)!).Length;
                    // 读取值
                    byte[] bytes = client.ReadBytes(area, area == DataType.DataBlock ? db : 0, startByteAdr, length);
                    // 设定值
                    type.GetProperty("Value")!.SetValue(result, bytes);
                }
            }

            return result;
        }
        public static async Task<object?> ReadAsync(string terminal, string ip, int port, DataType area, int db, Type type, string offset, int size = 1)
            => await Task.Run(() => Read(terminal, ip, port, area, db, type, offset, size)).ConfigureAwait(false);

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="area">存储区域</param>
        /// <param name="startByteAdr">起始地址</param>
        /// <param name="size">长度</param>
        /// <returns>PLC数据</returns>
        public static byte[] Read(string terminal, string ip, int port, DataType area, int db, int startByteAdr, int size)
        {
            Plc client = !plc.ContainsKey(terminal) ? Connect(ip, port, terminal) : Connect(terminal);
            return client.ReadBytes(area, area == DataType.DataBlock ? db : 0, startByteAdr, size);
        }
        public static async Task<byte[]> ReadAsync(string terminal, string ip, int port, DataType type, int db, int startByteAdr, int size)
            => await Task.Run(() => Read(terminal, ip, port, type, db, startByteAdr, size)).ConfigureAwait(false);

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="buffer">存储空间</param>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="area">存储区域</param>
        /// <param name="startByteAdr">起始地址</param>
        public static void Read(Span<byte> buffer, string terminal, string ip, int port, DataType area, int db, int startByteAdr)
        {
            Plc client = !plc.ContainsKey(terminal) ? Connect(ip, port, terminal) : Connect(terminal);
            buffer = client.ReadBytes(area, area == DataType.DataBlock ? db : 0, startByteAdr, buffer.Length);
        }
        // 不能在异步方法中使用Span<byte>

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <typeparam name="T">泛型</typeparam>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="db">DB块</param>
        /// <param name="startByteAdr">起始地址</param>
        /// <returns>泛型对象</returns>
        public static T? ReadClass<T>(string terminal, string ip, int port, int db, int? startByteAdr = null) where T : class
        {
            Plc client = !plc.ContainsKey(terminal) ? Connect(ip, port, terminal) : Connect(terminal);
            return client.ReadClass<T>(db, startByteAdr ?? 0);
        }
        public static async Task<T?> ReadClassAsync<T>(string terminal, string ip, int port, int db, int? startByteAdr = null) where T : class
            => await Task.Run(() => ReadClass<T>(terminal, ip, port, db, startByteAdr)).ConfigureAwait(false);

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="sourceClass">DB块对象</param>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="db">DB块</param>
        /// <param name="startByteAdr">起始地址</param>
        /// <returns>读取的字节数</returns>
        public static int ReadClass(object sourceClass, string terminal, string ip, int port, int db, int? startByteAdr = null)
        {
            Plc client = !plc.ContainsKey(terminal) ? Connect(ip, port, terminal) : Connect(terminal);
            return client.ReadClass(sourceClass, db, startByteAdr ?? GetStartByteAddress(sourceClass));
        }
        public static async Task<int> ReadClassAsync(object sourceClass, string terminal, string ip, int port, int db, int? startByteAdr = null)
            => await Task.Run(() => ReadClass(sourceClass, terminal, ip, port, db, startByteAdr)).ConfigureAwait(false);

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="dataItems">数据集合</param>
        public static void Read(string terminal, string ip, int port, ICollection<DataItem> dataItems)
        {
            Plc client = !plc.ContainsKey(terminal) ? Connect(ip, port, terminal) : Connect(terminal);
            List<DataItem[]> list = AssertPduSizeForRead(dataItems.ToArray(), client.MaxPDUSize);

            foreach (DataItem[] datas in list)
            {
                client.ReadMultipleVars([.. datas]);
            }   
        }

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="db">DB块</param>
        /// <param name="offset">偏移量</param>
        /// <param name="value">S7Helper值</param>
        public static void Write(string terminal, string ip, int port, int db, string offset, object value)
            => Write(terminal, ip, port, DataType.DataBlock, db, offset, value);
        public static async Task WriteAsync(string terminal, string ip, int port, int db, string offset, object value)
            => await WriteAsync(terminal, ip, port, DataType.DataBlock, db, offset, value).ConfigureAwait(false);

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="db">DB块</param>
        /// <param name="value">写入内容</param>
        /// <param name="startByteAdr">起始地址</param>
        public static void Write(string terminal, string ip, int port, int db, byte[] value, int startByteAdr = 0)
            => Write(terminal, ip, port, DataType.DataBlock, db, value, startByteAdr);
        public static async Task WriteAsync(string terminal, string ip, int port, int db, byte[] value, int startByteAdr = 0)
            => await WriteAsync(terminal, ip, port, DataType.DataBlock, db, value, startByteAdr).ConfigureAwait(false);

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="address">地址</param>
        /// <param name="value">写入内容</param>
        /// <param name="retry">重试次数</param>
        public static void Write(string terminal, string ip, int port, string address, object value, int retry = 3)
        {
            Plc client = !plc.ContainsKey(terminal) ? Connect(ip, port, terminal) : Connect(terminal);

            try
            {
                client.Write(address, value);
            }
            catch
            {
                // 重试
                if (retry > 0 && !client.IsConnected)
                {
                    Thread.Sleep(2000);
                    _ = Connect(ip, port, terminal);
                    Write(terminal, ip, port, address, value, retry - 1);
                }
                else
                {
                    throw;
                }
            }

        }
        public static async Task WriteAsync(string terminal, string ip, int port, string address, object value, int retry = 3)
            => await Task.Run(() => { Write(terminal, ip, port, address, value, retry); }).ConfigureAwait(false);

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="dataItems">数据集合</param>
        /// <param name="retry">重试次数</param>
        public static void Write(string terminal, string ip, int port, DataItem[] dataItems, int retry = 3)
        {
            Plc client = !plc.ContainsKey(terminal) ? Connect(ip, port, terminal) : Connect(terminal);
            List<DataItem[]> list = AssertPduSizeForWrite(dataItems, client.MaxPDUSize);

            foreach (DataItem[] datas in list)
            {
                try
                {
                    client.Write(datas);
                }
                catch
                {
                    // 重试
                    if (retry > 0 && !client.IsConnected)
                    {
                        Thread.Sleep(2000);
                        _ = Connect(ip, port, terminal);
                        Write(terminal, ip, port, datas, retry - 1);
                    }
                    else
                    {
                        throw;
                    }
                }
            }
        }
        public static async Task WriteAsync(string terminal, string ip, int port, DataItem[] dataItems, int retry = 3)
        {
            Plc client = !plc.ContainsKey(terminal) ? Connect(ip, port, terminal) : Connect(terminal);
            List<DataItem[]> list = AssertPduSizeForWrite(dataItems, client.MaxPDUSize);

            foreach (DataItem[] datas in list)
            {
                try
                {
                    await client.WriteAsync(datas).ConfigureAwait(false);
                }
                catch
                {
                    // 重试
                    if (retry > 0 && !client.IsConnected)
                    {
                        Thread.Sleep(2000);
                        _ = Connect(ip, port, terminal);
                        await WriteAsync(terminal, ip, port, datas, retry - 1).ConfigureAwait(false);
                    }
                    else
                    {
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="area">存储区域</param>
        /// <param name="db">DB块</param>
        /// <param name="offset">偏移量</param>
        /// <param name="value">S7Helper值</param>
        public static void Write(string terminal, string ip, int port, DataType area, int db, string offset, object value, int retry = 3)
        {
            Type type = value.GetType();

            if (type.Namespace != "S7Helper")
            {
                throw new ArgumentException($"写入值类型不正确 {type.FullName}");
            }

            // 获取偏移量
            string[] size = offset.Split('.');
            if (!int.TryParse(size.Length > 0 ? size[0] : "", out int startByteAdr) ||
                !byte.TryParse(size.Length > 1 ? size[1] : "0", out byte bitAdr))
            {
                throw new Exception("偏移量有误.");
            }

            // 获取PLC
            Plc client = !plc.ContainsKey(terminal) ? Connect(ip, port, terminal) : Connect(terminal);

            try
            {
                if (type.IsArray)
                {
                    // 写入PLC
                    client.WriteBytes(area, area == DataType.DataBlock ? db : 0, startByteAdr, (byte[])value.ChangeType()!);
                }
                else if (type == typeof(BOOL))
                {
                    // 写入PLC
                    client.Write(area, area == DataType.DataBlock ? db : 0, startByteAdr, value.ChangeType()!, bitAdr);
                }
                else if (type == typeof(SINT))
                {
                    // 写入PLC
                    client.WriteBytes(area, area == DataType.DataBlock ? db : 0, startByteAdr, [(byte)(sbyte)value.ChangeType()!]);
                }
                else if (type == typeof(BYTE) || type == typeof(CHAR) || type == typeof(USINT))
                {
                    // 写入PLC
                    client.WriteBytes(area, area == DataType.DataBlock ? db : 0, startByteAdr, [(byte)value.ChangeType()!]);
                }
                else
                {
                    // 写入PLC
                    client.WriteBytes(area, area == DataType.DataBlock ? db : 0, startByteAdr, (byte[])value.ChangeType()!);
                }
            }
            catch
            {
                // 重试
                if (retry > 0 && !client.IsConnected)
                {
                    Thread.Sleep(2000);
                    _ = Connect(ip, port, terminal);
                    Write(terminal, ip, port, area, db, offset, value, retry - 1);
                }
                else
                {
                    throw;
                }
            }
        }
        public static async Task WriteAsync(string terminal, string ip, int port, DataType area, int db, string offset, object value, int retry = 3)
            => await Task.Run(() => { Write(terminal, ip, port, area, db, offset, value, retry); }).ConfigureAwait(false);

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="area">存储区域</param>
        /// <param name="db">DB块</param>
        /// <param name="value">写入内容</param>
        /// <param name="startByteAdr">起始地址</param>
        public static void Write(string terminal, string ip, int port, DataType area, int db, byte[] value, int startByteAdr = 0)
        {
            Plc client = !plc.ContainsKey(terminal) ? Connect(ip, port, terminal) : Connect(terminal);
            client.WriteBytes(area, area == DataType.DataBlock ? db : 0, startByteAdr, value);
        }
        public static async Task WriteAsync(string terminal, string ip, int port, DataType area, int db, byte[] value, int startByteAdr = 0)
            => await Task.Run(() => { Write(terminal, ip, port, area, db, value, startByteAdr); }).ConfigureAwait(false);

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="classValue">DB块对象</param>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="db">DB块</param>
        /// <param name="startByteAdr">起始地址</param>
        public static void WriteClass(object classValue, string terminal, string ip, int port, int db, int? startByteAdr = null)
        {
            Plc client = !plc.ContainsKey(terminal) ? Connect(ip, port, terminal) : Connect(terminal);
            client.WriteClass(classValue, db, startByteAdr ?? GetStartByteAddress(classValue));
        }
        public static async Task WriteClassAsync(object classValue, string terminal, string ip, int port, int db, int? startByteAdr = null)
            => await Task.Run(() => { WriteClass(classValue, terminal, ip, port, db, startByteAdr); }).ConfigureAwait(false);

        /// <summary>
        /// 转换VarType类型
        /// </summary>
        /// <param name="type">类型</param>
        /// <returns>VarType类型</returns>
        /// <exception cref="Exception">异常</exception>
        public static VarType ConvertToVarType(string type)
        {
            VarType result = type switch
            {
                "BOOL" => VarType.Bit,
                "BYTE" => VarType.Byte,
                "CHAR" => VarType.Byte,
                "INT" => VarType.Int,
                "DINT" => VarType.DInt,
                "REAL" => VarType.Real,
                "LREAL" => VarType.LReal,
                "WORD" => VarType.Word,
                "DWORD" => VarType.DWord,
                "STRING" => VarType.S7String,
                _ => throw new Exception("类型有误."),
            };
            return result;
        }

        /// <summary>
        /// 转换S7类型
        /// </summary>
        /// <param name="type">类型</param>
        /// <returns>S7类型</returns>
        /// <exception cref="Exception">异常</exception>
        public static Type ConvertToType(string type)
        {
            Type result = type switch
            {
                "BOOL" => typeof(BOOL),
                "BYTE" => typeof(BYTE),
                "CHAR" => typeof(CHAR),
                "SINT" => typeof(SINT),
                "INT" => typeof(INT),
                "DINT" => typeof(DINT),
                "LINT" => typeof(LINT),
                "USINT" => typeof(USINT),
                "UINT" => typeof(UINT),
                "UDINT" => typeof(UDINT),
                "ULINT" => typeof(ULINT),
                "REAL" => typeof(REAL),
                "LREAL" => typeof(LREAL),
                "WORD" => typeof(WORD),
                "DWORD" => typeof(DWORD),
                "LWORD" => typeof(LWORD),
                "DATE" => typeof(DATE),
                "TIME" => typeof(TIME),
                "DATETIME" => typeof(DATETIME),
                "DTL" => typeof(DTL),
                "STRING" => typeof(STRING),
                _ => throw new Exception("类型有误."),
            };
            return result;
        }

        #region json
        ///// <summary>
        ///// 读取Json文件
        ///// </summary>
        ///// <typeparam name="T">反回类型</typeparam>
        ///// <param name="path">路径</param>
        ///// <returns>文件内容</returns>
        //public static T? ReadJson<T>(string path) where T : new()
        //{
        //    string? json = ReadJson(path);
        //    return json is null ? new T() : JsonConvert.DeserializeObject<T>(json);
        //}

        ///// <summary>
        ///// 读取Json文件
        ///// </summary>
        ///// <param name="path">路径</param>
        ///// <returns>文件内容</returns>
        //public static string? ReadJson(string path)
        //{
        //    string? result = null;

        //    try
        //    {
        //        // 打开文件
        //        using StreamReader read = new(path);
        //        // 取得文字内容
        //        result = read.ReadToEnd();
        //    }
        //    catch
        //    {
        //        ;
        //    }

        //    return result;
        //}

        ///// <summary>
        ///// 写入Json文件
        ///// </summary>
        ///// <param name="json"></param>
        ///// <param name="path">路径</param>
        ///// <returns>文件内容</returns>
        //public static bool WriteJson(this object json, string path)
        //{
        //    bool result = false;

        //    try
        //    {
        //        // 写入文件
        //        using (StreamWriter writer = new(path))
        //        {
        //            writer.Write(json.ConvertJosn(true));
        //            result = true;
        //        }
        //    }
        //    catch
        //    {
        //        ;
        //    }

        //    return result;
        //}

        ///// <summary>
        ///// 将对象转换为Josn字符串
        ///// </summary>
        ///// <param name="obj">变换对象</param>
        ///// <param name="indented">是否缩排表示</param>
        ///// <returns>Josn文字</returns>
        //public static string ConvertJosn(this object obj, bool indented = false)
        //{
        //    return System.Text.Json.JsonSerializer.Serialize(obj, new System.Text.Json.JsonSerializerOptions { WriteIndented = indented }).UnescapeUnicode();
        //}

        ///// <summary>
        ///// 将Unicode序列解码为字符串
        ///// </summary>
        ///// <param name="str">Unicode序列</param>
        ///// <returns>解码文字</returns>
        //public static string UnescapeUnicode(this string str)
        //{
        //    return (System.Text.RegularExpressions.Regex.Unescape(str));
        //}
        #endregion json

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="value">表示值</param>
        /// <param name="type">类型</param>
        /// <param name="display">0: Char、1: Hex、2: Dec、3: String</param>
        /// <param name="size">长度</param>
        /// <returns>变换对象</returns>
        public static object ChangeType(string value, string type, int display = 1, int size = 1)
        {
            // 返回值
            object result;

            // 变换类型
            Type? s7type = Assembly.GetExecutingAssembly().GetType($"S7Helper.{type}{(size > 1 && type != "STRING" ? "[]" : "")}");

            // 有效类型的场合
            if (s7type != null)
            {
                // 数组的场合
                if (s7type.IsArray)
                {
                    // 创建实例
                    result = Activator.CreateInstance(s7type, size)!;
                    // 获取数组元素类型
                    Type elementType = s7type.GetElementType()!;

                    // 分割数组值
                    string[] array;
                    if (type == "BYTE")
                    {
                        // Hex
                        if (display == 1)
                        {
                            string[] read = value.Split('-');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Hex")!.SetValue(element, (i < size && i < read.Length) ? read[i] : "00");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        else
                        {
                            array = value.Split(',');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("String")!.SetValue(element, (i < size && i < array.Length) ? array[i] : "0");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                    }
                    else if (type == "CHAR")
                    {
                        // Char
                        if (display == 0)
                        {
                            byte[] read = System.Text.Encoding.ASCII.GetBytes(value);

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Dec")!.SetValue(element, (i < size && i < read.Length) ? read[i] : (byte)32);
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // Hex
                        else if (display == 1)
                        {
                            string[] read = value.Split('-');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Hex")!.SetValue(element, (i < size && i < read.Length) ? read[i] : "20");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // Dec
                        else if (display == 2)
                        {
                            string[] read = value.Split(',');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Dec")!.SetValue(element, (i < size && i < read.Length) ? string.IsNullOrEmpty(read[i]) ? (byte)32 : Convert.ChangeType(read[i], elementType.GetProperty("Dec")!.PropertyType) : (byte)32);
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // String
                        else if (display == 3)
                        {
                            byte[] read = Convert.FromBase64String(value);

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Dec")!.SetValue(element, (i < size && i < read.Length) ? read[i] : (byte)32);
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                    }
                    else if (type == "WORD")
                    {
                        // Char
                        if (display == 0)
                        {
                            byte[] charArray = value.Select(c => (byte)c).ToArray();

                            for (int i = 0; i < charArray.Length; i += 2)
                            {
                                byte[] bytes = new byte[2];

                                if (i < charArray.Length)
                                {
                                    if ((i + 1) < charArray.Length)
                                    {
                                        if (charArray[i + 1] == 0)
                                        {
                                            bytes[1] = charArray[i];
                                        }
                                        else
                                        {
                                            bytes[0] = charArray[i];
                                            bytes[1] = charArray[i + 1];
                                        }
                                    }
                                    else
                                    {
                                        bytes[1] = charArray[i];
                                    }
                                }

                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Value")!.SetValue(element, bytes);
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i / 2);
                            }
                        }
                        // Hex
                        else if (display == 1)
                        {
                            string[] read = value.Split('-');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Hex")!.SetValue(element, (i < size && i < read.Length) ? read[i] : "00");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // Dec
                        else if (display == 2)
                        {
                            string[] read = value.Split(',');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Dec")!.SetValue(element, (i < size && i < read.Length) ? Convert.ChangeType(read[i], elementType.GetProperty("Dec")!.PropertyType) : (short)0);
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // String
                        else if (display == 3)
                        {
                            string[] read = value.Select(c => ((int)c).ToString("X2")).ToArray();

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Hex")!.SetValue(element, (i < size && i < read.Length) ? read[i] : "00");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                    }
                    else if (type == "DWORD")
                    {
                        // Char
                        if (display == 0)
                        {
                            string[] read = Enumerable.Range(0, (int)Math.Ceiling((double)value.Length / 4)).Select(i => value.Substring(i * 4, Math.Min(4, value.Length - i * 4))).ToArray();

                            for (int i = 0; i< size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Char")!.SetValue(element, i < read.Length ? read[i] : "\0\0\0\0");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // Hex
                        else if (display == 1)
                        {
                            string[] read = value.Split('-');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Hex")!.SetValue(element, (i < size && i < read.Length) ? read[i] : "00");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // Dec
                        else if (display == 2)
                        {
                            string[] read = value.Split(',');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Dec")!.SetValue(element, (i < size && i < read.Length) ? Convert.ChangeType(read[i], elementType.GetProperty("Dec")!.PropertyType) : (short)0);
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // String
                        else if (display == 3)
                        {
                            string[] read = Enumerable.Range(0, value.Length).Where(i => i % 2 == 0).Select(i => i + 1 < value.Length ? value.Substring(i, 2) : value.Substring(i, 1)).ToArray();

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("String")!.SetValue(element, (i < read.Length) ? read[i] : "");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                    }
                    else if (type == "LWORD")
                    {
                        // Char
                        if (display == 0)
                        {
                            string[] read = Enumerable.Range(0, (int)Math.Ceiling((double)value.Length / 8)).Select(i => value.Substring(i * 8, Math.Min(8, value.Length - i * 8))).ToArray();

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Char")!.SetValue(element, i < read.Length ? read[i] : "\0\0\0\0\0\0\0\0");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // Hex
                        else if (display == 1)
                        {
                            string[] read = value.Split('-');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Hex")!.SetValue(element, (i < size && i < read.Length) ? read[i] : "00");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // Dec
                        else if (display == 2)
                        {
                            string[] read = value.Split(',');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Dec")!.SetValue(element, (i < size && i < read.Length) ? Convert.ChangeType(read[i], elementType.GetProperty("Dec")!.PropertyType) : (short)0);
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // String
                        else if (display == 3)
                        {
                            byte[] read = System.Text.Encoding.Unicode.GetBytes(value);
                            List<byte[]> bytes = Enumerable.Range(0, (int)Math.Ceiling((double)read.Length / 8)).Select(i => read.Skip(i * 8).Take(8).ToArray()).ToList();

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;

                                if (i < bytes.Count)
                                {
                                    byte[] write = bytes[i];

                                    for (int j = 1; j < write.Length; j += 2)
                                    {
                                        if (write[j] == 0)
                                        {
                                            write[j] = write[j - 1];
                                            write[j - 1] = 0;
                                        }
                                    }

                                    if (write[write.Length - 1] == 0)
                                    {
                                        for (int j = write.Length - 1; j >= 2 && write[write.Length - 1] == 0; j -= 2)
                                        {
                                            Array.Copy(write, 0, write, 2, write.Length - 2);
                                            write[0] = 0;
                                            write[1] = 0;
                                        }
                                    }
                                    // 设定属性值
                                    elementType.GetProperty("Hex")!.SetValue(element, BitConverter.ToString(write).Replace("-", "").PadLeft(8, '0'));
                                }
                                else
                                {
                                    // 设定属性值
                                    elementType.GetProperty("Hex")!.SetValue(element, "");
                                }
                                
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                    }
                    else if (type == "DATE")
                    {
                        array = value.Split(',');

                        for (int i = 0; i < size; i++)
                        {
                            // 实例化数组元素
                            object element = Activator.CreateInstance(elementType)!;

                            // Dec
                            if (display == 2)
                            {
                                // 设定属性值
                                elementType.GetProperty("Dec")!.SetValue(element, (i < size && i < array.Length) ? ushort.Parse(array[i]) : (ushort)0);
                            }
                            else
                            {
                                // 设定属性值
                                elementType.GetProperty("String")!.SetValue(element, (i < size && i < array.Length) ? array[i] : "1990-01-01");
                            }
                            // 设定数组元素值
                            ((Array)result).SetValue(element, i);
                        }
                    }
                    else if (type == "TIME")
                    {
                        array = value.Split(',');

                        for (int i = 0; i < size; i++)
                        {
                            // 实例化数组元素
                            object element = Activator.CreateInstance(elementType)!;
                            // 设定属性值
                            elementType.GetProperty("String")!.SetValue(element, (i < size && i < array.Length) ? array[i] : "0MS");
                            // 设定数组元素值
                            ((Array)result).SetValue(element, i);
                        }
                    }
                    else if (type == "DATETIME")
                    {
                        array = value.Split(',');

                        for (int i = 0; i < size; i++)
                        {
                            // 实例化数组元素
                            object element = Activator.CreateInstance(elementType)!;
                            // 设定属性值
                            elementType.GetProperty("String")!.SetValue(element, (i < size && i < array.Length) ? array[i] : "1990-01-01 00:00:00");
                            // 设定数组元素值
                            ((Array)result).SetValue(element, i);
                        }
                    }
                    else if (type == "DTL")
                    {
                        array = value.Split(',');

                        for (int i = 0; i < size; i++)
                        {
                            // 实例化数组元素
                            object element = Activator.CreateInstance(elementType)!;
                            // 设定属性值
                            elementType.GetProperty("String")!.SetValue(element, (i < size && i < array.Length) ? array[i] : "1970-01-01 00:00:00");
                            // 设定数组元素值
                            ((Array)result).SetValue(element, i);
                        }
                    }
                    else
                    {
                        array = value.Split(',');

                        for (int i = 0; i < size; i++)
                        {
                            // 实例化数组元素
                            object element = Activator.CreateInstance(elementType)!;
                            // 设定属性值
                            elementType.GetProperty("String")!.SetValue(element, (i < size && i < array.Length) ? array[i] : "0");
                            // 设定数组元素值
                            ((Array)result).SetValue(element, i);
                        }
                    }
                }
                else
                {
                    // 创建实例
                    result = Activator.CreateInstance(s7type)!;

                    // Char
                    if (display == 0)
                    {
                        // 获取Char属性
                        PropertyInfo? property = s7type.GetProperty("Char");
                        if (property != null)
                        {
                            // 设定值
                            property.SetValue(result, type == "CHAR" ? (!string.IsNullOrEmpty(value) ? value : " ").ToCharArray()[0] : value);
                        }
                        else
                        {
                            // 获取String属性
                            property = s7type.GetProperty("String");
                            if (property != null)
                            {
                                // 设定值
                                property!.SetValue(result, value);
                            }
                        }
                    }
                    // Hex
                    else if (display == 1)
                    {
                        // 获取Hex属性
                        PropertyInfo? property = s7type.GetProperty("Hex");
                        if (property != null)
                        {
                            // 设定值
                            property.SetValue(result, value);
                        }
                        else
                        {
                            // 获取String属性
                            property = s7type.GetProperty("String");
                            if (property != null)
                            {
                                // 设定值
                                property!.SetValue(result, value);
                            }
                        }
                    }
                    // Dec
                    else if (display == 2)
                    {
                        // 获取Dec属性
                        PropertyInfo? property = s7type.GetProperty("Dec");
                        if (property != null && type != "BOOL")
                        {
                            // 设定值
                            property.SetValue(result, Convert.ChangeType(value, property.PropertyType));
                        }
                        else
                        {
                            // 获取String属性
                            property = s7type.GetProperty("String");
                            if (property != null)
                            {
                                // 设定值
                                property!.SetValue(result, value);
                            }
                        }
                    }
                    // String
                    else if (display == 3)
                    {
                        // 获取Dec属性
                        PropertyInfo? property = s7type.GetProperty("String");
                        if (property != null)
                        {
                            // 设定值
                            property.SetValue(result, type == "WORD" ? value[0] : value);
                        }
                    }
                }
            }
            else
            {
                result = value;
            }

            return result;
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="source">源对象</param>
        /// <param name="from">字节数组</param>
        public static void FromBytes(this object source, byte[] from)
        {
            if (source is List<PlcPoint> list)
            {
                // 偏移量
                float offset = 0;
                int skip = -1;

                foreach (PlcPoint point in list)
                {
                    if (string.IsNullOrEmpty(point.Offset))
                    {
                        continue;
                    }

                    if (point.Value == null)
                    {
                        // 重新实例化对象
                        point.Value = point.Type.ToUpper() != "STRING" && point.Length > 0 ?
                            Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"S7Helper.{point.Type}[]")!, point.Length)! :
                            Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"S7Helper.{point.Type}")!)!;
                    }

                    object item = point.Value;
                    Type type = item.GetType();

                    // 起始地址
                    offset = float.Parse($"{point.Offset}");

                    if (skip < 0)
                    {
                        skip = (int)offset;
                    }

                    // 读取地址
                    int startAdr = (int)offset - skip;

                    // 数组
                    if (type.IsArray)
                    {
                        // 获取数组长度
                        int length = ((Array)item).Length;
                        // 获取数组元素类型
                        Type elementType = type.GetElementType()!;
                        PropertyInfo wirteProperty = elementType.GetProperty("Value")!;

                        if (wirteProperty.PropertyType == typeof(bool))
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 读取值(每8个bool值作为1个byte)
                                byte read = from[startAdr + (i / 8)];
                                BitArray bitArray = new BitArray(new byte[] { read });
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定数组元素
                                wirteProperty.SetValue(element, bitArray[i % 8]);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                        else if (wirteProperty.PropertyType.IsArray)
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 读取值
                                byte[] read = (byte[])wirteProperty.GetValue(element)!;
                                Array.Copy(from, startAdr + i * read.Length, read, 0, read.Length);
                                // 设定属性值
                                wirteProperty.SetValue(element, read);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                        else
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 读取值
                                byte read = from[startAdr + i];
                                // 设定属性值
                                wirteProperty.SetValue(element, wirteProperty.PropertyType == typeof(sbyte) ? (sbyte)read : read);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                    }
                    // 非数组
                    else
                    {
                        // 获取Value属性
                        PropertyInfo valueProperty = type.GetProperty("Value")!;

                        if (valueProperty.PropertyType == typeof(bool))
                        {
                            // 分割偏移量
                            string[] bitOffset = $"{offset}".Split('.');
                            // 获取BOOL偏移量
                            int idx = bitOffset.Length > 1 ? int.Parse(bitOffset[1]) : 0;
                            // 类型变换
                            BitArray bitArray = new BitArray(new byte[] { from[startAdr] });
                            // 设定值
                            valueProperty.SetValue(item, bitArray[idx]);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            // 获取字节长度
                            byte[] write = (byte[])valueProperty.GetValue(item)!;
                            // 设定值
                            Array.Copy(from, startAdr, write, 0, write.Length);
                            valueProperty.SetValue(item, write);
                        }
                        else
                        {
                            // 获取字节长度
                            int size = System.Runtime.InteropServices.Marshal.SizeOf(valueProperty.PropertyType);

                            if (size > 1)
                            {
                                // 实例化
                                byte[] write = new byte[size];
                                // 设定值
                                Array.Copy(from, startAdr, write, 0, size);
                                valueProperty.SetValue(item, write);
                            }
                            else
                            {
                                // 实例化
                                byte write = from[startAdr];
                                // 设定值
                                valueProperty.SetValue(item, valueProperty.PropertyType == typeof(sbyte) ? (sbyte)write : write);
                            }
                        }
                    }
                }
            }
            else
            {
                // 获取类型
                Type sourceType = source.GetType();

                // 获取属性
                PropertyInfo[] propertyInfo = sourceType.GetProperties();

                // 偏移量
                float offset = 0;
                int skip = -1;

                foreach (PropertyInfo property in propertyInfo)
                {
                    // 获取偏移量特性
                    Attribute? attributeOffset = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == OffsetAttributeName);

                    if (attributeOffset != null)
                    {
                        // 获取偏移量特性类型
                        Type typeOffset = attributeOffset.GetType();
                        // 起始地址
                        offset = float.Parse($"{typeOffset.GetProperty("Offset")?.GetValue(attributeOffset)}");

                        if (skip < 0)
                        {
                            skip = (int)offset;
                        }
                    }
                    else
                    {
                        continue;
                    }

                    // 读取地址
                    int startAdr = (int)offset - skip;

                    object item = property.GetValue(source)!;
                    Type type = item.GetType();

                    // 标准类型的场合
                    if (type.Namespace == "System")
                    {
                        if (type == typeof(bool))
                        {
                            // 分割偏移量
                            string[] bitOffset = $"{offset}".Split('.');
                            // 获取BOOL偏移量
                            int idx = bitOffset.Length > 1 ? int.Parse(bitOffset[1]) : 0;
                            // 类型变换
                            BitArray bitArray = new BitArray(new byte[] { from[startAdr] });
                            // 设定值
                            property.SetValue(source, bitArray[idx]);
                        }
                        else if (type == typeof(bool[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 类型变换(每8个bool值作为1个byte)
                                BitArray bitArray = new BitArray(new byte[] { from[startAdr + (i / 8)] });
                                // 设定数组元素值
                                ((Array)item).SetValue(bitArray[i % 8], i);
                            }
                        }
                        else if (type == typeof(sbyte))
                        {
                            property.SetValue(source, (sbyte)from[startAdr]);
                        }
                        else if (type == typeof(byte) || type == typeof(char))
                        {
                            property.SetValue(source, from[startAdr]);
                        }
                        else if (type == typeof(byte[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            // 实例化数组
                            byte[] read = new byte[size];
                            // 设定值
                            Array.Copy(from, startAdr, read, 0, size);
                            property.SetValue(source, read);
                        }
                        else if (type == typeof(sbyte[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            // 实例化数组
                            sbyte[] read = new sbyte[size];
                            // 设定值
                            Array.Copy(from, startAdr, read, 0, size);
                            property.SetValue(source, read);
                        }
                        else if (type == typeof(char[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            // 实例化数组
                            char[] read = new char[size];
                            // 设定值
                            Array.Copy(from, startAdr, read, 0, size);
                            property.SetValue(source, read);
                        }
                        else if (type == typeof(short))
                        {
                            // 实例化
                            byte[] read = new byte[2];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            short value = BitConverter.ToInt16(read.Reverse().ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(short[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                byte[] read = new byte[2];
                                // 类型变换
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                short value = BitConverter.ToInt16(read.Reverse().ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(ushort))
                        {
                            // 实例化
                            byte[] read = new byte[2];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            ushort value = BitConverter.ToUInt16(read.Reverse().ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(ushort[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                byte[] read = new byte[2];
                                // 类型变换
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                ushort value = BitConverter.ToUInt16(read.Reverse().ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(int))
                        {
                            // 实例化
                            byte[] read = new byte[4];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            int value = BitConverter.ToInt32(read.Reverse().ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(int[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                byte[] read = new byte[4];
                                // 类型变换
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                int value = BitConverter.ToInt32(read.Reverse().ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(uint))
                        {
                            // 实例化
                            byte[] read = new byte[4];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            uint value = BitConverter.ToUInt32(read.Reverse().ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(uint[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                byte[] read = new byte[4];
                                // 类型变换
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                uint value = BitConverter.ToUInt32(read.Reverse().ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(long))
                        {
                            // 实例化
                            byte[] read = new byte[8];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            long value = BitConverter.ToInt64(read.Reverse().ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(long[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                byte[] read = new byte[8];
                                // 类型变换
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                long value = BitConverter.ToInt64(read.Reverse().ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(ulong))
                        {
                            // 实例化
                            byte[] read = new byte[8];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            ulong value = BitConverter.ToUInt64(read.Reverse().ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(ulong[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                byte[] read = new byte[8];
                                // 类型变换
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                ulong value = BitConverter.ToUInt64(read.Reverse().ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(float))
                        {
                            // 实例化
                            byte[] read = new byte[4];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            float value = BitConverter.ToSingle(read.Reverse().ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(float[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                byte[] read = new byte[4];
                                // 类型变换
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                float value = BitConverter.ToSingle(read.Reverse().ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(double))
                        {
                            // 实例化
                            byte[] read = new byte[8];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            double value = BitConverter.ToDouble(read.Reverse().ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(double[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                byte[] read = new byte[8];
                                // 类型变换
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                double value = BitConverter.ToDouble(read.Reverse().ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(string))
                        {
                            // 获取字符串类型特性
                            CustomAttributeData? attirbute = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "S7StringAttribute");
                            // 单字节字符串的场合
                            if ((int)(attirbute?.ConstructorArguments[0].Value ?? 9) == 9)
                            {
                                // 获取长度
                                int length = (int)(attirbute?.ConstructorArguments[1].Value ?? 254);
                                // 实例化
                                byte[] write = new byte[length];
                                // 类型变换
                                Array.Copy(from, startAdr + 2, write, 0, length);
                                // 设定值
                                property.SetValue(source, System.Text.Encoding.ASCII.GetString(write, 0, length).TrimEnd('\0', ' '));
                            }
                        }
                    }
                    else if (type.IsArray)
                    {
                        // 获取数组长度
                        int length = ((Array)item).Length;
                        // 获取数组元素类型
                        Type elementType = type.GetElementType()!;
                        PropertyInfo wirteProperty = elementType.GetProperty("Value")!;

                        if (wirteProperty.PropertyType == typeof(bool))
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 读取值(每8个bool值作为1个byte)
                                byte read = from[startAdr + (i / 8)];
                                BitArray bitArray = new BitArray(new byte[] { read });
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定数组元素
                                wirteProperty.SetValue(element, bitArray[i % 8]);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                        else if (wirteProperty.PropertyType.IsArray)
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 读取值
                                byte[] read = (byte[])wirteProperty.GetValue(element)!;
                                Array.Copy(from, startAdr + i * read.Length, read, 0, read.Length);
                                // 设定属性值
                                wirteProperty.SetValue(element, read);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                        else
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 读取值
                                byte read = from[startAdr + i];
                                // 设定属性值
                                wirteProperty.SetValue(element, wirteProperty.PropertyType == typeof(sbyte) ? (sbyte)read : read);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                    }
                    // 非数组
                    else
                    {
                        // 获取Value属性
                        PropertyInfo valueProperty = type.GetProperty("Value")!;

                        if (valueProperty.PropertyType == typeof(bool))
                        {
                            // 分割偏移量
                            string[] bitOffset = $"{offset}".Split('.');
                            // 获取BOOL偏移量
                            int idx = bitOffset.Length > 1 ? int.Parse(bitOffset[1]) : 0;
                            // 类型变换
                            BitArray bitArray = new BitArray(new byte[] { from[startAdr] });
                            // 设定值
                            valueProperty.SetValue(item, bitArray[idx]);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            // 获取字节长度
                            byte[] write = (byte[])valueProperty.GetValue(item)!;
                            // 设定值
                            Array.Copy(from, startAdr, write, 0, write.Length);
                            valueProperty.SetValue(item, write);
                        }
                        // BYTE、CHAR、SINT、USINT
                        else
                        {
                            // 获取字节长度
                            int size = System.Runtime.InteropServices.Marshal.SizeOf(valueProperty.PropertyType);

                            if (size > 1)
                            {
                                // 实例化
                                byte[] write = new byte[size];
                                // 设定值
                                Array.Copy(from, startAdr, write, 0, size);
                                valueProperty.SetValue(item, write);
                            }
                            else
                            {
                                // 实例化
                                byte write = from[startAdr];
                                // 设定值
                                valueProperty.SetValue(item, valueProperty.PropertyType == typeof(sbyte) ? (sbyte)write : write);
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="source">源对象</param>
        /// <param name="segment">字节数组</param>
        public static void FromBytes(this object source, List<byte[]> segment)
        {
            // 分段索引
            int index = 0;

            if (!segment.Any()) return;

            if (source is List<PlcPoint> list)
            {
                // 偏移量
                float offset = 0;
                int skip = -1;

                foreach (PlcPoint point in list)
                {
                    // 字节数组
                    byte[] from = segment[index];

                    if (string.IsNullOrEmpty(point.Offset))
                    {
                        index++;
                        skip = -1;
                        continue;
                    }

                    if (point.Value == null)
                    {
                        if (point.Type.ToUpper() != "STRING")
                        {
                            // 重新实例化对象
                            point.Value = point.Length > 0 ?
                                Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"S7Helper.{point.Type}[]")!, point.Length)! :
                                Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"S7Helper.{point.Type}")!)!;
                        }
                        else
                        {
                            point.Value = new STRING { Size = point.Length ?? 255 };
                        }
                    }

                    object item = point.Value;
                    Type type = item.GetType();

                    // 起始地址
                    offset = float.Parse($"{point.Offset}");

                    if (skip < 0)
                    {
                        skip = (int)offset;
                    }

                    // 读取地址
                    int startAdr = (int)offset - skip;

                    // 数组
                    if (type.IsArray)
                    {
                        // 获取数组长度
                        int length = ((Array)item).Length;
                        // 获取数组元素类型
                        Type elementType = type.GetElementType()!;
                        PropertyInfo wirteProperty = elementType.GetProperty("Value")!;

                        if (wirteProperty.PropertyType == typeof(bool))
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 读取值(每8个bool值作为1个byte)
                                byte read = from[startAdr + (i / 8)];
                                BitArray bitArray = new BitArray(new byte[] { read });
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定数组元素
                                wirteProperty.SetValue(element, bitArray[i % 8]);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                        else if (wirteProperty.PropertyType.IsArray)
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 读取值
                                byte[] read = (byte[])wirteProperty.GetValue(element)!;
                                Array.Copy(from, startAdr + i * read.Length, read, 0, read.Length);
                                // 设定属性值
                                wirteProperty.SetValue(element, read);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                        else
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 读取值
                                byte read = from[startAdr + i];
                                // 设定属性值
                                wirteProperty.SetValue(element, wirteProperty.PropertyType == typeof(sbyte) ? (sbyte)read : read);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                    }
                    // 非数组
                    else
                    {
                        // 获取Value属性
                        PropertyInfo valueProperty = type.GetProperty("Value")!;

                        if (valueProperty.PropertyType == typeof(bool))
                        {
                            // 分割偏移量
                            string[] bitOffset = $"{offset}".Split('.');
                            // 获取BOOL偏移量
                            int idx = bitOffset.Length > 1 ? int.Parse(bitOffset[1]) : 0;
                            // 类型变换
                            BitArray bitArray = new BitArray(new byte[] { from[startAdr] });
                            // 设定值
                            valueProperty.SetValue(item, bitArray[idx]);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            // 获取字节长度
                            byte[] write = (byte[])valueProperty.GetValue(item)!;
                            // 设定值
                            Array.Copy(from, startAdr, write, 0, write.Length);
                            valueProperty.SetValue(item, write);
                        }
                        // BYTE、CHAR、SINT、USINT
                        else
                        {
                            // 获取字节长度
                            int size = System.Runtime.InteropServices.Marshal.SizeOf(valueProperty.PropertyType);

                            if (size > 1)
                            {
                                // 实例化
                                byte[] write = new byte[size];
                                // 设定值
                                Array.Copy(from, startAdr, write, 0, size);
                                valueProperty.SetValue(item, write);
                            }
                            else
                            {
                                // 实例化
                                byte write = from[startAdr];
                                // 设定值
                                valueProperty.SetValue(item, valueProperty.PropertyType == typeof(sbyte) ? (sbyte)write : write);
                            }
                        }
                    }
                }
            }
            else
            {
                // 获取类型
                Type sourceType = source.GetType();

                // 获取属性
                PropertyInfo[] properties = sourceType.GetProperties();

                // 偏移量
                float offset = 0;
                int skip = -1;

                for (int p = 0; p < properties.Length; p++)
                {
                    // 获取分段属性
                    PropertyInfo property = properties[p];
                    Attribute? attributeSegment = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == SegmentAttributeName);

                    // 分段 or 最终行
                    if (attributeSegment != null)
                    {
                        index++;
                        skip = -1;
                    }

                    // 字节数组
                    byte[] from = segment[index];

                    // 获取偏移量特性
                    Attribute? attributeOffset = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == OffsetAttributeName);

                    if (attributeOffset != null)
                    {
                        // 获取偏移量特性类型
                        Type typeOffset = attributeOffset.GetType();
                        // 起始地址
                        offset = float.Parse($"{typeOffset.GetProperty("Offset")?.GetValue(attributeOffset)}");

                        if (skip < 0)
                        {
                            skip = (int)offset;
                        }
                    }
                    else
                    {
                        continue;
                    }

                    // 读取地址
                    int startAdr = (int)offset - skip;

                    object item = property.GetValue(source)!;
                    Type type = item.GetType();

                    // 标准类型的场合
                    if (type.Namespace == "System")
                    {
                        if (type == typeof(bool))
                        {
                            // 分割偏移量
                            string[] bitOffset = $"{offset}".Split('.');
                            // 获取BOOL偏移量
                            int idx = bitOffset.Length > 1 ? int.Parse(bitOffset[1]) : 0;
                            // 类型变换
                            BitArray bitArray = new BitArray(new byte[] { from[startAdr] });
                            // 设定值
                            property.SetValue(source, bitArray[idx]);
                        }
                        else if (type == typeof(bool[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 类型变换(每8个bool值作为1个byte)
                                BitArray bitArray = new BitArray(new byte[] { from[startAdr + (i / 8)] });
                                // 设定数组元素值
                                ((Array)item).SetValue(bitArray[i % 8], i);
                            }
                        }
                        else if (type == typeof(sbyte))
                        {
                            property.SetValue(source, (sbyte)from[startAdr]);
                        }
                        else if (type == typeof(byte) || type == typeof(char))
                        {
                            property.SetValue(source, from[startAdr]);
                        }
                        else if (type == typeof(byte[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            // 实例化数组
                            byte[] read = new byte[size];
                            // 设定值
                            Array.Copy(from, startAdr, read, 0, size);
                            property.SetValue(source, read);
                        }
                        else if (type == typeof(sbyte[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            // 实例化数组
                            sbyte[] read = new sbyte[size];
                            // 设定值
                            Array.Copy(from, startAdr, read, 0, size);
                            property.SetValue(source, read);
                        }
                        else if (type == typeof(char[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            // 实例化数组
                            char[] read = new char[size];
                            // 设定值
                            Array.Copy(from, startAdr, read, 0, size);
                            property.SetValue(source, read);
                        }
                        else if (type == typeof(short))
                        {
                            // 实例化
                            byte[] read = new byte[2];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            short value = BitConverter.ToInt16(read.Reverse().ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(short[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                byte[] read = new byte[2];
                                // 类型变换
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                short value = BitConverter.ToInt16(read.Reverse().ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(ushort))
                        {
                            // 实例化
                            byte[] read = new byte[2];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            ushort value = BitConverter.ToUInt16(read.Reverse().ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(ushort[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                byte[] read = new byte[2];
                                // 类型变换
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                ushort value = BitConverter.ToUInt16(read.Reverse().ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(int))
                        {
                            // 实例化
                            byte[] read = new byte[4];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            int value = BitConverter.ToInt32(read.Reverse().ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(int[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                byte[] read = new byte[4];
                                // 类型变换
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                int value = BitConverter.ToInt32(read.Reverse().ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(uint))
                        {
                            // 实例化
                            byte[] read = new byte[4];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            uint value = BitConverter.ToUInt32(read.Reverse().ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(uint[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                byte[] read = new byte[4];
                                // 类型变换
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                uint value = BitConverter.ToUInt32(read.Reverse().ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(long))
                        {
                            // 实例化
                            byte[] read = new byte[8];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            long value = BitConverter.ToInt64(read.Reverse().ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(long[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                byte[] read = new byte[8];
                                // 类型变换
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                long value = BitConverter.ToInt64(read.Reverse().ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(ulong))
                        {
                            // 实例化
                            byte[] read = new byte[8];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            ulong value = BitConverter.ToUInt64(read.Reverse().ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(ulong[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                byte[] read = new byte[8];
                                // 类型变换
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                ulong value = BitConverter.ToUInt64(read.Reverse().ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(float))
                        {
                            // 实例化
                            byte[] read = new byte[4];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            float value = BitConverter.ToSingle(read.Reverse().ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(float[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                byte[] read = new byte[4];
                                // 类型变换
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                float value = BitConverter.ToSingle(read.Reverse().ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(double))
                        {
                            // 实例化
                            byte[] read = new byte[8];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            double value = BitConverter.ToDouble(read.Reverse().ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(double[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                byte[] read = new byte[8];
                                // 类型变换
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                double value = BitConverter.ToDouble(read.Reverse().ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(string))
                        {
                            // 获取字符串类型特性
                            CustomAttributeData? attirbute = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "S7StringAttribute");
                            // 单字节字符串的场合
                            if ((int)attirbute?.ConstructorArguments[0].Value! == 9)
                            {
                                // 获取长度
                                int length = (int)attirbute?.ConstructorArguments[1].Value!;
                                // 实例化
                                byte[] write = new byte[length];
                                // 类型变换
                                Array.Copy(from, startAdr + 2, write, 0, length);
                                // 设定值
                                property.SetValue(source, System.Text.Encoding.ASCII.GetString(write, 0, length).TrimEnd('\0', ' '));
                            }
                        }
                    }
                    else if (type.IsArray)
                    {
                        // 获取数组长度
                        int length = ((Array)item).Length;
                        // 获取数组元素类型
                        Type elementType = type.GetElementType()!;
                        PropertyInfo wirteProperty = elementType.GetProperty("Value")!;

                        if (wirteProperty.PropertyType == typeof(bool))
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 读取值(每8个bool值作为1个byte)
                                byte read = from[startAdr + (i / 8)];
                                BitArray bitArray = new BitArray(new byte[] { read });
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定数组元素
                                wirteProperty.SetValue(element, bitArray[i % 8]);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                        else if (wirteProperty.PropertyType.IsArray)
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 读取值
                                byte[] read = (byte[])wirteProperty.GetValue(element)!;
                                Array.Copy(from, startAdr + i * read.Length, read, 0, read.Length);
                                // 设定属性值
                                wirteProperty.SetValue(element, read);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                        else
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 读取值
                                byte read = from[startAdr + i];
                                // 设定属性值
                                wirteProperty.SetValue(element, wirteProperty.PropertyType == typeof(sbyte) ? (sbyte)read : read);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                    }
                    // 非数组
                    else
                    {
                        // 获取Value属性
                        PropertyInfo valueProperty = type.GetProperty("Value")!;

                        if (valueProperty.PropertyType == typeof(bool))
                        {
                            // 分割偏移量
                            string[] bitOffset = $"{offset}".Split('.');
                            // 获取BOOL偏移量
                            int idx = bitOffset.Length > 1 ? int.Parse(bitOffset[1]) : 0;
                            // 类型变换
                            BitArray bitArray = new BitArray(new byte[] { from[startAdr] });
                            // 设定值
                            valueProperty.SetValue(item, bitArray[idx]);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            // 获取字节长度
                            byte[] write = (byte[])valueProperty.GetValue(item)!;
                            // 设定值
                            Array.Copy(from, startAdr, write, 0, write.Length);
                            valueProperty.SetValue(item, write);
                        }
                        // BYTE、CHAR、SINT、USINT
                        else
                        {
                            // 获取字节长度
                            int size = System.Runtime.InteropServices.Marshal.SizeOf(valueProperty.PropertyType);

                            if (size > 1)
                            {
                                // 实例化
                                byte[] write = new byte[size];
                                // 设定值
                                Array.Copy(from, startAdr, write, 0, size);
                                valueProperty.SetValue(item, write);
                            }
                            else
                            {
                                // 实例化
                                byte write = from[startAdr];
                                // 设定值
                                valueProperty.SetValue(item, valueProperty.PropertyType == typeof(sbyte) ? (sbyte)write : write);
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="source">源对象</param>
        /// <returns>字节数组</returns>
        public static byte[] ToBytes(this object source)
        {
            byte[] result = new byte[source.GetByteLength() - source.GetStartByteAddress()];

            if (source is List<PlcPoint> list)
            {
                // 偏移量
                float offset = 0;
                int skip = -1;

                foreach (PlcPoint point in list)
                {
                    if (string.IsNullOrEmpty(point.Offset))
                    {
                        continue;
                    }

                    object item;

                    if (point.Value != null)
                    {
                        item = point.Value;
                    }
                    else if (point.Type.ToUpper() != "STRING")
                    {
                        // 重新实例化对象
                        item = point.Length > 0 ?
                            Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"S7Helper.{point.Type}[]")!, point.Length)! :
                            Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"S7Helper.{point.Type}")!)!;
                    }
                    else
                    {
                        item = new STRING { Size = point.Length ?? 255 };
                    }

                    Type type = item.GetType();

                    // 起始地址
                    offset = float.Parse($"{point.Offset}");

                    if (skip < 0)
                    {
                        skip = (int)offset;
                    }

                    // 起始地址
                    int startAdr = (int)offset - skip;

                    if (type.IsArray)
                    {
                        // 获取数组长度
                        int length = ((Array)item).Length;
                        // 获取数组元素类型
                        Type elementType = type.GetElementType()!;
                        PropertyInfo valueProperty = elementType.GetProperty("Value")!;

                        if (valueProperty.PropertyType == typeof(bool))
                        {
                            // 分割偏移量
                            string[] bitOffset = $"{offset}".Split('.');
                            // 获取BOOL偏移量
                            int idx = bitOffset.Length > 1 ? int.Parse(bitOffset[1]) : 0;
                            // 读取BOOL值(每8个bool值作为1个byte)
                            bool[] read = new bool[(length / 8 + 1) * 8];
                            for (int i = 0; i < length; i++)
                            {
                                read[i] = (bool)valueProperty.GetValue(((Array)item).GetValue(i) ?? Activator.CreateInstance(elementType)!)!;
                            }
                            // 将BOOL转为二进制字符串
                            string bin = string.Concat(read.Select(b => b ? '1' : '0').Reverse());
                            // 转为字节数组
                            byte[] write = Enumerable.Range(0, (bin.Length + 7) / 8).Select(i => Convert.ToByte(bin.Substring(i * 8, Math.Min(8, bin.Length - i * 8)).PadLeft(8, '0'), 2)).ToArray();
                            // 设定值
                            Array.Copy(write, 0, result, startAdr, write.Length);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            for (int i = 0; i < length; i++)
                            {
                                byte[] write = (byte[])valueProperty.GetValue(((Array)item).GetValue(i) ?? Activator.CreateInstance(elementType)!)!;
                                Array.Copy(write, 0, result, startAdr, write.Length);
                                startAdr += write.Length;
                            }
                        }
                        else if (valueProperty.PropertyType == typeof(sbyte))
                        {
                            byte[] write = new byte[length];
                            for (int i = 0; i < length; i++)
                            {
                                write[i] = (byte)(sbyte)valueProperty.GetValue(((Array)item).GetValue(i) ?? Activator.CreateInstance(elementType)!)!;
                            }
                            Array.Copy(write, 0, result, startAdr, write.Length);
                        }
                        else if (valueProperty.PropertyType == typeof(byte))
                        {
                            byte[] write = new byte[length];
                            for (int i = 0; i < length; i++)
                            {
                                write[i] = (byte)valueProperty.GetValue(((Array)item).GetValue(i) ?? Activator.CreateInstance(elementType)!)!;
                            }
                            Array.Copy(write, 0, result, startAdr, write.Length);
                        }
                    }
                    else
                    {
                        PropertyInfo valueProperty = type.GetProperty("Value")!;

                        if (valueProperty.PropertyType == typeof(bool))
                        {
                            // 分割偏移量
                            string[] bitOffset = $"{offset}".Split('.');
                            // 获取BOOL偏移量
                            int idx = bitOffset.Length > 1 ? int.Parse(bitOffset[1]) : 0;
                            // 读取字节值
                            byte read = result[startAdr];
                            // 将字节转为二进制字符串(每8个bool值作为1个byte)
                            char[] write = Convert.ToString(read, 2).PadLeft(8, '0').Select(b => b).Reverse().ToArray();
                            write[idx] = (bool)valueProperty.GetValue(item)! ? '1' : '0';
                            // 转为字节数组
                            result[startAdr] = Convert.ToByte(string.Concat(write.Reverse()), 2);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            byte[] write = (byte[])valueProperty.GetValue(item)!;
                            Array.Copy(write, 0, result, startAdr, write.Length);
                        }
                        else
                        {
                            result[startAdr] = valueProperty.PropertyType == typeof(sbyte) ?
                                (byte)(sbyte)valueProperty.GetValue(item)! :
                                (byte)valueProperty.GetValue(item)!;
                        }
                    }
                }
            }
            else
            {
                // 获取类型
                Type sourceType = source.GetType();

                // 偏移量
                float offset = 0;
                int skip = -1;

                // 获取属性
                PropertyInfo[] propertyInfo = sourceType.GetProperties();

                foreach (PropertyInfo property in propertyInfo)
                {
                    object item = property.GetValue(source)!;
                    Type type = item.GetType();

                    // 获取偏移量特性
                    Attribute? attributeOffset = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == OffsetAttributeName);

                    if (attributeOffset != null)
                    {
                        // 获取偏移量特性类型
                        Type typeOffset = attributeOffset.GetType();
                        // 起始地址
                        offset = float.Parse($"{typeOffset.GetProperty("Offset")?.GetValue(attributeOffset)}");

                        if (skip < 0)
                        {
                            skip = (int)offset;
                        }
                    }
                    else
                    {
                        continue;
                    }

                    // 起始地址
                    int startAdr = (int)offset - skip;

                    if (type.Namespace == "System")
                    {
                        if (type.IsArray)
                        {
                            // 获取数组长度
                            int length = ((Array)item).Length;
                            // 获取数组元素类型
                            Type elementType = type.GetElementType()!;

                            if (elementType == typeof(bool))
                            {
                                // 读取BOOL值(每8个bool值作为1个byte)
                                bool[] read = new bool[(length / 8 + 1) * 8];
                                for (int i = 0; i < length; i++)
                                {
                                    read[i] = (bool)((Array)item).GetValue(i)!;
                                }
                                // 将BOOL转为二进制字符串
                                string bin = string.Concat(read.Select(b => b ? '1' : '0').Reverse());
                                // 转为字节数组
                                byte[] write = Enumerable.Range(0, (bin.Length + 7) / 8).Select(i => Convert.ToByte(bin.Substring(i * 8, Math.Min(8, bin.Length - i * 8)).PadLeft(8, '0'), 2)).ToArray();
                                // 设定值
                                Array.Copy(write, 0, result, startAdr, write.Length);
                            }
                            else if (elementType == typeof(sbyte))
                            {
                                Array.Copy((sbyte[])item, 0, result, startAdr, ((sbyte[])item).Length);
                            }
                            else if (elementType == typeof(byte))
                            {
                                Array.Copy((byte[])item, 0, result, startAdr, ((byte[])item).Length);
                            }
                            else if (elementType == typeof(char))
                            {
                                Array.Copy(((char[])item).Select(c => (byte)c).ToArray(), 0, result, startAdr, ((char[])item).Length);
                            }
                            else if (elementType == typeof(short))
                            {
                                // 转为字节数组
                                byte[][] bytes = ((short[])item).Select(x => BitConverter.GetBytes(x).Reverse().ToArray()).ToArray();

                                for (int i = 0; i < length; i++)
                                {
                                    // 设定值
                                    Array.Copy(bytes[i], 0, result, startAdr, bytes[i].Length);
                                    // 更新数组偏移量
                                    startAdr += bytes[i].Length;
                                }
                            }
                            else if (elementType == typeof(int))
                            {
                                // 转为字节数组
                                byte[][] bytes = ((int[])item).Select(x => BitConverter.GetBytes(x).Reverse().ToArray()).ToArray();

                                for (int i = 0; i < length; i++)
                                {
                                    // 设定值
                                    Array.Copy(bytes[i], 0, result, startAdr, bytes[i].Length);
                                    // 更新数组偏移量
                                    startAdr += bytes[i].Length;
                                }
                            }
                            else if (elementType == typeof(long))
                            {
                                // 转为字节数组
                                byte[][] bytes = ((long[])item).Select(x => BitConverter.GetBytes(x).Reverse().ToArray()).ToArray();

                                for (int i = 0; i < length; i++)
                                {
                                    // 设定值
                                    Array.Copy(bytes[i], 0, result, startAdr, bytes[i].Length);
                                    // 更新数组偏移量
                                    startAdr += bytes[i].Length;
                                }
                            }
                            else if (elementType == typeof(ushort))
                            {
                                // 转为字节数组
                                byte[][] bytes = ((ushort[])item).Select(x => BitConverter.GetBytes(x).Reverse().ToArray()).ToArray();

                                for (int i = 0; i < length; i++)
                                {
                                    // 设定值
                                    Array.Copy(bytes[i], 0, result, startAdr, bytes[i].Length);
                                    // 更新数组偏移量
                                    startAdr += bytes[i].Length;
                                }
                            }
                            else if (elementType == typeof(uint))
                            {
                                // 转为字节数组
                                byte[][] bytes = ((uint[])item).Select(x => BitConverter.GetBytes(x).Reverse().ToArray()).ToArray();

                                for (int i = 0; i < length; i++)
                                {
                                    // 设定值
                                    Array.Copy(bytes[i], 0, result, startAdr, bytes[i].Length);
                                    // 更新数组偏移量
                                    startAdr += bytes[i].Length;
                                }
                            }
                            else if (elementType == typeof(ulong))
                            {
                                // 转为字节数组
                                byte[][] bytes = ((ulong[])item).Select(x => BitConverter.GetBytes(x).Reverse().ToArray()).ToArray();

                                for (int i = 0; i < length; i++)
                                {
                                    // 设定值
                                    Array.Copy(bytes[i], 0, result, startAdr, bytes[i].Length);
                                    // 更新数组偏移量
                                    startAdr += bytes[i].Length;
                                }
                            }
                            else if (elementType == typeof(float))
                            {
                                // 转为字节数组
                                byte[][] bytes = ((float[])item).Select(x => BitConverter.GetBytes(x).Reverse().ToArray()).ToArray();

                                for (int i = 0; i < length; i++)
                                {
                                    // 设定值
                                    Array.Copy(bytes[i], 0, result, startAdr, bytes[i].Length);
                                    // 更新数组偏移量
                                    startAdr += bytes[i].Length;
                                }
                            }
                            else if (elementType == typeof(double))
                            {
                                // 转为字节数组
                                byte[][] bytes = ((double[])item).Select(x => BitConverter.GetBytes(x).Reverse().ToArray()).ToArray();

                                for (int i = 0; i < length; i++)
                                {
                                    // 设定值
                                    Array.Copy(bytes[i], 0, result, startAdr, bytes[i].Length);
                                    // 更新数组偏移量
                                    startAdr += bytes[i].Length;
                                }
                            }
                        }
                        else if (type == typeof(bool))
                        {
                            // 分割偏移量
                            string[] bitOffset = $"{offset}".Split('.');
                            // 获取BOOL偏移量
                            int idx = bitOffset.Length > 1 ? int.Parse(bitOffset[1]) : 0;
                            // 读取字节值
                            byte read = result[startAdr];
                            // 将字节转为二进制字符串(每8个bool值作为1个byte)
                            char[] write = Convert.ToString(read, 2).PadLeft(8, '0').Select(b => b).Reverse().ToArray();
                            write[idx] = (bool)item! ? '1' : '0';
                            // 转为字节数组
                            result[startAdr] = Convert.ToByte(string.Concat(write.Reverse()), 2);
                        }
                        else if (type == typeof(string))
                        {
                            // 获取字符串类型特性
                            CustomAttributeData? attirbute = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "S7StringAttribute");
                            // 单字节字符串的场合
                            if ((int)(attirbute?.ConstructorArguments[0].Value ?? 9) == 9)
                            {
                                // 获取长度
                                int length = (int)(attirbute?.ConstructorArguments[1].Value ?? 254);
                                // 总长度
                                result[startAdr] = (byte)length;
                                // 有效长度
                                result[startAdr + 1] = (byte)$"{item}".Length;
                                // 设定值
                                Array.Copy(System.Text.Encoding.ASCII.GetBytes($"{item}"), 0, result, startAdr + 2, result[startAdr + 1]);
                            }
                        }
                        else if (type == typeof(sbyte))
                        {
                            result[startAdr] = (byte)(sbyte)item!;
                        }
                        else if (type == typeof(byte))
                        {
                            result[startAdr] = (byte)item!;
                        }
                        else if (type == typeof(char))
                        {
                            result[startAdr] = (byte)(char)item!;
                        }
                        else if (type == typeof(short))
                        {
                            byte[] bytes = BitConverter.GetBytes((short)item).Reverse().ToArray();
                            Array.Copy(bytes, 0, result, startAdr, bytes.Length);
                        }
                        else if (type == typeof(int))
                        {
                            byte[] bytes = BitConverter.GetBytes((int)item).Reverse().ToArray();
                            Array.Copy(bytes, 0, result, startAdr, bytes.Length);
                        }
                        else if (type == typeof(long))
                        {
                            byte[] bytes = BitConverter.GetBytes((long)item).Reverse().ToArray();
                            Array.Copy(bytes, 0, result, startAdr, bytes.Length);
                        }
                        else if (type == typeof(ushort))
                        {
                            byte[] bytes = BitConverter.GetBytes((ushort)item).Reverse().ToArray();
                            Array.Copy(bytes, 0, result, startAdr, bytes.Length);
                        }
                        else if (type == typeof(uint))
                        {
                            byte[] bytes = BitConverter.GetBytes((uint)item).Reverse().ToArray();
                            Array.Copy(bytes, 0, result, startAdr, bytes.Length);
                        }
                        else if (type == typeof(ulong))
                        {
                            byte[] bytes = BitConverter.GetBytes((ulong)item).Reverse().ToArray();
                            Array.Copy(bytes, 0, result, startAdr, bytes.Length);
                        }
                        else if (type == typeof(float))
                        {
                            byte[] bytes = BitConverter.GetBytes((float)item).Reverse().ToArray();
                            Array.Copy(bytes, 0, result, startAdr, bytes.Length);
                        }
                        else if (type == typeof(double))
                        {
                            byte[] bytes = BitConverter.GetBytes((double)item).Reverse().ToArray();
                            Array.Copy(bytes, 0, result, startAdr, bytes.Length);
                        }
                    }
                    else if (type.IsArray)
                    {
                        // 获取数组长度
                        int length = ((Array)item).Length;
                        // 获取数组元素类型
                        Type elementType = type.GetElementType()!;
                        PropertyInfo valueProperty = elementType.GetProperty("Value")!;

                        if (valueProperty.PropertyType == typeof(bool))
                        {
                            // 分割偏移量
                            string[] bitOffset = $"{offset}".Split('.');
                            // 获取BOOL偏移量
                            int idx = bitOffset.Length > 1 ? int.Parse(bitOffset[1]) : 0;
                            // 读取BOOL值(每8个bool值作为1个byte)
                            bool[] read = new bool[(length / 8 + 1) * 8];
                            for (int i = 0; i < length; i++)
                            {
                                read[i] = (bool)valueProperty.GetValue(((Array)item).GetValue(i))!;
                            }
                            // 将BOOL转为二进制字符串
                            string bin = string.Concat(read.Select(b => b ? '1' : '0').Reverse());
                            // 转为字节数组
                            byte[] write = Enumerable.Range(0, (bin.Length + 7) / 8).Select(i => Convert.ToByte(bin.Substring(i * 8, Math.Min(8, bin.Length - i * 8)).PadLeft(8, '0'), 2)).ToArray();
                            // 设定值
                            Array.Copy(write, 0, result, startAdr, write.Length);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            for (int i = 0; i < length; i++)
                            {
                                byte[] write = (byte[])valueProperty.GetValue(((Array)item).GetValue(i))!;
                                Array.Copy(write, 0, result, startAdr, write.Length);
                                startAdr += write.Length;
                            }
                        }
                        else if (valueProperty.PropertyType == typeof(sbyte))
                        {
                            byte[] write = new byte[length];
                            for (int i = 0; i < length; i++)
                            {
                                write[i] = (byte)(sbyte)valueProperty.GetValue(((Array)item).GetValue(i))!;
                            }
                            Array.Copy(write, 0, result, startAdr, write.Length);
                        }
                        else if (valueProperty.PropertyType == typeof(byte))
                        {
                            byte[] write = new byte[length];
                            for (int i = 0; i < length; i++)
                            {
                                write[i] = (byte)valueProperty.GetValue(((Array)item).GetValue(i))!;
                            }
                            Array.Copy(write, 0, result, startAdr, write.Length);
                        }
                    }
                    else
                    {
                        PropertyInfo valueProperty = type.GetProperty("Value")!;

                        if (valueProperty.PropertyType == typeof(bool))
                        {
                            // 分割偏移量
                            string[] bitOffset = $"{offset}".Split('.');
                            // 获取BOOL偏移量
                            int idx = bitOffset.Length > 1 ? int.Parse(bitOffset[1]) : 0;
                            // 读取字节值
                            byte read = result[startAdr];
                            // 将字节转为二进制字符串(每8个bool值作为1个byte)
                            char[] write = Convert.ToString(read, 2).PadLeft(8, '0').Select(b => b).Reverse().ToArray();
                            write[idx] = (bool)valueProperty.GetValue(item)! ? '1' : '0';
                            // 转为字节数组
                            result[startAdr] = Convert.ToByte(string.Concat(write.Reverse()), 2);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            byte[] write = (byte[])valueProperty.GetValue(item)!;
                            Array.Copy(write, 0, result, startAdr, write.Length);
                        }
                        else
                        {
                            result[startAdr] = valueProperty.PropertyType == typeof(sbyte) ?
                                (byte)(sbyte)valueProperty.GetValue(item)! :
                                (byte)valueProperty.GetValue(item)!;
                        }
                    }
                }
            }
            return result;
        }

        /// <summary>
        /// 获取起始地址
        /// </summary>
        /// <param name="sender">对象</param>
        /// <returns>起始地址</returns>
        public static int GetStartByteAddress(this object sender)
        {
            string startByteAdr = "0";

            if (sender is List<PlcPoint> list)
            {
                startByteAdr = list.FirstOrDefault(p => !string.IsNullOrEmpty(p.Offset))?.Offset ?? startByteAdr;
            }
            else if (sender is PlcPoint point)
            {
                startByteAdr = point.Offset;
            }
            else
            {
                // 获取属性
                PropertyInfo? property = sender.GetType().GetProperties().FirstOrDefault();

                if (property != null)
                {
                    // 获取偏移量特性
                    Attribute? attributeOffset = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == OffsetAttributeName);

                    if (attributeOffset != null)
                    {
                        // 获取偏移量特性类型
                        Type typeOffset = attributeOffset.GetType();
                        // 起始地址
                        startByteAdr = $"{typeOffset.GetProperty("Offset")?.GetValue(attributeOffset)}";
                    }
                }
            }

            return int.Parse(startByteAdr.Split('.')[0]);
        }

        /// <summary>
        /// 获取分段地址
        /// </summary>
        /// <param name="sender">对象</param>
        /// <returns>地址段<存储区域, 起始地址, 长度></returns>
        public static List<(DataType, int, int)> GetSegment(this object sender, DataType area = DataType.DataBlock)
        {
            List<(DataType, int, int)> segment = new List<(DataType, int, int)>();

            if (sender is List<PlcPoint> list)
            {
                if (list.Any())
                {
                    // 开始地址
                    int start = int.Parse((list[0].Offset ?? "0").Split('.')[0]);

                    for (int i = 1; i < list.Count; i++)
                    {
                        // 分段 or 最终行
                        if (string.IsNullOrEmpty(list[i].Offset) || (i + 1) >= list.Count)
                        {
                            // 长度
                            int length = 0;

                            // 最终项
                            PlcPoint point = (i + 1) >= list.Count ? list[i] : list[i - 1];

                            object source = Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"S7Helper.{point.Type}")!)!;
                            PropertyInfo property = source.GetType().GetProperty("Value")!;

                            // 数组
                            if (point.Type.ToUpper() != "STRING" && point.Length > 0)
                            {
                                int count = point.Length ?? 1;
                                length = property.PropertyType.IsArray ? ((byte[])property.GetValue(source)!).Length * count :
                                         property.PropertyType == typeof(bool) ? length = count / 8 + 1 :
                                         count;
                            }
                            // 非数组
                            else
                            {
                                length = property.PropertyType.IsArray ? ((byte[])property.GetValue(source)!).Length : 1;
                            }
                            length += (int)float.Parse(point.Offset);

                            // 添加地址段
                            segment.Add((area, start, length - start));
                            start = (i + 1) >= list.Count ? 0 : int.Parse((list[i + 1].Offset ?? "0").Split('.')[0]);
                        }
                    }
                }
            }
            else
            {
                // 获取属性
                PropertyInfo[] properties = sender.GetType().GetProperties();

                // 开始地址
                PropertyInfo? property = properties[0];
                string startByteAdr = "0";
                // 长度
                int length = 0;

                // 获取偏移量特性
                Attribute? attributeOffset = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == OffsetAttributeName);
                if (attributeOffset != null)
                {
                    // 获取偏移量
                    startByteAdr = $"{attributeOffset.GetType().GetProperty("Offset")?.GetValue(attributeOffset)}";
                }

                for (int i = 0; i < properties.Length; i++)
                {
                    // 获取分段属性
                    property = properties[i];
                    Attribute? attributeSegment = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == SegmentAttributeName);

                    // 分段 or 最终行
                    if (attributeSegment != null || (i + 1) >= properties.Length)
                    {
                        // 前回项目
                        PropertyInfo lastProperty = (i + 1) >= properties.Length ? property : properties[i - 1];
                        object source = lastProperty.GetValue(sender)!;
                        Type typeSource = source.GetType();
                        // 前回项目地址
                        attributeOffset = lastProperty.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == OffsetAttributeName)!;
                        string lastAddress = $"{attributeOffset.GetType().GetProperty("Offset")?.GetValue(attributeOffset)}";
                        int lastStart = int.Parse(lastAddress.Split('.')[0]);

                        if (typeSource.Namespace == "S7Helper")
                        {
                            if (typeSource.IsArray)
                            {
                                // 数组件数
                                int count = ((Array)source).Length;
                                // 获取值属性
                                property = typeSource.GetElementType()!.GetProperty("Value")!;

                                length = property.PropertyType.IsArray ? ((byte[])property.GetValue(((Array)source).GetValue(0))!).Length * count :
                                         property.PropertyType == typeof(bool) ? length = count / 8 + 1 :
                                         length = count;
                            }
                            else
                            {
                                property = typeSource.GetProperty("Value")!;
                                length = property.PropertyType.IsArray ? ((byte[])property.GetValue(source)!).Length : 1;
                            }
                        }
                        else if (typeSource.Namespace == "System")
                        {
                            if (typeSource == typeof(bool) || typeSource == typeof(sbyte) || typeSource == typeof(byte) || typeSource == typeof(char))
                            {
                                length = 1;
                            }
                            else if (typeSource == typeof(short) || typeSource == typeof(ushort))
                            {
                                length = 2;
                            }
                            else if (typeSource == typeof(int) || typeSource == typeof(uint) || typeSource == typeof(float))
                            {
                                length = 4;
                            }
                            else if (typeSource == typeof(long) || typeSource == typeof(ulong) || typeSource == typeof(double))
                            {
                                length = 8;
                            }
                            else if (typeSource == typeof(bool[]))
                            {
                                length = ((Array)source).Length / 8 + 1;
                            }
                            else if (typeSource == typeof(sbyte[]) || typeSource == typeof(byte) || typeSource == typeof(char))
                            {
                                length = ((Array)source).Length;
                            }
                            else if (typeSource == typeof(short[]) || typeSource == typeof(ushort))
                            {
                                length = ((Array)source).Length * 2;
                            }
                            else if (typeSource == typeof(int[]) || typeSource == typeof(uint[]) || typeSource == typeof(float[]))
                            {
                                length = ((Array)source).Length * 4;
                            }
                            else if (typeSource == typeof(long[]) || typeSource == typeof(ulong[]) || typeSource == typeof(double[]))
                            {
                                length = ((Array)source).Length * 8;
                            }
                        }
                        else
                        {
                            if (source is Array array)
                            {
                                // 获取类型
                                Type? type = Assembly.GetExecutingAssembly().GetType($"S7Helper.{typeSource.Name}".TrimEnd('[', ']'));

                                if (type != null)
                                {
                                    // 实例化数组元素
                                    object element = Activator.CreateInstance(type)!;
                                    object bytes = type.GetProperty("Value")!.GetValue(element)!;
                                    if (bytes is Array byteArray)
                                    {
                                        // 计算长度
                                        length = byteArray.Length * array.Length;
                                    }
                                    else if (bytes is bool)
                                    {
                                        // 计算长度
                                        length = array.Length / 8 + 1;
                                    }
                                    else
                                    {
                                        // 计算长度
                                        length = System.Runtime.InteropServices.Marshal.SizeOf(bytes) * array.Length;
                                    }
                                }
                                else
                                {
                                    type = source.GetType().GetElementType();
                                    // 实例化数组元素
                                    object element = Activator.CreateInstance(type!)!;

                                    if (element is bool)
                                    {
                                        // 计算长度
                                        length = array.Length / 8 + 1;
                                    }
                                    else
                                    {
                                        // 计算长度
                                        length = System.Runtime.InteropServices.Marshal.SizeOf(element) * array.Length;
                                    }
                                }
                            }
                            else if (source is bool || property.PropertyType.Name == "BOOL")
                            {
                                // 计算长度
                                length = 1;
                            }
                            else
                            {
                                PropertyInfo? propertyValue = property.PropertyType.GetProperty("Value");

                                if (propertyValue == null)
                                {
                                    // 计算长度
                                    length = System.Runtime.InteropServices.Marshal.SizeOf(typeSource);
                                }
                                else if (propertyValue.PropertyType.IsArray)
                                {
                                    byte[] bytes = (byte[])propertyValue.GetValue(source)!;
                                    // 计算长度
                                    length = bytes.Length;
                                }
                                else
                                {
                                    // 计算长度
                                    length = System.Runtime.InteropServices.Marshal.SizeOf(propertyValue.PropertyType);
                                }
                            }
                        }

                        // 添加地址段
                        int start = int.Parse(startByteAdr.Split('.')[0]);
                        segment.Add((area, start, length + lastStart - start));

                        if (i + 1 < properties.Length)
                        {
                            // 起始地址
                            attributeOffset = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == OffsetAttributeName)!;
                            startByteAdr = $"{attributeOffset.GetType().GetProperty("Offset")?.GetValue(attributeOffset)}";
                        }
                    }
                }
            }

            return segment;
        }

        /// <summary>
        /// 获取字节长度
        /// </summary>
        /// <param name="source">对象</param>
        /// <returns>字节长度</returns>
        public static int GetByteLength(this object source)
        {
            int length = 0;

            if (source is List<PlcPoint> list)
            {
                // 获取最后一个有效属性
                PlcPoint point = list.LastOrDefault(p => !string.IsNullOrEmpty(p.Offset))!;

                // 重新实例化对象
                //source = point.Type.ToUpper() != "STRING" && point.Length > 0 ?
                //            Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"S7Helper.{point.Type}[]")!, point.Length)! :
                //            Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"S7Helper.{point.Type}")!)!;

                //Type typeSource = source.GetType();

                //if (typeSource.IsArray)
                //{
                //    // 数组件数
                //    int count = ((Array)source).Length;
                //    // 获取值属性
                //    PropertyInfo property = typeSource.GetElementType()!.GetProperty("Value")!;

                //    length = property.PropertyType.IsArray ? ((byte[])property.GetValue(((Array)source).GetValue(0))!).Length * count :
                //             property.PropertyType == typeof(bool) ? length = count / 8 + 1 :
                //             count;
                //}
                //else
                //{
                //    PropertyInfo property = typeSource.GetProperty("Value")!;
                //    length = property.PropertyType.IsArray ? ((byte[])property.GetValue(source)!).Length : 1;
                //}

                //length += (int)float.Parse(point.Offset);

                source = Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"S7Helper.{point.Type}")!)!;

                PropertyInfo property = source.GetType().GetProperty("Value")!;

                // 数组
                if (point.Type.ToUpper() != "STRING" && point.Length > 0)
                {
                    int count = point.Length ?? 1;
                    length = property.PropertyType.IsArray ? ((byte[])property.GetValue(source)!).Length * count :
                             property.PropertyType == typeof(bool) ? count / 8 + 1 :
                             count;
                }
                // 非数组
                else
                {
                    length = property.PropertyType.IsArray ? ((byte[])property.GetValue(source)!).Length : 1;
                }
                length += (int)float.Parse(point.Offset);
            }
            else if (source is PlcPoint point)
            {
                // 重新实例化对象
                source = Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"S7Helper.{point.Type}{((point.Type.ToUpper() != "STRING" && point.Length > 0) ? "[]" : "")}")!)!;

                Type typeSource = source.GetType();

                if (typeSource.IsArray)
                {
                    // 数组件数
                    int count = ((Array)source).Length;
                    // 获取值属性
                    PropertyInfo property = typeSource.GetElementType()!.GetProperty("Value")!;

                    length = property.PropertyType.IsArray ? ((byte[])property.GetValue(((Array)source).GetValue(0))!).Length * count :
                             property.PropertyType == typeof(bool) ? count / 8 + 1 :
                             count;
                }
                else
                {
                    PropertyInfo property = typeSource.GetProperty("Value")!;
                    length = property.PropertyType.IsArray ? ((byte[])property.GetValue(source)!).Length : 1;
                }
            }
            else
            {
                Type typeSource = source.GetType();

                if (typeSource.Namespace == "S7Helper")
                {
                    if (typeSource.IsArray)
                    {
                        // 数组件数
                        int count = ((Array)source).Length;
                        // 获取值属性
                        PropertyInfo property = typeSource.GetElementType()!.GetProperty("Value")!;

                        length = property.PropertyType.IsArray ? ((byte[])property.GetValue(((Array)source).GetValue(0))!).Length * count :
                                 property.PropertyType == typeof(bool) ? count / 8 + 1 : count;
                    }
                    else
                    {
                        PropertyInfo property = typeSource.GetProperty("Value")!;
                        length = property.PropertyType.IsArray ? ((byte[])property.GetValue(source)!).Length : 1;
                    }
                }
                else if (typeSource.Namespace == "System")
                {
                    if (typeSource == typeof(bool) || typeSource == typeof(sbyte) || typeSource == typeof(byte) || typeSource == typeof(char))
                    {
                        length = 1;
                    }
                    else if (typeSource == typeof(short) || typeSource == typeof(ushort))
                    {
                        length = 2;
                    }
                    else if (typeSource == typeof(int) || typeSource == typeof(uint) || typeSource == typeof(float))
                    {
                        length = 4;
                    }
                    else if (typeSource == typeof(long) || typeSource == typeof(ulong) || typeSource == typeof(double))
                    {
                        length = 8;
                    }
                    else if (typeSource == typeof(bool[]))
                    {
                        length = ((Array)source).Length / 8 + 1;
                    }
                    else if (typeSource == typeof(sbyte[]) || typeSource == typeof(byte) || typeSource == typeof(char))
                    {
                        length = ((Array)source).Length;
                    }
                    else if (typeSource == typeof(short[]) || typeSource == typeof(ushort))
                    {
                        length = ((Array)source).Length * 2;
                    }
                    else if (typeSource == typeof(int[]) || typeSource == typeof(uint[]) || typeSource == typeof(float[]))
                    {
                        length = ((Array)source).Length * 4;
                    }
                    else if (typeSource == typeof(long[]) || typeSource == typeof(ulong[]) || typeSource == typeof(double[]))
                    {
                        length = ((Array)source).Length * 8;
                    }
                }
                else
                {
                    // 获取属性
                    PropertyInfo? property = source.GetType().GetProperties().LastOrDefault();
                    string startByteAdr = "0";

                    if (property != null)
                    {
                        // 获取偏移量特性
                        Attribute? attributeOffset = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == OffsetAttributeName);

                        if (attributeOffset != null)
                        {
                            // 获取偏移量特性类型
                            Type typeOffset = attributeOffset.GetType();
                            // 起始地址
                            startByteAdr = $"{typeOffset.GetProperty("Offset")?.GetValue(attributeOffset)}";
                        }

                        // 获取值
                        object value = property.GetValue(source)!;
                        if (value is Array array)
                        {
                            // 获取类型
                            Type? type = Assembly.GetExecutingAssembly().GetType($"S7Helper.{property.PropertyType.Name}".TrimEnd('[', ']'));

                            if (type != null)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(type)!;
                                object bytes = type.GetProperty("Value")!.GetValue(element)!;
                                if (bytes is Array byteArray)
                                {
                                    // 计算长度
                                    length = byteArray.Length * array.Length;
                                }
                                else if (bytes is bool)
                                {
                                    // 计算长度
                                    length = array.Length / 8 + 1;
                                }
                                else
                                {
                                    // 计算长度
                                    length = System.Runtime.InteropServices.Marshal.SizeOf(bytes) * array.Length;
                                }
                            }
                            else
                            {
                                type = value.GetType().GetElementType();
                                // 实例化数组元素
                                object element = Activator.CreateInstance(type!)!;

                                if (element is bool)
                                {
                                    // 计算长度
                                    length = array.Length / 8 + 1;
                                }
                                else
                                {
                                    // 计算长度
                                    length = System.Runtime.InteropServices.Marshal.SizeOf(element) * array.Length;
                                }
                            }

                            length += int.Parse(startByteAdr.Split('.')[0]);
                        }
                        else if (value is bool || property.PropertyType.Name == "BOOL")
                        {
                            // 计算长度
                            length = int.Parse(startByteAdr.Split('.')[0]) + 1;
                        }
                        else
                        {
                            PropertyInfo? propertyValue = property.PropertyType.GetProperty("Value");

                            if (propertyValue == null)
                            {
                                // 计算长度
                                length = System.Runtime.InteropServices.Marshal.SizeOf(value.GetType()) + int.Parse(startByteAdr.Split('.')[0]);
                            }
                            else if (propertyValue.PropertyType.IsArray)
                            {
                                byte[] bytes = (byte[])propertyValue.GetValue(value)!;
                                // 计算长度
                                length = bytes.Length + int.Parse(startByteAdr.Split('.')[0]);
                            }
                            else
                            {
                                // 计算长度
                                length = System.Runtime.InteropServices.Marshal.SizeOf(propertyValue.PropertyType) + int.Parse(startByteAdr.Split('.')[0]);
                            }
                        }
                    }
                }
            }
            return length;
        }

        /// <summary>
        /// 补充实例化对象
        /// </summary>
        /// <param name="source">对象</param>
        public static object SupplyInstance(object source)
        {
            foreach (PropertyInfo property in source.GetType().GetProperties())
            {
                object item = property.GetValue(source)!;

                if (property.PropertyType.IsArray)
                {
                    Array array = (Array)item;

                    for (int i = 0; i < array.Length; i++)
                    {
                        if (array.GetValue(i) == null)
                        {
                            Type type = property.PropertyType.GetElementType()!;
                            array.SetValue(Activator.CreateInstance(type), i);
                        }
                    }
                }
            }

            return source;
        }

        /// <summary>
        /// 拆分有效数据集合
        /// </summary>
        /// <param name="dataItems">数据集合</param>
        /// <param name="size">CPU支持的最大PDU长度</param>
        /// <returns>数据集合</returns>
        public static List<DataItem[]> AssertPduSizeForRead(DataItem[] dataItems, int size)
        {
            List<DataItem[]> result = new List<DataItem[]>();

            // 参照S7.Net.PLC.AssertPduSizeForWrite
            if (((19 + (dataItems.Length * 12)) <= size) &&                                 // 19 bytes of header data, 12 bytes of parameter data for each dataItem
                ((dataItems.Sum(l => l.Count) + (dataItems.Length * 4) + 14) <= size))      // 14 bytes of header data, 4 bytes of result data for each dataItem and the actual data
            {
                result.Add(dataItems);
            }
            else
            {
                int start = 0;
                int count = 0;
                int length = 0;
                DataItem[] slice;

                // 分片
                foreach (DataItem item in dataItems)
                {
                    // 统计件数
                    count++;
                    // 统计字节数
                    length += item.Count;

                    if (((19 + (count * 12)) > size) || ((length + (count * 4) + 14) > size))
                    {
                        slice = new DataItem[count - 1];
                        Array.Copy(dataItems, start, slice, 0, slice.Length);
                        result.Add(slice);
                        start = count - 1;
                        count = 1;
                        length = item.Count;
                    }
                }

                slice = new DataItem[count];
                Array.Copy(dataItems, start, slice, 0, slice.Length);
                result.Add(slice);
            }

            return result;
        }

        /// <summary>
        /// 拆分有效数据集合
        /// </summary>
        /// <param name="dataItems">数据集合</param>
        /// <param name="size">CPU支持的最大PDU长度</param>
        /// <returns>数据集合</returns>
        public static List<DataItem[]> AssertPduSizeForWrite(DataItem[] dataItems, int size)
        {
            List<DataItem[]> result = new List<DataItem[]>();
            
            // 参照S7.Net.PLC.AssertPduSizeForWrite
            if ((((dataItems.Length * 18) + 12) <= size) &&                                // 12 bytes of header data, 18 bytes of parameter data for each dataItem
                ((dataItems.Sum(l => l.Count) + (dataItems.Length * 16) + 12) <= size))    // 12 bytes of header data, 16 bytes of data for each dataItem and the actual data
            {
                result.Add(dataItems);
            }
            else
            {
                int start = 0;
                int count = 0;
                int length = 0;
                DataItem[] slice;

                // 分片
                foreach (DataItem item in dataItems)
                {
                    // 统计件数
                    count++;
                    // 统计字节数
                    length += item.Count;

                    if ((((count * 18) + 12) > size) || ((length + (count * 16) + 12) > size))
                    {
                        slice = new DataItem[count - 1];
                        Array.Copy(dataItems, start, slice, 0, slice.Length);
                        result.Add(slice);
                        start = count - 1;
                        count = 1;
                        length = item.Count;
                    }
                }

                slice = new DataItem[count];
                Array.Copy(dataItems, start, slice, 0, slice.Length);
                result.Add(slice);
            }

            return result;
        }
    }

    /// <summary>
    /// 设备信息
    /// </summary>
    public class TerminalInformation
    {
        /// <summary>
        /// 设备编号
        /// </summary>
        public string Terminal { get; set; } = string.Empty;

        /// <summary>
        /// 设备名
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// IP地址
        /// </summary>
        public string Ip { get; set; } = string.Empty;

        /// <summary>
        /// 端口
        /// </summary>
        public int Port { get; set; } = 102;

        /// <summary>
        /// 类型
        /// </summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>
        /// DB块
        /// </summary>
        public List<DBBlock> DBBlock { get; set; } = new List<DBBlock>();

        /// <summary>
        /// 显示内容
        /// </summary>
        /// <returns></returns>
        public override string ToString()
        {
            return Terminal;
        }
    }

    /// <summary>
    /// DB块
    /// </summary>
    public class DBBlock
    {
        /// <summary>
        /// DB块
        /// </summary>
        public int DB { get; set; }

        /// <summary>
        /// 存储区域
        /// </summary>
        public string? Area { get; set; }

        /// <summary>
        /// 类型
        /// </summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>
        /// 名称
        /// </summary>
        public string Name { get; set; } = string.Empty;
    }
}