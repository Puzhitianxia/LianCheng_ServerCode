using Library.Linton.Server.Models;
using log4net;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library.Linton.Server.AGV.Base.Command
{
    public class CommandAnalysis : CommandHandler
    {
        AgvServiceCenterWorkUnit center;
        ILog? log;

        public CommandAnalysis(AgvServiceCenterWorkUnit center, ILog? log)
        {
            this.center = center;
            this.log = log;
        }

        public override HandleResponse Run(string? args)
        {
            RequestAgvJob? param = JsonConvert.DeserializeObject<RequestAgvJob>(args);
            // 异步转同步
            HandleResponse res = center.agvService.DataAnalysis(param).GetAwaiter().GetResult();
            return res;
        }
    }
}
