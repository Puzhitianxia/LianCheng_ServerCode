using CoreLibrary.Class;
using CoreLibrary.Interface;
using CoreLibrary.Models;
using log4net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using S7Helper;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json.Serialization;
using System.Timers;
using PLC = S7Helper.S7;

namespace CoreLibrary.Component
{
    /// <summary>
    /// PLC API连接组件
    /// </summary>
    public class PlcComponent : HttpComponent, IMonitor
    {
        /// <summary>
        /// Request URL
        /// </summary>
        public new string? Url
        {
            get
            {
                string? url = base.Url;
                if (string.IsNullOrEmpty(base.Url))
                {
                    url = Common.PlcUrl;
                }

                return url;
            }
            set => base.Url = value;
        }

        /// <summary>
        /// 设备信息
        /// </summary>
        public CoreLibrary.Models.TerminalInformation? Terminal { get; set; }
        private object lockTerminal { get; set; } = new object();

        /// <summary>
        /// PLC读取值
        /// </summary>
        public ConcurrentDictionary<string, object> Values { get; set; } = new ConcurrentDictionary<string, object>();
        private ConcurrentDictionary<string, string> values { get; set; } = new ConcurrentDictionary<string, string>();

        /// <summary>
        ///  PLC点位集<文件名, 配置信息>
        /// </summary>
        public ConcurrentDictionary<string, List<PlcPoint>> PlcPoints { get; set; } = new ConcurrentDictionary<string, List<PlcPoint>>();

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
        public PlcComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public PlcComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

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
                            Terminal = JsonConvert.DeserializeObject<CoreLibrary.Models.TerminalInformation>($"{setting.Body!.Value}");
                        }
                    }

                    // 时钟频率
                    setting = GetComponentSetting("Interval");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Interval = int.Parse(setting.Body!.Value);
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

            // 必须指定Url
            if (!string.IsNullOrEmpty(Url))
            {
                base.Start();
            }
            else
            {
                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 未指定请求地址");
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

            if (IsActived && Terminal != null)
            {
                // 初始化PLC(防止多个并发执行时，没有连接PLC)
                var body = new
                {
                    Terminal.Terminal,
                    Terminal.Ip,
                    Port = Terminal.Port <= 0 ? 102 : Terminal.Port,
                };

                if (!string.IsNullOrEmpty(Url))
                {
                    // 请求PLC初始化
                    JObject? initial = Request(HttpMethod.Put, $"{Url}/plc/Initial", new List<object>() { body });

                    if (!IsOK(initial))
                    {
                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 初始化PLC失败: {initial?.GetValue("Message", StringComparison.OrdinalIgnoreCase)}");
                        base.Stop();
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
                    else
                    {
                        // 任务事件
                        timer.Elapsed += Timer_Elapsed;

                        // 启动任务
                        timer.Start();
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
                // 停止任务
                timer.Stop();

                // 清除任务事件
                timer.Elapsed -= Timer_Elapsed;
            }

            // 初始化PLC读取值
            Values = new ConcurrentDictionary<string, object>();
            values = new ConcurrentDictionary<string, string>();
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
                // 判断产线下所有关联组件都启动后，读取Plc Api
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

                                // 是否一致
                                bool isConsistent;
                                string context;
                                string key = string.IsNullOrEmpty(item.Name) ? $"{item.DB}" : item.Name;

                                // 读取 PLC
                                JObject? record;
                                if (IsShowReadTimeSpan && ReadStopwatch != null)
                                {
                                    ReadStopwatch.Restart();
                                    record = Read(item);
                                    ReadStopwatch.Stop();
                                    Log?.Debug($"Read Consuming: {ReadStopwatch.Elapsed.TotalMilliseconds} ms");
                                }
                                else
                                {
                                    record = Read(item);
                                }

                                if (record != null)
                                {
                                    context = record.GetValue($"{Terminal.Terminal}")?.ToObject<JObject>()?.GetValue($"{item.Type}")?.ToString()!;

                                    if (values.TryGetValue(key, out string? value))
                                    {
                                        // 与前回值比较
                                        isConsistent = context == value;

                                        if (!isConsistent)
                                        {
                                            // 更新PLC读取值
                                            values[key] = context;
                                        }
                                    }
                                    else
                                    {
                                        // 追加PLC读取值
                                        values.TryAdd(key, context);
                                        isConsistent = false;
                                    }
                                }
                                else
                                {
                                    //continue;
                                    return;
                                }

                                // 不一致的场合
                                if (!isConsistent)
                                {
                                    // 公共组件
                                    if (WorkUnits.Any())
                                    {
                                        // 反序列化
                                        db.FromBytes(Convert.FromBase64String(context));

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
                                            // 反序列化
                                            db.FromBytes(Convert.FromBase64String(context));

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
                }

                if (IsActived && Suspending != 2)
                {
                    // 任务启动
                    timer.Start();
                }
            }

            // 结束
            isRunning = false;
        }

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="db">DB块</param>
        /// <returns>请求结果</returns>
        public JObject? Read(CoreLibrary.Models.DBBlock db)
        {
            JObject? read = null;

            if (Terminal != null)
            {
                // 请求内容
                object body = new
                {
                    Terminal.Terminal,
                    Terminal.Ip,
                    Port = Terminal.Port <= 0 ? 102 : Terminal.Port,
                    db.Area,
                    Db = db.DB,
                    Module = Path.GetFileName(db.Type)
                };

                // 请求读取PLC
                read = Request(HttpMethod.Post, $"{Url}/plc/Read?isRecord=True&isCompress=True", new List<object>() { body });

                if (IsOK(read))
                {
                    read = read!.GetValue($"Record", StringComparison.OrdinalIgnoreCase)?.ToObject<JObject>();
                }
                else
                {
                    // 状态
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

            return read;
        }

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="db">DB块</param>
        /// <param name="module">模块</param>
        /// <param name="point">点位信息<偏移量, 值></param>
        /// <returns>请求结果</returns>
        public JObject? Write(int db, string module, IList<PointBody> point)
            => Write(S7.Net.DataType.DataBlock, db, module, point);
        public async Task<JObject?> WriteAsync(int db, string module, IList<PointBody> point)
            => await WriteAsync(S7.Net.DataType.DataBlock, db, module, point).ConfigureAwait(false);

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="area">存储区域</param>
        /// <param name="db">DB块</param>
        /// <param name="module">模块</param>
        /// <param name="point">点位信息<偏移量, 值></param>
        /// <returns>请求结果</returns>
        public JObject? Write(S7.Net.DataType area, int db, string module, IList<PointBody> point)
        {
            JObject? write = null;

            if (Terminal != null)
            {
                // 请求内容
                var body = new
                {
                    // 设备信息
                    Terminal = new
                    {
                        Terminal.Terminal,
                        Terminal.Ip,
                        Port = Terminal.Port <= 0 ? 102 : Terminal.Port,
                        Area = area.ToString(),
                        Db = db,
                        Module = module
                    },
                    // 点位信息
                    Point = point
                };

                // 请求写入PLC
                write = Request(HttpMethod.Post, $"{Url}/plc/Write", new List<object>() { body });

                if (!IsOK(write))
                {
                    if (write != null)
                    {
                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] PLC写入异常: {write?.ConvertJosn()}");
                    }

                    // 状态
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

            return write;
        }
        public async Task<JObject?> WriteAsync(S7.Net.DataType area, int db, string module, IList<PointBody> point)
            => await Task.Run(() => Write(area, db, module, point)).ConfigureAwait(false);

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="sourceClass">实体类</param>
        /// <param name="db">DB块</param>
        /// <param name="body">点位信息<点位, 值, 索引></param>
        /// <exception cref="Exception">异常</exception>
        public void Write(object sourceClass, int db, IList<(string, object, int)> body)
            => Write(sourceClass, S7.Net.DataType.DataBlock, db, body);
        public async Task WriteAsync(object sourceClass, int db, IList<(string, object, int)> body)
            => await WriteAsync(sourceClass, S7.Net.DataType.DataBlock, db, body).ConfigureAwait(false);

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="sourceClass">实体类</param>
        /// <param name="area">存储区域</param>
        /// <param name="db">DB块</param>
        /// <param name="body">点位信息<点位, 值, 索引></param>
        /// <exception cref="Exception">异常</exception>
        public void Write(object sourceClass, S7.Net.DataType area, int db, IList<(string, object, int)> body)
        {
            object? obj = null;
            string module;

            if (sourceClass is string)
            {
                // 指定实体类，用实体查找点位类型，否则用DB块查找点位类型
                string key = !string.IsNullOrEmpty($"{sourceClass}") ? $"{sourceClass}" : $"{db}";

                // 根据DB块查找实体类
                if (Values.Any() && Values.ContainsKey(key))
                {
                    obj = Values[key];
                    module = $"{Terminal?.DBBlock.FirstOrDefault(x => string.IsNullOrEmpty(x.Name) ? $"{x.DB}" == key : x.Name == key)?.Type}";
                }
                else
                {
                    Type? getType = !string.IsNullOrEmpty($"{sourceClass}") ? Line?.Assemblies?.GetExportedType(key) : null;

                    if (getType != null)
                    {
                        // 实例化对象
                        obj = Activator.CreateInstance(getType)!;
                        module = getType.Name;
                    }
                    else
                    {
                        string? strType = Terminal?.DBBlock.FirstOrDefault(
                            x => string.IsNullOrEmpty(x.Name) ? $"{x.DB}" == key : x.Name == key)?.Type ??
                            Terminal?.DBBlock.FirstOrDefault(x => x.Type == key)?.Type ??
                            Terminal?.DBBlock.FirstOrDefault(x => x.DB == db)?.Type;

                        if (!string.IsNullOrEmpty(strType))
                        {
                            getType = Line?.Assemblies?.GetExportedType(strType);
                        }

                        if (getType != null)
                        {
                            // 实例化对象
                            obj = Activator.CreateInstance(getType)!;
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
                            obj = list.Clone<List<PlcPoint>>();
                        }
                        module = $"{strType}";
                    }
                }
            }
            else
            {
                obj = sourceClass;
                module = $"{Terminal?.DBBlock.FirstOrDefault(x => x.DB == db)?.Type}";
            }

            // 点位信息
            List<PointBody> point = new List<PointBody>();

            // 点位文件配置
            if (obj is List<PlcPoint> points)
            {
                foreach ((string field, object value, int index) in body)
                {
                    PlcPoint? item = points.FirstOrDefault(p => p.Name == field);

                    if (item == null)
                    {
                        throw new Exception($"点位 {field} 有误");
                    }

                    // 数组元素
                    if (index >= 0)
                    {
                        // 必须为数组类型
                        if (item.Value is Array)
                        {
                            // 获取值类型
                            Type valueType = value.GetType();

                            if (valueType.Namespace == "System")
                            {
                                // 类型转换(String换Hex转换)
                                object write = PLC.ChangeType($"{value}", item.Type, valueType == typeof(char) ? 0 : valueType == typeof(string) ? 1 : 2);

                                if (write is BOOL bit)
                                {
                                    // 点位信息
                                    point.Add(new PointBody
                                    {
                                        // 名称
                                        Name = field,
                                        // 类型
                                        Type = item.Type,
                                        // 偏移量
                                        Offset = float.Parse($"{Math.Ceiling(float.Parse($"{item.Offset}"))}.{index}"),
                                        // 长度
                                        Length = 1,
                                        // 值
                                        Value = write.ToString(2)
                                    });
                                }
                                else if (index > 0)
                                {
                                    // 获取单位字节数
                                    int length = PLC.GetByteLength(write);

                                    // 点位信息
                                    point.Add(new PointBody
                                    {
                                        // 名称
                                        Name = field,
                                        // 类型
                                        Type = item.Type,
                                        // 偏移量
                                        Offset = float.Parse($"{item.Offset}") + length * index,
                                        // 长度
                                        Length = 1,
                                        // 值
                                        Value = write.ToString(2)
                                    });
                                }
                                else
                                {
                                    // 点位信息
                                    point.Add(new PointBody
                                    {
                                        // 名称
                                        Name = field,
                                        // 类型
                                        Type = item.Type,
                                        // 偏移量
                                        Offset = float.Parse($"{item.Offset}"),
                                        // 长度
                                        Length = 1,
                                        // 值
                                        Value = write.ToString(2)
                                    });
                                }
                            }
                            else if (value is BOOL)
                            {
                                // 点位信息
                                point.Add(new PointBody
                                {
                                    // 名称
                                    Name = field,
                                    // 类型
                                    Type = item.Type,
                                    // 偏移量
                                    Offset = float.Parse($"{Math.Ceiling(float.Parse($"{item.Offset}"))}.{index}"),
                                    // 长度
                                    Length = value is Array array ? array.Length : 1,
                                    // 值
                                    Value = value.ToString(2)
                                });
                            }
                            else if (index > 0)
                            {
                                // 获取单位字节数
                                int length = PLC.GetByteLength(value);

                                // 点位信息
                                point.Add(new PointBody
                                {
                                    // 名称
                                    Name = field,
                                    // 类型
                                    Type = item.Type,
                                    // 偏移量
                                    Offset = float.Parse($"{item.Offset}") + length * index,
                                    // 长度
                                    Length = 1,
                                    // 值
                                    Value = value.ToString(2)
                                });
                            }
                            else
                            {
                                // 点位信息
                                point.Add(new PointBody
                                {
                                    // 名称
                                    Name = field,
                                    // 类型
                                    Type = item.Type,
                                    // 偏移量
                                    Offset = float.Parse($"{item.Offset}"),
                                    // 长度
                                    Length = 1,
                                    // 值
                                    Value = value.ToString(2)
                                });
                            }
                        }
                    }
                    // 非数组元素值
                    else
                    {
                        object write = value.GetType().Namespace == "System" ? value.ChangeType(item)! : value;

                        // 点位信息
                        point.Add(new PointBody
                        {
                            // 名称
                            Name = field,
                            // 类型
                            Type = item.Type,
                            // 偏移量
                            Offset = float.Parse($"{item.Offset}"),
                            // 长度
                            Length = item.Length ?? 1,
                            // 值
                            Value = write.ToString(2)
                        });
                    }
                }
            }
            else
            {
                // 获取类型
                Type type = obj.GetType();

                foreach ((string field, object value, int index) in body)
                {
                    // 获取属性
                    PropertyInfo? property = type.GetProperty(field);

                    if (property == null)
                    {
                        // 根据名称特性获取属性
                        property = type.GetProperties().Where(x => x.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name == field).FirstOrDefault();
                    }

                    if (property == null)
                    {
                        throw new Exception($"点位 {field} 有误");
                    }

                    // 获取偏移量属性
                    Attribute offsetAttribute = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == "PlcOffsetAttribute")!;
                    // 获取属性类型
                    Type typeAttribute = offsetAttribute.GetType();
                    // 获取偏移量值
                    PropertyInfo propertyInfo = offsetAttribute.GetType().GetProperty("Offset")!;
                    object? offset = propertyInfo.GetValue(offsetAttribute);

                    if (string.IsNullOrEmpty($"{offset}"))
                    {
                        throw new Exception($"点位 {field} 偏移量未设定");
                    }

                    // 获取值类型
                    Type valueType = value.GetType();

                    // 数组元素值
                    if (index >= 0)
                    {
                        // 必须为数组类型
                        if (property.PropertyType.IsArray)
                        {
                            if (valueType.Namespace == "System")
                            {
                                // 类型转换(String换Hex转换)
                                object write = PLC.ChangeType($"{value}", property.ConvertType(), valueType == typeof(char) ? 0 : valueType == typeof(string) ? 1 : 2);

                                if (write is BOOL)
                                {
                                    // 点位信息
                                    point.Add(new PointBody
                                    {
                                        // 名称
                                        Name = field,
                                        // 类型
                                        Type = property.ConvertType(),
                                        // 偏移量
                                        Offset = float.Parse($"{Math.Ceiling(float.Parse($"{offset}"))}.{index}"),
                                        // 长度
                                        Length = 1,
                                        // 值
                                        Value = write.ToString(2)
                                    });
                                }
                                else if (index > 0)
                                {
                                    // 获取单位字节数
                                    int length = PLC.GetByteLength(write);

                                    // 点位信息
                                    point.Add(new PointBody
                                    {
                                        // 名称
                                        Name = field,
                                        // 类型
                                        Type = property.ConvertType(),
                                        // 偏移量
                                        Offset = float.Parse($"{offset}") + length * index,
                                        // 长度
                                        Length = 1,
                                        // 值
                                        Value = write.ToString(2)
                                    });
                                }
                                else
                                {
                                    // 点位信息
                                    point.Add(new PointBody
                                    {
                                        // 名称
                                        Name = field,
                                        // 类型
                                        Type = property.ConvertType(),
                                        // 偏移量
                                        Offset = float.Parse($"{offset}"),
                                        // 长度
                                        Length = 1,
                                        // 值
                                        Value = write.ToString(2)
                                    });
                                }
                            }
                            else if (value is BOOL)
                            {
                                // 点位信息
                                point.Add(new PointBody
                                {
                                    // 名称
                                    Name = field,
                                    // 类型
                                    Type = property.ConvertType(),
                                    // 偏移量
                                    Offset = float.Parse($"{Math.Ceiling(float.Parse($"{offset}"))}.{index}"),
                                    // 长度
                                    Length = value is Array array ? array.Length : 1,
                                    // 值
                                    Value = value.ToString(2)
                                });
                            }
                            else if (index > 0)
                            {
                                // 获取单位字节数
                                int length = PLC.GetByteLength(value);

                                // 点位信息
                                point.Add(new PointBody
                                {
                                    // 名称
                                    Name = field,
                                    // 类型
                                    Type = property.ConvertType(),
                                    // 偏移量
                                    Offset = float.Parse($"{offset}") + length * index,
                                    // 长度
                                    Length = 1,
                                    // 值
                                    Value = value.ToString(2)
                                });
                            }
                            else
                            {
                                // 点位信息
                                point.Add(new PointBody
                                {
                                    // 名称
                                    Name = field,
                                    // 类型
                                    Type = property.ConvertType(),
                                    // 偏移量
                                    Offset = float.Parse($"{offset}"),
                                    // 长度
                                    Length = 1,
                                    // 值
                                    Value = value.ToString(2)
                                });
                            }
                        }
                        else
                        {
                            throw new Exception($"点位 {field} 不是数组类型");
                        }
                    }
                    // 非数组元素值
                    else
                    {
                        object write = valueType.Namespace == "System" ? value.ChangeType(property)! : value;
                        object objValue = property.GetValue(obj)!;

                        // 点位信息
                        point.Add(new PointBody
                        {
                            // 名称
                            Name = field,
                            // 类型
                            Type = property.ConvertType(),
                            // 偏移量
                            Offset = float.Parse($"{offset}"),
                            // 长度
                            Length = objValue is Array array ? array.Length : 1,
                            // 值
                            Value = write.ToString(2)
                        });
                    }
                }
            }

            if (point.Any())
            {
                // 写入 PLC
                Write(area: area, db: db, module: module, point: point);
            }
        }
        public async Task WriteAsync(object sourceClass, S7.Net.DataType area, int db, IList<(string, object, int)> body)
            => await Task.Run(() => Write(sourceClass, area, db, body)).ConfigureAwait(false);

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="obj">对象</param>
        /// <param name="db">DB块</param>
        /// <param name="body">写入内容<点位, 值></param>
        public void Write(object obj, int db, IDictionary<string, object> body)
            => Write(obj, S7.Net.DataType.DataBlock, db, body);
        public async Task WriteAsync(object obj, int db, IDictionary<string, object> body)
            => await WriteAsync(obj, S7.Net.DataType.DataBlock, db, body).ConfigureAwait(false);

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="obj">对象</param>
        /// <param name="area">存储区域</param>
        /// <param name="db">DB块</param>
        /// <param name="body">写入内容<点位, 值></param>
        public void Write(object obj, S7.Net.DataType area, int db, IDictionary<string, object> body)
        {
            foreach (KeyValuePair<string, object> item in body)
            {
                Write(obj, area, db, new List<(string, object, int)>() { (item.Key, item.Value, -1) });
            }
        }
        public async Task WriteAsync(object obj, S7.Net.DataType area, int db, IDictionary<string, object> body)
            => await Task.Run(() => { Write(obj, area, db, body); }).ConfigureAwait(false);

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
                PlcPoint? obj = points.FirstOrDefault(p => p.Name == tag);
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
                        // S7类型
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
        /// <param name="point">点位</param>
        /// <param name="tag">标签</param>
        /// <returns>点位值</returns>
        public T? GetObject<T>(object point, string tag) where T : class
        {
            T? result;

            if (point is List<PlcPoint> points)
            {
                result = (T?)points.FirstOrDefault(p => p.Name == tag)?.Value;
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

                result = property != null ?
                    typeof(T).Namespace == "System" && property.PropertyType.Namespace == "System" ? (T?)GetValue(point, tag) : (T?)property.GetValue(point)?.ChangeType(property) :
                    null;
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

                    // 一致
                    isConsistent = !dict.Any();
                }
            }
            // 点位文件配置
            else if (target is List<PlcPoint> points)
            {
                foreach (PlcPoint point in points)
                {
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

                isConsistent = !dict.Any();
            }

            return (isConsistent, dict);
        }
    }
}
