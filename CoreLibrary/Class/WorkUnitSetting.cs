using CoreLibrary.Interface;

namespace CoreLibrary.Class
{
    /// <summary>
    /// 作业单元配置
    /// </summary>
    public class WorkUnitSetting
    {
        /// <summary>
        /// 结构体
        /// </summary>
        public IWorkUnitSetting? Body { get; set; }

        /// <summary>
        /// 作业单元
        /// </summary>
        public WorkUnit? WorkUnit { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        public WorkUnitSetting() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="workUnit">作业单元</param>
        public WorkUnitSetting(IWorkUnitSetting body, WorkUnit? workUnit)
        {
            // 结构体
            Body = body;
            // 作业单元
            WorkUnit = workUnit;
        }
    }
}
