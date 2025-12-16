using CoreLibrary.Interface;
using CoreLibrary.Models;
using log4net;
using System.Collections.Concurrent;
using System.Reflection;

namespace CoreLibrary.Class
{
    /// <summary>
    /// 产线
    /// </summary>
    public class ProductLine
    {
        /// <summary>
        /// 日志
        /// </summary>
        public ILog? Log { get; set; }

        /// <summary>
        /// 当前域
        /// </summary>
        public AppDomain Domain { get; set; } = AppDomain.CurrentDomain;

        /// <summary>
        /// 当前所在路径
        /// </summary>
        public string Cwd => Path.Combine(Domain.BaseDirectory, $"{Body?.Directory}");

        /// <summary>
        /// 程序集
        /// </summary>
        public List<Assembly>? Assemblies { get; set; }

        /// <summary>
        /// 结构体
        /// </summary>
        public IProductLine? Body { get; set; }

        /// <summary>
        /// 作业单元
        /// </summary>
        public ConcurrentDictionary<string, WorkUnit> WorkUnit { get; set; } = new ConcurrentDictionary<string, WorkUnit>();

        /// <summary>
        /// 公共组件
        /// </summary>
        public ConcurrentDictionary<string, Component> Component { get; set; } = new ConcurrentDictionary<string, Component>();

        /// <summary>
        /// 是否活动
        /// </summary>
        public bool IsActived { get; set; }

        /// <summary>
        /// 挂起状态(0: 无 1: 挂起中 2: 挂起)
        /// </summary>
        public int Suspending { get; set; }

        /// <summary>
        /// 状态
        /// </summary>
        public string? State { get; set; }

        /// <summary>
        /// 开始时间
        /// </summary>
        public DateTime? StartDateTime { get; set; }
        public string? StartTime => StartDateTime?.ToString("yyyy/MM/dd HH:mm:ss.fff");

        /// <summary>
        /// 停止时间
        /// </summary>
        public DateTime? StopDateTime { get; set; }
        public string? StopTime => StopDateTime?.ToString("yyyy/MM/dd HH:mm:ss.fff");

        /// <summary>
        /// 运行时间
        /// </summary>
        public double ActiveTime
        {
            get
            {
                return StartDateTime is null ? 0 : ((StopDateTime ?? DateTime.Now) - StartDateTime).Value.TotalMilliseconds;
            }
        }

