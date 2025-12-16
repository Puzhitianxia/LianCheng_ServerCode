/*************************************************************************************
 * 文 件 名: CommandCancelElevator
 * 描    述: 取消电梯
 * 创 建 者: clark.yang
 * 创建时间: 2025.1.17
 *************************************************************************************/

using Library.Linton.DaLian;
using Library.Linton.DaLian.Models;
using log4net;
using ServiceResult = Library.Linton.DaLian.Models.ServiceResult;

namespace Library.Linton.Server.Elevator
{
    /// <summary>
    /// 取消电梯
    /// </summary>
    public class CommandCancelElevator : CommandHandler
    {
        /// <summary>
        /// 电梯调度中心
        /// </summary>
        private readonly ElevatorServiceCenterWorkUnit center;

        /// <summary>
        /// 日志
        /// </summary>
        ILog? Log;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="workUnit"></param>
        /// <param name="log"></param>
        public CommandCancelElevator(ElevatorServiceCenterWorkUnit workUnit, ILog? log)
        {
            this.center = workUnit;
            this.Log = log;
        }

        /// <summary>
        /// 参数验证
        /// </summary>
        /// <param name="args"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        public override bool ValidParam(string[] args, out ServiceResult? result)
        {
            if (args.Length < 3)
            {
                result = new ServiceResult { success = false, message = "缺少取消参数" };
                return false;
            }
            result = null;
            return true;
        }

        /// <summary>
        /// 命令处理
        /// </summary>
        /// <param name="args"></param>
        /// <returns></returns>
        public override ServiceResult Run(string[] args)
        {
            return CancelElevator(args[1], args[2]);
        }

        /// <summary>
        /// 取消电梯
        /// </summary>
        /// <param name="elevatorNo"></param>
        /// <param name="taskNo"></param>
        /// <returns></returns>
        private ServiceResult CancelElevator(string elevatorNo, string taskNo)
        {
            if (center.CacheElevatorDevice.ContainsKey(elevatorNo))
            {
                if (center.CacheElevatorTask.ContainsKey(taskNo))
                {
                    ElevatorTask? task = center.CacheElevatorTask[taskNo];
                    if (task.Status != 0)
                    {
                        // 已经在进行中的任务，对应电梯设备workunit与自动化通信取消任务
                        center.Devices[elevatorNo].ElevatorRest(null);
                    }
                    RemoveTask(elevatorNo, taskNo);
                    return new ServiceResult { };
                }
                else
                {
                    return new ServiceResult { success = false, message = $"{taskNo}电梯任务不存在" };
                }
            }
            return new ServiceResult { success = false, message = $"{elevatorNo}不可用" };
        }

        /// <summary>
        /// 删除电梯任务
        /// </summary>
        /// <param name="ElevatorNo"></param>
        public void RemoveTask(string ElevatorNo, string taskNo)
        {
            try
            {
                var etaskno = center.CacheElevatorDevice[ElevatorNo].CurrentElevatorTask;
                if (etaskno == taskNo)
                {
                    center.CacheElevatorDevice[ElevatorNo].CurrentElevatorTask = null;
                }
                if (!string.IsNullOrEmpty(etaskno))
                {
                    center.CacheElevatorDevice[ElevatorNo].ElevatorTask.RemoveAll(x => x == etaskno);
                    // 持久化
                    Dictionary<string, object> sets = new Dictionary<string, object>();
                    sets["Status"] = (int)ElevatorWorkingStatusEnum.Closed;
                    center.elevatorTaskRepository.Update(sets, new List<string> { $"TaskNo='{etaskno}'" });
                    center.CacheElevatorTask.TryRemove(etaskno!, out _);
                }
                Log?.Debug(ElevatorNo + " " + etaskno + "当前任务删除.");
            }
            catch (Exception ex)
            {
                Log?.Debug(ElevatorNo + "当前任务删除错误:" + ex.Message);
            }
        }
    }
}
