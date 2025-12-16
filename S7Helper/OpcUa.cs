using Opc.Ua;
using Opc.Ua.Client;
using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json.Serialization;

namespace S7Helper
{
    public static class OpcUa
    {
        /// <summary>
        /// 读写分离
        /// </summary>
        public static bool IsDoubleClient { get; set; } = false;

        /// <summary>
        /// 连接列表<地址, (读取用OpcUaClient, 写入用OpcUaClient)>
        /// </summary>
        private static readonly ConcurrentDictionary<string, (OpcUaClient, OpcUaClient)> service = new();

        /// <summary>
        /// 客户端状态集
        /// </summary>
        private static readonly ConcurrentDictionary<OpcUaClient, bool> status = new();

        /// <summary>
        /// 连接锁
        /// </summary>
        private static object lockOpen = new object();

        /// <summary>
        /// 创建服务
        /// </summary>
        /// <param name="url">地址</param>
        /// <param name="server">服务</param>
        /// <param name="complete">连接服务器完成事件</param>
        /// <returns>服务对象</returns>
        public static OpcUaClient Plc(string url, string? server = null, EventHandler? complete = null)
        {
            OpcUaClient client;
            OpcUaClient writer;

            lock (lockOpen)
            {
                // 连接列表中不存在的场合
                if (!service.ContainsKey(url))
                {
                    (client, writer) = connectAsync(url, server).Result;
                    service.TryAdd(url, (client, writer));
                    status.TryAdd(client, true);
                    status.TryAdd(writer, true);

                    if (client.Connected)
                    {
                        // 连接服务器完成
                        complete?.Invoke((client, writer), new EventArgs());
                    }
                }
                else
                {
                    // 连接列表中存在的场合，取得连接
                    (client, writer) = service[url];

                    // 连接断开的场合，重新连接
                    if (!client.Connected || !writer.Connected)
                    {
                        (client, writer) = connectAsync(url, server).Result;
                        status.TryRemove(service[url].Item1, out _);
                        status.TryRemove(service[url].Item2, out _);

                        // 更新
                        service[url] = (client, writer);
                        status[client] = true;
                        status[writer] = true;

                        if (client.Connected)
                        {
                            // 连接服务器完成
                            complete?.Invoke((client, writer), new EventArgs());
                        }
                    }
                    else
                    {
                        // 连接服务器完成
                        complete?.Invoke((client, writer), new EventArgs());
                    }
                }
            }

            // 返回连接对象
            return client;
        }

        /// <summary>
        /// 连接服务器
        /// </summary>
        /// <param name="url">地址</param>
        /// <param name="server">服务</param>
        /// <returns>(读取, 写入)</returns>
        private static async Task<(OpcUaClient, OpcUaClient)> connectAsync(string url, string? server = null)
        {
            OpcUaClient client;
            OpcUaClient writer;
            string serverUrl = $"{url}";

            // 连接验证
            if (service.ContainsKey(url) && service[url].Item1.Connected && service[url].Item2.Connected)
            {
                (client, writer) = service[url];
            }
            else
            {
                // 实例化
                client = new OpcUaClient();
                writer = new OpcUaClient();
                serverUrl = $"{url}{(string.IsNullOrEmpty(server) ? "" : $"/{server}")}";
                // 状态变化事件
                client.OpcStatusChange += OpcUaClientOpcStatusChanged;
                writer.OpcStatusChange += OpcUaClientOpcStatusChanged;
                //// 连接完成事件
                //client.ConnectComplete += OpcUaClient_ConnectComplete;
                //writer.ConnectComplete += OpcUaClient_ConnectComplete;
                //// 重连完成事件
                //client.ReconnectComplete += OpcUaClient_ReconnectComplete;
                //writer.ReconnectComplete += OpcUaClient_ReconnectComplete;
            }

            if (!client.Connected || !writer.Connected)
            {
                // 连接Opc服务器
                await client.ConnectServer(serverUrl);

                if (IsDoubleClient)
                {
                    await writer.ConnectServer(serverUrl);
                }
                else
                {
                    writer = client;
                }
            }

            return (client, writer);
        }

        /// <summary>
        /// 关闭服务器连接
        /// </summary>
        /// <param name="url">地址</param>
        public static void Close(string url)
        {
            string serverUrl = $"{url}";

            lock (lockOpen)
            {
                // 连接列表中存在的场合
                if (service.ContainsKey(serverUrl))
                {
                    // 从列表中移除服务
                    service.Remove(serverUrl, out (OpcUaClient, OpcUaClient) client);

                    // 从状态集移除
                    status.Remove(client.Item1, out _);
                    status.Remove(client.Item2, out _);

                    // 关闭连接
                    client.Item1.Disconnect();
                    client.Item2.Disconnect();
                }
            }
        }

