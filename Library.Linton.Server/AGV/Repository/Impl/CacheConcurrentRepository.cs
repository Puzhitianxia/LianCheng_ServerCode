/*************************************************************************************
 * 文件名: CacheConcurrentRepository
 * 描述: 任务缓存，所有操作均需加锁
 * 创建者: clark.yang
 * 创建时间: 2024.10.12
 *************************************************************************************/

using Library.Linton.Server.AGV.Repository.Interface;
using Library.Linton.Server.Models;
using Newtonsoft.Json;
using System.Collections.Concurrent;

namespace Library.Linton.Server.AGV.Repository.Impl
{
    /// <summary>
    /// 任务缓存(单例模式注册服务，保存进行中的AGV任务，如果任务进行中超过6小时，视为异常，从列表移除)
    /// </summary>
    public class CacheConcurrentRepository : ICacheRepository
    {
        /// <summary>
        /// 任务列表
        /// </summary>
        public ConcurrentDictionary<string, Agvtask> AgvJobs = new ConcurrentDictionary<string, Agvtask>();
        /// <summary>
        /// 上次同步后是否发生变化，已弃用此字段
        /// </summary>
        public bool IsChanged = false;

        /// <summary>
        /// 添加任务
        /// </summary>
        /// <param name="entity"></param>
        public bool Create(Agvtask entity)
        {
            return AgvJobs.TryAdd(entity.JobId, entity);
        }

        /// <summary>
        /// 修改任务
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        public Agvtask Update(Agvtask entity)
        {
            if (AgvJobs.ContainsKey(entity.JobId))
            {
                Agvtask query = AgvJobs[entity.JobId];
                // 仅更新有效属性
                if (!string.IsNullOrEmpty(entity.CurrentMethod))
                {
                    query.CurrentMethod = entity.CurrentMethod;
                }
                if (!string.IsNullOrEmpty(entity.CurrentPoint))
                {
                    query.CurrentPoint = entity.CurrentPoint;
                }
                if (entity.Status != null && entity.Status != 0)
                {
                    query.Status = entity.Status;
                }
                if (entity.Line != 0)
                {
                    query.Line = entity.Line;
                }
                if (!string.IsNullOrEmpty(entity.WorkUnit))
                {
                    query.WorkUnit = entity.WorkUnit;
                }
                if (!string.IsNullOrEmpty(entity.FromPoint))
                {
                    query.FromPoint = entity.FromPoint;
                }
                if (!string.IsNullOrEmpty(entity.ToPoint))
                {
                    query.ToPoint = entity.ToPoint;
                }
                if (!string.IsNullOrEmpty(entity.Remark1))
                {
                    query.Remark1 = entity.Remark1;
                }
                if (!string.IsNullOrEmpty(entity.Remark2))
                {
                    query.Remark2 = entity.Remark2;
                }
                if (!string.IsNullOrEmpty(entity.Remark3))
                {
                    query.Remark3 = entity.Remark3;
                }
                if (!string.IsNullOrEmpty(entity.Remark4))
                {
                    query.Remark4 = entity.Remark4;
                }
                if (!string.IsNullOrEmpty(entity.Remark5))
                {
                    query.Remark5 = entity.Remark5;
                }
                query.LastUpdated = entity.LastUpdated;
                IsChanged = true;
                return query;
            }

            return entity;
        }

        /// <summary>
        /// 删除任务
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        public int Delete(Agvtask entity)
        {
            return AgvJobs.TryRemove(entity.JobId, out var removedValue) ? 1 : 0;
        }
        /// <summary>
        /// 清空
        /// </summary>
        public void Clear()
        {
            AgvJobs.Clear();
        }

        /// <summary>
        /// 批量删除
        /// </summary>
        /// <param name="jobs"></param>
        /// <returns></returns>
        public int Delete(List<string> jobs)
        {
            foreach (var job in jobs)
            {
                if (!string.IsNullOrEmpty(job))
                {
                    _ = AgvJobs.TryRemove(job, out var removedValue);
                }
            }
            return 1;
        }
        /// <summary>
        /// 获取任务详情
        /// </summary>
        /// <param name="JobId"></param>
        /// <returns></returns>
        public Agvtask? Get(string JobId)
        {
            _ = AgvJobs.TryGetValue(JobId, out Agvtask? value);
            return value;
        }

