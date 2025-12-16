using PLCConnecter;
using PLCConnecter.Profinet.Melsec;
using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using System.Xml.Linq;

namespace MelsecHelper
{
    public static class McNet
    {
        /// <summary>
        /// 设备连接器
        /// </summary>
        private static ConcurrentDictionary<string, MelsecMcNet> plc = new ConcurrentDictionary<string, MelsecMcNet>();

        /// <summary>
        /// 设备连接状态
        /// </summary>
        private static readonly ConcurrentDictionary<string, bool> isConnected = new ConcurrentDictionary<string, bool>();

        /// <summary>
        /// 偏移地址特性名称
        /// </summary>
        public static string OffsetAttributeName = "PlcOffsetAttribute";

        /// <summary>
        /// 存储区域
        /// </summary>
        public static string DefaultArea => "D";

        /// <summary>
        /// 连接锁
        /// </summary>
        private static object lockOpen = new object();
        public static bool IsLockOpen { get; set; } = false;

        /// <summary>
        /// 判断设备连接状态
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <returns>True：连接中 False：未连接</returns>
        /// <exception cref="Exception">异常</exception>
        public static bool IsConnected(string terminal)
        {
            return isConnected.ContainsKey(terminal) && isConnected[terminal];
        }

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
        /// 连接设备
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <returns>连接状态</returns>
        public static bool Connect(string terminal, bool isRetry = false)
        {
            // 连接状态
            bool isSuccess = IsConnected(terminal);

            // 未连接的场合
            if (!isSuccess)
            {
                if (isRetry)
                {
                    Thread.Sleep(1000);
                }

                MelsecMcNet connector = plc[terminal];
                isSuccess = Connect(connector.IpAddress, connector.Port, terminal);
            }

            return isSuccess;
        }

        /// <summary>
        /// 连接设备
        /// </summary>
        /// <param name="ip">地址</param>
        /// <param name="port">端口</param>
        /// <param name="terminal">设备</param>
        /// <returns>连接状态</returns>
        public static bool Connect(string ip, int port, string terminal)
        {
            MelsecMcNet connector;
            bool isSuccess;

            if (port <= 0)
            {
                port = 6000;
            }

            if (IsLockOpen)
            {
                lock (lockOpen)
                {
                    // 连接设备
                    connector = new MelsecMcNet(ip, port);
                    isSuccess = connector.ConnectServer().IsSuccess;
                }
            }
            else
            {
                // 连接设备
                connector = new MelsecMcNet(ip, port);
                isSuccess = connector.ConnectServer().IsSuccess;
            }

            // 设备不存在追加
            if (!plc.ContainsKey(terminal))
            {
                if (isSuccess)
                {
                    plc.TryAdd(terminal, connector);
                    isConnected.TryAdd(terminal, isSuccess);
                }
            }
            // 设备存在变更
            else
            {
                plc[terminal] = connector;
                isConnected[terminal] = isSuccess;
            }
            connector.EnableWriteBitToWordRegister = true;

            return isSuccess;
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
            MelsecMcNet? connector = null;

            // 移除设备
            if (plc.Remove(terminal, out connector))
            {
                // 断开连接
                connector.ConnectClose();
                connector.Dispose();
            }

            return connector is null ? null : (connector.IpAddress, connector.Port);
        }

        /// <summary>
        /// 读取数据
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="type"></param>
        /// <param name="address">地址</param>
        /// <param name="size">长度</param>
        /// <returns>PLC数据</returns>
        /// <exception cref="Exception">异常</exception>
        public static object? Read(string terminal, string ip, int port, Type type, string address, ushort size = 1)
        {
            // 返回值
            object? result = null;
            // 读取值
            byte[] bytes = new byte[size];

            if (!IsConnected(terminal))
            {
                _ = Connect(ip, port, terminal);
            }

            // 数组的场合
            if (size > 1 && type != typeof(STRING))
            {
                Type typeArray = Assembly.GetExecutingAssembly().GetType($"{type.FullName}[]")!;
                // 创建实例
                result = Activator.CreateInstance(typeArray, size)!;
                // 实例化数组元素
                object element = Activator.CreateInstance(type)!;

                if (type == typeof(BOOL))
                {
                    object read = plc[terminal].ReadBool(address.Contains('.') ? address : $"{address}.0", size).Content;
                    for (int i = 0; i < size; i++)
                    {
                        if (i > 0)
                        {
                            // 实例化数组元素
                            element = Activator.CreateInstance(type)!;
                        }

                        // 设定值
                        type.GetProperty("Value")!.SetValue(element, read is bool[] array ? array[i] : ((short[])read)[i] == 1);
                        // 设定数组元素值
                        ((Array)result).SetValue(element, i);
                    }
                }
                else if (type == typeof(BYTE) || type == typeof(CHAR))
                {
                    if (address[0] == 'M')
                    {
                        bool[] bitArray = plc[terminal].ReadBool(address, (ushort)(size * 8)).Content;

                        for (int i = 0; i < size; i++)
                        {
                            if (i > 0)
                            {
                                // 实例化数组元素
                                element = Activator.CreateInstance(type)!;
                            }

                            byte read = 0;
                            for (int j = 0; j < 8; j++)
                            {
                                if (bitArray[i * 8 + j])
                                {
                                    read |= (byte)(1 << j);
                                }
                            }
                            // 设定值
                            type.GetProperty("Value")!.SetValue(element, read);
                            // 设定数组元素值
                            ((Array)result).SetValue(element, i);
                        }
                    }
                    else
                    {
                        // 读取值
                        short[] read = plc[terminal].ReadInt16(address, size).Content;
                        for (int i = 0; i < size; i++)
                        {
                            if (i > 0)
                            {
                                // 实例化数组元素
                                element = Activator.CreateInstance(type)!;
                            }
                            // 设定值
                            type.GetProperty("Value")!.SetValue(element, (byte)(short)read[i]);
                            // 设定数组元素值
                            ((Array)result).SetValue(element, i);
                        }
                    }
                }
                else if (type == typeof(INT))
                {
                    // 读取值
                    short[] read = plc[terminal].ReadInt16(address, size).Content;
                    for (int i = 0; i < size; i++)
                    {
                        if (i > 0)
                        {
                            // 实例化数组元素
                            element = Activator.CreateInstance(type)!;
                        }
                        // 设定值
                        type.GetProperty("Dec")!.SetValue(element, read[i]);
                        // 设定数组元素值
                        ((Array)result).SetValue(element, i);
                    }
                }
                else if (type == typeof(DINT) || type == typeof(TIME))
                {
                    // 读取值
                    int[] read = plc[terminal].ReadInt32(address, size).Content;
                    for (int i = 0; i < size; i++)
                    {
                        if (i > 0)
                        {
                            // 实例化数组元素
                            element = Activator.CreateInstance(type)!;
                        }
                        // 设定值
                        type.GetProperty("Dec")!.SetValue(element, read[i]);
                        // 设定数组元素值
                        ((Array)result).SetValue(element, i);
                    }
                }
                else if (type == typeof(REAL))
                {
                    // 读取值
                    float[] read = plc[terminal].ReadFloat(address, size).Content;
                    for (int i = 0; i < size; i++)
                    {
                        if (i > 0)
                        {
                            // 实例化数组元素
                            element = Activator.CreateInstance(type)!;
                        }
                        // 设定值
                        type.GetProperty("Dec")!.SetValue(element, read[i]);
                        // 设定数组元素值
                        ((Array)result).SetValue(element, i);
                    }
                }
                else if (type == typeof(WORD))
                {
                    // 读取值
                    ushort[] read = plc[terminal].ReadUInt16(address, size).Content;
                    for (int i = 0; i < size; i++)
                    {
                        if (i > 0)
                        {
                            // 实例化数组元素
                            element = Activator.CreateInstance(type)!;
                        }
                        // 设定值
                        type.GetProperty("Dec")!.SetValue(element, read[i]);
                        // 设定数组元素值
                        ((Array)result).SetValue(element, i);
                    }
                }
                else if (type == typeof(DWORD))
                {
                    // 读取值
                    uint[] read = plc[terminal].ReadUInt32(address, size).Content;
                    for (int i = 0; i < size; i++)
                    {
                        if (i > 0)
                        {
                            // 实例化数组元素
                            element = Activator.CreateInstance(type)!;
                        }
                        // 设定值
                        type.GetProperty("Dec")!.SetValue(element, read[i]);
                        // 设定数组元素值
                        ((Array)result).SetValue(element, i);
                    }
                }
                else
                {
                    throw new Exception("未知类型.");
                }
            }
            else
            {
                // 创建实例
                result = Activator.CreateInstance(type);

                if (type == typeof(BOOL))
                {
                    // 读取值
                    object? value = plc[terminal].ReadBool(address.Contains('.') ? address : $"{address}.0").Content;
                    // 设定值
                    type.GetProperty("Value")!.SetValue(result, value);
                }
                else if (type == typeof(BYTE) || type == typeof(CHAR))
                {
                    // 读取值
                    object? value = plc[terminal].ReadInt16(address).Content;
                    // 设定值
                    type.GetProperty("Value")!.SetValue(result, (byte)(short)value);
                }
                else if (type == typeof(INT))
                {
                    // 读取值
                    object? value = plc[terminal].ReadInt16(address).Content;
                    // 设定值
                    type.GetProperty("Dec")!.SetValue(result, value);
                }
                else if (type == typeof(DINT) || type == typeof(TIME))
                {
                    // 读取值
                    object? value = plc[terminal].ReadInt32(address).Content;
                    // 设定值
                    type.GetProperty("Dec")!.SetValue(result, value);
                }
                else if (type == typeof(REAL))
                {
                    // 读取值
                    object? value = plc[terminal].ReadFloat(address).Content;
                    // 设定值
                    type.GetProperty("Dec")!.SetValue(result, value);
                }
                else if (type == typeof(WORD))
                {
                    // 读取值
                    object? value = plc[terminal].ReadUInt16(address).Content;
                    // 设定值
                    type.GetProperty("Dec")!.SetValue(result, value);
                }
                else if (type == typeof(DWORD))
                {
                    // 读取值
                    object? value = plc[terminal].ReadUInt32(address).Content;
                    // 设定值
                    type.GetProperty("Dec")!.SetValue(result, value);
                }
                else if (type == typeof(STRING))
                {
                    // 读取值
                    object? value = plc[terminal].ReadString(address, (ushort)((size + 1) / 2)).Content;
                    // 设定值
                    type.GetProperty("String")!.SetValue(result, value);
                }
                else
                {
                    throw new Exception("未知类型.");
                }
            }

