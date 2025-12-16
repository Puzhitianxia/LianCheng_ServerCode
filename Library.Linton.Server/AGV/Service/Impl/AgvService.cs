/*************************************************************************************
 * 文件名: AgvService
 * 描述: AGV基础服务（初始化，修改，查询）
 * 创建者: clark.yang
 * 创建时间: 2024.08.23
 *************************************************************************************/

using Library.Linton.Server.AGV.Repository.Interface;
using Library.Linton.Server.AGV.Service.Interface;
using Library.Linton.Server.Models;
using log4net;

namespace Library.Linton.Server.AGV.Service.Impl
{
    /// <summary>
    /// AGV基础服务
    /// </summary>
    public class AgvService : IAgvService
    {
        ILog? Log { get; set; }
        ICacheRepository cacheRepository;
        IEntityBaseRepository<Agvtask> agvtaskrepo;
        IEntityBaseRepository<Agvtrace> agvtracerepo;
        public AgvService(ICacheRepository cacheRepository, IEntityBaseRepository<Agvtask> agvtaskrepo, IEntityBaseRepository<Agvtrace> agvtracerepo, ILog? log)
        {
            Log = log;
            this.agvtaskrepo = agvtaskrepo;
            this.agvtracerepo = agvtracerepo;
            this.cacheRepository = cacheRepository;
        }

        public void CleanAgvJobs()
        {
            throw new NotImplementedException();
        }

        public Task<HandleResponse> Clear()
        {
            throw new NotImplementedException();
        }

        public Task<HandleResponse> DataAnalysis(RequestAgvJob request)
        {
            throw new NotImplementedException();
        }

        public Task<HandleResponse> Delete(List<string> jobs)
        {
            throw new NotImplementedException();
        }

        public Task<HandleResponse> History(RequestAgvJob request)
        {
            throw new NotImplementedException();
        }

        public async Task<bool> Init()
        {
            try
            {
                // 计算超时时间
                string timeout = DateTime.Now.AddMinutes(-1 * AgvUtils.AGVSettings.AGVOverTime).ToString("yyyy-MM-dd HH:mm:ss");
                // 执行查询操作，获取创建时间在超时时间之后的任务记录
                List<object>? record =
                await agvtaskrepo.GetDB().GetRecodeAsync("Agvtask", $"Created>{timeout} and CurrentMethod !='Finish' and CurrentMethod !='Cancel'");
                List<Agvtask>? createTasks = null;
                if (record != null)
                {
                    // 将查询结果转换为AGV任务实体列表
                    createTasks =
                    agvtaskrepo.GetDB().ConvertTo<Agvtask>(record);              
                }
                List<Agvtask> temp = Filter(createTasks);
                Log?.Info($"Init Count={temp.Count}");
                // 对任务列表进行过滤后初始化到缓存中
                cacheRepository.Init(temp);
            }
            catch (Exception ex)
            {
                Log?.Error(ex.ToString());
            }
            return true;
        }

        /// <summary>
        /// 清洗需要初始化到内存的任务列表
        /// 1. 未完成的任务
        /// 2. 任务出现多次时取最后一次记录
        /// 3. 任务发起时间距今小于360分钟
        /// </summary>
        /// <param name="list">原始任务列表</param>
        /// <returns>过滤后的任务列表</returns>
        private List<Agvtask> Filter(List<Agvtask>? list)
        {
            if (list == null)
            {
                return new List<Agvtask>();
            }

            // 用于判断任务是否重复出现
            HashSet<string> hashset = new HashSet<string>();
            HashSet<string> taskSet = new HashSet<string>();
            List<Agvtask> newList = new List<Agvtask>();

            // 反转列表以确保获取最新的记录，非常重要，如果同一任务ID出现多次以最后一次为准

            list.Reverse();
            foreach (var item in list)
            {
                // 检查任务ID是否为空且未在哈希集中存在，并且任务仍在运行
                if (!string.IsNullOrEmpty(item.JobId))
                {
                    if (!taskSet.Contains(item.JobId))
                    {
                        taskSet.Add(item.JobId);
                        if (!hashset.Contains(item.JobId) && cacheRepository.CheckJobRunning(item))
                        {
                            // 将任务ID添加到哈希集中以避免重复
                            hashset.Add(item.JobId);
                            // 将任务添加到新列表中
                            newList.Add(item);
                        }
                    }
                }
            }
            return newList;
        }

        public Task<HandleResponse> List(RequestAgvJob request)
        {
            throw new NotImplementedException();
        }

        public Task<HandleResponse> Trace(TraceRequest request)
        {
            throw new NotImplementedException();
        }

        public Task<HandleResponse> TraceReplay(List<int> traces)
        {
            throw new NotImplementedException();
        }

        public Task<HandleResponse> Update(Agvtask entity)
        {
            throw new NotImplementedException();
        }
    }
}