        /// <summary>
        /// 挂起监控
        /// </summary>
        private System.Threading.Timer? suspendTime { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        public ProductLine() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="assemblies">程序集</param>
        /// <param name="sender">委托发送消息事件</param>
        public ProductLine(IProductLine body, List<Assembly> assemblies, MessageDelegate? sender = null)
        {
            // 结构体
            Body = body;
            // 程序集
            Assemblies = assemblies;

            Log = LogManager.GetLogger($"Line{body.Id}");
            Log?.Info($"加载产线 区域: {body.Area} 产线: {body.Name}[{body.Id}]");

            try
            {
                // 公共组件
                if (body.Component.Any() && assemblies.Any())
                {
                    foreach (Interface.IComponent component in body.Component)
                    {
                        // 跳过无效组件
                        //if (!component.IsEnabled) continue;

                        if (!string.IsNullOrEmpty(component.Reference))
                        {
                            // 查找组件类型
                            Type? type = Assemblies.GetExportedType(component.Reference);

                            if (type != null)
                            {
                                // 实例化组件
                                Component? item = Activator.CreateInstance(type, component, this, null, Log) as Component;

                                if (item != null)
                                {
                                    // 注册公共组件
                                    Component.TryAdd(component.Component!, item!);
                                }
                                else
                                {
                                    throw new Exception($"实例化组件失败: {component.Reference}");
                                }
                            }
                            else
                            {
                                throw new Exception($"未找到该组件: {component.Reference}");
                            }
                        }
                        else
                        {
                            throw new Exception($"未指定组件 {component.Name} 引用");
                        }
                    }
                }

                // 作业单元
                foreach (IWorkUnit workUnit in body.WorkUnit)
                {
                    // 跳过无效作业单元
                    //if (!workUnit.IsEnabled) continue;

                    // 查找作业单元类型
                    Type? type = Assemblies.GetExportedType(workUnit.Reference!);

                    if (type != null)
                    {
                        // 实例化作业单元
                        WorkUnit? item = Activator.CreateInstance(type, workUnit, this, Log, sender) as WorkUnit;

                        if (item != null)
                        {
                            // 产线中加载作业单元
                            WorkUnit.TryAdd(workUnit.WorkUnit!, item!);
                        }
                        else
                        {
                            throw new Exception($"实例化作业单元失败: {workUnit.Reference}");
                        }
                    }
                    else
                    {
                        throw new Exception($"未找到该作业单元: {workUnit.Reference}");
                    }
                }

                // 状态
                State = "加载完成";
            }
            catch
            {
                // 状态
                State = "加载异常";
                throw;
            }
        }

        /// <summary>
        /// 启动
        /// </summary>
        /// <returns>是否成功</returns>
        public virtual void Start()
        {
            try
            {
                // 状态
                State = null;
                Suspending = 0;

                // 非活动状态
                if (!IsActived)
                {
                    // 结构体存在时
                    if (Body != null)
                    {
                        if (WorkUnit.Any(x => x.Value.Body != null && x.Value.Body.IsEnabled))
                        {
                            if (Component.Any())
                            {
                                // 公共组件
                                foreach (Component component in Component.Values)
                                {
                                    // 跳过无效组件
                                    if (!component.Body!.IsEnabled) continue;

                                    // 初始化
                                    component.Initial();
                                    // 启动
                                    component.Start();
                                }
                            }

                            // 作业单元
                            foreach (WorkUnit workUnit in WorkUnit.Values)
                            {
                                // 跳过无效作业单元
                                if (!workUnit.Body!.IsEnabled) continue;

                                try
                                {
                                    // 初始化
                                    workUnit.Initial();
                                    // 启动
                                    workUnit.Start();
                                }
                                catch
                                {
                                    workUnit.State = "启动异常";
                                    throw;
                                }
                            };

                            if (string.IsNullOrEmpty(State) || !State.Contains("异常"))
                            {
                                // 开始时间
                                StartDateTime = DateTime.Now;
                                // 停止时间
                                StopDateTime = null;
                                // 是否活动
                                IsActived = true;
                                Log?.Info($"区域: {Body.Area} 产线: {Body.Name}[{Body.Id}] 启动");

                                // 状态
                                State = "启动";
                                Suspending = 0;
                            }
                        }
                        else
                        {
                            State = "启动异常";
                            throw new Exception($"该产线未设定任何作业单元");
                        }
                    }
                    else
                    {
                        State = "启动异常";
                        throw new Exception($"该产线未被设定");
                    }
                }
            }
            catch
            {
                // 状态
                State = "启动异常";
                throw;
            }
        }

        /// <summary>
        /// 停止
        /// </summary>
        public virtual void Stop()
        {
            try
            {
                // 活动状态
                if (IsActived)
                {
                    // 结构体存在时
                    if (Body != null)
                    {
                        if (WorkUnit.Any())
                        {
                            // 公共组件
                            if (Component.Any())
                            {
                                foreach (Component component in Component.Values)
                                {
                                    // 停止
                                    component.Stop();
                                }
                            }

                            // 作业单元
                            if (WorkUnit.Any())
                            {
                                foreach (WorkUnit workUnit in WorkUnit.Values)
                                {
                                    // 停止
                                    workUnit.Stop();
                                }
                            }

                            // 停止时间
                            StopDateTime = DateTime.Now;
                            // 是否活动
                            IsActived = false;
                            Log?.Info($"区域: {Body.Area} 产线: {Body.Name}[{Body.Id}] 停止");

                            // 状态
                            State = "停止";
                            Suspending = 0;
                        }
                    }
                    else
                    {
                        throw new Exception($"该产线未被设定");
                    }
                }
            }
            catch
            {
                // 状态
                State = "停止异常";
                throw;
            }
        }

        /// <summary>
        /// 挂起
        /// </summary>
        public virtual void Suspend()
        {
            try
            {
                // 活动状态
                if (IsActived && Suspending == 0)
                {
                    // 结构体存在时
                    if (Body != null)
                    {
                        if (WorkUnit.Any())
                        {
                            // 状态
                            State = "挂起中";
                            Log?.Info($"区域: {Body.Area} 产线: {Body.Name}[{Body.Id}] {State}");
                            Suspending = 1;

                            // 公共组件
                            if (Component.Any())
                            {
                                foreach (Component component in Component.Values)
                                {
                                    // 挂起
                                    component.Suspend();
                                }
                            }

                            // 作业单元
                            if (WorkUnit.Any())
                            {
                                foreach (WorkUnit workUnit in WorkUnit.Values)
                                {
                                    // 挂起
                                    workUnit.Suspend();
                                }
                            }

                            // 等待所有执行的任务都结束后挂起
                            suspendTime = new System.Threading.Timer((state) =>
                            {
                                if (!Component.Values.Any(x => x.Suspending == 1) && !WorkUnit.Values.Any(x => x.Suspending == 1))
                                {
                                    suspendTime!.Dispose();
                                    Suspending = 2;
                                    State = "挂起";
                                    Log?.Info($"作业单元: {Body.Name}[{Body.WorkUnit}] {State}");
                                }
                            }, null, dueTime: 0, period: 1000);
                        }
                    }
                    else
                    {
                        throw new Exception($"该产线未被设定");
                    }
                }
            }
            catch
            {
                // 状态
                State = "挂起异常";
                throw;
            }

        }

        /// <summary>
        /// 清除
        /// </summary>
        public virtual void Dispose()
        {
            try
            {
                // 活动状态
                if (IsActived)
                {
                    // 停止
                    Stop();

                    // 公共组件
                    if (Component.Any())
                    {
                        List<string> removed = new List<string>();

                        foreach (KeyValuePair<string, Component> component in Component)
                        {
                            // 清除公共组件
                            component.Value.Dispose();
                            removed.Add(component.Key);
                        }
                        // 移除公共组件
                        removed.ForEach(x => Component.TryRemove(x, out _));
                    }

                    // 作业单元
                    if (WorkUnit.Any())
                    {
                        List<string> removed = new List<string>();

                        foreach (KeyValuePair<string, WorkUnit> workUnit in WorkUnit)
                        {
                            // 清除作业单元
                            workUnit.Value.Dispose();
                            removed.Add(workUnit.Key);
                        }
                        // 移除作业单元
                        removed.ForEach(x => WorkUnit.TryRemove(x, out _));
                    }
                }
            }
            catch
            {
                // 状态
                State = "清除异常";
                throw;
            }
        }

        /// <summary>
        /// 获取公共组件
        /// </summary>
        /// <param name="key">组件名</param>
        /// <returns>公共组件</returns>
        public Component? GetComponent(string key)
        {
            return !Component.ContainsKey(key) ? null : Component[key];
        }

        /// <summary>
        /// 获取作业单元
        /// </summary>
        /// <param name="key">作业单元名</param>
        /// <returns>作业单元</returns>
        public WorkUnit? GetWorkUnit(string key)
        {
            return WorkUnit.ContainsKey(key) ? WorkUnit[key] : null;
        }
    }
}
