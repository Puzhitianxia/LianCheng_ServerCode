using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;

namespace CoreLibrary.Component
{
    /// <summary>
    /// 网络接口组件(只支持Windows系统)
    /// </summary>
    public class NetworkComponent : Class.Component
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        public NetworkComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public NetworkComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

        /// <summary>
        /// 获取指定IP的适配器
        /// </summary>
        /// <param name="ip">地址</param>
        /// <returns>适配器</returns>
        public NetworkInterface? GetNetworkInterface(string ip)
        {
            NetworkInterface? result = null;

            // 获取网络适配器
            NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();

            foreach (NetworkInterface networkInterface in interfaces)
            {
                try
                {
                    // 检查是否为以太网适配器
                    if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Ethernet)
                    {
                        // 获取IP地址信息
                        IPInterfaceProperties ipProperties = networkInterface.GetIPProperties();
                        UnicastIPAddressInformationCollection unicastAddresses = ipProperties.UnicastAddresses;

                        foreach (UnicastIPAddressInformation unicastAddress in unicastAddresses)
                        {
                            if (unicastAddress.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                            {
                                // 判断是否为指定地址
                                if ($"{unicastAddress.Address}" == ip)
                                {
                                    result = networkInterface;
                                    break;
                                }
                            }
                        }
                    }

                    if (result != null)
                    {
                        break;
                    }
                }
                catch
                {
                    ;
                }
            }

            return result;
        }

        /// <summary>
        /// 删除重复地址
        /// </summary>
        /// <param name="ip">地址</param>
        /// <param name="ethernet">网络接口</param>
        public bool RemoveDuplicateAddress(string ip, string? ethernet = null)
        {
            bool isRemoved = false;
            bool hasEthernet = !string.IsNullOrEmpty(ethernet);

            // 获取网络适配器
            NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();

            foreach (NetworkInterface networkInterface in interfaces)
            {
                try
                {
                    if (hasEthernet && networkInterface.Name != ethernet)
                    {
                        continue;
                    }

                    // 检查是否为以太网适配器
                    if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Ethernet)
                    {
                        // 获取IP地址信息
                        foreach (UnicastIPAddressInformation address in networkInterface.GetIPProperties().UnicastAddresses)
                        {
                            // IPv4 地址
                            if (address.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                            {
                                // 判断指定地址是否为非首选地址
#pragma warning disable CA1416 // 验证平台兼容性
                                if ($"{address.Address}" == ip && address.DuplicateAddressDetectionState != DuplicateAddressDetectionState.Preferred)
#pragma warning restore CA1416 // 验证平台兼容性
                                {
                                    // 删除地址
                                    RemoveAddress(networkInterface.Name, ip);
                                    isRemoved = true;
                                    break;
                                }
                            }
                        }
                    }

                    if (hasEthernet && isRemoved)
                    {
                        break;
                    }
                }
                catch
                {
                    ;
                }
            }

            return isRemoved;
        }

        /// <summary>
        /// 获取地址属性
        /// </summary>
        /// <param name="ip">地址</param>
        /// <param name="ethernet">网络接口</param>
        /// <returns>地址属性</returns>
        public DuplicateAddressDetectionState? GetDuplicateAddressDetectionState(string ip, string? ethernet = null)
        {
            DuplicateAddressDetectionState? result = null;

            // 获取网络适配器
            NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();

            foreach (NetworkInterface networkInterface in interfaces)
            {
                try
                {
                    if (!string.IsNullOrEmpty(ethernet) && networkInterface.Name != ethernet)
                    {
                        continue;
                    }

                    // 检查是否为以太网适配器
                    if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Ethernet)
                    {
                        // 获取IP地址信息
                        foreach (UnicastIPAddressInformation address in networkInterface.GetIPProperties().UnicastAddresses)
                        {
                            // IPv4 地址
                            if (address.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                            {
                                // 判断是否为指定地址
                                if ($"{address.Address}" == ip)
                                {
#pragma warning disable CA1416 // 验证平台兼容性
                                    result = address.DuplicateAddressDetectionState;
#pragma warning restore CA1416 // 验证平台兼容性
                                    break;
                                }
                            }
                        }
                    }

                    if (result != null)
                    {
                        break;
                    }
                }
                catch
                {
                    ;
                }
            }

            return result;
        }

        /// <summary>
        /// 获取网络接口
        /// </summary>
        /// <param name="name">网络接口名称</param>
        /// <returns>网络接口信息</returns>
        public object GetNetworkInterfaces(string[]? name = null)
        {
            List<NetworkInterface> networkInterfaces = NetworkInterface.GetAllNetworkInterfaces().ToList();

