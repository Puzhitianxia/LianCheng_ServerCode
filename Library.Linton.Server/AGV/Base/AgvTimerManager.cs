/*************************************************************************************
 * 文 件 名: AgvTimerManager
 * 描    述: 定时任务
 * 创 建 者: clark.yang
 * 创建时间: 2025.1.7
 *************************************************************************************/

using Library.Linton.DaLian;
using Library.Linton.Server.AGV.Service.Interface;
using log4net;
using SqlSugar;
using System.Timers;

namespace Library.Linton.Server.AGV
{
    /// <summary>
    /// 定时任务
    /// </summary>
    public class AgvTimerManager
    {
        /// <summary>
        /// 服务中心
        /// </summary>
        private readonly AgvServiceCenterWorkUnit center;
        /// <summary>
        /// 日志
        /// </summary>
        ILog? Log;
        /// <summary>
        /// 时钟
        /// </summary>
        private System.Timers.Timer timer { get; set; } = new System.Timers.Timer() { Enabled = false, Interval = 300000 };

        /// <summary>
        /// 客户端调用AGV服务接口
        /// </summary>
        private IAgvService agvService;
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="workUnit"></param>
        public AgvTimerManager(AgvServiceCenterWorkUnit workUnit, ILog? Log, IAgvService agvService)
        {
            this.center = workUnit;
            this.Log = Log;
            this.agvService = agvService;
            timer.Elapsed += Timer_Elapsed;
        }

        /// <summary>
        /// 启动
        /// </summary>
        public void Start()
        {
            timer.Start();
        }

        /// <summary>
        /// 停止
        /// </summary>
        public void Stop()
        {
            timer.Stop();
        }

        /// <summary>
        /// 定时触发方法
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Timer_Elapsed(object? sender, ElapsedEventArgs e)
        {
            timer.Stop();
            DoWorking();
            timer.Start();
        }

        /// <summary>
        /// 活动
        /// </summary>
        private void DoWorking()
        {
            // 如果 AGV 服务实例不为空，则执行清理任务
            agvService?.CleanAgvJobs();
        }
    }
}