            return result;
        }
        public static async Task<object?> ReadAsync(string terminal, string ip, int port, Type type, string address, ushort size = 1)
            => await Task.Run(() => Read(terminal, ip, port, type, address, size)).ConfigureAwait(false);

        /// <summary>
        /// 读取数据
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="address">地址</param>
        /// <param name="length">长度</param>
        /// <returns>PLC数据</returns>
        public static byte[] Read(string terminal, string ip, int port, string address, ushort length)
        {
            if (!IsConnected(terminal))
            {
                _ = Connect(ip, port, terminal);
            }

            OperateResult<byte[]> operateResult = read(terminal, address, (ushort)(length < 1 ? 1 : length));

            if (!operateResult.IsSuccess)
            {
                throw new Exception(operateResult.Message);
            }
            return operateResult.Content;
        }
        public static async Task<byte[]> ReadAsync(string terminal, string ip, int port, string address, ushort length)
        {
            if (!IsConnected(terminal))
            {
                _ = Connect(ip, port, terminal);
            }

            OperateResult<byte[]> operateResult = await readAsync(terminal, address, (ushort)(length < 1 ? 1 : length));

            if (!operateResult.IsSuccess)
            {
                throw new Exception(operateResult.Message);
            }
            return operateResult.Content;
        }

        /// <summary>
        /// 读取数据
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="address">地址</param>
        /// <param name="length">读取长度</param>
        /// <returns>读取结果</returns>
        private static OperateResult<byte[]> read(string terminal, string address, ushort length)
        {
            OperateResult<byte[]> operateResult = plc[terminal].Read(address, length);

            // 未连接的场合，尝试再次连接
            if (!operateResult.IsSuccess || operateResult.ErrorCode < 0)
            {
                isConnected[terminal] = Connect(terminal, true);
                operateResult = plc[terminal].Read(address, length);
            }

            // 取得连接状态
            return operateResult;
        }
        private static async Task<OperateResult<byte[]>> readAsync(string terminal, string address, ushort length)
        {
            OperateResult<byte[]> operateResult = await plc[terminal].ReadAsync(address, length);

            // 未连接的场合，尝试再次连接
            if (!operateResult.IsSuccess || operateResult.ErrorCode < 0)
            {
                isConnected[terminal] = Connect(terminal, true);
                operateResult = await plc[terminal].ReadAsync(address, length);
            }

            // 取得连接状态
            return operateResult;
        }

        /// <summary>
        /// 写入数据
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="address">地址</param>
        /// <param name="value">设定内容</param>
        /// <returns>(是否成功, 消息)</returns>
        public static (bool, string) Write(string terminal, string ip, int port, string address, object value)
        {
            // 写入状态
            bool isSuccess;
            // 写入内容
            string content;

            if (!IsConnected(terminal))
            {
                _ = Connect(ip, port, terminal);
            }

            try
            {
                // 写入内容
                OperateResult operateResult = write(terminal, address, value);
                isSuccess = operateResult.IsSuccess;
                content = $"{address}: {operateResult.Message}";
            }
            catch (Exception ex)
            {
                // 数据转换异常信息
                isSuccess = false;
                content = ex.Message;
            }

            return (isSuccess, content);
        }
        public static async Task<(bool, string)> WriteAsync(string terminal, string ip, int port, string address, object value)
            => await Task.Run(() => Write(terminal, ip, port, address, value)).ConfigureAwait(false);

        /// <summary>
        /// 写入数据
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="address">地址</param>
        /// <param name="value">设定内容</param>
        /// <returns>(是否成功, 消息)</returns>
        public static (bool, string) Write(string terminal, string address, object value)
        {
            // 写入状态
            bool isSuccess;
            // 写入内容
            string content;

            if (!IsConnected(terminal))
            {
                _ = Connect(terminal);
            }

            try
            {
                // 写入内容
                OperateResult operateResult = write(terminal, address, value);
                isSuccess = operateResult.IsSuccess;
                content = $"{address}: {operateResult.Message}";
            }
            catch (Exception ex)
            {
                // 数据转换异常信息
                isSuccess = false;
                content = ex.Message;
            }

            return (isSuccess, content);
        }
        public static async Task<(bool, string)> WriteAsync(string terminal, string address, object value)
            => await Task.Run(() => Write(terminal, address, value)).ConfigureAwait(false);

        /// <summary>
        /// 写入数据
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="address">地址</param>
        /// <param name="value">设定内容</param>
        /// <returns>(是否成功, 消息)</returns>
        public static (bool, StringBuilder) Write(string terminal, string ip, int port, string[] address, object[] value)
        {
            // 写入状态
            bool isSuccess = true;
            // 写入内容
            StringBuilder content = new StringBuilder();

            if (!IsConnected(terminal))
            {
                _ = Connect(ip, port, terminal);
            }

            for (int i = 0; i < address.Length; i++)
            {
                try
                {
                    // 写入内容
                    OperateResult operateResult = write(terminal, address[i], value[i]);

                    if (!operateResult.IsSuccess)
                    {
                        isSuccess = operateResult.IsSuccess;
                        content.AppendLine($"{address[i]}: {operateResult.Message}");
                    }
                }
                catch (Exception ex)
                {
                    // 数据转换异常信息
                    isSuccess = false;
                    content.AppendLine($"{address[i]}: {ex.Message}");
                }
            }

            return (isSuccess, content);
        }
        public static async Task<(bool, StringBuilder)> WriteAsync(string terminal, string ip, int port, string[] address, object[] value)
            => await Task.Run(() => Write(terminal, ip, port, address, value)).ConfigureAwait(false);

        /// <summary>
        /// 写入数据
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="address">地址</param>
        /// <param name="value">设定内容</param>
        /// <returns>(是否成功, 消息)</returns>
        public static (bool, StringBuilder) Write(string terminal, string[] address, object[] value)
        {
            // 写入状态
            bool isSuccess = true;
            // 写入内容
            StringBuilder content = new StringBuilder();

            if (!IsConnected(terminal))
            {
                _ = Connect(terminal);
            }

            for (int i = 0; i < address.Length; i++)
            {
                try
                {
                    // 写入内容
                    OperateResult operateResult = write(terminal, address[i], value[i]);

                    if (!operateResult.IsSuccess)
                    {
                        isSuccess = operateResult.IsSuccess;
                        content.AppendLine($"{address[i]}: {operateResult.Message}");
                    }
                }
                catch (Exception ex)
                {
                    // 数据转换异常信息
                    isSuccess = false;
                    content.AppendLine($"{address[i]}: {ex.Message}");
                }
            }

            return (isSuccess, content);
        }
        public static async Task<(bool, StringBuilder)> WriteAsync(string terminal, string[] address, object[] value)
            => await Task.Run(() => Write(terminal, address, value)).ConfigureAwait(false);

