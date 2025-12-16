using System.ComponentModel.DataAnnotations;

namespace MirrorHA.Module
{
    public class Config
    {
        /// <summary>
        /// 自动化
        /// </summary>
        public bool Automation { get; set; } = true;

        /// <summary>
        /// 心跳配置
        /// </summary>
        public HeartbeatConfig? Heartbeat { get; set; }

        /// <summary>
        /// 监控进程配置
        /// </summary>
        public List<MonitorConfig>? Monitor { get; set; }

        /// <summary>
        /// 数据库配置
        /// </summary>
        public List<DatabaseConfig>? Database { get; set; }

        /// <summary>
        /// 文件同步监视配置
        /// </summary>
        public List<FileWatcherConfig>? FileWatcher { get; set; }
    }

    /// <summary>
    /// 心跳配置
    /// </summary>
    public class HeartbeatConfig
    {
        /// <summary>
        /// 绑定地址
        /// </summary>
        public string? Binding { get; set; }

        /// <summary>
        /// 连接地址
        /// </summary>
        public string? Connection { get; set; }

        /// <summary>
        /// 验证接口
        /// </summary>
        public List<string>? Verify { get; set; }

        /// <summary>
        /// 是否验证虚拟地址
        /// </summary>
        public bool? IsVerifyAddress { get; set; }

        /// <summary>
        /// 远程活动状态接口
        /// </summary>
        public string? RemoteActived { get; set; }

        /// <summary>
        /// 远程启动状态接口
        /// </summary>
        public string? RemoteStarted { get; set; }

        /// <summary>
        /// 心跳频率
        /// </summary>
        public double? Interval { get; set; }

        /// <summary>
        /// 切换超时时长
        /// </summary>
        public double ChangeActiveTimeout { get; set; } = 20000;
    }

    /// <summary>
    /// 监控文件配置
    /// </summary>
    public class MonitorConfig
    {
        /// <summary>
        /// 名称
        /// </summary>
        [Required]
        public string Name { get; set; } = "Default";

        /// <summary>
        /// 当前工作目录
        /// </summary>
        public string? WorkingDirectory { get; set; }

        /// <summary>
        /// 文件名
        /// </summary>
        public string? FileName { get; set; }

        /// <summary>
        /// 参数
        /// </summary>
        public string? Arguments { get; set; }

        /// <summary>
        /// 以太网适配器
        /// </summary>
        public string Ethernet { get; set; } = "以太网";

        /// <summary>
        /// 地址
        /// </summary>
        public string? IP { get; set; }

        /// <summary>
        /// 子网掩码
        /// </summary>
        public string Mask { get; set; } = "255.255.255.0";

        /// <summary>
        /// 等待反馈信息（启动完成）
        ///   true: 等待任意反馈
        ///   false: 不等待反馈
        ///   内容: 等待与内容相同的反馈信息
        ///   WaitForInputIdle#{timeout}: 等待应用程序进入空闲状态({timeout}: 超时时长)
        /// </summary>
        public string? WaitForResponse { get; set; }

        /// <summary>
        /// 命令行
        /// </summary>
        public List<string>? Command { get; set; }

        /// <summary>
        /// Service API地址(未使用)
        /// </summary>
        public List<string>? ServiceApi { get; set; }

        /// <summary>
        /// 是否有效
        /// </summary>
        public bool IsEnabled { get; set; } = true;
    }

    /// <summary>
    /// 数据库配置
    /// </summary>
    public class DatabaseConfig
    {
        /// <summary>
        /// 名称
        /// </summary>
        [Required]
        public string Name { get; set; } = "Default";

        /// <summary>
        /// 类型
        /// </summary>
        public string? Type { get; set; }

        /// <summary>
        /// 连接字符串
        /// </summary>
        public string? ConnectionString { get; set; }

        /// <summary>
        /// 服务控制
        /// </summary>
        public string? Service { get; set; }

        /// <summary>
        /// 以太网适配器
        /// </summary>
        public string Ethernet { get; set; } = "以太网";

        /// <summary>
        /// 地址
        /// </summary>
        public string? IP { get; set; }

        /// <summary>
        /// 子网掩码
        /// </summary>
        public string Mask { get; set; } = "255.255.255.0";

        /// <summary>
        /// 切换超时时长
        /// </summary>
        public double ChangeActiveTimeout { get; set; } = 20000;

        /// <summary>
        /// 是否有效
        /// </summary>
        public bool IsEnabled { get; set; } = true;
    }

    /// <summary>
    /// 文件同步监视配置
    /// </summary>
    public class FileWatcherConfig
    {
        /// <summary>
        /// 监视目录路径
        /// </summary>
        [Required]
        public string? Path { get; set; }

        /// <summary>
        /// 文件的类型
        /// </summary>
        public string Filter { get; set; } = "*";

        /// <summary>
        /// 文件的类型(不包含)
        /// </summary>
        public string? ExcludeFilter { get; set; }

        /// <summary>
        /// 文件的类型(全部扫描时不包含)
        /// </summary>
        public string? ScanExcludeFilter { get; set; }

        /// <summary>
        /// 是否监视指定路径中的子目录
        /// </summary>
        public bool IncludeSubdirectories { get; set; }

        /// <summary>
        /// 镜像
        /// </summary>
        public string? Mirror { get; set; }

        /// <summary>
        /// 镜像类型
        /// </summary>
        public string? Type { get; set; }

        /// <summary>
        /// 是否有效
        /// </summary>
        public bool IsEnabled { get; set; } = true;
    }
}
