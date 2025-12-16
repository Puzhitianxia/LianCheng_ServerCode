/*************************************************************************************
 * 文 件 名: ElevatorDeviceWorkUnit
 * 描    述: 电梯设备，每部电梯配置一个ElevatorDeviceWorkUnit
 * 主要功能: 与自动化硬件通信，下发任务，更新电梯状态；
 * 创 建 者: clark.yang
 * 创建时间: 2024.12.24
 *************************************************************************************/

using CoreLibrary.Class;
using CoreLibrary.Interface;
using CoreLibrary.Models;
using Library.Linton.DaLian.Interface;
using Library.Linton.DaLian.Models;
using log4net;
using Newtonsoft.Json;

namespace Library.Linton.DaLian
{
    /// <summary>
    /// 电梯设备
    /// </summary>
    public class ElevatorDeviceWorkUnit : WorkUnit, IPlcValueChanged, IProcessing,IMonitor
    {
        #region 点位
        // 读取点位
        /// <summary>
        /// 当前位置
        /// </summary>
        public string CurrentFloorPoint { get; set; } = "提升机当前位置";
        public string RequestAgvEnterPoint { get; set; } = "允许AGV进入轿厢";
        public string AgvTransportingPoint { get; set; } = "运送AGV中";
        public string RequestAgvComeOutPoint { get; set; } = "请求AGV出轿厢";
        public string AgvTransportedPoint { get; set; } = "运送完成";
        public string ReSet { get; set; } = "电梯复位";

        // 写入点位
        public string FromFloorPoint { get; set; } = "AGV抵达电梯位置读取";
        public string AgvUsingPoint { get; set; } = "AGV使用中";
        public string CallPoint { get; set; } = "呼叫电梯-";
        public string AgvEnteringPoint { get; set; } = "AGV进入轿厢中";
        public string AgvEnteredPoint { get; set; } = "AGV进入轿厢完成";
        public string AgvComingOutPoint { get; set; } = "AGV出轿厢中";
        public string AgvComeOutPoint { get; set; } = "AGV出轿厢完成";
        public string ON1point { get; set; } = "1层到位";
        public string ON2point { get; set; } = "2层到位";
        #endregion

        #region 成员变量
        /// <summary>
        /// 监视点位标签
        /// </summary>
        public List<string>? Monitor { get; set; }
        /// <summary>
        /// PLC写入DB块
        /// </summary>
        public int DbBlock { get; set; } = 1000;
        /// <summary>
        /// PLC组件
        /// </summary>
        private IPlcComponent? plc { get; set; }
        /// <summary>
        /// 上一步骤
        /// </summary>
        public string LastStep { get; set; } = string.Empty;
        /// <summary>
        /// 当前步骤
        /// </summary>
        public string CurrentStep { get; set; } = string.Empty;
        /// <summary>
        /// 电梯服务中心
        /// </summary>
        private ElevatorServiceCenterWorkUnit? center;
        /// <summary>
        /// 标签组
        /// </summary>
        public string GroupTag { get; set; } = "";
        #endregion

        #region 生命周期钩子
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">作业单元</param>
        /// <param name="line">产线</param>
        /// <param name="log">日志</param>
        public ElevatorDeviceWorkUnit(IWorkUnit body, ProductLine line, ILog? log, MessageDelegate? sender = null) : base(body, line, log, sender) { }
        /// <summary>
        /// 初始化
        /// 电梯任务从数据库中初始化
        /// 电梯设备状态，从自动化中获取
        /// </summary>
        public override void Initial()
        {
            base.Initial();
            // 作业单元配置
            if (Body is not null && Body.WorkUnitSetting is not null)
            {
                // 标签组
                WorkUnitSetting? setting = GetWorkUnitSetting("GroupTag");
                if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                {
                    GroupTag = setting.Body!.Value;
                }
                Log?.Debug($"{Body.WorkUnit}{ GroupTag}");

                // 监视标签
                setting = GetWorkUnitSetting("MonitTag");
                if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                {
                    // PLC组件监视标签
                    Monitor = JsonConvert.DeserializeObject<List<string>>($"{setting.Body!.Value}") ?? new List<string>();
                }
            }
            // 获取服务中心
            center = Line?.GetWorkUnit("Center") as ElevatorServiceCenterWorkUnit;
            // PLC组件
            plc = Component["PLC"] as IPlcComponent;
            // 初始化点位集合
            //_points = new ElevatorPoints(GroupTag);
        }

        #endregion