            var query = from i in networkInterfaces
                        // 是否仅用于接收数据
                        where !i.IsReceiveOnly &&
                        // 以太网
                        (i.NetworkInterfaceType == NetworkInterfaceType.Ethernet ||
                        // 无线网
                        i.NetworkInterfaceType == NetworkInterfaceType.Wireless80211) &&
                        // 不包含虚拟网卡
                        !i.Description.Contains("Virtual") &&
                        // 网络接口名称是否一致
                        ((name != null && name.Any()) ? name.Contains(i.Name) : true)
                        select new
                        {
                            i.Id,
                            // 网络接口的名称
                            i.Name,
                            // 网络接口的描述
                            i.Description,
                            // 网络接口的速度
                            Speed = FormatSpeed(i.Speed),
                            NetworkInterfaceType = i.NetworkInterfaceType.ToString(),
                            // 网络接口的物理（MAC）地址
                            PhysicalAddress = FormatMacAddress(i.GetPhysicalAddress().ToString()),
                            // 包含的IP地址
                            Address = from a in i.GetIPProperties().UnicastAddresses
                                      where a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork
                                      select new
                                      {
                                          Address = a.Address.ToString(),
                                          Mask = a.IPv4Mask.ToString(),
#pragma warning disable CA1416 // 验证平台兼容性
                                          State = a.DuplicateAddressDetectionState.ToString(),
                                          a.IsDnsEligible
#pragma warning restore CA1416 // 验证平台兼容性
                                      }
                        };

            return query;
        }

        /// <summary>
        /// 追加地址
        /// </summary>
        /// <param name="eth">以太网适配器</param>
        /// <param name="ip">地址</param>
        /// <param name="mask">子网掩码</param>
        public void AddAddress(string eth, string ip, string mask)
        {
            ProcessStartInfo info = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $" /C netsh interface ip add address name=\"{eth}\" address={ip} mask={mask}",
                UseShellExecute = true,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                Verb = "runas"
            };

            Process process = new Process();
            process.StartInfo = info;
            process.Start();
            process.WaitForExit();
        }

        /// <summary>
        /// 删除地址
        /// </summary>
        /// <param name="eth">以太网适配器</param>
        /// <param name="ip">地址</param>
        public void RemoveAddress(string eth, string ip)
        {
            ProcessStartInfo info = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $" /C netsh interface ip delete address name=\"{eth}\" address={ip}",
                UseShellExecute = true,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                Verb = "runas"
            };

            Process process = new Process();
            process.StartInfo = info;
            process.Start();
            process.WaitForExit();
        }

        /// <summary>
        /// 格式化MAC地址
        /// </summary>
        /// <param name="address">MAC地址</param>
        /// <returns>MAC地址</returns>
        public string FormatMacAddress(string address)
        {
            address = Regex.Replace(address, "[-:]", string.Empty);
            return string.Join("-", Enumerable.Range(0, address.Length)
                                              .Where(x => x % 2 != 0)
                                              .Select(x => address.Substring(x - 1, 2)));
        }

        /// <summary>
        /// 转换速率
        /// </summary>
        /// <param name="speed">速率</param>
        /// <returns>速率</returns>
        public string FormatSpeed(long speed)
        {
            // 返回值
            string result = "";
            // 单位
            string[] units = { "bps", "Kbps", "Mbps", "Gbps", "Tbps" };

            if (speed >= 0)
            {
                // 获取单位索引值
                int unit = (int)Math.Floor(Math.Log(speed, 1024));

                if (unit >= 0)
                {
                    // 限制单位索引在units数组长度范围内
                    if (unit >= units.Length) unit = units.Length - 1;

                    // 转换速率
                    double format = speed / Math.Pow(1024, unit);
                    result = $"{format:0.##} {units[unit]}";
                }
            }

            return result;
        }

        /// <summary>
        /// 格式化地址属性
        /// </summary>
        /// <param name="state">属性</param>
        /// <returns>文字</returns>
        public static string FormatDuplicateAddressDetectionState(DuplicateAddressDetectionState state)
        {
            return state == DuplicateAddressDetectionState.Invalid ? "无效" :
                   state == DuplicateAddressDetectionState.Tentative ? "试验" :
                   state == DuplicateAddressDetectionState.Duplicate ? "复制" :
                   state == DuplicateAddressDetectionState.Deprecated ? "弃用" :
                   state == DuplicateAddressDetectionState.Preferred ? "首选" : "";
        }

        /// <summary>
        /// 判断主机是否在线
        /// </summary>
        /// <param name="host">主机</param>
        /// <param name="retry">重试次数</param>
        /// <returns>是否在线</returns>
        public bool IsOnlineHost(string host, int retry = 3)
        {
            bool result = false;

            using (Ping ping = new Ping())
            {
                try
                {
                    PingReply reply = ping.Send(host);
                    if (reply.Status == IPStatus.Success)
                    {
                        result = true;
                    }
                    else if (retry > 0)
                    {
                        Thread.Sleep(1000);
                        result = IsOnlineHost(host, retry - 1);
                    }
                }
                catch (Exception ex)
                {
                    Log?.Error(ex.ToString());
                }
            }

            return result;
        }
    }
}
