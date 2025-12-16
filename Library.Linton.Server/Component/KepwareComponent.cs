using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;

namespace Library.Linton.DaLian
{
    /// <summary>
    /// Kepware连接组件
    /// </summary>
    public class KepwareComponent : OpcUaComponent
    {
        /// <summary>
        /// 忽略标签
        /// </summary>
        private List<string>? exceptTag { get; set; } = new List<string>()
        {
            "_DataLogger",
            "_CommunicationSerialization",
            "_Statistics",
            "_System"
        };

        /// <summary>
        /// 构造函数
        /// </summary>
        public KepwareComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public KepwareComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

        /// <summary>
        /// 初始化
        /// </summary>
        public override void Initial()
        {
            base.Initial();

            if (ExceptTag == null)
            {
                ExceptTag = exceptTag;
            }
        }
    }
}
