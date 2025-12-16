using CoreLibrary.Component;
using log4net;
using MirrorHA.Module;

namespace MirrorHA.Common
{
    /// <summary>
    /// 文件监视
    /// </summary>
    public class FileWatcher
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
        /// 运行状态
        ///   (0: 无任务; 1: 任务中; 2: 全部扫描任务; 3: 任务中 & 全部扫描任务)
        /// </summary>
        public int RunningState => (Watchers.Any(x => x.IsRunning) ? 1 : 0) & (Watchers.Any(x => x.IsRunningScan) ? 2 : 0);

        /// <summary>
        /// 监视器
        /// </summary>
        public List<FileWatcherComponent> Watchers { get; set; } = new List<FileWatcherComponent>();

        /// <summary>
        /// 构造函数
        /// </summary>
        public FileWatcher()
        {
            Log = LogManager.GetLogger($"FileWatcher");
        }

        /// <summary>
        /// 实例化
        /// </summary>
        public void Instance()
        {
            if (Unities.Config != null && Unities.Config.FileWatcher != null && Unities.Config.FileWatcher.Any())
            {
                foreach (FileWatcherConfig watcher in Unities.Config.FileWatcher)
				{
                    if (!watcher.IsEnabled) continue;

                    // 文件监视配置
                    List<ComponentSettingBody> body = new List<ComponentSettingBody>
                    {
                        new ComponentSettingBody()
                        {
                            Key = "Path",
                            Name = "监视的目录的路径",
                            Value = watcher.Path,
                            IsEnabled = true
                        },
                        new ComponentSettingBody()
                        {
                            Key = "Filter",
                            Name = "文件的类型",
                            Value = watcher.Filter,
                            IsEnabled = true
                        },
                        new ComponentSettingBody()
                        {
                            Key = "ExcludeFilter",
                            Name = "文件的类型(不包含)",
                            Value = watcher.ExcludeFilter,
                            IsEnabled = true
                        },
                        new ComponentSettingBody()
                        {
                            Key = "ScanExcludeFilter",
                            Name = "文件的类型(全部扫描时不包含)",
                            Value = watcher.ScanExcludeFilter,
                            IsEnabled = true
                        },
                        new ComponentSettingBody()
                        {
                            Key = "IncludeSubdirectories",
                            Name = "是否监视指定路径中的子目录",
                            Value = $"{watcher.IncludeSubdirectories}",
                            IsEnabled = true
                        },
                        new ComponentSettingBody()
                        {
                            Key = "Mirror",
                            Name = "镜像",
                            Value = watcher.Mirror,
                            IsEnabled = true
                        },
                        new ComponentSettingBody()
                        {
                            Key = "Type",
                            Name = "镜像类型",
                            Value = watcher.Type,
                            IsEnabled = true
                        }
                    };

                    FileWatcherComponent component = new FileWatcherComponent
                    {
                        Body = new ComponentBody()
                        {
                            Component = $"FileWatcher{Watchers.Count + 1}",
                            IsEnabled = true,
                            ComponentSettings = body
                        },
                        IsMirror = !(Unities.IsActived ?? false),
                        Log = Log
                    };

                    // 初始化
                    component.Initial();

                    // 添加监视器
                    Watchers.Add(component);
                }
			}
		}

        /// <summary>
        /// 是否被实例化
        /// </summary>
        /// <returns></returns>
        public bool IsInstanced() => Watchers.Any();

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

            foreach (FileWatcherComponent watcher in Watchers)
            {
                watcher.Changed += OnChanged;
                watcher.Start();
			}
        }

        /// <summary>
        /// 停止
        /// </summary>
        public void Stop()
        {
            if (!IsActived) return;

            if (Watchers.Any())
            {
                IsActived = false;
            }

            foreach (FileWatcherComponent watcher in Watchers)
            {
                watcher.Stop();
                watcher.Changed -= OnChanged;
            }
        }

        /// <summary>
        /// 文件更新事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        public void OnChanged(object sender, FileSystemEventArgs e)
        {
            //Log?.Debug($"{e.Name}: {e.ChangeType.ToString()}");
        }

        /// <summary>
        /// 获取当前队列任务
        /// </summary>
        /// <returns>队列任务</returns>
        public object GetQueue()
        {
            return from l in (
                     from w in Watchers
                     select new
                     {
                         // 监视的目录的路径
                         w.Watcher.Path,
                         // 文件的类型
                         w.Watcher.Filter,
                         // 是否监视指定路径中的子目录
                         w.Watcher.IncludeSubdirectories,
                         // 镜像
                         Mirror = new
                         {
                             // 路径
                             w.Mirror.Path,
                             // 类型
                             w.Mirror.Type
                         },
                         // 任务队列
                         Queue = from q in w.Queue
                                 select new
                                 {
                                     // 文件类型
                                     Type = q.Item2.ChangeType.ToString(),
                                     // 文件路径
                                     Path = q.Item2.FullPath
                                 },
                     })
                   select new
                   {
                       // 监视的目录的路径
                       l.Path,
                       // 文件的类型
                       l.Filter,
                       // 是否监视指定路径中的子目录
                       l.IncludeSubdirectories,
                       // 镜像
                       l.Mirror,
                       // 任务队列
                       l.Queue,
                       // 任务数
                       Count = l.Queue.Count()
                   };
        }

        /// <summary>
        /// 检查配置是否有效
        /// </summary>
        /// <returns>检查结果</returns>
        public List<string> CheckConfig(List<FileWatcherConfig>? config = null)
        {
            List<string> result = new List<string>();

            if (config != null && config.Any())
            {
                foreach (FileWatcherConfig item in config)
                {
                    if (!item.IsEnabled) continue;

                    if (item.Filter == "*.*")
                    {
                        item.Filter = "*";
                    }

                    // 目录
                    if (string.IsNullOrEmpty(item.Type) || item.Type == "Directory")
                    {
                        if (!string.IsNullOrEmpty(item.Path))
                        {
                            // 检查监视目录路径是否正确
                            if (!Directory.Exists(item.Path))
                            {
                                result.Add($"监控文件有误: {item.Path}");
                            }
                        }
                        else
                        {
                            result.Add($"未指定监视目录路径");
                        }
                    }
                    // 文件
                    else
                    {
                        // 检查监控文件是否正确
                        string filePath = Path.Combine($"{item.Path}", $"{item.Filter}");
                        if (!File.Exists(filePath))
                        {
                            result.Add($"文件类型有误: 文件 {filePath} 不存在");
                        }
                    }
                }
            }

            return result;
        }
    }
}