        #region 点位变化
        /// <summary>
        /// PLC值变更事件，电梯服务中心暂无交互点位
        /// </summary>
        /// <param name="name">对象名</param>
        /// <param name="value">点位值</param>
        /// <param name="points">变更值 <属性, (源值, 目标值)> </param>
        public void OnPlcValueChanged(object sender, string name, object value, IDictionary<string, IChangedValue> points)
        {
            // PLC组件
            IPlcComponent sendplc = (IPlcComponent)sender;

            Log?.Debug($"{Body?.WorkUnit} OnPlcValueChanged:{JsonConvert.SerializeObject(sendplc.Terminal)} {Body?.Name} {name} {(points.Any() ? points.ConvertJosn() : value.ConvertJosn())}");

            if (points.Any()) 
            {
                foreach (var point in points)
                //foreach (var point in points.Where(p => ContainsPoint(p.Key)))
                {
                    // MonitorTag标签过滤
                    try
                    {
                        Log?.Debug($"点位值 {point.Key}:{point.Value.Target}");
                        // 提升机当前位置
                        if (point.Key.Equals(FormatTag(CurrentFloorPoint)))
                        {
                            // 获取缓存中电梯类
                            ElevatorDevice? device = center?.CacheElevatorDevice[Body?.WorkUnit!];
                            if (device != null)
                            {
                                // 设置电梯当前楼层
                                if (int.TryParse(point.Value.Target, out int currentFloor))
                                {
                                    device.CurrentFloor = currentFloor;
                                }
                            }
                        }
                        // 允许AGV进入轿厢
                        else if (point.Key.Equals(FormatTag(RequestAgvEnterPoint)) && ElevatorUtils.IsPlcValueEqual(point.Value.Target, "true"))
                        {
                            Dictionary<string, object> writePoints = new Dictionary<string, object>()
                            {
                                    { FormatTag(AgvEnteringPoint), true },
                                    { FormatTag(FromFloorPoint), 0 },
                                    { FormatTag($"{CallPoint}1"), false },
                                    { FormatTag($"{CallPoint}2"), false }
                            };
                            Log?.Debug($"PLCWrite{DbBlock} {JsonConvert.SerializeObject(writePoints)}");
                            plc?.Write(value, DbBlock,body: writePoints);
                            center?.taskProcessor.CallArrived(Body?.WorkUnit!);
                        }
                        // 运送中
                        else if (point.Key.Contains(FormatTag(AgvTransportingPoint)) && ElevatorUtils.IsPlcValueEqual(point.Value.Target, "true"))
                        {
                            Dictionary<string, object> writePoints = new Dictionary<string, object>()
                            {
                                    { FormatTag(AgvEnteringPoint), false }
                            };
                            Log?.Debug($"PLCWrite{DbBlock} {JsonConvert.SerializeObject(writePoints)}");
                            plc?.Write(value, DbBlock, body: writePoints);
                            center?._commandFactory.GetHandler("StartTransit").Handle(new string[] { "StartTransit", Body?.WorkUnit! });
                        }
                        // 到达运输楼层
                        else if (point.Key.Equals(FormatTag(RequestAgvComeOutPoint)) && ElevatorUtils.IsPlcValueEqual(point.Value.Target, "true"))
                        {
                            Dictionary<string, object> writePoints = new Dictionary<string, object>()
                            {
                                    { FormatTag(AgvComingOutPoint), true }
                            };
                            Log?.Debug($"PLCWrite{DbBlock} {JsonConvert.SerializeObject(writePoints)}");
                            plc?.Write(value, DbBlock, body: writePoints);

                            center?.taskProcessor.TransitArrived(Body?.WorkUnit!);
                        }
                        //运送完成
                        else if (point.Key.Equals(FormatTag(AgvTransportedPoint)) && ElevatorUtils.IsPlcValueEqual(point.Value.Target, "true"))
                        {
                            Dictionary<string, object> writePoints = new Dictionary<string, object>()
                            {
                                    { FormatTag(AgvUsingPoint), false },
                                    { FormatTag(AgvComeOutPoint), false },
                                    { FormatTag(AgvEnteredPoint), false }
                            };
                            Log?.Debug($"PLCWrite{DbBlock} {JsonConvert.SerializeObject(writePoints)}");
                            plc?.Write(value, DbBlock, body: writePoints);
                            center?.taskProcessor.SetWorkingStopStatus(Body?.WorkUnit!);
                        }
                        //复位电梯点位
                        else if (point.Key.Equals(FormatTag(ReSet)) && ElevatorUtils.IsPlcValueEqual(point.Value.Target, "true"))
                        {
                            ElevatorRest(value);
                            Task.Delay(5000).Wait();
                            center?.taskProcessor.RemoveCurrentJob(Body?.WorkUnit!);
                            center?.taskProcessor.SetWorkingStopStatus(Body?.WorkUnit!);
                        }
                    }
                    catch (Exception ex)
                    {
                        Log?.Error(ex.ToString());
                    }
                }                
            }
        }

