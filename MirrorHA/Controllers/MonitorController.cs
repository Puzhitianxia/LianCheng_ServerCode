using Microsoft.AspNetCore.Mvc;
using MirrorHA.Common;
using MirrorHA.Module;
using System.Net.NetworkInformation;

namespace MirrorHA.Controllers
{
    /// <summary>
    /// 文件监视
    /// </summary>
    [ApiController]
    [Route("[controller]")]
    public class MonitorController : ControllerBase
    {
        /// <summary>
        /// 日志
        /// </summary>
        private ILogger? log { get; set; }

        /// <summary>
        /// 构造方法
        /// </summary>
        /// <param name="logger">Logger</param>
        public MonitorController(ILogger<MonitorController> logger)
        {
            log = logger;
        }

        /// <summary>
        /// 获取配置
        /// </summary>
        /// <returns>配置</returns>
        [HttpGet("Config")]
        public IActionResult GetConfig()
        {
            return new JsonResult(Unities.Config?.Monitor);
        }

        /// <summary>
        /// 设置配置
        /// </summary>
        /// <param name="config">配置</param>
        [HttpPut("Config")]
        public IActionResult SetConfig([FromBody] List<MonitorConfig> config)
        {
            // 检查配置是否有效
            List<string> error = Unities.Monitor.CheckConfig(config);

            if (error.Any())
            {
                Unities.Monitor.Log?.Error(error.ConvertJosn());
                return BadRequest(error);
            }

            // 活动状态
            if (Unities.IsActived ?? false)
            {
                // 配置是否有更新
                Dictionary<string, List<string>> changedItems = Unities.Monitor.ChangedConfig(config);

                if (changedItems.Any())
                {
                    // 停止进程监控
                    Unities.Monitor.Stop();

                    // 检查过的新地址<Ethernet, IP, Mask, valid>
                    List<(string, string, string, bool)> checkedNewAddress = new List<(string, string, string, bool)>();
                    // 检查过的移除地址<Ethernet, IP, Mask>
                    List<(string, string)> checkedRemoveAddress = new List<(string, string)>();

                    CoreLibrary.Component.NetworkComponent network = new CoreLibrary.Component.NetworkComponent();

                    foreach (KeyValuePair<string, List<string>> item in changedItems)
                    {
                        // 追加项
                        if (item.Value[0] == "Add")
                        {
                            // 获取更新后地址
                            MonitorConfig? monitorConfig = config.FirstOrDefault(x => x.Name == item.Key);

                            if (monitorConfig != null && !string.IsNullOrEmpty(monitorConfig.IP) && !checkedNewAddress.Any(x => x.Item2 == monitorConfig.IP))
                            {
                                // 检查地址是否在线
                                if (network.IsOnlineHost(monitorConfig!.IP!, 0))
                                {
                                    NetworkInterface? eth = network.GetNetworkInterface(monitorConfig!.IP!);

                                    if (eth == null)
                                    {
                                        error.Add($"地址有误: {monitorConfig.IP}");

                                        // 检查过的新地址<Ethernet, IP, Mask, valid>
                                        checkedNewAddress.Add((monitorConfig.Ethernet!, monitorConfig.IP!, monitorConfig.Mask!, false));

                                        continue;
                                    }
                                }

                                // 检查过的新地址<Ethernet, IP, Mask, valid>
                                checkedNewAddress.Add((monitorConfig.Ethernet!, monitorConfig.IP!, monitorConfig.Mask!, true));
                            }
                        }
                        // 删除项
                        else if (item.Value[0] == "Remove" || item.Value.Contains("Disabled"))
                        {
                            // 获取更新前地址
                            MonitorConfig? monitorConfig = Unities.Config?.Monitor?.FirstOrDefault(x => x.Name == item.Key && x.IsEnabled);

                            if (monitorConfig != null && !string.IsNullOrEmpty(monitorConfig.IP) &&
                                // 地址不存在
                                !config.Any(x => x.IP == monitorConfig.IP && x.IsEnabled) &&
                                // 未检查过的地址
                                !checkedRemoveAddress.Any(x => x.Item2 == monitorConfig.IP))
                            {
                                DatabaseConfig? databaseConfig = Unities.Config?.Database?.FirstOrDefault(x => x.IP == monitorConfig.IP && x.IsEnabled);
                                // 数据库配置中地址不存在
                                if (databaseConfig == null)
                                {
                                    // 检查过的移除地址<Ethernet, IP>
                                    checkedRemoveAddress.Add((monitorConfig.Ethernet!, monitorConfig.IP!));
                                }
                            }
                        }
                        // 变更
                        else
                        {
                            // 地址、子网掩码、或以太网适配器变更
                            if (item.Value.Contains("IP") || item.Value.Contains("Mask") || item.Value.Contains("Ethernet"))
                            {
                                // 获取更新后地址
                                MonitorConfig? monitorConfig = config.FirstOrDefault(x => x.Name == item.Key);

                                if (monitorConfig != null && !string.IsNullOrEmpty(monitorConfig.IP) &&
                                    // 未检查过的地址
                                    !checkedNewAddress.Any(x => x.Item2 == monitorConfig.IP))
                                {
                                    // 检查地址是否在线
                                    if (network.IsOnlineHost(monitorConfig!.IP!, 0))
                                    {
                                        NetworkInterface? eth = network.GetNetworkInterface(monitorConfig!.IP!);

                                        if (eth == null)
                                        {
                                            error.Add($"地址有误: {monitorConfig.IP}");

                                            // 检查过的新地址<Ethernet, IP, Mask, valid>
                                            checkedNewAddress.Add((monitorConfig.Ethernet!, monitorConfig.IP!, monitorConfig.Mask!, false));

                                            continue;
                                        }
                                    }
                                    else
                                    {
                                        // 检查过的新地址<Ethernet, IP, Mask, valid>
                                        checkedNewAddress.Add((monitorConfig.Ethernet!, monitorConfig.IP!, monitorConfig.Mask!, true));
                                    }
                                }

                                // 获取更新前地址
                                monitorConfig = Unities.Config?.Monitor?.FirstOrDefault(x => x.Name == item.Key && x.IsEnabled);

                                if (monitorConfig != null && !string.IsNullOrEmpty(monitorConfig.IP) &&
                                    // 地址不存在
                                    !config.Any(x => x.IP == monitorConfig.IP && x.IsEnabled) &&
                                    // 未检查过的地址
                                    !checkedRemoveAddress.Any(x => x.Item2 == monitorConfig.IP))
                                {
                                    DatabaseConfig? databaseConfig = Unities.Config?.Database?.FirstOrDefault(x => x.IP == monitorConfig.IP && x.IsEnabled);
                                    // 数据库配置中地址不存在
                                    if (databaseConfig == null)
                                    {
                                        // 检查过的移除地址<Ethernet, IP>
                                        checkedRemoveAddress.Add((monitorConfig.Ethernet!, monitorConfig.IP!));
                                    }
                                }
                            }
                        }
                    }

                    if (error.Any())
                    {
                        Unities.Monitor.Log?.Error(error.ConvertJosn());
                        return BadRequest(error);
                    }
                    else
                    {
                        //// 删除地址
                        //foreach ((string eth, string ip) in checkedRemoveAddress)
                        //{
                        //    network.RemoveAddress(eth, ip);
                        //}

                        // 追加地址
                        foreach ((string eth, string ip, string mask, bool valid) in checkedNewAddress)
                        {
                            if (valid)
                            {
                                network.AddAddress(eth, ip, mask);
                                Unities.Database.Log?.Debug($"追加地址: {eth} [{ip}/{mask}]");
                            }
                        }

                        // 等待地址生效
                        foreach ((string eth, string ip, string mask, bool valid) in checkedNewAddress)
                        {
                            if (valid)
                            {
                                _ = network.IsOnlineHost(ip);
                            }
                        }
                    }

                    // 更新配置
                    Unities.Config!.Monitor = config;

                    // 持久化配置
                    Unities.Config.WriteJson(Unities.ConfigPath);

                    //if (Unities.Heartbeat != null && Unities.Heartbeat.Connector.Sockets.Any(x => x.Key != "Server"))
                    //{
                    //    // 同步配置
                    //    Unities.Monitor.Log?.Debug($"Send: {Heartbeat.Instruction.Synchronize}#Monitor#{config.ConvertJosn()}");
                    //    Unities.Heartbeat.Connector.Send($"{Heartbeat.Instruction.Synchronize}#Monitor#{config.ConvertJosn()}");
                    //}

                    // 实例化进程监控
                    Unities.Monitor.Instance();

                    // 启动进程监控
                    Unities.Monitor.Start(true);
                }
            }
            // 非活动状态
            else
            {
                // 配置是否有更新
                if (Unities.Config != null && Unities.Monitor.ChangedConfig(config).Any())
                {
                    // 更新配置
                    Unities.Config.Monitor = config;
                    Unities.Config.WriteJson(Unities.ConfigPath);

                    //if (Unities.Heartbeat != null && Unities.Heartbeat.Connector.Sockets.Any(x => x.Key != "Server"))
                    //{
                    //    // 同步配置
                    //    Unities.Monitor.Log?.Debug($"Send: {Heartbeat.Instruction.Synchronize}#Monitor#{config.ConvertJosn()}");
                    //    Unities.Heartbeat.Connector.Send($"{Heartbeat.Instruction.Synchronize}#Monitor#{config.ConvertJosn()}");
                    //}
                }

                // 实例化进程监控
                Unities.Monitor.Instance();
            }

            return new JsonResult(Unities.Config?.Monitor);
        }

        /// <summary>
        /// 获取当前进程列表
        /// </summary>
        /// <returns>进程列表</returns>
        [HttpGet]
        public IActionResult Get()
        {
            return new JsonResult(Unities.Monitor.Get());
        }

        /// <summary>
        /// 删除进程
        /// </summary>
        /// <param name="process">进程ID</param>
        /// <returns>是否删除成功</returns>
        [HttpDelete]
        public IActionResult Remove(int process)
        {
            return new JsonResult(Unities.Monitor.Kill(process));
        }
    }
}
