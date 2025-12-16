using CoreLibrary.Component;
using log4net;
using MirrorHA.Module;
using Newtonsoft.Json.Linq;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
using System.Text.RegularExpressions;

namespace MirrorHA.Common
{
    /// <summary>
    /// 进程监控
    /// </summary>
    public class Monitor
    {
        /// <summary>
        /// 日志
        /// </summary>
        public ILog? Log { get; set; }

        /// <summary>
        /// 是否启动
        /// </summary>
        public bool IsActived { get; set; }

        /// <summary>
        /// 进程列表
        /// </summary>
        private ConcurrentDictionary<string, ProcessStartInfo> processes { get; set; } = new ConcurrentDictionary<string, ProcessStartInfo>();

        /// <summary>
        /// 全部进程
        /// </summary>
        private Process[] systemProcesses { get; set; } = Process.GetProcesses();

        /// <summary>
        /// HTTP通信组件
        /// </summary>
        private HttpComponent httpComponent { get; set; } = new HttpComponent();

        /// <summary>
        /// 网络接口组件
        /// </summary>
        private NetworkComponent Network { get; set; } = new NetworkComponent();

        /// <summary>
        /// 是否启动完成
        /// </summary>
        public bool IsStarted { get; set; } = true;

        /// <summary>
        /// 构造函数
        /// </summary>
        public Monitor()
        {
            Log = LogManager.GetLogger($"Monitor");
        }

