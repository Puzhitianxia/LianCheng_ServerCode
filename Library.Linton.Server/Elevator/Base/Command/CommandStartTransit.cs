/*************************************************************************************
 * 文 件 名: CommandStartTransit
 * 描    述: 开始电梯运输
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
    /// 开始电梯运输
    /// </summary>
    public class CommandStartTransit : CommandHandler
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
        public CommandStartTransit(ElevatorServiceCenterWorkUnit workUnit, ILog? log)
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
            return StartTransit(args[1]);
        }

        /// <summary>
        /// 通知电梯开始电梯运输
        /// </summary>
        /// <param name="ElevatorNo"></param>
        /// <returns></returns>
        private ServiceResult StartTransit(string ElevatorNo)
        {
            var etaskno = center.CacheElevatorDevice[ElevatorNo].CurrentElevatorTask;
            center.CacheElevatorTask.TryGetValue(etaskno ?? "", out ElevatorTask? etask);
            try
            {
                if (etask != null)
                {
                    etask.Status = (int)ElevatorWorkingStatusEnum.Transit;
                    Log?.Debug(ElevatorNo + " " + etask?.JobId + "开始运输.");
                    return new ServiceResult();
                }
                else
                {
                    Log?.Error(ElevatorNo + " " + etask?.JobId + "状态:" + etask?.Status + ";开始运输错误：job不匹配");
                }
            }
            catch (Exception ex)
            {
                Log?.Error(ElevatorNo + " " + etask?.JobId + "开始运输错误:" + ex.Message);
            }
            return new ServiceResult { success = false, message = $"{ElevatorNo} StartTransit" };
        }


    }
}
