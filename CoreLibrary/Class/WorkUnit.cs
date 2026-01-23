using CoreLibrary.Interface;
using CoreLibrary.Models;
using log4net;
using System.Collections.Concurrent;

namespace CoreLibrary.Class
{
    /// <summary>
    /// 作业单元
    /// </summary>
    public class WorkUnit : BaseWorkUnit
    {
        /// <summary>
        /// 日志
        /// </summary>
        public ILog? Log { get; set; }

        /// <summary>
        /// 产线
        /// </summary>
        public ProductLine? Line { get; set; }

        /// <summary>
        /// 组件
        /// </summary>
        public ConcurrentDictionary<string, Component> Component { get; set; } = new ConcurrentDictionary<string, Component>();

        /// <summary>
        /// 物料信息
        /// </summary>
        public List<IProductObject> ProductObject { get; set; } = new List<IProductObject>();

        /// <summary>
        /// 挂起监控
        /// </summary>
        private System.Threading.Timer? suspendTime { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        public WorkUnit() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="line">产线</param
        /// <param name="log">日志</param>
        /// <param name="sender">委托消息</param>
        public WorkUnit(IWorkUnit body, ProductLine line, ILog? log, MessageDelegate? sender = null) : base(body)
        {
            // 结构体
            Body = body;
            // 产线
            Line = line;
            // 日志
            Log = log;
            // 消息事件
            if (this is IMessage && sender != null)
            {
                ((IMessage)this).Message = sender;
            }

            Log?.Info($"[加载作业单元] {(string.IsNullOrEmpty(Body.Name) ? "" : $"{Body.Name} ")}{Body.WorkUnit} --> {GetType().FullName}");

            try
            {
                if (line.Assemblies != null && line.Assemblies.Any())
                {
                    // 设置组件
                    foreach (IComponent component in body.Component)
                    {
                        // 跳过无效组件
                        //if (!component.IsEnabled) continue;

                        // 公共组件的场合
                        if (line.Component.ContainsKey(component.Component!))
                        {
                            // 关联作业单元
                            Component publicComponent = line.Component[component.Component!];
                            publicComponent.WorkUnits.TryAdd(body.WorkUnit!, this);
                            Component.TryAdd(publicComponent.Body!.Component!, publicComponent);

                            continue;
                        }

                        if (!string.IsNullOrEmpty(component.Reference))
                        {
                            // 查找组件类型
                            Type? type = line.Assemblies.GetExportedType(component.Reference);

                            if (type != null)
                            {
                                // 实例化组件
                                Component? item = Activator.CreateInstance(type, component, line, this, Log) as Component;

                                if (item != null)
                                {
                                    // 作业单元中加载组件
                                    Component.TryAdd(component.Component!, item!);
                                }
                                else
                                {
                                    throw new Exception($"实例组件化失败: {component.Reference}");
                                }
                            }
                            else
                            {
                                throw new Exception($"未找到该组件: {component.Reference}");
                            }
                        }
                        else
                        {
                            throw new NullReferenceException($"未指定组件 {component.Name} 引用");
                        }
                    }
                }

                if (!line.WorkUnit.TryAdd(body.WorkUnit!, this))
                {
                    throw new Exception($"产线 {line.Body!.Id}/作业单元 {body.WorkUnit} 重复");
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
        /// 初始化
        /// </summary>
        public override void Initial() => base.Initial();

        /// <summary>
        /// 重置
        /// </summary>
        public override void Reset()
        {
            base.Reset();
            State = "重置";

            if (Line != null &&
                !Line.WorkUnit.Values.Any(x => $"{x.State}".Contains("异常")) &&
                !Line.Component.Values.Any(x => $"{x.State}".Contains("异常")))
            {
                // 重置产线状态
                Line.State = "启动";
                Suspending = 0;
            }
        }

        /// <summary>
        /// 主方法
        /// </summary>
        /// <param name="args">参数</param>
        public virtual void Main(string[] args) { }

        /// <summary>
        /// 启动
        /// </summary>
        public override void Start()
        {
            try
            {
                // 非活动状态
                if (Body != null && Body.IsEnabled && !IsActived)
                {
                    base.Start();

                    // 组件
                    foreach (Component component in Component.Values)
                    {
                        // 非公共组件的场合启动作业单元组件
                        if (component.WorkUnit != null)
                        {
                            // 跳过无效组件
                            if (!component.Body!.IsEnabled) continue;

                            // 初始化
                            component.Initial();
                            // 启动
                            component.Start();
                        }
                    }

                    if (string.IsNullOrEmpty(State) || !State.Contains("异常"))
                    {
                        // 活动状态
                        IsActived = true;
                        Log?.Info($"作业单元: {Body.Name}[{Body.WorkUnit}] 启动");

                        // 状态
                        State = "启动";
                        Suspending = 0;

                        // 启动主方法
                        _ = Task.Run(() => { Main([]); });
                    }
                }
            }
            catch
            {
                // 状态
                State = "启动异常";
                IsActived = false;
                throw;
            }
        }

        /// <summary>
        /// 停止
        /// </summary>
        public override void Stop()
        {
            try
            {
                // 活动状态(不可判断挂起：Dispose时，强制调用Stop)
                if (Body != null && IsActived)
                {
                    base.Stop();

                    foreach (Component component in Component.Values)
                    {
                        // 非公共组件的场合
                        if (component.WorkUnit != null)
                        {
                            // 停止组件
                            component.Stop();
                        }
                    }

                    // 非活动状态
                    IsActived = false;
                    Log?.Info($"作业单元: {Body.Name}[{Body.WorkUnit}] 停止");

                    // 状态
                    State = "停止";
                    Suspending = 0;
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
        public override void Suspend()
        {
            try
            {
                // 活动状态
                if (Body != null && IsActived && Suspending == 0)
                {

                    // 状态
                    State = "挂起中";
                    Log?.Info($"作业单元: {Body.Name}[{Body.WorkUnit}] {State}");
                    base.Suspend();
                    Suspending = 1;

                    foreach (Component component in Component.Values)
                    {
                        // 非公共组件的场合
                        if (component.WorkUnit != null)
                        {
                            // 挂起组件
                            component.Suspend();
                        }
                    }

                    // 等待所有执行的任务都结束后挂起
                    suspendTime = new System.Threading.Timer((state) =>
                    {
                        if (!Component.Values.Any(x => x.WorkUnit != null && x.Suspending == 1) && CheckTaktTime())
                        {
                            suspendTime!.Dispose();
                            Suspending = 2;
                            State = "挂起";
                            Log?.Info($"作业单元: {Body.Name}[{Body.WorkUnit}] {State}");
                        }
                    }, null, dueTime: 0, period: 1000);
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
        public override void Dispose()
        {
            try
            {
                // 停止作业单元
                Stop();

                foreach (Component component in Component.Values)
                {
                    // 非公共组件的场合
                    if (component.WorkUnit != null)
                    {
                        // 停止清除
                        component.Dispose();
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
        /// 获取组件
        /// </summary>
        /// <param name="key">组件名</param>
        /// <returns>组件</returns>
        public Component? GetComponent(string key)
        {
            return !Component.ContainsKey(key) ? null : Component[key];
        }

        /// <summary>
        /// 获取作业单配置
        /// </summary>
        /// <param name="key">作业单元配置项</param>
        /// <param name="isEnabled">是否判断可用</param>
        /// <returns>作业单配置</returns>
        public WorkUnitSetting? GetWorkUnitSetting(string key, bool isEnabled = true)
        {
            IWorkUnitSetting? workUnitSetting = Body?.WorkUnitSetting.FirstOrDefault(x => key.Equals(x.Key, StringComparison.OrdinalIgnoreCase) && (!isEnabled || x.IsEnabled));
            return workUnitSetting is not null ? new WorkUnitSetting(workUnitSetting, this) : null;
        }

        /// <summary>
        /// 获取作业单配置
        /// </summary>
        /// <param name="key">作业单元配置项</param>
        /// <param name="isEnabled">是否判断可用</param>
        /// <returns>作业单配置</returns>
        public List<WorkUnitSetting>? GetWorkUnitSettings(string key, bool isEnabled = true)
            => Body?.WorkUnitSetting.Where(x => $"{x.Key}".StartsWith($"{key}@", StringComparison.OrdinalIgnoreCase) && (!isEnabled || x.IsEnabled)).Select(x => new WorkUnitSetting(x, this)).ToList();

        /// <summary>
        /// 发送消息
        /// </summary>
        /// <param name="line">目标产线</param>
        /// <param name="workunit">目标作业单元</param>
        /// <param name="message">消息</param>
        public virtual void Send(int line, string workunit, object message)
        {
            // 委托发送消息事件存在时
            if (this is IMessage && ((IMessage)this).Message != null)
            {
                try
                {
                    // 发送消息
                    ((IMessage)this).Message!.Invoke(this, line, workunit, message);
                }
                catch (Exception ex)
                {
                    Log?.Error(ex);
                }
            }
        }

        /// <summary>
        /// 接收消息
        /// </summary>
        /// <param name="sender">来源作业单元</param>
        /// <param name="message">消息</param>
        public virtual void Receive(WorkUnit? sender, object message) { }

        /// <summary>
        /// 获取当前阶段状态
        /// </summary>
        /// <returns>结果</returns>
        public virtual IProcessing Get()
        {
            return (IProcessing)this;
        }
    }
}
