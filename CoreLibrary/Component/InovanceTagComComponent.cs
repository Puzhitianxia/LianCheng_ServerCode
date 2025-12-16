using CoreLibrary.Class;
using CoreLibrary.Interface;
using CoreLibrary.Models;
using InovanceHelper;
using log4net;
using Newtonsoft.Json;
using Pipelines.Sockets.Unofficial.Arenas;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json.Serialization;
using System.Timers;
using PLC = InovanceHelper.TagCom;

namespace CoreLibrary.Component
{
    /// <summary>
    /// 汇川TagCom PLC连接组件
    /// </summary>
    public class InovanceTagComComponent : Class.Component, IMonitor
    {
        /// <summary>
        /// 设备信息
        /// </summary>
        public Models.TerminalInformation? Terminal { get; set; }
        private object lockTerminal { get; set; } = new object();

        /// <summary>
        /// PLC读取值<键, 点位信息>
        /// </summary>
        public ConcurrentDictionary<string, object> Values { get; set; } = new ConcurrentDictionary<string, object>();
        private ConcurrentDictionary<string, object> values { get; set; } = new ConcurrentDictionary<string, object>();

        /// <summary>
        /// 模式(标签: Tag; 地址: #Tag)
        /// </summary>
        public ConcurrentDictionary<string, string> Modes { get; set; } = new ConcurrentDictionary<string, string>();

        /// <summary>
        ///  PLC点位集<文件名, 配置信息>
        /// </summary>
        public ConcurrentDictionary<string, List<PlcPoint>> PlcPoints { get; set; } = new ConcurrentDictionary<string, List<PlcPoint>>();

        /// <summary>
        /// 地址信息<key, <start, length>>
        /// </summary>
        public ConcurrentDictionary<string, object> Addresses { get; set; } = new ConcurrentDictionary<string, object>();

        /// <summary>
        /// 监视点位标签
        /// </summary>
        public List<string>? Monitor { get; set; }

        /// <summary>
        /// 时钟
        /// </summary>
        private System.Timers.Timer timer { get; set; } = new System.Timers.Timer() { Enabled = false, Interval = 1000 };

        /// <summary>
        /// 时钟频率
        /// </summary>
        public double Interval { get; set; } = 1000;

        /// <summary>
        /// 挂起监控
        /// </summary>
        private System.Threading.Timer? suspendTime { get; set; }

        /// <summary>
        /// 是否运行中
        /// </summary>
        private bool isRunning { get; set; }

        /// <summary>
        /// 显示采集时间间隔
        /// </summary>
        public bool IsShowReadTimeSpan { get; set; }
        public Stopwatch? ReadStopwatch { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        public InovanceTagComComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public InovanceTagComComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

        /// <summary>
        /// 初始化
        /// </summary>
        public override void Initial()
        {
            try
            {
                base.Initial();

                // 组件配置
                if (Body != null && Body.ComponentSetting != null && Body.ComponentSetting.Any())
                {
                    // 获取设备信息
                    ComponentSetting? setting = GetComponentSetting("Terminal");

                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        // 重新加载时，防止DBBlock线程安全
                        lock (lockTerminal)
                        {
                            Terminal = JsonConvert.DeserializeObject<Models.TerminalInformation>($"{setting.Body!.Value}");
                        }
                    }

                    // 时钟频率
                    setting = GetComponentSetting("Interval");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Interval = int.Parse(setting.Body!.Value);
                    }

                    // 连接锁(线程安全连接PLC)
                    setting = GetComponentSetting("IsLockOpen");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        PLC.IsLockOpen = bool.Parse(setting.Body!.Value);
                    }

                    // 监视标签
                    setting = GetComponentSetting("MonitTag");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Monitor = JsonConvert.DeserializeObject<List<string>>($"{setting.Body!.Value}");
                    }

                    // 显示采集时间间隔
                    setting = GetComponentSetting("ShowReadTimeSpan");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        IsShowReadTimeSpan = bool.Parse(setting.Body!.Value);
                        if (IsShowReadTimeSpan) ReadStopwatch = new Stopwatch();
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
            base.Reset();
            Initial();
        }

        /// <summary>
        /// 设定监视点位标签
        /// </summary>
        /// <param name="tag">标签</param>
        public virtual void Monit(List<string> tag)
        {
            Monitor = tag;
        }

