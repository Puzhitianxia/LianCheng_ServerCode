using PLCConnecter;
using PLCConnecter.Profinet.Omron;
using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using System.Text;

namespace OmronHelper
{
    public static class CIP
    {
        /// <summary>
        /// 设备连接器
        /// </summary>
        private static ConcurrentDictionary<string, OmronCipNet> plc = new ConcurrentDictionary<string, OmronCipNet>();

        /// <summary>
        /// 设备连接状态
        /// </summary>
        private static readonly ConcurrentDictionary<string, bool> isConnected = new ConcurrentDictionary<string, bool>();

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

                OmronCipNet connector = plc[terminal];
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
            OmronCipNet connector;
            bool isSuccess;

            if (port <= 0)
            {
                port = 44818;
            }

            if (IsLockOpen)
            {
                lock (lockOpen)
                {
                    // 连接设备
                    connector = new OmronCipNet(ip, port);
                    isSuccess = connector.ConnectServer().IsSuccess;
                }
            }
            else
            {
                // 连接设备
                connector = new OmronCipNet(ip, port);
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
            OmronCipNet? connector = null;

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
        /// <param name="tag">地址</param>
        /// <param name="size">长度</param>
        /// <returns>PLC数据</returns>
        /// <exception cref="Exception">异常</exception>
        public static object? Read(string terminal, string ip, int port, Type type, string tag, int size = 1)
        {
            // 返回值
            object? result = null;
            // 读取值
            byte[] bytes = Read(terminal, ip, port, [[tag]]);

            // 创建实例
            result = Activator.CreateInstance(type);

            // 数组的场合
            if (size > 1 && type != typeof(STRING))
            {
                Type typeArray = Assembly.GetExecutingAssembly().GetType($"{type.FullName}[]")!;
                // 创建实例
                result = Activator.CreateInstance(typeArray, size)!;

                if (type == typeof(BOOL))
                {
                    for (int i = 0; i < size; i++)
                    {
                        // 读取值(每8个bool值作为1个byte)
                        byte read = bytes[i / 8];
                        BitArray bitArray = new BitArray(new byte[] { read });
                        // 实例化数组元素
                        object element = Activator.CreateInstance(type)!;
                        // 设定数组元素
                        type.GetProperty("Value")!.SetValue(element, bitArray[i % 8]);
                        ((Array)result).SetValue(element, i);
                    }
                }
                else if (type == typeof(BYTE) || type == typeof(CHAR) || type == typeof(SINT) || type == typeof(USINT))
                {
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
                result = Activator.CreateInstance(type);

                if (type == typeof(BOOL))
                {
                    // 设定值
                    type.GetProperty("Value")!.SetValue(result, bytes[0] == 1);
                }
                else if (type == typeof(BYTE) || type == typeof(CHAR) || type == typeof(SINT) || type == typeof(USINT))
                {
                    // 设定值
                    type.GetProperty("Value")!.SetValue(result, type == typeof(SINT) ? (sbyte)bytes[0] : bytes[0]);
                }
                else
                {
                    // 获取字节数
                    int length = ((byte[])type.GetProperty("Value")!.GetValue(result)!).Length;
                    // 设定值
                    type.GetProperty("Value")!.SetValue(result, bytes);
                }
            }
            else
            {
                // 创建实例
                result = Activator.CreateInstance(type);

                if (type == typeof(BOOL))
                {
                    // 设定值
                    type.GetProperty("Value")!.SetValue(result, bytes[0] == 1);
                }
                else if (type == typeof(BYTE) || type == typeof(CHAR) || type == typeof(SINT) || type == typeof(USINT))
                {
                    // 设定值
                    type.GetProperty("Value")!.SetValue(result, type == typeof(SINT) ? (sbyte)bytes[0] : bytes[0]);
                }
                else
                {
                    // 获取字节数
                    int length = ((byte[])type.GetProperty("Value")!.GetValue(result)!).Length;
                    // 设定值
                    type.GetProperty("Value")!.SetValue(result, bytes);
                }
            }

            return result;
        }

        /// <summary>
        /// 读取数据
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="address">标签</param>
        /// <param name="length">长度</param>
        /// <returns>PLC数据</returns>
        public static byte[] Read(string terminal, string ip, int port, string address, int length)
        {
            if (!IsConnected(terminal))
            {
                _ = Connect(ip, port, terminal);
            }

            OperateResult<byte[]> operateResult = read(terminal, address, (ushort)length);
            
            if (!operateResult.IsSuccess)
            {
                throw new Exception(operateResult.Message);
            }
            return operateResult.Content;
        }

        /// <summary>
        /// 读取数据(分段)
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="ip">IP地址</param>
        /// <param name="port">端口</param>
        /// <param name="address">标签</param>
        /// <returns>PLC数据</returns>
        public static byte[] Read(string terminal, string ip, int port, List<string[]> address)
        {
            if (!IsConnected(terminal))
            {
                _ = Connect(ip, port, terminal);
            }

            List<byte> result = new List<byte>();

            foreach (string[] item in address)
            {
                OperateResult<byte[]> operateResult = read(terminal, item);

                if (!operateResult.IsSuccess)
                {
                    throw new Exception(operateResult.Message);
                }
                result.AddRange(operateResult.Content);
            }
            return result.ToArray();

            //byte[][] result = new byte[address.Count][];
            //// 并发读取(没有提高)
            //Parallel.For(0, address.Count, i =>
            //{
            //    OperateResult<byte[]> operateResult = read(terminal, address[i]);

            //    if (!operateResult.IsSuccess)
            //    {
            //        throw new Exception(operateResult.Message);
            //    }
            //    result[i] = operateResult.Content;
            //});

            //int length = result.Sum(arr => arr.Length);
            //byte[] bytes = new byte[length];
            //int offset = 0;
            //foreach (byte[] array in result)
            //{
            //    Buffer.BlockCopy(array, 0, bytes, offset, array.Length);
            //    offset += array.Length;
            //}

            //return bytes;
        }
        public static async Task<byte[]> ReadAsync(string terminal, string ip, int port, List<string[]> address)
            => await Task.Run(() => Read(terminal, ip, port, address)).ConfigureAwait(false);

        /// <summary>
        /// 读取数据
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="address">标签</param>
        /// <returns>PLC数据</returns>
        public static byte[] Read(string terminal, List<string[]> address)
        {
            List<byte> result = new List<byte>();

            foreach (string[] item in address)
            {
                OperateResult<byte[]> operateResult = read(terminal, item);

                if (!operateResult.IsSuccess)
                {
                    throw new Exception(operateResult.Message);
                }
                result.AddRange(operateResult.Content);
            }
            return result.ToArray();
        }
        public static async Task<byte[]> ReadAsync(string terminal, List<string[]> address)
            => await Task.Run(() => Read(terminal, address)).ConfigureAwait(false);

        /// <summary>
        /// 读取数据
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="address">标签</param>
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

        /// <summary>
        /// 读取数组
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <param name="address">标签</param>
        /// <returns>读取结果</returns>
        private static OperateResult<byte[]> read(string terminal, string[] address)
        {
            OperateResult<byte[]> operateResult = plc[terminal].Read(address);

            // 未连接的场合，尝试再次连接
            if (!operateResult.IsSuccess && operateResult.ErrorCode < 0)
            {
                isConnected[terminal] = Connect(terminal, true);
                operateResult = plc[terminal].Read(address);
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
        /// <param name="address">标签</param>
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
        /// <param name="address">标签</param>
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
        /// <param name="address">标签</param>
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
        /// <param name="address">标签</param>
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
        /// <param name="address">标签</param>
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
                    operateResult = plc[terminal].Write(address, bitValue);
                }
                else if (value is bool[] bitArray)
                {
                    operateResult = plc[terminal].Write($"{address}[0]", bitArray);
                }
                else if (value is byte byteValue)
                {
                    operateResult = plc[terminal].Write(address, byteValue);
                }
                else if (value is byte[] byteArray)
                {
                    operateResult = plc[terminal].Write(address, byteArray);
                }
                else if (value is sbyte sbyteValue)
                {
                    operateResult = plc[terminal].Write(address, sbyteValue);
                }
                else if (value is sbyte[] sbyteArray)
                {
                    operateResult = plc[terminal].Write(address, sbyteArray);
                }
                else if (value is char)
                {
                    operateResult = plc[terminal].Write(address, (byte)value);
                }
                else if (value is char[] charArray)
                {
                    operateResult = plc[terminal].Write(address, charArray);
                }
                else if (value is short intValue)
                {
                    operateResult = plc[terminal].Write(address, intValue);
                }
                else if (value is short[] intArray)
                {
                    operateResult = plc[terminal].Write(address, intArray);
                }
                else if (value is int dintValue)
                {
                    operateResult = plc[terminal].Write(address, dintValue);
                }
                else if (value is int[] dintArray)
                {
                    operateResult = plc[terminal].Write(address, dintArray);
                }
                else if (value is long lintValue)
                {
                    operateResult = plc[terminal].Write(address, lintValue);
                }
                else if (value is long[] lintArray)
                {
                    operateResult = plc[terminal].Write(address, lintArray);
                }
                else if (value is ushort uintValue)
                {
                    operateResult = plc[terminal].Write(address, uintValue);
                }
                else if (value is ushort[] uintArray)
                {
                    operateResult = plc[terminal].Write(address, uintArray);
                }
                else if (value is uint udintValue)
                {
                    operateResult = plc[terminal].Write(address, udintValue);
                }
                else if (value is uint[] udintArray)
                {
                    operateResult = plc[terminal].Write(address, udintArray);
                }
                else if (value is ulong ulintValue)
                {
                    operateResult = plc[terminal].Write(address, ulintValue);
                }
                else if (value is ulong[] ulintArray)
                {
                    operateResult = plc[terminal].Write(address, ulintArray);
                }
                else if (value is float realValue)
                {
                    operateResult = plc[terminal].Write(address, realValue);
                }
                else if (value is float[] realArray)
                {
                    operateResult = plc[terminal].Write(address, realArray);
                }
                else if (value is double lrealValue)
                {
                    operateResult = plc[terminal].Write(address, lrealValue);
                }
                else if (value is double[] lrealArray)
                {
                    operateResult = plc[terminal].Write(address, lrealArray);
                }
                else if (value is TimeSpan timeValue)
                {
                    operateResult = plc[terminal].WriteTime(address, timeValue);
                }
                else if (value is TimeSpan[] timeArray)
                {
                    operateResult = plc[terminal].WriteTimeArray(address, timeArray);
                }
                else if (value is DateTime datatimeValue)
                {
                    if (datatimeValue.Kind != DateTimeKind.Utc)
                    {
                        operateResult = plc[terminal].WriteDate(address, datatimeValue);
                    }
                    else
                    {
                        operateResult = plc[terminal].WriteTimeAndDate(address, datatimeValue);
                    }
                }
                else if (value is DateTime[] datetimeArray)
                {
                    if (datetimeArray[0].Kind != DateTimeKind.Utc)
                    {
                        operateResult = plc[terminal].WriteDateArray(address, datetimeArray);
                    }
                    else
                    {
                        operateResult = plc[terminal].WriteTimeAndDateArray(address, datetimeArray);
                    }
                }
                else
                {
                    operateResult = plc[terminal].Write(address, $"{value}");
                }
            }
            else if (type.Namespace == "OmronHelper")
            {
                if (value is BOOL bitValue)
                {
                    operateResult = plc[terminal].Write(address, bitValue.Value);
                }
                else if (value is BOOL[] bitArray)
                {
                    operateResult = plc[terminal].Write($"{address}[0]", bitArray.Select(b => b.Value).ToArray());
                }
                else if (value is BYTE byteValue)
                {
                    operateResult = plc[terminal].Write(address, byteValue.Value);
                }
                else if (value is BYTE[] byteArray)
                {
                    operateResult = plc[terminal].Write(address, byteArray.Select(b => b.Value).ToArray());
                }
                else if (value is CHAR charValue)
                {
                    operateResult = plc[terminal].Write(address, charValue.Value);
                }
                else if (value is CHAR[] chrArray)
                {
                    operateResult = plc[terminal].Write(address, chrArray.Select(b => b.Value).ToArray());
                }
                else if (value is SINT sintValue)
                {
                    operateResult = plc[terminal].Write(address, sintValue.Value);
                }
                else if (value is SINT[] sintArray)
                {
                    operateResult = plc[terminal].Write(address, sintArray.Select(b => b.Value).ToArray());
                }
                else if (value is INT intValue)
                {
                    operateResult = plc[terminal].Write(address, intValue.Dec);
                }
                else if (value is INT[] intArray)
                {
                    operateResult = plc[terminal].Write(address, intArray.Select(b => b.Dec).ToArray());
                }
                else if (value is DINT dintValue)
                {
                    operateResult = plc[terminal].Write(address, dintValue.Dec);
                }
                else if (value is DINT[] dintArray)
                {
                    operateResult = plc[terminal].Write(address, dintArray.Select(b => b.Dec).ToArray());
                }
                else if (value is LINT lintValue)
                {
                    operateResult = plc[terminal].Write(address, lintValue.Dec);
                }
                else if (value is LINT[] lintArray)
                {
                    operateResult = plc[terminal].Write(address, lintArray.Select(b => b.Dec).ToArray());
                }
                else if (value is USINT usintValue)
                {
                    operateResult = plc[terminal].WriteUsint(address, usintValue.Value);
                }
                else if (value is USINT[] usintArray)
                {
                    operateResult = plc[terminal].WriteUsint(address, usintArray.Select(b => b.Value).ToArray());
                }
                else if (value is UINT uintValue)
                {
                    operateResult = plc[terminal].Write(address, uintValue.Dec);
                }
                else if (value is UINT[] uintArray)
                {
                    operateResult = plc[terminal].Write(address, uintArray.Select(b => b.Dec).ToArray());
                }
                else if (value is UDINT udintValue)
                {
                    operateResult = plc[terminal].Write(address, udintValue.Dec);
                }
                else if (value is UDINT[] udintArray)
                {
                    operateResult = plc[terminal].Write(address, udintArray.Select(b => b.Dec).ToArray());
                }
                else if (value is ULINT ulintValue)
                {
                    operateResult = plc[terminal].Write(address, ulintValue.Dec);
                }
                else if (value is ULINT[] ulintArray)
                {
                    operateResult = plc[terminal].Write(address, ulintArray.Select(b => b.Dec).ToArray());
                }
                else if (value is REAL realValue)
                {
                    operateResult = plc[terminal].Write(address, realValue.Dec);
                }
                else if (value is REAL[] realArray)
                {
                    operateResult = plc[terminal].Write(address, realArray.Select(b => b.Dec).ToArray());
                }
                else if (value is LREAL lrealValue)
                {
                    operateResult = plc[terminal].Write(address, lrealValue.Dec);
                }
                else if (value is LREAL[] lrealArray)
                {
                    operateResult = plc[terminal].Write(address, lrealArray.Select(b => b.Dec).ToArray());
                }
                else if (value is WORD wordValue)
                {
                    operateResult = plc[terminal].WriteWord(address, wordValue.Dec);
                }
                else if (value is WORD[] wordArray)
                {
                    operateResult = plc[terminal].WriteWord(address, wordArray.Select(b => b.Dec).ToArray());
                }
                else if (value is DWORD dwordValue)
                {
                    operateResult = plc[terminal].WriteDWord(address, dwordValue.Dec);
                }
                else if (value is DWORD[] dwordArray)
                {
                    operateResult = plc[terminal].WriteDWord(address, dwordArray.Select(b => b.Dec).ToArray());
                }
                else if (value is LWORD lwordValue)
                {
                    operateResult = plc[terminal].WriteLWord(address, lwordValue.Dec);
                }
                else if (value is LWORD[] lwordArray)
                {
                    operateResult = plc[terminal].WriteLWord(address, lwordArray.Select(b => b.Dec).ToArray());
                }
                else if (value is STRING strValue)
                {
                    operateResult = plc[terminal].Write(address, strValue.String);
                }
                else if (value is TIME timeValue)
                {
                    operateResult = plc[terminal].WriteTime(address, timeValue.Value);
                }
                else if (value is TIME[] timeArray)
                {
                    operateResult = plc[terminal].WriteTime(address, timeArray.SelectMany(t => t.Value).ToArray());
                }
                else if (value is DATE dateValue)
                {
                    operateResult = plc[terminal].WriteDate(address, dateValue.Value);
                }
                else if (value is DATE[] dateArray)
                {
                    operateResult = plc[terminal].WriteDate(address, dateArray.SelectMany(t => t.Value).ToArray());
                }
                else if (value is DATETIME datetimeValue)
                {
                    operateResult = plc[terminal].WriteTimeAndDate(address, datetimeValue.Value);
                }
                else if (value is DATETIME[] datetimeArray)
                {
                    operateResult = plc[terminal].WriteTimeAndDate(address, datetimeArray.SelectMany(t => t.Value).ToArray());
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
        /// <param name="from">字节数组</param>
        public static void FromBytes(this object source, byte[] from)
        {
            if (source is List<PlcPoint> list)
            {
                // 读取地址
                int startAdr = 0;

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
                                Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"OmronHelper.{point.Type}[]")!, point.Length)! :
                                Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"OmronHelper.{point.Type}")!)!;
                        }
                        else
                        {
                            point.Value = new STRING { Size = point.Length ?? 255 };
                        }
                    }

