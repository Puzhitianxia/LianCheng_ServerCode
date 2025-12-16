/*************************************************************************************
 * 文 件 名: CommandUpdateElevatorTask
 * 描    述: 获取电梯信息
 * 创 建 者: clark.yang
 * 创建时间: 2025.1.17
 *************************************************************************************/

using Library.Linton.DaLian;
using Library.Linton.DaLian.Models;
using log4net;
using Newtonsoft.Json;
using ServiceResult = Library.Linton.DaLian.Models.ServiceResult;

namespace Library.Linton.Server.Elevator
{
    /// <summary>
    /// 获取电梯信息
    /// </summary>
    public class CommandUpdateElevatorTask : CommandHandler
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
        public CommandUpdateElevatorTask(ElevatorServiceCenterWorkUnit workUnit, ILog? log)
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
            if (args.Length < 2)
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
            ElevatorTask? elevatorTask = JsonConvert.DeserializeObject<ElevatorTask>(args[1]);
            if (elevatorTask != null && !string.IsNullOrEmpty(elevatorTask.TaskNo))
            {
                // 更新内存
                center.CacheElevatorTask[elevatorTask.TaskNo] = elevatorTask;
                // 更新数据库
                center.elevatorTaskRepository.Update<ElevatorTask>(new List<ElevatorTask> { elevatorTask });
                return new ServiceResult { message = "成功" };
            }
            return new ServiceResult { success = false, message = "无电梯任务编号" };
        }
    }
}
