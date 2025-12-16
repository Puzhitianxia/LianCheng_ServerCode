using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using System.Collections.Concurrent;
using System.Timers;

namespace CoreLibrary.Component
{
    /// <summary>
    /// 文件监视组件
    /// </summary>
    public class FileWatcherComponent : Class.Component
    {
        /// <summary>
        /// 监视器
        /// </summary>
        public FileSystemWatcher Watcher { get; set; } = new FileSystemWatcher();

        /// <summary>
        /// 类型的文件(不包含)
        /// </summary>
        public string? ExcludeFilter { get; set; }

        /// <summary>
        /// 类型的文件(全部扫描时不包含)
        /// </summary>
        public string? ScanExcludeFilter { get; set; }

        /// <summary>
        /// 镜像
        /// </summary>
        public FileMirror Mirror { get; set; } = new FileMirror();

        /// <summary>
        /// 是否镜像
        /// </summary>
        public bool IsMirror { get; set; }

        /// <summary>
        /// 任务队列
        /// </summary>
        public ConcurrentQueue<(object, FileSystemEventArgs)> Queue { get; set; } = new ConcurrentQueue<(object, FileSystemEventArgs)>();

        /// <summary>
        /// 任务队列标识
        /// </summary>
        private ConcurrentDictionary<string, object?> uniqueQueue { get; set; } = new ConcurrentDictionary<string, object?>();

        /// <summary>
        /// 时钟
        /// </summary>
        private System.Timers.Timer timer { get; set; } = new System.Timers.Timer() { Enabled = false, Interval = 1000 };

        /// <summary>
        /// 时钟频率
        /// </summary>
        public double Interval
        {
            get => timer.Interval;
            set => timer.Interval = value;
        }

        /// <summary>
        /// 时钟频率(全部扫描任务)
        /// </summary>
        public double ScanInterval
        {
            get => timerScan.Interval;
            set => timerScan.Interval = value;
        }

        /// <summary>
        /// 时钟(全部扫描任务)
        /// </summary>
        private static System.Timers.Timer timerScan { get; set; } = new System.Timers.Timer() { Enabled = false, Interval = 30 * 60 * 1000 };

        /// <summary>
        /// 文件缓存大小
        /// </summary>
        private int bufferSize { get; set; } = 10 * 1024;
        public int BufferSize
        {
            get => bufferSize;
            set => bufferSize = value;
        }

        /// <summary>
        /// 挂起监控
        /// </summary>
        private System.Threading.Timer? suspendTime { get; set; }

        /// <summary>
        /// 是否运行中
        /// </summary>
        private bool isRunning { get; set; }
        public bool IsRunning => isRunning;
        private bool isRunningScan { get; set; }
        public bool IsRunningScan => isRunningScan;

        /// <summary>
        /// 文件更新事件
        /// </summary>
        public event FileSystemEventHandler? Changed;

        /// <summary>
        /// 构造函数
        /// </summary>
        public FileWatcherComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public FileWatcherComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

        /// <summary>
        /// 初始化
        /// </summary>
        public override void Initial()
        {
            try
            {
                base.Initial();

                // 组件配置
                if (Body is not null && Body.ComponentSetting is not null)
                {
                    // 监视的目录的路径
                    ComponentSetting? setting = GetComponentSetting("Path");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Watcher.Path = setting.Body!.Value;
                    }

                    // 类型的文件
                    setting = GetComponentSetting("Filter");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Watcher.Filter = setting.Body!.Value;
                    }

                    // 类型的文件(不包含)
                    setting = GetComponentSetting("ExcludeFilter");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        ExcludeFilter = setting.Body!.Value;
                    }

                    // 类型的文件(全部扫描时不包含)
                    setting = GetComponentSetting("ScanExcludeFilter");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        ScanExcludeFilter = setting.Body!.Value;
                    }