        /// <summary>
        /// 获取任务列表
        /// </summary>
        /// <returns></returns>
        public (List<Agvtask>, int) List(RequestAgvJob request)
        {

            IEnumerable<Agvtask> query = from kvp in AgvJobs
                                         orderby kvp.Value.Created
                                         select kvp.Value;
            // 任务编号
            if (!string.IsNullOrEmpty(request.JobId))
            {
                query = query.Where(_ => _.JobId == request.JobId);
            }
            // 起点
            if (!string.IsNullOrEmpty(request.FromPoint))
            {
                query = query.Where(_ => _.FromPoint == request.FromPoint);
            }
            // 终点
            if (!string.IsNullOrEmpty(request.ToPoint))
            {
                query = query.Where(_ => _.ToPoint == request.ToPoint);
            }
            // 任务模板
            if (!string.IsNullOrEmpty(request.TaskType))
            {
                query = query.Where(_ => _.TaskType == request.TaskType);
            }
            // AGV编号
            if (!string.IsNullOrEmpty(request.AgvNo))
            {
                query = query.Where(_ => _.AgvNo == request.AgvNo);
            }
            // 产线
            if (request.Line != 0)
            {
                query = query.Where(_ => _.Line == request.Line);
            }
            // 作业单元
            if (!string.IsNullOrEmpty(request.WorkUnit))
            {
                query = query.Where(_ => _.WorkUnit == request.WorkUnit);
            }
            // 当前点
            if (!string.IsNullOrEmpty(request.CurrentPoint))
            {
                query = query.Where(_ => _.CurrentPoint == request.CurrentPoint);
            }
            // 当前方法
            if (!string.IsNullOrEmpty(request.CurrentMethod))
            {
                query = query.Where(_ => _.CurrentMethod == request.CurrentMethod);
            }
            // IP
            if (!string.IsNullOrEmpty(request.IP))
            {
                query = query.Where(_ => _.IP == request.IP);
            }
            // 端口
            if (request.Port != null && request.Port != 0)
            {
                query = query.Where(_ => _.Port == request.Port);
            }
            // 开始时间
            if (request.StartTime != null && request.EndTime != null)
            {
                query = query.Where(_ => _.Created >= request.StartTime && _.Created <= request.EndTime);
            }
            // 状态
            if (request.Status != null && request.Status != 0)
            {
                query = query.Where(_ => _.Status == request.Status);
            }
            int totalCount = query.Count();
            // 分页
            query = query.Skip(request.Page.PageSize * (request.Page.CurrentPage - 1)).Take(request.Page.PageSize);
            return (query.ToList(), totalCount);

        }



        /// <summary>
        /// 服务启动，从持久化获取进行中的任务
        /// </summary>
        /// <param name="list"></param>
        public void Init(List<Agvtask> list)
        {
            foreach (var entity in list)
            {
                // 处理DetailJson
                if (!string.IsNullOrEmpty(entity.DetailJson))
                {
                    entity.Details = JsonConvert.DeserializeObject<List<TaskDetail>>(entity.DetailJson);
                }
                AgvJobs.TryAdd(entity.JobId, entity);
            }
        }

        /// <summary>
        /// 进行中的任务是否已存在
        /// </summary>
        /// <param name="jobId"></param>
        /// <returns></returns>
        public bool IsJobExist(string jobId)
        {
            return AgvJobs.ContainsKey(jobId);
        }

        /// <summary>
        /// 1.未完成的任务
        /// 2.任务出现多次取最后一次记录
        /// 3.任务发起时间距今小于360分钟
        /// </summary>
        /// <param name="entity"></param>
        /// <returns></returns>
        public bool CheckJobRunning(Agvtask entity)
        {
            if (entity.CurrentMethod == "Cancel" || entity.CurrentMethod == "Finish")
            {
                return false;
            }
            if (entity.Created == null || (DateTime.Now - entity.Created.Value).TotalMinutes >= AgvUtils.AGVSettings.AGVOverTime)
            {
                return false;
            }
            return true;
        }

        public List<Agvtask> All()
        {
            return AgvJobs.Values.ToList();
        }
    }
}
