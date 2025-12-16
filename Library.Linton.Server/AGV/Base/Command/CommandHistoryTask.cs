using Library.Linton.Server.Models;
using log4net;
using Newtonsoft.Json;

namespace Library.Linton.Server.AGV.Base.Command
{
    public class CommandHistoryTask : CommandHandler
    {
        AgvServiceCenterWorkUnit center;
        ILog? log;

        public CommandHistoryTask(AgvServiceCenterWorkUnit center, ILog? log)
        {
            this.center = center;
            this.log = log;
        }

        public override HandleResponse Run(string? args)
        {
            RequestAgvJob? param = JsonConvert.DeserializeObject<RequestAgvJob>(args);
            // 异步转同步
            HandleResponse res = center.agvService.History(param).GetAwaiter().GetResult();
            return res;
        }
    }
}
