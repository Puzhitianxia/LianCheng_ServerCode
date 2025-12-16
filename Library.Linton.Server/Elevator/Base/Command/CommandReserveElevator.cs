/*************************************************************************************
 * 文 件 名: CommandReserveElevator
 * 描    述: 预约电梯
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
    /// 预约电梯
    /// </summary>
    public class CommandReserveElevator : CommandHandler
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
        public CommandReserveElevator(ElevatorServiceCenterWorkUnit workUnit, ILog? log)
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
            return ReserveElevator(args[1]);
        }

        /// <summary>
        /// 预约电梯
        /// </summary>
        /// <param name="json"></param>
        /// <returns></returns>
        private ServiceResult ReserveElevator(string json)
        {
            if (!string.IsNullOrEmpty(json))
            {
                ElevatorTask? param = JsonConvert.DeserializeObject<ElevatorTask>(json);
                if (param != null && !string.IsNullOrEmpty(param?.ElevatorNo) && center.CacheElevatorDevice.ContainsKey(param.ElevatorNo!))
                {   // 基因方式生成电梯任务编号
                    string taskno = $"{param.JobId}{param.ElevatorNo}{DateTime.Now.ToString("ffff")}";
                    center.CacheElevatorDevice[param.ElevatorNo].ElevatorTask.Add(taskno);
                    ElevatorTask task = new ElevatorTask
                    {
                        TaskNo = taskno,
                        ElevatorNo = param.ElevatorNo,
                        FromFloor = param.FromFloor,
                        ToFloor = param.ToFloor,
                        Direction = param.ToFloor > param.FromFloor ? "up" : "down",
                        JobId = param.JobId,
                        FinalPoint = param.FinalPoint,
                        Status = 0,
                        CreateTime = DateTime.Now,
                        Ip = param.Ip,
                        Port = param.Port,
                        Line = param.Line,
                        WorkUnit = param.WorkUnit
                    };
                    center.CacheElevatorTask.TryAdd(taskno, task);
                    // 持久化
                    center.elevatorTaskRepository.Insert<ElevatorTask>(new List<ElevatorTask> { task });
                    return new ServiceResult { data = new { TaskNo = taskno, ElevatorNo = param.ElevatorNo } };
                }
            }
            return new ServiceResult { success = false, message = $"不可用" };
        }
    }
}
