/*************************************************************************************
 * 文 件 名: CommandGoodsIntoComplated
 * 描    述: 进入箱体完成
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
    /// 进入箱体完成
    /// </summary>
    public class CommandGoodsIntoComplated : CommandHandler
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
        public CommandGoodsIntoComplated(ElevatorServiceCenterWorkUnit workUnit, ILog? log)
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
            return GoodsIntoComplated(args[1], args[2]);
        }

        /// <summary>
        /// 货物进入电梯完成
        /// </summary>
        /// <param name="ElevatorNo"></param>
        /// <param name="jobID"></param>
        /// <returns></returns>
        private ServiceResult GoodsIntoComplated(string ElevatorNo, string jobID)
        {
            var etaskno = center.CacheElevatorDevice[ElevatorNo].CurrentElevatorTask;
            center.CacheElevatorTask.TryGetValue(etaskno ?? "", out ElevatorTask? etask);
            try
            {
                if (etask != null && etask.JobId == jobID)
                {
                    center.Devices[ElevatorNo].GoodsIntoComplatedPLC();
                    etask.Status = (int)ElevatorWorkingStatusEnum.IntoComplated;
                    Log?.Debug(etask.ElevatorNo + " " + etask.JobId + "入箱完成.");
                    return new ServiceResult();
                }
                else
                {
                    Log?.Error(etask?.ElevatorNo + " " + etask?.JobId + "状态:" + etask?.Status + ";收到JobID:" + jobID + ";进入完成错误：job不匹配");
                }
            }
            catch (Exception ex)
            {
                Log?.Error(etask?.ElevatorNo + " " + etask?.JobId + ":进入完成错误:" + ex.Message);
            }
            return new ServiceResult { success = false, message = $"{ElevatorNo} {jobID}GoodsIntoComplated" };
        }
    }
}
