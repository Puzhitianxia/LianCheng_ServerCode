using CoreLibrary.Component;
using CoreLibrary.Interface;
using log4net;
using MirrorHA.Module;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.ServiceProcess;
using System.Timers;

namespace MirrorHA.Common
{
    /// <summary>
    /// 数据库监控(只支持Windows系统)
    /// </summary>
    public class Database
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
        /// 数据库组件
        /// </summary>
        private Dictionary<string, (IDbComponent, DatabaseConfig)> DbComponent { get; set; } = new Dictionary<string, (IDbComponent, DatabaseConfig)>();

        /// <summary>
        /// 服务控制
        /// </summary>
        private Dictionary<string, (ServiceController, DatabaseConfig)>? Service { get; set; }

        /// <summary>
        /// 网络接口组件
        /// </summary>
        private NetworkComponent Network { get; set; } = new NetworkComponent();

        /// <summary>
        /// 间隔时间
        /// </summary>
        public double Interval { get; set; } = 1000;

        /// <summary>
        /// 时钟
        /// </summary>
        private System.Timers.Timer timer { get; set; } = new System.Timers.Timer() { Enabled = false };

        /// <summary>
        /// 切换时间
        /// </summary>
        public DateTime ChangeActiveDateTime { get; set; } = DateTime.Now;

        /// <summary>
        /// 构造函数
        /// </summary>
        public Database()
        {
            Log = LogManager.GetLogger($"Database");
        }