        /// <summary>
        /// 实例化
        /// </summary>
        public void Instance()
        {
            // 初始化
            processes = new ConcurrentDictionary<string, ProcessStartInfo>();

            if (Unities.Config != null && Unities.Config.Monitor != null && Unities.Config.Monitor.Any())
            {
                foreach (MonitorConfig monitor in Unities.Config.Monitor)
                {
                    if (!monitor.IsEnabled) continue;

                    if (!string.IsNullOrEmpty(monitor.Ethernet) && !string.IsNullOrEmpty(monitor.IP))
                    {
                        // 删除首选以外地址
                        if (Network.RemoveDuplicateAddress(monitor.IP, monitor.Ethernet))
                        {
                            Log?.Debug($"删除无效地址 {monitor.IP}");
                        }
                    }

                    if (!string.IsNullOrEmpty(monitor.Name) && !string.IsNullOrEmpty(monitor.FileName))
                    {
                        ProcessStartInfo info = new ProcessStartInfo
                        {
                            // 无窗体
                            CreateNoWindow = true,
                            // 隐藏窗体
                            WindowStyle = ProcessWindowStyle.Hidden,
                            // 当前工作目录
                            WorkingDirectory = monitor.WorkingDirectory,
                            // 文件名
                            FileName = Path.Combine($"{monitor.WorkingDirectory}", $"{monitor.FileName}"),
                            // 参数
                            Arguments = monitor.Arguments,
                            // 定向输出
                            RedirectStandardOutput = true,
                        };

                        if (!processes.ContainsKey(monitor.Name))
                        {
                            // 添加进程列表
                            processes.TryAdd(monitor.Name, info);
                        }
                        else
                        {
                            // 更新进程列表
                            processes[monitor.Name] = info;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 是否被实例化
        /// </summary>
        /// <returns></returns>
        public bool IsInstanced() => processes.Any();

        /// <summary>
        /// 启动
        /// </summary>
        /// <param name="update">是否更新</param>
        public void Start(bool update = false)
        {
            if (IsActived && !update) return;
            IsActived = true;

            // 启动
            IsStarted = false;

            if (processes.Any())
            {
                foreach (string key in processes.Keys)
                {
                    // 监控文件配置
                    MonitorConfig? monitor = Unities.Config!.Monitor!.FirstOrDefault(m => $"{Path.Combine($"{m.WorkingDirectory}", $"{m.FileName}")}" == processes[key].FileName && m.IsEnabled);

                    Process? process = GetProcess(processes[key]);

                    // 进程不存在时
                    if (process == null)
                    {
                        if (monitor != null && !string.IsNullOrEmpty(monitor.IP))
                        {
                            // 获取以太网适配器
                            NetworkInterface? eth = Network.GetNetworkInterface(monitor.IP);

                            // 不存在时
                            if (eth == null)
                            {
                                // 追加地址
                                Network.AddAddress(monitor.Ethernet, monitor.IP!, monitor.Mask);

                                if (Network.IsOnlineHost(monitor.IP))
                                {
                                    Log?.Debug($"追加地址: {monitor.Ethernet} [{monitor.IP}/{monitor.Mask}]");
                                }
                            }
                        }

                        // 实例化
                        process = new Process { StartInfo = processes[key] };
                        // 配置进程关闭事件
                        ProcessExited(process, key);

                        if (process.Start())
                        {
                            string waitfor = $"{monitor?.WaitForResponse}";

                            // 是否等待进程启动完成反馈
                            if (!string.IsNullOrEmpty(waitfor) &&
                                !string.Equals(waitfor, bool.FalseString, StringComparison.OrdinalIgnoreCase))
                            {
                                if (waitfor.StartsWith("WaitForInputIdle#", StringComparison.OrdinalIgnoreCase))
                                {
                                    if (int.TryParse(waitfor.Substring("WaitForInputIdle#".Length), out int timeout))
                                    {
                                        if (timeout > 0)
                                        {
                                            // 等待应用程序进入空闲状态
                                            process.WaitForInputIdle(timeout);
                                        }
                                        else
                                        {
                                            // 等待应用程序进入空闲状态
                                            process.WaitForInputIdle();
                                        }
                                    }
                                    else
                                    {
                                        // 等待应用程序进入空闲状态
                                        process.WaitForInputIdle();
                                    }
                                }
                                else
                                {
                                    string? response;
                                    do
                                    {
                                        // 读取输出信息
                                        response = $"{process.StandardOutput.ReadLine()}";
                                    } while (!string.Equals(waitfor, bool.TrueString, StringComparison.OrdinalIgnoreCase) &&
                                             !response.StartsWith(waitfor, StringComparison.OrdinalIgnoreCase));
                                }
                            }

                            if (monitor != null && (Unities.IsActived ?? false))
                            {
                                if (monitor.Command != null && monitor.Command.Any())
                                {
                                    // 执行命令
                                    _ = Run(monitor.Command);
                                }
                            }
                        }
                        else
                        {
                            Log?.Error($"启动进程失败: {key}");
                        }
                    }
                    else if (!process.HasExited && !update)
                    {
                        if (GetCommandLine(process, out StringBuilder commandLine))
                        {
                            ProcessStartInfo info = processes[key];

                            if ($"{info.FileName}" == commandLine.ToString())
                            {
                                // 配置进程关闭事件
                                ProcessExited(process, key);
                            }
                        }
                    }
                }
            }

            // 启动完成
            IsStarted = true;
        }

        /// <summary>
        /// 停止
        /// </summary>
        public void Stop()
        {
            if (!IsActived) return;
            IsActived = false;
        }

        /// <summary>
        /// 获取进程
        /// </summary>
        /// <param name="info">进程信息</param>
        /// <returns>进程</returns>
        private Process? GetProcess(ProcessStartInfo info)
        {
            Process? result = null;

            // 重新获取全部进程
            systemProcesses = Process.GetProcesses();

            // 根据名称获取进程
            //Process[] processes = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(info.FileName));
            foreach (Process process in systemProcesses)
            {
                // 获取命令行参数
                if (GetCommandLine(process, out StringBuilder command))
                {
                    // 判断进程是否已经存在
                    if (this.processes.Values.Any(x => x.FileName == command.ToString()))
                    {
                        result = process;
                        break;
                    }
                }
            }

            return result;
        }

        // 导入Windows API函数
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, out uint lpdwSize);

        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern IntPtr OpenProcess(uint processAccess, bool bInheritHandle, int processId);

        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);

        /// <summary>
        /// 获取进程命令行
        /// </summary>
        /// <param name="process">进程</param>
        /// <param name="commandLine">命令行</param>
        /// <returns>是否成功</returns>
        private bool GetCommandLine(Process process, out StringBuilder commandLine)
        {
            const int MAX_PATH = 128;
            const uint PROCESS_QUERY_INFORMATION = 0x0400;
            const uint PROCESS_VM_READ = 0x0010;

            commandLine = new StringBuilder(MAX_PATH);

            // 打开进程
            IntPtr processHandle = OpenProcess(PROCESS_QUERY_INFORMATION | PROCESS_VM_READ, false, process.Id);

            uint size = (uint)commandLine.Capacity;
            return QueryFullProcessImageName(processHandle, 0, commandLine, out size);
        }

        /// <summary>
        /// 执行任务
        /// </summary>
        /// <param name="commmand">命令</param>
        private bool Run(List<string> commmand)
        {
            bool result = true;
            string pattern = @"\[(\w+)\](\S+)";

            foreach (string item in commmand)
            {
                Match match = Regex.Match(item, pattern);
                if (match.Success)
                {
                    // HTTP方法
                    HttpMethod httpMethod = new HttpMethod(match.Groups[1].Value);
                    // 地址
                    string url = match.Groups[2].Value;

                    JObject? request = httpComponent.Request(httpMethod, url);
                    if (!httpComponent.IsOK(request))
                    {
                        Log?.Error($"命令执行失败: {item}");
                        result = false;
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 进程关闭事件
        /// </summary>
        /// <param name="process">进程</param>
        /// <param name="name">监控文件配置名称</param>
        private void ProcessExited(Process process, string name)
        {
            if (!(Unities.IsActived ?? false) || !IsActived) return;

            process.EnableRaisingEvents = true;
            process.Exited += (sender, e) =>
            {
                if (!(Unities.IsActived ?? false) ||
                    !IsActived ||
                    Unities.Config?.Monitor?.FirstOrDefault(x => x.Name == name && x.IsEnabled) == null)
                    return;

                try
                {
                    // 监控文件配置
                    MonitorConfig? monitor = Unities.Config!.Monitor!.FirstOrDefault(m => $"{Path.Combine($"{m.WorkingDirectory}", $"{m.FileName}")}" == processes[name].FileName && m.IsEnabled);

                    // 重新获取全部进程
                    systemProcesses = Process.GetProcesses();

                    if (GetProcess(processes[name]) is null)
                    {
                        // 实例化
                        process = new Process { StartInfo = processes[name] };
                        // 配置进程关闭事件
                        ProcessExited(process, name);

                        if (process.Start())
                        {
                            string waitfor = $"{monitor?.WaitForResponse}";

                            // 是否等待进程启动完成反馈
                            if (!string.IsNullOrEmpty(waitfor) &&
                                !string.Equals(waitfor, bool.FalseString))
                            {
                                if (waitfor.StartsWith("WaitForInputIdle#", StringComparison.OrdinalIgnoreCase))
                                {
                                    if (int.TryParse(waitfor.Substring("WaitForInputIdle#".Length), out int timeout))
                                    {
                                        if (timeout > 0)
                                        {
                                            // 等待应用程序进入空闲状态
                                            process.WaitForInputIdle(timeout);
                                        }
                                        else
                                        {
                                            // 等待应用程序进入空闲状态
                                            process.WaitForInputIdle();
                                        }
                                    }
                                    else
                                    {
                                        // 等待应用程序进入空闲状态
                                        process.WaitForInputIdle();
                                    }
                                }
                                else
                                {
                                    string? response;
                                    do
                                    {
                                        // 读取输出信息
                                        response = $"{process.StandardOutput.ReadLine()}";
                                    } while (!string.Equals(waitfor, bool.TrueString, StringComparison.OrdinalIgnoreCase) &&
                                             !response.StartsWith(waitfor, StringComparison.OrdinalIgnoreCase));
                                }
                            }

                            if (monitor != null && (Unities.IsActived ?? false))
                            {
                                if (monitor.Command != null && monitor.Command.Any())
                                {
                                    // 执行命令
                                    _ = Run(monitor.Command);
                                }
                            }
                        }
                        else
                        {
                            Log?.Error($"启动进程失败: {name}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log?.Error(ex.ToString());
                }
            };
        }

        /// <summary>
        /// 获取进程
        /// </summary>
        /// <returns></returns>
        public object Get()
        {
            // 返回值
            List<object> result = new List<object>();

            // 被查询的文件
            List<string> filename = processes.Values.Select(x => Path.GetFileNameWithoutExtension(x.FileName)).Distinct().ToList();

            foreach (string name in filename)
            {
                // 获取进程
                Process[] process = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(name));

                if (process.Any())
                {
                    foreach (Process item in process)
                    {
                        // 获取命令行参数
                        if (GetCommandLine(item, out StringBuilder command))
                        {
                            //KeyValuePair<string, ProcessStartInfo> info = processes.FirstOrDefault(x => x.Value.FileName == command.ToString());
                            MonitorConfig? info = Unities.Config?.Monitor?.FirstOrDefault(m => $"{Path.Combine($"{m.WorkingDirectory}", $"{m.FileName}")}" == command.ToString());

                            result.Add(new
                            {
                                item.Id,
                                info?.Name,
                                Command = command.ToString(),
                                info?.Arguments
                            });
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 杀掉进程
        /// </summary>
        /// <param name="processId">进程ID</param>
        /// <param name="entireProcessTree">杀掉进程及其所有子进程</param>
        /// <returns>是否成功</returns>
        public bool Kill(int processId, bool entireProcessTree = true)
        {
            bool result = false;

            try
            {
                // 根据ID获取进程
                Process process = Process.GetProcessById(processId);
                Log?.Debug($"结束进程: {process.Id} {process.ProcessName}");

                // 杀掉进程、或其所有子进程
                process.Kill(entireProcessTree);

                // 等待进程确实结束
                process.WaitForExit();

                // 重新获取全部进程
                systemProcesses = Process.GetProcesses();

                result = true;
            }
            catch (Exception ex)
            {
                Log?.LogError(ex);
            }

            return result;
        }

        /// <summary>
        /// 杀掉全部进程
        /// </summary>
        /// <param name="entireProcessTree">杀掉进程及其所有子进程</param>
        /// <returns>是否成功</returns>
        public bool KillAll(bool entireProcessTree = true)
        {
            bool result = false;

            try
            {
                foreach (string key in processes.Keys)
                {
                    // 获取进程
                    ProcessStartInfo item = processes[key];
                    Process? process = GetProcess(item);

                    if (process != null)
                    {
                        // 监控文件配置
                        MonitorConfig? monitor = Unities.Config!.Monitor!.FirstOrDefault(m => $"{Path.Combine($"{m.WorkingDirectory}", $"{m.FileName}")}" == processes[key].FileName && m.IsEnabled);

                        if (monitor != null && !string.IsNullOrEmpty(monitor.IP))
                        {
                            // 获取以太网适配器
                            NetworkInterface? eth = Network.GetNetworkInterface(monitor.IP);

                            if (eth != null)
                            {
                                // 删除地址
                                Network.RemoveAddress(monitor.Ethernet, monitor.IP);
                                Log?.Debug($"删除地址: {eth.Name} [{monitor.IP}]");
                            }
                        }

                        Log?.Debug($"结束进程: {process.Id} {process.ProcessName}");

                        // 杀掉进程、或其所有子进程
                        process.Kill(entireProcessTree);

                        // 等待进程确实结束
                        process.WaitForExit();
                    }
                }

                // 重新获取全部进程
                systemProcesses = Process.GetProcesses();

                result = true;
            }
            catch (Exception ex)
            {
                Log?.LogError(ex);
            }

            return result;
        }

        /// <summary>
        /// 删除监控地址
        /// </summary>
        public void RemoveAddress()
        {
            //if (processes.Any())
            //{
            //    foreach (string key in processes.Keys)
            //    {
            //        // 监控文件配置
            //        MonitorConfig? monitor = Unities.Config!.Monitor!.FirstOrDefault(m => $"{m.WorkingDirectory}{m.FileName}" == processes[key].FileName && m.IsEnabled);

            //        if (monitor != null && !string.IsNullOrEmpty(monitor.IP))
            //        {
            //            // 获取以太网适配器
            //            NetworkInterface? eth = Network.GetNetworkInterface(monitor.IP);

            //            if (eth != null)
            //            {
            //                // 删除地址
            //                Network.RemoveAddress(monitor.Ethernet, monitor.IP);
            //            }
            //        }
            //    }
            //}

            // 监控文件配置
            if (Unities.Config?.Monitor != null && Unities.Config.Monitor.Any())
            {
                foreach(MonitorConfig monitor in Unities.Config!.Monitor)
                {
                    if (!string.IsNullOrEmpty(monitor.IP))
                    {
                        // 获取以太网适配器
                        NetworkInterface? eth = Network.GetNetworkInterface(monitor.IP);

                        if (eth != null)
                        {
                            // 删除地址
                            Network.RemoveAddress(monitor.Ethernet, monitor.IP);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 检查配置是否有效
        /// </summary>
        /// <returns>检查结果</returns>
        public List<string> CheckConfig(List<MonitorConfig>? config = null)
        {
            List<string> result = new List<string>();

            if (config != null && config.Any())
            {
                // 检查主键是否重复
                ILookup<string, string> names = config.Select(config => config.Name).ToLookup(name => name);
                IEnumerable<string> repeat = names.Where(x => x.Count() > 1).Select(x => x.Key);
                if (repeat.Any())
                {
                    result.Add($"名称重复: {string.Join(',', repeat)}");
                }

                foreach (MonitorConfig item in config)
                {
                    if (!item.IsEnabled) continue;

                    // 检查监控文件是否正确
                    string filePath = Path.Combine($"{item.WorkingDirectory}", $"{item.FileName}");
                    if (!File.Exists(filePath))
                    {
                        result.Add($"监控文件有误: {filePath}");
                    }

                    // 检查地址是否正确
                    if (!IPAddress.TryParse(item.IP, out IPAddress? address))
                    {
                        result.Add($"地址有误: {item.IP}");
                    }
                    // 检查子网掩码是否正确
                    else
                    {
                        // 子网掩码转为uint类型(字节数组为小端序)
                        uint mask = BitConverter.ToUInt32(IPAddress.Parse(item.Mask).GetAddressBytes().Reverse().ToArray(), 0);
                        if (((mask & (mask + 1)) != mask))
                        {
                            result.Add($"地址 {item.IP} 的子网掩码有误: {item.Mask}");
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 检查是配置是否有变更
        /// </summary>
        /// <param name="config">变更配置</param>
        /// <returns>变更项</returns>
        public Dictionary<string, List<string>> ChangedConfig(List<MonitorConfig> config)
        {
            // 变更项
            Dictionary<string, List<string>> result = new Dictionary<string, List<string>>();

            foreach (MonitorConfig item in config)
            {
                List<string> list = new List<string>();

                // 获取配置
                MonitorConfig? monitor = Unities.Config?.Monitor?.FirstOrDefault(x => x.Name == item.Name);
                if (monitor != null)
                {
                    // 当前工作目录变更
                    if (!Unities.StringCompare(monitor.WorkingDirectory, item.WorkingDirectory))
                    {
                        list.Add("WorkingDirectory");
                    }

                    // 文件名变更
                    if (!Unities.StringCompare(monitor.FileName, item.FileName))
                    {
                        list.Add("FileName");
                    }

                    // 参数变更
                    if (!Unities.StringCompare(monitor.Arguments, item.Arguments))
                    {
                        list.Add("Arguments");
                    }

                    // 以太网适配器变更
                    if (!Unities.StringCompare(monitor.Ethernet, item.Ethernet))
                    {
                        list.Add("Ethernet");
                    }

                    // 地址变更
                    if (!Unities.StringCompare(monitor.IP, item.IP))
                    {
                        list.Add("IP");
                    }

                    // 子网掩码变更
                    if (!Unities.StringCompare(monitor.Mask, item.Mask))
                    {
                        list.Add("Mask");
                    }

                    // 是否等待反馈信息变更
                    if (monitor.WaitForResponse != item.WaitForResponse)
                    {
                        list.Add("WaitForResponse");
                    }

                    // 命令行变更
                    if (!Unities.ListCompare(monitor.Command, item.Command))
                    {
                        list.Add("Command");
                    }

                    // Service API地址变更
                    if (!Unities.ListCompare(monitor.ServiceApi, item.ServiceApi))
                    {
                        list.Add("ServiceApi");
                    }

                    // 是否有效变更
                    if (monitor.IsEnabled != item.IsEnabled)
                    {
                        list.Add(item.IsEnabled ? "Enabled" : "Disabled");
                    }
                }
                else
                {
                    // 追加新项目
                    list.Add("Add");
                }

                if (list.Any())
                {
                    result.Add(item.Name, list);
                }
            }

            if (Unities.Config?.Monitor != null)
            {
                foreach (MonitorConfig item in Unities.Config?.Monitor!)
                {
                    // 获取配置
                    MonitorConfig? monitor = config?.FirstOrDefault(x => x.Name == item.Name);

                    if (monitor == null)
                    {
                        result.Add(item.Name, new List<string>() { "Remove" });
                    }
                }
            }

            return result;
        }
    }
}
