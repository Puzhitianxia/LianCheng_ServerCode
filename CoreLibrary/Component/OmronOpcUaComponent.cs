using CoreLibrary.Class;
using CoreLibrary.Interface;
using CoreLibrary.Models;
using log4net;
using Newtonsoft.Json;
using OmronHelper;
using Opc.Ua;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using System.Timers;
using PLC = OmronHelper.OpcUa;

namespace CoreLibrary.Component
{
    /// <summary>
    /// 欧姆龙 OpcUa协议 PLC连接组件
    /// </summary>
    public class OmronOpcUaComponent : Class.Component, IMonitor
    {
        /// <summary>
        /// 设备信息
        /// </summary>
        public Models.TerminalInformation? Terminal { get; set; }
        private object lockTerminal { get; set; } = new object();

        /// <summary>
        /// Opc客户端（读取）
        /// </summary>
        public OpcUaClient? Client { get; set; }

        /// <summary>
        /// Opc客户端（写入）
        /// </summary>
        public OpcUaClient? Writer { get; set; }

        /// <summary>
        /// URL
        /// </summary>
        public string? Url { get; set; }

        /// <summary>
        /// 服务
        /// </summary>
        public string? Server { get; set; }

        /// <summary>
        /// 忽略标签
        /// </summary>
        public List<string>? ExceptTag { get; set; }

        /// <summary>
        /// 监视点位标签
        /// </summary>
        public List<string>? Monitor { get; set; }

        /// <summary>
        /// 写入锁
        /// </summary>
        private object lockWrite { get; set; } = new object();
        public bool IsLockWrite { get; set; } = false;

        /// <summary>
        /// 读写分离
        /// </summary>
        public bool IsDoubleClient => PLC.IsDoubleClient;

        /// <summary>
        /// PLC读取值
        /// </summary>
        public ConcurrentDictionary<string, object> Values { get; set; } = new ConcurrentDictionary<string, object>();
        private ConcurrentDictionary<string, object> values { get; set; } = new ConcurrentDictionary<string, object>();
        /// <summary>
        /// OpcUa标签<键, (DBBlock.Node, 标签集>
        /// </summary>
        private ConcurrentDictionary<string, ReferenceDescriptionCollection> referenceDescriptionCollection { get; set; } = new ConcurrentDictionary<string, ReferenceDescriptionCollection>();
        private ConcurrentDictionary<string, List<NodeId>> referenceCollection { get; set; } = new ConcurrentDictionary<string, List<NodeId>>();

        /// <summary>
        ///  PLC点位集<文件名, 配置信息>
        /// </summary>
        public ConcurrentDictionary<string, List<PlcPoint>> PlcPoints { get; set; } = new ConcurrentDictionary<string, List<PlcPoint>>();

        /// <summary>
        /// 时钟
        /// </summary>
        private System.Timers.Timer timer { get; set; } = new System.Timers.Timer() { Enabled = false, Interval = 1000 };

        /// <summary>
        /// 时钟频率
        /// </summary>
        public double Interval { get; set; } = 1000;

        /// <summary>
        /// 未发送消息队列<时间戳, 标签, 值>
        /// </summary>
        public ConcurrentQueue<(DateTime, string[], object[])> QueueMessage = new ConcurrentQueue<(DateTime, string[], object[])>();

        /// <summary>
        /// 消息队列周期
        ///  < 0: 无限制
        ///  = 0: 队列不可用
        ///  > 0: 生命周期(m)
        /// </summary>
        public int QueueMessagePeriod { get; set; } = -1;

        /// <summary>
        /// 只写
        /// </summary>
        public bool IsWriteOnly { get; set; } = false;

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
        /// 重连周期
        ///  = 0: 不重连
        ///  > 0: 重连周期(s)
        /// </summary>
        public int ReconnectPeriod { get; set; } = 1;

        /// <summary>
        /// 构造函数
        /// </summary>
        public OmronOpcUaComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public OmronOpcUaComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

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

                    // OPC Server Url
                    setting = GetComponentSetting("Url");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Url = $"{setting.Body!.Value}";
                    }

