/*************************************************************************************
 * 文 件 名:Agvtask
 * 描    述:客户端创建任务实体
 * 创 建 者:clark.yang
 * 创建时间:2024.08.23
*************************************************************************************/

using SqlSugar;

namespace Library.Linton.Server.Models
{
    [SugarTable("Agvtask")]
    /// <summary>
    /// 客户端创建任务实体
    /// </summary>
    public class Agvtask
    {
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]//数据库是自增才配自增
        public int Id { get; set; }
        /// <summary>
        /// 任务编号
        /// </summary>
        public string JobId { get; set; } = "";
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
        /// AGV车编号
        /// </summary>
        public string? AgvNo { get; set; }
        /// <summary>
        /// 任务详情
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public IEnumerable<TaskDetail>? Details { get; set; }

        /// <summary>
        /// 任务详情序列化
        /// </summary>
        public string? DetailJson { get; set; }
        /// <summary>
        /// 产线编号
        /// </summary>
        public int Line { get; set; }
        /// <summary>
        /// 作业单元编号
        /// </summary>
        public string? WorkUnit { get; set; }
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
        /// 当前点位
        /// </summary>
        public string? CurrentPoint { get; set; }
        /// <summary>
        /// 当前方法
        /// </summary>
        public string? CurrentMethod { get; set; }
        /// <summary>
        /// 对应产线所在服务器IP
        /// </summary>
        public string? IP { get; set; }
        /// <summary>
        /// 对应产线所在服务器端口
        /// </summary>
        public int? Port { get; set; }
        /// <summary>
        /// 任务创建时间
        /// </summary>
        public DateTime? Created { get; set; }
        /// <summary>
        /// 任务最后更新时间
        /// </summary>
        public DateTime? LastUpdated { get; set; }
        /// <summary>
        /// 任务状态 1待处理 200成功 500失败
        /// </summary>
        public int? Status { get; set; }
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
    }
}
