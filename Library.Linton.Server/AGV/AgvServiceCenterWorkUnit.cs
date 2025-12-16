/*************************************************************************************
 * 文 件 名: AgvServiceCenterWorkUnit
 * 描    述: AGV服务中心(以一个实例运行)
 * 对外提供: 查询执行中任务，发起任务，取消任务，任务继续
 * 创 建 者: clark.yang
 * 创建时间: 2025.1.7
 *************************************************************************************/

using CoreLibrary.Class;
using CoreLibrary.Interface;
using CoreLibrary.Models;
using Library.Linton.Server.AGV.Base;
using Library.Linton.Server.AGV.Repository.Impl;
using Library.Linton.Server.AGV.Repository.Interface;
using Library.Linton.Server.AGV.Service.Impl;
using Library.Linton.Server.AGV.Service.Interface;
using Library.Linton.Server.Models;
using log4net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Library.Linton.Server.AGV
{
    /// <summary>
    /// AGV服务中心
    /// </summary>
    public class AgvServiceCenterWorkUnit : WorkUnit, IMessage, IPOST
    {
        #region 成员变量
        /// <summary>
        /// 委托发送消息事件
        /// </summary>
        public MessageDelegate? Message { get; set; }
        /// <summary>
        /// 外部命令集工厂
        /// </summary>
        public readonly CommandFactory _commandFactory;
        /// <summary>
        /// 定时任务管理
        /// </summary>
        private AgvTimerManager timerManager;
        /// <summary>
        /// 客户端调用AGV服务接口
        /// </summary>
        public IAgvService agvService;
        /// <summary>
        /// 通用服务
        /// </summary>
        public IAGVCommandService commandService;
        /// <summary>
        /// 数据库组件
        /// </summary>
        //public IDbComponent? dbComponent { get; set; }

        public ICacheRepository cacheRepository { get; set; }
        public IEntityBaseRepository<Agvtask> agvtaskRepo { get; set; }
        public IEntityBaseRepository<Agvtrace> agvtraceRepo { get; set; }
        #endregion

        #region 生命周期函数        
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">作业单元</param>
        /// <param name="line">产线</param>
        /// <param name="log">日志</param>
        public AgvServiceCenterWorkUnit(IWorkUnit body, ProductLine line, ILog? log, MessageDelegate? sender = null) : base(body, line, log, sender)
        {
            cacheRepository = new CacheConcurrentRepository();
            agvtaskRepo = new EntityBaseRepository<Agvtask>();
            agvtraceRepo = new EntityBaseRepository<Agvtrace>();
            agvService = new AgvService(cacheRepository, agvtaskRepo, agvtraceRepo, log);
            commandService = new HikAgvCommandService(cacheRepository, agvtaskRepo, agvtraceRepo, log);
            timerManager = new AgvTimerManager(this,log, agvService);
            _commandFactory = new CommandFactory(this, log);
        }

        /// <summary>
        /// 初始化
        /// agv任务从数据库中初始化
        /// </summary>
        public override void Initial()
        {
            base.Initial();
            if (Body is not null && Body.WorkUnitSetting is not null)
            {
                // 配置文件
                AGVSettings aGVSettings = new AGVSettings();           
                // 标签组
                WorkUnitSetting? setting = GetWorkUnitSetting("AGVOverTime");
                if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                {
                    aGVSettings.AGVOverTime = int.Parse(setting.Body!.Value);
                }
                setting = GetWorkUnitSetting("ThirdPart");
                if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                {
                    aGVSettings.ThirdPart = setting.Body!.Value;
                }
                setting = GetWorkUnitSetting("ThirdPartUrl");
                if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                {
                    aGVSettings.ThirdPartUrl = setting.Body!.Value;
                }                
                //setting = GetWorkUnitSetting("BtoC");
                //if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                //{
                //    aGVSettings.BtoC = setting.Body!.Value;
                //}                
                AgvUtils.AGVSettings = aGVSettings;
            }
            // 数据库组件
            IDbComponent? dbComponent = Component["DB"] as IDbComponent;
            agvtaskRepo.SetDB(dbComponent!);
        }

        /// <summary>
        /// 启动
        /// </summary>
        public override void Start()
        {
            if (IsActived) return;
            base.Start();

            // 初始化方法不能执行DB，在此处处理
            // 清缓存，重新载入
            agvService.Init();            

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

        #region 对外提供方法
        /// <summary>
        /// 处理外部Post调用一般提供给RCS，MES等对接系统，输入输出完全自定义，下游系统也可调用
        /// </summary>
        /// <param name="args"></param>
        /// <returns></returns>
        public object OnPost(object args)
        {
            // callback此处可能无法自定义回调使用此处
            // 处理全部请求 JObject
            string callBackJson = JsonConvert.SerializeObject(args);
            Log?.Debug($"OnPost {callBackJson}");

            JObject? request = args as JObject;
            // AGV相关
            if (request != null && request.ContainsKey("CurrentPositon"))
            {
                HandleResponse res = commandService.AgvCallBack(callBackJson).GetAwaiter().GetResult();
                return res;
            }
            else if (request != null && request.ContainsKey("Method"))
            {
                try
                {
                    // 根据传入的第一个参数（命令名称）获得对应的命令处理器
                    var commandHandler = _commandFactory.GetHandler($"{request.GetValue("Method")}");
                    // 使用命令处理器处理请求
                    return commandHandler.Handle(JsonConvert.SerializeObject(request.GetValue("Data")));
                }
                catch (Exception ex)
                {
                    Log?.Error($"{ex.ToString()}");
                    return new HandleResponse { StatusCode = 500, Message = ex.Message };
                }
            }
            return new HandleResponse();
        }

        /// <summary>
        /// 处理外部Retrieve调用
        /// </summary>
        /// <param name="args">第一个参数方法名，第二个参数为方法入参</param>
        /// <returns></returns>
        public override object Retrieve(string[] args)
        {
            Log?.Debug("args");
            // 其他还在此处编写
            // 开闭原则处理每项业务方法
            if (args != null && args.Length>0 && string.IsNullOrEmpty(args[0]))
            {                
                return new HandleResponse();
            }
            else
            {
                return new HandleResponse { StatusCode = 400, Message = "Method null" };
            }
        }
        #endregion
    }
}
