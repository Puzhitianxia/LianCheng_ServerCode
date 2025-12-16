/*************************************************************************************
 * 文 件 名: CommandTransitComplated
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
    public class CommandTransitComplated : CommandHandler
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
        public CommandTransitComplated(ElevatorServiceCenterWorkUnit workUnit, ILog? log)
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
            return TransitComplated(args[1], args[2], args[3]);
        }

        /// <summary>
        /// 第一段运输完成，接收第二段JobId
        /// </summary>
        /// <param name="ElevatorNo"></param>
        /// <param name="jobID"></param>
        /// <param name="oldJobID"></param>
        /// <returns></returns>
        private ServiceResult TransitComplated(string ElevatorNo, string jobID, string oldJobID)
        {
            if (string.IsNullOrEmpty(oldJobID))
            {
                Log?.Error(ElevatorNo + " " + jobID + " " + oldJobID + ":前一任务JobID为null。");
            }
            var etaskno = center.CacheElevatorDevice[ElevatorNo].CurrentElevatorTask;
            center.CacheElevatorTask.TryGetValue(etaskno ?? "", out ElevatorTask? etask);
            if (etask != null)
            {
                try
                {
                    if (!center.taskProcessor.ValidCurrentJob(ElevatorNo, oldJobID))
                    {
                        return new ServiceResult { success = false, message = $"{ElevatorNo} {jobID} ValidCurrentJob" };
                    }
                    etask.JobId = jobID;
                    etask.FirstJobId = oldJobID;
                    etask.Status = (int)ElevatorWorkingStatusEnum.TransitComplated;
                    Log?.Debug(ElevatorNo + " " + etask?.JobId + ";运输完成。");
                    return new ServiceResult();
                }
                catch (Exception ex)
                {
                    Log?.Error(ElevatorNo + " " + etask?.JobId + "运输完成错误:" + ex.Message + ex.ToString());
                }
            }
            return new ServiceResult { success = false, message = $"{ElevatorNo} {jobID} {oldJobID} TransitComplated" };
        }
    }
}
