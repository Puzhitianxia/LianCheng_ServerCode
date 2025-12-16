using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using System.Timers;

namespace CoreLibrary.Component
{
    /// <summary>
    /// 时钟组件
    /// </summary>
    public class TimerComponent : Class.Component
    {
        /// <summary>
        /// 时钟
        /// </summary>
        private System.Timers.Timer timer { get; set; } = new System.Timers.Timer() { Enabled = false, Interval = 1000 };

        /// <summary>
        /// 任务事件
        /// </summary>
        private ElapsedEventHandler? Elapsed;

        /// <summary>
        /// 构造函数
        /// </summary>
        public TimerComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public TimerComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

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
                    // 时钟频率
                    ComponentSetting? setting = GetComponentSetting("Interval");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        timer.Interval = int.Parse(setting.Body!.Value);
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

            if (IsActived && timer.Interval > 0)
            {
                // 启动任务事件
                timer.Elapsed += Timer_Elapsed;
                timer.Start();
            }
        }

        /// <summary>
        /// 停止
        /// </summary>
        public override void Stop()
        {
            if (IsActived)
            {
                if (Elapsed != null)
                {
                    // 结束任务
                    timer.Stop();

                    // 清除任务事件
                    timer.Elapsed -= Timer_Elapsed;
                }

                base.Stop();
            }
        }

        /// <summary>
        /// 任务事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void Timer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            timer.Stop();

            try
            {
                Elapsed?.Invoke(this, e);
                timer.Start();
            }
            catch (Exception ex)
            {
                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] {ex.ToString()}");
            }
        }

        /// <summary>
        /// 添加事件
        /// </summary>
        /// <param name="handler">事件</param>
        public void AddElapsed(ElapsedEventHandler handler)
        {
            if (Elapsed != null)
            {
                Delegate[] list = Elapsed.GetInvocationList();

                if (!list.Contains(handler))
                {
                    Elapsed += handler;
                }
            }
            else
            {
                Elapsed += handler;
            }
        }

        /// <summary>
        /// 添加事件
        /// </summary>
        /// <param name="handler">事件</param>
        public void RemoveElapsed(ElapsedEventHandler handler)
        {
            if (Elapsed != null)
            {
                Elapsed -= handler;
            }
        }
    }
}
