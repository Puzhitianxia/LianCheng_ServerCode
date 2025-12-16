/*************************************************************************************
 * 文 件 名: ElevatorTaskProcessor
 * 描    述: 电梯任务处理
 * 创 建 者: clark.yang
 * 创建时间: 2024.12.25
 *************************************************************************************/

using CoreLibrary.Component;
using Library.Linton.DaLian.Models;
using log4net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.ComponentModel.DataAnnotations;

namespace Library.Linton.DaLian
{
    /// <summary>
    /// 电梯任务处理
    /// </summary>
    public class ElevatorTaskProcessor
    {
        /// <summary>
        /// 电梯调度中心
        /// </summary>
        private readonly ElevatorServiceCenterWorkUnit center;

        /// <summary>
        /// http组件
        /// </summary>
        public HttpComponent httpComponent { get; set; } = new HttpComponent();
        
        /// <summary>
        /// 日志
        /// </summary>
        ILog? Log;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="workUnit"></param>
        /// <param name="Log"></param>
        public ElevatorTaskProcessor(ElevatorServiceCenterWorkUnit workUnit, ILog? Log)
        {
            this.center = workUnit;
            this.Log = Log;
        }

        /// <summary>
        /// 初始化
        /// </summary>
        public void Initialize()
        {            
            center.CacheElevatorDevice.Clear();
            center.Devices.Clear();
            if (center.Line?.WorkUnit != null)
            {
                // 查数据库
                List<ElevatorDevice>? list = center?.elevatorDeviceRepository.GetRecode<ElevatorDevice>();

                foreach (var kv in center?.Line?.WorkUnit!)
                {
                    if (kv.Value is ElevatorDeviceWorkUnit workUnit)
                    {
                        ElevatorDevice? device = list?.Find(_ => _.ElevatorNo == kv.Key);
                        if (device != null)
                        {
                            center.CacheElevatorDevice[kv.Key] = device;
                        }
                        center.Devices[kv.Key] = workUnit;
                    }
                }              
                Log?.Debug(JsonConvert.SerializeObject(list));
                Log?.Debug(JsonConvert.SerializeObject(center.CacheElevatorDevice));
            }
        }

        /// <summary>
        /// 删除电梯任务
        /// </summary>
        /// <param name="ElevatorNo"></param>
        public void RemoveCurrentJob(string ElevatorNo)
        {
            try
            {
                var etaskno = center.CacheElevatorDevice[ElevatorNo].CurrentElevatorTask;
                if (!string.IsNullOrEmpty(etaskno))
                {
                    center.CacheElevatorDevice[ElevatorNo].CurrentElevatorTask = null;
                    center.CacheElevatorDevice[ElevatorNo].ElevatorTask.RemoveAll(x => x == etaskno);
                    // 持久化
                    Dictionary<string, object> sets = new Dictionary<string, object>();
                    sets["Status"] = (int)ElevatorWorkingStatusEnum.Closed;
                    center.elevatorTaskRepository.Update(sets,new List<string> { $"TaskNo='{etaskno}'" });
                    center.CacheElevatorTask.TryRemove(etaskno!, out _);
                }
                Log?.Debug(ElevatorNo + " " + etaskno + "当前任务删除.");
            }
            catch (Exception ex)
            {
                Log?.Debug(ElevatorNo + "当前任务删除错误:" + ex.ToString());
            }
        }                   

        /// <summary>
        /// 呼叫电梯
        /// </summary>
        /// <param name="etask"></param>
        /// <returns></returns>
        public bool Call(ElevatorTask etask)
        {
            etask.Status = (int)ElevatorWorkingStatusEnum.Call;
            if (CallElevatorPLC(etask.ElevatorNo!, etask.JobId!, etask.FromFloor!.Value, etask.ToFloor!.Value))
            {
                try
                {
                    center.CacheElevatorDevice[etask.ElevatorNo!].IsRunning = true;
                    center.CacheElevatorDevice[etask.ElevatorNo!].LastRunningTime = DateTime.Now;
                    center.CacheElevatorDevice[etask.ElevatorNo!].CurrentElevatorTask = etask.TaskNo;
                    Log?.Debug(etask.JobId + "呼叫电梯成功" + etask.ElevatorNo);
                    return true;
                }
                catch (Exception ex)
                {
                    Log?.Error(etask.JobId + "呼叫电梯失败：" + ex.ToString());
                }
            }
            return false;
        }

