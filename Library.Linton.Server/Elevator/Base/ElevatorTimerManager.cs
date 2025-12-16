/*************************************************************************************
 * 文 件 名: ElevatorTimerManager
 * 描    述: 定时任务
 * 创 建 者: clark.yang
 * 创建时间: 2024.12.25
 *************************************************************************************/

using Library.Linton.DaLian.Models;
using log4net;
using System.Timers;

namespace Library.Linton.DaLian
{
    /// <summary>
    /// 定时任务
    /// </summary>
    public class ElevatorTimerManager
    {
        /// <summary>
        /// 电梯服务中心
        /// </summary>
        private readonly ElevatorServiceCenterWorkUnit center;
        /// <summary>
        /// 日志
        /// </summary>
        ILog? Log;
        /// <summary>
        /// 电梯时钟
        /// </summary>
        private System.Timers.Timer timer { get; set; } = new System.Timers.Timer() { Enabled = false, Interval = 10000 };

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="workUnit"></param>
        public ElevatorTimerManager(ElevatorServiceCenterWorkUnit workUnit, ILog? Log)
        {
            this.center = workUnit;
            this.Log = Log;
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
        /// 定时入口主方法
        /// </summary>
        public void DoWorking()
        {
            try
            {
                foreach (var kv in center.CacheElevatorDevice)
                {
                    // 电梯启用
                    if (IsEnable(kv.Key))
                    {
                        // 电梯空闲
                        if (IsNotWorking(kv.Key))
                        {
                            Log?.Debug($"{kv.Key} 定时开始");
                            ExecuteAllWayWorking(kv.Key);
                            Log?.Debug($"{kv.Key} 定时结束");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log?.Error("DoWorking:" + ex.ToString());
            }

        }

        /// <summary>
        /// 电梯设备是否启用,上位机数据库IsEnable,自动化PLC无故障
        /// </summary>
        /// <param name="ElevatorNo"></param>
        /// <returns></returns>
        private bool IsEnable(string ElevatorNo)
        {
            return center.CacheElevatorDevice[ElevatorNo].IsEnable && !center.CacheElevatorDevice[ElevatorNo].IsPLCStopped;
        }

        /// <summary>
        /// 电梯设备是否工作
        /// </summary>
        /// <param name="ElevatorNo"></param>
        /// <returns></returns>
        private bool IsNotWorking(string ElevatorNo)
        {
            return (center.CacheElevatorDevice[ElevatorNo].CurrentElevatorTask == null) && (center.CacheElevatorDevice[ElevatorNo].IsRunning == false);
        }

        /// <summary>
        /// 定时入口主方法
        /// </summary>
        private void ExecuteAllWayWorking(string ElevatorNo)
        {
            // 电梯当前楼层
            var curr = center.CacheElevatorDevice[ElevatorNo].CurrentFloor;
            // 0可能是初始化异常按1楼处理
            if (curr == 0)
            {
                curr = 1;
            }
            if (curr == 1)
            {
                // 优先找1->2电梯任务
                if (FindWorking(ElevatorNo, curr.Value))
                {
                    ExecuteWorking(ElevatorNo, "up");
                }
                // 2->1电梯任务
                else if (FindWorking(ElevatorNo, 2))
                {
                    ExecuteWorking(ElevatorNo, "down");
                }
            }
            else if (curr == 2)
            {
                if (FindWorking(ElevatorNo, curr.Value))
                {
                    ExecuteWorking(ElevatorNo, "down");
                }
                else if (FindWorking(ElevatorNo, 1))
                {
                    ExecuteWorking(ElevatorNo, "up");
                }
            }
        }

        /// <summary>
        /// 查询执行
        /// </summary>
        /// <param name="ElevatorNo"></param>
        /// <param name="floor">起点楼层</param>
        /// <returns></returns>
        private bool FindWorking(string ElevatorNo, int floor)
        {
            if (floor == 1)
            {
                return GetJobValid(ElevatorNo, "up") != null;
            }
            else if (floor == 2)
            {
                return GetJobValid(ElevatorNo, "down") != null;
            }
            return false;
        }

        /// <summary>
        /// 向上下任务
        /// </summary>
        /// <param name="ElevatorNo"></param>
        private void ExecuteWorking(string ElevatorNo, string direction)
        {
            var job = GetJobValid(ElevatorNo, direction);
            if (job != null)
            {
                Working(job);
            }
        }

        /// <summary>
        /// 执行动作
        /// </summary>
        /// <param name="etask"></param>
        private void Working(ElevatorTask etask)
        {
            if (!string.IsNullOrEmpty(etask.JobId))
            {
                center.taskProcessor.Call(etask);
            }
        }

        /// <summary>
        /// 获取特定方向上的有效任务
        /// </summary>
        /// <param name="ElevatorNo"></param>
        /// <param name="diction"></param>
        /// <returns></returns>
        private ElevatorTask? GetJobValid(string ElevatorNo, string diction)
        {
            // 在列表中取最早预约，方向符合的电梯任务
            var safeResult = center.CacheElevatorTask
                .Where(pair => pair.Value != null && pair.Value.Direction == diction)
                .OrderBy(pair => pair.Value.CreateTime)
                .ToList();
            var job = safeResult.FirstOrDefault().Value;
            if (job != null)
            {
                if (center.taskProcessor.IsExistJob(ElevatorNo, job.JobId!))
                {
                    return job;
                }
                else
                {
                    Log?.Debug($"清除任务记录{job.TaskNo}");
                    // 清除任务记录
                    center.CacheElevatorTask.TryRemove(job.TaskNo ?? "", out _);
                    center.CacheElevatorDevice[ElevatorNo].ElevatorTask.RemoveAll(_ => _ == job.TaskNo);
                }
            }
            else
            {
                Log?.Debug(ElevatorNo + "-" + diction + " no job");
            }
            return null;
        }
    }
}
