using Azure.Core;
using CoreLibrary.Component;
using Dm;
using Library.Linton.DaLian;
using Library.Linton.Server.AGV.Base;
using Library.Linton.Server.AGV.Repository.Interface;
using Library.Linton.Server.AGV.Service.Interface;
using Library.Linton.Server.Models;
using Library.Linton.Server.Models.Agv;
using log4net;
using Newtonsoft.Json;
using System.Text;

namespace Library.Linton.Server.AGV.Service.Impl
{
    public class HikAgvCommandService : IAGVCommandService
    {
        ILog? Log { get; set; }
        ICacheRepository cacheRepository;
        IEntityBaseRepository<Agvtask> agvtaskrepo;
        IEntityBaseRepository<Agvtrace> agvtracerepo;
        public HikAgvCommandService(ICacheRepository cacheRepository, IEntityBaseRepository<Agvtask> agvtaskrepo, IEntityBaseRepository<Agvtrace> agvtracerepo, ILog? log) 
        {
            Log = log;
            this.agvtaskrepo = agvtaskrepo;
            this.agvtracerepo = agvtracerepo;
            this.cacheRepository = cacheRepository;
        }

        /// <summary>
        /// 拼接URL
        /// </summary>
        /// <param name="url"></param>
        /// <returns></returns>
        public virtual string BaseUrl(string url)
        {
            return $"{AgvUtils.AGVSettings?.ThirdPartUrl}{url}";
        }

        /// <summary>
        /// 验证取消任务
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public virtual async Task<bool> ValidCancelTaskEntity(CancelTaskEntity request)
        {
            if (request != null)
            {
                bool staticValid = string.IsNullOrEmpty(request.JobId);
                if (staticValid)
                {
                    return false;
                }
                return await IsHasJob(request?.JobId + "");
            }
            return false;
        }

        /// <summary>
        /// 任务编号是否已存在
        /// </summary>
        /// <param name="jobId"></param>
        /// <returns></returns>
        private async Task<bool> IsHasJob(string jobId)
        {
            await Task.Run(() =>
            {

            });
            return cacheRepository.Get(jobId) != null;
        }

        public async Task<HandleResponse> CancelTask(CancelTaskEntity request)
        {
            Log?.Info($"CancelTask {JsonConvert.SerializeObject(request)}");
            try
            {
                // 1. 参数校验
                if (!await ValidCancelTaskEntity(request))
                {
                    return new HandleResponse()
                    {
                        StatusCode = 400,
                        Message = "参数校验未通过"
                    };
                }
                // 2. 装箱
                HikCancelEntity entity = PackageCancelEntity(request);
                Log?.Info(JsonConvert.SerializeObject(entity));

                // 3. 调用接口
                _ = Task.Run(async () =>
                {
                    await CallAGVCancelInterface(request, entity);
                });
            }
            catch (Exception ex)
            {
                Log?.Error(ex);
            }
            return new HandleResponse();
        }

        /// <summary>
        /// 装箱操作
        /// </summary>
        /// <param name="request">取消任务请求对象</param>
        /// <returns>装箱后的实体</returns>
        private HikCancelEntity PackageCancelEntity(CancelTaskEntity request)
        {
            HikCancelEntity entity = new();
            entity.reqCode = request.JobId + DateTime.Now.ToString("ssfff");
            entity.taskCode = request.JobId;
            entity.reqTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            return entity;
        }

        /// <summary>
        /// 调用取消接口
        /// </summary>
        /// <param name="request"></param>
        /// <param name="entity"></param>
        /// <returns></returns>
        private async Task CallAGVCancelInterface(CancelTaskEntity request, HikCancelEntity entity)
        {
            try
            {
                //string res = await HttpClientHelper.GenerateJsonRequest(BaseUrl("/cancelTask"), entity, null, "POST");
                //LogFactory.GetLogger(typeof(HikAgvCommandService)).Info(res);
                //// 更新本地状态，此处不用删除，可以等AGV回调删除
                //var job = cacheRepository.Get(request.JobId);
                //if (job != null)
                //{
                //    job.CurrentMethod = "Cancel";
                //    job.LastUpdated = DateTime.Now;
                //    cacheRepository.Update(job);
                //    await agvJobRecordRepository.Create(job);
                //}
                // 将对象序列化为 JSON 字符串
                var jsonContent = JsonConvert.SerializeObject(entity);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");
                string result = string.Empty;

                using (var res = await HttpClientHelper.PostAsync(BaseUrl("/cancelTask"), content))
                {
                    res.EnsureSuccessStatusCode();
                    result = await res.Content.ReadAsStringAsync();
                    Log?.Info(result);
                    var job = cacheRepository.Get(request.JobId);
                    if (job != null)
                    {
                        job.CurrentMethod = "Cancel";
                        job.LastUpdated = DateTime.Now;
                        cacheRepository.Update(job);
                        await agvtaskrepo.Add(new List<Agvtask> { job });
                    }
                }
            }
            catch (Exception ex)
            {
                Log?.Error(ex);
            }
        }

        public Task<HandleResponse> ContinueTask(ContinueTaskEntity request)
        {
            throw new NotImplementedException();
        }

        public Task<HandleResponse> CreateTask(Agvtask request)
        {
            throw new NotImplementedException();
        }