        /// <summary>
        /// 呼叫电梯写PLC
        /// </summary>
        /// <param name="ElevatorNo"></param>
        /// <param name="jobID"></param>
        /// <param name="from"></param>
        /// <param name="to"></param>
        /// <returns></returns>
        private bool CallElevatorPLC(string ElevatorNo, string jobID, int from, int to)
        {
            return center.Devices[ElevatorNo].CallElevatorPLC(jobID, from, to);
        }

        /// <summary>
        /// 全部完成
        /// </summary>
        /// <param name="ElevatorNo"></param>
        /// <param name="jobID"></param>
        /// <returns></returns>
        public ServiceResult TaskComplated(string ElevatorNo, string jobID)
        {
            var etaskno = center.CacheElevatorDevice[ElevatorNo].CurrentElevatorTask;
            center.CacheElevatorTask.TryGetValue(etaskno ?? "", out ElevatorTask? etask);            
            try
            {
                if (etask != null && etask.JobId == jobID)
                {
                    etask.Status = (int)ElevatorWorkingStatusEnum.ComeOutComplated;
                    if (Close(ElevatorNo))
                    {
                        Task.Delay(3000).Wait();
                        ElevatorClosed(ElevatorNo);
                        Log?.Debug(ElevatorNo + " " + etask?.JobId + "出箱完成，电梯任务结束.");
                    }
                }
                else
                {
                    Log?.Error(ElevatorNo + " " + etask?.JobId + ":出箱与当前JobID:" + jobID + " 不匹配.");
                }
            }
            catch (Exception ex)
            {
                Log?.Error(ElevatorNo + " " + etask?.JobId + ":出箱任务完成错误:" + ex.ToString());
            }
            return new ServiceResult();
        }

        private bool Close(string ElevatorNo)
        {
            try
            {
                center.Devices[ElevatorNo].ClosePLC();
                Log?.Debug(ElevatorNo + ";任务结束,请求关门。");
                return true;
            }
            catch (Exception ex)
            {
                Log?.Error(ElevatorNo + ";任务结束,请求关门错误:" + ex.ToString());
            }
            return false;
        }

        /// <summary>
        /// 3.电梯到达起点楼层
        /// </summary>
        /// <param name="ElevatorNo"></param>
        /// <returns></returns>
        public string CallArrived(string ElevatorNo)
        {
            // 获取电梯当前任务
            var etaskno = center.CacheElevatorDevice[ElevatorNo].CurrentElevatorTask;
            center.CacheElevatorTask.TryGetValue(etaskno ?? "", out ElevatorTask? etask);
            try
            {
                if (etask != null)
                {
                    if (!ValidCurrentJob(ElevatorNo, etask.JobId!))
                    {
                        return "";
                    }
                    etask.Status = (int)ElevatorWorkingStatusEnum.ReadyInto;
                    // 组装向客户端回调命令
                    ElevatorCallBackEvent command = new ElevatorCallBackEvent();
                    command.JobId = etask.JobId;
                    command.TaskNo = etask.TaskNo;
                    command.ElevatorNo = etask.ElevatorNo;
                    command.Status = (int)ElevatorWorkingStatusEnum.CallArrived;

                    SendMessage sendMessage = new SendMessage { Line = etask.Line ?? 0, Workunit = etask.WorkUnit, Message = JsonConvert.SerializeObject(command) };
                    // 反馈给客户端
                    JObject? request = httpComponent.Request(HttpMethod.Post, $"http://{etask.Ip}:{etask.Port}/WorkUnit/Message", sendMessage);
                    if (httpComponent.IsOK(request))
                    {
                        Log?.Debug(etask.ElevatorNo + " " + etask.JobId + "呼叫电梯到达下发成功");
                    }
                    else
                    {
                        Log?.Debug(etask.ElevatorNo + " " + etask.JobId + "呼叫电梯到达下发失败");
                    }
                }
            }
            catch (Exception ex)
            {
                Log?.Error(ex.ToString());
            }
            return "";
        }
        
