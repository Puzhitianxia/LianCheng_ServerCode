using CoreLibrary.Component;
using Library.Linton.Server.Models;
using log4net;

namespace Library.Linton.Server.AGV.Base.Command
{
    public class CommandCancel : CommandHandler
    {
        AgvServiceCenterWorkUnit center;
        ILog? log;

        public CommandCancel(AgvServiceCenterWorkUnit center, ILog? log)
        {
            this.center = center;
            this.log = log;
        }

        public override HandleResponse Run(string? args)
        {
            CancelTaskEntity agvtask = new CancelTaskEntity();
            // 异步转同步
            HandleResponse res = center.commandService.CancelTask(agvtask).GetAwaiter().GetResult();
            return res;
        }
    }
}