        /// <summary>
        /// OPC 客户端的状态变化后的消息提醒
        /// </summary>
        /// <param name="sender">对象</param>
        /// <param name="e">参数</param>
        private static void OpcUaClientOpcStatusChanged(object? sender, OpcUaStatusEventArgs e)
        {
            OpcUaClient? client = sender as OpcUaClient;
            if (client != null && client.Connected)
            {
                if (status.ContainsKey(client))
                {
                    status[client] = !e.Error;
                }
            }
        }

        /// <summary>
        /// 服务器连接完成事件
        /// </summary>
        /// <param name="sender">对象</param>
        /// <param name="e">参数</param>
        private static void OpcUaClient_ConnectComplete(object? sender, EventArgs e) { }

        /// <summary>
        /// 服务器重连完成事件
        /// </summary>
        /// <param name="sender">对象</param>
        /// <param name="e">参数</param>
        private static void OpcUaClient_ReconnectComplete(object? sender, EventArgs e) { }

        /// <summary>
        /// Opc客户端是否活动
        /// </summary>
        /// <param name="client">Opc客户端</param>
        /// <returns>状态</returns>
        public static bool IsActive(this OpcUaClient client)
        {
            bool result = false;

            if (status.ContainsKey(client))
            {
                result = status[client];
            }

            return result;
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="source">源对象</param>
        /// <param name="descriptions">标签节点集合</param>
        /// <param name="parent">父节点</param>
        /// <returns>
        ///   变更对象
        ///     DataValue -> PlcPoint
        /// </returns>
        public static object? ChangeType(this List<DataValue> source, INodeCache cache, List<NodeId> descriptions, string? parent = null)
        {
            object? result = null;
            PlcPoint[] points = new PlcPoint[source.Count];

            //for (int i = 0; i < source.Count; i++)
            _ = Parallel.For(0, source.Count, i =>
            {
                // 获取节点信息
                VariableNode? node = cache.Find(descriptions[i]) as VariableNode;

                if (node != null)
                {
                    string name = node.NodeId.ToString();
                    string key = name[(parent == null ? 0 : parent.Length + 1)..];

                    if (node.DataType.IdType == IdType.Numeric)
                    {
                        switch ((uint)node.DataType.Identifier)
                        {
                            // BOOL
                            case 1:
                                if (source[i].Value is Array bitArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "BOOL",
                                        Length = bitArray.Length,
                                        Value = ((bool[])bitArray).Select(b => new BOOL { Value = b }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "BOOL",
                                        Length = 1,
                                        Value = new BOOL() { Value = (bool)source[i].Value }
                                    };
                                }
                                break;
                            // SINT
                            case 2:
                                if (source[i].Value is Array sintArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "SINT",
                                        Length = sintArray.Length,
                                        Value = ((sbyte[])sintArray).Select(b => new SINT { Value = b }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "SINT",
                                        Length = 1,
                                        Value = new SINT() { Value = (sbyte)source[i].Value }
                                    };
                                }
                                break;
                            // BYTE
                            case 3 or 3001:
                                if (source[i].Value is Array byteArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "BYTE",
                                        Length = byteArray.Length,
                                        Value = ((byte[])byteArray).Select(b => new BYTE { Value = b }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "BYTE",
                                        Length = 1,
                                        Value = new BYTE() { Value = (byte)source[i].Value }
                                    };
                                }
                                break;
                            // INT
                            case 4:
                                if (source[i].Value is Array intArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "INT",
                                        Length = intArray.Length,
                                        Value = ((short[])intArray).Select(d => new INT { Dec = d }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "INT",
                                        Length = 1,
                                        Value = new INT() { Dec = (short)source[i].Value }
                                    };
                                }
                                break;
                            // UINT
                            case 5:
                                if (source[i].Value is Array uintArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "UINT",
                                        Length = uintArray.Length,
                                        Value = ((ushort[])uintArray).Select(d => new UINT { Dec = d }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "UINT",
                                        Length = 1,
                                        Value = new UINT() { Dec = (ushort)source[i].Value }
                                    };
                                }
                                break;
                            // DINT
                            case 6:
                                if (source[i].Value is Array dintArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "DINT",
                                        Length = dintArray.Length,
                                        Value = ((int[])dintArray).Select(d => new DINT { Dec = d }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "DINT",
                                        Length = 1,
                                        Value = new DINT() { Dec = (int)source[i].Value }
                                    };
                                }
                                break;
                            // UDINT
                            case 7:
                                if (source[i].Value is Array udintArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "UDINT",
                                        Length = udintArray.Length,
                                        Value = ((uint[])udintArray).Select(d => new UDINT { Dec = d }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "UDINT",
                                        Length = 1,
                                        Value = new UDINT() { Dec = (uint)source[i].Value }
                                    };
                                }
                                break;
                            // LINT
                            case 8:
                                if (source[i].Value is Array lintArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "LINT",
                                        Length = lintArray.Length,
                                        Value = ((long[])lintArray).Select(d => new LINT { Dec = d }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "LINT",
                                        Length = 1,
                                        Value = new LINT() { Dec = (long)source[i].Value }
                                    };
                                }
                                break;
                            // ULINT
                            case 9:
                                if (source[i].Value is Array ulintArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "ULINT",
                                        Length = ulintArray.Length,
                                        Value = ((ulong[])ulintArray).Select(d => new ULINT { Dec = d }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "ULINT",
                                        Length = 1,
                                        Value = new ULINT() { Dec = (ulong)source[i].Value }
                                    };
                                }
                                break;
                            // REAL
                            case 10:
                                if (source[i].Value is Array realArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "REAL",
                                        Length = realArray.Length,
                                        Value = ((float[])realArray).Select(d => new REAL { Dec = d }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "REAL",
                                        Length = 1,
                                        Value = new REAL() { Dec = (float)source[i].Value }
                                    };
                                }
                                break;
                            // LREAL
                            case 11:
                                if (source[i].Value is Array lrealArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "LREAL",
                                        Length = lrealArray.Length,
                                        Value = ((double[])lrealArray).Select(d => new LREAL { Dec = d }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "LREAL",
                                        Length = 1,
                                        Value = new LREAL() { Dec = (double)source[i].Value }
                                    };
                                }
                                break;
                            // WORD
                            case 3002:
                                if (source[i].Value is Array wordArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "WORD",
                                        Length = wordArray.Length,
                                        Value = ((ushort[])wordArray).Select(d => new WORD { Dec = d }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "WORD",
                                        Length = 1,
                                        Value = new WORD() { Dec = (ushort)source[i].Value }
                                    };
                                }
                                break;
                            // DWORD
                            case 3003:
                                if (source[i].Value is Array dwordArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "DWORD",
                                        Length = dwordArray.Length,
                                        Value = ((uint[])dwordArray).Select(d => new DWORD { Dec = d }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "DWORD",
                                        Length = 1,
                                        Value = new DWORD() { Dec = (uint)source[i].Value }
                                    };
                                }
                                break;
                            // LWORD
                            case 3004:
                                if (source[i].Value is Array lwordArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "LWORD",
                                        Length = lwordArray.Length,
                                        Value = ((ulong[])lwordArray).Select(d => new LWORD { Dec = d }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "LWORD",
                                        Length = 1,
                                        Value = new LWORD() { Dec = (ulong)source[i].Value }
                                    };
                                }
                                break;
                            // TIME
                            case 3006:
                                if (source[i].Value is Array timeArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "TIME",
                                        Length = timeArray.Length,
                                        Value = ((int[])timeArray).Select(d => new TIME { Dec = d }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "TIME",
                                        Length = 1,
                                        Value = new TIME() { Dec = (int)source[i].Value }
                                    };
                                }
                                break;
                            // DATE
                            case 3008:
                                if (source[i].Value is Array dateArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "DATE",
                                        Length = dateArray.Length,
                                        Value = ((ushort[])dateArray).Select(d => new DATE { Dec = d }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "DATE",
                                        Length = 1,
                                        Value = new DATE() { Dec = (ushort)source[i].Value }
                                    };
                                }
                                break;
                            // DATETIME
                            case 3011:
                                if (source[i].Value is Matrix matrix)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "DATETIME",
                                        Length = matrix.Dimensions[0],
                                        Value = matrix.Elements.Cast<byte>().Chunk(matrix.Dimensions[1]).Select(v => new DATETIME { Value = v }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "DATETIME",
                                        Length = 1,
                                        Value = new DATETIME() { Value = (byte[])source[i].Value }
                                    };
                                }
                                break;
                            // CHAR
                            case 3012:
                                if (source[i].Value is Array charArray)
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "CHAR",
                                        Length = charArray.Length,
                                        Value = ((byte[])charArray).Select(d => new CHAR { Dec = d }).ToArray()
                                    };
                                }
                                else
                                {
                                    points[i] = new PlcPoint()
                                    {
                                        Name = key,
                                        Offset = node.NodeId.ToString(),
                                        Type = "CHAR",
                                        Length = 1,
                                        Value = new CHAR() { Value = (byte)source[i].Value }
                                    };
                                }
                                break;
                            // STRING
                            case 12 or 3014:
                                STRING str = new STRING() { String = $"{source[i].Value}" };

                                points[i] = new PlcPoint()
                                {
                                    Name = key,
                                    Offset = node.NodeId.ToString(),
                                    Type = "STRING",
                                    Length = str.Size,
                                    Value = str
                                };
                                break;
                        }
                    }
                    // 结构体 or DTL
                    else if (node.DataType.IdType == IdType.String)
                    {
                        // DTL
                        if ($"{node.DataType.Identifier}" == "DT_DTL")
                        {
                            if (source[i].Value is ExtensionObject[] array)
                            {
                                points[i] = new PlcPoint()
                                {
                                    Name = key,
                                    Offset = node.NodeId.ToString(),
                                    Type = "DTL",
                                    Length = array.Length,
                                    Value = array.Select(v =>
                                    {
                                        byte[] bytes = (byte[])v.Body;
                                        byte[] value = new byte[bytes.Length];
                                        // 交换和重新排列字节
                                        (value[0], value[1]) = (bytes[1], bytes[0]);
                                        Array.Copy(bytes, 2, value, 2, 6);
                                        (value[8], value[9], value[10], value[11]) = (bytes[11], bytes[10], bytes[9], bytes[8]);
                                        // 返回新的 DTL 对象
                                        return new DTL { Value = value };
                                    }).ToArray()
                                };
                            }
                            else if (source[i].Value is ExtensionObject extension)
                            {
                                byte[] bytes = (byte[])extension.Body;
                                byte[] value = new byte[bytes.Length];
                                (value[0], value[1]) = (bytes[1], bytes[0]);
                                Array.Copy(bytes, 2, value, 2, 6);
                                (value[8], value[9], value[10], value[11]) = (bytes[11], bytes[10], bytes[9], bytes[8]);
                                points[i] = new PlcPoint()
                                {
                                    Name = key,
                                    Offset = node.NodeId.ToString(),
                                    Type = "DTL",
                                    Length = 1,
                                    Value = new DTL() { Value = value }
                                };
                            }
                        }
                    }
                }
            });