                    object item = point.Value;
                    Type type = item.GetType();

                    // 数组
                    if (type.IsArray)
                    {
                        // 获取数组个数
                        int length = ((Array)item).Length;
                        // 获取数组元素类型
                        Type elementType = type.GetElementType()!;
                        PropertyInfo property = elementType.GetProperty("Value")!;

                        if (property.PropertyType == typeof(bool))
                        {
                            // 所占字节数(每16个布尔值一组，每组2个字节)
                            int size = (length + 15) / 16 * 2;
                            // 数组下标
                            int idx = 0;

                            for (int i = 0; i < size / 2; i++)
                            {
                                // 读取值
                                BitArray bitArray = new BitArray(new byte[] { from[startAdr], from[startAdr + 1] });
                                for (int j = 0; j < bitArray.Count; j++)
                                {
                                    // 实例化数组元素
                                    object element = Activator.CreateInstance(elementType)!;
                                    // 设定数组元素值
                                    property.SetValue(element, bitArray[j]);
                                    ((Array)item).SetValue(element, idx++);

                                    if (idx >= length) break;
                                }
                                startAdr += 2;
                            }
                        }
                        else if (property.PropertyType.IsArray)
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 读取值
                                byte[] read = (byte[])property.GetValue(element)!;
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                // 设定属性值
                                property.SetValue(element, read);
                                ((Array)item).SetValue(element, i);
                                startAdr += read.Length;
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
                                property.SetValue(element, property.PropertyType == typeof(sbyte) ? (sbyte)read : read);
                                ((Array)item).SetValue(element, i);
                            }
                            startAdr += length;
                        }
                    }
                    // 字符串
                    else if (type.Name.ToUpper() == "STRING")
                    {
                        // 获取长度
                        int length = BitConverter.ToInt16([from[startAdr], from[startAdr + 1]], 0);
                        // 获取Value属性
                        PropertyInfo property = type.GetProperty("Value")!;
                        // 实例化
                        byte[] write = (byte[])property.GetValue(item)!;
                        // 类型变换
                        Array.Copy(from, startAdr, write, 0, length + 2);
                        // 设定值
                        startAdr += length + 2;
                    }
                    // 非数组
                    else
                    {
                        // 获取Value属性
                        PropertyInfo property = type.GetProperty("Value")!;

                        if (property.PropertyType == typeof(bool))
                        {
                            // 设定值
                            property.SetValue(item, from[startAdr] == 1);
                            startAdr += 2;
                        }
                        else if (property.PropertyType.IsArray)
                        {
                            // 获取字节长度
                            byte[] write = (byte[])property.GetValue(item)!;
                            // 设定值
                            Array.Copy(from, startAdr, write, 0, write.Length);
                            property.SetValue(item, write);
                            startAdr += write.Length;
                        }
                        else
                        {
                            // 获取字节长度
                            int size = System.Runtime.InteropServices.Marshal.SizeOf(property.PropertyType);

                            if (size > 1)
                            {
                                // 实例化
                                byte[] write = new byte[size];
                                // 设定值
                                Array.Copy(from, startAdr, write, 0, size);
                                property.SetValue(item, write);
                                startAdr += write.Length;
                            }
                            else
                            {
                                // 实例化
                                byte write = from[startAdr];
                                // 设定值
                                property.SetValue(item, property.PropertyType == typeof(sbyte) ? (sbyte)write : write);
                                startAdr++;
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
                int startAdr = 0;

                foreach (PropertyInfo property in propertyInfo)
                {
                    object item = property.GetValue(source)!;
                    Type type = item.GetType();

                    // 标准类型的场合
                    if (type.Namespace == "System")
                    {
                        if (type == typeof(bool))
                        {
                            // 设定值
                            property.SetValue(source, from[startAdr] == 1);
                            startAdr += 2;
                        }
                        else if (type == typeof(bool[]))
                        {
                            // 获取数组个数
                            int length = ((Array)item).Length;
                            // 所占字节数(每16个布尔值一组，每组2个字节)
                            int size = (length + 15) / 16 * 2;
                            // 数组下标
                            int idx = 0;

                            for (int i = 0; i < size / 2; i++)
                            {
                                BitArray bitArray = new BitArray(new byte[] { from[startAdr], from[startAdr + 1] });
                                for (int j = 0; j < bitArray.Count; j++)
                                {
                                    // 设定数组元素值
                                    ((Array)item).SetValue(bitArray[j], idx++);

                                    if (idx >= length) break;
                                }
                                startAdr += 2;
                            }
                        }
                        else if (type == typeof(sbyte))
                        {
                            property.SetValue(source, (sbyte)from[startAdr]);
                            startAdr++;
                        }
                        else if (type == typeof(byte) || type == typeof(char))
                        {
                            property.SetValue(source, from[startAdr]);
                            startAdr++;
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
                            startAdr += read.Length;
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
                            startAdr += read.Length;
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
                            startAdr += read.Length;
                        }
                        else if (type == typeof(short))
                        {
                            // 实例化
                            byte[] read = new byte[2];
                            // 类型变换
                            Array.Copy(from, startAdr, read, 0, read.Length);
                            short value = BitConverter.ToInt16(read, 0);
                            // 设定值
                            property.SetValue(source, value);
                            startAdr += read.Length;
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
                                short value = BitConverter.ToInt16(read, 0);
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
                            ushort value = BitConverter.ToUInt16(read, 0);
                            // 设定值
                            property.SetValue(source, value);
                            startAdr += read.Length;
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
                                ushort value = BitConverter.ToUInt16(read, 0);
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
                            int value = BitConverter.ToInt32(read, 0);
                            // 设定值
                            property.SetValue(source, value);
                            // 更新数组偏移量
                            startAdr += read.Length;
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
                                int value = BitConverter.ToInt32(read, 0);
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
                            uint value = BitConverter.ToUInt32(read, 0);
                            // 设定值
                            property.SetValue(source, value);
                            startAdr += read.Length;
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
                                uint value = BitConverter.ToUInt32(read, 0);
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
                            long value = BitConverter.ToInt64(read, 0);
                            // 设定值
                            property.SetValue(source, value);
                            startAdr += read.Length;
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
                                long value = BitConverter.ToInt64(read, 0);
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
                            ulong value = BitConverter.ToUInt64(read, 0);
                            // 设定值
                            property.SetValue(source, value);
                            startAdr += read.Length;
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
                                ulong value = BitConverter.ToUInt64(read, 0);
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
                            float value = BitConverter.ToSingle(read, 0);
                            // 设定值
                            property.SetValue(source, value);
                            startAdr += read.Length;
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
                                float value = BitConverter.ToSingle(read, 0);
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
                            double value = BitConverter.ToDouble(read, 0);
                            // 设定值
                            property.SetValue(source, value);
                            startAdr += read.Length;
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
                                double value = BitConverter.ToDouble(read, 0);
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
                                int length = BitConverter.ToInt16([from[startAdr], from[startAdr + 1]], 0);
                                // 实例化
                                byte[] write = new byte[length];
                                // 类型变换
                                Array.Copy(from, startAdr + 2, write, 0, length);
                                // 设定值
                                property.SetValue(source, System.Text.Encoding.ASCII.GetString(write, 0, length).TrimEnd('\0', ' '));
                                startAdr += write.Length + 2;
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
                            startAdr += length / 8 + 2;
                        }
                        else if (wirteProperty.PropertyType.IsArray)
                        {
                            for (int i = 0; i < length; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 读取值
                                byte[] read = (byte[])wirteProperty.GetValue(element)!;
                                Array.Copy(from, startAdr, read, 0, read.Length);
                                // 设定属性值
                                wirteProperty.SetValue(element, read);
                                ((Array)item).SetValue(element, i);
                                startAdr += read.Length;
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
                            startAdr += length;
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
                            startAdr += 2;
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            // 获取字节长度
                            byte[] write = (byte[])valueProperty.GetValue(item)!;
                            // 设定值
                            Array.Copy(from, startAdr, write, 0, write.Length);
                            valueProperty.SetValue(item, write);
                            startAdr += write.Length;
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
                                startAdr += write.Length;
                            }
                            else
                            {
                                // 实例化
                                byte write = from[startAdr];
                                // 设定值
                                valueProperty.SetValue(item, valueProperty.PropertyType == typeof(sbyte) ? (sbyte)write : write);
                                startAdr++;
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
            List<byte[]> result = new List<byte[]>();

            if (source is List<PlcPoint> list)
            {
                foreach (PlcPoint point in list)
                {
                    if (string.IsNullOrEmpty(point.Name))
                    {
                        continue;
                    }

                    object item = point.Value != null ? point.Value :
                                  point.Type.ToUpper() != "STRING" && point.Length > 0 ?
                                    Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"OmronHelper.{point.Type}[]")!, point.Length)! :
                                    Activator.CreateInstance(Assembly.GetExecutingAssembly().GetType($"OmronHelper.{point.Type}")!)!;
                    Type type = item.GetType();

                    if (type.IsArray)
                    {
                        // 获取数组长度
                        int length = ((Array)item).Length;
                        // 获取数组元素类型
                        Type elementType = type.GetElementType()!;
                        PropertyInfo valueProperty = elementType.GetProperty("Value")!;

                        if (valueProperty.PropertyType == typeof(bool))
                        {
                            // 读取BOOL值(每16个布尔值一组，每组2个字节)
                            bool[] read = new bool[(length / 16 + 1) * 16];
                            for (int i = 0; i < length; i++)
                            {
                                object? element = ((Array)item).GetValue(i);
                                if (element == null)
                                {
                                    element = Activator.CreateInstance(elementType)!;
                                }
                                read[i] = (bool)valueProperty.GetValue(element)!;
                            }
                            // 将BOOL转为二进制字符串
                            string bin = string.Concat(read.Select(b => b ? '1' : '0').Reverse());
                            // 转为字节数组
                            byte[] bytes = Enumerable.Range(0, (bin.Length + 7) / 8).Select(i => Convert.ToByte(bin.Substring(i * 8, Math.Min(8, bin.Length - i * 8)).PadLeft(8, '0'), 2)).Reverse().ToArray();
                            result.Add(bytes);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            for (int i = 0; i < length; i++)
                            {
                                object? element = ((Array)item).GetValue(i);
                                if (element == null)
                                {
                                    element = Activator.CreateInstance(elementType)!;
                                }
                                byte[] write = (byte[])valueProperty.GetValue(element)!;
                                result.Add(write);
                            }
                        }
                        else if (valueProperty.PropertyType == typeof(sbyte))
                        {
                            byte[] write = new byte[length];
                            for (int i = 0; i < length; i++)
                            {
                                object? element = ((Array)item).GetValue(i);
                                if (element == null)
                                {
                                    element = Activator.CreateInstance(elementType)!;
                                }
                                write[i] = (byte)(sbyte)valueProperty.GetValue(element)!;
                            }
                            result.Add(write);
                        }
                        else if (valueProperty.PropertyType == typeof(byte))
                        {
                            byte[] write = new byte[length];
                            for (int i = 0; i < length; i++)
                            {
                                object? element = ((Array)item).GetValue(i);
                                if (element == null)
                                {
                                    element = Activator.CreateInstance(elementType)!;
                                }
                                write[i] = (byte)valueProperty.GetValue(element)!;
                            }
                            result.Add(write);
                        }
                    }
                    else
                    {
                        PropertyInfo valueProperty = type.GetProperty("Value")!;

                        if (valueProperty.PropertyType == typeof(bool))
                        {
                            result.Add([(byte)((bool)valueProperty.GetValue(item)! ? 1 : 0), 0]);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            if (item is STRING str)
                            {
                                byte[] read = System.Text.Encoding.ASCII.GetBytes(str.String);
                                byte[] bytes = new byte[read.Length + 2];
                                Buffer.BlockCopy(BitConverter.GetBytes(read.Length), 0, bytes, 0, 2);
                                Buffer.BlockCopy(read, 0, bytes, 2, read.Length);
                                result.Add(bytes);
                            }
                            else
                            {
                                result.Add((byte[])valueProperty.GetValue(item)!);
                            }
                        }
                        else
                        {
                            result.Add([valueProperty.PropertyType == typeof(sbyte) ?
                                            (byte)(sbyte)valueProperty.GetValue(item)! :
                                            (byte)valueProperty.GetValue(item)!]);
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

                foreach (PropertyInfo property in propertyInfo)
                {
                    object item = property.GetValue(source)!;
                    Type type = item.GetType();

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
                                // 读取BOOL值(每16个布尔值一组，每组2个字节)
                                bool[] read = new bool[(length / 16 + 1) * 16];
                                for (int i = 0; i < length; i++)
                                {
                                    read[i] = (bool)((Array)item).GetValue(i)!;
                                }
                                // 将BOOL转为二进制字符串
                                string bin = string.Concat(read.Select(b => b ? '1' : '0').Reverse());
                                // 转为字节数组
                                byte[] bytes = Enumerable.Range(0, (bin.Length + 7) / 8).Select(i => Convert.ToByte(bin.Substring(i * 8, Math.Min(8, bin.Length - i * 8)).PadLeft(8, '0'), 2)).Reverse().ToArray();
                                result.Add(bytes);
                            }
                            else if (elementType == typeof(sbyte))
                            {
                                result.Add(((sbyte[])item).Select(c => (byte)c).ToArray());
                            }
                            else if (elementType == typeof(byte))
                            {
                                result.Add((byte[])item);
                            }
                            else if (elementType == typeof(char))
                            {
                                result.Add(((char[])item).Select(c => (byte)c).ToArray());
                            }
                            else if (elementType == typeof(short))
                            {
                                // 转为字节数组
                                byte[][] bytes = ((short[])item).Select(x => BitConverter.GetBytes(x)).ToArray();

                                for (int i = 0; i < length; i++)
                                {
                                    // 设定值
                                    result.Add(bytes[i]);
                                }
                            }
                            else if (elementType == typeof(int))
                            {
                                // 转为字节数组
                                byte[][] bytes = ((int[])item).Select(x => BitConverter.GetBytes(x)).ToArray();

                                for (int i = 0; i < length; i++)
                                {
                                    // 设定值
                                    result.Add(bytes[i]);
                                }
                            }
                            else if (elementType == typeof(long))
                            {
                                // 转为字节数组
                                byte[][] bytes = ((long[])item).Select(x => BitConverter.GetBytes(x)).ToArray();

                                for (int i = 0; i < length; i++)
                                {
                                    // 设定值
                                    result.Add(bytes[i]);
                                }
                            }
                            else if (elementType == typeof(ushort))
                            {
                                // 转为字节数组
                                byte[][] bytes = ((ushort[])item).Select(x => BitConverter.GetBytes(x)).ToArray();

                                for (int i = 0; i < length; i++)
                                {
                                    // 设定值
                                    result.Add(bytes[i]);
                                }
                            }
                            else if (elementType == typeof(uint))
                            {
                                // 转为字节数组
                                byte[][] bytes = ((uint[])item).Select(x => BitConverter.GetBytes(x)).ToArray();

                                for (int i = 0; i < length; i++)
                                {
                                    // 设定值
                                    result.Add(bytes[i]);
                                }
                            }
                            else if (elementType == typeof(ulong))
                            {
                                // 转为字节数组
                                byte[][] bytes = ((ulong[])item).Select(x => BitConverter.GetBytes(x)).ToArray();

                                for (int i = 0; i < length; i++)
                                {
                                    // 设定值
                                    result.Add(bytes[i]);
                                }
                            }
                            else if (elementType == typeof(float))
                            {
                                // 转为字节数组
                                byte[][] bytes = ((float[])item).Select(x => BitConverter.GetBytes(x)).ToArray();

                                for (int i = 0; i < length; i++)
                                {
                                    // 设定值
                                    result.Add(bytes[i]);
                                }
                            }
                            else if (elementType == typeof(double))
                            {
                                // 转为字节数组
                                byte[][] bytes = ((double[])item).Select(x => BitConverter.GetBytes(x)).ToArray();

                                for (int i = 0; i < length; i++)
                                {
                                    // 设定值
                                    result.Add(bytes[i]);
                                }
                            }
                        }
                        else if (type == typeof(bool))
                        {
                            result.Add([(byte)((bool)item ? 1 : 0), 0]);
                        }
                        else if (type == typeof(string))
                        {
                            byte[] read = System.Text.Encoding.ASCII.GetBytes($"{item}");
                            byte[] bytes = new byte[read.Length + 2];
                            Buffer.BlockCopy(BitConverter.GetBytes(read.Length), 0, bytes, 0, 2);
                            Buffer.BlockCopy(read, 0, bytes, 2, read.Length);
                            result.Add(bytes);
                        }
                        else if (type == typeof(sbyte))
                        {
                            result.Add([(byte)(sbyte)item!]);
                        }
                        else if (type == typeof(byte))
                        {
                            result.Add([(byte)item!]);
                        }
                        else if (type == typeof(char))
                        {
                            result.Add([(byte)(char)item!]);
                        }
                        else if (type == typeof(short))
                        {
                            result.Add(BitConverter.GetBytes((short)item));
                        }
                        else if (type == typeof(int))
                        {
                            result.Add(BitConverter.GetBytes((int)item));
                        }
                        else if (type == typeof(long))
                        {
                            result.Add(BitConverter.GetBytes((long)item));
                        }
                        else if (type == typeof(ushort))
                        {
                            result.Add(BitConverter.GetBytes((ushort)item));
                        }
                        else if (type == typeof(uint))
                        {
                            result.Add(BitConverter.GetBytes((uint)item));
                        }
                        else if (type == typeof(ulong))
                        {
                            result.Add(BitConverter.GetBytes((ulong)item));
                        }
                        else if (type == typeof(float))
                        {
                            result.Add(BitConverter.GetBytes((float)item));
                        }
                        else if (type == typeof(double))
                        {
                            result.Add(BitConverter.GetBytes((double)item));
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
                            // 读取BOOL值(每16个布尔值一组，每组2个字节)
                            bool[] read = new bool[(length / 16 + 1) * 16];
                            for (int i = 0; i < length; i++)
                            {
                                read[i] = (bool)valueProperty.GetValue(((Array)item).GetValue(i))!;
                            }
                            // 将BOOL转为二进制字符串
                            string bin = string.Concat(read.Select(b => b ? '1' : '0').Reverse());
                            // 转为字节数组
                            byte[] bytes = Enumerable.Range(0, (bin.Length + 7) / 8).Select(i => Convert.ToByte(bin.Substring(i * 8, Math.Min(8, bin.Length - i * 8)).PadLeft(8, '0'), 2)).Reverse().ToArray();
                            result.Add(bytes);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            for (int i = 0; i < length; i++)
                            {
                                byte[] write = (byte[])valueProperty.GetValue(((Array)item).GetValue(i))!;
                                result.Add(write);
                            }
                        }
                        else if (valueProperty.PropertyType == typeof(sbyte))
                        {
                            byte[] write = new byte[length];
                            for (int i = 0; i < length; i++)
                            {
                                write[i] = (byte)(sbyte)valueProperty.GetValue(((Array)item).GetValue(i))!;
                            }
                            result.Add(write);
                        }
                        else if (valueProperty.PropertyType == typeof(byte))
                        {
                            byte[] write = new byte[length];
                            for (int i = 0; i < length; i++)
                            {
                                write[i] = (byte)valueProperty.GetValue(((Array)item).GetValue(i))!;
                            }
                            result.Add(write);
                        }
                    }
                    else
                    {
                        PropertyInfo valueProperty = type.GetProperty("Value")!;

                        if (valueProperty.PropertyType == typeof(bool))
                        {   
                            result.Add([(byte)((bool)valueProperty.GetValue(item)! ? 1 : 0), 0]);
                        }
                        else if (valueProperty.PropertyType.IsArray)
                        {
                            result.Add((byte[])valueProperty.GetValue(item)!);
                        }
                        else
                        {
                            result.Add([valueProperty.PropertyType == typeof(sbyte) ?
                                            (byte)(sbyte)valueProperty.GetValue(item)! :
                                            (byte)valueProperty.GetValue(item)!]);
                        }
                    }
                }
            }

            byte[] memory;
            using (MemoryStream ms = new MemoryStream())
            {
                foreach (byte[] array in result)
                {
                    ms.Write(array, 0, array.Length);
                }

                memory = ms.ToArray();
            }

            return memory;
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
        public int Port { get; set; } = 44818;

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
        /// 标签
        /// </summary>
        public string Node { get; set; } = string.Empty;
    }
}
