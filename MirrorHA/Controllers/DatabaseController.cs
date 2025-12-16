using Microsoft.AspNetCore.Mvc;
using MirrorHA.Common;
using MirrorHA.Module;
using System.Net.NetworkInformation;

namespace MirrorHA.Controllers
{
    /// <summary>
    /// 数据库监控
    /// </summary>
    [ApiController]
    [Route("[controller]")]
    public class DatabaseController : ControllerBase
    {
        /// <summary>
        /// 日志
        /// </summary>
        private ILogger? log { get; set; }

        /// <summary>
        /// 构造方法
        /// </summary>
        /// <param name="logger">Logger</param>
        public DatabaseController(ILogger<DatabaseController> logger)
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
            return new JsonResult(Unities.Config?.Database);
        }

        /// <summary>
        /// 设置配置
        /// </summary>
        /// <param name="config">配置</param>
        [HttpPut("Config")]
        public IActionResult SetConfig([FromBody] List<DatabaseConfig> config)
        {
            // 检查配置是否有效
            List<string> error = Unities.Database.CheckConfig(config);

            if (error.Any())
            {
                Unities.Monitor.Log?.Error(error.ConvertJosn());
                return BadRequest(error);
            }

            // 活动状态
            if (Unities.IsActived ?? false)
            {
                // 配置是否有更新
                Dictionary<string, List<string>> changedItems = Unities.Database.ChangedConfig(config);

                if (changedItems.Any())
                {
                    // 停止数据库监控
                    Unities.Database.Stop();

                    // 检查过的新地址<Ethernet, IP, Mask, valid>
                    List<(string, string, string, bool)> checkedNewAddress = new List<(string, string, string, bool)>();
                    // 检查过的移除地址<Ethernet, IP>
                    List<(string, string)> checkedRemoveAddress = new List<(string, string)>();
                    List<(string, string)> checkedRemoveEthernet = new List<(string, string)>();

                    CoreLibrary.Component.NetworkComponent network = new CoreLibrary.Component.NetworkComponent();

                    foreach (KeyValuePair<string, List<string>> item in changedItems)
                    {
                        // 追加项
                        if (item.Value[0] == "Add")
                        {
                            // 获取更新后地址
                            DatabaseConfig? databaseConfig = config.FirstOrDefault(x => x.Name == item.Key);

                            if (databaseConfig != null && !string.IsNullOrEmpty(databaseConfig.IP) && !checkedNewAddress.Any(x => x.Item2 == databaseConfig.IP))
                            {
                                // 检查地址是否在线
                                if (network.IsOnlineHost(databaseConfig!.IP!, 0))
                                {
                                    NetworkInterface? eth = network.GetNetworkInterface(databaseConfig!.IP!);

                                    if (eth == null)
                                    {
                                        error.Add($"地址有误: {databaseConfig.IP}");

                                        // 检查过的新地址<Ethernet, IP, Mask, valid>
                                        checkedNewAddress.Add((databaseConfig.Ethernet!, databaseConfig.IP!, databaseConfig.Mask!, false));

                                        continue;
                                    }
                                }

                                // 检查过的新地址<Ethernet, IP, Mask, valid>
                                checkedNewAddress.Add((databaseConfig.Ethernet!, databaseConfig.IP!, databaseConfig.Mask!, true));
                            }
                        }
                        // 删除项
                        else if (item.Value[0] == "Remove" || item.Value.Contains("Disabled"))
                        {
                            // 获取更新前地址
                            DatabaseConfig? databaseConfig = Unities.Config?.Database?.FirstOrDefault(x => x.Name == item.Key && x.IsEnabled);

                            if (databaseConfig != null && !string.IsNullOrEmpty(databaseConfig.IP) &&
                                // 地址不存在
                                !config.Any(x => x.IP == databaseConfig.IP && x.IsEnabled) &&
                                // 未检查过的地址
                                !checkedRemoveAddress.Any(x => x.Item2 == databaseConfig.IP))
                            {
                                MonitorConfig? monitorConfig = Unities.Config?.Monitor?.FirstOrDefault(x => x.IP == databaseConfig.IP && x.IsEnabled);
                                // 监控文件配置中地址不存在
                                if (monitorConfig == null)
                                {
                                    // 检查过的移除地址<Ethernet, IP>
                                    checkedRemoveAddress.Add((databaseConfig.Ethernet!, databaseConfig.IP!));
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
                                DatabaseConfig? databaseConfig = config.FirstOrDefault(x => x.Name == item.Key);

                                if (databaseConfig != null && !string.IsNullOrEmpty(databaseConfig.IP) &&
                                    // 未检查过的地址
                                    !checkedNewAddress.Any(x => x.Item2 == databaseConfig.IP))
                                {
                                    // 检查地址是否在线
                                    if (network.IsOnlineHost(databaseConfig!.IP!, 0))
                                    {
                                        NetworkInterface? eth = network.GetNetworkInterface(databaseConfig!.IP!);

                                        if (eth == null)
                                        {
                                            error.Add($"地址有误: {databaseConfig.IP}");

                                            // 检查过的新地址<Ethernet, IP, Mask, valid>
                                            checkedNewAddress.Add((databaseConfig.Ethernet!, databaseConfig.IP!, databaseConfig.Mask!, false));

                                            continue;
                                        }
                                    }
                                    else
                                    {
                                        // 检查过的新地址<Ethernet, IP, Mask, valid>
                                        checkedNewAddress.Add((databaseConfig.Ethernet!, databaseConfig.IP!, databaseConfig.Mask!, true));
                                    }
                                }

                                // 获取更新前地址
                                databaseConfig = Unities.Config?.Database?.FirstOrDefault(x => x.Name == item.Key && x.IsEnabled);

                                if (databaseConfig != null && !string.IsNullOrEmpty(databaseConfig.IP) &&
                                    // 地址不存在
                                    !config.Any(x => x.IP == databaseConfig.IP && x.IsEnabled) &&
                                    // 未检查过的地址
                                    !checkedRemoveAddress.Any(x => x.Item2 == databaseConfig.IP))
                                {
                                    MonitorConfig? monitorConfig = Unities.Config?.Monitor?.FirstOrDefault(x => x.IP == databaseConfig.IP && x.IsEnabled);
                                    // 监控文件配置中地址不存在
                                    if (monitorConfig == null)
                                    {
                                        // 网卡变更
                                        if (item.Value.Contains("Ethernet"))
                                        {
                                            // 检查过的移除地址<Ethernet, IP>
                                            checkedRemoveEthernet.Add((databaseConfig.Ethernet!, databaseConfig.IP!));
                                        }
                                        else
                                        {
                                            // 检查过的移除地址<Ethernet, IP>
                                            checkedRemoveAddress.Add((databaseConfig.Ethernet!, databaseConfig.IP!));
                                        }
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
                        // 删除网卡
                        foreach ((string eth, string ip) in checkedRemoveEthernet)
                        {
                            network.RemoveAddress(eth, ip);
                        }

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
                    Unities.Config!.Database = config;

                    // 持久化配置
                    Unities.Config.WriteJson(Unities.ConfigPath);

                    //if (Unities.Heartbeat != null && Unities.Heartbeat.Connector.Sockets.Any(x => x.Key != "Server"))
                    //{
                    //    // 同步配置
                    //    Unities.Database.Log?.Debug($"Send: {Heartbeat.Instruction.Synchronize}#Database#{config.ConvertJosn()}");
                    //    Unities.Heartbeat.Connector.Send($"{Heartbeat.Instruction.Synchronize}#Database#{config.ConvertJosn()}");
                    //}

                    // 实例化数据库监控
                    Unities.Database.Instance();

                    // 启动数据库监控
                    Unities.Database.Start();
                }
            }
            // 非活动状态
            else
            {
                // 配置是否有更新
                if (Unities.Config != null && Unities.Database.ChangedConfig(config).Any())
                {
                    // 更新配置
                    Unities.Config.Database = config;
                    Unities.Config.WriteJson(Unities.ConfigPath);

                    //if (Unities.Heartbeat != null && Unities.Heartbeat.Connector.Sockets.Any(x => x.Key != "Server"))
                    //{
                    //    // 同步配置
                    //    Unities.Database.Log?.Debug($"Send: {Heartbeat.Instruction.Synchronize}#Database#{config.ConvertJosn()}");
                    //    Unities.Heartbeat.Connector.Send($"{Heartbeat.Instruction.Synchronize}#Database#{config.ConvertJosn()}");
                    //}
                }

                // 实例化进程监控
                Unities.Database.Instance();
            }

            return new JsonResult(Unities.Config?.Database);
        }

        /// <summary>
        /// 获取数据库状态
        /// </summary>
        /// <returns>进程列表</returns>
        [HttpGet]
        public IActionResult Get()
        {
            return new JsonResult(Unities.Database.Get());
        }
    }
}