        /// <summary>
        /// 实例化
        /// </summary>
        public void Instance()
        {
            if (Unities.Config != null && Unities.Config.Database != null && Unities.Config.Database.Any())
            {
                foreach (DatabaseConfig database in Unities.Config.Database)
                {
                    if (!database.IsEnabled) continue;

                    if (!string.IsNullOrEmpty(database.Ethernet) && !string.IsNullOrEmpty(database.IP))
                    {
                        // 删除首选以外地址
                        if (Network.RemoveDuplicateAddress(database.IP, database.Ethernet))
                        {
                            Log?.Debug($"删除无效地址 {database.IP}");
                        }
                    }
                    
                    // 有服务控制、并且Windows的场合
                    if (!string.IsNullOrEmpty(database.Service) && Environment.OSVersion.Platform == PlatformID.Win32NT)
                    {
#pragma warning disable CA1416 // 验证平台兼容性
                        if (Service is null)
                        {
                            Service = new Dictionary<string, (ServiceController, DatabaseConfig)>();
                        }
                        // 追加服务控制
                        Service.Add(database.Service, (new ServiceController(database.Service), database));
#pragma warning restore CA1416 // 验证平台兼容性
                    }
                    // 无服务控制的场合
                    //else
                    {
                        if (database.Type?.ToLower() == "api")
                        {
                            DbComponent.Add(database.Name, (new ServiceComponent()
                            {
                                Body = new ComponentBody
                                {
                                    Component = database.Name,
                                    Name = "数据库组件",
                                    Reference = "ServiceComponent",
                                    IsEnabled = true,
                                    ComponentSettings = new List<ComponentSettingBody>
                                    {
                                        new ComponentSettingBody()
                                        {
                                            Key = "Url",
                                            Name = "通信地址",
                                            Value = database.ConnectionString,
                                            IsEnabled = true
                                        }
                                    }
                                }
                            }, database));
                        }
                        else
                        {
                            DbComponent.Add(database.Name, (new DbComponent()
                            {
                                Body = new ComponentBody
                                {
                                    Component = database.Name,
                                    Name = "数据库组件",
                                    Reference = "DbComponent",
                                    IsEnabled = true,
                                    ComponentSettings = new List<ComponentSettingBody>
                                    {
                                        new ComponentSettingBody()
                                        {
                                            Key = "ConnectionString",
                                            Name = "连接字符串",
                                            Value = database.ConnectionString,
                                            IsEnabled = true
                                        },
                                        new ComponentSettingBody()
                                        {
                                            Key = "Type",
                                            Name = "类型",
                                            Value = database.Type,
                                            IsEnabled = true
                                        }
                                    }
                                }
                            }, database));
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 是否被实例化
        /// </summary>
        /// <returns></returns>
        public bool IsInstanced()
        {
            bool result = false;

#pragma warning disable CA1416 // 验证平台兼容性
            if ((Service != null && Service.Any()) || DbComponent.Any())
#pragma warning restore CA1416 // 验证平台兼容性
            {
                result = true;
            }

            return result;
        }

        /// <summary>
        /// 启动
        /// </summary>
        public void Start()
        {
            if (IsActived) return;

            if (!IsInstanced())
            {
                Instance();
            }

            if (IsInstanced())
            {
                IsActived = true;
            }
            else
            {
                return;
            }

            // 任务事件
            timer.Elapsed += Timer_Elapsed;

#pragma warning disable CA1416 // 验证平台兼容性
            if ((Service != null && Service.Any()) || DbComponent.Any())
#pragma warning restore CA1416 // 验证平台兼容性
            {
                foreach (KeyValuePair<string, (IDbComponent component, DatabaseConfig config)> db in DbComponent)
                {
                    if (db.Value.config.Type?.ToLower() == "api")
                    {
                        ServiceComponent? sender = db.Value.component as ServiceComponent;

                        if (sender != null)
                        {
                            sender.Initial();
                        }
                    }
                    else
                    {
                        DbComponent? sender = db.Value.component as DbComponent;

                        if (sender != null)
                        {
                            sender.Initial();
                            sender.StartDB();
                        }
                    }
                }

                // 开始心跳监测
                timer.Interval = Interval;
                timer.Start();
            }
        }

        /// <summary>
        /// 停止
        /// </summary>
        public void Stop()
        {
            if (!IsActived) return;
            IsActived = false;

            // 停止心跳监测
            timer.Stop();
            // 任务事件
            timer.Elapsed -= Timer_Elapsed;

#pragma warning disable CA1416 // 验证平台兼容性
            // 存在服务控制的场合
            if (Service != null && Service.Any())
            {
                _ = Parallel.ForEach(Service, service =>
                {
                    service.Value.Item1.Dispose();
                });
            }
            Service = null;
#pragma warning restore CA1416 // 验证平台兼容性

            // 存在数据库组件的场合
            if (DbComponent.Any())
            {
                _ = Parallel.ForEach(DbComponent, conponent =>
                {
                    ((CoreLibrary.Class.Component)conponent.Value.Item1).Dispose();
                });

                DbComponent = new Dictionary<string, (IDbComponent, DatabaseConfig)>();
            }
        }

        /// <summary>
        /// 清除
        /// </summary>
        public virtual void Dispose()
        {
            // 停止
            Stop();

#pragma warning disable CA1416 // 验证平台兼容性
            if (Service != null && Service.Any())
            {
                _ = Parallel.ForEach(Service, service =>
                {
                    if (!string.IsNullOrEmpty(service.Value.Item2.IP))
                    {
                        // 获取网络接口
                        NetworkInterface? eth = Network.GetNetworkInterface(service.Value.Item2.IP);

                        // 存在时(活动状态)
                        if (eth != null)
                        {
                            // 删除地址(放弃活动状态)
                            Network.RemoveAddress(eth.Name, service.Value.Item2.IP);
                        }
                    }
                });
            }
#pragma warning restore CA1416 // 验证平台兼容性

            if (DbComponent.Any())
            {
                foreach (KeyValuePair<string, (IDbComponent component, DatabaseConfig config)> db in DbComponent)
                {
                    if (!string.IsNullOrEmpty(db.Value.config.IP))
                    {
                        // 获取网络接口
                        NetworkInterface? eth = Network.GetNetworkInterface(db.Value.config.IP);

                        // 存在时(活动状态)
                        if (eth != null)
                        {
                            // 删除地址(放弃活动状态)
                            Network.RemoveAddress(eth.Name, db.Value.config.IP);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 移除网络地址
        /// </summary>
        public virtual void RemoveAddress()
        {
            // 存在数据库组件的场合
            if (DbComponent.Any())
            {
                foreach (KeyValuePair<string, (IDbComponent component, DatabaseConfig config)> db in DbComponent)
                {
                    if (!string.IsNullOrEmpty(db.Value.config.IP))
                    {
                        // 获取网络接口
                        NetworkInterface? eth = Network.GetNetworkInterface(db.Value.config.IP);

                        // 存在时(活动状态)
                        if (eth != null && eth.Name == db.Value.config.Ethernet)
                        {
                            // 删除地址(放弃活动状态)
                            Network.RemoveAddress(eth.Name, db.Value.config.IP);
                            Log?.Debug($"删除地址: {eth.Name} [{db.Value.config.IP}]");
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 监视任务
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void Timer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            try
            {
                timer.Stop();

                // 追加地址集合<ip, (eth, mask)>
                //System.Collections.Concurrent.ConcurrentDictionary<string, (string, string)> addAddress = new System.Collections.Concurrent.ConcurrentDictionary<string, (string, string)>();
                Dictionary<string, (string, string)> addAddress = new Dictionary<string, (string, string)>();
                // 删除地址集合<ip, eth>
                //System.Collections.Concurrent.ConcurrentDictionary<string, string> removeAddress = new System.Collections.Concurrent.ConcurrentDictionary<string, string>();
                Dictionary<string, string> removeAddress = new Dictionary<string, string>();

#pragma warning disable CA1416 // 验证平台兼容性
                // 存在服务控制的场合
                if (Service != null && Service.Any())
                {
                    foreach (KeyValuePair<string, (ServiceController, DatabaseConfig)> service in Service)
                    {
                        // 刷新服务
                        service.Value.Item1.Refresh();

                        // Pending时跳过
                        if (service.Value.Item1.Status == ServiceControllerStatus.StartPending ||
                            service.Value.Item1.Status == ServiceControllerStatus.StopPending ||
                            service.Value.Item1.Status == ServiceControllerStatus.PausePending)
                        {
                            Log?.Debug($"Status : {service.Value.Item1.Status}");

                            TimeSpan timeSpan = new TimeSpan();

                            while (true)
                            {
                                // 刷新服务
                                service.Value.Item1.Refresh();
                                if ((service.Value.Item1.Status == ServiceControllerStatus.Running ||
                                     service.Value.Item1.Status == ServiceControllerStatus.Stopped ||
                                     service.Value.Item1.Status == ServiceControllerStatus.Paused) ||
                                    (new TimeSpan().Milliseconds - timeSpan.Milliseconds) > 20000)
                                    break;
                                Thread.Sleep(1000);
                            }
                        }

                        // 非运行状态
                        if (service.Value.Item1.Status != ServiceControllerStatus.Running)
                        {
                            Log?.Debug($"Status : {service.Value.Item1.Status}");

                            if (StartService(service.Key))
                            {
                                TimeSpan timeSpan = new TimeSpan();

                                while (true)
                                {
                                    // 刷新服务
                                    service.Value.Item1.Refresh();
                                    if (service.Value.Item1.Status == ServiceControllerStatus.Running ||
                                        (new TimeSpan().Milliseconds - timeSpan.Milliseconds) > 20000)
                                        break;
                                    Thread.Sleep(1000);
                                }
                            }
                        }

                        // 仍是非运行状态
                        if (service.Value.Item1.Status != ServiceControllerStatus.Running)
                        {
                            Log?.Debug($"Status : {service.Value.Item1.Status}");

                            if (!string.IsNullOrEmpty(service.Value.Item2.IP) && Unities.Heartbeat != null && Unities.Heartbeat.HasConnected)
                            {
                                // 获取网络接口
                                NetworkInterface? eth = Network.GetNetworkInterface(service.Value.Item2.IP);

                                // 存在时(活动状态)
                                if (eth != null)
                                {
                                    // 删除地址(放弃活动状态)
                                    if (!removeAddress.ContainsKey(service.Value.Item2.IP))
                                    {
                                        _ = removeAddress.TryAdd(service.Value.Item2.IP, eth.Name);
                                    }
                                }
                            }
                        }
                        // 运行状态
                        else if (!string.IsNullOrEmpty(service.Value.Item2.IP))
                        {
                            if (ChangeActiveDateTime.AddMilliseconds(service.Value.Item2.ChangeActiveTimeout) < DateTime.Now)
                            {
                                // 判断主机是否在线(不在线为无Master数据库)
                                if (!Network.IsOnlineHost(service.Value.Item2.IP))
                                {
                                    // 获取本机网络接口(可省略，二次验证)
                                    NetworkInterface? eth = Network.GetNetworkInterface(service.Value.Item2.IP);

                                    // 不存在时(非活动状态)
                                    if (eth == null)
                                    {
                                        if (DbComponent.ContainsKey(service.Value.Item2.Name))
                                        {
                                            (IDbComponent db, DatabaseConfig config) = DbComponent[service.Value.Item2.Name];

                                            if (config.Type?.ToLower() != "api")
                                            {
                                                if (db is DbComponent component)
                                                {
                                                    // 获取从库与主库相差的秒数
                                                    int? seconds = GetSecondsBehindMaster(component);

                                                    // 等待从库同步完成
                                                    if (seconds == null)
                                                    {
                                                        Thread.Sleep(2000);
                                                    }
                                                    else if (seconds > 0)
                                                    {
                                                        Log?.Debug($"等待从库同步完成 {seconds}s");
                                                        Thread.Sleep((seconds ?? 0) * 1000);
                                                    }
                                                }
                                            }
                                        }

                                        // 追加地址(获得活动状态)
                                        if (!addAddress.ContainsKey(service.Value.Item2.IP))
                                        {
                                            _ = addAddress.TryAdd(service.Value.Item2.IP, (service.Value.Item2.Ethernet, service.Value.Item2.Mask));
                                        }
                                    }
                                    else if (eth.Name == service.Value.Item2.Ethernet)
                                    {
                                        // 虚拟IP不在线、却在网络接口中存在虚拟IP(添加地址后未生效)
                                        Log?.Warn($"网络接口有误: {eth.Name} {service.Value.Item2.IP}");
                                    }
                                }
                            }
                        }
                    }
                }
#pragma warning restore CA1416 // 验证平台兼容性

                // 存在数据库组件的场合
                else if (DbComponent.Any())
                {
                    foreach (KeyValuePair<string, (IDbComponent component, DatabaseConfig config)> db in DbComponent)
                    {
#pragma warning disable CA1416 // 验证平台兼容性
                        if (Service != null && Service.Any() && Service.ContainsKey(db.Key))
#pragma warning restore CA1416 // 验证平台兼容性
                        {
                            continue;
                        }

                        // 非正常状态
                        if (!db.Value.component.Health())
                        {
                            Log?.Debug($"{db.Value.config.Name}: 非正常状态");

                            if (!string.IsNullOrEmpty(db.Value.config.IP) && Unities.Heartbeat != null && Unities.Heartbeat.HasConnected)
                            {
                                // 获取网络接口
                                NetworkInterface? eth = Network.GetNetworkInterface(db.Value.config.IP);

                                // 存在时(活动状态)
                                if (eth != null)
                                {
                                    // 删除地址(放弃活动状态)
                                    if (!removeAddress.ContainsKey(db.Value.config.IP))
                                    {
                                        _ = removeAddress.TryAdd(db.Value.config.IP, eth.Name);
                                    }
                                }
                            }
                        }
                        // 正常状态
                        else if (!string.IsNullOrEmpty(db.Value.config.IP))
                        {
                            if (ChangeActiveDateTime.AddMilliseconds(db.Value.config.ChangeActiveTimeout) < DateTime.Now)
                            {
                                // 判断主机是否在线(不在线为无Master数据库)
                                if (!Network.IsOnlineHost(db.Value.config.IP))
                                {
                                    // 获取网络接口
                                    NetworkInterface? eth = Network.GetNetworkInterface(db.Value.config.IP);

                                    // 不存在时(非活动状态)
                                    if (eth == null)
                                    {
                                        if (db.Value.config.Type?.ToLower() != "api")
                                        {
                                            if (db.Value.component is DbComponent commonent)
                                            {
                                                // 获取从库与主库相差的秒数
                                                int? seconds = GetSecondsBehindMaster(commonent);

                                                // 等待从库同步完成
                                                if (seconds == null)
                                                {
                                                    Thread.Sleep(2000);
                                                }
                                                else if (seconds > 0)
                                                {
                                                    Log?.Debug($"等待从库同步完成 {seconds}s");
                                                    Thread.Sleep((seconds ?? 0) * 1000);
                                                }
                                            }
                                        }

                                        // 追加地址(获得活动状态)
                                        if (!addAddress.ContainsKey(db.Value.config.IP))
                                        {
                                            _ = addAddress.TryAdd(db.Value.config.IP, (db.Value.config.Ethernet, db.Value.config.Mask));
                                        }
                                    }
                                    // 存在时(活动状态)
                                    else if (eth.Name == db.Value.Item2.Ethernet)
                                    {
                                        // 虚拟IP不在线、却在网络接口中存在虚拟IP(添加地址后未生效)
                                        Log?.Warn($"网络接口有误: {eth.Name} {db.Value.config.IP}");
                                    }
                                }
                            }
                        }
                    }
                }

                // 删除地址集合<ip, eth>
                foreach (KeyValuePair<string, string> item in removeAddress)
                {
                    Network.RemoveAddress(item.Value, item.Key);
                }

                // 校验<(eth, ip, mask)>
                List<(string, string, string)> verify = new List<(string, string, string)>();

                // 追加地址集合<ip, (eth, mask)>
                foreach (KeyValuePair<string, (string, string)> item in addAddress)
                {
                    if (!removeAddress.ContainsKey(item.Key))
                    {
                        Network.AddAddress(item.Value.Item1, item.Key, item.Value.Item2);
                        verify.Add((item.Value.Item1, item.Key, item.Value.Item2));
                    }
                }

                foreach ((string eth, string ip, string mask) in verify)
                {
                    if (Network.IsOnlineHost(ip))
                    {
                        Log?.Debug($"追加地址: {eth} [{ip}/{mask}]");
                    }
                }

                timer.Start();
            }
            catch (Exception ex)
            {
                Log?.Error(ex.ToString());
            }
        }

        /// <summary>
        /// 启动服务
        /// </summary>
        /// <param name="service">服务</param>
        /// <returns>状态</returns>
        private bool StartService(string service)
        {
            bool result = false;

            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = "cmd.exe";
                info.Arguments = $" /C net start {service}";
                info.UseShellExecute = true;
                info.CreateNoWindow = true;
                info.WindowStyle = ProcessWindowStyle.Hidden;
                info.Verb = "runas";

                Process process = new Process();
                process.StartInfo = info;
                process.Start();

                result = process.WaitForExit(15000);
            }
            catch (Exception ex)
            {
                Log?.Error(ex);
            }

            Log?.Error($"启动服务: {service} {result}");
            return result;
        }

        /// <summary>
        /// 获取数据库状态
        /// </summary>
        /// <returns>数据库状态列表</returns>
        public object Get()
        {
            // 返回值
            List<object> result = new List<object>();

            if (!IsInstanced()) return result;

            foreach (KeyValuePair<string, (IDbComponent component, DatabaseConfig config)> db in DbComponent)
            {
                int? Status = null;
                bool isActived = false;

                if (db.Value.config.Type?.ToLower() != "api")
                {
                    if (db.Value.component is DbComponent dbCommonent)
                    {
                        // 获取从库与主库相差的秒数
                        Status = GetSecondsBehindMaster(dbCommonent);
                    }
                }

                if (!string.IsNullOrEmpty(db.Value.config.IP))
                {
                    // 获取网络接口
                    NetworkInterface? eth = Network.GetNetworkInterface(db.Value.config.IP);

                    if (eth != null && eth.Name == db.Value.config.Ethernet)
                    {
                        isActived = true;
                    }

                    result.Add(new
                    {
                        // 名称
                        db.Value.config.Name,
                        // 类型
                        db.Value.config.Type,
                        // 以太网适配器
                        db.Value.config.Ethernet,
                        // 地址
                        db.Value.config.IP,
                        // 子网掩码
                        db.Value.config.Mask,
                        // 状态(从库与主库相差的秒数)
                        Status,
                        // 是否为主库
                        IsActived = isActived
                    });
                }
            }

            return result;
        }

        /// <summary>
        /// 获取从库与主库相差的秒数
        /// </summary>
        /// <param name="component">组件</param>
        /// <returns>同步秒数</returns>
        public int? GetSecondsBehindMaster(DbComponent component)
        {
            int? result = null;
            object? seconds = null;

            try
            {
                if (component.DbType == SqlSugar.DbType.MySql)
                {
                    System.Data.DataTable status = component.Client.Ado.GetDataTable("SHOW SLAVE STATUS");

                    if (status.Rows.Count > 0)
                    {
                        seconds = status.Rows[0]["Seconds_Behind_Master"];
                        if (seconds != null)
                        {
                            result = int.Parse($"{seconds}");
                        }
                    }
                }
            }
            catch { }

            return result;
        }

        /// <summary>
        /// 检查配置是否有效
        /// </summary>
        /// <returns>检查结果</returns>
        public List<string> CheckConfig(List<DatabaseConfig>? config = null)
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

                foreach (DatabaseConfig item in config)
                {
                    if (!item.IsEnabled) continue;

                    // 检查类型是否正确
                    if (!string.IsNullOrEmpty(item.Type))
                    {
                        if (!Enum.TryParse(item.Type, out DbType _))
                        {
                            result.Add($"类型有误: {item.Type}");
                        }
                    }
                    else
                    {
                        result.Add($"未指定类型");
                    }

                    // 检查服务控制是否正确
                    if (!string.IsNullOrEmpty(item.Service) && Environment.OSVersion.Platform == PlatformID.Win32NT)
                    {
#pragma warning disable CA1416 // 验证平台兼容性
                        ServiceController service = new ServiceController(item.Service);

                        try
                        {
                            ServiceControllerStatus status = service.Status;
                        }
                        catch (Exception ex)
                        {
                            result.Add($"服务有误: {item.Service} {ex.InnerException?.Message}");
                        }
#pragma warning restore CA1416 // 验证平台兼容性
                    }

                    // 连接字符串
                    if (string.IsNullOrEmpty(item.ConnectionString))
                    {
                        result.Add($"未指定连接字符串");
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
        public Dictionary<string, List<string>> ChangedConfig(List<DatabaseConfig> config)
        {
            // 变更项
            Dictionary<string, List<string>> result = new Dictionary<string, List<string>>();

            foreach (DatabaseConfig item in config)
            {
                List<string> list = new List<string>();

                // 获取配置
                DatabaseConfig? database = Unities.Config?.Database?.FirstOrDefault(x => x.Name == item.Name);
                if (database != null)
                {
                    // 类型变更
                    if (!Unities.StringCompare(database.Type, item.Type))
                    {
                        list.Add("Type");
                    }

                    // 连接字符串变更
                    if (!Unities.StringCompare(database.ConnectionString, item.ConnectionString))
                    {
                        list.Add("ConnectionString");
                    }

                    // 服务控制变更
                    if (!Unities.StringCompare(database.Service, item.Service))
                    {
                        list.Add("Service");
                    }

                    // 以太网适配器变更
                    if (!Unities.StringCompare(database.Ethernet, item.Ethernet))
                    {
                        list.Add("Ethernet");
                    }

                    // 地址变更
                    if (!Unities.StringCompare(database.IP, item.IP))
                    {
                        list.Add("IP");
                    }

                    // 子网掩码变更
                    if (!Unities.StringCompare(database.Mask, item.Mask))
                    {
                        list.Add("Mask");
                    }

                    // 切换超时时长变更
                    if (database.ChangeActiveTimeout != item.ChangeActiveTimeout)
                    {
                        list.Add("ChangeActiveTimeout");
                    }

                    // 是否有效变更
                    if (database.IsEnabled != item.IsEnabled)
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

            if (Unities.Config?.Database != null)
            {
                foreach (DatabaseConfig item in Unities.Config?.Database!)
                {
                    // 获取配置
                    DatabaseConfig? database = config?.FirstOrDefault(x => x.Name == item.Name);

                    if (database == null)
                    {
                        result.Add(item.Name, new List<string>() { "Remove" });
                    }
                }
            }

            return result;
        }
    }

    internal enum DbType
    {
        MySql = 0,
        SqlServer = 1,
        Sqlite = 2,
        Oracle = 3,
        PostgreSQL = 4,
        Dm = 5,
        Kdbndp = 6,
        Oscar = 7,
        MySqlConnector = 8,
        Access = 9,
        OpenGauss = 10,
        QuestDB = 11,
        HG = 12,
        ClickHouse = 13,
        GBase = 14,
        Odbc = 15,
        OceanBaseForOracle = 16,
        TDengine = 17,
        GaussDB = 18,
        OceanBase = 19,
        Tidb = 20,
        Vastbase = 21,
        PolarDB = 22,
        Doris = 23,
        Xugu = 24,
        GoldenDB = 25,
        TDSQLForPGODBC = 26,
        TDSQL = 27,
        Custom = 900
    }
}
