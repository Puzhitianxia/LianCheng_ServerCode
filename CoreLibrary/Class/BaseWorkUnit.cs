using CoreLibrary.Interface;
using System.Collections.Concurrent;
using System.Timers;

namespace CoreLibrary.Class
{
    public class BaseWorkUnit
    {
        /// <summary>
        /// 结构体
        /// </summary>
        public IWorkUnit? Body { get; set; }

        /// <summary>
        /// 状态
        /// </summary>
        public string? State { get; set; }

        /// <summary>
        /// 是否活动
        /// </summary>
        public bool IsActived { get; set; }

        /// <summary>
        /// 挂起状态(0: 无 1: 挂起中 2: 挂起)
        /// </summary>
        public int Suspending { get; set; }

        /// <summary>
        /// 节拍<开始时间, 结束时间>
        /// </summary>
        private ConcurrentDictionary<string, (DateTime, DateTime?)> takttime = new ConcurrentDictionary<string, (DateTime, DateTime?)>();

        /// <summary>
        /// 键
        /// </summary>
        private string? key { get; set; }

        /// <summary>
        /// 时钟
        /// </summary>
        private System.Timers.Timer timer { get; set; } = new System.Timers.Timer() { Enabled = false, Interval = 1000 * 3600 };

        /// <summary>
        /// 节拍周期(小时)
        /// </summary>
        private double periodTaktTime { get; set; } = 1;

        /// <summary>
        /// 构造函数
        /// </summary>
        public BaseWorkUnit() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        public BaseWorkUnit(IWorkUnit body) { }

        /// <summary>
        /// 初始化
        /// </summary>
        public virtual void Initial()
        {
            // 作业单元配置
            if (Body is not null && Body.WorkUnitSetting != null && Body.WorkUnitSetting.Any())
            {
                // 节拍周期(小时)
                WorkUnitSetting? setting = (WorkUnitSetting?)(Body?.WorkUnitSetting.Where(x => "TaktTimePeriod".Equals(x.Key, StringComparison.OrdinalIgnoreCase) && x.IsEnabled).FirstOrDefault());
                if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                {
                    periodTaktTime = double.Parse(setting.Body!.Value);
                }
            }
        }

        /// <summary>
        /// 重置
        /// </summary>
        public virtual void Reset() { }

        /// <summary>
        /// 启动
        /// </summary>
        public virtual void Start()
        {
            // 任务事件
            timer.Elapsed += Timer_Elapsed;

            // 启动任务
            timer.Start();
        }

        /// <summary>
        /// 停止
        /// </summary>
        public virtual void Stop()
        {
            // 结束任务
            timer.Stop();

            // 清除任务事件
            timer.Elapsed -= Timer_Elapsed;
        }

        /// <summary>
        /// 挂起
        /// </summary>
        public virtual void Suspend() { }

        /// <summary>
        /// 清除
        /// </summary>
        public virtual void Dispose() { }

        /// <summary>
        /// 查询信息
        /// </summary>
        /// <param name="args">参数</param>
        /// <returns>信息</returns>
        public virtual object Retrieve(string[] args) => new { };

        /// <summary>
        /// 定时器
        /// </summary>
        /// <param name="sender">对象</param>
        /// <param name="e">事件</param>
        private void Timer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            IEnumerable<string> list = takttime.Where(x => x.Value.Item1 <= DateTime.Now.AddHours(periodTaktTime * -1)).Select(x => x.Key);
            foreach (string item in list)
            {
                takttime.Remove(item, out _);
            }
        }

        /// <summary>
        /// 节拍计时开始
        /// </summary>
        /// <param name="key">键</param>
        /// <returns>键</returns>
        public string TaktBegin(string? key = null)
        {
            if (string.IsNullOrEmpty(key))
            {
                this.key = key = Guid.NewGuid().ToString();
            }
            takttime.TryAdd(key, (DateTime.Now, null));

            return key;
        }

        /// <summary>
        /// 节拍计时结束
        /// </summary>
        /// <param name="key">键</param>
        public void TaktEnd(string? key = null)
        {
            if (takttime.Any())
            {
                if (string.IsNullOrEmpty(key))
                {
                    if (!string.IsNullOrEmpty(this.key) && takttime.ContainsKey(this.key))
                    {
                        (DateTime, DateTime?) takt = takttime[this.key];
                        takt.Item2 = DateTime.Now;
                        takttime[this.key] = takt;
                    }
                }
                else
                {
                    if (takttime.ContainsKey(key))
                    {
                        (DateTime, DateTime?) takt = takttime[key];
                        takt.Item2 = DateTime.Now;
                        takttime[key] = takt;
                    }
                }
            }
        }

        /// <summary>
        /// 获取节拍信息
        /// </summary>
        /// <param name="takt">获取件数</param>
        /// <returns>节拍</returns>
        public object? GetTaktTime(int takt)
        {
            var startTakt = takttime.OrderBy(x => x.Value.Item1).TakeLast(takt).Select(x => new { x.Key, x.Value.Item1 });
            var endTakt = takttime.OrderBy(x => x.Value.Item1).TakeLast(takt).Select(x => new { x.Key, x.Value.Item2 });

            return startTakt.Any() ? endTakt.Zip(startTakt, (End, Start) => new
            {
                // 键
                Start.Key,
                // 开始时间
                Start = Start.Item1,
                // 结束时间
                End = End.Item2,
                // 节拍时间
                TaktTime = End.Item2 == null ? 0 : (End.Item2 - Start.Item1).Value.TotalMilliseconds
            }) : null;
        }

        /// <summary>
        /// 检查是否有未完成的节拍
        /// </summary>
        /// <returns></returns>
        public bool CheckTaktTime()
        {
            return !takttime.Values.Any(x => x.Item2 == null);
        }
    }
}
