using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using Newtonsoft.Json;
using SqlSugar;

namespace CoreLibrary.Component
{
    /// <summary>
    /// 海康AGV组件
    /// </summary>
    public class HikAGVComponent : HttpComponent
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public HikAGVComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

        /// <summary>
        /// 启动
        /// </summary>
        public override void Start()
        {
            base.Start();
        }

        public override void Stop()
        {
            base.Stop();
        }

        /// <summary>
        /// 重置
        /// </summary>
        public override void Reset()
        {
            base.Reset();
            //Initial();
        }

        private static long _sequence = 0L;

        private string GenerateUniqueKey()
        {
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); // 获取当前时间戳（毫秒）

            // 使用 Interlocked.Increment 来保证递增操作是原子的
            long sequence = Interlocked.Increment(ref _sequence) & 0xFFFF; // 循环到最大值后重新开始

            // 将时间戳和序列号组合成一个字符串
            return $"{timestamp:x}{sequence:x}";
        }

        /// <summary>
        /// 创建AGV任务
        /// </summary>
        /// <param name="body"></param>
        /// <returns></returns>
        public virtual AgvJob? CreateTask(WorkUnit? sender, AgvJob body)
        {
            if (string.IsNullOrEmpty(body.Creator))
            {
                body.Creator = $"{sender?.Body?.WorkUnit}_{sender?.Line?.Body?.Id}";
            }
            body.IP = sender?.Line?.Body?.IP;
            body.Port = sender?.Line?.Body?.Port;

            body.JobId = $"J{body.Creator}{GenerateUniqueKey()}";
            Log?.Info($"CreateTask From:{body.FromLocationNo} To:{body.ToLocationNo} BusinessId:{body.BusinessId} JobId:{body.JobId}");
            try
            {
                Newtonsoft.Json.Linq.JObject? jObject = Request(HttpMethod.Post, $"{Url}/AGV/CreateTask", body);
                if (IsOK(jObject))
                {
                    return body;
                }
                else
                {
                    Log?.Error(JsonConvert.SerializeObject(jObject));
                    State = "发起AGV异常";
                    // 异常发给作业单元
                    if (WorkUnit != null)
                    {
                        WorkUnit.State = State;
                    }
                    // 异常发给产线
                    if (Line != null)
                    {
                        Line.State = State;
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                Log?.Error(JsonConvert.SerializeObject(body));
                Log?.Error(ex.ToString());
                State = "发起AGV异常";
                // 异常发给作业单元
                if (WorkUnit != null)
                {
                    WorkUnit.State = State;
                }
                // 异常发给产线
                if (Line != null)
                {
                    Line.State = State;
                }
                return null;
            }         
        }

        /// <summary>
        /// 更新服务端Job
        /// </summary>
        /// <param name="body"></param>
        /// <returns></returns>
        public virtual bool Save(AgvJob body)
        {
            try
            {
                Log?.Info($"Save JobId:{body.JobId}");

                return IsOK(Request(HttpMethod.Post, $"{Url}/AGV/UpdateTask", body));
            }
            catch (Exception ex)
            {
                Log?.Error(JsonConvert.SerializeObject(body));
                Log?.Error(ex.ToString());
                State = "保存AGV异常";
                // 异常发给作业单元
                if (WorkUnit != null)
                {
                    WorkUnit.State = State;
                }
                // 异常发给产线
                if (Line != null)
                {
                    Line.State = State;
                }
                return false;
            }         
        }

        /// <summary>
        /// 继续AGV任务
        /// </summary>
        /// <param name="body"></param>
        /// <returns></returns>
        public virtual bool ContinueTask(ContinueTaskEntity body)
        {
            try
            {
                Log?.Info($"ContinueTask JobId:{body.JobId}");
                return IsOK(Request(HttpMethod.Post, $"{Url}/AGV/ContinueTask", body));
            }
            catch (Exception ex)
            {
                Log?.Error(JsonConvert.SerializeObject(body));
                Log?.Error(ex.ToString());
                State = "继续AGV异常";
                // 异常发给作业单元
                if (WorkUnit != null)
                {
                    WorkUnit.State = State;
                }
                // 异常发给产线
                if (Line != null)
                {
                    Line.State = State;
                }
                return false;
            }       
        }

        /// <summary>
        /// 取消AGV任务
        /// </summary>
        /// <param name="body"></param>
        /// <returns></returns>
        public virtual bool CancelTask(CancelTaskEntity body)
        {
            try
            {
                Log?.Info($"CancelTask JobId:{body.JobId}");
                return IsOK(Request(HttpMethod.Post, $"{Url}/AGV/CancelTask", body));
            }
            catch (Exception ex)
            {
                Log?.Error(JsonConvert.SerializeObject(body));
                Log?.Error(ex.ToString());
                State = "取消AGV异常";
                // 异常发给作业单元
                if (WorkUnit != null)
                {
                    WorkUnit.State = State;
                }
                // 异常发给产线
                if (Line != null)
                {
                    Line.State = State;
                }
                return false;
            }           
        }        
    }

    public class AgvJob
    {
        [SugarColumn(ColumnName = "JobID", IsPrimaryKey = true, ColumnDescription = "任务ID")]
        public string JobId { get; set; } = string.Empty;

        [SugarColumn(ColumnName = "AgvNo", ColumnDescription = "agv编号")]
        public string? AgvNo { get; set; }

        [SugarColumn(ColumnName = "FromLocationNo", ColumnDescription = "起点")]
        public string? FromLocationNo { get; set; }

        [SugarColumn(ColumnName = "ToLocationNo", ColumnDescription = "终点")]
        public string? ToLocationNo { get; set; }

        [SugarColumn(ColumnName = "Creator", ColumnDescription = "任务创建者")]
        public string? Creator { get; set; }

        [SugarColumn(ColumnName = "CreateTime", ColumnDescription = "创建时间")]
        public DateTime? CreateTime { get; set; }

        [SugarColumn(ColumnName = "CurrentPosition", ColumnDescription = "当前agv位置")]
        public string? CurrentPosition { get; set; }

        [SugarColumn(ColumnName = "CurrentMethod", ColumnDescription = "agv上报状态")]
        public string? CurrentMethod { get; set; }

        [SugarColumn(ColumnName = "ReportTime", ColumnDescription = "反馈时间")]
        public DateTime? ReportTime { get; set; }

        [SugarColumn(ColumnName = "Message", Length = 400, ColumnDescription = "备注消息")]
        public string? Message { get; set; }

        [SugarColumn(ColumnName = "ContainerNo", Length = 50, ColumnDescription = "载具编号")]
        public string? ContainerNo { get; set; }

        /// <summary>
        /// 任务模板
        /// </summary>
        public string? TaskType { get; set; }

        /// <summary>
        /// 任务详情
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public List<TaskDetail>? Details { get; set; }

        /// <summary>
        /// 任务详情序列化
        /// </summary>
        public string? DetailJson { get; set; }
        /// <summary>
        /// 备注信息1
        /// </summary>
        public string? Remark1 { get; set; }
        /// <summary>
        /// 备注信息2
        /// </summary>
        public string? Remark2 { get; set; }
        /// <summary>
        /// 备注信息3
        /// </summary>
        public string? Remark3 { get; set; }
        /// <summary>
        /// 备注信息4
        /// </summary>
        public string? Remark4 { get; set; }
        /// <summary>
        /// 备注信息5
        /// </summary>
        public string? Remark5 { get; set; }
        /// <summary>
        /// 任务状态 1待处理 200成功 500失败
        /// </summary>
        public int? Status { get; set; }
        /// <summary>
        /// 对应产线所在服务器IP
        /// </summary>
        public string? IP { get; set; }
        /// <summary>
        /// 对应产线所在服务器端口
        /// </summary>
        public int? Port { get; set; }
        /// <summary>
        /// 一般存放redis key
        /// </summary>
        public string? BusinessId {  get; set; }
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

        public AgvJob? Job { get; set; }

        public string? Json { get; set; }
    }

    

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
    /// 用于复杂任务，A->B,B->C,C->D
    /// </summary>
    public class TaskDetail
    {
        /// <summary>
        /// 点位
        /// </summary>
        public string? Point { get; set; }
        /// <summary>
        /// AGV事件
        /// </summary>
        public string? Method { get; set; }
        /// <summary>
        /// 回调方法名
        /// </summary>
        public string? CallBackMethod { get; set; }

        public DateTime? ReportTime { get; set; }
        /// <summary>
        /// 执行过(幂等)
        /// </summary>
        public int Executed { get; set; } = 0;
    }
}
