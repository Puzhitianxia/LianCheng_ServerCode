using Library.Linton.Server.Models;
using log4net;
using Newtonsoft.Json;

namespace Library.Linton.Server.AGV.Base.Command
{
    public class CommandListTrace : CommandHandler
    {
        AgvServiceCenterWorkUnit center;
        ILog? log;

        public CommandListTrace(AgvServiceCenterWorkUnit center, ILog? log)
        {
            this.center = center;
            this.log = log;
        }

        public override HandleResponse Run(string? args)
        {
            TraceRequest? param = JsonConvert.DeserializeObject<TraceRequest>(args);
            // 异步转同步
            HandleResponse res = center.agvService.Trace(param).GetAwaiter().GetResult();
            return res;
        }
    }
}