        public Task<HandleResponse> UpdateTask(Agvtask request)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// 回调方法
        /// </summary>
        /// <param name="msg">回调内容</param>
        /// <returns>处理响应结果</returns>
        public async Task<HandleResponse> AgvCallBack(string msg)
        {
            HandleResponse response = new();
            Log?.Info($"AgvCallBack msg:{msg}");

            // 尝试反序列化回调内容
            CallBackEntity? callback = JsonConvert.DeserializeObject<CallBackEntity>(msg);

            // 反序列化成功
            if (callback != null)
            {
                try
                {
                    // 根据任务编号获取任务实体
                    Agvtask? entity = cacheRepository.Get(callback.taskCode);
                    if (entity != null)
                    {
                        // 更新任务实体状态
                        entity.CurrentMethod = callback.method;
                        entity.CurrentPoint = callback.currentPositionCode;
                        entity.LastUpdated = DateTime.Now;
                        entity.AgvNo = callback.robotCode;
                        // 检查任务是否正在运行
                        bool isRunning = cacheRepository.CheckJobRunning(entity);
                        Log?.Info($"{entity.JobId} {entity.CurrentMethod} {entity.Created} {isRunning}");

                        // 根据任务运行状态更新或删除任务
                        if (isRunning)
                        {
                            cacheRepository.Update(entity);
                        }
                        else
                        {
                            cacheRepository.Delete(entity);
                        }

                        // 创建任务记录
                        await agvtaskrepo.Update(new List<Agvtask> { entity });

                        // 调用下游
                        await CallDownStream(callback, entity, msg);
                    }
                    else
                    {
                        // 未找到对应任务
                        Log?.Error($"没有找到任务编号为{callback.taskCode}的任务");
                    }
                }
                catch (Exception ex)
                {
                    // 记录异常
                    Log?.Error(ex);
                    //await _traceRecordRepository.Create(new Agvtrace
                    //{
                    //    ActionType = "AgvCallBack",
                    //    Key = callback.taskCode,
                    //    Created = DateTime.Now,
                    //    Message = ex.ToString(),
                    //    Content = msg
                    //});
                }
            }
            else
            {
                // 反序列化失败，记录错误日志
                Log?.Error("回调内容反序列化失败");
            }
            return response;
        }

        /// <summary>
        /// 调用下游
        /// </summary>
        /// <param name="callback"></param>
        /// <param name="entity"></param>
        private async Task CallDownStream(CallBackEntity callback, Agvtask entity, string msg)
        {
            // 创建通用回调实体
            CommonCallBackEntity commonCallBackEntity = new CommonCallBackEntity
            {
                CurrentPosition = callback.currentPositionCode,
                JobId = callback.taskCode,
                Method = callback.method,
                Json = msg
            };

            // 向客户端发送消息
            HandleResponse response = await SendToClient(entity, commonCallBackEntity);           
            if (response != null && response.StatusCode != 200)
            {
                Agvtrace? agvtrace = response.Result as Agvtrace;
                await agvtracerepo.Add(new List<Agvtrace>{ new Agvtrace()
                {
                    ActionType = agvtrace?.ActionType,
                    Key = entity.JobId,
                    Created = DateTime.Now,
                    Message = agvtrace?.Message,
                    Content = agvtrace?.Content,
                    IsReplay = true,
                    APIUrl = agvtrace?.APIUrl
                } });
            }
        }

        /// <summary>
        /// 下发消息到客户端
        /// </summary>
        /// <param name="entity">任务基础信息</param>
        /// <param name="msg">消息体</param>
        /// <returns></returns>
        public async Task<HandleResponse> SendToClient(Agvtask entity, CommonCallBackEntity msg)
        {
            msg.Job = entity;
            // 构造请求参数
            SendMessage sendMessage = new SendMessage { Line = entity.Line, Workunit = entity.WorkUnit, Message = JsonConvert.SerializeObject(msg) };
            Log?.Info($"向客户端发送消息 {JsonConvert.SerializeObject(sendMessage)}");

            // 有效性验证            
            {
                // 调用下游接口
                Agvtrace? agvtrace = await CallDownStream(entity, sendMessage);
                if (agvtrace != null)
                {
                    return new HandleResponse() { StatusCode = 500, Result = agvtrace };
                }
                return new HandleResponse();
            }
        }

        /// <summary>
        /// 调用下游接口
        /// </summary>
        /// <param name="entity"></param>
        /// <param name="sendMessage"></param>
        /// <returns></returns>
        private async Task<Agvtrace?> CallDownStream(Agvtask entity, SendMessage sendMessage)
        {
            string requestUrl = $"http://{entity.IP}:{entity.Port}/WorkUnit/Message";
            // 将对象序列化为 JSON 字符串
            var jsonContent = JsonConvert.SerializeObject(sendMessage);
            try
            {
                // 组装URL
                Log?.Info($"{entity.JobId} url {requestUrl}");
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");
                // 调用
                using (var response = await HttpClientHelper.PostAsync(requestUrl, content))
                {
                    response.EnsureSuccessStatusCode();
                    string result = await response.Content.ReadAsStringAsync();
                    Log?.Info($"客户端响应{entity.JobId} {result}");
                }
                return null;
            }
            catch (Exception ex)
            {
                Log?.Error($"客户端响应{entity.JobId} {ex.ToString()}");

                return new Agvtrace()
                {
                    ActionType = "AgvCallBack",
                    Key = entity.JobId,
                    Created = DateTime.Now,
                    Message = ex.ToString(),
                    Content = jsonContent,
                    APIUrl = requestUrl
                };
            }
        }
    }
}
