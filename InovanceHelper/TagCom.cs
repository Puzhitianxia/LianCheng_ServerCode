using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Serialization;

namespace InovanceHelper
{
    public static class TagCom
    {
        /// <summary>
        /// 设备列表(设备对象, 地址, 指针, 连接方式)
        /// </summary>
        private static readonly ConcurrentDictionary<string, (InoTagCom, string, nint, uint)> plc = new();

        /// <summary>
        /// 偏移地址特性名称
        /// </summary>
        public static string OffsetAttributeName = "PlcOffsetAttribute";

        /// <summary>
        /// 连接锁
        /// </summary>
        private static object lockOpen = new object();
        public static bool IsLockOpen { get; set; } = false;

        /// <summary>
        /// 连接设备
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">地址</param>
        /// <param name="type">连接方式</param>
        /// <returns>(设备对象, 指针)</returns>
        public static void Connect(string terminal, string ip, uint type = (uint)ComType.TAGSTCPCOMM)
        {
            InoTagCom tagComm;
            nint hPlc = -1;

            if (IsLockOpen)
            {
                lock (lockOpen)
                {
                    // 连接PLC设备
                    (tagComm, hPlc) = connect(terminal, ip, (ComType)type);
                }
            }
            else
            {
                // 连接PLC设备
                (tagComm, hPlc) = connect(terminal, ip, (ComType)type);
            }
        }

        /// <summary>
        /// 连接设备
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">地址</param>
        /// <param name="type">连接方式</param>
        /// <returns>(设备对象, 指针)</returns>
        /// <exception cref="Exception">异常</exception>
        private static (InoTagCom, nint) connect(string terminal, string ip, ComType type)
        {
            InoTagCom tagComm;
            nint hPlc = -1;

            // 设备列表中不存在的场合
            if (!plc.ContainsKey(terminal))
            {
                // 实例化设备对象
                tagComm = new InoTagCom();

                // 连接PLC设备
                uint code = tagComm.InitializeCom(type);
                if (code == PacTagCom.ERR_NOERROR)
                {
                    hPlc = tagComm.ConnectToPlcDevice(type == ComType.SHAREMEMCOMM ? "Local" : ip, out code);
                    if (code == PacTagCom.ERR_NOERROR)
                    {
                        _ = plc.TryAdd(terminal, (tagComm, ip, hPlc, (uint)type));
                    }
                    else
                    {
                        throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                    }
                }
                else
                {
                    throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                }
            }
            else
            {
                // 设备列表中存在的场合，取得设备
                (tagComm, _, hPlc, _) = plc[terminal];
            }

            // 返回PLC对象指针
            return (tagComm, hPlc);
        }

        /// <summary>
        /// 重新连接设备
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <returns>(设备对象, 指针)</returns>
        public static void Reconnect(string terminal)
        {
            // 获取设备信息
            (_, string ip, _, uint type) = plc[terminal];

            // 断开连接并释放资源
            _ = Close(terminal);

            // 重新连接设备
            _ = connect(terminal, ip, (ComType)type);
        }

        /// <summary>
        /// 断开设备连接
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <returns>错误码</returns>
        public static uint Close(string terminal)
        {
            uint code = PacTagCom.ERR_INVALID_DEVICE_CLIENT;
            // 移除设备
            if (plc.TryRemove(terminal, out (InoTagCom, string, nint, uint) client))
            {
                // 断开连接
                code = client.Item1.DisconnectFromDevice(client.Item3);

                if (code == 0)
                {
                    code = client.Item1.ExitTagCommunication();
                }
            }
            return code;
        }

        /// <summary>
        /// 判断是否需要重新连接
        /// </summary>
        /// <param name="code">错误码</param>
        /// <returns>是否需要重新连接</returns>
        public static bool CheckReconnect(uint code)
            => code == PacTagCom.ERR_MAINCLIENT_INIT_FAILED ||
               code == PacTagCom.ERR_NOT_CONNECTED ||
               code == PacTagCom.ERR_INVALID_GW_CONNECTION ||
               code == PacTagCom.ERR_TOO_MANY_GW_CLIENTS ||
               code == PacTagCom.ERR_COMMUNICATION_NOT_INITIALIZED ||
               code == PacTagCom.ERR_RTOS_VM_NOT_RUNNING ||
               code == PacTagCom.ERR_INVALID_DEVICE_CLIENT ||
               code == PacTagCom.ERR_TCP_COMMUNICATION_FAILED;

        /// <summary>
        /// 判断设备名是否存在
        /// </summary>
        /// <param name="terminal"></param>
        /// <returns>异常</returns>
        public static bool HasTerminal(string terminal)
        {
            return plc.ContainsKey(terminal);
        }

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="tag">标签</param>
        /// <param name="type">类型</param>
        /// <param name="size">长度</param>
        /// <returns>PLC数据</returns>
        public static object Read(string terminal, string tag, Type type, int size = 1)
        {
            // 获取设备对象
            (InoTagCom tagCom, _, nint hPlc, _) = plc[terminal];            
            object result;

            // 数组的场合
            if (size > 1 && type != typeof(STRING))
            {
                // 创建标签句柄
                StringVector tags = new StringVector();
                for (int i = 0; i < size; i++)
                {
                    tags.Add($"{tag}[{i}]");
                }

                nint hTag = tagCom.CreateTagsHandle(tags, out uint code);
                if (code != PacTagCom.ERR_NOERROR)
                {
                    throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                }

                Type typeArray = Assembly.GetExecutingAssembly().GetType($"{type.FullName}[]")!;
                // 创建实例
                result = Activator.CreateInstance(typeArray, size)!;

                // 读取值
                object[] value = read(tagCom, hTag)!;

                if (type == typeof(BOOL) || type == typeof(BYTE) || type == typeof(CHAR) || type == typeof(SINT) || type == typeof(USINT))
                {
                    for (int i = 0; i < size; i++)
                    {
                        // 实例化数组元素
                        object element = Activator.CreateInstance(type)!;
                        // 设定值
                        type.GetProperty("Value")!.SetValue(element, value[i]);
                        // 设定数组元素值
                        ((Array)result).SetValue(element, i);
                    }
                }
                else
                {
                    for (int i = 0; i < size; i++)
                    {
                        // 实例化数组元素
                        object element = Activator.CreateInstance(type)!;
                        // 设定值
                        type.GetProperty("Dec")!.SetValue(element, value[i]);
                        // 设定数组元素值
                        ((Array)result).SetValue(element, i);
                    }
                }
            }
            else
            {
                // 创建标签句柄
                nint hTag = tagCom.CreateTagsHandle(tag, out uint code);
                if (code != PacTagCom.ERR_NOERROR)
                {
                    throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                }

                // 读取值
                object[] value = read(tagCom, hTag)!;

                if (type == typeof(BOOL) || type == typeof(BYTE) || type == typeof(CHAR) || type == typeof(SINT) || type == typeof(USINT))
                {
                    // 创建实例
                    result = Activator.CreateInstance(type)!;
                    // 设定值
                    type.GetProperty("Value")!.SetValue(result, value[0]);
                }
                else if (type == typeof(STRING))
                {
                    // 创建实例
                    result = new STRING()
                    {
                        Size = size
                    };
                    // 设定值
                    type.GetProperty("String")!.SetValue(result, value[0]);
                }
                else
                {
                    // 创建实例
                    result = Activator.CreateInstance(type)!;
                    // 设定值
                    type.GetProperty("Dec")!.SetValue(result, value[0]);
                }
            }

