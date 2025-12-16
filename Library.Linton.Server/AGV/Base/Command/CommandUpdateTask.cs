using Library.Linton.Server.Models;
using log4net;

namespace Library.Linton.Server.AGV.Base.Command
{
    public class CommandUpdateTask : CommandHandler
    {

        AgvServiceCenterWorkUnit center;
        ILog? log;

        public CommandUpdateTask(AgvServiceCenterWorkUnit center, ILog? log)
        {
            this.center = center;
            this.log = log;
        }

        public override HandleResponse Run(string? args)
        {
            Agvtask agvtask = new Agvtask();
            // 异步转同步
            HandleResponse res = center.commandService.UpdateTask(agvtask).GetAwaiter().GetResult();
            return res;
        }
    }
}
