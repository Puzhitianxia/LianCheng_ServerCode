using Library.Linton.Server.Models;
using log4net;

namespace Library.Linton.Server.AGV.Base.Command
{
    public class CommandDeleteTask : CommandHandler
    {
        AgvServiceCenterWorkUnit center;
        ILog? log;

        public CommandDeleteTask(AgvServiceCenterWorkUnit center, ILog? log)
        {
            this.center = center;
            this.log = log;
        }

        public override HandleResponse Run(string? args)
        {
            // 异步转同步
            HandleResponse res = center.agvService.Delete(new List<string> { args }).GetAwaiter().GetResult();
            return res;
        }
    }
}
