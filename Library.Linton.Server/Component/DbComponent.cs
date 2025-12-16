using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;

namespace Library.Linton.DaLian
{
    /// <summary>
    /// 数据库组件
    /// </summary>
    public class DbComponent : CoreLibrary.Component.DbComponent
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        public DbComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public DbComponent(IComponent body, CoreLibrary.Class.ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }
    }
}