            return result = points;
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="source">源对象</param>
        /// <param name="from">OpcUa值</param>
        public static void FromValues(this object source, List<DataValue> from)
        {
            // 索引
            int index = 0;

            if (source is List<PlcPoint> list)
            {
                foreach (PlcPoint point in list)
                {
                    if (point.Type is "BOOL")
                    {
                        point.Value = from[index].Value is bool[] array ?
                            array.Select(b => new BOOL { Value = b }).ToArray() :
                            new BOOL { Value = (bool)from[index].Value };
                    }
                    else if (point.Type is "BYTE")
                    {
                        point.Value = from[index].Value is byte[] array ?
                            array.Select(b => new BYTE { Value = b }).ToArray() :
                            new BYTE { Value = (byte)from[index].Value };
                    }
                    else if (point.Type is "CHAR")
                    {
                        point.Value = from[index].Value is byte[] array ?
                            array.Select(b => new CHAR { Value = b }).ToArray() :
                            new CHAR { Value = (byte)from[index].Value };
                    }
                    else if (point.Type is "SINT")
                    {
                        point.Value = from[index].Value is sbyte[] array ?
                            array.Select(d => new SINT { Dec = d }).ToArray() :
                            new SINT { Dec = (sbyte)from[index].Value };
                    }
                    else if (point.Type is "INT")
                    {
                        point.Value = from[index].Value is short[] array ?
                            array.Select(d => new INT { Dec = d }).ToArray() :
                            new INT { Dec = (short)from[index].Value };
                    }
                    else if (point.Type is "DINT")
                    {
                        point.Value = from[index].Value is int[] array ?
                            array.Select(d => new DINT { Dec = d }).ToArray() :
                            new DINT { Dec = (int)from[index].Value };
                    }
                    else if (point.Type is "LINT")
                    {
                        point.Value = from[index].Value is long[] array ?
                            array.Select(d => new LINT { Dec = d }).ToArray() :
                            new LINT { Dec = (long)from[index].Value };
                    }
                    else if (point.Type is "USINT")
                    {
                        point.Value = from[index].Value is byte[] array ?
                            array.Select(d => new USINT { Dec = d }).ToArray() :
                            new USINT { Dec = (byte)from[index].Value };
                    }
                    else if (point.Type is "UINT")
                    {
                        point.Value = from[index].Value is ushort[] array ?
                            array.Select(d => new UINT { Dec = d }).ToArray() :
                            new UINT { Dec = (ushort)from[index].Value };
                    }
                    else if (point.Type is "UDINT")
                    {
                        point.Value = from[index].Value is uint[] array ?
                            array.Select(d => new UDINT { Dec = d }).ToArray() :
                            new UDINT { Dec = (uint)from[index].Value };
                    }
                    else if (point.Type is "ULINT")
                    {
                        point.Value = from[index].Value is ulong[] array ?
                            array.Select(d => new ULINT { Dec = d }).ToArray() :
                            new ULINT { Dec = (ulong)from[index].Value };
                    }
                    else if (point.Type is "REAL")
                    {
                        point.Value = from[index].Value is float[] array ?
                            array.Select(d => new REAL { Dec = d }).ToArray() :
                            new REAL { Dec = (float)from[index].Value };
                    }
                    else if (point.Type is "LREAL")
                    {
                        point.Value = from[index].Value is double[] array ?
                            array.Select(d => new LREAL { Dec = d }).ToArray() :
                            new LREAL { Dec = (double)from[index].Value };
                    }
                    else if (point.Type is "WORD")
                    {
                        point.Value = from[index].Value is ushort[] array ?
                            array.Select(d => new WORD { Dec = d }).ToArray() :
                            new WORD { Dec = (ushort)from[index].Value };
                    }
                    else if (point.Type is "DWORD")
                    {
                        point.Value = from[index].Value is uint[] array ?
                            array.Select(d => new DWORD { Dec = d }).ToArray() :
                            new DWORD { Dec = (uint)from[index].Value };
                    }
                    else if (point.Type is "LWORD")
                    {
                        point.Value = from[index].Value is ulong[] array ?
                            array.Select(d => new LWORD { Dec = d }).ToArray() :
                            new LWORD { Dec = (ulong)from[index].Value };
                    }
                    else if (point.Type is "DATE")
                    {
                        point.Value = from[index].Value is ushort[] array ? array.Select(d => new DATE { Dec = d }).ToArray() :
                                      from[index].Value is DateTime ? new DATE { String = ((DateTime)from[index].Value).ToString("yyyy-MM-dd") } :
                                      new DATE { Dec = (ushort)from[index].Value };
                    }
                    else if (point.Type is "TIME")
                    {
                        point.Value = from[index].Value is int[] array ?
                            array.Select(d => new TIME { Dec = d }).ToArray() :
                            new TIME { Dec = (int)from[index].Value };
                    }
                    else if (point.Type is "DATETIME")
                    {
                        point.Value = from[index].Value is Matrix matrix ?
                            point.Value = matrix.Elements.Cast<byte>().Chunk(matrix.Dimensions[1]).Select(array => new DATETIME { Value = array }).ToArray() :
                            new DATETIME { Value = (byte[])from[index].Value };
                    }
                    else if (point.Type is "DTL")
                    {
                        if (from[index].Value is ExtensionObject[] extension)
                        {
                            point.Value = extension.Select(e =>
                            {
                                byte[] bytes = (byte[])e.Body;
                                byte[] value = new byte[bytes.Length];
                                (value[0], value[1]) = (bytes[1], bytes[0]);
                                Array.Copy(bytes, 2, value, 2, 6);
                                (value[8], value[9], value[10], value[11]) = (bytes[11], bytes[10], bytes[9], bytes[8]);
                                return new DTL { Value = value };
                            }).ToArray();
                        }
                        else
                        {
                            byte[] bytes = (byte[])((ExtensionObject)from[index].Value).Body;
                            byte[] value = new byte[bytes.Length];
                            (value[0], value[1]) = (bytes[1], bytes[0]);
                            Array.Copy(bytes, 2, value, 2, 6);
                            (value[8], value[9], value[10], value[11]) = (bytes[11], bytes[10], bytes[9], bytes[8]);
                            point.Value = new DTL { Value = value };
                        }
                    }
                    else if (point.Type is "STRING")
                    {
                        point.Value = new STRING { Size = point.Length ?? 1, String = $"{from[index].Value}" };
                    }

                    index++;
                }
            }
            else
            {
                // 获取类型
                Type sourceType = source.GetType();
                Type attributeType = typeof(JsonPropertyNameAttribute);

                // 获取属性
                PropertyInfo[] propertyInfo = sourceType.GetProperties();

                foreach (PropertyInfo property in propertyInfo)
                {
                    JsonPropertyNameAttribute? attribute = property.GetCustomAttribute(attributeType) as JsonPropertyNameAttribute;

                    if (attribute != null)
                    {
                        object item = property.GetValue(source)!;
                        
                        // 标准类型的场合
                        if (property.PropertyType.Namespace == "System")
                        {
                            if (property.PropertyType.Name == "String")
                            {
                                // 获取字符串类型特性
                                CustomAttributeData? attirbute = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "S7StringAttribute");
                                // 单字节字符串的场合
                                if ((int)(attirbute?.ConstructorArguments[0].Value ?? 9) == 9)
                                {
                                    // 获取长度
                                    int length = (int)(attirbute?.ConstructorArguments[1].Value ?? 254);
                                    // 获取值
                                    string value = $"{from[index].Value}";
                                    // 设定值
                                    property.SetValue(source, length > value.Length ? value : $"{from[index].Value}"[..length]);
                                }
                            }
                            else if (property.PropertyType.Name == "Char[]")
                            {
                                // 设定值
                                property.SetValue(source, ((byte[])from[index].Value).Select(c => (char)c).ToArray());
                            }
                            else
                            {
                                // 设定值
                                property.SetValue(source, from[index].Value);
                            }
                        }
                        else if (property.PropertyType.IsArray)
                        {
                            // 获取Value属性
                            object? obj = property.GetValue(source);

                            if (obj is Array array)
                            {
                                // 获取数组元素类型
                                Type elementType = property.PropertyType.GetElementType()!;

                                if (property.PropertyType.Name is "BOOL[]")
                                {
                                    // 读取值
                                    bool[] read = (bool[])from[index].Value;
                                    // 设定值
                                    for (int i = 0; i < array.Length; i++)
                                    {
                                        array.SetValue(Activator.CreateInstance(elementType), i);
                                        elementType.GetProperty("Value")!.SetValue(array.GetValue(i), read[i]);
                                    }
                                }
                                else if (property.PropertyType.Name is "BYTE[]" or "CHAR[]" or "USINT[]")
                                {
                                    // 读取值
                                    byte[] read = (byte[])from[index].Value;
                                    // 设定值
                                    for (int i = 0; i < array.Length; i++)
                                    {
                                        array.SetValue(Activator.CreateInstance(elementType), i);
                                        elementType.GetProperty("Value")!.SetValue(array.GetValue(i), read[i]);
                                    }
                                }
                                else if (property.PropertyType.Name is "SINT[]")
                                {
                                    // 读取值
                                    sbyte[] read = (sbyte[])from[index].Value;
                                    // 设定值
                                    for (int i = 0; i < array.Length; i++)
                                    {
                                        array.SetValue(Activator.CreateInstance(elementType), i);
                                        elementType.GetProperty("Value")!.SetValue(array.GetValue(i), read[i]);
                                    }
                                }
                                else if (property.PropertyType.Name is "INT[]")
                                {
                                    // 读取值
                                    short[] read = (short[])from[index].Value;
                                    // 设定值
                                    for (int i = 0; i < array.Length; i++)
                                    {
                                        array.SetValue(Activator.CreateInstance(elementType), i);
                                        elementType.GetProperty("Value")!.SetValue(array.GetValue(i), new INT { Dec = read[i] }.Value);
                                    }
                                }
                                else if (property.PropertyType.Name is "DINT[]")
                                {
                                    // 读取值
                                    int[] read = (int[])from[index].Value;
                                    // 设定值
                                    for (int i = 0; i < array.Length; i++)
                                    {
                                        array.SetValue(Activator.CreateInstance(elementType), i);
                                        elementType.GetProperty("Value")!.SetValue(array.GetValue(i), new DINT { Dec = read[i] }.Value);
                                    }
                                }
                                else if (property.PropertyType.Name is "LINT[]")
                                {
                                    // 读取值
                                    long[] read = (long[])from[index].Value;
                                    // 设定值
                                    for (int i = 0; i < array.Length; i++)
                                    {
                                        array.SetValue(Activator.CreateInstance(elementType), i);
                                        elementType.GetProperty("Value")!.SetValue(array.GetValue(i), new LINT { Dec = read[i] }.Value);
                                    }
                                }
                                else if (property.PropertyType.Name is "UINT[]")
                                {
                                    // 读取值
                                    ushort[] read = (ushort[])from[index].Value;
                                    // 设定值
                                    for (int i = 0; i < array.Length; i++)
                                    {
                                        array.SetValue(Activator.CreateInstance(elementType), i);
                                        elementType.GetProperty("Value")!.SetValue(array.GetValue(i), new UINT { Dec = read[i] }.Value);
                                    }
                                }
                                else if (property.PropertyType.Name is "UDINT[]")
                                {
                                    // 读取值
                                    uint[] read = (uint[])from[index].Value;
                                    // 设定值
                                    for (int i = 0; i < array.Length; i++)
                                    {
                                        array.SetValue(Activator.CreateInstance(elementType), i);
                                        elementType.GetProperty("Value")!.SetValue(array.GetValue(i), new UDINT { Dec = read[i] }.Value);
                                    }
                                }
                                else if (property.PropertyType.Name is "ULINT[]")
                                {
                                    // 读取值
                                    ulong[] read = (ulong[])from[index].Value;
                                    // 设定值
                                    for (int i = 0; i < array.Length; i++)
                                    {
                                        array.SetValue(Activator.CreateInstance(elementType), i);
                                        elementType.GetProperty("Value")!.SetValue(array.GetValue(i), new ULINT { Dec = read[i] }.Value);
                                    }
                                }
                                else if (property.PropertyType.Name is "REAL[]")
                                {
                                    // 读取值
                                    float[] read = (float[])from[index].Value;
                                    // 设定值
                                    for (int i = 0; i < array.Length; i++)
                                    {
                                        array.SetValue(Activator.CreateInstance(elementType), i);
                                        elementType.GetProperty("Value")!.SetValue(array.GetValue(i), new REAL { Dec = read[i] }.Value);
                                    }
                                }
                                else if (property.PropertyType.Name is "LREAL[]")
                                {
                                    // 读取值
                                    double[] read = (double[])from[index].Value;
                                    // 设定值
                                    for (int i = 0; i < array.Length; i++)
                                    {
                                        array.SetValue(Activator.CreateInstance(elementType), i);
                                        elementType.GetProperty("Value")!.SetValue(array.GetValue(i), new LREAL { Dec = read[i] }.Value);
                                    }
                                }
                                else if (property.PropertyType.Name is "WORD[]")
                                {
                                    // 读取值
                                    ushort[] read = (ushort[])from[index].Value;
                                    // 设定值
                                    for (int i = 0; i < array.Length; i++)
                                    {
                                        array.SetValue(Activator.CreateInstance(elementType), i);
                                        elementType.GetProperty("Value")!.SetValue(array.GetValue(i), new WORD { Dec = read[i] }.Value);
                                    }
                                }
                                else if (property.PropertyType.Name is "DWORD[]")
                                {
                                    // 读取值
                                    uint[] read = (uint[])from[index].Value;
                                    // 设定值
                                    for (int i = 0; i < array.Length; i++)
                                    {
                                        array.SetValue(Activator.CreateInstance(elementType), i);
                                        elementType.GetProperty("Value")!.SetValue(array.GetValue(i), new DWORD { Dec = read[i] }.Value);
                                    }
                                }
                                else if (property.PropertyType.Name is "LWORD[]")
                                {
                                    // 读取值
                                    ulong[] read = (ulong[])from[index].Value;
                                    // 设定值
                                    for (int i = 0; i < array.Length; i++)
                                    {
                                        array.SetValue(Activator.CreateInstance(elementType), i);
                                        elementType.GetProperty("Value")!.SetValue(array.GetValue(i), new LWORD { Dec = read[i] }.Value);
                                    }
                                }
                                else if (property.PropertyType.Name is "DATE[]")
                                {
                                    // 读取值
                                    ushort[] read = (ushort[])from[index].Value;
                                    // 设定值
                                    for (int i = 0; i < array.Length; i++)
                                    {
                                        array.SetValue(Activator.CreateInstance(elementType), i);
                                        elementType.GetProperty("Value")!.SetValue(array.GetValue(i), new DATE { Dec = read[i] }.Value);
                                    }
                                }
                                else if (property.PropertyType.Name is "TIME[]")
                                {
                                    // 读取值
                                    int[] read = (int[])from[index].Value;
                                    // 设定值
                                    for (int i = 0; i < array.Length; i++)
                                    {
                                        array.SetValue(Activator.CreateInstance(elementType), i);
                                        elementType.GetProperty("Value")!.SetValue(array.GetValue(i), new TIME { Dec = read[i] }.Value);
                                    }
                                }
                                else if (property.PropertyType.Name is "DATETIME[]")
                                {
                                    if (from[index].Value is Matrix matrix)
                                    {
                                        // 读取值
                                        byte[][] read = matrix.Elements.Cast<byte>().Chunk(matrix.Dimensions[1]).ToArray();
                                        // 设定值
                                        for (int i = 0; i < array.Length; i++)
                                        {
                                            array.SetValue(Activator.CreateInstance(elementType), i);
                                            elementType.GetProperty("Value")!.SetValue(array.GetValue(i), read[i]);
                                        }
                                    }
                                }
                                else if (property.PropertyType.Name is "DTL[]")
                                {
                                    if (from[index].Value is ExtensionObject[] extension)
                                    {
                                        for (int i = 0; i < array.Length; i++)
                                        {
                                            // 读取值
                                            byte[] bytes = (byte[])extension[i].Body;
                                            byte[] value = new byte[bytes.Length];
                                            (value[0], value[1]) = (bytes[1], bytes[0]);
                                            Array.Copy(bytes, 2, value, 2, 6);
                                            (value[8], value[9], value[10], value[11]) = (bytes[11], bytes[10], bytes[9], bytes[8]);
                                            // 设定值
                                            array.SetValue(Activator.CreateInstance(elementType), i);
                                            elementType.GetProperty("Value")!.SetValue(array.GetValue(i), value);
                                        }
                                    }
                                }
                            }
                        }
                        else
                        {
                            // 获取Value属性
                            PropertyInfo valueProperty = property.PropertyType.GetProperty("Value")!;

                            if (property.PropertyType.Name is "BOOL" or "BYTE" or "CHAR" or "SINT" or "USINT")
                            {
                                valueProperty.SetValue(item, from[index].Value);
                            }
                            else if (property.PropertyType.Name is "INT")
                            {
                                valueProperty.SetValue(item, new INT { Dec = (short)from[index].Value }.Value);
                            }
                            else if (property.PropertyType.Name is "DINT")
                            {
                                valueProperty.SetValue(item, new DINT { Dec = (int)from[index].Value }.Value);
                            }
                            else if (property.PropertyType.Name is "LINT")
                            {
                                valueProperty.SetValue(item, new LINT { Dec = (long)from[index].Value }.Value);
                            }
                            else if (property.PropertyType.Name is "UINT")
                            {
                                valueProperty.SetValue(item, new UINT { Dec = (ushort)from[index].Value }.Value);
                            }
                            else if (property.PropertyType.Name is "UDINT")
                            {
                                valueProperty.SetValue(item, new UDINT { Dec = (uint)from[index].Value }.Value);
                            }
                            else if (property.PropertyType.Name is "ULINT")
                            {
                                valueProperty.SetValue(item, new ULINT { Dec = (ulong)from[index].Value }.Value);
                            }
                            else if (property.PropertyType.Name is "REAL")
                            {
                                valueProperty.SetValue(item, new REAL { Dec = (float)from[index].Value }.Value);
                            }
                            else if (property.PropertyType.Name is "LREAL")
                            {
                                valueProperty.SetValue(item, new LREAL { Dec = (double)from[index].Value }.Value);
                            }
                            else if (property.PropertyType.Name is "WORD")
                            {
                                valueProperty.SetValue(item, new WORD { Dec = (ushort)from[index].Value }.Value);
                            }
                            else if (property.PropertyType.Name is "DWORD")
                            {
                                valueProperty.SetValue(item, new DWORD { Dec = (uint)from[index].Value }.Value);
                            }
                            else if (property.PropertyType.Name is "LWORD")
                            {
                                valueProperty.SetValue(item, new LWORD { Dec = (ulong)from[index].Value }.Value);
                            }
                            else if (property.PropertyType.Name is "DATE")
                            {
                                valueProperty.SetValue(item, new DATE { Dec = (ushort)from[index].Value }.Value);
                            }
                            else if (property.PropertyType.Name is "TIME")
                            {
                                valueProperty.SetValue(item, new TIME { Dec = (int)from[index].Value }.Value);
                            }
                            else if (property.PropertyType.Name is "DATETIME")
                            {
                                valueProperty.SetValue(item, (byte[])from[index].Value);
                            }
                            else if (property.PropertyType.Name is "DTL")
                            {
                                byte[] bytes = (byte[])((ExtensionObject)from[index].Value).Body;
                                byte[] value = new byte[bytes.Length];
                                (value[0], value[1]) = (bytes[1], bytes[0]);
                                Array.Copy(bytes, 2, value, 2, 6);
                                (value[8], value[9], value[10], value[11]) = (bytes[11], bytes[10], bytes[9], bytes[8]);
                                valueProperty.SetValue(item, value);
                            }
                        }

                        index++;
                    }   
                }
            }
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
}