        /// <summary>
        /// 写入数据
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="address">地址</param>
        /// <param name="value">设定内容</param>
        /// <returns>设定状态</returns>
        private static OperateResult write(string terminal, string address, object value)
        {
            OperateResult operateResult = new OperateResult(StringResources.Language.NotSupportedFunction);
            Type type = value.GetType();
            
            if (type.Namespace == "System")
            {
                if (value is bool bitValue)
                {
                    operateResult = address[0] != 'M' ?
                        plc[terminal].Write(address.Contains('.') ? address : $"{address}.0", bitValue ? 1 : 0) :
                        operateResult = plc[terminal].Write(address, bitValue);
                }
                if (value is bool[] bitArray)
                {
                    operateResult = address[0] != 'M' ?
                        plc[terminal].Write(address.Contains('.') ? address : $"{address}.0", bitArray.Select(b => b ? (short)1 : (short)0).ToArray()) :
                        operateResult = plc[terminal].Write(address, bitArray);
                }
                else if (value is short shortValue)
                {
                    operateResult = plc[terminal].Write(address, shortValue);
                }
                else if (value is short[] shortArray)
                {
                    operateResult = plc[terminal].Write(address, shortArray);
                }
                else if (value is int intValue)
                {
                    operateResult = plc[terminal].Write(address, intValue);
                }
                else if (value is int[] intArray)
                {
                    operateResult = plc[terminal].Write(address, intArray);
                }
                else if (value is float realValue)
                {
                    operateResult = plc[terminal].Write(address, realValue);
                }
                else if (value is float[] realArray)
                {
                    operateResult = plc[terminal].Write(address, realArray);
                }
                else if (value is ushort ushortValue)
                {
                    operateResult = plc[terminal].Write(address, ushortValue);
                }
                else if (value is ushort[] ushortArray)
                {
                    operateResult = plc[terminal].Write(address, ushortArray);
                }
                else if (value is uint uintValue)
                {
                    operateResult = plc[terminal].Write(address, uintValue);
                }
                else if (value is uint[] uintArray)
                {
                    operateResult = plc[terminal].Write(address, uintArray);
                }
                else if (value is string strValue)
                {
                    operateResult = plc[terminal].Write(address, strValue);
                }
            }
            else if (type.Namespace == "MelsecHelper")
            {
                if (value is object[] array)
                {
                    if (value is BOOL[] bitArray)
                    {
                        operateResult = address[0] != 'M' ?
                            plc[terminal].Write(address.Contains('.') ? address : $"{address}.0", bitArray.Select(b => b.Value).ToArray()) :
                            plc[terminal].Write(address, bitArray.Select(b => b.Value).ToArray());
                    }
                    else if (value is BYTE[] or CHAR[])
                    {
                        if (address[0] != 'M')
                        {
                            byte[][] bytes = [.. array.Select(x => new byte[] { (byte)type.GetElementType()!.GetProperty("Value")!.GetValue(x)!, 0 })];
                            int length = bytes.Sum(arr => arr.Length);
                            byte[] write = new byte[length];
                            int offset = 0;
                            foreach (byte[] item in bytes)
                            {
                                Buffer.BlockCopy(item, 0, write, offset, item.Length);
                                offset += item.Length;
                            }
                            operateResult = plc[terminal].Write(address, write);
                        }
                        else
                        {
                            byte[] bytes = [.. array.Select(x => (byte)type.GetElementType()!.GetProperty("Value")!.GetValue(x)!)];
                            BitArray boolArray = new BitArray(bytes);
                            bool[] write = new bool[boolArray.Length];
                            boolArray.CopyTo(write, 0);
                            operateResult = plc[terminal].Write(address, write);
                        }
                    }
                    else
                    {
                        byte[][] bytes = array.Select(x => (byte[])type.GetElementType()!.GetProperty("Value")!.GetValue(x)!).ToArray();
                        int length = bytes.Sum(arr => arr.Length);
                        byte[] write = new byte[length];
                        int offset = 0;
                        foreach (byte[] item in bytes)
                        {
                            Buffer.BlockCopy(item, 0, write, offset, item.Length);
                            offset += item.Length;
                        }
                        operateResult = plc[terminal].Write(address, write);
                    }
                }
                else if (address[0] != 'M' && value is BOOL bitValue)
                {
                    operateResult = plc[terminal].Write(address.Contains('.') ? address : $"{address}.0", bitValue.Value);
                }
                else if (address[0] != 'M' && value is BYTE byteValue)
                {
                    operateResult = plc[terminal].Write(address, byteValue.Value);
                }
                else if (address[0] != 'M' && value is CHAR charValue)
                {
                    operateResult = plc[terminal].Write(address, charValue.Value);
                }
                else
                {
                    object? write = type.GetProperty("Value")!.GetValue(value);

                    if (write is bool bit)
                    {
                        operateResult = plc[terminal].Write(address, bit);
                    }
                    else if (write is byte or char)
                    {
                        bool[] bitArray = new bool[8];
                        for (int i = 0; i < 8; i++)
                        {
                            bitArray[7 - i] = ((byte)write & (1 << (7 - i))) != 0;
                        }
                        operateResult = plc[terminal].Write(address, bitArray);
                    }
                    else
                    {
                        operateResult = plc[terminal].Write(address, (byte[])write!);
                    }   
                }
            }

            // 未连接的场合，尝试再次连接
            if (!operateResult.IsSuccess && operateResult.ErrorCode < 0)
            {
                isConnected[terminal] = Connect(terminal, true);
                operateResult = plc[terminal].Write(address, true);
            }

            return operateResult;
        }

        /// <summary>
        /// 转换CIP类型
        /// </summary>
        /// <param name="type">类型</param>
        /// <returns>CIP类型</returns>
        /// <exception cref="Exception">异常</exception>
        public static Type ConvertToType(string type)
        {
            Type result = type switch
            {
                "BOOL" => typeof(BOOL),
                "BYTE" => typeof(BYTE),
                "CHAR" => typeof(CHAR),
                "INT" => typeof(INT),
                "DINT" => typeof(DINT),
                "REAL" => typeof(REAL),
                "WORD" => typeof(WORD),
                "DWORD" => typeof(DWORD),
                "TIME" => typeof(TIME),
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
        public static object ChangeType(string value, string type, int display = 0, int size = 1)
            => Unities.ChangeType(value, type, display, size);

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="source">源对象</param>
        /// <param name="from">字节数组</param>
        /// <param name="area">存储区域</param>
        public static void FromBytes(this object source, byte[] from, string? area = null)
        {
            if ("M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase))
            {
                source.FromBytesM(from);
            }
            else
            {
                source.FromBytes(from);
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
                        if (point.Type.ToUpper() != "STRING")
                        {
                            // 重新实例化对象
                            point.Value = point.Length > 0 ?
                                Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"MelsecHelper.{point.Type}[]")!, point.Length)! :
                                Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"MelsecHelper.{point.Type}")!)!;
                        }
                        else
                        {
                            point.Value = new STRING { Size = point.Length ?? 255 };
                        }
                    }

                    object item = point.Value;
                    Type type = item.GetType();

