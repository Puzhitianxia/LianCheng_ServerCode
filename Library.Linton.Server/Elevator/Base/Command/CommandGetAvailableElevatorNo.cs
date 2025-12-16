/*************************************************************************************
 * 文 件 名: CommandGetAvailableElevatorNo
 * 描    述: 获取电梯信息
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
    /// 获取电梯信息
    /// </summary>
    public class CommandGetAvailableElevatorNo : CommandHandler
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
        public CommandGetAvailableElevatorNo(ElevatorServiceCenterWorkUnit workUnit, ILog? log)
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
            return GetAvailableElevatorNo(int.Parse(args[1]), int.Parse(args[2]));
        }

        /// <summary>
        /// 获取可用电梯
        /// </summary>
        /// <param name="fromFloor"></param>
        /// <param name="toFloor"></param>
        /// <returns></returns>
        private ServiceResult GetAvailableElevatorNo(int fromFloor, int toFloor)
        {
            ElevatorDevice? elevator = center.CacheElevatorDevice.Values
            // 启用，无故障
            .Where(e => e.IsEnable && !e.IsPLCStopped)
            // 任务数最小
            .OrderBy(e => e.ElevatorTask.Count)
            // 距离上次最长
            .ThenBy(e => e.LastRunningTime ?? DateTime.MinValue)
            .FirstOrDefault();

            if (elevator != null)
            {
                return new ServiceResult { data = elevator };
            }
            return new ServiceResult { success = false, message = "无可用电梯" };
        }
    }
}
