using CoreLibrary.Component;
using Library.Linton.Server.Models;
using log4net;

namespace Library.Linton.Server.AGV.Base.Command
{
    public class CommandContinue : CommandHandler
    {
        AgvServiceCenterWorkUnit center;
        ILog? log;

        public CommandContinue(AgvServiceCenterWorkUnit center, ILog? log)
        {
            this.center = center;
            this.log = log;
        }

        public override HandleResponse Run(string? args)
        {
            ContinueTaskEntity agvtask = new ContinueTaskEntity();
            // 异步转同步
            HandleResponse res = center.commandService.ContinueTask(agvtask).GetAwaiter().GetResult();
            return res;
        }
    }
}
