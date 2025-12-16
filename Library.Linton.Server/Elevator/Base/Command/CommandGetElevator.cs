/*************************************************************************************
 * 文 件 名: CommandGetElevator
 * 描    述: 获取电梯信息
 * 创 建 者: clark.yang
 * 创建时间: 2025.1.17
 *************************************************************************************/

using Library.Linton.DaLian;
using log4net;
using ServiceResult = Library.Linton.DaLian.Models.ServiceResult;

namespace Library.Linton.Server.Elevator
{
    /// <summary>
    /// 获取电梯信息
    /// </summary>
    public class CommandGetElevator : CommandHandler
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
        public CommandGetElevator(ElevatorServiceCenterWorkUnit workUnit, ILog? log) 
        {
            this.center = workUnit;
            this.Log = log;
        }

        /// <summary>
        /// 命令处理
        /// </summary>
        /// <param name="args"></param>
        /// <returns></returns>
        public override ServiceResult Run(string[] args)
        {
            return new ServiceResult { data = center.CacheElevatorDevice };
        }
    }
}