                    // 是否监视指定路径中的子目录
                    setting = GetComponentSetting("IncludeSubdirectories");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Watcher.IncludeSubdirectories = bool.Parse(setting.Body!.Value);
                    }

                    // 镜像
                    setting = GetComponentSetting("Mirror");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Mirror.Path = setting.Body!.Value;
                    }

                    // 镜像类型
                    setting = GetComponentSetting("Type");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Mirror.Type = setting.Body!.Value;
                    }

                    // 时钟频率
                    setting = GetComponentSetting("Interval");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        timer.Interval = double.Parse(setting.Body!.Value);
                    }

                    // 时钟频率(全部扫描任务)
                    setting = GetComponentSetting("ScanInterval");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        timerScan.Interval = double.Parse(setting.Body!.Value);
                    }
                }
            }
            catch
            {
                // 状态
                State = "初始化异常";
                throw;
            }
        }

        /// <summary>
        /// 重置
        /// </summary>
        public override void Reset()
        {
            bool isRaising = Watcher.EnableRaisingEvents;

            // 停止监视
            Watcher.EnableRaisingEvents = false;
            base.Reset();
            Initial();

            // 还原监视
            Watcher.EnableRaisingEvents = isRaising;
        }

        /// <summary>
        /// 启动
        /// </summary>
        public override void Start()
        {
            if (IsActived) return;

            base.Start();

            // 任务事件(全部扫描任务)
            timerScan.Elapsed += TimerScan_ElapsedAsync;

            Task.Run(() =>
            {
                // 文件同步(全部扫描任务)
                isRunningScan = true;
                elapsedScanAsync();
                isRunningScan = false;
                timerScan.Start();

                // 文件更新事件
                Watcher.Created += OnChanged;
                Watcher.Changed += OnChanged;
                Watcher.Deleted += OnChanged;
                Watcher.Renamed += OnChanged;

                // 启动文件监视
                Watcher.EnableRaisingEvents = true;

                // 任务事件
                timer.Elapsed += Timer_Elapsed;
                isRunning = true;
                elapsed();
                isRunning = false;
                timer.Start();
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// 停止
        /// </summary>
        public override void Stop()
        {
            if (IsActived)
            {
                Watcher.EnableRaisingEvents = false;

                // 文件更新事件
                Watcher.Created -= OnChanged;
                Watcher.Changed -= OnChanged;
                Watcher.Deleted -= OnChanged;
                Watcher.Renamed -= OnChanged;

                // 任务事件
                timer.Stop();
                timer.Elapsed -= Timer_Elapsed;

                // 任务事件(全部扫描任务)
                timerScan.Stop();
                timerScan.Elapsed -= TimerScan_ElapsedAsync;

                base.Stop();
            }
        }

        /// <summary>
        /// 挂起
        /// </summary>
        public override void Suspend()
        {
            // 活动状态
            if (Body != null && IsActived && Suspending == 0)
            {
                // 状态
                State = "挂起中";
                Log?.Info($"{(WorkUnit == null ? "公共" : "")}组件: {Body.Name}[{Body.Component}] {State}");
                Suspending = 1;

                // 任务事件(全部扫描任务)
                timerScan.Stop();

                // 等待所有执行的任务都结束后挂起
                suspendTime = new System.Threading.Timer((state) =>
                {
                    if (!isRunning && !isRunningScan)
                    {
                        timer.Stop();
                        suspendTime!.Dispose();
                        Suspending = 2;
                        State = "挂起";
                        Log?.Info($"{(WorkUnit == null ? "公共" : "")}组件: {Body.Name}[{Body.Component}] {State}");
                    }
                }, null, dueTime: 0, period: 1000);
            }
        }

        /// <summary>
        /// 文件更新事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        public void OnChanged(object sender, FileSystemEventArgs e)
        {
            if (IsMirror)
            {
                // 存在不包含的文件类型
                if (!string.IsNullOrEmpty(ExcludeFilter))
                {
                    FileAttributes? attributes = getFileAttributes(e.FullPath);

                    if (attributes != null)
                    {
                        if (attributes == FileAttributes.Directory)
                        {
                            // 变更目录是在不包含的文件类型范围内
                            DirectoryInfo dir = new DirectoryInfo(Path.GetDirectoryName(e.FullPath)!);

                            if (dir.GetDirectories(ExcludeFilter).Any(x => x.FullName == e.FullPath))
                            {
                                return;
                            }
                        }
                        else
                        {
                            // 变更文件是在不包含的文件类型范围内
                            DirectoryInfo dir = new DirectoryInfo(Path.GetDirectoryName(e.FullPath)!);

                            if (dir.GetFiles(ExcludeFilter).Any(x => x.FullName == e.FullPath))
                            {
                                return;
                            }
                        }
                    }
                }

                if (!uniqueQueue.ContainsKey(e.FullPath))
                {
                    // 加入任务队列
                    uniqueQueue.TryAdd(e.FullPath, null);
                    Queue.Enqueue((sender, e));
                    Changed?.Invoke(sender, e);
                }
            }
        }

        /// <summary>
        /// 执行任务
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void Timer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            try
            {
                timer.Stop();

                // 开始
                isRunning = true;
                elapsed();

                if (IsActived && Suspending == 0)
                {
                    timer.Start();
                }

                // 结束
                isRunning = false;
            }
            catch (Exception ex)
            {
                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
            }
        }

        private async void elapsed()
        {
            if (IsActived && Suspending == 0)
            {
                // 获取任务
                while (Queue.TryDequeue(out (object, FileSystemEventArgs) task))
                {
                    if (!await invoke(task.Item1, task.Item2).ConfigureAwait(false))
                    {
                        await Task.Delay‌(10 * 1000);
                        if (Suspending == 0)
                        {
                            Queue.Enqueue((task.Item1, task.Item2));
                        }
                    }
                    else
                    {
                        uniqueQueue.TryRemove(task.Item2.FullPath, out _);
                    }
                }
            }
        }

        /// <summary>
        /// 执行任务(全部扫描任务)
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void TimerScan_ElapsedAsync(object? sender, ElapsedEventArgs e)
        {
            try
            {
                timerScan.Stop();
                // 开始
                isRunningScan = true;
                elapsedScanAsync();

                if (IsActived && Suspending == 0)
                {
                    timerScan.Start();
                }

                // 结束
                isRunningScan = false;
            }
            catch (Exception ex)
            {
                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
            }
        }

        private void elapsedScanAsync()
        {
            // 文件同步(全部扫描任务)
            if (IsMirror && !string.IsNullOrEmpty(Mirror.Path) && IsActived && Suspending == 0)
            {
                Log?.Debug($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 扫描任务开始: {Watcher.Path}");
                traverse(Watcher.Path, Mirror.Path);
                Log?.Debug($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 扫描任务结束: {Watcher.Path}");
            }
        }

        /// <summary>
        /// 执行任务
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        /// <returns>是否成功</returns>
        private async Task<bool> invoke(object sender, FileSystemEventArgs e)
        {
            // 无镜像路径时退出
            if (string.IsNullOrEmpty(Mirror.Path)) return true;
            bool result = false;

            await Task.Run(() =>
            {
                try
                {
                    // 创建
                    if (e.ChangeType == WatcherChangeTypes.Created)
                    {
                        // 镜像路径为目录
                        if (Mirror.Type == "Directory")
                        {
                            // 获取文件属性
                            FileAttributes? attributes = getFileAttributes(e.FullPath);

                            if (attributes != null)
                            {
                                string path = $"{Mirror}/{e.Name}";

                                // 目录
                                if (attributes == FileAttributes.Directory)
                                {
                                    _ = Directory.CreateDirectory(path);

                                    // 更新时间
                                    DirectoryInfo info = new DirectoryInfo(e.FullPath);
                                    Directory.SetCreationTime(path, info.CreationTime);
                                    Directory.SetLastWriteTime(path, info.LastWriteTime);
                                    Directory.SetLastAccessTime(path, info.LastAccessTime);
                                    File.SetAttributes(path, info.Attributes);
                                }
                                // 文件
                                else
                                {
                                    // 复制文件上
                                    if (Common.FileCopy($"{e.FullPath}", path, bufferSize) < 0) return;
                                    // 更新时间
                                    FileInfo info = new FileInfo(e.FullPath);
                                    File.SetCreationTime(path, info.CreationTime);
                                    File.SetLastWriteTime(path, info.LastWriteTime);
                                    File.SetLastAccessTime(path, info.LastAccessTime);
                                    File.SetAttributes(path, info.Attributes);
                                }
                            }
                        }
                        // 镜像路径为文件
                        else
                        {
                            string dir = Path.GetDirectoryName(Mirror.Path)!;

                            if (!Directory.Exists(dir))
                            {
                                _ = Directory.CreateDirectory(dir);

                                // 更新时间
                                DirectoryInfo dirInfo = new DirectoryInfo(Path.GetDirectoryName(e.FullPath)!);
                                Directory.SetCreationTime(dir, dirInfo.CreationTime);
                                Directory.SetLastWriteTime(dir, dirInfo.LastWriteTime);
                                Directory.SetLastAccessTime(dir, dirInfo.LastAccessTime);
                                File.SetAttributes(dir, dirInfo.Attributes);
                            }

                            // 覆盖文件
                            if (Common.FileCopy($"{e.FullPath}", Mirror.Path, bufferSize) < 0) return;

                            // 更新时间
                            FileInfo info = new FileInfo(e.FullPath);
                            File.SetCreationTime(Mirror.Path, info.CreationTime);
                            File.SetLastWriteTime(Mirror.Path, info.LastWriteTime);
                            File.SetLastAccessTime(Mirror.Path, info.LastAccessTime);
                            File.SetAttributes(Mirror.Path, info.Attributes);
                        }
                    }
                    // 更新
                    else if (e.ChangeType == WatcherChangeTypes.Changed)
                    {
                        // 获取文件属性
                        FileAttributes? attributes = getFileAttributes(e.FullPath);

                        if (attributes != null)
                        {
                            string path = Mirror.Type == "Directory" ? $"{Mirror}/{e.Name}" : Mirror.Path;

                            // 目录
                            if (attributes == FileAttributes.Directory)
                            {
                                if (!Directory.Exists(Mirror.Directory))
                                {
                                    _ = Directory.CreateDirectory(path);
                                }

                                // 更新时间
                                DirectoryInfo info = new DirectoryInfo(e.FullPath);
                                Directory.SetCreationTime(path, info.CreationTime);
                                Directory.SetLastWriteTime(path, info.LastWriteTime);
                                Directory.SetLastAccessTime(path, info.LastAccessTime);
                                File.SetAttributes(path, info.Attributes);
                            }
                            // 文件
                            else
                            {
                                // 不存在时
                                if (!File.Exists(path))
                                {
                                    string dir = Path.GetDirectoryName(path)!;

                                    if (!Directory.Exists(dir))
                                    {
                                        _ = Directory.CreateDirectory(dir);

                                        // 更新时间
                                        DirectoryInfo dirInfo = new DirectoryInfo(Path.GetDirectoryName(e.FullPath)!);
                                        Directory.SetCreationTime(dir, dirInfo.CreationTime);
                                        Directory.SetLastWriteTime(dir, dirInfo.LastWriteTime);
                                        Directory.SetLastAccessTime(dir, dirInfo.LastAccessTime);
                                        File.SetAttributes(dir, dirInfo.Attributes);
                                    }

                                    // 覆盖文件
                                    _ = Common.FileCopy($"{e.FullPath}", path, bufferSize);
                                }
                                // 不一致时
                                else if (!Common.CompareFilesBySHA256(e.FullPath, path))
                                {
                                    // 覆盖文件
                                    if (Common.FileCopy($"{e.FullPath}", path, bufferSize) < 0) return;
                                }

                                // 更新时间
                                FileInfo info = new FileInfo(e.FullPath);
                                File.SetCreationTime(path, info.CreationTime);
                                File.SetLastWriteTime(path, info.LastWriteTime);
                                File.SetLastAccessTime(path, info.LastAccessTime);
                                File.SetAttributes(path, info.Attributes);
                            }
                        }
                        // 删除(目录不为空时，ChangeType为Changed)
                        else
                        {
                            if (!Mirror.Exists())
                            {
                                result = true;
                                return;
                            }

                            // 镜像路径为目录
                            if (Mirror.Type == "Directory")
                            {
                                // 删除路径
                                string path = $"{Mirror}/{e.Name}";
                                FileAttributes? delAttributes = getFileAttributes(path);

                                if (delAttributes != null)
                                {
                                    // 目录
                                    if (delAttributes == FileAttributes.Directory)
                                    {
                                        Directory.Delete(path, true);
                                    }
                                    // 文件
                                    else
                                    {
                                        File.Delete(path);
                                    }
                                }
                            }
                        }
                    }
                    // 删除
                    else if (e.ChangeType == WatcherChangeTypes.Deleted)
                    {
                        if (!Mirror.Exists())
                        {
                            result = true;
                            return;
                        }

                        // 镜像路径为目录
                        if (Mirror.Type == "Directory")
                        {
                            // 删除路径
                            string path = $"{Mirror}/{e.Name}";
                            FileAttributes? delAttributes = getFileAttributes(path);

                            if (delAttributes != null)
                            {
                                // 目录(空目录时有效)
                                if (delAttributes == FileAttributes.Directory)
                                {
                                    Directory.Delete(path, true);
                                }
                                // 文件
                                else
                                {
                                    File.Delete(path);
                                }
                            }
                        }
                        // 镜像路径为文件
                        else
                        {
                            File.Delete(Mirror.ToString());
                        }
                    }
                    // 改名
                    else if (e.ChangeType == WatcherChangeTypes.Renamed)
                    {
                        FileAttributes? attributes = getFileAttributes(e.FullPath);

                        if (attributes != null)
                        {
                            string path = $"{Mirror}/{e.Name}";
                            string old = $"{Mirror}/{((RenamedEventArgs)e).OldName}";

                            // 目录
                            if (attributes == FileAttributes.Directory)
                            {
                                if (Directory.Exists(old))
                                {
                                    Directory.Move(old, path);
                                }
                                else
                                {
                                    Directory.CreateDirectory(path);
                                }

                                // 更新时间
                                DirectoryInfo info = new DirectoryInfo(e.FullPath);
                                Directory.SetCreationTime(path, info.CreationTime);
                                Directory.SetLastWriteTime(path, info.LastWriteTime);
                                Directory.SetLastAccessTime(path, info.LastAccessTime);
                                File.SetAttributes(path, info.Attributes);
                            }
                            // 文件
                            else
                            {
                                // 镜像路径为目录
                                if (Mirror.Type == "Directory")
                                {
                                    File.Move($"{Mirror}/{((RenamedEventArgs)e).OldName}", path);
                                }
                                else
                                {
                                    string? dir = Path.GetDirectoryName(Mirror.Path);

                                    if (!string.IsNullOrEmpty(dir))
                                    {
                                        // 路径不存在时创建
                                        if (!Directory.Exists(dir))
                                        {
                                            Directory.CreateDirectory(dir);

                                            // 更新时间
                                            DirectoryInfo info = new DirectoryInfo(Path.GetDirectoryName(e.FullPath)!);
                                            Directory.SetCreationTime(dir, info.CreationTime);
                                            Directory.SetLastWriteTime(dir, info.LastWriteTime);
                                            Directory.SetLastAccessTime(dir, info.LastAccessTime);
                                            File.SetAttributes(dir, info.Attributes);
                                        }

                                        string oldPath = $"{dir}/{((RenamedEventArgs)e).OldName}";
                                        string newPath = $"{dir}/{e.Name}";

                                        if (File.Exists(oldPath))
                                        {
                                            File.Move(oldPath, newPath);
                                        }
                                        else
                                        {
                                            // 复制文件
                                            if (Common.FileCopy($"{e.FullPath}", newPath, bufferSize) < 0) return;

                                            // 更新时间
                                            FileInfo info = new FileInfo(e.FullPath);
                                            File.SetCreationTime(newPath, info.CreationTime);
                                            File.SetLastWriteTime(newPath, info.LastWriteTime);
                                            File.SetLastAccessTime(newPath, info.LastAccessTime);
                                            File.SetAttributes(newPath, info.Attributes);
                                        }
                                    }
                                }
                            }
                        }
                    }
                    result = true;
                }
                catch (Exception ex)
                {
                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                }
            }).ConfigureAwait(false);

            return result;
        }

        /// <summary>
        /// 扫描任务
        /// </summary>
        /// <param name="path">路径</param>
        /// <param name="mirror">镜像</param>
        private void traverse(string path, string mirror)
        {
            DirectoryInfo dir = new DirectoryInfo(path);

            // 目录
            if (string.IsNullOrEmpty(Mirror.Type) || Mirror.Type == "Directory")
            {
                // 镜像目录不存在
                if (!Directory.Exists(mirror))
                {
                    // 创建镜像目录
                    _ = Directory.CreateDirectory(mirror);

                    // 更新时间
                    Directory.SetCreationTime(mirror, dir.CreationTime);
                    Directory.SetLastWriteTime(mirror, dir.LastWriteTime);
                    Directory.SetLastAccessTime(mirror, dir.LastAccessTime);
                    File.SetAttributes(mirror, dir.Attributes);
                }

                // 遍历目录中所有文件
                Parallel.ForEach(dir.GetFiles(Watcher.Filter), file =>
                //foreach (FileInfo file in dir.GetFiles())
                {
                    // 存在不包含的文件类型
                    if (!string.IsNullOrEmpty(ScanExcludeFilter))
                    {
                        // 变更文件是在不包含的文件类型范围内
                        DirectoryInfo dir = new DirectoryInfo(Path.GetDirectoryName(file.FullName)!);

                        if (dir.GetFiles(ScanExcludeFilter).Any(x => x.FullName == file.FullName))
                        {
                            return;
                        }
                    }

                    string mirrorPath = $"{mirror}/{file.Name}";

                    // 镜像目录中文件不存在
                    if (!File.Exists(mirrorPath))
                    {
                        // 复制文件
                        if (Common.FileCopy($"{file.FullName}", mirrorPath, bufferSize) < 0) return;
                    }
                    // 不一致时
                    else if (!Common.CompareFilesBySHA256(file.FullName, mirrorPath))
                    {
                        // 覆盖文件
                        if (Common.FileCopy($"{file.FullName}", mirrorPath, bufferSize) < 0) return;
                    }

                    // 更新时间
                    FileInfo info = new FileInfo(file.FullName);
                    File.SetCreationTime(mirrorPath, info.CreationTime);
                    File.SetLastWriteTime(mirrorPath, info.LastWriteTime);
                    File.SetLastAccessTime(mirrorPath, info.LastAccessTime);
                    File.SetAttributes(mirrorPath, info.Attributes);
                });

                // 遍历目录中所有子目录
                foreach (DirectoryInfo item in dir.GetDirectories())
                {
                    // 存在不包含的文件类型
                    if (!string.IsNullOrEmpty(ScanExcludeFilter))
                    {
                        if (dir.GetDirectories(ScanExcludeFilter).Any(x => x.FullName == item.FullName))
                        {
                            continue;
                        }
                    }

                    string mirrorPath = $"{mirror}/{item.Name}";

                    // 镜像目录中子目录不存在
                    if (!Directory.Exists(mirrorPath))
                    {
                        _ = Directory.CreateDirectory(mirrorPath);
                    }

                    // 更新时间
                    Directory.SetCreationTime(mirrorPath, item.CreationTime);
                    Directory.SetLastWriteTime(mirrorPath, item.LastWriteTime);
                    Directory.SetLastAccessTime(mirrorPath, item.LastAccessTime);
                    File.SetAttributes(mirrorPath, item.Attributes);

                    // 递归调用
                    traverse(item.FullName, mirrorPath);
                };
            }
            // 文件
            else
            {
                string? dirMirror = Path.GetDirectoryName(Mirror.Path);

                if (!string.IsNullOrEmpty(dirMirror))
                {
                    // 镜像目录不存在
                    if (!Directory.Exists(dirMirror))
                    {
                        // 创建镜像目录
                        _ = Directory.CreateDirectory(dirMirror!);

                        // 更新时间
                        Directory.SetCreationTime(dirMirror, dir.CreationTime);
                        Directory.SetLastWriteTime(dirMirror, dir.LastWriteTime);
                        Directory.SetLastAccessTime(dirMirror, dir.LastAccessTime);
                        File.SetAttributes(dirMirror, dir.Attributes);
                    }
                }

                // 从目录中获取指定文件
                FileInfo? info = dir.GetFiles(Watcher.Filter).FirstOrDefault();

                if (info != null)
                {
                    // 存在不包含的文件类型
                    if (!string.IsNullOrEmpty(ScanExcludeFilter))
                    {
                        if (dir.GetDirectories(ScanExcludeFilter).Any(x => x.FullName == info.FullName))
                        {
                            return;
                        }
                    }

                    // 覆盖文件
                    _ = Common.FileCopy($"{info.FullName}", $"{mirror}", bufferSize);
                }
            }
        }

        /// <summary>
        /// 获取文件属性
        /// </summary>
        /// <param name="path">路径</param>
        /// <returns>文件属性</returns>
        private FileAttributes? getFileAttributes(string path)
        {
            FileAttributes? result = null;

            try
            {
                result = File.GetAttributes(path);
            }
            catch
            {

            }

            return result;
        }
    }

    /// <summary>
    /// 镜像类
    /// </summary>
    public class FileMirror
    {
        /// <summary>
        /// 路径
        /// </summary>
        public string? Path { get; set; }

        /// <summary>
        /// 所在目录
        /// </summary>
        public string Directory =>
            Type == "Directory" ? $"{Path}" : File.Exists(Path) ? System.IO.Path.GetDirectoryName(Path)! : "";

        /// <summary>
        /// 类型
        /// </summary>
        public string Type
        {
            get => type;
            set => type = $"{value}".ToLower() == "file" ? "File" : "Directory";
        }
        private string type = "Directory";

        /// <summary>
        /// 镜像是否存在
        /// </summary>
        /// <returns>是否存在</returns>
        public bool Exists()
        {
            return string.IsNullOrEmpty(Type) ? false :
                Type.ToLower() == "file" ? File.Exists(Path) : System.IO.Directory.Exists(Path);
        }

        /// <summary>
        /// 字符串表示
        /// </summary>
        /// <returns></returns>
        public override string ToString() => $"{Path}";
    }
}