        /// <summary>
        /// 6.运输到达(点位变化)
        /// </summary>
        public virtual void TransitArrived(string ElevatorNo)
        {
            // 获取电梯当前任务
            var etaskno = center.CacheElevatorDevice[ElevatorNo].CurrentElevatorTask;
            center.CacheElevatorTask.TryGetValue(etaskno ?? "", out ElevatorTask? etask);
            try
            {
                if (etask != null)
                {
                    //第一阶段任务已完成
                    ElevatorCallBackEvent command = new ElevatorCallBackEvent();
                    command.JobId = etask.JobId;
                    command.Status = (int)ElevatorWorkingStatusEnum.TransitArrived;
                    command.ElevatorNo = etask.ElevatorNo;
                    command.FromFloorInPoint = center.CacheElevatorDevice[ElevatorNo].ToFloorInPoint;
                    command.ToFloorInPoint = center.CacheElevatorDevice[ElevatorNo].ToFloorOutPoint;
                    command.FinalPoint = etask.FinalPoint;
                    //修改任务状态
                    etask.Status = (int)ElevatorWorkingStatusEnum.TransitArrived;
                    SendMessage sendMessage = new SendMessage { Line = etask.Line??0, Workunit = etask.WorkUnit, Message = JsonConvert.SerializeObject(command) };
                    // 反馈给客户端
                    JObject? request = httpComponent.Request(HttpMethod.Post, $"http://{etask.Ip}:{etask.Port}/WorkUnit/Message", sendMessage);
                    if (httpComponent.IsOK(request))
                    {
                        Log?.Debug(etask.ElevatorNo + " " + etask.JobId + "运输到达下发成功");
                    }
                    else
                    {
                        Log?.Debug(etask.ElevatorNo + " " + etask.JobId + "运输到达下发失败");
                    }
                    Log?.Debug(ElevatorNo + " " + etask?.JobId + "运输到达楼层.");
                }
                else
                {
                    Log?.Error(ElevatorNo + " " + etask?.JobId + "状态:" + etask?.Status + ";运输到达错误：job不匹配");
                }
            }
            catch (Exception ex)
            {
                Log?.Error(ElevatorNo + " " + etask?.JobId + "状态:" + etask?.Status + ";运输到达错误:" + ex.ToString());
            }
        }

        /// <summary>
        /// plc反馈完成门已关闭
        /// </summary>
        public void ElevatorClosed(string ElevatorNo)
        {
            //删除当前任务
            RemoveCurrentJob(ElevatorNo);
        }

        /// <summary>
        /// 验证当前任务
        /// </summary>
        /// <param name="jobID"></param>
        /// <returns></returns>
        public bool ValidCurrentJob(string ElevatorNo, string jobID)
        {
            if (!string.IsNullOrEmpty(jobID))
            {
                if (!IsExistJob(ElevatorNo, jobID))
                {
                    //主任务中没有ID就删除当前任务,修改工作状态
                    center.CacheElevatorDevice[ElevatorNo].IsRunning = false;
                    Log?.Debug(ElevatorNo + " " + jobID + ":任务已取消。");
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 对应电梯中任务是否存在
        /// </summary>
        /// <param name="jobID"></param>
        /// <returns></returns>
        public bool IsExistJob(string ElevatorNo, string jobID)
        {
            // 预约电梯任务列表
            List<string> tasks = center.CacheElevatorDevice[ElevatorNo].ElevatorTask;
            var safeResult = center.CacheElevatorTask.Where(pair => pair.Value != null && pair.Value.JobId == jobID && tasks.Contains(pair.Key));
            return safeResult.Any();
        }

        /// <summary>
        /// 设置工作结束状态
        /// </summary>
        public void SetWorkingStopStatus(string ElevatorNo)
        {
            center.CacheElevatorDevice[ElevatorNo].IsRunning = false;
        }  
    }

    public class SendMessage
    {
        [Range(1, int.MaxValue, ErrorMessage = "必须项")]
        public int Line { get; set; }

        [Required(ErrorMessage = "必须项")]
        public string? Workunit { get; set; }
        public string? Message { get; set; }
    }
}