                    // 起始地址
                    offset = float.Parse(point.Offset);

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
                                byte read = from[startAdr * 2 + (i / 8)];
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
                                Array.Copy(from, startAdr * 2 + i * read.Length, read, 0, read.Length);
                                // 设定属性值
                                wirteProperty.SetValue(element, read);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                        // BYTE、CHAR
                        else
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 读取值
                                byte read = from[startAdr * 2 + i * 2];
                                // 设定属性值
                                wirteProperty.SetValue(element, read);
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
                            string[] bitOffset = $"{point.Offset}".Split('.');
                            // 获取BOOL偏移量
                            int idx = bitOffset.Length > 1 ? int.Parse(bitOffset[1]) : 0;
                            // 类型变换
                            BitArray bitArray = new BitArray(new byte[] { from[startAdr * 2 + idx / 8] });
                            // 设定值
                            valueProperty.SetValue(item, bitArray[idx % 8]);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            // 获取字节长度
                            byte[] write = (byte[])valueProperty.GetValue(item)!;
                            // 设定值
                            Array.Copy(from, startAdr * 2, write, 0, write.Length);
                            valueProperty.SetValue(item, write);
                        }
                        // BYTE、CHAR
                        else
                        {
                            // 实例化
                            byte write = from[startAdr * 2];
                            // 设定值
                            valueProperty.SetValue(item, write);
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
                string strOffset = "0";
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
                        strOffset = $"{typeOffset.GetProperty("Offset")?.GetValue(attributeOffset)}";
                        offset = float.Parse(strOffset);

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
                            string[] bitOffset = $"{strOffset}".Split('.');
                            // 获取BOOL偏移量
                            int idx = bitOffset.Length > 1 ? int.Parse(bitOffset[1]) : 0;
                            // 类型变换
                            BitArray bitArray = new BitArray(new byte[] { from[startAdr * 2 + idx / 8] });
                            // 设定值
                            property.SetValue(source, bitArray[idx % 8]);
                        }
                        else if (type == typeof(bool[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 读取值(每8个bool值作为1个byte)
                                byte read = from[startAdr * 2 + (i / 8)];
                                BitArray bitArray = new BitArray(new byte[] { read });
                                // 设定数组元素
                                ((Array)item).SetValue(bitArray[i % 8], i);
                            }
                        }
                        else if (type == typeof(byte) || type == typeof(char))
                        {
                            // 设定值
                            property.SetValue(source, from[startAdr * 2]);
                        }
                        else if (type == typeof(short))
                        {
                            // 实例化
                            byte[] read = new byte[2];
                            // 类型变换
                            Array.Copy(from, startAdr * 2, read, 0, read.Length);
                            short value = BitConverter.ToInt16(read.ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(byte[]) || type == typeof(char[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 设定值
                                ((Array)item).SetValue(from[startAdr * 2 + i * 2], i);
                            }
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
                                Array.Copy(from, startAdr * 2 + i * read.Length, read, 0, read.Length);
                                short value = BitConverter.ToInt16(read.ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                            }
                        }
                        else if (type == typeof(ushort))
                        {
                            // 实例化
                            byte[] read = new byte[2];
                            // 类型变换
                            Array.Copy(from, startAdr * 2, read, 0, read.Length);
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
                                Array.Copy(from, startAdr * 2 + i * read.Length, read, 0, read.Length);
                                ushort value = BitConverter.ToUInt16(read.ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                            }
                        }
                        else if (type == typeof(int))
                        {
                            // 实例化
                            byte[] read = new byte[4];
                            // 类型变换
                            Array.Copy(from, startAdr * 2, read, 0, read.Length);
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
                                Array.Copy(from, startAdr * 2 + i * read.Length, read, 0, read.Length);
                                int value = BitConverter.ToInt32(read.ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                            }
                        }
                        else if (type == typeof(uint))
                        {
                            // 实例化
                            byte[] read = new byte[4];
                            // 类型变换
                            Array.Copy(from, startAdr * 2, read, 0, read.Length);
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
                                Array.Copy(from, startAdr * 2 + i * read.Length, read, 0, read.Length);
                                uint value = BitConverter.ToUInt32(read .ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
                            }
                        }
                        else if (type == typeof(float))
                        {
                            // 实例化
                            byte[] read = new byte[4];
                            // 类型变换
                            Array.Copy(from, startAdr * 2, read, 0, read.Length);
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
                                Array.Copy(from, startAdr * 2 + i * read.Length, read, 0, read.Length);
                                float value = BitConverter.ToSingle(read.ToArray(), 0);
                                // 设定值
                                ((Array)item).SetValue(value, i);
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
                                int length = (int)(attirbute?.ConstructorArguments[1].Value ?? 255);
                                // 实例化
                                byte[] write = new byte[length];
                                // 类型变换
                                Array.Copy(from, startAdr * 2, write, 0, length);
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
                                byte read = from[startAdr * 2 + (i / 8)];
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
                                Array.Copy(from, startAdr * 2 + i * read.Length, read, 0, read.Length);
                                // 设定属性值
                                wirteProperty.SetValue(element, read);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                        // BYTE、CHAR
                        else
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 读取值
                                byte read = from[startAdr * 2 + i * 2];
                                // 设定属性值
                                wirteProperty.SetValue(element, read);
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
                            string[] bitOffset = $"{strOffset}".Split('.');
                            // 获取BOOL偏移量
                            int idx = bitOffset.Length > 1 ? int.Parse(bitOffset[1]) : 0;
                            // 类型变换
                            BitArray bitArray = new BitArray(new byte[] { from[startAdr * 2 + idx / 8] });
                            // 设定值
                            valueProperty.SetValue(item, bitArray[idx % 8]);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            // 获取字节长度
                            byte[] write = (byte[])valueProperty.GetValue(item)!;
                            // 设定值
                            Array.Copy(from, startAdr * 2, write, 0, write.Length);
                            valueProperty.SetValue(item, write);
                        }
                        // BYTE、CHAR
                        else
                        {
                            // 实例化
                            byte write = from[startAdr * 2];
                            // 设定值
                            valueProperty.SetValue(item, write);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="source">源对象</param>
        /// <param name="from">字节数组</param>
        public static void FromBytesM(this object source, byte[] from)
        {
            BitArray bitArray = new BitArray(from);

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
                        // 重新实例化对象
                        point.Value = point.Type.ToUpper() != "STRING" && point.Length > 0 ?
                            Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"MelsecHelper.{point.Type}[]")!, point.Length)! :
                            Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"MelsecHelper.{point.Type}")!)!;
                    }

                    object item = point.Value;
                    Type type = item.GetType();

                    // 起始地址
                    offset = int.Parse(point.Offset);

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
                        PropertyInfo readProperty = elementType.GetProperty("Value")!;

                        if (readProperty.PropertyType == typeof(bool))
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定数组元素
                                readProperty.SetValue(element, bitArray[startAdr + i]);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                        else if (readProperty.PropertyType.IsArray)
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 读取值
                                byte[] read = (byte[])readProperty.GetValue(element)!;

                                for (int j = 0; j < read.Length; j++)
                                {
                                    for (int k = 0; k < 8; k++)
                                    {
                                        if (bitArray[startAdr + i * read.Length * 8 + j * 8 + k])
                                        {
                                            read[j] |= (byte)(1 << k);
                                        }
                                    }
                                }
                                // 设定属性值
                                readProperty.SetValue(element, read);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                        // BYTE、CHAR
                        else
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 读取值
                                byte read = 0;
                                for (int j = 0; j < 8; j++)
                                {
                                    if (bitArray[startAdr + i * 8 + j])
                                    {
                                        read |= (byte)(1 << j);
                                    }
                                }