        /// <summary>
        /// 启动
        /// </summary>
        public override void Start()
        {
            if (IsActived) return;

            base.Start();

            if (IsActived && Terminal != null)
            {
                // 任务事件
                timer.Elapsed += Timer_Elapsed;

                try
                {
                    // 初始化PLC
                    PLC.Connect(Terminal.Terminal, Terminal.Ip, uint.Parse(string.IsNullOrEmpty(Terminal.Type) ? "1" : Terminal.Type));
                    // 启动任务
                    timer.Start();
                }
                catch (PacTagComException ex)
                {
                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] Terminal: {Terminal.Terminal} IP: {Terminal.Ip} {ex.ToString()}");
                    Stop();
                    State = "启动异常";

                    // 异常发给作业单元
                    if (WorkUnit != null)
                    {
                        WorkUnit.State = State;
                    }
                    // 异常发给产线
                    if (Line != null)
                    {
                        Line.State = State;
                    }
                }
                catch (Exception)
                {
                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] Terminal: {Terminal.Terminal} IP: {Terminal.Ip} 连接失败");
                    Stop();
                    State = "启动异常";

                    // 异常发给作业单元
                    if (WorkUnit != null)
                    {
                        WorkUnit.State = State;
                    }
                    // 异常发给产线
                    if (Line != null)
                    {
                        Line.State = State;
                    }
                }
            }
        }

        /// <summary>
        /// 停止
        /// </summary>
        public override void Stop()
        {
            if (IsActived)
            {
                // 结束任务
                timer.Stop();

                // 清除任务事件
                timer.Elapsed -= Timer_Elapsed;

                if (Terminal != null)
                {
                    // 断开设备连接
                    _ = PLC.Close(Terminal.Terminal);
                }
            }

            // 初始化PLC读取值
            Values = new ConcurrentDictionary<string, object>();
            values = new ConcurrentDictionary<string, object>();
            PlcPoints = new ConcurrentDictionary<string, List<PlcPoint>>();

            base.Stop();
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

                // 等待所有执行的任务都结束后挂起
                suspendTime = new System.Threading.Timer((state) =>
                {
                    if (!isRunning && !WorkUnits.Values.Any(x => x.Suspending == 1))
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
        /// 清除组件
        /// </summary>
        public override void Dispose()
        {
            // 清除组件
            base.Dispose();

            // 清除计时器
            timer.Dispose();

            if (Terminal != null)
            {
                // 断开设备连接
                _ = PLC.Close(Terminal.Terminal);
            }
        }

        /// <summary>
        /// 执行任务
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void Timer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            timer.Stop();

            // 更新下一次执行频率
            if (timer.Interval != Interval)
            {
                timer.Interval = Interval;
            }

            // 开始
            isRunning = true;

            if (Line != null && Line.Assemblies != null && Terminal != null && IsActived && Suspending != 2)
            {
                // 判断产线下所有关联组件都启动后，读取Inovance
                if (!WorkUnits.Values.Any(x => x.Body!.IsEnabled && !x.IsActived))
                {
                    // 获取活动作业单元
                    IEnumerable<WorkUnit> workUnits = WorkUnits.Values.Where(x => x.IsActived && x.Suspending != 2);

                    lock (lockTerminal)
                    {
                        _ = Parallel.ForEach(Terminal.DBBlock, item =>
                        //Terminal.DBBlock.ForEach(item =>
                        {
                            try
                            {
                                object? db = null;
                                dynamic readValue;

                                // 是否一致
                                bool isConsistent = false;

                                // 查找组件类型
                                Type? type = Line.Assemblies.GetExportedType(item.Type);

                                if (type != null)
                                {
                                    // 实例化DB块
                                    db = Activator.CreateInstance(type);

                                    if (db == null)
                                    {
                                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 实例化 {type.Name} 失败");
                                        State = "异常";

                                        // 异常发给作业单元
                                        if (WorkUnit != null)
                                        {
                                            WorkUnit.State = State;
                                        }
                                        // 异常发给产线
                                        if (Line != null)
                                        {
                                            Line.State = State;
                                        }

                                        return;
                                    }
                                }
                                else
                                {
                                    if (!PlcPoints.TryGetValue(item.Type, out List<PlcPoint>? points))
                                    {
                                        // 点位信息路径是否为绝对路径
                                        bool isAbsolutePath = Path.IsPathRooted(item.Type);

                                        // 读取配置信息
                                        string? json = Common.ReadJson(
                                            isAbsolutePath ? item.Type : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"{Line.Body?.Directory}\\{item.Type}"));

                                        if (!string.IsNullOrEmpty(json))
                                        {
                                            // 解析返回结果
                                            points = JsonConvert.DeserializeObject<List<PlcPoint>>(json);

                                            if (points != null)
                                            {
                                                db = points.Clone<List<PlcPoint>>();
                                                PlcPoints.TryAdd(item.Type, points);
                                            }
                                        }
                                    }
                                    else
                                    {
                                        db = points.Clone<List<PlcPoint>>();
                                    }

                                    if (db == null)
                                    {
                                        throw new InvalidOperationException($"点位类型 {item.Type} 不存在");
                                    }
                                }

                                bool isAddress = item.Mode.StartsWith("#", StringComparison.OrdinalIgnoreCase);
                                string key = string.IsNullOrEmpty(item.Name) ? $"{item.DB}" : item.Name;
                                Modes[key] = item.Mode;

                                // 判断地址方式读取或标签方法读取
                                if (isAddress)
                                {
                                    (uint, uint) start;
                                    uint size;

                                    // 获取地址
                                    if (!Addresses.TryGetValue(key, out object? addresses))
                                    {
                                        // 获取起始地址
                                        start = db.GetStartByteAddress();
                                        // 获取字节长度(最后属性偏移量+字节长度)
                                        size = db.GetByteLength();
                                        // 追加地址信息
                                        addresses = new List<(uint, uint, uint)> { (start.Item1, start.Item2, size - start.Item2) };
                                        _ = Addresses.TryAdd(key, addresses);
                                    }
                                    else
                                    {
                                        // 获取起始地址
                                        (uint, uint, uint) address = (addresses as List<(uint, uint, uint)>)![0];
                                        start = (address.Item1, address.Item2);
                                        // 获取字节长度
                                        size = address.Item3;
                                    }

                                    // 读取 PLC
                                    if (IsShowReadTimeSpan && ReadStopwatch != null)
                                    {
                                        ReadStopwatch.Restart();
                                        readValue = Read(item.Mode[1..], start.Item1, start.Item2, size);
                                        ReadStopwatch.Stop();
                                        Log?.Debug($"Read Consuming: {ReadStopwatch.Elapsed.TotalMilliseconds} ms");
                                    }
                                    else
                                    {
                                        readValue = Read(item.Mode[1..], start.Item1, start.Item2, size);
                                    }
                                }
                                else
                                {
                                    // 获取地址
                                    List<string> addresses = db.GetAddress(item.Mode);

                                    // 读取 PLC
                                    if (IsShowReadTimeSpan && ReadStopwatch != null)
                                    {
                                        ReadStopwatch.Restart();
                                        readValue = Read(item.Mode, addresses);
                                        ReadStopwatch.Stop();
                                        Log?.Debug($"Read Consuming: {ReadStopwatch.Elapsed.TotalMilliseconds} ms");
                                    }
                                    else
                                    {
                                        readValue = Read(item.Mode, addresses);
                                    }

                                    // 追加地址信息
                                    _ = Addresses.TryAdd(key, addresses);
                                }

                                if (values.TryGetValue(key, out object? value))
                                {
                                    // 与前回值比较
                                    isConsistent = isAddress ? ((byte[])readValue).SequenceEqual((byte[])value) : ((object[])readValue).SequenceEqual((object[])value);

                                    if (!isConsistent)
                                    {
                                        // 更新PLC读取值
                                        values[key] = readValue;
                                    }
                                }
                                else
                                {
                                    // 追加PLC读取值
                                    values.TryAdd(key, readValue);
                                }

                                // 不一致的场合
                                if (!isConsistent)
                                {
                                    // 公共组件
                                    if (WorkUnits.Any())
                                    {
                                        if (isAddress)
                                        {
                                            // 反序列化对象
                                            db.FromBytes((byte[])readValue);
                                        }
                                        else
                                        {
                                            // 反序列化对象
                                            db.FromObjects((object[])readValue);
                                        }

                                        if (Values.TryGetValue(key, out object? source))
                                        {
                                            // 更新PLC读取对象
                                            Values[key] = db;
                                        }
                                        else
                                        {
                                            Values.TryAdd(key, db);
                                        }

                                        // < 属性, (变更前, 变更后) >
                                        (_, Dictionary<string, IChangedValue> points) = CompareValue(db, source, true, Monitor, key);

                                        _ = Parallel.ForEach(workUnits, workUnit =>
                                        {
                                            // 通知作业单元PLC值发生变更
                                            if (workUnit is IPlcValueChanged && workUnit.IsActived)
                                            {
                                                // < 属性, (变更前, 变更后) >
                                                Dictionary<string, IChangedValue> changed = new Dictionary<string, IChangedValue>();

                                                // 监视作业单元
                                                if (workUnit is IMonitor)
                                                {
                                                    IMonitor monitor = (IMonitor)workUnit;

                                                    // 监视点位
                                                    if (monitor.Monitor != null && monitor.Monitor.Any())
                                                    {
                                                        points.Keys.ToList().ForEach(tag =>
                                                        {
                                                            // 监视项目
                                                            if (monitor.Monitor.Contains(tag) || monitor.Monitor.Contains($"{item.DB}:{tag}") || monitor.Monitor.Contains($"{item.Name}:{tag}"))
                                                            {
                                                                changed.Add(tag, points[tag]);
                                                            }
                                                        });
                                                    }
                                                    else
                                                    {
                                                        changed = points;
                                                    }
                                                }
                                                else
                                                {
                                                    changed = points;
                                                }

                                                // 不一致的场合
                                                if (changed.Any())
                                                {
                                                    _ = Task.Run(() =>
                                                    {
                                                        try
                                                        {
                                                            ((IPlcValueChanged)workUnit).OnPlcValueChanged(this, key, db, changed);
                                                        }
                                                        catch (Exception ex)
                                                        {
                                                            Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                                                            State = "异常";

                                                            // 异常发给作业单元
                                                            if (WorkUnit != null)
                                                            {
                                                                WorkUnit.State = State;
                                                            }
                                                            // 异常发给产线
                                                            if (Line != null)
                                                            {
                                                                Line.State = State;
                                                            }
                                                        }
                                                    }).ConfigureAwait(false);
                                                }
                                            }
                                        });
                                    }
                                    // 作业单元组件
                                    else
                                    {
                                        // 通知作业单元PLC值发生变更
                                        if (WorkUnit is IPlcValueChanged && WorkUnit.IsActived)
                                        {
                                            // 反序列化对象
                                            //db.FromBytes(bytes);

                                            if (Values.TryGetValue(key, out object? source))
                                            {
                                                // 更新PLC读取对象
                                                Values[key] = db;
                                            }
                                            else
                                            {
                                                Values.TryAdd(key, db);
                                            }

                                            // < 属性, (变更前, 变更后) >
                                            (_, Dictionary<string, IChangedValue> points) = CompareValue(db, source, true, Monitor, key);
                                            Dictionary<string, IChangedValue> changed = new Dictionary<string, IChangedValue>();

                                            // 监视作业单元
                                            if (WorkUnit is IMonitor)
                                            {
                                                IMonitor monitor = (IMonitor)WorkUnit;

                                                // 监视点位
                                                if (monitor.Monitor != null && monitor.Monitor.Any())
                                                {
                                                    points.Keys.ToList().ForEach(tag =>
                                                    {
                                                        // 监视项目
                                                        if (monitor.Monitor.Contains(tag) || monitor.Monitor.Contains($"{item.DB}:{tag}") || monitor.Monitor.Contains($"{item.Name}:{tag}"))
                                                        {
                                                            changed.Add(tag, points[tag]);
                                                        }
                                                    });
                                                }
                                                else
                                                {
                                                    changed = points;
                                                }
                                            }
                                            else
                                            {
                                                changed = points;
                                            }

                                            // 不一致的场合
                                            if (changed.Any())
                                            {
                                                _ = Task.Run(() =>
                                                {
                                                    try
                                                    {
                                                        ((IPlcValueChanged)WorkUnit).OnPlcValueChanged(this, key, db, changed);
                                                    }
                                                    catch (Exception ex)
                                                    {
                                                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                                                        State = "异常";

                                                        // 异常发给作业单元
                                                        if (WorkUnit != null)
                                                        {
                                                            WorkUnit.State = State;
                                                        }
                                                        // 异常发给产线
                                                        if (Line != null)
                                                        {
                                                            Line.State = State;
                                                        }
                                                    }
                                                }).ConfigureAwait(false);
                                            }
                                        }
                                    }
                                }
                            }
                            catch (PacTagComException ex)
                            {
                                bool isSuccess = false;

                                // 判断是否需要重新连接
                                if (PLC.CheckReconnect(ex.Code))
                                {
                                    State = "#异常";

                                    // 异常发给作业单元
                                    if (WorkUnit != null)
                                    {
                                        WorkUnit.State = State;
                                    }
                                    // 异常发给产线
                                    if (Line != null)
                                    {
                                        Line.State = State;
                                    }

                                    // 重新连接PLC
                                    try
                                    {
                                        PLC.Reconnect(Terminal.Terminal);
                                    }
                                    catch
                                    {
                                        ;
                                    }
                                }

                                if (isSuccess)
                                {
                                    Log?.Warn($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");

                                    // 状态还原
                                    State = "启动";

                                    // 作业单元状态还原
                                    if (WorkUnit != null && $"{WorkUnit.State}" == "#异常")
                                    {
                                        WorkUnit.State = State;
                                    }
                                    // 产线状态还原
                                    if (Line != null && $"{Line.State}" == "#异常")
                                    {
                                        Line.State = State;
                                    }
                                }
                                else
                                {
                                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                                    State = "异常";

                                    // 异常发给作业单元
                                    if (WorkUnit != null)
                                    {
                                        WorkUnit.State = State;
                                    }
                                    // 异常发给产线
                                    if (Line != null)
                                    {
                                        Line.State = State;
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                                State = "异常";

                                // 异常发给作业单元
                                if (WorkUnit != null)
                                {
                                    WorkUnit.State = State;
                                }
                                // 异常发给产线
                                if (Line != null)
                                {
                                    Line.State = State;
                                }
                            }
                        });
                    }

                    if (IsActived && Suspending != 2)
                    {
                        // 任务启动
                        timer.Start();
                    }
                }
            }

            // 结束
            isRunning = false;
        }

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="tag">标签</param>
        /// <param name="obj">对象</param>
        /// <returns>PLC数据</returns>
        public object[] Read(string tag, object obj)
            => Terminal != null ? PLC.Read(Terminal.Terminal, tag, obj) : [];
        public async Task<object[]> ReadAsync(string tag, object obj)
            => Terminal != null ? await PLC.ReadAsync(Terminal.Terminal, tag, obj).ConfigureAwait(false) : [];
        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="tag">标签</param>
        /// <param name="type">地址类型</param>
        /// <param name="start">起始地址</param>
        /// <param name="size">长度</param>
        /// <returns></returns>
        private byte[] Read(string tag, uint type, uint start, uint size)
            => Terminal != null ? PLC.ReadAddress(Terminal.Terminal, tag, type, start, size) : [];
        public async Task<byte[]> ReadAsync(string tag, uint type, uint start, uint size)
            => Terminal != null ? await PLC.ReadAddressAsync(Terminal.Terminal, tag, type, start, size).ConfigureAwait(false) : [];

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="sourceClass">实体类</param>
        /// <param name="db">DB块</param>
        /// <param name="field">点位</param>
        /// <param name="value">值</param>
        /// <param name="index">索引</param>
        /// <exception cref="Exception">异常</exception>
        public void Write(object sourceClass, int db, string field, object value, int index = -1)
        {
            object? point = null;
            string key = $"{db}";

            if (sourceClass is string)
            {
                // 指定实体类，用实体查找点位类型，否则用DB块查找点位类型
                key = !string.IsNullOrEmpty($"{sourceClass}") ? $"{sourceClass}" : $"{db}";

                // 根据DB块查找实体类
                if (Values.Any() && Values.ContainsKey(key))
                {
                    point = Values[key];
                }
                else
                {
                    Type? getType = !string.IsNullOrEmpty($"{key}") ? Line?.Assemblies?.GetExportedType(key) : null;

                    if (getType != null)
                    {
                        // 实例化对象
                        point = Activator.CreateInstance(getType)!;
                    }
                    else
                    {
                        Models.DBBlock? dBBlock = Terminal?.DBBlock.FirstOrDefault(
                            x => string.IsNullOrEmpty(x.Name) ? $"{x.DB}" == key : x.Name == key) ??
                            Terminal?.DBBlock.FirstOrDefault(x => x.Type == key) ??
                            Terminal?.DBBlock.FirstOrDefault(x => x.DB == db);

                        string? strType = dBBlock?.Type;
                        key = string.IsNullOrEmpty(dBBlock?.Name) ? $"{dBBlock?.DB}" : $"{dBBlock?.Name}";

                        if (!string.IsNullOrEmpty(strType))
                        {
                            getType = Line?.Assemblies?.GetExportedType(strType);
                        }

                        if (getType != null)
                        {
                            // 实例化对象
                            point = Activator.CreateInstance(getType)!;
                        }
                        else
                        {
                            List<PlcPoint>? list = null;

                            if (!string.IsNullOrEmpty(strType) && !PlcPoints.TryGetValue(strType, out list))
                            {
                                // 点位信息路径是否为绝对路径
                                bool isAbsolutePath = Path.IsPathRooted(strType);

                                // 读取配置信息
                                string? json = Common.ReadJson(
                                    isAbsolutePath ? strType : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"{Line?.Body?.Directory}\\{strType}"));

                                if (!string.IsNullOrEmpty(json))
                                {
                                    // 解析返回结果
                                    list = JsonConvert.DeserializeObject<List<PlcPoint>>(json);

                                    if (list != null)
                                    {
                                        PlcPoints.TryAdd(strType, list);
                                    }
                                }
                            }

                            if (list == null)
                            {
                                throw new Exception(!string.IsNullOrEmpty($"{sourceClass}") ? "实体类型有误" : "未指定实体类型");
                            }
                            point = list.Clone<List<PlcPoint>>();
                        }
                    }
                }
            }
            else
            {
                point = sourceClass;
            }

            // 读取方式
            bool isAddress = false;
            string mode = string.Empty;

            if (Modes.ContainsKey(key))
            {
                isAddress = Modes[key].StartsWith('#');
                mode = isAddress ? Modes[key][1..] : Modes[key];
            }

            // 点位文件配置
            if (point is List<PlcPoint> points)
            {
                PlcPoint? item = points.FirstOrDefault(p => p.Name == field && !string.IsNullOrEmpty(field));

                if (item == null)
                {
                    throw new Exception($"点位 {field} 有误");
                }

                if (isAddress)
                {
                    field = item.Offset;
                }

                // 数组元素
                if (index >= 0)
                {
                    // 必须为数组类型
                    if (item.Value is Array)
                    {
                        // 获取值类型
                        Type valueType = value.GetType();
                        // 类型转换(String换Hex转换)
                        object? write = valueType.Namespace == "System" ? PLC.ChangeType($"{value}", item.Type, valueType == typeof(char) ? 0 : valueType == typeof(string) ? 1 : 2) : value;

                        if (isAddress)
                        {
                            // 写入点位值
                            byte[] bytes = write.ToBytes();
                            // 获取地址类型和偏移量
                            (uint, uint) offset = PLC.GetAddressTypeAndOffset(field);
                            WriteAddress(mode, PLC.ConvertAddress(offset.Item1, PLC.ConvertAddressSizeByAddressType(offset.Item1, offset.Item2) + PLC.ConvertAddressSizeByAddressType(offset.Item1, (uint)(bytes.Length * index))), bytes);
                        }
                        else
                        {
                            // 写入点位值
                            Write($"{(!string.IsNullOrEmpty(mode) ? $"{mode}." : string.Empty)}{field}[{index}]", write);
                        }
                    }
                }
                else
                {
                    // 获取值类型
                    Type valueType = value.GetType();

                    // 补充数组
                    if (item.Length > 0 && item.Type != "STRING")
                    {
                        int length = item.Length ?? 0;

                        if (valueType.Namespace == "System")
                        {
                            if (value is string str)
                            {
                                // Char
                                if (item.Type == "CHAR")
                                {
                                    value = str.PadRight(length, ' ');
                                }
                                // Word、DWord、LWord
                                else if (item.Type == "WORD" || item.Type == "DWORD" || item.Type == "LWORD")
                                {
                                    string defaultValue = "0";
                                    char separator = '-';
                                    List<string> parts = str.Split(separator).ToList();
                                    if (parts.Count < length)
                                    {
                                        parts.AddRange(Enumerable.Repeat(defaultValue, length - parts.Count).Take(length - parts.Count));
                                        value = string.Join(separator, parts);
                                    }
                                }
                                // Date、DateTime
                                else if (item.Type == "DATE" || item.Type == "DATETIME")
                                {
                                    string defaultValue = "0001-01-01";
                                    char separator = ',';
                                    List<string> parts = str.Split(separator).ToList();
                                    if (parts.Count < length)
                                    {
                                        parts.AddRange(Enumerable.Repeat(defaultValue, length - parts.Count).Take(length - parts.Count));
                                        value = string.Join(separator, parts);
                                    }
                                }
                                else
                                {
                                    string defaultValue = "0";
                                    char separator = ',';
                                    List<string> parts = str.Split(separator).ToList();
                                    if (parts.Count < length)
                                    {
                                        parts.AddRange(Enumerable.Repeat(defaultValue, length - parts.Count).Take(length - parts.Count));
                                        value = string.Join(separator, parts);
                                    }
                                }
                            }
                            else if (value is string[] strs)
                            {
                                if (strs.Length < length)
                                {
                                    // Word、DWord、LWord
                                    if (item.Type == "WORD" || item.Type == "DWORD" || item.Type == "LWORD")
                                    {
                                        string defaultValue = "0";
                                        char separator = '-';
                                        List<string> parts = strs.ToList();
                                        parts.AddRange(Enumerable.Repeat(defaultValue, length - parts.Count).Take(length - parts.Count));
                                        value = string.Join(separator, parts);
                                    }
                                    // Date、DateTime
                                    else if (item.Type == "DATE" || item.Type == "DATETIME")
                                    {
                                        string defaultValue = "0001-01-01";
                                        char separator = ',';
                                        List<string> parts = strs.ToList();
                                        parts.AddRange(Enumerable.Repeat(defaultValue, length - parts.Count).Take(length - parts.Count));
                                        value = string.Join(separator, parts);
                                    }
                                    else
                                    {
                                        string defaultValue = "0";
                                        List<string> parts = strs.ToList();
                                        parts.AddRange(Enumerable.Repeat(defaultValue, length - parts.Count).Take(length - parts.Count));
                                        value = string.Join(",", parts);
                                    }
                                }
                            }
                            else
                            {
                                Array source = (Array)value;
                                if (source.Length < length)
                                {
                                    Array target = (Array)Activator.CreateInstance(valueType, length)!;
                                    Array.Copy(source, target, source.Length);
                                    if (valueType.GetElementType() == typeof(string))
                                    {
                                        for (int i = source.Length; i < length; i++)
                                        {
                                            target.SetValue(string.Empty, i);
                                        }
                                    }
                                    value = target;
                                }
                            }
                        }
                        else if (valueType.Namespace == "InovanceHelper")
                        {
                            Array source = (Array)value;
                            if (source.Length < length)
                            {
                                Array target = (Array)Activator.CreateInstance(valueType, length)!;
                                Array.Copy(source, target, source.Length);

                                for (int i = source.Length; i < length; i++)
                                {
                                    target.SetValue(Activator.CreateInstance(valueType.GetElementType()!), i);
                                }
                                value = target;
                            }
                        }
                    }

                    // 写入点位值
                    if (isAddress)
                    {
                        // 写入点位值
                        WriteAddress(mode, field, (valueType.Namespace == "System" ? value.ChangeType(item)! : value).ToBytes());
                    }
                    else
                    {
                        // 写入点位值
                        Write($"{(!string.IsNullOrEmpty(mode) ? $"{mode}." : string.Empty)}{field}", valueType.Namespace == "System" ? value.ChangeType(item)! : value);
                    }
                }
            }
            else
            {
                // 获取类型
                Type type = point.GetType();

                // 获取属性
                PropertyInfo? property = type.GetProperty(field);

                // 未获取到的场合
                if (property == null)
                {
                    // 根据特性获取
                    property = type.GetProperties().Where(x => (x.GetCustomAttribute(typeof(JsonPropertyNameAttribute)) as JsonPropertyNameAttribute)?.Name == field).FirstOrDefault();
                }

                // 未获取到的场合
                if (property == null)
                {
                    throw new Exception($"点位 {field} 有误");
                }

                if (isAddress)
                {
                    // 获取偏移量特性
                    Attribute attirbute = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == "PlcOffsetAttribute")!;
                    // 获取属性类型
                    Type typeAttribute = attirbute.GetType();
                    // 获取偏移量值
                    PropertyInfo propertyInfo = attirbute.GetType().GetProperty("Offset")!;
                    object? offset = propertyInfo.GetValue(attirbute);

                    if (string.IsNullOrEmpty($"{offset}"))
                    {
                        throw new Exception($"点位 {field} 偏移量未设定");
                    }

                    field = $"{offset}";
                }

                // 获取值类型
                Type valueType = value.GetType();

                // 数组元素
                if (index >= 0)
                {
                    // 必须为数组类型
                    if (property.PropertyType.IsArray)
                    {
                        // 类型转换
                        object? write = valueType.Namespace == "System" ? PLC.ChangeType($"{value}", property.ConvertType(), valueType == typeof(char) ? 0 : valueType == typeof(string) ? 1 : 2) : value;

                        // 写入点位值
                        if (isAddress)
                        {
                            // 写入点位值
                            byte[] bytes = write.ToBytes();
                            // 获取地址类型和偏移量
                            (uint, uint) offset = PLC.GetAddressTypeAndOffset(field);
                            WriteAddress(mode, PLC.ConvertAddress(offset.Item1, PLC.ConvertAddressSizeByAddressType(offset.Item1, offset.Item2) + PLC.ConvertAddressSizeByAddressType(offset.Item1, (uint)(bytes.Length * index))), bytes);
                        }
                        else
                        {
                            // 写入点位值
                            Write($"{(!string.IsNullOrEmpty(mode) ? $"{mode}." : string.Empty)}{field}[{index}]", write);
                        }
                    }
                    else
                    {
                        throw new Exception($"点位 {field} 不是数组类型");
                    }
                }
                // 非数组元素
                else
                {
                    // 补充数组
                    if (property.PropertyType.IsArray)
                    {
                        Array array = (Array)property.GetValue(point)!;
                        int length = array.Length;

                        if (value is string str)
                        {
                            // Char
                            if (property.PropertyType == typeof(char[]) ||
                                property.PropertyType.Name == "CHAR[]" ||
                                property.PropertyType == typeof(byte[]) && property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "CharAttribute")?.AttributeType != null)
                            {
                                value = str.PadRight(length, ' ');
                            }
                            // Word、DWord、LWord
                            else if (property.PropertyType.Name == "WORD[]" ||
                                     property.PropertyType.Name == "DWORD[]" ||
                                     property.PropertyType.Name == "LWORD[]" ||
                                     property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "WordAttribute")?.AttributeType != null)
                            {
                                string defaultValue = "0";
                                char separator = '-';
                                List<string> parts = str.Split(separator).ToList();
                                if (parts.Count < length)
                                {
                                    parts.AddRange(Enumerable.Repeat(defaultValue, length - parts.Count).Take(length - parts.Count));
                                    value = string.Join(separator, parts);
                                }

                            }
                            // Date、DateTime
                            else if (property.PropertyType.Name == "DATE[]" || property.PropertyType.Name == "DATETIME[]")
                            {
                                string defaultValue = "0001-01-01";
                                char separator = ',';
                                List<string> parts = str.Split(separator).ToList();
                                if (parts.Count < length)
                                {
                                    parts.AddRange(Enumerable.Repeat(defaultValue, length - parts.Count).Take(length - parts.Count));
                                    value = string.Join(separator, parts);
                                }
                            }
                            else
                            {
                                string defaultValue = "0";
                                char separator = ',';
                                List<string> parts = str.Split(separator).ToList();
                                if (parts.Count < length)
                                {
                                    parts.AddRange(Enumerable.Repeat(defaultValue, length - parts.Count).Take(length - parts.Count));
                                    value = string.Join(separator, parts);
                                }
                            }
                        }
                        else if (value is string[] strs)
                        {
                            if (strs.Length < length)
                            {
                                // Word、DWord、LWord
                                if (property.PropertyType.Name == "WORD[]" ||
                                         property.PropertyType.Name == "DWORD[]" ||
                                         property.PropertyType.Name == "LWORD[]" ||
                                         property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "WordAttribute")?.AttributeType != null)
                                {
                                    string defaultValue = "0";
                                    char separator = '-';
                                    List<string> parts = strs.ToList();
                                    parts.AddRange(Enumerable.Repeat(defaultValue, length - parts.Count).Take(length - parts.Count));
                                    value = string.Join(separator, parts);
                                }
                                // Date、DateTime
                                else if (property.PropertyType.Name == "DATE[]" || property.PropertyType.Name == "DATETIME[]")
                                {
                                    string defaultValue = "0001-01-01";
                                    char separator = ',';
                                    List<string> parts = strs.ToList();
                                    parts.AddRange(Enumerable.Repeat(defaultValue, length - parts.Count).Take(length - parts.Count));
                                    value = string.Join(separator, parts);
                                }
                                else
                                {
                                    string defaultValue = "0";
                                    List<string> parts = strs.ToList();
                                    parts.AddRange(Enumerable.Repeat(defaultValue, length - parts.Count).Take(length - parts.Count));
                                    value = string.Join(",", parts);
                                }
                            }
                        }
                        else if (valueType.Namespace == "System")
                        {
                            Array source = (Array)value;
                            if (source.Length < length)
                            {
                                Array target = (Array)Activator.CreateInstance(valueType, length)!;
                                Array.Copy(source, target, source.Length);
                                if (valueType.GetElementType() == typeof(string))
                                {
                                    for (int i = source.Length; i < length; i++)
                                    {
                                        target.SetValue(string.Empty, i);
                                    }
                                }
                                value = target;
                            }
                        }
                        else if (valueType.Namespace == "InovanceHelper")
                        {
                            Array source = (Array)value;
                            if (source.Length < length)
                            {
                                Array target = (Array)Activator.CreateInstance(valueType, length)!;
                                Array.Copy(source, target, source.Length);

                                for (int i = source.Length; i < length; i++)
                                {
                                    target.SetValue(Activator.CreateInstance(valueType.GetElementType()!), i);
                                }
                                value = target;
                            }
                        }
                    }

                    // 写入点位值
                    if (isAddress)
                    {
                        // 获取地址类型和偏移量
                        (uint, uint) offset = PLC.GetAddressTypeAndOffset(field);
                        // 写入点位值
                        WriteAddress(mode, field, (valueType.Namespace == "System" ? value.ChangeType(property)! : value).ToBytes());
                    }
                    else
                    {
                        // 写入点位值
                        Write($"{(!string.IsNullOrEmpty(mode) ? $"{mode}." : string.Empty)}{field}", valueType.Namespace == "System" ? value.ChangeType(property)! : value);
                    }
                }
            }
        }
        public async Task WriteAsync(object sourceClass, int db, string field, object value, int index = -1)
            => await Task.Run(() => Write(sourceClass, db, field, value, index)).ConfigureAwait(false);

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="tag">标签</param>
        /// <param name="content">写入内容</param>
        public void Write(string tag, object content)
        {
            if (Terminal != null)
            {
                PLC.Write(Terminal.Terminal, tag, content);
            }
        }
        public async Task WriteAsync(string tag, object content)
        {
            if (Terminal != null)
            {
                await PLC.WriteAsync(Terminal.Terminal, tag, content).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="tag">标签</param>
        /// <param name="start">起始地址</param>
        /// <param name="value">写入内容</param>
        public void WriteAddress(string tag, string start, byte[] value)
        {
            if (Terminal != null)
            {
                PLC.WriteAddress(Terminal.Terminal, tag, start, value);
            }
        }
        public async Task WriteAddressAsync(string tag, string start, byte[] value)
        {
            if (Terminal != null)
            {
                await PLC.WriteAddressAsync(Terminal.Terminal, tag, start, value).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// 获取点位值
        /// </summary>
        /// <param name="point">点位</param>
        /// <param name="tag">标签</param>
        /// <returns>点位值</returns>
        public object? GetValue(object point, string tag)
        {
            object? result = null;

            if (point is List<PlcPoint> points)
            {
                PlcPoint? obj = points.FirstOrDefault(p => p.Name == tag && !string.IsNullOrEmpty(tag));
                if (obj != null)
                {
                    result = obj.Type is "BOOL" or "BOOL[]" ? obj.Value?.ChangeType<bool>() :
                             obj.Type is "BYTE" or "BYTE[]" ? obj.Value?.ChangeType<byte>() :
                             obj.Type is "SINT" or "SINT[]" ? obj.Value?.ChangeType<sbyte>() :
                             obj.Type is "USINT" or "USINT[]" ? obj.Value?.ChangeType<byte>() :
                             obj.Type is "CHAR" or "CHAR[]" ? obj.Value?.ChangeType<char>() :
                             obj.Type is "INT" or "INT[]" ? obj.Value?.ChangeType<short>() :
                             obj.Type is "DINT" or "DINT[]" ? obj.Value?.ChangeType<int>() :
                             obj.Type is "LINT" or "LINT[]" ? obj.Value?.ChangeType<long>() :
                             obj.Type is "UINT" or "UINT[]" ? obj.Value?.ChangeType<ushort>() :
                             obj.Type is "UDINT" or "UDINT[]" ? obj.Value?.ChangeType<uint>() :
                             obj.Type is "ULINT" or "ULINT[]" ? obj.Value?.ChangeType<ulong>() :
                             obj.Type is "REAL" or "REAL[]" ? obj.Value?.ChangeType<float>() :
                             obj.Type is "LREAL" or "LREAL[]" ? obj.Value?.ChangeType<double>() :
                             obj.Type is "WORD" or "WORD[]" ? obj.Value?.ChangeType<ushort>() :
                             obj.Type is "DWORD" or "DWORD[]" ? obj.Value?.ChangeType<uint>() :
                             obj.Type is "LWORD" or "LWORD[]" ? obj.Value?.ChangeType<ulong>() :
                             obj.Value?.ChangeType<string>();
                }
            }
            else
            {
                // 获取类型
                Type type = point.GetType();
                // 获取属性
                PropertyInfo? property = type.GetProperty(tag);

                // 未获取到值的场合
                if (property == null)
                {
                    // 根据特性获取
                    property = type.GetProperties().Where(x => (x.GetCustomAttribute(typeof(JsonPropertyNameAttribute)) as JsonPropertyNameAttribute)?.Name == tag).FirstOrDefault();
                }
                // 获取到值的场合
                if (property != null)
                {
                    object? obj = property.GetValue(point);
                    if (obj != null)
                    {
                        // 基本类型
                        if (property.PropertyType.Namespace == "System")
                        {
                            result = obj;
                        }
                        // Inovance类型
                        else
                        {
                            result = property.PropertyType.Name is "BOOL" or "BOOL[]" ? obj.ChangeType(property)!.ChangeType<bool>() :
                                     property.PropertyType.Name is "BYTE" or "BYTE[]" ? obj.ChangeType(property)!.ChangeType<byte>() :
                                     property.PropertyType.Name is "SINT" or "SINT[]" ? obj.ChangeType(property)!.ChangeType<sbyte>() :
                                     property.PropertyType.Name is "USINT" or "USINT[]" ? obj.ChangeType(property)!.ChangeType<byte>() :
                                     property.PropertyType.Name is "CHAR" or "CHAR[]" ? obj.ChangeType(property)!.ChangeType<char>() :
                                     property.PropertyType.Name is "INT" or "INT[]" ? obj.ChangeType(property)!.ChangeType<short>() :
                                     property.PropertyType.Name is "DINT" or "DINT[]" ? obj.ChangeType(property)!.ChangeType<int>() :
                                     property.PropertyType.Name is "LINT" or "LINT[]" ? obj.ChangeType(property)!.ChangeType<long>() :
                                     property.PropertyType.Name is "UINT" or "UINT[]" ? obj.ChangeType(property)!.ChangeType<ushort>() :
                                     property.PropertyType.Name is "UDINT" or "UDINT[]" ? obj.ChangeType(property)!.ChangeType<uint>() :
                                     property.PropertyType.Name is "ULINT" or "ULINT[]" ? obj.ChangeType(property)!.ChangeType<ulong>() :
                                     property.PropertyType.Name is "REAL" or "REAL[]" ? obj.ChangeType(property)!.ChangeType<float>() :
                                     property.PropertyType.Name is "LREAL" or "LREAL[]" ? obj.ChangeType(property)!.ChangeType<double>() :
                                     property.PropertyType.Name is "WORD" or "WORD[]" ? obj.ChangeType(property)!.ChangeType<ushort>() :
                                     property.PropertyType.Name is "DWORD" or "DWORD[]" ? obj.ChangeType(property)!.ChangeType<uint>() :
                                     property.PropertyType.Name is "LWORD" or "LWORD[]" ? obj.ChangeType(property)!.ChangeType<ulong>() :
                                     obj.ChangeType(property)!.ChangeType<string>();
                        }
                    }
                }
            }

            // 获取值返回
            return result;
        }

        /// <summary>
        /// 获取点位值
        /// </summary>
        /// <typeparam name="T">泛型</typeparam>
        /// <param name="point">点位</param>
        /// <param name="tag">标签</param>
        /// <returns>点位值</returns>
        public T? GetObject<T>(object point, string tag) where T : class
        {
            T? result;

            if (point is List<PlcPoint> points)
            {
                PlcPoint? obj = points.FirstOrDefault(p => p.Name == tag && !string.IsNullOrEmpty(tag));

                if (obj?.Type == "BYTE" && typeof(T) == typeof(USINT))
                {
                    object usint = new USINT { Value = ((BYTE)obj.Value!).Value };
                    result = (T?)usint;
                }
                else if (obj?.Type == "CHAR" && obj.Value is Array && typeof(T) == typeof(string))
                {
                    object str = string.Concat((char[])obj.Value?.ChangeType<char>()!).TrimEnd();
                    result = (T?)str;
                }
                else if (obj?.Type == "CHAR" && obj.Value is Array array && typeof(T) == typeof(STRING))
                {
                    object str = new STRING
                    {
                        Size = array.Length,
                        String = string.Concat((char[])obj.Value?.ChangeType<char>()!).TrimEnd()
                    };
                    result = (T?)str;
                }
                else
                {
                    result = (T?)obj?.Value;
                }
            }
            else
            {
                // 获取类型
                Type type = point.GetType();
                // 获取属性
                PropertyInfo? property = type.GetProperty(tag);

                // 未获取到值的场合
                if (property == null)
                {
                    // 根据特性获取
                    property = type.GetProperties().Where(x => (x.GetCustomAttribute(typeof(JsonPropertyNameAttribute)) as JsonPropertyNameAttribute)?.Name == tag).FirstOrDefault();
                }

                // 获取对象
                object? obj = GetValue(point, tag);

                // Array of Char to STRING
                if (obj is char[] && typeof(T) == typeof(STRING))
                {
                    obj = new STRING
                    {
                        Size = ((char[])obj).Length,
                        String = string.Concat((char[])obj).TrimEnd()
                    };
                    result = (T?)obj;
                }
                // Array of Char to string
                else if (obj is char[] && typeof(T) == typeof(string))
                {
                    obj = string.Concat((char[])obj).TrimEnd();
                    result = (T?)obj;
                }
                // Array of Char to STRING
                else if (obj is byte[] && typeof(T) == typeof(STRING) && property?.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "CharAttribute")?.AttributeType != null)
                {
                    obj = new STRING
                    {
                        Size = ((byte[])obj).Length,
                        String = string.Concat(((byte[])obj).Select(c => (char)c)).TrimEnd()
                    };
                    result = (T?)obj;
                }
                // Array of Char to string
                else if (obj is byte[] && typeof(T) == typeof(string) && property?.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "CharAttribute")?.AttributeType != null)
                {
                    obj = string.Concat(((byte[])obj).Select(c => (char)c)).TrimEnd();
                    result = (T?)obj;
                }
                // Others
                else
                {
                    result = property != null ?
                             typeof(T).Namespace == "System" && property.PropertyType.Namespace == "System" ? (T?)obj : (T?)property.GetValue(point)?.ChangeType(property) :
                             null;
                }
            }

            // 获取值返回
            return result;
        }

        /// <summary>
        /// 比较对象属性值是否一致
        /// </summary>
        /// <param name="source">比较源</param>
        /// <param name="target">比较目标</param>
        /// <param name="isDetail">是否详细比较</param>
        /// <param name="monitor">监视标签</param>
        /// <param name="key">键</param>
        /// <returns>(是否一致, <属性, (变更前, 变更后)>)</returns>
        public (bool, Dictionary<string, IChangedValue>) CompareValue(object target, object? source, bool isDetail = false, List<string>? monitor = null, string? key = null)
        {
            // 返回值
            bool isConsistent = false;
            Dictionary<string, IChangedValue> dict = new Dictionary<string, IChangedValue>();

            if (source != null)
            {
                Type typeSource = source.GetType();

                // 判断类型是否一致
                if (typeSource == target.GetType())
                {
                    // 点位文件配置
                    if (target is List<PlcPoint> targetPoints)
                    {
                        List<PlcPoint> sourcePoints = (List<PlcPoint>)source;

                        for (int i = 0; i < targetPoints.Count; i++)
                        {
                            PlcPoint point = targetPoints[i];

                            if (string.IsNullOrEmpty(point.Name))
                            {
                                continue;
                            }

                            // 只监视指定标签
                            if (monitor != null && monitor.Any())
                            {
                                // {tag}
                                // {db}:{tag}
                                if (!monitor.Contains(point.Name) && !monitor.Contains($"{key}:{point.Name}"))
                                {
                                    continue;
                                }
                            }

                            // 点位值
                            object? valueSource = sourcePoints[i].Value;
                            object valueTarget = point.Value!;

                            // 属性值不一致时
                            if (!Unities.Equals(valueTarget, valueSource))
                            {
                                // 设置属性值
                                dict.Add(point.Name, new ChangedValue(valueSource?.ToString(-1), valueTarget.ToString(-1)));
                                if (!isDetail) break;
                            }
                        }
                    }
                    else
                    {
                        // 获取属性
                        PropertyInfo[] propertyInfo = typeSource.GetProperties();

                        foreach (PropertyInfo property in propertyInfo)
                        {
                            // 获取特性
                            JsonPropertyNameAttribute? attribute = property.GetCustomAttribute(typeof(JsonPropertyNameAttribute)) as JsonPropertyNameAttribute;

                            // 只监视指定标签
                            if (monitor != null && monitor.Any())
                            {
                                // {tag}
                                // {key}:{tag}
                                if (!monitor.Contains(property.Name) && !monitor.Contains($"{key}:{property.Name}") &&
                                    (attribute == null || (!monitor.Contains(attribute.Name)) && !monitor.Contains($"{key}:{attribute.Name}")))
                                {
                                    continue;
                                }
                            }

                            // 获取属性值
                            object valueSource = property.GetValue(source)!.ChangeType(property)!;
                            object valueTarget = property.GetValue(target)!.ChangeType(property)!;

                            // 属性值不一致时
                            if (!Unities.Equals(valueTarget, valueSource))
                            {
                                // 变更值
                                ChangedValue changedValue = new ChangedValue(valueSource.ToString(-1), valueTarget.ToString(-1));
                                // 追加属性
                                dict.Add(property.Name, changedValue);
                                // 追加特性
                                if (attribute != null && attribute.Name != property.Name)
                                {
                                    dict.Add(attribute.Name, changedValue);
                                }
                            }

                            if (!isDetail) break;
                        }
                    }

                    // 是否一致
                    isConsistent = !dict.Any();
                }
            }
            // 点位文件配置
            else if (target is List<PlcPoint> points)
            {
                foreach (PlcPoint point in points)
                {
                    if (string.IsNullOrEmpty(point.Name))
                    {
                        continue;
                    }

                    // 只监视指定标签
                    if (monitor != null && monitor.Any())
                    {
                        // {tag}
                        // {db}:{tag}
                        if (!monitor.Contains(point.Name) && !monitor.Contains($"{key}:{point.Name}"))
                        {
                            continue;
                        }
                    }

                    // 设置属性值
                    dict.Add(point.Name, new ChangedValue(null, point.Value!.ToString(-1)));

                    if (!isDetail) break;
                }
            }
            else
            {
                // 获取属性
                PropertyInfo[] propertyInfo = target.GetType().GetProperties();

                foreach (PropertyInfo property in propertyInfo)
                {
                    // 获取特性
                    JsonPropertyNameAttribute? attribute = property.GetCustomAttribute(typeof(JsonPropertyNameAttribute)) as JsonPropertyNameAttribute;

                    // 只监视指定标签
                    if (monitor != null && monitor.Any())
                    {
                        // {tag}
                        // {key}:{tag}
                        if (!monitor.Contains(property.Name) && !monitor.Contains($"{key}:{property.Name}") &&
                            (attribute == null || (!monitor.Contains(attribute.Name)) && !monitor.Contains($"{key}:{attribute.Name}")))
                        {
                            continue;
                        }
                    }

                    // 变更值
                    ChangedValue changedValue = new ChangedValue(null, property.GetValue(target)!.ChangeType(property)!.ToString(-1));

                    // 设置属性值
                    dict.Add(property.Name, changedValue);
                    // 设置特性值
                    if (attribute != null && attribute.Name != property.Name)
                    {
                        dict.Add(attribute.Name, changedValue);
                    }

                    if (!isDetail) break;
                }
                // 是否一致
                isConsistent = !dict.Any();
            }

            return (isConsistent, dict);
        }
    }
}
