using Library.Linton.Server.Models;
using log4net;
using Newtonsoft.Json;

namespace Library.Linton.Server.AGV.Base.Command
{
    public class CommandReplayTrace : CommandHandler
    {
        AgvServiceCenterWorkUnit center;
        ILog? log;

        public CommandReplayTrace(AgvServiceCenterWorkUnit center, ILog? log)
        {
            this.center = center;
            this.log = log;
        }

        public override HandleResponse Run(string? args)
        {
            List<int>? param = JsonConvert.DeserializeObject<List<int>>(args);
            // 异步转同步
            HandleResponse res = center.agvService.TraceReplay(param).GetAwaiter().GetResult();
            return res;
        }
    }
}