                                // 设定属性值
                                readProperty.SetValue(element, read);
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
                            valueProperty.SetValue(item, bitArray[startAdr]);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            // 获取字节长度
                            byte[] read = (byte[])valueProperty.GetValue(item)!;
                            // 设定值
                            for (int i = 0; i < read.Length; i++)
                            {
                                read[i] = 0;
                                for (int j = startAdr; j <= startAdr + 8; j++)
                                {
                                    if (bitArray[i * 8 + j])
                                    {
                                        read[i] |= (byte)(1 << (j - startAdr));
                                    }
                                }
                            }
                            valueProperty.SetValue(item, read);
                        }
                        // BYTE、CHAR
                        else
                        {
                            byte read = 0;
                            for (int i = 0; i < 8; i++)
                            {
                                if (bitArray[startAdr + i])
                                {
                                    read |= (byte)(1 << i);
                                }
                            }
                            // 设定值
                            valueProperty.SetValue(item, read);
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
                            // 设定值
                            property.SetValue(source, bitArray[startAdr]);
                        }
                        else if (type == typeof(bool[]))
                        {
                            // 获取数组个数
                            int size = ((Array)item).Length;
                            for (int i = 0; i < size; i++)
                            {
                                // 设定数组元素值
                                ((Array)item).SetValue(bitArray[startAdr + i], i);
                            }
                        }
                        else if (type == typeof(byte) || type == typeof(char))
                        {
                            byte read = 0;
                            for (int i = 0; i < 8; i++)
                            {
                                if (bitArray[startAdr + i])
                                {
                                    read |= (byte)(1 << i);
                                }
                            }
                            // 设定值
                            property.SetValue(source, read);
                        }
                        else if (type == typeof(byte[]) || type == typeof(char[]))
                        {
                            for (int i = 0; i < ((Array)item).Length; i++)
                            {
                                byte read = 0;
                                for (int j = 0; j < 8; j++)
                                {
                                    if (bitArray[startAdr + i * 8 + j])
                                    {
                                        read |= (byte)(1 << j);
                                    }
                                }
                                // 设定值
                                ((Array)item).SetValue(read, i);
                            }
                        }
                        else if (type == typeof(short))
                        {
                            // 实例化
                            byte[] read = new byte[2];
                            // 类型变换
                            for (int i = 0; i < read.Length; i++)
                            {
                                read[i] = 0;
                                for (int j = startAdr; j <= startAdr + 8; j++)
                                {
                                    if (bitArray[i * 8 + j])
                                    {
                                        read[i] |= (byte)(1 << (j - startAdr));
                                    }
                                }
                            }
                            short value = BitConverter.ToInt16(read.ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(short[]))
                        {
                            for (int i = 0; i < ((Array)item).Length; i++)
                            {
                                // 实例化
                                byte[] read = new byte[2];
                                // 类型变换
                                for (int j = 0; j < read.Length; j++)
                                {
                                    for (int k = 0; k < 8; k++)
                                    {
                                        if (bitArray[startAdr + i * read.Length * 8 + j * 8 + k])
                                        {
                                            read[j] |= (byte)(1 << k);
                                        }
                                    }
                                }
                                // 设定值
                                short value = BitConverter.ToInt16(read.ToArray(), 0);
                                ((Array)item).SetValue(value, i);
                            }
                        }
                        else if (type == typeof(ushort))
                        {
                            // 实例化
                            byte[] read = new byte[2];
                            // 类型变换
                            for (int i = 0; i < read.Length; i++)
                            {
                                read[i] = 0;
                                for (int j = startAdr; j <= startAdr + 8; j++)
                                {
                                    if (bitArray[i * 8 + j])
                                    {
                                        read[i] |= (byte)(1 << (j - startAdr));
                                    }
                                }
                            }
                            ushort value = BitConverter.ToUInt16(read.ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(ushort[]))
                        {
                            for (int i = 0; i < ((Array)item).Length; i++)
                            {
                                // 实例化
                                byte[] read = new byte[2];
                                // 类型变换
                                for (int j = 0; j < read.Length; j++)
                                {
                                    for (int k = 0; k < 8; k++)
                                    {
                                        if (bitArray[startAdr + i * read.Length * 8 + j * 8 + k])
                                        {
                                            read[j] |= (byte)(1 << k);
                                        }
                                    }
                                }
                                // 设定值
                                ushort value = BitConverter.ToUInt16(read.ToArray(), 0);
                                ((Array)item).SetValue(value, i);
                            }
                        }
                        else if (type == typeof(int))
                        {
                            // 实例化
                            byte[] read = new byte[4];
                            // 类型变换
                            for (int i = 0; i < read.Length; i++)
                            {
                                read[i] = 0;
                                for (int j = startAdr; j <= startAdr + 8; j++)
                                {
                                    if (bitArray[i * 8 + j])
                                    {
                                        read[i] |= (byte)(1 << (j - startAdr));
                                    }
                                }
                            }
                            // 设定值
                            int value = BitConverter.ToInt32(read.ToArray(), 0);
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(int[]))
                        {
                            for (int i = 0; i < ((Array)item).Length; i++)
                            {
                                // 实例化
                                byte[] read = new byte[4];
                                // 类型变换
                                for (int j = 0; j < read.Length; j++)
                                {
                                    for (int k = 0; k < 8; k++)
                                    {
                                        if (bitArray[startAdr + i * read.Length * 8 + j * 8 + k])
                                        {
                                            read[j] |= (byte)(1 << k);
                                        }
                                    }
                                }
                                // 设定值
                                int value = BitConverter.ToInt32(read.ToArray(), 0);
                                ((Array)item).SetValue(value, i);
                            }
                        }
                        else if (type == typeof(uint))
                        {
                            // 实例化
                            byte[] read = new byte[4];
                            // 类型变换
                            for (int i = 0; i < read.Length; i++)
                            {
                                read[i] = 0;
                                for (int j = startAdr; j <= startAdr + 8; j++)
                                {
                                    if (bitArray[i * 8 + j])
                                    {
                                        read[i] |= (byte)(1 << (j - startAdr));
                                    }
                                }
                            }
                            uint value = BitConverter.ToUInt32(read.ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(uint[]))
                        {
                            for (int i = 0; i < ((Array)item).Length; i++)
                            {
                                // 实例化
                                byte[] read = new byte[4];
                                // 类型变换
                                for (int j = 0; j < read.Length; j++)
                                {
                                    for (int k = 0; k < 8; k++)
                                    {
                                        if (bitArray[startAdr + i * read.Length * 8 + j * 8 + k])
                                        {
                                            read[j] |= (byte)(1 << k);
                                        }
                                    }
                                }
                                // 设定值
                                uint value = BitConverter.ToUInt32(read.ToArray(), 0);
                                ((Array)item).SetValue(value, i);
                            }
                        }
                        else if (type == typeof(float))
                        {
                            // 实例化
                            byte[] read = new byte[4];
                            // 类型变换
                            for (int i = 0; i < read.Length; i++)
                            {
                                read[i] = 0;
                                for (int j = startAdr; j <= startAdr + 8; j++)
                                {
                                    if (bitArray[i * 8 + j])
                                    {
                                        read[i] |= (byte)(1 << (j - startAdr));
                                    }
                                }
                            }
                            float value = BitConverter.ToSingle(read.ToArray(), 0);
                            // 设定值
                            property.SetValue(source, value);
                        }
                        else if (type == typeof(float[]))
                        {
                            for (int i = 0; i < ((Array)item).Length; i++)
                            {
                                // 实例化
                                byte[] read = new byte[4];
                                // 类型变换
                                for (int j = 0; j < read.Length; j++)
                                {
                                    for (int k = 0; k < 8; k++)
                                    {
                                        if (bitArray[startAdr + i * read.Length * 8 + j * 8 + k])
                                        {
                                            read[j] |= (byte)(1 << k);
                                        }
                                    }
                                }
                                // 设定值
                                float value = BitConverter.ToSingle(read.ToArray(), 0);
                                ((Array)item).SetValue(value, i);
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
                                int length = (int)(attirbute?.ConstructorArguments[1].Value ?? 255);
                                // 实例化
                                byte[] read = new byte[length];

                                // 设定值
                                for (int i = 0; i < read.Length; i++)
                                {
                                    read[i] = 0;
                                    for (int j = startAdr; j <= startAdr + 8; j++)
                                    {
                                        if (bitArray[i * 8 + j])
                                        {
                                            read[i] |= (byte)(1 << (j - startAdr));
                                        }
                                    }
                                }

                                // 设定值
                                property.SetValue(source, System.Text.Encoding.ASCII.GetString(read, 0, length).TrimEnd('\0', ' '));
                            }
                        }
                    }
                    else if (type.IsArray)
                    {
                        // 获取数组长度
                        int length = ((Array)item).Length;
                        // 获取数组元素类型
                        Type elementType = type.GetElementType()!;
                        PropertyInfo readProperty = elementType.GetProperty("Value")!;

                        if (readProperty.PropertyType == typeof(bool))
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定数组元素
                                readProperty.SetValue(element, bitArray[startAdr + i]);
                                ((Array)item).SetValue(element, i);
                            }
                        }
                        else if (readProperty.PropertyType.IsArray)
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 读取值
                                byte[] read = (byte[])readProperty.GetValue(element)!;

                                for (int j = 0; j < read.Length; j++)
                                {
                                    for (int k = 0; k < 8; k++)
                                    {
                                        if (bitArray[startAdr + i * read.Length * 8 + j * 8 + k])
                                        {
                                            read[j] |= (byte)(1 << k);
                                        }
                                    }
                                }
                                // 设定属性值
                                readProperty.SetValue(element, read);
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
                                byte read = 0;
                                for (int j = 0; j < 8; j++)
                                {
                                    if (bitArray[startAdr + i * 8 + j])
                                    {
                                        read |= (byte)(1 << j);
                                    }
                                }
                                // 设定属性值
                                readProperty.SetValue(element, read);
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
                            valueProperty.SetValue(item, bitArray[startAdr]);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            // 获取字节长度
                            byte[] read = (byte[])valueProperty.GetValue(item)!;
                            // 设定值
                            for (int i = 0; i < read.Length; i++)
                            {
                                read[i] = 0;
                                for (int j = startAdr; j <= startAdr + 8; j++)
                                {
                                    if (bitArray[i * 8 + j])
                                    {
                                        read[i] |= (byte)(1 << (j - startAdr));
                                    }
                                }
                            }
                            valueProperty.SetValue(item, read);
                        }
                        // BYTE、CHAR
                        else
                        {
                            byte read = 0;
                            for (int i = 0; i < 8; i++)
                            {
                                if (bitArray[startAdr + i])
                                {
                                    read |= (byte)(1 << i);
                                }
                            }
                            // 设定值
                            valueProperty.SetValue(item, read);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="source">源对象</param>
        /// <param name="area">存储区域</param>
        /// <returns>字节数组</returns>
        public static byte[] ToBytes(this object source, string? area = null)
            => "M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase) ? ToBytesM(source) : ToBytes(source);

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="source">源对象</param>
        /// <returns>字节数组</returns>
        public static byte[] ToBytes(this object source)
        {
            byte[] result = new byte[(source.GetByteLength() - source.GetStartByteAddress()) * 2];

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
                        // 重新实例化对象
                        point.Value = point.Type.ToUpper() != "STRING" && point.Length > 0 ?
                            Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"MelsecHelper.{point.Type}[]")!, point.Length)! :
                            Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"MelsecHelper.{point.Type}")!)!;
                    }

                    object item = point.Value;
                    Type type = item.GetType();

                    // 起始地址
                    offset = int.Parse(point.Offset);

                    if (skip < 0)
                    {
                        skip = offset;
                    }

                    // 写入地址
                    int startAdr = (offset - skip) * 2;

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
                            for (int i = 0; i < length; i++)
                            {
                                result[startAdr + i * 2] = (byte)((bool)valueProperty.GetValue(((Array)item).GetValue(i) ?? Activator.CreateInstance(elementType)!)! ? 1 : 0);
                            }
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
                        else if (valueProperty.PropertyType == typeof(byte))
                        {
                            for (int i = 0; i < length; i++)
                            {
                                result[startAdr + i * 2] = (byte)valueProperty.GetValue(((Array)item).GetValue(i) ?? Activator.CreateInstance(elementType)!)!;
                            }
                        }
                    }
                    // 非数组
                    else
                    {
                        PropertyInfo valueProperty = type.GetProperty("Value")!;

                        if (valueProperty.PropertyType == typeof(bool))
                        {
                            result[startAdr] = (byte)((bool)valueProperty.GetValue(item)! ? 1 : 0);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            byte[] write = (byte[])valueProperty.GetValue(item)!;
                            Array.Copy(write, 0, result, startAdr, write.Length);
                        }
                        else if (valueProperty.PropertyType == typeof(byte))
                        {
                            result[startAdr] = (byte)valueProperty.GetValue(item)!;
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
                int offset = 0;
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
                        offset = int.Parse($"{typeOffset.GetProperty("Offset")?.GetValue(attributeOffset)}");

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
                    int startAdr = (offset - skip) * 2;

                    object item = property.GetValue(source)!;
                    Type type = item.GetType();

                    // 标准类型的场合
                    if (type.Namespace == "System")
                    {
                        if (item is bool bitValue)
                        {
                            result[startAdr] = (byte)(bitValue ? 1 : 0);
                        }
                        else if (item is bool[] bitArray)
                        {
                            for (int i = 0; i < bitArray.Length; i++)
                            {
                                result[startAdr + i * 2] = (byte)(bitArray[i] ? 1 : 0);
                            }
                        }
                        else if (item is byte byteValue)
                        {
                            result[startAdr] = (byte)item;
                        }
                        else if (item is byte[] byteArray)
                        {
                            for (int i = 0; i < byteArray.Length; i++)
                            {
                                result[startAdr + i * 2] = byteArray[i];
                            }
                        }
                        else if (item is char charValue)
                        {
                            result[startAdr] = (byte)charValue;
                        }
                        else if (item is char[] charArray)
                        {
                            for (int i = 0; i < charArray.Length; i++)
                            {
                                result[startAdr + i * 2] = (byte)charArray[i];
                            }
                        }
                        else if (item is short shortValue)
                        {
                            byte[] write = BitConverter.GetBytes(shortValue);
                            Array.Copy(write, 0, result, startAdr, write.Length);
                        }
                        else if (item is short[] shortArray)
                        {
                            for (int i = 0; i < shortArray.Length; i++)
                            {
                                byte[] write = BitConverter.GetBytes(shortArray[i]);
                                Array.Copy(write, 0, result, startAdr + i * write.Length, write.Length);
                            }
                        }
                        else if (item is ushort ushortValue)
                        {
                            byte[] write = BitConverter.GetBytes(ushortValue);
                            Array.Copy(write, 0, result, startAdr, write.Length);
                        }
                        else if (item is ushort[] ushortArray)
                        {
                            for (int i = 0; i < ushortArray.Length; i++)
                            {
                                byte[] write = BitConverter.GetBytes(ushortArray[i]);
                                Array.Copy(write, 0, result, startAdr + i * write.Length, write.Length);
                            }
                        }
                        else if (item is int intValue)
                        {
                            byte[] write = BitConverter.GetBytes(intValue);
                            Array.Copy(write, 0, result, startAdr, write.Length);
                        }
                        else if (item is int[] intArray)
                        {
                            for (int i = 0; i < intArray.Length; i++)
                            {
                                byte[] write = BitConverter.GetBytes(intArray[i]);
                                Array.Copy(write, 0, result, startAdr + i * write.Length, write.Length);
                            }
                        }
                        else if (item is uint uintValue)
                        {
                            byte[] write = BitConverter.GetBytes(uintValue);
                            Array.Copy(write, 0, result, startAdr, write.Length);
                        }
                        else if (item is uint[] uintArray)
                        {
                            for (int i = 0; i < uintArray.Length; i++)
                            {
                                byte[] write = BitConverter.GetBytes(uintArray[i]);
                                Array.Copy(write, 0, result, startAdr + i * write.Length, write.Length);
                            }
                        }
                        else if (item is float floatValue)
                        {
                            byte[] write = BitConverter.GetBytes(floatValue);
                            Array.Copy(write, 0, result, startAdr, write.Length);
                        }
                        else if (item is float[] floatArray)
                        {
                            for (int i = 0; i < floatArray.Length; i++)
                            {
                                byte[] write = BitConverter.GetBytes(floatArray[i]);
                                Array.Copy(write, 0, result, startAdr + i * write.Length, write.Length);
                            }
                        }
                        else if (item is string strValue)
                        {
                            // 获取字符串类型特性
                            CustomAttributeData? attirbute = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "StringAttribute");
                            // 单字节字符串的场合
                            if ((int)(attirbute?.ConstructorArguments[0].Value ?? 0) == 0)
                            {
                                byte[] read = System.Text.Encoding.ASCII.GetBytes(strValue);
                                Array.Copy(read, 0, result, startAdr, read.Length);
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
                                result[startAdr + i * 2] = (byte)((bool)wirteProperty.GetValue(((Array)item).GetValue(i) ?? Activator.CreateInstance(elementType)!)! ? 1 : 0);
                            }
                        }
                        else if (wirteProperty.PropertyType.IsArray)
                        {
                            for (int i = 0; i < length; i++)
                            {
                                byte[] write = (byte[])wirteProperty.GetValue(((Array)item).GetValue(i) ?? Activator.CreateInstance(elementType)!)!;
                                Array.Copy(write, 0, result, startAdr + i * write.Length, write.Length);
                            }
                        }
                        // BYTE、CHAR
                        else if (wirteProperty.PropertyType == typeof(byte))
                        {
                            for (int i = 0; i < length; i++)
                            {
                                result[startAdr + i * 2] = (byte)wirteProperty.GetValue(((Array)item).GetValue(i) ?? Activator.CreateInstance(elementType)!)!;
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
                            result[startAdr] = (byte)((bool)valueProperty.GetValue(item)! ? 1 : 0);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            byte[] write = (byte[])valueProperty.GetValue(item)!;
                            Array.Copy(write, 0, result, startAdr, write.Length);
                        }
                        // BYTE、CHAR
                        else if (valueProperty.PropertyType == typeof(byte))
                        {
                            result[startAdr] = (byte)valueProperty.GetValue(item)!;
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="source">源对象</param>
        /// <returns>字节数组</returns>
        public static byte[] ToBytesM(this object source)
        {
            BitArray bits = new BitArray((source.GetByteLength("M") - source.GetStartByteAddress()) * 16);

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
                        // 重新实例化对象
                        point.Value = point.Type.ToUpper() != "STRING" && point.Length > 0 ?
                            Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"MelsecHelper.{point.Type}[]")!, point.Length)! :
                            Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"MelsecHelper.{point.Type}")!)!;
                    }

                    object item = point.Value;
                    Type type = item.GetType();

                    // 起始地址
                    offset = int.Parse(point.Offset);

                    if (skip < 0)
                    {
                        skip = offset;
                    }

                    // 写入地址
                    int startAdr = offset - skip;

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
                                bits[startAdr + i] = (bool)wirteProperty.GetValue(((Array)item).GetValue(i) ?? Activator.CreateInstance(elementType)!)!;
                            }
                        }
                        else if (wirteProperty.PropertyType.IsArray)
                        {
                            for (int i = 0; i < length; i++)
                            {
                                BitArray write = new BitArray((byte[])wirteProperty.GetValue(((Array)item).GetValue(i) ?? Activator.CreateInstance(elementType)!)!);
                                for (int j = 0; j < write.Length; j++)
                                {
                                    bits[startAdr + i * write.Length + j] = write[j];
                                }
                            }
                        }
                        // BYTE、CHAR
                        else if (wirteProperty.PropertyType == typeof(byte))
                        {
                            for (int i = 0; i < length; i++)
                            {
                                BitArray write = new BitArray(new byte[] { (byte)wirteProperty.GetValue(((Array)item).GetValue(i) ?? Activator.CreateInstance(elementType)!)! });
                                for (int j = 0; j < write.Length; j++)
                                {
                                    bits[startAdr + i * write.Length + j] = write[j];
                                }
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
                            bits[startAdr] = (bool)valueProperty.GetValue(item)!;
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            BitArray write = new BitArray((byte[])valueProperty.GetValue(item)!);
                            for (int i = 0; i < write.Length; i++)
                            {
                                bits[startAdr + i] = write[i];
                            }
                        }
                        // BYTE、CHAR
                        else if (valueProperty.PropertyType == typeof(byte))
                        {
                            BitArray write = new BitArray(new byte[] { (byte)valueProperty.GetValue(item)! });
                            for (int i = 0; i < write.Length; i++)
                            {
                                bits[startAdr + i] = write[i];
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
                int offset = 0;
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
                        offset = int.Parse($"{typeOffset.GetProperty("Offset")?.GetValue(attributeOffset)}");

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
                        if (item is bool bitValue)
                        {
                            bits[startAdr] = bitValue;
                        }
                        else if (item is bool[] bitArray)
                        {
                            for (int i = 0; i < bitArray.Length; i++)
                            {
                                bits[startAdr + i] = bitArray[i];
                            }
                        }
                        else if (item is byte byteValue)
                        {
                            BitArray write = new BitArray(new byte[] { byteValue });
                            for (int i = 0; i < write.Length; i++)
                            {
                                bits[startAdr + i] = write[i];
                            }
                        }
                        else if (item is byte[] byteArray)
                        {
                            BitArray write = new BitArray(byteArray);
                            for (int i = 0; i < write.Length; i++)
                            {
                                bits[startAdr + i] = write[i];
                            }
                        }
                        else if (item is char charValue)
                        {
                            BitArray write = new BitArray(new byte[] { (byte)charValue });
                            for (int i = 0; i < write.Length; i++)
                            {
                                bits[startAdr + i] = write[i];
                            }
                        }
                        else if (item is char[] charArray)
                        {
                            BitArray write = new BitArray(charArray.Select(c => (byte)c).ToArray());
                            for (int i = 0; i < write.Length; i++)
                            {
                                bits[startAdr + i] = write[i];
                            }
                        }
                        else if (item is short shortValue)
                        {
                            BitArray write = new BitArray(BitConverter.GetBytes(shortValue));
                            for (int i = 0; i < write.Length; i++)
                            {
                                bits[startAdr + i] = write[i];
                            }
                        }
                        else if (item is short[] shortArray)
                        {
                            for (int i = 0; i < shortArray.Length; i++)
                            {
                                BitArray write = new BitArray(BitConverter.GetBytes(shortArray[i]));
                                for (int j = 0; j < write.Length; j++)
                                {
                                    bits[startAdr + i * write.Length + j] = write[j];
                                }
                            }
                        }
                        else if (item is ushort ushortValue)
                        {
                            BitArray write = new BitArray(BitConverter.GetBytes(ushortValue));
                            for (int i = 0; i < write.Length; i++)
                            {
                                bits[startAdr + i] = write[i];
                            }
                        }
                        else if (item is ushort[] ushortArray)
                        {
                            for (int i = 0; i < ushortArray.Length; i++)
                            {
                                BitArray write = new BitArray(BitConverter.GetBytes(ushortArray[i]));
                                for (int j = 0; j < write.Length; j++)
                                {
                                    bits[startAdr + i * write.Length + j] = write[j];
                                }
                            }
                        }
                        else if (item is int intValue)
                        {
                            BitArray write = new BitArray(BitConverter.GetBytes(intValue));
                            for (int i = 0; i < write.Length; i++)
                            {
                                bits[startAdr + i] = write[i];
                            }
                        }
                        else if (item is int[] intArray)
                        {
                            for (int i = 0; i < intArray.Length; i++)
                            {
                                BitArray write = new BitArray(BitConverter.GetBytes(intArray[i]));
                                for (int j = 0; j < write.Length; j++)
                                {
                                    bits[startAdr + i * write.Length + j] = write[j];
                                }
                            }
                        }
                        else if (item is uint uintValue)
                        {
                            BitArray write = new BitArray(BitConverter.GetBytes(uintValue));
                            for (int i = 0; i < write.Length; i++)
                            {
                                bits[startAdr + i] = write[i];
                            }
                        }
                        else if (item is uint[] uintArray)
                        {
                            for (int i = 0; i < uintArray.Length; i++)
                            {
                                BitArray write = new BitArray(BitConverter.GetBytes(uintArray[i]));
                                for (int j = 0; j < write.Length; j++)
                                {
                                    bits[startAdr + i * write.Length + j] = write[j];
                                }
                            }
                        }
                        else if (item is float floatValue)
                        {
                            BitArray write = new BitArray(BitConverter.GetBytes(floatValue));
                            for (int i = 0; i < write.Length; i++)
                            {
                                bits[startAdr + i] = write[i];
                            }
                        }
                        else if (item is float[] floatArray)
                        {
                            for (int i = 0; i < floatArray.Length; i++)
                            {
                                BitArray write = new BitArray(BitConverter.GetBytes(floatArray[i]));
                                for (int j = 0; j < write.Length; j++)
                                {
                                    bits[startAdr + i * write.Length + j] = write[j];
                                }
                            }
                        }
                        else if (item is string strValue)
                        {
                            // 获取字符串类型特性
                            CustomAttributeData? attirbute = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "StringAttribute");
                            // 单字节字符串的场合
                            if ((int)(attirbute?.ConstructorArguments[0].Value ?? 0) == 0)
                            {
                                BitArray write = new BitArray(System.Text.Encoding.ASCII.GetBytes(strValue));
                                for (int i = 0; i < write.Length; i++)
                                {
                                    bits[startAdr + i] = write[i];
                                }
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
                                bits[startAdr + i] = (bool)wirteProperty.GetValue(((Array)item).GetValue(i) ?? Activator.CreateInstance(elementType)!)!;
                            }
                        }
                        else if (wirteProperty.PropertyType.IsArray)
                        {
                            for (int i = 0; i < length; i++)
                            {
                                BitArray write = new BitArray((byte[])wirteProperty.GetValue(((Array)item).GetValue(i) ?? Activator.CreateInstance(elementType)!)!);
                                for (int j = 0; j < write.Length; j++)
                                {
                                    bits[startAdr + i * write.Length + j] = write[j];
                                }
                            }
                        }
                        // BYTE、CHAR
                        else if (wirteProperty.PropertyType == typeof(byte))
                        {
                            for (int i = 0; i < length; i++)
                            {
                                BitArray write = new BitArray(new byte[] { (byte)wirteProperty.GetValue(((Array)item).GetValue(i) ?? Activator.CreateInstance(elementType)!)!});
                                for (int j = 0; j < write.Length; j++)
                                {
                                    bits[startAdr + i * write.Length + j] = write[j];
                                }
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
                            bits[startAdr] = (bool)valueProperty.GetValue(item)!;
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            BitArray write = new BitArray((byte[])valueProperty.GetValue(item)!);
                            for (int i = 0; i < write.Length; i++)
                            {
                                bits[startAdr + i] = write[i];
                            }
                        }
                        // BYTE、CHAR
                        else if (valueProperty.PropertyType == typeof(byte))
                        {
                            BitArray write = new BitArray(new byte[] { (byte)valueProperty.GetValue(item)! });
                            for (int i = 0; i < write.Length; i++)
                            {
                                bits[startAdr + i] = write[i];
                            }
                        }
                    }
                }
            }

            byte[] result = new byte[(bits.Length + 7) / 8];
            bits.CopyTo(result, 0);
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
        /// 获取字节长度
        /// </summary>
        /// <param name="source">对象</param>
        /// <param name="area">存储区域</param>
        /// <returns>字节长度</returns>
        public static int GetByteLength(this object source, string? area = null)
        {
            int length = 0;
            string startByteAdr = "0";

            if (source is List<PlcPoint> list)
            {
                // 获取最后一个有效属性
                PlcPoint point = list.LastOrDefault(p => !string.IsNullOrEmpty(p.Offset))!;
                source = Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"MelsecHelper.{point.Type}")!)!;
                PropertyInfo property = source.GetType().GetProperty("Value")!;

                // 获取地址
                int offset = int.Parse(point.Offset);

                // M段按位读取
                if ("M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase))
                {
                    // 数组
                    if (point.Type.ToUpper() != "STRING" && point.Length > 0)
                    {
                        int count = point.Length ?? 1;

                        // byte[]
                        if (property.PropertyType.IsArray)
                        {
                            length = ((byte[])property.GetValue(source)!).Length * count * 8;
                        }
                        else
                        {
                            length = point.Type.ToUpper() == "BOOL" ? count : 8 * count;
                        }
                    }
                    // 非数组
                    else
                    {
                        // byte[]
                        if (property.PropertyType.IsArray)
                        {
                            length = ((byte[])property.GetValue(source)!).Length * 8;
                        }
                        else
                        {
                            length = property.PropertyType.Name == "BOOL" ? 1 : 8;
                        }   
                    }
                    length = (offset + length + 16) / 16;
                }
                // D段按位读取
                else
                {
                    // 数组
                    if (point.Type.ToUpper() != "STRING" && point.Length > 0)
                    {
                        int count = point.Length ?? 1;
                        length = property.PropertyType.IsArray ? ((byte[])property.GetValue(source)!).Length * count :
                                 property.PropertyType == typeof(bool) ? count * 2 :
                                 count * 2;
                    }
                    else if (point.Type.ToUpper() == "STRING")
                    {
                        length = ((byte[])property.GetValue(source)!).Length;
                    }
                    // 非数组
                    else
                    {
                        length = (property.PropertyType.IsArray ? ((byte[])property.GetValue(source)!).Length : 1) * 2;
                    }
                    length = offset + (length + 1) / 2;
                }
            }
            else
            {
                if (source is PlcPoint point)
                {
                    // 重新实例化对象
                    source = point.Value!;
                }

                Type typeSource = source.GetType();

                if (typeSource.Namespace == "MelsecHelper")
                {
                    PropertyInfo property = typeSource.GetProperty("Value")!;
                    string typeName = typeSource.Name.ToUpper();

                    // M段按位读取
                    if ("M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase))
                    {
                        // 数组
                        if (typeName != "STRING" && source is Array array)
                        {
                            Type elementType = typeSource.GetElementType()!;
                            source = Activator.CreateInstance(elementType)!;
                            property = elementType.GetProperty("Value")!;
                            int count = array.Length;

                            // byte[]
                            if (property.PropertyType.IsArray)
                            {
                                length = ((byte[])property.GetValue(source)!).Length * count * 8;
                            }
                            else
                            {
                                length = elementType.Name == "BOOL" ? count : 8 * count;
                            }
                        }
                        // 非数组
                        else
                        {
                            // byte[]
                            if (property.PropertyType.IsArray)
                            {
                                length = ((byte[])property.GetValue(source)!).Length * 8;
                            }
                            else
                            {
                                length = typeName == "BOOL" ? 1 : 8;
                            }
                        }
                        length = (length + 16) / 16;
                    }
                    // D段按位读取
                    else
                    {
                        // 数组
                        if (typeName != "STRING" && source is Array array)
                        {
                            Type elementType = typeSource.GetElementType()!;
                            source = Activator.CreateInstance(elementType)!;
                            property = elementType.GetProperty("Value")!;
                            int count = array.Length;
                            length = property.PropertyType.IsArray ? ((byte[])property.GetValue(source)!).Length * count :
                                     property.PropertyType == typeof(bool) ? count * 2 :
                                     count * 2;
                        }
                        else if (typeName == "STRING")
                        {
                            length = ((byte[])property.GetValue(source)!).Length;
                        }
                        // 非数组
                        else
                        {
                            length = (property.PropertyType.IsArray ? ((byte[])property.GetValue(source)!).Length : 1) * 2;
                        }
                        length = (length + 1) / 2;
                    }
                }
                else if (typeSource.Namespace == "System")
                {
                    // M段按位读取
                    if ("M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase))
                    {
                        if (typeSource == typeof(bool))
                        {
                            length = 1;
                        }
                        else if (typeSource == typeof(byte) || typeSource == typeof(char))
                        {
                            length = 8;
                        }
                        else if (typeSource == typeof(short) || typeSource == typeof(ushort))
                        {
                            length = 16;
                        }
                        else if (typeSource == typeof(int) || typeSource == typeof(uint) || typeSource == typeof(float))
                        {
                            length = 32;
                        }
                        else if (typeSource == typeof(bool[]))
                        {
                            length = ((Array)source).Length;
                        }
                        else if (typeSource == typeof(byte[]) || typeSource == typeof(char[]))
                        {
                            length = ((Array)source).Length * 8;
                        }
                        else if (typeSource == typeof(short[]) || typeSource == typeof(ushort[]))
                        {
                            length = ((Array)source).Length * 16;
                        }
                        else if (typeSource == typeof(int[]) || typeSource == typeof(uint[]) || typeSource == typeof(float[]))
                        {
                            length = ((Array)source).Length * 32;
                        }
                        else
                        {
                            length = ((string)source).Length * 8;
                        }
                        length = (length + 16) / 16;
                    }
                    // D段按位读取
                    else
                    {
                        if (typeSource == typeof(bool) || typeSource == typeof(byte) || typeSource == typeof(char))
                        {
                            length = 2;
                        }
                        else if (typeSource == typeof(short) || typeSource == typeof(ushort))
                        {
                            length = 4;
                        }
                        else if (typeSource == typeof(int) || typeSource == typeof(uint) || typeSource == typeof(float))
                        {
                            length = 8;
                        }
                        else if (typeSource == typeof(bool[]) || typeSource == typeof(byte[]) || typeSource == typeof(char[]))
                        {
                            length = ((Array)source).Length * 2;
                        }
                        else if (typeSource == typeof(short[]) || typeSource == typeof(ushort[]))
                        {
                            length = ((Array)source).Length * 2;
                        }
                        else if (typeSource == typeof(int[]) || typeSource == typeof(uint[]) || typeSource == typeof(float[]))
                        {
                            length = ((Array)source).Length * 4;
                        }
                        else if (typeSource == typeof(string))
                        {
                            length = ((string)source).Length;
                        }
                        length = (length + 1) / 2;
                    }
                }
                else if (source is Array array)
                {
                    // 获取类型
                    Type? type = Assembly.GetExecutingAssembly().GetType($"MelsecHelper.{source.GetType().Name}".TrimEnd('[', ']'));

                    if (type != null)
                    {
                        // 实例化数组元素
                        object element = Activator.CreateInstance(type)!;
                        object bytes = type.GetProperty("Value")!.GetValue(element)!;

                        if (bytes is Array byteArray)
                        {
                            if ("M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase))
                            {
                                // 计算长度
                                length = byteArray.Length * array.Length * 8;
                                length = (length + 16) / 16;
                            }
                            else
                            {
                                // 计算长度
                                length = byteArray.Length * array.Length;
                                length = length / 2;
                            }
                        }
                        else if ("M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase))
                        {
                            if (bytes is bool)
                            {
                                // 计算长度
                                length = array.Length;
                            }
                            else
                            {
                                // 计算长度
                                length = System.Runtime.InteropServices.Marshal.SizeOf(bytes) * array.Length * 8;
                            }
                            length = (length + 16) / 16;
                        }
                        else
                        {
                            if (bytes is bool)
                            {
                                // 计算长度
                                length = array.Length * 2;
                            }
                            else
                            {
                                // 计算长度
                                length = System.Runtime.InteropServices.Marshal.SizeOf(bytes) * array.Length * 2;
                            }
                            length = length / 2;
                        }
                    }
                }
                else
                {
                    // 获取属性
                    PropertyInfo? property = source.GetType().GetProperties().LastOrDefault();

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
                        if (value is Array valueArray)
                        {
                            // 获取类型
                            Type? type = Assembly.GetExecutingAssembly().GetType($"MelsecHelper.{property.PropertyType.Name}".TrimEnd('[', ']'));

                            if (type != null)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(type)!;
                                object bytes = type.GetProperty("Value")!.GetValue(element)!;
                                if (bytes is Array byteArray)
                                {
                                    // 计算长度
                                    length = byteArray.Length * valueArray.Length * ("M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase) ? 8 : 2);
                                }
                                else if ("M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase))
                                {
                                    if (bytes is bool)
                                    {
                                        // 计算长度
                                        length = valueArray.Length;
                                    }
                                    else
                                    {
                                        // 计算长度
                                        length = System.Runtime.InteropServices.Marshal.SizeOf(bytes) * valueArray.Length * 8;
                                    }
                                }
                                else
                                {
                                    if (bytes is bool)
                                    {
                                        // 计算长度
                                        length = valueArray.Length * 2;
                                    }
                                    else
                                    {
                                        // 计算长度
                                        length = System.Runtime.InteropServices.Marshal.SizeOf(bytes) * valueArray.Length * 2;
                                    }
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
                                    length = valueArray.Length * ("M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase) ? 1 : 2);
                                }
                                else
                                {
                                    // 计算长度
                                    length = System.Runtime.InteropServices.Marshal.SizeOf(element) * valueArray.Length * ("M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase) ? 8 : 2);
                                }
                            }
                        }
                        else if (value is bool || property.PropertyType.Name == "BOOL")
                        {
                            // 计算长度
                            length = "M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase) ? 1 : 2;
                        }
                        else if (value is string || property.PropertyType.Name == "STRING")
                        {
                            // 获取字符串类型特性
                            CustomAttributeData? attirbute = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "StringAttribute");
                            // 单字节字符串的场合
                            if ((int)(attirbute?.ConstructorArguments[0].Value ?? 0) == 0)
                            {
                                // 获取长度
                                length = (int)(attirbute?.ConstructorArguments[1].Value ?? 255) * ("M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase) ? 8 : 2);
                            }
                        }
                        else
                        {
                            PropertyInfo? propertyValue = property.PropertyType.GetProperty("Value");

                            if (propertyValue == null)
                            {
                                // 计算长度
                                length = System.Runtime.InteropServices.Marshal.SizeOf(value.GetType()) * ("M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase) ? 8 : 2);
                            }
                            else if (propertyValue.PropertyType.IsArray)
                            {
                                byte[] bytes = (byte[])propertyValue.GetValue(value)!;
                                // 计算长度
                                length = bytes.Length * ("M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase) ? 8 : 2);
                            }
                            else
                            {
                                // 计算长度
                                length = System.Runtime.InteropServices.Marshal.SizeOf(propertyValue.PropertyType) * ("M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase) ? 8 : 2);
                            }
                        }

                        // 获取地址
                        int offset = int.Parse(startByteAdr);
                        // M段按位读取
                        if ("M".Equals(area ?? DefaultArea, StringComparison.OrdinalIgnoreCase))
                        {
                            length = (offset + length + 16) / 16;
                        }
                        // D段按位读取
                        else
                        {
                            length = offset + length / 2;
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
        public int Port { get; set; } = 6000;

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
        /// 存储区
        /// </summary>
        public string Area { get; set; } = "D";
    }
}