            return result;
        }

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="tag">标签</param>
        /// <param name="obj">对象</param>
        /// <returns>PLC数据</returns>
        /// <exception cref="Exception">异常</exception>
        public static object[] Read(string terminal, string tag, object obj)
        {
            object[] result;
            int count = 0;

            // 获取设备对象
            (InoTagCom tagCom, _, nint hPlc, _) = plc[terminal];

            if (obj is IList<string> tags)
            {
                // 初始化
                result = new object[tags.Count];
                // 最大订阅数1024
                foreach (string[] item in tags.Chunk(1024))
                {
                    // 创建标签句柄
                    nint hTag = tagCom.CreateTagsHandle([.. item], out uint code);
                    if (code != PacTagCom.ERR_NOERROR)
                    {
                        throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                    }
                    object[] value = read(tagCom, hTag);
                    Array.Copy(value, 0, result, count, value.Length);
                    count += value.Length;
                }
            }
            else if (obj is IList<PlcPoint> listPoint)
            {
                // 获取地址
                StringVector addresses = new StringVector();
                foreach (PlcPoint item in listPoint)
                {
                    // 数组
                    if (item.Length > 1 && item.Type != "STRING")
                    {
                        for (int i = 0; i < item.Length; i++)
                        {
                            addresses.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : string.Empty)}{item.Name}[{i}]");
                        }
                    }
                    else
                    {
                        addresses.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : string.Empty)}{item.Name}");
                    }
                }

                // 初始化
                result = new object[addresses.Count];
                // 最大订阅数1024
                foreach (string[] item in addresses.Chunk(1024))
                {
                    // 创建标签句柄
                    nint hTag = tagCom.CreateTagsHandle([.. item], out uint code);
                    if (code != PacTagCom.ERR_NOERROR)
                    {
                        throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                    }

                    object[] value = read(tagCom, hTag);
                    Array.Copy(value, 0, result, count, value.Length);
                    count += value.Length;
                }
            }
            else
            {
                // 获取地址
                StringVector addresses = new StringVector();

                // 获取属性
                PropertyInfo[] propertyInfo = obj.GetType().GetProperties();

                foreach (PropertyInfo property in propertyInfo)
                {
                    // 获取属性名特性
                    JsonPropertyNameAttribute? column = property.GetCustomAttribute(typeof(JsonPropertyNameAttribute)) as JsonPropertyNameAttribute;
                    // 标签
                    string name = string.IsNullOrEmpty(column?.Name) ? property.Name : column.Name;

                    // 数组
                    if (property.PropertyType.IsArray)
                    {
                        // 获取值
                        Array array = (Array)property.GetValue(obj)!;
                        for (int i = 0; i < array.Length; i++)
                        {
                            addresses.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : string.Empty)}{name}[{i}]");
                        }
                    }
                    // 非数组
                    else
                    {
                        addresses.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : string.Empty)}{name}");
                    }
                }

                // 初始化
                result = new object[addresses.Count];
                // 最大订阅数1024
                foreach (string[] item in addresses.Chunk(1024))
                {
                    // 创建标签句柄
                    nint hTag = tagCom.CreateTagsHandle([.. item], out uint code);
                    if (code != PacTagCom.ERR_NOERROR)
                    {
                        throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                    }

                    object[] value = read(tagCom, hTag);
                    Array.Copy(value, 0, result, count, value.Length);
                    count += value.Length;
                }
            }

            return result;
        }
        public static async Task<object[]> ReadAsync(string terminal, string tag, object obj)
            => await Task.Run(() => Read(terminal, tag, obj)).ConfigureAwait(false);

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="tag">标签</param>
        /// <param name="address">地址</param>
        /// <param name="type">类型</param>
        /// <param name="size">长度</param>
        /// <returns>PLC数据</returns>
        public static object ReadAddress(string terminal, string tag, string address, Type type, int size = 1)
        {
            object result;

            // 获取设备对象
            (InoTagCom tagCom, _, nint hPlc, _) = plc[terminal];

            // 获取地址类型和偏移量
            (uint tagType, uint offset) = GetAddressTypeAndOffset(address);

            // 数组的场合
            if (size > 1 && type != typeof(STRING))
            {
                Type typeArray = Assembly.GetExecutingAssembly().GetType($"{type.FullName}[]")!;
                // 创建实例
                result = Activator.CreateInstance(typeArray, size)!;

                if (type == typeof(BOOL))
                {
                    // 读取值
                    byte[] value = read(tagCom, tag, tagType, offset, (uint)size);

                    for (int i = 0; i < value.Length; i++)
                    {
                        // 实例化数组元素
                        object element = Activator.CreateInstance(type)!;
                        // 设定值
                        type.GetProperty("Value")!.SetValue(element, value[i] == 1);
                        // 设定数组元素值
                        ((Array)result).SetValue(element, i);
                    }
                }
                else if (type == typeof(BYTE) || type == typeof(CHAR) || type == typeof(SINT) || type == typeof(USINT))
                {
                    // 读取值
                    byte[] value = read(tagCom, tag, tagType, offset, (uint)size);

                    for (int i = 0; i < value.Length; i++)
                    {
                        // 实例化数组元素
                        object element = Activator.CreateInstance(type)!;
                        // 设定值
                        type.GetProperty("Value")!.SetValue(element, type == typeof(SINT) ? (sbyte)value[i] : value[i]);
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
                    byte[] value = read(tagCom, tag, tagType, offset, (uint)(length * size));
                    byte[][] values = Enumerable.Range(0, value.Length / length).Select(i => value.Skip(i * length).Take(length).ToArray()).ToArray();

                    for (int i = 0; i < size; i++)
                    {
                        if (i > 0)
                        {
                            // 实例化数组元素
                            element = Activator.CreateInstance(type)!;
                        }

                        // 设定值
                        type.GetProperty("Value")!.SetValue(element, values[i]);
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
                byte[] value = read(tagCom, tag, tagType, offset, (uint)size);
                // 设定值
                type.GetProperty("Value")!.SetValue(result, value);
            }
            else
            {
                // 创建实例
                result = Activator.CreateInstance(type)!;

                if (type == typeof(BOOL))
                {
                    // 读取值
                    byte[] value = read(tagCom, tag, tagType, offset, (uint)size);
                    // 设定值
                    type.GetProperty("Value")!.SetValue(result, value[0] == 1);
                }
                else if (type == typeof(BYTE) || type == typeof(CHAR) || type == typeof(SINT) || type == typeof(USINT))
                {
                    // 读取值
                    byte[] value = read(tagCom, tag, tagType, offset, (uint)size);
                    // 设定值
                    type.GetProperty("Value")!.SetValue(result, type == typeof(SINT) ? (sbyte)value[0] : value[0]);
                }
                else
                {
                    // 获取值
                    byte[] bytes = (byte[])type.GetProperty("Value")!.GetValue(result)!;
                    // 读取值
                    byte[] value = read(tagCom, tag, tagType, offset, (uint)(bytes.Length * size));
                    // 设定值
                    type.GetProperty("Value")!.SetValue(result, value);
                }
            }

            return result;
        }
        public static async Task<object> ReadAddressAsync(string terminal, string tag, string address, Type type, int size = 1)
            => await Task.Run(() => ReadAddress(terminal, tag, address, type, size)).ConfigureAwait(false);

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="tag">标签</param>
        /// <param name="type">地址类型</param>
        /// <param name="start">起始地址</param>
        /// <param name="size">长度</param>
        /// <returns>PLC数据</returns>
        /// <exception cref="Exception">异常</exception>
        public static byte[] ReadAddress(string terminal, string tag, uint type, uint start, uint size)
        {
            // 获取设备对象
            (InoTagCom tagCom, _, nint hPlc, _) = plc[terminal];
            // 读取 PLC
            return read(tagCom, tag, type, start, size);
        }
        public static async Task<byte[]> ReadAddressAsync(string terminal, string tag, uint type, uint start, uint size)
            => await Task.Run(() => ReadAddress(terminal, tag, type, start, size)).ConfigureAwait(false);

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="tagCom">设备</param>
        /// <param name="tag">标签句柄</param>
        /// <returns>PLC数据</returns>
        private static object[] read(InoTagCom tagCom, nint tag)
        {
            object[] result;

            // 读取PLC
            uint code = tagCom.ReadTag(tag, out object[] value);
            if (code == PacTagCom.ERR_NOERROR)
            {
                result = value;

                // 放句柄对应的标签列表的资源
                _ = tagCom.DeleteTagsHandle(tag);
            }
            else
            {
                // 放句柄对应的标签列表的资源
                _ = tagCom.DeleteTagsHandle(tag);

                throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
            }

            return result;
        }

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="tagCom">设备</param>
        /// <param name="tag">标签</param>
        /// <param name="start">起始地址</param>
        /// <param name="size">长度</param>
        /// <returns>PLC数据</returns>
        /// <exception cref="Exception">异常</exception>
        private static byte[] read(InoTagCom tagCom, string tag, uint type, uint start, uint size)
        {
            byte[] result;
            byte[] bytes = new byte[size];
            nint hRead = Marshal.AllocHGlobal(bytes.Length);
            uint code = tagCom.ReadAddress(tag, (TagsAddressType)type, start, size, hRead, out uint length);

            if (code == PacTagCom.ERR_NOERROR)
            {
                result = new byte[length];

                for (int i = 0; i < length; i++)
                {
                    if (IntPtr.Size == sizeof(Int64))
                    {
                        nint hOffset = new nint(hRead.ToInt64() + i);
                        result[i] = Marshal.ReadByte(hOffset);
                    }
                    else
                    {
                        nint hOffset = new nint(hRead.ToInt32() + i);
                        result[i] = Marshal.ReadByte(hOffset);
                    }
                }

                Marshal.FreeHGlobal(hRead);
            }
            else
            {
                Marshal.FreeHGlobal(hRead);
                throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
            }

            return result;
        }

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="tag">标签</param>
        /// <param name="content">写入内容</param>
        /// <exception cref="Exception">异常</exception>
        public static void Write(string terminal, string tag, object content)
        {
            // 数组的场合
            if (content is Array array)
            {
                // 获取设备对象
                (InoTagCom tagCom, _, nint hPlc, _) = plc[terminal];

                // 创建标签句柄
                nint hTag = tagCom.CreateTagsHandle(tag, out uint code);
                if (code != PacTagCom.ERR_NOERROR)
                {
                    throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                }

                Type type = content.GetType().GetElementType()!;
                object[] write = new object[array.Length];

                if (type.Namespace == "InovanceHelper")
                {
                    if (content is BOOL[] bitArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = bitArray[i].Value;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_BOOL, ref write, 0, (uint)array.Length);
                    }
                    else if (content is BYTE[] byteArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = byteArray[i].Value;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_BYTE, ref write, 0, (uint)array.Length);
                    }
                    else if (content is CHAR[] charArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = charArray[i].Value;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_BYTE, ref write, 0, (uint)array.Length);
                    }
                    else if (content is SINT[] sintArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = sintArray[i].Value;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_SINT, ref write, 0, (uint)array.Length);
                    }
                    else if (content is INT[] intArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = intArray[i].Dec;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_INT, ref write, 0, (uint)array.Length);
                    }
                    else if (content is DINT[] dintArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = dintArray[i].Dec;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_DINT, ref write, 0, (uint)array.Length);
                    }
                    else if (content is LINT[] lintArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = lintArray[i].Dec;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_LINT, ref write, 0, (uint)array.Length);
                    }
                    else if (content is USINT[] usintArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = usintArray[i].Value;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_BYTE, ref write, 0, (uint)array.Length);
                    }
                    else if (content is UINT[] uintArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = uintArray[i].Dec;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_WORD, ref write, 0, (uint)array.Length);
                    }
                    else if (content is UDINT[] udintArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = udintArray[i].Dec;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_DWORD, ref write, 0, (uint)array.Length);
                    }
                    else if (content is ULINT[] ulintArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = ulintArray[i].Dec;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_LWORD, ref write, 0, (uint)array.Length);
                    }
                    else if (content is REAL[] realArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = realArray[i].Dec;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_REAL, ref write, 0, (uint)array.Length);
                    }
                    else if (content is LREAL[] lrealArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = lrealArray[i].Dec;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_LREAL, ref write, 0, (uint)array.Length);
                    }
                    else if (content is WORD[] wordArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = wordArray[i].Dec;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_INT, ref write, 0, (uint)array.Length);
                    }
                    else if (content is DWORD[] dwordArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = dwordArray[i].Dec;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_DINT, ref write, 0, (uint)array.Length);
                    }
                    else if (content is LWORD[] lwordArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = lwordArray[i].Dec;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_LINT, ref write, 0, (uint)array.Length);
                    }
                    else if (content is TIME[] timeArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = timeArray[i].Dec;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_TIME, ref write, 0, (uint)array.Length);
                    }
                    else if (content is DATE[] dateArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = dateArray[i].Dec;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_DATE, ref write, 0, (uint)array.Length);
                    }
                    else if (content is DATETIME[] datetimeArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = datetimeArray[i].Dec;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_DATEANDTIME, ref write, 0, (uint)array.Length);
                    }
                    else if (content is STRING[] strArray)
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            write[i] = strArray[i].String;
                        }
                        code = tagCom.WriteArray(hTag, CommonType.TagTypeClass.TC_STRING, ref write, 0, (uint)array.Length);
                    }
                }
                else
                {
                    // 创建标签句柄
                    StringVector tags = new StringVector();

                    for (int i = 0; i < array.Length; i++)
                    {
                        // 追加标签
                        tags.Add($"{tag}[{i}]");
                        // 获取数组元素值
                        write[i] = array.GetValue(i)!;
                    }
                    hTag = tagCom.CreateTagsHandle(tags, out code);
                    if (code != PacTagCom.ERR_NOERROR)
                    {
                        throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                    }

                    // 写入PLC
                    code = tagCom.WriteTag(hTag, write.ToArray());
                    if (code != PacTagCom.ERR_NOERROR)
                    {
                        throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                    }
                }
            }
            // 非数组的场合
            else
            {
                Type type = content.GetType();

                if (type.Namespace is "InovanceHelper")
                {
                    // 获取设备对象
                    (InoTagCom tagCom, _, nint hPlc, _) = plc[terminal];

                    // 创建标签句柄
                    nint hTag = tagCom.CreateTagsHandle(tag, out uint code);
                    if (code != PacTagCom.ERR_NOERROR)
                    {
                        throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                    }

                    if (content is BOOL or BYTE or CHAR or SINT or USINT)
                    {
                        code = tagCom.WriteTag(hTag, [type.GetProperty("Value")!.GetValue(content)]);
                    }
                    else if (content is STRING)
                    {
                        code = tagCom.WriteTag(hTag, [type.GetProperty("String")!.GetValue(content)]);
                    }
                    else
                    {
                        code = tagCom.WriteTag(hTag, [type.GetProperty("Dec")!.GetValue(content)]);
                    }
                }
                else if (type.Namespace is "System")
                {
                    // 获取设备对象
                    (InoTagCom tagCom, _, nint hPlc, _) = plc[terminal];

                    // 创建标签句柄
                    nint hTag = tagCom.CreateTagsHandle(tag, out uint code);
                    if (code != PacTagCom.ERR_NOERROR)
                    {
                        throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                    }

                    code = tagCom.WriteTag(hTag, [content]);
                }
                else
                {
                    // 获取设备对象
                    (InoTagCom tagCom, _, nint hPlc, _) = plc[terminal];

                    // 创建标签
                    StringVector tags = new StringVector();
                    // 写入内容
                    List<object> write = new List<object>();

                    // 获取属性
                    PropertyInfo[] properties = type.GetProperties();

                    for (int p = 0; p < properties.Length; p++)
                    {
                        // 获取属性
                        PropertyInfo property = properties[p];
                        
                        // 获取属性名特性
                        JsonPropertyNameAttribute? attribute = property.GetCustomAttribute(typeof(JsonPropertyNameAttribute)) as JsonPropertyNameAttribute;
                        // 标签
                        string name = string.IsNullOrEmpty(attribute?.Name) ? property.Name : attribute.Name;

                        // 标准类型的场合
                        if (property.PropertyType.Namespace == "System")
                        {
                            object value = property.GetValue(content)!;

                            if (value is Array valueArray)
                            {
                                for (int i = 0; i < valueArray.Length; i++)
                                {
                                    // 追加标签
                                    tags.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : "")}{name}[{i}]");
                                    // 获取数组元素值
                                    write.Add(valueArray.GetValue(i)!);
                                }
                            }
                            else
                            {
                                // 追加标签
                                tags.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : "")}{name}");
                                // 写入值
                                write.Add(value!);
                            }
                        }
                        // 数组
                        else if (property.PropertyType.IsArray)
                        {
                            // 获取值
                            Array valueArray = (Array)property.GetValue(content)!;

                            for (int i = 0; i < valueArray.Length; i++)
                            {
                                // 追加标签
                                tags.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : "")}{name}[{i}]");
                                // 获取Value属性
                                PropertyInfo valueProperty = property.PropertyType.GetElementType()!.GetProperty("Value")!;

                                if (valueProperty.PropertyType.IsArray)
                                {
                                    // 实例化对象
                                    object element = Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"InovanceHelper.{property.PropertyType.GetElementType()!.Name}")!)!;
                                    // 获取对象类型
                                    Type elementType = element.GetType();
                                    // 设定对象值
                                    elementType.GetProperty("Value")!.SetValue(element, valueProperty.GetValue(valueArray.GetValue(i))!);

                                    if (element is BOOL or BYTE or CHAR or SINT or USINT)
                                    {
                                        write.Add(elementType.GetProperty("Value")!.GetValue(element)!);
                                    }
                                    else if (element is STRING)
                                    {
                                        write.Add(elementType.GetProperty("String")!.GetValue(element)!);
                                    }
                                    else
                                    {
                                        write.Add(elementType.GetProperty("Dec")!.GetValue(element)!);
                                    }
                                }
                                else
                                {
                                    // 写入值
                                    write.Add(valueProperty.GetValue(valueArray.GetValue(i))!);
                                }
                            }
                        }
                        // 非数组
                        else
                        {
                            // 获取值
                            object value = property.GetValue(content)!;
                            // 追加标签
                            tags.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : "")}{name}");
                            // 获取Value属性
                            PropertyInfo valueProperty = property.PropertyType.GetProperty("Value")!;

                            if (valueProperty.PropertyType.IsArray)
                            {
                                // 实例化对象
                                object element = Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"InovanceHelper.{property.PropertyType.Name}")!)!;
                                // 获取对象类型
                                Type elementType = element.GetType();
                                // 设定对象值
                                elementType.GetProperty("Value")!.SetValue(element, valueProperty.GetValue(value)!);

                                if (element is BOOL or BYTE or CHAR or SINT or USINT)
                                {
                                    write.Add(elementType.GetProperty("Value")!.GetValue(element)!);
                                }
                                else if (element is STRING)
                                {
                                    write.Add(elementType.GetProperty("String")!.GetValue(element)!);
                                }
                                else
                                {
                                    write.Add(elementType.GetProperty("Dec")!.GetValue(element)!);
                                }
                            }
                            else
                            {   
                                // 写入值
                                write.Add(valueProperty.GetValue(value)!);
                            }
                        }
                    }

                    // 最大订阅数1024
                    foreach (string[] item in tags.Chunk(1024))
                    {
                        // 创建标签句柄
                        nint hTag = tagCom.CreateTagsHandle([.. item], out uint code);
                        if (code != PacTagCom.ERR_NOERROR)
                        {
                            throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                        }
                        // 写入PLC
                        code = tagCom.WriteTag(hTag, write.ToArray());
                        if (code != PacTagCom.ERR_NOERROR)
                        {
                            throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                        }
                    }
                }
            }
        }
        public static async Task WriteAsync(string terminal, string tag, object content)
            => await Task.Run(() => Write(terminal, tag, content)).ConfigureAwait(false);

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="tag">标签</param>
        /// <param name="content"><标签, 写入内容></param>
        public static void Write(string terminal, string tag, IDictionary<string, object> content)
        {
            // 获取设备对象
            (InoTagCom tagCom, _, nint hPlc, _) = plc[terminal];

            // 创建标签
            StringVector tags = new StringVector();
            // 写入内容
            List<object> write = new List<object>();

            foreach (KeyValuePair<string, object> item in content)
            {
                object value = item.Value;

                // 数组的场合
                if (value is Array array)
                {
                    Type type = value.GetType().GetElementType()!;

                    if (type.Namespace == "InovanceHelper")
                    {
                        if (value is BOOL[] or BYTE[] or CHAR[] or SINT[] or USINT[])
                        {
                            for (int i = 0; i < array.Length; i++)
                            {
                                // 追加标签
                                tags.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : "")}{item.Key}[{i}]");
                                // 获取数组元素值
                                write.Add(type.GetProperty("Value")!.GetValue(array.GetValue(i))!);
                            }
                        }
                        else
                        {
                            for (int i = 0; i < array.Length; i++)
                            {
                                // 追加标签
                                tags.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : "")}{item.Key}[{i}]");
                                // 获取数组元素值
                                write.Add(type.GetProperty("Dec")!.GetValue(array.GetValue(i))!);
                            }
                        }
                    }
                    else
                    {
                        for (int i = 0; i < array.Length; i++)
                        {
                            // 追加标签
                            tags.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : "")}{item.Key}[{i}]");
                            // 获取数组元素值
                            write.Add(array.GetValue(i)!);
                        }
                    }
                }
                // 非数组的场合
                else
                {
                    // 类型
                    Type type = value.GetType();
                    // 追加标签
                    tags.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : "")}{item.Key}");

                    if (type.Namespace == "InovanceHelper")
                    {
                        if (value is BOOL or BYTE or CHAR or SINT or USINT)
                        {
                            write.Add(type.GetProperty("Value")!.GetValue(value)!);
                        }
                        else if (value is STRING)
                        {
                            write.Add(type.GetProperty("String")!.GetValue(value)!);
                        }
                        else
                        {
                            write.Add(type.GetProperty("Dec")!.GetValue(value)!);
                        }
                    }
                    else
                    {
                        write.Add(value);
                    }
                }
            }

            // 最大订阅数1024
            foreach (string[] item in tags.Chunk(1024))
            {
                // 创建标签句柄
                nint hTag = tagCom.CreateTagsHandle([.. item], out uint code);
                if (code != PacTagCom.ERR_NOERROR)
                {
                    throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                }
                // 写入PLC
                code = tagCom.WriteTag(hTag, write.ToArray());
                _ = tagCom.DeleteTagsHandle(hTag);

                if (code != PacTagCom.ERR_NOERROR)
                {
                    throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                }
            }
        }
        public static async Task WriteAsync(string terminal, string tag, IDictionary<string, object> content)
            => await Task.Run(() => Write(terminal, tag, content)).ConfigureAwait(false);

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="tag">标签</param>
        /// <param name="content">写入内容</param>
        public static void Write(string terminal, string tag, IList<PlcPoint> content)
        {
            // 获取设备对象
            (InoTagCom tagCom, _, nint hPlc, _) = plc[terminal];

            // 创建标签
            StringVector tags = new StringVector();
            // 写入内容
            List<object> write = new List<object>();

            foreach (PlcPoint point in content)
            {
                object value = point.Value!;

                // 数组的场合
                if (value is Array array)
                {
                    Type type = value.GetType().GetElementType()!;

                    if (type.Namespace == "InovanceHelper")
                    {
                        if (value is BOOL[] or BYTE[] or CHAR[] or SINT[] or USINT[])
                        {
                            for (int i = 0; i < array.Length; i++)
                            {
                                // 追加标签
                                tags.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : "")}{point.Name}[{i}]");
                                // 获取数组元素值
                                write.Add(type.GetProperty("Value")!.GetValue(array.GetValue(i))!);
                            }
                        }
                        else
                        {
                            for (int i = 0; i < array.Length; i++)
                            {
                                // 追加标签
                                tags.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : "")}{point.Name}[{i}]");
                                // 获取数组元素值
                                write.Add(type.GetProperty("Dec")!.GetValue(array.GetValue(i))!);
                            }
                        }
                    }
                }
                // 非数组的场合
                else
                {
                    // 类型
                    Type type = value.GetType();
                    // 追加标签
                    tags.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : "")}{point.Name}");

                    if (type.Namespace == "InovanceHelper")
                    {
                        if (value is BOOL or BYTE or CHAR or SINT or USINT)
                        {
                            write.Add(type.GetProperty("Value")!.GetValue(value)!);
                        }
                        else if (value is STRING)
                        {
                            write.Add(type.GetProperty("String")!.GetValue(value)!);
                        }
                        else
                        {
                            write.Add(type.GetProperty("Dec")!.GetValue(value)!);
                        }
                    }
                    else
                    {
                        write.Add(value);
                    }
                }
            }

            // 最大订阅数1024
            foreach (string[] item in tags.Chunk(1024))
            {
                // 创建标签句柄
                nint hTag = tagCom.CreateTagsHandle([.. item], out uint code);
                if (code != PacTagCom.ERR_NOERROR)
                {
                    throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                }
                // 写入PLC
                code = tagCom.WriteTag(hTag, write.ToArray());
                _ = tagCom.DeleteTagsHandle(hTag);

                if (code != PacTagCom.ERR_NOERROR)
                {
                    throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
                }
            }
        }
        public static async Task WriteAsync(string terminal, string tag, IList<PlcPoint> content)
            => await Task.Run(() => Write(terminal, tag, content)).ConfigureAwait(false);

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="tag">标签</param>
        /// <param name="start">起始地址</param>
        /// <param name="value">写入内容</param>
        public static void WriteAddress(string terminal, string tag, string start, byte[] value)
        {
            // 获取地址类型和偏移量
            (uint tagType, uint offset) = GetAddressTypeAndOffset(start);
            WriteAddress(terminal, tag, tagType, offset, value);
        }
        public static async Task WriteAddressAsync(string terminal, string tag, string address, byte[] value)
            => await Task.Run(() => WriteAddress(terminal, tag, address, value)).ConfigureAwait(false);

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="tag">标签</param>
        /// <param name="type">地址类型</param>
        /// <param name="start">起始地址</param>
        /// <param name="value">写入内容</param>
        /// <exception cref="Exception">异常</exception>
        public static void WriteAddress(string terminal, string tag, uint type, uint start, byte[] value)
        {
            // 获取设备对象
            (InoTagCom tagCom, _, nint hPlc, _) = plc[terminal];
            // 为写入对象分配句柄
            GCHandle hWrite = GCHandle.Alloc(value, GCHandleType.Pinned);
            // 检索写入对象数据的地址
            nint pWrite = hWrite.AddrOfPinnedObject();
            // 写入PLC
            uint code = tagCom.WriteAddress(tag, (TagsAddressType)type, start, (uint)value.Length, pWrite);

            if (code == PacTagCom.ERR_NOERROR)
            {
                hWrite.Free();
            }
            else
            {
                hWrite.Free();
                throw new PacTagComException(code, PacTagCom.ReadErrorDescription(code));
            }
        }
        public static async Task WriteAddressAsync(string terminal, string tag, uint type, uint start, byte[] value)
            => await Task.Run(() => WriteAddress(terminal, tag, type, start, value)).ConfigureAwait(false);

        /// <summary>
        /// 转换Inovance类型
        /// </summary>
        /// <param name="type">类型</param>
        /// <returns>Inovance类型</returns>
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
                "STRING" => typeof(STRING),
                _ => throw new Exception("类型有误."),
            };
            return result;
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="value">表示值</param>
        /// <param name="type">类型</param>
        /// <param name="display">0: Char、1: Hex、2: Dec、3: String</param>
        /// <param name="size">长度</param>
        /// <returns>变换对象</returns>
        public static object ChangeType(string value, string type, int display = 1, int size = 1)
            => Unities.ChangeType(value, type, display, size);

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="source">源对象</param>
        /// <param name="sender">数据源</param>
        public static void FromObjects(this object source, object[] sender)
        {
            // 当前下标
            int index = 0;

            if (source is List<PlcPoint> list)
            {
                foreach (PlcPoint point in list)
                {
                    if (string.IsNullOrEmpty(point.Name))
                    {
                        continue;
                    }

                    if (point.Value == null)
                    {
                        if (point.Type.ToUpper() != "STRING")
                        {
                            // 重新实例化对象
                            point.Value = point.Length > 0 ?
                                Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"InovanceHelper.{point.Type}[]")!, point.Length)! :
                                Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"InovanceHelper.{point.Type}")!)!;
                        }
                        else
                        {
                            point.Value = new STRING { Size = point.Length ?? 80 };
                        }
                    }

                    object item = point.Value;
                    Type type = item.GetType();

                    // 数组
                    if (item is Array array)
                    {
                        Type elementType = type.GetElementType()!;

                        if (item is BOOL[] or BYTE[] or CHAR[] or SINT[] or USINT[])
                        {
                            for (int i = 0; i < array.Length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定值
                                elementType.GetProperty("Value")!.SetValue(element, sender[index + i]);
                                // 设定数组元素值
                                array.SetValue(element, i);
                            }
                            index += array.Length;
                        }
                        else
                        {
                            for (int i = 0; i < array.Length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定值
                                elementType.GetProperty("Dec")!.SetValue(element, sender[index + i]);
                                // 设定数组元素值
                                array.SetValue(element, i);
                            }
                            index += array.Length;
                        }
                    }
                    // 非数组
                    else
                    {
                        if (item is BOOL or BYTE or CHAR or SINT or USINT)
                        {
                            // 设定值
                            type.GetProperty("Value")!.SetValue(item, sender[index]);
                        }
                        else if (item is STRING)
                        {
                            // 设定值
                            type.GetProperty("String")!.SetValue(item, sender[index]);
                        }
                        else
                        {
                            // 设定值
                            type.GetProperty("Dec")!.SetValue(item, sender[index]);
                        }
                        index++;
                    }
                }
            }
            else
            {
                // 获取类型
                Type sourceType = source.GetType();

                // 获取属性
                PropertyInfo[] properties = sourceType.GetProperties();

                for (int p = 0; p < properties.Length; p++)
                {
                    // 获取属性
                    PropertyInfo property = properties[p];
                    object item = property.GetValue(source)!;
                    Type type = item.GetType();

                    // 标准类型的场合
                    if (type.Namespace == "System")
                    {
                        if (item is Array array)
                        {
                            for (int i = 0; i < array.Length; i++)
                            {
                                // 设定值
                                array.SetValue(sender[index + i], i);
                            }
                            index += array.Length;
                        }
                        else
                        {
                            // 设定值
                            property.SetValue(source, sender[index++]);
                        }
                    }
                    // 数组
                    else if (type.IsArray)
                    {
                        // 获取数组长度
                        int length = ((Array)item).Length;
                        // 获取数组元素类型
                        Type elementType = type.GetElementType()!;
                        PropertyInfo wirteProperty = elementType.GetProperty("Value")!;

                        if (wirteProperty.PropertyType.IsArray)
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object obj = Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"InovanceHelper.{elementType.Name}")!)!;
                                object element = Activator.CreateInstance(elementType)!;
                                Type objType = obj.GetType();
                                PropertyInfo objPropertyDec = objType.GetProperty("Dec")!;
                                PropertyInfo objPropertyValue = objType.GetProperty("Value")!;
                                objPropertyDec.SetValue(obj, sender[index + i]);
                                // 设定值
                                byte[] write = (byte[])objPropertyValue.GetValue(obj)!;
                                wirteProperty.SetValue(element, write);
                                ((Array)item).SetValue(element, i);
                            }
                            index += length;
                        }
                        else
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                wirteProperty.SetValue(element, sender[index + i]);
                                ((Array)item).SetValue(element, i);
                            }
                            index += length;
                        }
                    }
                    // 非数组
                    else
                    {
                        // 获取Value属性
                        PropertyInfo valueProperty = type.GetProperty("Value")!;

                        if (valueProperty.PropertyType.IsArray)
                        {
                            if (type.Name is "STRING")
                            {
                                byte[] write = Encoding.ASCII.GetBytes((string)sender[index]);
                            }
                            else
                            {
                                // 实例化对象
                                object obj = Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"InovanceHelper.{type.Name}")!)!;
                                Type objType = obj.GetType();
                                PropertyInfo objPropertyDec = objType.GetProperty("Dec")!;
                                PropertyInfo objPropertyValue = objType.GetProperty("Value")!;
                                objPropertyDec.SetValue(obj, sender[index]);
                                // 设定值
                                byte[] write = (byte[])objPropertyValue.GetValue(obj)!;
                                valueProperty.SetValue(item, write);
                            }
                        }
                        else
                        {
                            valueProperty.SetValue(item, sender[index]);
                        }
                        index++;
                    }
                }
            }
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
                int offset = 0;
                int skip = -1;

                foreach (PlcPoint point in list)
                {
                    if (string.IsNullOrEmpty(point.Offset))
                    {
                        continue;
                    }

                    if (point.Value == null)
                    {
                        if (point.Type.ToUpper() != "STRING")
                        {
                            // 重新实例化对象
                            point.Value = point.Length > 0 ?
                                Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"InovanceHelper.{point.Type}[]")!, point.Length)! :
                                Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"InovanceHelper.{point.Type}")!)!;
                        }
                        else
                        {
                            point.Value = new STRING { Size = point.Length ?? 80 };
                        }
                    }

                    object item = point.Value;
                    Type type = item.GetType();
                    // 获取地址类型和偏移量
                    (uint, uint) typeAndOffset = GetAddressTypeAndOffset(point.Offset);
                    // 起始地址
                    offset = (int)(ConvertAddressSizeByAddressType(typeAndOffset.Item1, typeAndOffset.Item2));

                    if (skip < 0)
                    {
                        skip = offset;
                    }

                    // 读取地址
                    int startAdr = offset - skip;

                    // 数组
                    if (item is Array array)
                    {
                        // 获取数组长度
                        int length = ((Array)item).Length;
                        // 获取数组元素类型
                        Type elementType = type.GetElementType()!;
                        PropertyInfo wirteProperty = elementType.GetProperty("Value")!;

                        if (wirteProperty.PropertyType.IsArray)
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
                                wirteProperty.SetValue(element, wirteProperty.PropertyType == typeof(sbyte) ? (sbyte)read :
                                                                wirteProperty.PropertyType == typeof(bool) ? read == 1 : read);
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
                            // 实例化
                            byte write = from[startAdr];
                            // 设定值
                            valueProperty.SetValue(item, write == 1);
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
                            int size = Marshal.SizeOf(valueProperty.PropertyType);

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
                int offset = 0;
                int skip = -1;

                foreach (PropertyInfo property in properties)
                {
                    // 获取偏移量特性
                    Attribute? attributeOffset = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == OffsetAttributeName);

                    if (attributeOffset != null)
                    {
                        // 获取偏移量特性类型
                        Type typeOffset = attributeOffset.GetType();
                        // 获取地址类型和偏移量
                        (uint, uint) typeAndOffset = GetAddressTypeAndOffset($"{typeOffset.GetProperty("Offset")?.GetValue(attributeOffset)}");
                        // 起始地址
                        offset = (int)(ConvertAddressSizeByAddressType(typeAndOffset.Item1, typeAndOffset.Item2));

                        if (skip < 0)
                        {
                            skip = offset;
                        }
                    }
                    else
                    {
                        continue;
                    }

                    // 读取地址
                    int startAdr = offset - skip;

                    object item = property.GetValue(source)!;
                    Type type = item.GetType();

                    // 标准类型的场合
                    if (type.Namespace == "System")
                    {
                        if (type == typeof(bool))
                        {
                            // 实例化
                            byte write = from[startAdr];
                            // 设定值
                            property.SetValue(source, write == 1);
                        }
                        else if (type == typeof(bool[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 设定数组元素值
                                ((Array)item).SetValue(from[startAdr + i] == 1, i);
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
                            short value = BitConverter.ToInt16(read.ToArray(), 0);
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
                                short value = BitConverter.ToInt16(read.ToArray(), 0);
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
                            ushort value = BitConverter.ToUInt16(read.ToArray(), 0);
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
                                ushort value = BitConverter.ToUInt16(read.ToArray(), 0);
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
                            int value = BitConverter.ToInt32(read.ToArray(), 0);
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
                                int value = BitConverter.ToInt32(read.ToArray(), 0);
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
                            uint value = BitConverter.ToUInt32(read.ToArray(), 0);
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
                                uint value = BitConverter.ToUInt32(read.ToArray(), 0);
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
                            long value = BitConverter.ToInt64(read.ToArray(), 0);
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
                                long value = BitConverter.ToInt64(read.ToArray(), 0);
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
                            ulong value = BitConverter.ToUInt64(read.ToArray(), 0);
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
                                ulong value = BitConverter.ToUInt64(read.ToArray(), 0);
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
                            float value = BitConverter.ToSingle(read.ToArray(), 0);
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
                                float value = BitConverter.ToSingle(read.ToArray(), 0);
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
                            double value = BitConverter.ToDouble(read.ToArray(), 0);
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
                                double value = BitConverter.ToDouble(read.ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                                // 更新数组偏移量
                                startAdr += read.Length;
                            }
                        }
                        else if (type == typeof(string))
                        {
                            // 获取字符串类型特性
                            CustomAttributeData? attirbute = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "StringAttribute");
                            // 单字节字符串的场合
                            if ((int)(attirbute?.ConstructorArguments[0].Value ?? 0) == 0)
                            {
                                // 获取长度
                                int length = (int)(attirbute?.ConstructorArguments[1].Value ?? 80);
                                // 实例化
                                byte[] write = new byte[length];
                                // 类型变换
                                Array.Copy(from, startAdr, write, 0, length);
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
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定数组元素
                                wirteProperty.SetValue(element, from[startAdr + i] == 1);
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
                            // 设定值
                            valueProperty.SetValue(item, from[startAdr] == 1);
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
            (uint, uint) address = source.GetStartByteAddress();
            byte[] result = new byte[source.GetByteLength() - ConvertAddressSizeByAddressType(address.Item1, address.Item2)];

            if (source is List<PlcPoint> list)
            {
                // 偏移量
                int offset = 0;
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
                            Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"InovanceHelper.{point.Type}[]")!, point.Length)! :
                            Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"InovanceHelper.{point.Type}")!)!;
                    }
                    else
                    {
                        item = new STRING { Size = point.Length ?? 80 };
                    }

                    Type type = item.GetType();
                    // 获取地址类型和偏移量
                    (uint, uint) typeAndOffset = GetAddressTypeAndOffset(point.Offset);
                    // 起始地址
                    offset = (int)(ConvertAddressSizeByAddressType(typeAndOffset.Item1, typeAndOffset.Item2));

                    if (skip < 0)
                    {
                        skip = offset;
                    }

                    // 读取地址
                    int startAdr = offset - skip;

                    // 数组
                    if (type.IsArray)
                    {
                        // 获取数组长度
                        int length = ((Array)item).Length;
                        // 获取数组元素类型
                        Type elementType = type.GetElementType()!;
                        PropertyInfo valueProperty = elementType.GetProperty("Value")!;

                        if (valueProperty.PropertyType == typeof(bool))
                        {
                            byte[] write = new byte[length];
                            for (int i = 0; i < length; i++)
                            {
                                write[i] = (byte)((bool)valueProperty.GetValue(((Array)item).GetValue(i) ?? Activator.CreateInstance(elementType)!)! ? 1 : 0);
                            }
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
                    // 非数组
                    else
                    {
                        PropertyInfo valueProperty = type.GetProperty("Value")!;

                        if (valueProperty.PropertyType == typeof(bool))
                        {
                            // 转为字节数组
                            result[startAdr] = (byte)((bool)valueProperty.GetValue(item)! ? 1 : 0);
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

                if (sourceType.Namespace is "InovanceHelper")
                {
                    int start = 0;
                    int length = 1;

                    if (source is Array)
                    {
                        length = ((Array)source).Length;
                    }

                    for (int i = 0; i < length; i++)
                    {
                        object obj;

                        if (source is Array array)
                        {
                            obj = array.GetValue(i)!;
                            sourceType = obj.GetType();
                        }
                        else
                        {
                            obj = source;
                        }

                        if (obj is PlcPoint point)
                        {
                            obj = point.Value!;
                            sourceType = obj.GetType();
                        }

                        PropertyInfo valueProperty = sourceType.GetProperty("Value")!;
                        object item = valueProperty.GetValue(obj)!;

                        if (valueProperty.PropertyType == typeof(bool))
                        {
                            // 转为字节数组
                            result[start++] = (byte)((bool)item ? 1 : 0);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            byte[] write = (byte[])item;
                            Array.Copy(write, 0, result, start, write.Length);
                            start += write.Length;
                        }
                        else
                        {
                            result[start++] = valueProperty.PropertyType == typeof(sbyte) ? (byte)(sbyte)item : (byte)item;
                        }
                    }
                }
                else
                {
                    // 偏移量
                    int offset = 0;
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
                            // 获取地址类型和偏移量
                            (uint, uint) typeAndOffset = GetAddressTypeAndOffset($"{typeOffset.GetProperty("Offset")?.GetValue(attributeOffset)}");
                            // 起始地址
                            offset = (int)(ConvertAddressSizeByAddressType(typeAndOffset.Item1, typeAndOffset.Item2));

                            if (skip < 0)
                            {
                                skip = offset;
                            }
                        }
                        else
                        {
                            continue;
                        }

                        // 起始地址
                        int startAdr = offset - skip;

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
                                    byte[] write = new byte[length];
                                    for (int i = 0; i < length; i++)
                                    {
                                        write[i] = (byte)((bool)((Array)item).GetValue(i)! ? 1 : 0);
                                    }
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
                                    byte[][] bytes = ((short[])item).Select(x => BitConverter.GetBytes(x).ToArray()).ToArray();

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
                                    byte[][] bytes = ((int[])item).Select(x => BitConverter.GetBytes(x).ToArray()).ToArray();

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
                                    byte[][] bytes = ((long[])item).Select(x => BitConverter.GetBytes(x).ToArray()).ToArray();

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
                                    byte[][] bytes = ((ushort[])item).Select(x => BitConverter.GetBytes(x).ToArray()).ToArray();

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
                                    byte[][] bytes = ((uint[])item).Select(x => BitConverter.GetBytes(x).ToArray()).ToArray();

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
                                    byte[][] bytes = ((ulong[])item).Select(x => BitConverter.GetBytes(x).ToArray()).ToArray();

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
                                    byte[][] bytes = ((float[])item).Select(x => BitConverter.GetBytes(x).ToArray()).ToArray();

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
                                    byte[][] bytes = ((double[])item).Select(x => BitConverter.GetBytes(x).ToArray()).ToArray();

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
                                // 转为字节数组
                                result[startAdr] = (byte)((bool)item ? 1 : 0);
                            }
                            else if (type == typeof(string))
                            {
                                // 获取字符串类型特性
                                CustomAttributeData? attirbute = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "StringAttribute");
                                // 单字节字符串的场合
                                if ((int)(attirbute?.ConstructorArguments[0].Value ?? 0) == 0)
                                {
                                    // 获取长度
                                    int length = (int)(attirbute?.ConstructorArguments[1].Value ?? 80);
                                    // 设定值
                                    Array.Copy(System.Text.Encoding.ASCII.GetBytes($"{item}"), 0, result, startAdr, $"{item}".Length);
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
                                byte[] bytes = BitConverter.GetBytes((short)item).ToArray();
                                Array.Copy(bytes, 0, result, startAdr, bytes.Length);
                            }
                            else if (type == typeof(int))
                            {
                                byte[] bytes = BitConverter.GetBytes((int)item).ToArray();
                                Array.Copy(bytes, 0, result, startAdr, bytes.Length);
                            }
                            else if (type == typeof(long))
                            {
                                byte[] bytes = BitConverter.GetBytes((long)item).ToArray();
                                Array.Copy(bytes, 0, result, startAdr, bytes.Length);
                            }
                            else if (type == typeof(ushort))
                            {
                                byte[] bytes = BitConverter.GetBytes((ushort)item).ToArray();
                                Array.Copy(bytes, 0, result, startAdr, bytes.Length);
                            }
                            else if (type == typeof(uint))
                            {
                                byte[] bytes = BitConverter.GetBytes((uint)item).ToArray();
                                Array.Copy(bytes, 0, result, startAdr, bytes.Length);
                            }
                            else if (type == typeof(ulong))
                            {
                                byte[] bytes = BitConverter.GetBytes((ulong)item).ToArray();
                                Array.Copy(bytes, 0, result, startAdr, bytes.Length);
                            }
                            else if (type == typeof(float))
                            {
                                byte[] bytes = BitConverter.GetBytes((float)item).ToArray();
                                Array.Copy(bytes, 0, result, startAdr, bytes.Length);
                            }
                            else if (type == typeof(double))
                            {
                                byte[] bytes = BitConverter.GetBytes((double)item).ToArray();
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
                                byte[] write = new byte[length];
                                for (int i = 0; i < length; i++)
                                {
                                    write[i] = (byte)((bool)valueProperty.GetValue(((Array)item).GetValue(i))! ? 1 : 0);
                                }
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
                                // 转为字节数组
                                result[startAdr] = (byte)((bool)valueProperty.GetValue(item)! ? 1 : 0);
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
            }
            return result;
        }

        /// <summary>
        /// 获取起始地址
        /// </summary>
        /// <param name="sender">对象</param>
        /// <returns>(地址类型, 起始地址)</returns>
        public static (uint, uint) GetStartByteAddress(this object sender)
        {
            string startByteAdr = "MB0";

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

            return GetAddressTypeAndOffset(startByteAdr);
        }

        /// <summary>
        /// 获取字节长度
        /// </summary>
        /// <param name="source">对象</param>
        /// <returns>字节长度</returns>
        public static uint GetByteLength(this object source)
        {
            int length = 0;

            if (source is List<PlcPoint> list)
            {
                // 获取最后一个有效属性
                PlcPoint point = list.LastOrDefault(p => !string.IsNullOrEmpty(p.Offset))!;
                source = Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"InovanceHelper.{point.Type}")!)!;
                PropertyInfo property = source.GetType().GetProperty("Value")!;

                // 获取地址类型和偏移量
                (uint tagType, uint offset) = GetAddressTypeAndOffset(point.Offset);

                // 数组
                if (point.Type.ToUpper() != "STRING" && point.Length > 0)
                {
                    int count = point.Length ?? 1;
                    length = property.PropertyType.IsArray ? ((byte[])property.GetValue(source)!).Length * count : count;
                }
                // 非数组
                else
                {
                    length = property.PropertyType.IsArray ? ((byte[])property.GetValue(source)!).Length : 1;
                }
                length += (int)ConvertAddressSizeByAddressType(tagType, offset);
            }
            else if (source is PlcPoint point)
            {
                // 重新实例化对象
                source = Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"InovanceHelper.{point.Type}{((point.Type.ToUpper() != "STRING" && point.Length > 0) ? "[]" : "")}")!)!;

                Type typeSource = source.GetType();

                if (typeSource.IsArray)
                {
                    // 数组件数
                    int count = ((Array)source).Length;
                    // 获取值属性
                    PropertyInfo property = typeSource.GetElementType()!.GetProperty("Value")!;

                    length = property.PropertyType.IsArray ? ((byte[])property.GetValue(((Array)source).GetValue(0))!).Length * count : count;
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

                if (typeSource.Namespace == "InovanceHelper")
                {
                    if (typeSource.IsArray)
                    {
                        // 数组件数
                        int count = ((Array)source).Length;
                        // 获取值属性
                        PropertyInfo property = typeSource.GetElementType()!.GetProperty("Value")!;

                        length = property.PropertyType.IsArray ? ((byte[])property.GetValue(((Array)source).GetValue(0))!).Length * count : count;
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
                        length = ((Array)source).Length + 1;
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
                    string startByteAdr = "MB0";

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

                        // 获取地址类型和偏移量
                        (uint, uint) offset = GetAddressTypeAndOffset(startByteAdr);

                        // 获取值
                        object value = property.GetValue(source)!;
                        if (value is Array array)
                        {
                            // 获取类型
                            Type? type = Assembly.GetExecutingAssembly().GetType($"InovanceHelper.{property.PropertyType.Name}".TrimEnd('[', ']'));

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
                                    length = array.Length + 1;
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
                                    length = array.Length + 1;
                                }
                                else
                                {
                                    // 计算长度
                                    length = System.Runtime.InteropServices.Marshal.SizeOf(element) * array.Length;
                                }
                            }
                            length = (int)(ConvertAddressSizeByAddressType(offset.Item1, offset.Item2) + ConvertAddressSizeByAddressType(offset.Item1, (uint)length));
                        }
                        else if (value is bool || property.PropertyType.Name == "BOOL")
                        {
                            // 计算长度
                            length = (int)(ConvertAddressSizeByAddressType(offset.Item1, offset.Item2) + ConvertAddressSizeByAddressType(offset.Item1, 1));
                        }
                        else
                        {
                            PropertyInfo? propertyValue = property.PropertyType.GetProperty("Value");

                            if (propertyValue == null)
                            {
                                // 计算长度
                                length = (int)(ConvertAddressSizeByAddressType(offset.Item1, offset.Item2) +
                                    ConvertAddressSizeByAddressType(offset.Item1, (uint)Marshal.SizeOf(value.GetType())));
                            }
                            else if (propertyValue.PropertyType.IsArray)
                            {
                                byte[] bytes = (byte[])propertyValue.GetValue(value)!;
                                // 计算长度
                                length = (int)(ConvertAddressSizeByAddressType(offset.Item1, offset.Item2) + ConvertAddressSizeByAddressType(offset.Item1, (uint)bytes.Length));
                            }
                            else
                            {
                                // 计算长度
                                length = (int)(ConvertAddressSizeByAddressType(offset.Item1, offset.Item2) +
                                    ConvertAddressSizeByAddressType(offset.Item1, (uint)Marshal.SizeOf(propertyValue.PropertyType)));
                            }
                        }
                    }
                }
            }

            return (uint)length;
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
        /// 获取地址类型和偏移量
        /// </summary>
        /// <param name="address">地址</param>
        /// <returns>(地址类型, 偏移量)</returns>
        public static (uint, uint) GetAddressTypeAndOffset(string address)
        {
            TagsAddressType tagsAddressType = TagsAddressType.eMB;

            if (address.StartsWith("MW", StringComparison.OrdinalIgnoreCase))
            {
                tagsAddressType = TagsAddressType.eMW;
            }
            else if (address.StartsWith("MD", StringComparison.OrdinalIgnoreCase))
            {
                tagsAddressType = TagsAddressType.eMD;
            }
            else if (address.StartsWith("ML", StringComparison.OrdinalIgnoreCase))
            {
                tagsAddressType = TagsAddressType.eML;
            }

            return ((uint)tagsAddressType, uint.Parse(address[2..]));
        }

        /// <summary>
        /// 地址长度变换
        /// </summary>
        /// <param name="type">类型</param>
        /// <param name="size">长度</param>
        /// <returns>地址长度</returns>
        public static uint ConvertAddressSizeByAddressType(uint type, uint size)
        {
            return type switch
            {
                (uint)TagsAddressType.eMB => size,
                (uint)TagsAddressType.eMW => size * 2,
                (uint)TagsAddressType.eMD => size * 4,
                (uint)TagsAddressType.eML => size * 8,
                _ => 0u,
            };
        }

        /// <summary>
        /// 地址变换
        /// </summary>
        /// <param name="type">类型</param>
        /// <param name="size">长度</param>
        /// <returns></returns>
        public static string ConvertAddress(uint type, uint size)
        {
            return type switch
            {
                1 => $"MB{size}",
                2 => $"MW{size}",
                3 => $"MD{size}",
                4 => $"ML{size}",
                _ => $"{size}",
            };  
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
        public int Port { get; set; } = 502;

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
        /// 类型
        /// </summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>
        /// 名称
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 模式(标签: Tag; 地址: #Tag)
        /// </summary>
        public string Mode { get; set; } = string.Empty;
    }

    /// <summary>
    /// 异常类
    /// </summary>
    public class PacTagComException : Exception
    {
        /// <summary>
        /// 异常码
        /// </summary>
        public uint Code { get; set; } = PacTagCom.ERR_UNDEFINED;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="code">异常码</param>
        /// <param name="message">异常描述</param>
        public PacTagComException(uint code, string message) : base(message)
        {
            Code = code;
        }
    }
}
