using Library.Linton.DaLian;
using Library.Linton.DaLian.Models;
using log4net;
using Newtonsoft.Json;
using ServiceResult = Library.Linton.DaLian.Models.ServiceResult;

namespace Library.Linton.Server.Elevator
{
    public class CommandUpdateElevator : CommandHandler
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
        public CommandUpdateElevator(ElevatorServiceCenterWorkUnit workUnit, ILog? log)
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
            ElevatorDevice? elevatorDevice = JsonConvert.DeserializeObject<ElevatorDevice>(args[1]);
            if (elevatorDevice != null && !string.IsNullOrEmpty(elevatorDevice.ElevatorNo))
            {
                // 更新内存
                center.CacheElevatorDevice[elevatorDevice.ElevatorNo] = elevatorDevice;
                // 更新数据库
                center.elevatorDeviceRepository.Update<ElevatorDevice>(new List<ElevatorDevice> { elevatorDevice });
                return new ServiceResult { message = "成功" };
            }
            else
            {
                return new ServiceResult { success = false, message = "无电梯编号" };
            }
        }
    }
}