                    // OPC Server
                    setting = GetComponentSetting("Server");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Server = $"{setting.Body!.Value}";
                    }

                    // 忽略标签
                    setting = GetComponentSetting("ExceptTag");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        ExceptTag = JsonConvert.DeserializeObject<List<string>>($"{setting.Body!.Value}");
                    }

                    // 监视标签
                    setting = GetComponentSetting("MonitTag");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Monitor = JsonConvert.DeserializeObject<List<string>>($"{setting.Body!.Value}");
                    }

                    // 写入锁
                    setting = GetComponentSetting("IsLockWrite");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        IsLockWrite = bool.Parse(setting.Body!.Value);
                    }

                    // 重连周期(s)
                    setting = GetComponentSetting("ReconnectPeriod");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        ReconnectPeriod = int.Parse(setting.Body!.Value);
                    }

                    // 消息队列周期(m)
                    setting = GetComponentSetting("QueueMessagePeriod");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        QueueMessagePeriod = int.Parse(setting.Body!.Value);
                    }

                    // 只写
                    setting = GetComponentSetting("WriteOnly");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        IsWriteOnly = bool.Parse(setting.Body!.Value);
                    }

                    // 读写分离
                    setting = GetComponentSetting("DoubleClient");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        PLC.IsDoubleClient = bool.Parse(setting.Body!.Value);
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
        /// <returns>是否成功</returns>
        public override void Start()
        {
            if (IsActived) return;

            if (Terminal != null && !string.IsNullOrEmpty(Url))
            {
                // 初始化PLC(防止多个并发执行时，没有连接PLC)读取用
                OpcUaClient client = PLC.Plc(Url, Server, OpcUaClient_ConnectComplete);

                if (client.Connected)
                {
                    base.Start();

                    if (IsActived)
                    {
                        // 任务事件
                        timer.Elapsed += Timer_Elapsed;

                        // 重连事件
                        client.ReconnectStarting += OpcUaClient_ReconnectStarting;
                        client.ReconnectComplete += OpcUaClient_ReconnectComplete;
                    }
                }
                else
                {
                    Log?.Info($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 启动异常");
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
                    throw new Exception($"{Url}{(string.IsNullOrEmpty(Server) ? "" : $"/{Server}")} 连接失败");
                }
            }
        }

        /// <summary>
        /// 停止
        /// </summary>
        public override void Stop()
        {
            if (IsActived && !string.IsNullOrEmpty(Url))
            {
                // 启动任务
                timer.Stop();

                // 清除任务事件
                timer.Elapsed -= Timer_Elapsed;

                // 关闭与Opc服务器的连接
                PLC.Close(Url);
                Client = null;
                Writer = null;
            }

            // 初始化PLC读取值
            Values = new ConcurrentDictionary<string, object>();
            values = new ConcurrentDictionary<string, object>();
            // 清除OpcUa标签
            referenceDescriptionCollection = new ConcurrentDictionary<string, ReferenceDescriptionCollection>();
            referenceCollection = new ConcurrentDictionary<string, List<NodeId>>();

            // 清除未发送消息队列
            QueueMessage = new ConcurrentQueue<(DateTime, string[], object[])>();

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
                    if (!isRunning &&
                        !WorkUnits.Values.Any(x => x.Suspending == 1 || !x.CheckTaktTime()) &&
                        !(WorkUnit != null && (WorkUnit.Suspending == 1 || !WorkUnit.CheckTaktTime())))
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
        /// <param name="job">任务</param>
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
                // 判断产线下所有关联组件都启动后，读取PLC
                if (!WorkUnits.Values.Any(x => x.Body!.IsEnabled && !x.IsActived))
                {
                    if (Client != null && Client.IsActive())
                    {
                        // 发送未完成消息
                        if (QueueMessage.Any())
                        {
                            Log?.Debug($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 重写未完成内容");
                            DateTime? limit = QueueMessagePeriod > 0 ? DateTime.Now.AddMinutes(-1 * QueueMessagePeriod) : null;

                            while (QueueMessage.TryPeek(out (DateTime time, string[] tags, object[] values) task))
                            {
                                if (limit != null && task.time <= limit)
                                {
                                    _ = QueueMessage.TryDequeue(out _);
                                    continue;
                                }

                                if (task.tags.Any() && task.values.Any() && task.tags.Count() == task.values.Count())
                                {
                                    bool responsed = true;
                                    Exception? exception = null;

                                    if (IsLockWrite)
                                    {
                                        lock (lockWrite)
                                        {
                                            // 写入 PLC
                                            (responsed, exception) = Write(task.tags, task.values);
                                        }
                                    }
                                    else
                                    {
                                        // 写入 PLC
                                        (responsed, exception) = Write(task.tags, task.values);
                                    }

                                    if (exception != null)
                                    {
                                        Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 未全部写入成功");
                                        break;
                                    }
                                    else
                                    {
                                        _ = QueueMessage.TryDequeue(out _);
                                    }
                                }
                            }
                        }

                        // 获取活动作业单元
                        IEnumerable<WorkUnit> workUnits = WorkUnits.Values.Where(x => x.IsActived && x.Suspending != 2);

                        try
                        {
                            List<Models.DBBlock> block;

                            if (!IsWriteOnly)
                            {
                                lock (lockTerminal)
                                {
                                    block = Terminal.DBBlock.Clone<List<Models.DBBlock>>();
                                }
                            }
                            else
                            {
                                block = new List<Models.DBBlock>();
                            }

                            _ = Parallel.ForEach(block, item =>
                            //Terminal.DBBlock.ForEach(item =>
                            {
                                try
                                {
                                    // 是否一致
                                    bool isConsistent = true;
                                    string key = string.IsNullOrEmpty(item.Name) ? $"{item.DB}" : item.Name;

                                    // 读取标签结点值
                                    NodeId[] readNodes = referenceCollection[key].ToArray();
                                    List<DataValue> readValues;

                                    if (IsShowReadTimeSpan && ReadStopwatch != null)
                                    {
                                        ReadStopwatch.Restart();
                                        readValues = Client.ReadNodes(readNodes);
                                        ReadStopwatch.Stop();
                                        Log?.Debug($"Read Consuming: {ReadStopwatch.Elapsed.TotalMilliseconds} ms");
                                    }
                                    else
                                    {
                                        readValues = Client.ReadNodes(readNodes);
                                    }

                                    if (values.TryGetValue(key, out object? value))
                                    {
                                        // 与前回值比较
                                        isConsistent = readValues.SequenceEqual((List<DataValue>)value);

                                        if (!isConsistent)
                                        {
                                            // 更新PLC读取值
                                            values[key] = readValues;
                                        }
                                    }
                                    else
                                    {
                                        // 追加PLC读取值
                                        values.TryAdd(key, readValues);
                                        isConsistent = false;
                                    }

                                    // 不一致的场合
                                    if (!isConsistent)
                                    {
                                        // < 属性, (变更前, 变更后) >
                                        Dictionary<string, IChangedValue> changedValue = new Dictionary<string, IChangedValue>();

                                        // 无实体类型
                                        if (string.IsNullOrEmpty(item.Type))
                                        {
                                            string ns = "ns=2";
                                            List<string> list = new List<string>();
                                            string[] nodes = item.Node.Split(';');
                                            foreach (string n in nodes)
                                            {
                                                if (n.StartsWith("ns="))
                                                {
                                                    ns = n;
                                                }
                                                else if (n.StartsWith("s="))
                                                {
                                                    // 切分多个标签集合
                                                    foreach (string node in n[2..].Split(':'))
                                                    {
                                                        string[] elems = node.Split('#');

                                                        foreach (string elem in elems)
                                                        {
                                                            if (elem == "NxController.GlobalVars")
                                                            {
                                                                list.Add($"{ns};s=");
                                                            }
                                                            else
                                                            {
                                                                string[] items = elem.Split('.');
                                                                list.Add($"{ns};s={string.Join('.', items)}");
                                                            }
                                                        }
                                                    }
                                                }
                                            }

                                            // 点位值
                                            List<PlcPoint> target = new List<PlcPoint>();

                                            foreach (string node in list)
                                            {
                                                // 类型变换
                                                target.AddRange((readValues.ChangeType(Client!.Session.NodeCache, referenceCollection[key], node) as PlcPoint[])!);
                                            }

                                            if (Values.TryGetValue(key, out object? obj))
                                            {
                                                // 更新PLC读取值
                                                Values[key] = target;
                                            }
                                            else
                                            {
                                                // 追加PLC读取值
                                                _ = Values.TryAdd(key, target);
                                            }

                                            // 变更前
                                            List<PlcPoint>? source = obj as List<PlcPoint>;

                                            for (int i = 0; i < target.Count; i++)
                                            {
                                                if (Monitor != null && Monitor.Any())
                                                {
                                                    // {tag}
                                                    // {key}:{tag}
                                                    if (!Monitor.Contains(target[i].Name) && !Monitor.Contains($"{key}:{target[i].Name}"))
                                                    {
                                                        continue;
                                                    }
                                                }

                                                if (source == null || source[i].Value!.ToString(-1) != target[i].Value!.ToString(-1))
                                                {
                                                    // 变更内容
                                                    changedValue.Add(target[i].Name, new ChangedValue(source == null ? null : source[i].Value!.ToString(-1), target[i].Value!.ToString(-1)));
                                                }
                                            }

                                            // 公共组件
                                            if (WorkUnits.Any())
                                            {
                                                _ = Parallel.ForEach(workUnits, workUnit =>
                                                {
                                                    // < 属性, (变更前, 变更后) >
                                                    Dictionary<string, IChangedValue> changed = new Dictionary<string, IChangedValue>();

                                                    // 通知作业单元PLC值发生变更
                                                    if (workUnit is IPlcValueChanged && workUnit.IsActived)
                                                    {
                                                        // 监视作业单元
                                                        if (workUnit is IMonitor)
                                                        {
                                                            IMonitor monitor = (IMonitor)workUnit;

                                                            // 监视点位
                                                            if (monitor.Monitor != null && monitor.Monitor.Any())
                                                            {
                                                                changedValue.Keys.ToList().ForEach(tag =>
                                                                {
                                                                    // 监视项目
                                                                    // {tag}
                                                                    if (monitor.Monitor.Contains(tag) ||
                                                                        // {db}:{tag}
                                                                        monitor.Monitor.Contains($"{item.DB}:{tag}") ||
                                                                        // {name}:{tag}
                                                                        monitor.Monitor.Contains($"{item.Name}:{tag}"))
                                                                    {
                                                                        changed.Add(tag, changedValue[tag]);
                                                                    }
                                                                });
                                                            }
                                                            else
                                                            {
                                                                changed = changedValue;
                                                            }
                                                        }
                                                        else
                                                        {
                                                            changed = changedValue;
                                                        }

                                                        // 不一致的场合
                                                        if (changed.Any())
                                                        {
                                                            _ = Task.Run(() =>
                                                            {
                                                                try
                                                                {
                                                                    ((IPlcValueChanged)workUnit).OnPlcValueChanged(this, key, target, changed);
                                                                }
                                                                catch (Exception ex)
                                                                {
                                                                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                                                                    if (State != "#异常")
                                                                    {
                                                                        State = "异常";
                                                                    }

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
                                                    // < 属性, (变更前, 变更后) >
                                                    Dictionary<string, IChangedValue> changed = new Dictionary<string, IChangedValue>();

                                                    // 监视作业单元
                                                    if (WorkUnit is IMonitor)
                                                    {
                                                        IMonitor monitor = (IMonitor)WorkUnit;

                                                        // 监视点位
                                                        if (monitor.Monitor != null && monitor.Monitor.Any())
                                                        {
                                                            changedValue.Keys.ToList().ForEach(tag =>
                                                            {
                                                                // 监视项目
                                                                // {tag}
                                                                if (monitor.Monitor.Contains(tag) ||
                                                                    // {db}:{tag}
                                                                    monitor.Monitor.Contains($"{item.DB}:{tag}") ||
                                                                    // {name}:{tag}
                                                                    monitor.Monitor.Contains($"{item.Name}:{tag}"))
                                                                {
                                                                    changed.Add(tag, changedValue[tag]);
                                                                }
                                                            });
                                                        }
                                                        else
                                                        {
                                                            changed = changedValue;
                                                        }
                                                    }
                                                    else
                                                    {
                                                        changed = changedValue;
                                                    }

                                                    // 不一致的场合
                                                    if (changed.Any())
                                                    {
                                                        _ = Task.Run(() =>
                                                        {
                                                            try
                                                            {
                                                                ((IPlcValueChanged)WorkUnit).OnPlcValueChanged(this, key, target, changed);
                                                            }
                                                            catch (Exception ex)
                                                            {
                                                                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                                                                if (State != "#异常")
                                                                {
                                                                    State = "异常";
                                                                }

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
                                        // 有实体类型
                                        else
                                        {
                                            object? db = null;

                                            // 查找组件类型
                                            Type? type = Line?.Assemblies?.GetExportedType(item.Type);
                                            if (type != null)
                                            {
                                                // 实例化DB块
                                                db = Activator.CreateInstance(type)!;
                                                // 类型变换
                                                db.FromValues(readValues);
                                            }

                                            // 变更前
                                            if (Values.TryGetValue(key, out object? source))
                                            {
                                                // 点位配置文件
                                                if (source is List<PlcPoint> list)
                                                {
                                                    List<PlcPoint> copy = list.Clone<List<PlcPoint>>();
                                                    // 类型变换
                                                    copy.FromValues(readValues);
                                                    db = copy;
                                                }

                                                // 更新PLC读取对象
                                                Values[key] = db!;
                                            }
                                            else
                                            {
                                                // 追加PLC读取值
                                                Values.TryAdd(key, db!);
                                            }

                                            // < 属性, (变更前, 变更后) >
                                            (_, changedValue) = CompareValue(db!, source, true, Monitor, key);

                                            // 公共组件
                                            if (WorkUnits.Any())
                                            {
                                                _ = Parallel.ForEach(workUnits, workUnit =>
                                                {
                                                    // < 属性, (变更前, 变更后) >
                                                    Dictionary<string, IChangedValue> changed = new Dictionary<string, IChangedValue>();

                                                    // 通知作业单元PLC值发生变更
                                                    if (workUnit is IPlcValueChanged && workUnit.IsActived)
                                                    {
                                                        // 监视作业单元
                                                        if (workUnit is IMonitor)
                                                        {
                                                            IMonitor monitor = (IMonitor)workUnit;

                                                            // 监视点位
                                                            if (monitor.Monitor != null && monitor.Monitor.Any())
                                                            {
                                                                changedValue.Keys.ToList().ForEach(tag =>
                                                                {
                                                                    // 监视项目
                                                                    // {tag}
                                                                    if (monitor.Monitor.Contains(tag) ||
                                                                        // {db}:{tag}
                                                                        monitor.Monitor.Contains($"{item.DB}:{tag}") ||
                                                                        // {name}:{tag}
                                                                        monitor.Monitor.Contains($"{item.Name}:{tag}"))
                                                                    {
                                                                        changed.Add(tag, changedValue[tag]);
                                                                    }
                                                                });
                                                            }
                                                            else
                                                            {
                                                                changed = changedValue;
                                                            }
                                                        }
                                                        else
                                                        {
                                                            changed = changedValue;
                                                        }

                                                        // 不一致的场合
                                                        if (changed.Any())
                                                        {
                                                            _ = Task.Run(() =>
                                                            {
                                                                try
                                                                {
                                                                    ((IPlcValueChanged)workUnit).OnPlcValueChanged(this, key, db!, changed);
                                                                }
                                                                catch (Exception ex)
                                                                {
                                                                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                                                                    if (State != "#异常")
                                                                    {
                                                                        State = "异常";
                                                                    }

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
                                                    // < 属性, (变更前, 变更后) >
                                                    Dictionary<string, IChangedValue> changed = new Dictionary<string, IChangedValue>();

                                                    // 监视作业单元
                                                    if (WorkUnit is IMonitor)
                                                    {
                                                        IMonitor monitor = (IMonitor)WorkUnit;

                                                        // 监视点位
                                                        if (monitor.Monitor != null && monitor.Monitor.Any())
                                                        {
                                                            changedValue.Keys.ToList().ForEach(tag =>
                                                            {
                                                                // 监视项目
                                                                // {tag}
                                                                if (monitor.Monitor.Contains(tag) ||
                                                                    // {db}:{tag}
                                                                    monitor.Monitor.Contains($"{item.DB}:{tag}") ||
                                                                    // {name}:{tag}
                                                                    monitor.Monitor.Contains($"{item.Name}:{tag}"))
                                                                {
                                                                    changed.Add(tag, changedValue[tag]);
                                                                }
                                                            });
                                                        }
                                                        else
                                                        {
                                                            changed = changedValue;
                                                        }
                                                    }
                                                    else
                                                    {
                                                        changed = changedValue;
                                                    }

                                                    // 不一致的场合
                                                    if (changed.Any())
                                                    {
                                                        _ = Task.Run(() =>
                                                        {
                                                            try
                                                            {
                                                                ((IPlcValueChanged)WorkUnit).OnPlcValueChanged(this, key, db!, changed);
                                                            }
                                                            catch (Exception ex)
                                                            {
                                                                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
                                                                if (State != "#异常")
                                                                {
                                                                    State = "异常";
                                                                }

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
                                }
                                catch (Exception ex)
                                {
                                    if (ex is ServiceResultException)
                                    {
                                        ;
                                    }
                                    else
                                    {
                                        throw;
                                    }
                                }
                            });
                        }
                        catch (ServiceResultException)
                        {
                            ;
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

                        if (State == "#异常")
                        {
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
                    }
                    else
                    {
                        if (State != "#异常")
                        {
                            Log?.Warn($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] StatusChange: 异常");
                            State = "#异常";

                            // 异常发给作业单元
                            if (WorkUnit != null && !$"{WorkUnit.State}".Contains("异常"))
                            {
                                WorkUnit.State = State;
                            }
                            // 异常发给产线
                            if (Line != null && !$"{Line.State}".Contains("异常"))
                            {
                                Line.State = State;
                            }
                        }
                        else
                        {
                            // 关闭与Opc服务器的连接
                            PLC.Close(Url!);
                            Client = null;
                            Writer = null;

                            Thread.Sleep(2000);

                            // 重新连接PLC
                            OpcUaClient client = PLC.Plc(Url!, Server, OpcUaClient_ConnectComplete);

                            if (client.Connected)
                            {
                                // 重连事件
                                client.ReconnectStarting += OpcUaClient_ReconnectStarting;
                                client.ReconnectComplete += OpcUaClient_ReconnectComplete;
                            }
                        }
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
        /// 连接服务器完成事件
        ///   获取OpcUa标签
        /// </summary>
        /// <param name="sender">对象</param>
        /// <param name="e">参数</param>
        public virtual void OpcUaClient_ConnectComplete(object? sender, EventArgs e)
        {
            try
            {
                if (sender is (OpcUaClient client, OpcUaClient writer))
                {
                    if (Client != client)
                    {
                        Client = client;
                        Writer = writer;

                        // 重连间隔(1s)
                        Client.ReconnectPeriod = ReconnectPeriod;
                        Writer.ReconnectPeriod = ReconnectPeriod;
                    }
                }

                if (Client?.Session != null && Terminal != null)
                {
                    // 遍历所有DB块
                    foreach (Models.DBBlock block in Terminal.DBBlock)
                    {
                        string key = string.IsNullOrEmpty(block.Name) ? $"{block.DB}" : block.Name;
                        string ns = "ns=2";

                        List<string> list = new List<string>();

                        string[] nodes = block.Node.Split(';');
                        foreach (string item in nodes)
                        {
                            if (item.StartsWith("ns="))
                            {
                                ns = item;
                            }
                            else if (item.StartsWith("s="))
                            {
                                // 切分多个标签集合
                                foreach (string node in item[2..].Split('#'))
                                {
                                    list.Add($"s={node}");
                                }
                            }
                        }

                        foreach (string item in list)
                        {
                            // 以.结尾时，只获取变量标签，不进行递归处理
                            bool isBranch = !item.EndsWith('.');
                            string s = isBranch ? item : item.Substring(0, item.Length - 1);

                            // 有实体类型
                            if (!string.IsNullOrEmpty(block.Type))
                            {
                                object? db = null;
                                List<NodeId> nodeIds = new List<NodeId>();
                                
                                // 查找组件类型
                                Type? type = Line?.Assemblies?.GetExportedType(block.Type);

                                if (type != null)
                                {
                                    List<PlcPoint> points = new List<PlcPoint>();
                                    Type attributeType = typeof(JsonPropertyNameAttribute);

                                    // 实例化DB块
                                    object obj = Activator.CreateInstance(type)!;

                                    foreach (PropertyInfo property in type.GetProperties())
                                    {
                                        JsonPropertyNameAttribute? attribute = property.GetCustomAttribute(attributeType) as JsonPropertyNameAttribute;

                                        if (attribute != null)
                                        {
                                            string tag = attribute.Name;
                                            string offset = $"{ns};{s}{(s.EndsWith("s=") ? "" : ".")}{tag}";
                                            nodeIds.Add(new NodeId(offset));

                                            object value = property.GetValue(obj)!;
                                            int length = 1;
                                            string plcType = property.ConvertType();

                                            if (value is Array array)
                                            {
                                                length = array.Length;
                                            }
                                            else if (value is string)
                                            {
                                                CustomAttributeData? attirbute = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name.EndsWith("StringAttribute"));
                                                // String
                                                if ((int)(attirbute?.ConstructorArguments[0].Value ?? 0) == 0)
                                                {
                                                    length = (int)(attirbute?.ConstructorArguments[1].Value ?? 255);
                                                }
                                            }

                                            points.Add(new PlcPoint() { Name = tag, Offset = offset, Type = plcType, Length = length });
                                            points.Add(new PlcPoint() { Name = property.Name, Offset = offset, Type = plcType, Length = length });
                                        }
                                    }

                                    if (referenceCollection.ContainsKey(key))
                                    {
                                        // 更新DB块
                                        referenceCollection[key].AddRange(nodeIds);
                                        PlcPoints[key].AddRange(points);
                                    }
                                    else
                                    {
                                        // 添加DB块
                                        referenceCollection.TryAdd(key, nodeIds);
                                        PlcPoints.TryAdd(key, points);
                                        PlcPoints.TryAdd(block.Type, points);

                                        if (!string.IsNullOrEmpty(block.Name))
                                        {
                                            PlcPoints.TryAdd(block.Name, points);
                                        }
                                    }
                                }
                                else
                                {
                                    // 点位信息路径是否为绝对路径
                                    bool isAbsolutePath = Path.IsPathRooted(block.Type);

                                    // 读取配置信息
                                    string? json = Common.ReadJson(
                                        isAbsolutePath ? block.Type : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"{Line?.Body?.Directory}\\{block.Type}"));

                                    if (!string.IsNullOrEmpty(json))
                                    {
                                        // 解析返回结果
                                        List<PlcPoint>? points = JsonConvert.DeserializeObject<List<PlcPoint>>(json);

                                        if (points != null)
                                        {
                                            foreach (PlcPoint point in points)
                                            {
                                                if (string.IsNullOrEmpty(point.Name))
                                                {
                                                    continue;
                                                }

                                                string tag = point.Name;
                                                point.Offset = $"{ns};{s}{(s.EndsWith("s=") ? "" : ".")}{tag}";
                                                nodeIds.Add(new NodeId(point.Offset));
                                            }

                                            if (referenceCollection.ContainsKey(key))
                                            {
                                                // 更新DB块
                                                referenceCollection[key].AddRange(nodeIds);
                                                Values[key] = points;
                                            }
                                            else
                                            {
                                                // 添加DB块
                                                referenceCollection.TryAdd(key, nodeIds);
                                                Values.TryAdd(key, points);
                                            }

                                            db = points;
                                        }
                                    }

                                    if (db == null)
                                    {
                                        throw new InvalidOperationException($"点位类型 {block.Type} 不存在");
                                    }
                                }

                                // 1个Type只能指定1个Node
                                break;
                            }
                            // 无实体类型
                            else
                            {
                                NodeId nodeId = new NodeId($"{ns};{s}");
                                // 获取OpcUa标签
                                ReferenceDescriptionCollection reference = [.. GetReferenceDescriptionCollection(nodeId, except: ExceptTag, isBranch: isBranch)];

                                if (reference.Any())
                                {
                                    if (referenceDescriptionCollection.ContainsKey(key))
                                    {
                                        // 追加到DB块
                                        referenceDescriptionCollection[key].AddRange(reference);
                                        referenceCollection[key].AddRange(reference.Select(x => (NodeId)x.NodeId).ToList());
                                    }
                                    else
                                    {
                                        // 添加DB块
                                        referenceDescriptionCollection.TryAdd(key, reference);
                                        referenceCollection.TryAdd(key, reference.Select(x => (NodeId)x.NodeId).ToList());
                                    }
                                }
                            }
                        }
                    }

                    if (referenceCollection.Any())
                    {
                        if (!isRunning)
                        {
                            // 任务启动
                            timer.Start();
                            Log?.Info($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 连接成功，任务启动 {Url}");
                        }
                        else
                        {
                            //Log?.Warn($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 重连成功 {Url}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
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

        /// <summary>
        /// 重连事件
        /// </summary>
        /// <param name="sender">对象</param>
        /// <param name="e">参数</param>
        public virtual void OpcUaClient_ReconnectStarting(object? sender, EventArgs e)
        {
            //Log?.Warn($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 请求重新连接...{Url}");
        }

        /// <summary>
        /// 重连完成事件
        /// </summary>
        /// <param name="sender">对象</param>
        /// <param name="e">参数</param>
        public virtual void OpcUaClient_ReconnectComplete(object? sender, EventArgs e)
        {
            //Log?.Warn($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 重连成功 {Url}");
        }

        /// <summary>
        /// 获取点位标签
        /// </summary>
        /// <param name="nodeId">结点</param>
        /// <param name="except">忽略标签</param>
        /// <param name="isBranch">递归分支</param>
        /// <returns>点位标签集合</returns>
        private ReferenceDescriptionCollection GetReferenceDescriptionCollection(NodeId nodeId, List<string>? except = null, bool isBranch = true)
        {
            BrowseDescriptionCollection nodesToBrowse = new BrowseDescriptionCollection
            {
                new BrowseDescription
                {
                    NodeId = nodeId,
                    BrowseDirection = BrowseDirection.Forward,
                    ReferenceTypeId = ReferenceTypeIds.References,
                    IncludeSubtypes = true,
                    NodeClassMask = (uint)(NodeClass.Object | NodeClass.Variable),
                    ResultMask = (uint)BrowseResultMask.All
                }
            };

            // 遍历服务器上的点位
            ReferenceDescriptionCollection? collection = FormUtils.Browse(Client!.Session, nodesToBrowse, false);
            ReferenceDescriptionCollection result = new ReferenceDescriptionCollection();

            if (collection != null && collection.Any())
            {
                foreach (ReferenceDescription? item in collection)
                {
                    // 存在忽略的标签时，跳过
                    if (except != null && except.Any() && except.Contains(item.BrowseName.Name))
                    {
                        continue;
                    }

                    // 只有变量结点作为结果返回
                    if (item.NodeClass == NodeClass.Variable)
                    {
                        result.Add(item);
                    }
                    else if (isBranch)
                    {
                        // 递归分支结点
                        result.AddRange(GetReferenceDescriptionCollection((NodeId)item.NodeId, except: except));
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 批量节点写入
        /// </summary>
        /// <param name="tags">节点名称数组</param>
        /// <param name="values">节点的值数据</param>
        /// <returns>所有节点是否都写入成功</returns>
        public (bool, Exception?) Write(string[] tags, object[] values)
        {
            bool result = false;
            Exception? exception = null;

            if (IsActived && Writer != null && Writer.IsActive())
            {
                (result, exception) = Writer.WriteNodes(tags, values);
            }

            return (result, exception);
        }

        public async Task<(bool, Exception?)> WriteAsync(string[] tags, object[] values)
        {
            bool result = false;
            Exception? exception = null;

            if (IsActived && Writer != null && Writer.IsActive())
            {
                (result, exception) = await Writer.WriteNodesAsync(tags, values).ConfigureAwait(false);
            }

            return (result, exception);
        }

        /// <summary>
        /// 节点写入
        /// </summary>
        /// <param name="tag">节点名称</param>
        /// <param name="value">节点的值数据</param>
        /// <returns>是否写入成功</returns>
        public bool Write(string tag, object value)
            => IsActived &&  Writer != null && Writer.IsActive() ? Writer.WriteNode(tag, value) : false;
        public async Task<bool> WriteAsync(string tag, object value)
            => IsActived && Writer != null && Writer.IsActive() ? await Writer.WriteNodeAsync(tag, value).ConfigureAwait(false) : false;

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="points">点位表</param>
        /// <param name="body">写入内容<点位, 值, 索引></param>
        /// <exception cref="Exception"></exception>
        private void Write(List<PlcPoint> points, IList<(string, object, int)> body)
        {
            StringBuilder error = new StringBuilder();

            // 标签
            List<string> tags = new List<string>();
            // 写入值
            List<object> values = new List<object>();

            foreach ((string field, object value, int index) in body)
            {
                // 获取结点
                PlcPoint? node = points.FirstOrDefault(n => n.Name == $"{field}");

                if (node == null)
                {
                    error.Append($"{(error.Length > 0 ? "," : "")}{field}");
                    continue;
                }

                Type valueType = value.GetType();
                if (valueType.Namespace == "System")
                {
                    switch (node.Type)
                    {
                        case "BOOL":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    bool[] write = new bool[node.Length ?? 1];
                                    bool[] array = value is bool[] v ? v : $"{value}".Split(',').Select(b => b.Trim().ToLower() is "true" or "1").ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    bool[] write = Client!.ReadNode<bool[]>(node.Offset);
                                    write[index] = $"{value}".Trim().ToLower() is "true" or "1";
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add($"{value}".Trim().ToLower() is "true" or "1");
                            }
                            break;
                        case "BYTE":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    byte[] write = new byte[node.Length ?? 1];
                                    byte[] array = value is byte[] v ? v : $"{value}".Split(',').Select(b => byte.Parse(b.Trim())).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    byte[] write = Client!.ReadNode<byte[]>(node.Offset);
                                    write[index] = value is string str ? Convert.ToByte(string.IsNullOrEmpty(str) ? "00" : str, 16) : byte.Parse($"{value}");
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(value is string str ? Convert.ToByte(string.IsNullOrEmpty(str) ? "00" : str, 16) : byte.Parse($"{value}"));
                            }
                            break;
                        case "CHAR":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    byte[] write = new byte[node.Length ?? 1];
                                    byte[] array = (value is char[] v ? v.Select(c => (byte)c) : $"{value}".PadRight(node.Length ?? 1, ' ').Select(c => (byte)c)).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    byte[] write = Client!.ReadNode<byte[]>(node.Offset);
                                    write[index] = (byte)(value is int ? (int)value : value is string str ? Convert.ToByte(string.IsNullOrEmpty(str) ? "00" : str, 16) : (char)value);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add((byte)(value is int ? (int)value : value is string str ? Convert.ToByte(string.IsNullOrEmpty(str) ? "00" : str, 16) : (char)value));
                            }
                            break;
                        case "SINT":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    sbyte[] write = new sbyte[node.Length ?? 1];
                                    sbyte[] array = value is sbyte[] v ? v : $"{value}".Split(',').Select(d => sbyte.Parse(d.Trim())).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    sbyte[] write = Client!.ReadNode<sbyte[]>(node.Offset);
                                    write[index] = sbyte.Parse($"{value}");
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(sbyte.Parse($"{value}"));
                            }
                            break;
                        case "INT":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    short[] write = new short[node.Length ?? 1];
                                    short[] array = value is short[] s ? s :
                                                    value is int[] i ? i.Select(d => (short)d).ToArray() :
                                                    $"{value}".Split(',').Select(d => short.Parse(d.Trim())).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    short[] write = Client!.ReadNode<short[]>(node.Offset);
                                    write[index] = short.Parse($"{value}");
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(short.Parse($"{value}"));
                            }
                            break;
                        case "DINT":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    int[] write = new int[node.Length ?? 1];
                                    int[] array = value is int[] v ? v : $"{value}".Split(',').Select(d => int.Parse(d.Trim())).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    int[] write = Client!.ReadNode<int[]>(node.Offset);
                                    write[index] = int.Parse($"{value}");
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(int.Parse($"{value}"));
                            }
                            break;
                        case "LINT":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    long[] write = new long[node.Length ?? 1];
                                    long[] array = value is long[] v ? v : $"{value}".Split(',').Select(d => long.Parse(d.Trim())).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    long[] write = Client!.ReadNode<long[]>(node.Offset);
                                    write[index] = long.Parse($"{value}");
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(long.Parse($"{value}"));
                            }
                            break;
                        case "USINT":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    byte[] write = new byte[node.Length ?? 1];
                                    byte[] array = value is byte[] v ? v : $"{value}".Split(',').Select(d => byte.Parse(d.Trim())).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    byte[] write = Client!.ReadNode<byte[]>(node.Offset);
                                    write[index] = byte.Parse($"{value}");
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(byte.Parse($"{value}"));
                            }
                            break;
                        case "UINT":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    ushort[] write = new ushort[node.Length ?? 1];
                                    ushort[] array = value is ushort[] v ? v : $"{value}".Split(',').Select(d => ushort.Parse(d.Trim())).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    ushort[] write = Client!.ReadNode<ushort[]>(node.Offset);
                                    write[index] = ushort.Parse($"{value}");
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(ushort.Parse($"{value}"));
                            }
                            break;
                        case "UDINT":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    uint[] write = new uint[node.Length ?? 1];
                                    uint[] array = value is uint[] v ? v : $"{value}".Split(',').Select(d => uint.Parse(d.Trim())).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    uint[] write = Client!.ReadNode<uint[]>(node.Offset);
                                    write[index] = uint.Parse($"{value}");
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(uint.Parse($"{value}"));
                            }
                            break;
                        case "ULINT":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    ulong[] write = new ulong[node.Length ?? 1];
                                    ulong[] array = value is ulong[] v ? v : $"{value}".Split(',').Select(d => ulong.Parse(d.Trim())).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    ulong[] write = Client!.ReadNode<ulong[]>(node.Offset);
                                    write[index] = ulong.Parse($"{value}");
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(ulong.Parse($"{value}"));
                            }
                            break;
                        case "REAL":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    float[] write = new float[node.Length ?? 1];
                                    float[] array = value is float[] v ? v : $"{value}".Split(',').Select(d => float.Parse(d.Trim())).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    float[] write = Client!.ReadNode<float[]>(node.Offset);
                                    write[index] = float.Parse($"{value}");
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(float.Parse($"{value}"));
                            }
                            break;
                        case "LREAL":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    double[] write = new double[node.Length ?? 1];
                                    double[] array = value is double[] v ? v : $"{value}".Split(',').Select(d => double.Parse(d.Trim())).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    double[] write = Client!.ReadNode<double[]>(node.Offset);
                                    write[index] = double.Parse($"{value}");
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(double.Parse($"{value}"));
                            }
                            break;
                        case "WORD":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    ushort[] write = new ushort[node.Length ?? 1];
                                    ushort[] array = value is ushort[] v ? v : $"{value}".Split('-').Select(d => Convert.ToUInt16(d.PadLeft(4, '0'), 16)).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    ushort[] write = Client!.ReadNode<ushort[]>(node.Offset);
                                    write[index] = value is string ? Convert.ToUInt16($"{value}".PadLeft(4, '0'), 16) : ushort.Parse($"{value}");
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(value is string ? Convert.ToUInt16($"{value}".PadLeft(4, '0'), 16) : ushort.Parse($"{value}"));
                            }
                            break;
                        case "DWORD":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    uint[] write = new uint[node.Length ?? 1];
                                    uint[] array = value is uint[] v ? v : $"{value}".Split('-')
                                        .Select(d => Convert.ToUInt32(string.Concat(Enumerable.Range(0, 2)
                                        .Select(i => d.Replace("_", "").PadLeft(8, '0').Substring(i * 4, 4))), 16))
                                        .ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add($"{node.Offset}");
                                    values.Add(write);
                                }
                                else
                                {
                                    uint[] write = Client!.ReadNode<uint[]>(node.Offset);
                                    write[index] = value is string ?
                                        Convert.ToUInt32(string.Concat(Enumerable.Range(0, 2).Select(i => $"{value}".Replace("_", "").PadLeft(8, '0').Substring(i * 4, 4))), 16) :
                                        uint.Parse($"{value}");
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(value is string ?
                                    Convert.ToUInt32(string.Concat(Enumerable.Range(0, 2).Select(i => $"{value}".Replace("_", "").PadLeft(8, '0').Substring(i * 4, 4))), 16) :
                                    uint.Parse($"{value}"));
                            }
                            break;
                        case "LWORD":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    ulong[] write = new ulong[node.Length ?? 1];
                                    ulong[] array = value is ulong[] v ? v : $"{value}".Split('-')
                                        .Select(d => Convert.ToUInt64(string.Concat(Enumerable.Range(0, 4)
                                        .Select(i => d.Replace("_", "").PadLeft(16, '0').Substring(i * 4, 4))), 16))
                                        .ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add($"{node.Offset}");
                                    values.Add(write);
                                }
                                else
                                {
                                    ulong[] write = Client!.ReadNode<ulong[]>(node.Offset);
                                    write[index] = value is string ?
                                        Convert.ToUInt64(string.Concat(Enumerable.Range(0, 4).Select(i => $"{value}".Replace("_", "").PadLeft(16, '0').Substring(i * 4, 4))), 16) :
                                        ulong.Parse($"{value}");
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(value is string ?
                                    Convert.ToUInt64(string.Concat(Enumerable.Range(0, 4).Select(i => $"{value}".Replace("_", "").PadLeft(16, '0').Substring(i * 4, 4))), 16) :
                                    ulong.Parse($"{value}"));
                            }
                            break;
                        case "DATE":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    DateTime[] write = new DateTime[node.Length ?? 1];
                                    DateTime[]? array = value is int[] ints ? ints.Select(d => new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(double.Parse($"{d}"))).ToArray() :
                                                        value is long[] longs ? longs.Select(d => new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(double.Parse($"{d}"))).ToArray() :
                                                        value is double[] doubles ? doubles.Select(d => new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(double.Parse($"{d}"))).ToArray() :
                                                        value is string[] strs ? strs.Select(s => DateTime.Parse(s, null, System.Globalization.DateTimeStyles.AssumeUniversal)).ToArray() :
                                                        value is string ? $"{value}".Split(',').Select(s => DateTime.Parse(s, null, System.Globalization.DateTimeStyles.AssumeUniversal)).ToArray() :
                                                        value is DateTime[]? (DateTime[])value : null;

                                    array?.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    DateTime[] write = Client!.ReadNode<DateTime[]>(node.Offset);
                                    write[index] = value is string ? DateTime.Parse($"{value}", null, System.Globalization.DateTimeStyles.AssumeUniversal) :
                                                   value is DateTime v ? v :
                                                   new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(double.Parse($"{value}"));
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(value is string ? DateTime.Parse($"{value}", null, System.Globalization.DateTimeStyles.AssumeUniversal) :
                                           value is DateTime v ? v :
                                           new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(double.Parse($"{value}")));
                            }
                            break;
                        case "TIME":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    double[] write = new double[node.Length ?? 1];
                                    double[] array = (value is int[] ints ? ints.Select(d => (double)d) :
                                                      value is long[] longs ? longs.Select(d => (double)d) :
                                                      value is double[] v ? v :
                                                      $"{value}".Split(',').Select(s => new TIME { String = s.Trim() }.Dec)).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    double[] write = Client!.ReadNode<double[]>(node.Offset);
                                    write[index] = value is string ? new TIME { String = $"{value}" }.Dec : double.Parse($"{value}");
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(value is string ? new TIME { String = $"{value}" }.Dec : double.Parse($"{value}"));
                            }
                            break;
                        case "DATETIME":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    DateTime[] write = new DateTime[node.Length ?? 1];
                                    DateTime[]? array = value is string[] strs ? strs.Select(s => new DATETIME { String = s }.UTC).ToArray() :
                                                        value is string ? $"{value}".Split(',').Select(s => new DATETIME { String = s }.UTC).ToArray() :
                                                        value is DateTime[]? (DateTime[])value : null;

                                    array?.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    DateTime[] write = Client!.ReadNode<DateTime[]>(node.Offset);
                                    write[index] = new DATETIME { String = $"{value}" }.UTC;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(new DATETIME { String = $"{value}" }.UTC);
                            }
                            break;
                        case "STRING":
                            tags.Add(node.Offset);
                            values.Add(value);
                            break;
                        default:

                            break;
                    }
                }
                else
                {
                    switch (node.Type)
                    {
                        case "BOOL":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    bool[] write = new bool[node.Length ?? 1];
                                    bool[] array = ((BOOL[])value).Select(b => b.Value).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    bool[] write = Client!.ReadNode<bool[]>(node.Offset);
                                    write[index] = ((BOOL)value).Value;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((BOOL)value).Value);
                            }
                            break;
                        case "BYTE":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    byte[] write = new byte[node.Length ?? 1];
                                    byte[] array = (value is USINT[]? ((USINT[])value).Select(b => b.Value) : ((BYTE[])value).Select(b => b.Value)).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    byte[] write = Client!.ReadNode<byte[]>(node.Offset);
                                    write[index] = value is USINT usint ? usint.Dec : ((BYTE)value).Value;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(value is USINT usint ? usint.Dec : ((BYTE)value).Value);
                            }
                            break;
                        case "CHAR":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    byte[] write = new byte[node.Length ?? 1];
                                    byte[] array = ((CHAR[])value).Select(b => b.Value).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    byte[] write = Client!.ReadNode<byte[]>(node.Offset);
                                    write[index] = ((CHAR)value).Value;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((CHAR)value).Value);
                            }
                            break;
                        case "SINT":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    sbyte[] write = new sbyte[node.Length ?? 1];
                                    sbyte[] array = ((SINT[])value).Select(d => d.Dec).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    sbyte[] write = Client!.ReadNode<sbyte[]>(node.Offset);
                                    write[index] = ((SINT)value).Value;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((SINT)value).Dec);
                            }
                            break;
                        case "INT":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    short[] write = new short[node.Length ?? 1];
                                    short[] array = ((INT[])value).Select(d => d.Dec).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    short[] write = Client!.ReadNode<short[]>(node.Offset);
                                    write[index] = ((INT)value).Dec;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((INT)value).Dec);
                            }
                            break;
                        case "DINT":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    int[] write = new int[node.Length ?? 1];
                                    int[] array = ((DINT[])value).Select(d => d.Dec).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    int[] write = Client!.ReadNode<int[]>(node.Offset);
                                    write[index] = ((DINT)value).Dec;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((DINT)value).Dec);
                            }
                            break;
                        case "LINT":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    long[] write = new long[node.Length ?? 1];
                                    long[] array = ((LINT[])value).Select(d => d.Dec).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    long[] write = Client!.ReadNode<long[]>(node.Offset);
                                    write[index] = ((LINT)value).Dec;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((LINT)value).Dec);
                            }
                            break;
                        case "USINT":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    byte[] write = new byte[node.Length ?? 1];
                                    byte[] array = ((USINT[])value).Select(d => d.Dec).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    byte[] write = Client!.ReadNode<byte[]>(node.Offset);
                                    write[index] = ((USINT)value).Dec;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((USINT)value).Dec);
                            }
                            break;
                        case "UINT":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    ushort[] write = new ushort[node.Length ?? 1];
                                    ushort[] array = ((UINT[])value).Select(d => d.Dec).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    ushort[] write = Client!.ReadNode<ushort[]>(node.Offset);
                                    write[index] = ((UINT)value).Dec;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((UINT)value).Dec);
                            }
                            break;
                        case "UDINT":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    uint[] write = new uint[node.Length ?? 1];
                                    uint[] array = ((UDINT[])value).Select(d => d.Dec).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    uint[] write = Client!.ReadNode<uint[]>(node.Offset);
                                    write[index] = ((UDINT)value).Dec;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((UDINT)value).Dec);
                            }
                            break;
                        case "ULINT":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    ulong[] write = new ulong[node.Length ?? 1];
                                    ulong[] array = ((ULINT[])value).Select(d => d.Dec).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    ulong[] write = Client!.ReadNode<ulong[]>(node.Offset);
                                    write[index] = ((ULINT)value).Dec;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((ULINT)value).Dec);
                            }
                            break;
                        case "REAL":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    float[] write = new float[node.Length ?? 1];
                                    float[] array = ((REAL[])value).Select(d => d.Dec).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    float[] write = Client!.ReadNode<float[]>(node.Offset);
                                    write[index] = ((REAL)value).Dec;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((REAL)value).Dec);
                            }
                            break;
                        case "LREAL":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    double[] write = new double[node.Length ?? 1];
                                    double[] array = ((LREAL[])value).Select(d => d.Dec).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    double[] write = Client!.ReadNode<double[]>(node.Offset);
                                    write[index] = ((LREAL)value).Dec;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((LREAL)value).Dec);
                            }
                            break;
                        case "WORD":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    ushort[] write = new ushort[node.Length ?? 1];
                                    ushort[] array = ((WORD[])value).Select(d => d.Dec).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    ushort[] write = Client!.ReadNode<ushort[]>(node.Offset);
                                    write[index] = ((WORD)value).Dec;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((WORD)value).Dec);
                            }
                            break;
                        case "DWORD":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    uint[] write = new uint[node.Length ?? 1];
                                    uint[] array = ((DWORD[])value).Select(d => d.Dec).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    uint[] write = Client!.ReadNode<uint[]>(node.Offset);
                                    write[index] = ((DWORD)value).Dec;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((DWORD)value).Dec);
                            }
                            break;
                        case "LWORD":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    ulong[] write = new ulong[node.Length ?? 1];
                                    ulong[] array = ((LWORD[])value).Select(d => d.Dec).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    ulong[] write = Client!.ReadNode<ulong[]>(node.Offset);
                                    write[index] = ((LWORD)value).Dec;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((LWORD)value).Dec);
                            }
                            break;
                        case "DATE":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    DateTime[] write = new DateTime[node.Length ?? 1];
                                    DateTime[]? array = ((DATE[])value).Select(d => DateTime.Parse(d.String, null, System.Globalization.DateTimeStyles.AssumeUniversal)).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    DateTime[] write = Client!.ReadNode<DateTime[]>(node.Offset);
                                    write[index] = DateTime.Parse(((DATE)value).String, null, System.Globalization.DateTimeStyles.AssumeUniversal);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(DateTime.Parse(((DATE)value).String, null, System.Globalization.DateTimeStyles.AssumeUniversal));
                            }
                            break;
                        case "TIME":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    double[] write = new double[node.Length ?? 1];
                                    double[] array = ((TIME[])value).Select(d => d.Dec).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    double[] write = Client!.ReadNode<double[]>(node.Offset);
                                    write[index] = ((TIME)value).Dec;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((TIME)value).Dec);
                            }
                            break;
                        case "DATETIME":
                            if (node.Length > 1)
                            {
                                if (index < 0)
                                {
                                    DateTime[] write = new DateTime[node.Length ?? 1];
                                    DateTime[]? array = ((DATETIME[])value).Select(d => DateTime.Parse(d.String, null, System.Globalization.DateTimeStyles.AssumeUniversal)).ToArray();
                                    array.CopyTo(write, 0);
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                                else
                                {
                                    DateTime[] write = Client!.ReadNode<DateTime[]>(node.Offset);
                                    write[index] = ((DATETIME)value).UTC;
                                    tags.Add(node.Offset);
                                    values.Add(write);
                                }
                            }
                            else
                            {
                                tags.Add(node.Offset);
                                values.Add(((DATETIME)value).UTC);
                            }
                            break;
                        case "STRING":
                            tags.Add($"{node.Offset}");
                            values.Add($"{value}");
                            break;
                        default:

                            break;
                    }
                }
            }

            if (error.Length > 0)
            {
                throw new Exception($"点位有误: {error}");
            }

            if (tags.Any() && values.Any() && tags.Count() == values.Count())
            {
                bool responsed = true;
                Exception? exception = null;

                if (IsLockWrite)
                {
                    lock (lockWrite)
                    {
                        // 写入 PLC
                        (responsed, exception) = Write(tags.ToArray(), values.ToArray());
                    }
                }
                else
                {
                    // 写入 PLC
                    (responsed, exception) = Write(tags.ToArray(), values.ToArray());
                }

                if (exception != null)
                {
                    // 加入消息队列
                    EnqueueQueueMessage(tags.ToArray(), values.ToArray());

                    Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {exception.ToString()}");
                    throw new Exception($"未全部写入成功");
                }
            }
        }
        public async Task WriteAsync(List<PlcPoint> points, IList<(string, object, int)> body)
            => await Task.Run(() => Write(points, body)).ConfigureAwait(false);

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="key">键</param>
        /// <param name="body">写入内容<点位, 值, 索引></param>
        public void Write(string key, IList<(string, object, int)> body)
        {
            object? point = null;

            // 根据DB块查找实体类点位信息
            if (PlcPoints.Any() && PlcPoints.ContainsKey(key))
            {
                point = PlcPoints[key];
            }
            // 根据DB块查找点位信息
            else if (Values.Any() && Values.ContainsKey(key))
            {
                point = Values[key];
            }

            if (point != null && point is List<PlcPoint> points)
            {
                Write(points, body);
            }
        }
        public async Task WriteAsync(string key, IList<(string, object, int)> body)
            => await Task.Run(() => Write(key, body)).ConfigureAwait(false);

        /// <summary>
        /// 写入点位值
        /// </summary>
        /// <param name="key">键</param>
        /// <param name="body">写入内容<点位, 值></param>
        public void Write(string key, IDictionary<string, object> body)
            => Write(key, body.Select(x => (x.Key, x.Value, -1)).ToArray());
        public async Task WriteAsync(string key, IDictionary<string, object> body)
            => await Task.Run(() => Write(key, body)).ConfigureAwait(false);

        #region getNotes
        /// <summary>
        /// 获取标签结点值
        /// </summary>
        /// <param name="readNodes">全部读取标签</param>
        /// <param name="readValues">全部标签结点值</param>
        /// <param name="nodes">读取标签</param>
        /// <returns>标签结点值</returns>
        //private List<DataValue> getNotes(IEnumerable<NodeId> readNodes, List<DataValue> readValues, IEnumerable<NodeId> nodes)
        //{
        //    List<DataValue> result = new List<DataValue>();

        //    int index = 0;
        //    foreach (NodeId item in readNodes)
        //    {
        //        if (nodes.Contains(item))
        //        {
        //            result.Add(readValues[index]);
        //        }

        //        index++;
        //    }

        //    return result;
        //}
        #endregion getNotes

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
                             obj.Type is "TIME" or "TIME[]" ? obj.Value?.ChangeType<double>() :
                             obj.Type is "DATE" or "DATE[]" ? obj.Value?.ChangeType<DateTime>() :
                             obj.Type is "DATETIME" or "DATETIME[]" ? obj.Value?.ChangeType<DateTime>() :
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
                        // Omron类型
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
                                     property.PropertyType.Name is "TIME" or "TIME[]" ? obj.ChangeType(property)!.ChangeType<double>() :
                                     property.PropertyType.Name is "DATE" or "DATE[]" ? obj.ChangeType(property)!.ChangeType<DateTime>() :
                                     property.PropertyType.Name is "DATETIME" or "DATETIME[]" ? obj.ChangeType(property)!.ChangeType<DateTime>() :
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
                PlcPoint? obj = points.FirstOrDefault(p => p.Name == tag);

                if (obj?.Type == "BYTE" && typeof(T) == typeof(USINT))
                {
                    object usint = new USINT { Value = ((BYTE)obj.Value!).Value };
                    result = (T?)usint;
                }
                else if (obj?.Type == "BYTE" && typeof(T) == typeof(USINT[]))
                {
                    byte[] bytes = (byte[])obj.Value?.ChangeType<byte>()!;
                    object usint = bytes.Select(b => new USINT { Dec = b }).ToArray();
                    result = (T?)usint;
                }
                else if (obj?.Type == "CHAR" && obj.Value is Array array)
                {
                    object? str = null;

                    if (typeof(T) == typeof(byte[]))
                    {
                        char[]? chars = (char[]?)obj.Value?.ChangeType<char>();
                        str = chars?.Select(c => (byte)c).ToArray();
                    }
                    else if (typeof(T) == typeof(string))
                    {
                        str = string.Concat((char[])obj.Value?.ChangeType<char>()!).TrimEnd();
                    }
                    else if (typeof(T) == typeof(STRING))
                    {
                        str = new STRING
                        {
                            Size = array.Length,
                            String = string.Concat((char[])obj.Value?.ChangeType<char>()!).TrimEnd()
                        };
                    }
                    else
                    {
                        str = obj.Value;
                    }
                    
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

                    // 一致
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

                isConsistent = !dict.Any();
            }

            return (isConsistent, dict);
        }

        /// <summary>
        /// 加入消息队列
        /// </summary>
        /// <param name="tags">节点名称数组</param>
        /// <param name="values">节点的值数据</param>
        private void EnqueueQueueMessage(string[] tags, object[] values)
        {
            if (QueueMessagePeriod >= 0)
            {
                QueueMessage.Enqueue((DateTime.Now, tags, values));
            }
        }
    }
}
