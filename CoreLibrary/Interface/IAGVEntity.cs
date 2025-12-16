namespace CoreLibrary.Interface
{
    /// <summary>
    /// AGV创建任务实体接口
    /// </summary>
    public interface ICreateTaskEntity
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

        /// <summary>
        /// AGV编号
        /// </summary>
        public string? AgvNo { get; set; }

        //public List<ITaskDetail>? Details { get; set; }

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
        public string? Container {  get; set; }
        public string? CurrentPoint { get; set; }
        public string? CurrentMethod { get; set; }
        public string? IP { get; set; }
        public int? Port { get; set; }
    }

    /// <summary>
    /// 客户端取消任务实体
    /// </summary>
    public interface ICancelTaskEntity
    {
        /// <summary>
        /// 任务编号
        /// </summary>
        public string? JobId { get; set; }
    }

    /// <summary>
    /// 客户端继续任务实体
    /// </summary>
    public interface IContinueTaskEntity
    {
        /// <summary>
        /// 任务编号
        /// </summary>
        public string? JobId { get; set; }
    }

    /// <summary>
    /// 用于复杂任务，A->B,B->C,C->D
    /// </summary>
    public interface ITaskDetail
    {
        /// <summary>
        /// 点位
        /// </summary>
        public string? Point { get; set; }
        /// <summary>
        /// AGV事件
        /// </summary>
        public string? Method {  get; set; }
        /// <summary>
        /// 回调方法名
        /// </summary>
        public string? CallBackMethod {  get; set; }

        public DateTime? ReportTime { get; set; }
        /// <summary>
        /// 执行完毕
        /// </summary>
        public int Executed { get; set; }
    }
}
