/*************************************************************************************
 * 文 件 名: ElevatorServiceCenterWorkUnit
 * 描    述: 电梯服务中心
 * 对外提供: 查询执行中任务，预约任务；预约电梯；取消预约电梯；取消执行中电梯任务；重试及异常处理；电梯设备状态；
 * 为遵循单一职责和可维护性，拆分：电梯调度中心作业单元，定时任务，电梯任务处理，三部分
 * 备    注: 电梯独立产线部署，完整电梯产线应包含（1个ElevatorServiceCenterWorkUnit，若干个ElevatorDeviceWorkUnit）
 * 创 建 者: clark.yang
 * 创建时间: 2024.12.24
 *************************************************************************************/

using CoreLibrary.Class;
using CoreLibrary.Interface;
using CoreLibrary.Models;
using Library.Linton.DaLian.Models;
using Library.Linton.DaLian.Repository;
using Library.Linton.Server.Elevator.Base;
using log4net;
using Newtonsoft.Json;
using System.Collections.Concurrent;

namespace Library.Linton.DaLian
{
    /// <summary>
    /// 电梯服务中心
    /// </summary>
    public class ElevatorServiceCenterWorkUnit : WorkUnit, IProcessing, IMessage,IPOST
    {
        #region 成员变量
        /// <summary>
        /// 委托发送消息事件
        /// </summary>
        public MessageDelegate? Message { get; set; }
        /// <summary>
        /// 定时任务管理
        /// </summary>
        private ElevatorTimerManager timerManager;
        /// <summary>
        /// 电梯任务处理
        /// </summary>
        public ElevatorTaskProcessor taskProcessor;
        /// <summary>
        /// 外部命令集工厂
        /// </summary>
        public readonly CommandFactory _commandFactory;
        /// <summary>
        /// 电梯信息缓存
        /// </summary>
        public ConcurrentDictionary<string, ElevatorDevice> CacheElevatorDevice { get; private set; } = new ConcurrentDictionary<string, ElevatorDevice>();
        /// <summary>
        /// 电梯任务缓存
        /// </summary>
        public ConcurrentDictionary<string, ElevatorTask> CacheElevatorTask { get; set; } = new ConcurrentDictionary<string, ElevatorTask>();
        /// <summary>
        /// 服务中心
        /// </summary>
        public Dictionary<string, ElevatorDeviceWorkUnit> Devices = new Dictionary<string, ElevatorDeviceWorkUnit>();        
        /// <summary>
        /// 上一步骤
        /// </summary>
        public string LastStep { get; set; } = string.Empty;
        /// <summary>
        /// 当前步骤
        /// </summary>
        public string CurrentStep { get; set; } = string.Empty;

        /// <summary>
        /// 电梯仓库
        /// </summary>
        public ElevatorDeviceRepository elevatorDeviceRepository { get; set; } = new ElevatorDeviceRepository();
        /// <summary>
        /// 电梯任务仓库
        /// </summary>
        public ElevatorTaskRepository elevatorTaskRepository { get; set; } = new ElevatorTaskRepository();

        /// <summary>
        /// 数据库组件
        /// </summary>
        private IDbComponent? dbComponent { get; set; }
        #endregion

        #region 生命周期钩子
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">作业单元</param>
        /// <param name="line">产线</param>
        /// <param name="log">日志</param>
        public ElevatorServiceCenterWorkUnit(IWorkUnit body, ProductLine line, ILog? log, MessageDelegate? sender = null) : base(body, line, log, sender) 
        {
            timerManager = new ElevatorTimerManager(this, Log);
            taskProcessor = new ElevatorTaskProcessor(this, Log);
            _commandFactory = new CommandFactory(this, Log);
        }

        /// <summary>
        /// 初始化 
        /// 电梯设备状态，从自动化中获取
        /// </summary>
        public override void Initial()
        {
            base.Initial();
            // 数据库组件
            dbComponent = Component["DB"] as IDbComponent;
            elevatorDeviceRepository.DB = dbComponent;
            elevatorTaskRepository.DB = dbComponent;            
        }

        /// <summary>
        /// 启动
        /// </summary>
        public override void Start()
        {
            if (IsActived) return;
            base.Start();

            taskProcessor.Initialize();
            CacheElevatorTask.Clear();
            // 电梯任务从数据库中初始化
            // 初始化任务，近6小时未完成，加入内存中
            List<ElevatorTask>? elevatorTasks = elevatorTaskRepository.GetRecode<ElevatorTask>("CreateTime >= NOW() - INTERVAL 6 HOUR and Status=0");
            if (elevatorTasks != null && elevatorTasks.Count > 0)
            {
                foreach (var task in elevatorTasks)
                {
                    if (!string.IsNullOrEmpty(task.TaskNo))
                    {
                        CacheElevatorTask[task.TaskNo] = task;
                    }
                }
            }

            timerManager.Start();
        }

        /// <summary>
        /// 停止
        /// </summary>
        public override void Stop()
        {
            timerManager.Stop();
            if (!IsActived) return;
            base.Stop();
        }
        #endregion

        #region 对外业务方法
        /// <summary>
        /// 查询信息
        /// </summary>
        /// <param name="args">参数</param>
        /// <returns>信息</returns>
        public override object Retrieve(string[] args)
        {
            if (args.Length == 0 || string.IsNullOrEmpty(args[0]))
            {
                return new ServiceResult { success=false,message="参数无效"};
            }
            Log?.Debug($"Retrieve {JsonConvert.SerializeObject(args)}");
            try
            {
                // 根据传入的第一个参数（命令名称）获得对应的命令处理器
                var commandHandler = _commandFactory.GetHandler(args[0]);
                // 使用命令处理器处理请求
                return commandHandler.Handle(args);
            }
            catch (Exception ex)
            {
                return new ServiceResult { success = false, message = ex.Message };
            }            
        }

        /// <summary>
        /// 处理外部Post调用
        /// </summary>
        /// <param name="args"></param>
        /// <returns></returns>
        public object OnPost(object args)
        {
            Log?.Debug("args");
            return 0;
        }
        #endregion
    }
}