        /// <summary>
        /// 步骤2：呼叫电梯写PLC
        /// </summary>
        /// <param name="jobID"></param>
        /// <param name="from"></param>
        /// <param name="to"></param>
        /// <returns></returns>
        public virtual bool CallElevatorPLC(string jobID, int from, int to)
        {
            Log?.Debug($"CallElevatorPLC {Body?.WorkUnit} {FormatTag(FromFloorPoint)} {FormatTag(AgvUsingPoint)}");
            try
            {
                //写plc呼叫电梯
                Dictionary<string, object> writePoints = new Dictionary<string, object>()
                {
                    { FormatTag(FromFloorPoint), from },
                    { FormatTag(AgvUsingPoint), true },
                    { FormatTag(CallPoint+to), false }
                };
                Log?.Debug($"PLCWrite{DbBlock} {JsonConvert.SerializeObject(writePoints)}");
                plc?.Write("", DbBlock, body: writePoints);

                Log?.Debug(Body?.WorkUnit + jobID + "呼叫电梯 from" + from + " to:" + to);
                return true;
            }
            catch (Exception ex)
            {
                Log?.Debug(Body?.WorkUnit + jobID + "呼叫电梯 from " + from + " to:" + to + "];失败，" + ex.Message);
            }
            return false;
        }

        /// <summary>
        /// 步骤2：呼叫电梯写PLC
        /// </summary>
        /// <param name="jobID"></param>
        /// <param name="from"></param>
        /// <param name="to"></param>
        /// <returns></returns>
        public virtual bool GoodsIntoComplatedPLC()
        {
            Dictionary<string, object> writePoints = new Dictionary<string, object>()
                {
                    { FormatTag(AgvEnteringPoint), false },
                    { FormatTag(AgvEnteredPoint), true }
                };
            Log?.Debug($"PLCWrite{DbBlock} {JsonConvert.SerializeObject(writePoints)}");
            plc?.Write("", DbBlock, body: writePoints);       
            return true;
        }

        public virtual bool ClosePLC()
        {
            Dictionary<string, object> writePoints = new Dictionary<string, object>()
                {
                    { FormatTag(AgvComingOutPoint), false },
                    { FormatTag(AgvComeOutPoint), true }
                };
            Log?.Debug($"PLCWrite{DbBlock} {JsonConvert.SerializeObject(writePoints)}");
            plc?.Write("", DbBlock, body: writePoints);
            return true;
        }

        public virtual bool Cancel()
        {
            Dictionary<string, object> writePoints = new Dictionary<string, object>()
                {
                    { FormatTag(AgvComingOutPoint), false },
                    { FormatTag(AgvComeOutPoint), true }
                };
            Log?.Debug($"PLCWrite{DbBlock} {JsonConvert.SerializeObject(writePoints)}");
            plc?.Write("", DbBlock, body: writePoints);
            return true;
        }

        /// <summary>
        /// 电梯复位
        /// </summary>
        public void ElevatorRest(object? value)
        {
            Dictionary<string, object> writePoints = new Dictionary<string, object>()
            {
                { FormatTag(FromFloorPoint), 0 },
                { FormatTag($"{CallPoint}1"), false },
                { FormatTag($"{CallPoint}2"), false },
                { FormatTag(AgvEnteringPoint), false },
                { FormatTag(AgvEnteredPoint), false },
                { FormatTag(AgvComingOutPoint), false },
                { FormatTag(AgvComeOutPoint), false },
                { FormatTag(AgvUsingPoint), false }
            };
            Log?.Debug($"PLCWrite{DbBlock} {JsonConvert.SerializeObject(writePoints)}");
            plc?.Write(value==null?"":value, DbBlock, body: writePoints);
        }
        #endregion

        #region 其他内部方法
        /// <summary>
        /// 格式化标签
        /// </summary>
        /// <param name="tag">标签</param>
        /// <returns>格式化标签</returns>
        private string FormatTag(string tag)
        {
            return string.IsNullOrEmpty(GroupTag) ? tag : $"{GroupTag}.{tag}";
        }
        #endregion
    }
}
