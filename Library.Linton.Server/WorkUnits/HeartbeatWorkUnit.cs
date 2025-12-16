using CoreLibrary.Class;
using CoreLibrary.Interface;
using CoreLibrary.Models;
using Library.Linton.DaLian.Interface;
using log4net;
using Newtonsoft.Json;
using System.Timers;

namespace Library.Linton.Server.WorkUnits
{
    /// <summary>
    /// 心跳作业单元
    /// </summary>
    public class HeartbeatWorkUnit : WorkUnit, IPlcValueChanged, IMonitor
    {
        /// <summary>
        /// 监视点位标签
        /// </summary>
        public List<string>? Monitor { get; set; }

        /// <summary>
        /// 是否显示日志
        /// </summary>
        public bool IsVisible { get; set; } = false;

        /// <summary>
        /// 标签组
        /// </summary>
        public string GroupTag { get; set; } = "";

        /// <summary>
        /// PLC心跳信号标签
        /// </summary>
        public string PLCTag { get; set; } = "PLC心跳";

        /// <summary>
        /// MES心跳信号标签
        /// </summary>
        public string MESTag { get; set; } = "MES心跳";

        /// <summary>
        /// 时钟
        /// </summary>
        private System.Timers.Timer timer { get; set; } = new System.Timers.Timer() { Enabled = false, Interval = 1000 };

        /// <summary>
        /// 值守时间
        /// </summary>
        private DateTime dutyTime { get; set; }

        /// <summary>
        /// 超时时间(ms)
        /// </summary>
        public double Timeout { get; set; } = 500000;

        /// <summary>
        /// 是否超时
        /// </summary>
        private bool isTimeout {  get; set; } = false;

        /// <summary>
        /// PLC组件
        /// </summary>
        private IPlcComponent? plc { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">作业单元</param>
        /// <param name="line">产线</param>
        /// <param name="log">日志</param>
        public HeartbeatWorkUnit(IWorkUnit body, ProductLine line, ILog? log, MessageDelegate? sender = null) : base(body, line, log, sender) { }

        /// <summary>
        /// 初始化
        /// </summary>
        public override void Initial()
        {
            try
            {
                base.Initial();

                // 作业单元配置
                if (Body is not null && Body.WorkUnitSetting is not null)
                {
                    // 标签组
                    WorkUnitSetting? setting = GetWorkUnitSetting("GroupTag");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        GroupTag = setting.Body!.Value;
                    }

                    // PLC心跳信号标签
                    setting = GetWorkUnitSetting("PLCTag");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        PLCTag = setting.Body!.Value;
                    }

                    // MES心跳信号标签
                    setting = GetWorkUnitSetting("MESTag");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        MESTag = $"{setting.Body!.Value}";
                    }

                    // 监视标签
                    setting = GetWorkUnitSetting("MonitTag");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        // PLC组件监视标签
                        Monitor = JsonConvert.DeserializeObject<List<string>>($"{setting.Body!.Value}") ?? new List<string>();
                    }
                    else
                    {
                        // 默认监视PLC心跳信号标签
                        Monitor = new List<string>() { FormatTag(PLCTag) };
                    }

                    // 超时时间
                    setting = GetWorkUnitSetting("Timeout");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Timeout = double.Parse($"{setting.Body!.Value}");
                    }

                    // 是否显示日志
                    setting = GetWorkUnitSetting("Visible");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        IsVisible = bool.Parse($"{setting.Body!.Value}");
                    }

                    // PLC组件
                    if (Component.ContainsKey("PLC"))
                    {
                        plc = (IPlcComponent)Component["PLC"];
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
        /// 启动
        /// </summary>
        public override void Start()
        {
            if (IsActived) return;

            base.Start();

            if (IsActived)
            {
                if (plc != null && ((CoreLibrary.Class.Component)plc).IsActived)
                {
                    // 值守时间
                    dutyTime = DateTime.Now;

                    // 任务事件
                    timer.Elapsed += Timer_Elapsed;
                    timer.Start();
                }
                else
                {
                    // 状态
                    State = "启动异常";
                    IsActived = false;

                    throw new Exception($"PLC不可用");
                }
            }
        }

        /// <summary>
        /// 停止
        /// </summary>
        public override void Stop()
        {
            if (!IsActived) return;

            // 清除任务事件
            timer.Elapsed -= Timer_Elapsed;
            timer.Stop();

            base.Stop();
        }

        /// <summary>
        /// 执行任务
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        /// <param name="job">任务</param>
        private async void Timer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            timer.Stop();

            DateTime now = DateTime.Now;

            if (dutyTime.AddMilliseconds(Timeout) < now)
            {
                // 状态
                State = $"{FormatTag(PLCTag)} 超时";

                Log?.Warn(State);
                isTimeout = true;
                dutyTime = now;

                // 状态发给产线
                if (Line != null)
                {
                    Line.State = State;
                }
            }

            if (plc != null && plc.Values.Any())
            {
                try
                {
                    // DB块
                    int db = plc!.Terminal!.DBBlock.OrderBy(x => x.DB).First().DB;

                    // 解码请求
                    await plc.WriteAsync("", db, FormatTag(MESTag), heartbeat).ConfigureAwait(false);
                    heartbeat = !heartbeat;
                }
                catch (Exception ex)
                {
                    IsActived = false;

                    // 清除任务事件
                    timer.Elapsed -= Timer_Elapsed;

                    // 状态
                    State = $"异常";
                    Log?.Error(ex.ToString());

                    // 状态发给产线
                    if (Line != null)
                    {
                        Line.State = State;
                    }
                }
            }

            if (IsActived)
            {
                timer.Start();
            }
        }
        private bool heartbeat = true;

        /// <summary>
        /// PLC值变更事件
        /// </summary>
        /// <param name="sender">组件</param>
        /// <param name="name">对象名</param>
        /// <param name="value">点位值</param>
        /// <param name="points">变更值 <属性, (源值, 目标值)></param>
        public void OnPlcValueChanged(object sender, string name, object value, IDictionary<string, IChangedValue> points)
        {
            // PLC心跳
            if (points.ContainsKey(FormatTag(PLCTag)))
            {
                bool heartbeat = bool.Parse(points[FormatTag(PLCTag)].Target);

                if (IsVisible)
                {
                    Log?.Debug($"{FormatTag(PLCTag)}: {heartbeat}");
                }

                if (isTimeout)
                {
                    // 状态
                    State = $"{FormatTag(PLCTag)} 恢复";

                    Log?.Warn(State);
                    isTimeout = false;

                    // 状态发给产线
                    if (Line != null)
                    {
                        Line.State = State;
                    }
                }
                // 值守时间
                dutyTime = DateTime.Now;
            }
        }

        /// <summary>
        /// 格式化标签
        /// </summary>
        /// <param name="tag">标签</param>
        /// <returns>格式化标签</returns>
        public string FormatTag(string tag)
        {
            return string.IsNullOrEmpty(GroupTag) ? tag : $"{GroupTag}.{tag}";
        }
    }
}
