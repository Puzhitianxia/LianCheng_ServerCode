using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using Newtonsoft.Json;
using SignalRHelper;

namespace CoreLibrary.Component
{
    /// <summary>
    /// 客户端取消任务实体
    /// </summary>
    public class CancelTaskEntity
    {
        /// <summary>
        /// 任务编号
        /// </summary>
        public string? JobId { get; set; }
    }

    /// <summary>
    /// 客户端继续任务实体
    /// </summary>
    public class ContinueTaskEntity
    {
        /// <summary>
        /// 任务编号
        /// </summary>
        public string? JobId { get; set; }
    }

    /// <summary>
    /// 客户端创建任务实体
    /// </summary>
    public class CreateTaskEntity
    {
        /// <summary>
        /// 任务编号
        /// </summary>
        public string? JobId { get; set; }
        /// <summary>
        /// 起点
        /// </summary>
        public string? FromPoint { get; set; }
        /// <summary>
        /// 终点
        /// </summary>
        public string? ToPoint { get; set; }
        /// <summary>
        /// 任务模板
        /// </summary>
        public string? TaskType { get; set; }

        public string? AgvNo { get; set; }

        public List<TaskDetail>? Details { get; set; }
        /// <summary>
        /// 产线编号
        /// </summary>
        public int? Line { get; set; }
        /// <summary>
        /// 作业单元编号
        /// </summary>
        public string? WorkUnit { get; set; }
        public string? Remark1 { get; set; }
        public string? Remark2 { get; set; }
        public string? Remark3 { get; set; }
        public string? Remark4 { get; set; }
        public string? Remark5 { get; set; }
        public string? CurrentPoint { get; set; }
        public string? CurrentMethod { get; set; }
    }

    /// <summary>
    /// 用于复杂任务，A->B,B->C,C->D
    /// </summary>
    public class TaskDetail
    {
        /// <summary>
        /// 起点
        /// </summary>
        public string? Point { get; set; }
    }

    /// <summary>
    /// 通用AGV回调实体
    /// </summary>
    public class HikCallBackEntity
    {
        /// <summary>
        /// 当前点位
        /// </summary>
        public string? CurrentPosition { get; set; }
        /// <summary>
        /// 当前方法
        /// </summary>
        public string? Method { get; set; }
        /// <summary>
        /// 任务编号
        /// </summary>
        public string? JobId { get; set; }

        public CreateTaskEntity? Job { get; set; }
    }

    public class HikAGVSingalRComponent : HttpComponent
    {
        public Action<HikCallBackEntity>? callback;

        /// <summary>
        /// AGV回调模块
        /// </summary>
        private AGV aGV = new AGV();

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public HikAGVSingalRComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

        /// <summary>
        /// 启动
        /// </summary>
        public override void Start()
        {
            base.Start();

            Action<string> action = CallBack;
            // 启动SignalR,与服务端通信建立连接     
            aGV.Start($"{Url}/AGVHub", Line?.Body?.Id, WorkUnit?.Body?.WorkUnit, action);
        }

        public override void Stop()
        {
            base.Stop();
            aGV.Stop();
        }

        /// <summary>
        /// 重置
        /// </summary>
        public override void Reset()
        {
            base.Reset();
            Initial();
        }

        /// <summary>
        /// 创建AGV任务
        /// </summary>
        /// <param name="body"></param>
        /// <returns></returns>
        public bool CreateTask(CreateTaskEntity body)
        {
            body.JobId = $"J{DateTime.Now.ToString("yyyyMMddHHmmssfff")}";
            body.Line = Line?.Body?.Id;
            body.WorkUnit = WorkUnit?.Body?.WorkUnit;

            return IsOK(Request(HttpMethod.Post, $"{Url}/AGV/CreateTask", body));
        }

        /// <summary>
        /// 更新服务端Job
        /// </summary>
        /// <param name="body"></param>
        /// <returns></returns>
        public bool Save(CreateTaskEntity body)
        {
            return IsOK(Request(HttpMethod.Post, $"{Url}/AGV/UpdateTask", body));
        }

        /// <summary>
        /// 继续AGV任务
        /// </summary>
        /// <param name="body"></param>
        /// <returns></returns>
        public bool ContinueTask(ContinueTaskEntity body)
        {
            return IsOK(Request(HttpMethod.Post,$"{Url}/AGV/ContinueTask", body));
        }

        /// <summary>
        /// 取消AGV任务
        /// </summary>
        /// <param name="body"></param>
        /// <returns></returns>
        public bool CancelTask(CancelTaskEntity body)
        {
            return IsOK(Request(HttpMethod.Post,$"{Url}/AGV/CancelTask", body));
        }

        /// <summary>
        /// 回调方法
        /// </summary>
        public virtual void CallBack(string msg)
        {
            Log?.Info(msg);
            HikCallBackEntity? commonCallBackEntity = JsonConvert.DeserializeObject<HikCallBackEntity>(msg);
            if (callback!=null)
            callback(commonCallBackEntity!);
        }
    }
}
