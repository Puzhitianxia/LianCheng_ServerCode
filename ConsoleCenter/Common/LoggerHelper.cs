using ConsoleCenter.Models;
using log4net;
using System.Xml;
using System.Xml.Serialization;

namespace ConsoleCenter
{
    /// <summary>
    /// 日志类
    /// </summary>
    public class LoggerHelper
    {
        /// <summary>
        /// 配置文件名
        /// </summary>
        public string ConfigFileName { get; set; } = Path.Combine("Config", "log4net.config");

        /// <summary>
        /// Console
        /// </summary>
        public ILog Console { get; set; } = LogManager.GetLogger($"ConsoleCenter");

        /// <summary>
        /// 配置
        /// </summary>
        public Log4NetConfiguration? Configuration { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        public LoggerHelper() { }

        /// <summary>
        /// 加载配置
        /// </summary>
        public void Load()
        {
            try
            {
                XmlSerializer serializer = new XmlSerializer(typeof(Log4NetConfiguration));

                // 读取配置文件
                using (StreamReader reader = new StreamReader($"{Unities.Cwd}{(string.IsNullOrEmpty(Unities.Cwd) ? "" : "/")}{ConfigFileName}"))
                {
                    // 反序列化
                    Configuration = serializer.Deserialize(reader) as Log4NetConfiguration;
                }
            }
            catch
            {
                Configuration = new Log4NetConfiguration();
            }

            // 初始化
            Initial();
        }

        /// <summary>
        /// 初始化
        /// </summary>
        public void Initial()
        {
            if (Configuration != null)
            {
                if (Configuration.ConfigSections == null)
                {
                    Configuration.ConfigSections = new Configurations();
                }

                if (Configuration.ConfigSections.Sections == null)
                {
                    Configuration.ConfigSections.Sections = new List<Section>()
                    {
                        new Section() {
                            Name = "log4net",
                            Type = "log4net.Config.Log4NetConfigurationSectionHandler, log4net"
                        }
                    };
                }

                if (Configuration.Log4Net == null)
                {
                    Configuration.Log4Net = new Log4Net();
                }

                if (Configuration.Log4Net.Loggers == null)
                {
                    Configuration.Log4Net.Loggers = new List<Logger>();
                }

                if (!Configuration.Log4Net.Loggers.Any())
                {
                    Configuration.Log4Net.Loggers.AddRange(new List<Logger>() {
                        new Logger()
                        {
                            Name = "ConsoleCenter",
                            Level = new Level() { Value = "ALL" },
                            AppenderRef = new AppenderRef() { Ref = "Console" }
                        },
                        new Logger()
                        {
                            Name = "Microsoft",
                            Level = new Level() { Value = "ALL" },
                            AppenderRef = new AppenderRef() { Ref = "Console" }
                        },
                        new Logger()
                        {
                            Name = "System",
                            Level = new Level() { Value = "ALL" },
                            AppenderRef = new AppenderRef() { Ref = "Console" }
                        }
                    });

                    if (Unities.SingalRHubOptions != null)
                    {
                        Configuration.Log4Net.Loggers.Add(new Logger()
                        {
                            Name = "SignalRHub",
                            Level = new Level() { Value = "ALL" },
                            AppenderRef = new AppenderRef() { Ref = "Console" }
                        });
                    }
                }

                if (Configuration.Log4Net.Appenders == null)
                {
                    Configuration.Log4Net.Appenders = new List<Appender>();
                }

                if (!Configuration.Log4Net.Appenders.Any())
                {
                    Configuration.Log4Net.Appenders.Add(new Appender()
                    {
                        Name = "Console",
                        Type = "log4net.Appender.RollingFileAppender, log4net",
                        Params = new List<Param>
                        {
                            new Param() { Name = "File", Value = "Logs/" },
                            new Param() { Name = "Encoding", Value = "utf-8" },
                            new Param() { Name = "AppendToFile", Value = "true" },
                            new Param() { Name = "RollingStyle", Value = "Composite" },
                            new Param() { Name = "MaxSizeRollBackups", Value = "1000" },
                            new Param() { Name = "MaximumFileSize", Value = "10MB" },
                            new Param() { Name = "CountDirection", Value = "0" },
                            new Param() { Name = "DatePattern", Value = "yyyyMMdd'.log'" },
                            new Param() { Name = "StaticLogFileName", Value = "false" },
                            new Param() { Name = "lockingModel", Type = "log4net.Appender.FileAppender+MinimalLock" }
                        },
                        Filter = new Filter()
                        {
                            Type = "log4net.Filter.LevelRangeFilter",
                            Params = new List<Param>
                            {
                                new Param() { Name = "LevelMin", Value = "ALL" },
                                new Param() { Name = "LevelMax", Value = "FATAL" }
                            }
                        },
                        Layout = new Layout()
                        {
                            Type = "log4net.Layout.PatternLayout, log4net",
                            Params = new List<Param>
                            {
                                new Param() { Name = "ConversionPattern", Value = "[%d{HH:mm:ss.fff}] %5p - %m%n" }
                            }
                        }
                    });
                }
            }
        }

        /// <summary>
        /// 保存配置
        /// </summary>
        public void Save()
        {
            if (Configuration != null)
            {
                // 序列化对象
                XmlSerializer serializer = new XmlSerializer(typeof(Log4NetConfiguration));

                // 配置参数
                XmlWriterSettings settings = new XmlWriterSettings
                {
                    // 禁用声明
                    OmitXmlDeclaration = true,
                    // 缩进
                    Indent = true
                };

                // 创建文件
                using (FileStream fileStream = new FileStream($"{Unities.Cwd}{(string.IsNullOrEmpty(Unities.Cwd) ? "" : "/")}{ConfigFileName}", FileMode.Create))
                {
                    using (XmlWriter xmlWriter = XmlWriter.Create(fileStream, settings))
                    {
                        // 去掉命名空间
                        XmlSerializerNamespaces ns = new XmlSerializerNamespaces();
                        ns.Add("", "");

                        // 序列化
                        serializer.Serialize(xmlWriter, Configuration, ns);
                    }
                }
            }
        }

        /// <summary>
        /// 创建节点
        /// </summary>
        /// <param name="Name">名称</param>
        /// <param name="Dir">目录</param>
        /// <param name="Encoding">字符编码</param>
        /// <param name="MaxSizeRollBackups">最大备份文件个数</param>
        /// <param name="MaximumFileSize">最大文件大小</param>
        /// <param name="DatePattern">文件名格式</param>
        /// <param name="ConversionPattern">内容格式</param>
        /// <returns>log4net节点配置</returns>
        public Log4Net Create(string Name,
                              string Dir,
                              string Encoding = "utf-8",
                              int MaxSizeRollBackups = 1000,
                              int MaximumFileSize = 10,
                              string DatePattern = "yyyyMMdd'.log'",
                              string ConversionPattern = "[%d{HH:mm:ss.fff}] %5p - %m%n")
        {
            return new Log4Net()
            {
                Loggers = new List<Logger>()
                {
                    new Logger()
                    {
                        Name = Name,
                        Level = new Level() { Value = "ALL" },
                        AppenderRef = new AppenderRef() { Ref = Name }
                    }
                },
                Appenders = new List<Appender>()
                {
                    new Appender()
                    {
                        Name = Name,
                        Type = "log4net.Appender.RollingFileAppender, log4net",
                        Params = new List<Param>
                        {
                            new Param() { Name = "File", Value = $"{Dir}/Logs/" },
                            new Param() { Name = "Encoding", Value = Encoding },
                            new Param() { Name = "AppendToFile", Value = "true" },
                            new Param() { Name = "RollingStyle", Value = "Composite" },
                            new Param() { Name = "MaxSizeRollBackups", Value = $"{MaxSizeRollBackups}" },
                            new Param() { Name = "MaximumFileSize", Value = $"{MaximumFileSize}MB" },
                            new Param() { Name = "CountDirection", Value = "0" },
                            new Param() { Name = "DatePattern", Value = DatePattern },
                            new Param() { Name = "StaticLogFileName", Value = "false" },
                            new Param() { Name = "lockingModel", Type = "log4net.Appender.FileAppender+MinimalLock" }
                        },
                        Filter = new Filter()
                        {
                            Type = "log4net.Filter.LevelRangeFilter",
                            Params = new List<Param>
                            {
                                new Param() { Name = "LevelMin", Value = "ALL" },
                                new Param() { Name = "LevelMax", Value = "FATAL" }
                            }
                        },
                        Layout = new Layout()
                        {
                            Type = "log4net.Layout.PatternLayout, log4net",
                            Params = new List<Param>
                            {
                                new Param() { Name = "ConversionPattern", Value = ConversionPattern }
                            }
                        }
                    }
                }
            };
        }

        /// <summary>
        /// 追加节点
        /// </summary>
        /// <param name="config">log4net节点配置</param>
        public void Append(Log4Net config)
        {
            // 未加载
            if (Configuration == null)
            {
                // 加载配置
                Load();
            }

            if (config.Loggers != null)
            {
                Configuration!.Log4Net!.Loggers!.AddRange(config.Loggers);
            }
            
            if (config.Appenders != null)
            {
                Configuration!.Log4Net!.Appenders!.AddRange(config.Appenders);
            }
        }

        /// <summary>
        /// 更新配置
        /// </summary>
        /// <param name="name">更新源名称</param>
        /// <param name="data">更新内容</param>
        /// <returns>是否更新</returns>
        public bool Update(string name, Appender? data = null)
        {
            bool result = true;

            // 未加载
            if (Configuration == null)
            {
                // 加载配置
                Load();
            }

            // 查找指定节点
            Logger? logger = Configuration?.Log4Net?.Loggers?.Find(l => l.Name == name);
            Appender? appender = Configuration?.Log4Net?.Appenders?.Find(l => l.Name == name);

            // 更新
            if (logger != null && appender != null)
            {
                // 删除
                if (data == null)
                {
                    Configuration?.Log4Net?.Loggers?.Remove(logger);
                    Configuration?.Log4Net?.Appenders?.Remove(appender);
                    result = true;
                }
                // 更新
                else if (!string.IsNullOrEmpty(name))
                {
                    logger.Name = data.Name;
                    appender.Name = data.Name;

                    if (data.Type != null)
                    {
                        appender.Type = data.Type;
                    }

                    if (data.Params != null && data.Params.Any())
                    {
                        foreach (Param p in data.Params)
                        {
                            Param? param = appender.Params?.Find(x => x.Name == p.Name);
                            if (param != null)
                            {
                                param.Name = p.Name;
                                param.Value = p.Value;
                                param.Type = p.Type;
                            }
                            else
                            {
                                result = false;
                                break;
                            }
                        }
                    }

                    if (result && data.Filter != null)
                    {
                        if (appender.Filter == null)
                        {
                            appender.Filter = data.Filter;
                        }
                        else
                        {
                            appender.Filter.Type = data.Filter.Type;

                            if (data.Filter.Params != null && data.Filter.Params.Any())
                            {
                                if (appender.Filter.Params == null)
                                {
                                    appender.Filter.Params = new List<Param>();
                                }

                                foreach (Param p in data.Filter.Params)
                                {
                                    Param? param = appender.Filter.Params.Find(x => x.Name == p.Name);

                                    if (param != null)
                                    {
                                        param.Name = p.Name;
                                        param.Value = p.Value;
                                        param.Type = p.Type;
                                    }
                                    else
                                    {
                                        result = false;
                                        break;
                                    }
                                }
                            }
                        }
                    }

                    if (result && data.Layout != null)
                    {
                        if (appender.Layout == null)
                        {
                            appender.Layout = data.Layout;
                        }
                        else
                        {
                            appender.Layout.Type = data.Layout.Type;

                            if (data.Layout.Params != null && data.Layout.Params.Any())
                            {
                                if (appender.Layout.Params == null)
                                {
                                    appender.Layout.Params = new List<Param>();
                                }

                                foreach (Param p in data.Layout.Params)
                                {
                                    Param? param = appender.Layout.Params.Find(x => x.Name == p.Name);

                                    if (param != null)
                                    {
                                        param.Name = p.Name;
                                        param.Value = p.Value;
                                        param.Type = p.Type;
                                    }
                                    else
                                    {
                                        result = false;
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            // 失败
            else if (logger == null && appender == null)
            {
                result = false;
            }
            else if (logger != null)
            {
                Configuration?.Log4Net?.Loggers?.Remove(logger);
                result = false;
            }
            else if (appender != null)
            {
                Configuration?.Log4Net?.Appenders?.Remove(appender);
                result = false;
            }

            return result;
        }

        /// <summary>
        /// 获取log4net节点配置
        /// </summary>
        /// <param name="name">名称</param>
        /// <returns>log4net节点配置</returns>
        public Log4Net GetNode(string? name = null)
        {
            Log4Net log = new Log4Net();

            // 未加载
            if (Configuration == null)
            {
                // 加载配置
                Load();
            }

            if (Configuration!.Log4Net != null)
            {
                if (Configuration.Log4Net.Loggers != null)
                {
                    log.Loggers = string.IsNullOrEmpty(name) ?
                        Configuration.Log4Net.Loggers :
                        Configuration.Log4Net.Loggers.Where(x => x.Name == name).ToList();
                }

                if (Configuration.Log4Net.Appenders != null)
                {
                    log.Appenders = string.IsNullOrEmpty(name) ?
                        Configuration.Log4Net.Appenders :
                        Configuration.Log4Net.Appenders.Where(x => x.Name == name).ToList();
                }
            }

            return log;
        }

        /// <summary>
        /// log4net节点文本转换
        /// </summary>
        /// <param name="log">log4net节点配置</param>
        /// <param name="isIndent">是否缩进</param>
        /// <returns>转换文本</returns>
        public string ConvertToString(Log4Net log, bool isIndent = false)
        {
            string result = string.Empty;

            // 序列化对象
            XmlSerializer serializer = new XmlSerializer(typeof(Log4Net));

            // 配置参数
            XmlWriterSettings settings = new XmlWriterSettings
            {
                // 禁用声明
                OmitXmlDeclaration = true,
                // 缩进
                Indent = isIndent
            };

            using (StringWriter stringWriter = new StringWriter())
            {
                using (XmlWriter xmlWriter = XmlWriter.Create(stringWriter, settings))
                {
                    // 去掉命名空间
                    XmlSerializerNamespaces ns = new XmlSerializerNamespaces();
                    ns.Add("", "");

                    // 序列化
                    serializer.Serialize(xmlWriter, log, ns);
                    result = stringWriter.ToString();
                }
            }

            return result;
        }
    }
}
