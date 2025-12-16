using CoreLibrary.Interface;
using log4net;
using System.Collections.Concurrent;

namespace CoreLibrary.Class
{
    /// <summary>
    /// 组件
    /// </summary>
    public class Component
    {
        /// <summary>
        /// 日志
        /// </summary>
        public ILog? Log { get; set; }

        /// <summary>
        /// 结构体
        /// </summary>
        public IComponent? Body { get; set; }

        /// <summary>
        /// 产线
        /// </summary>
        public ProductLine? Line { get; set; }

        /// <summary>
        /// 作业单元
        /// </summary>
        public WorkUnit? WorkUnit { get; set; }

        /// <summary>
        /// 关联的作业单元
        /// </summary>
        public ConcurrentDictionary<string, WorkUnit> WorkUnits { get; set; } = new ConcurrentDictionary<string, WorkUnit>();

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
        /// 构造函数
        /// </summary>
        public Component() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">结构体</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public Component(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log)
        {
            // 结构体
            Body = body;
            // 产线
            Line = line;
            // 日志
            Log = log;

            try
            {
                // 非公共组件的场合
                if (workunit != null)
                {
                    // 作业单元
                    WorkUnit = workunit;
                    Log?.Info($"[加载组件] {(string.IsNullOrEmpty(body.Name) ? "" : $"{body.Name} ")}{body.Component} --> {GetType().FullName}");

                    if (!workunit.Component.TryAdd(body.Component!, this))
                    {
                        throw new Exception($"产线 {line.Body!.Id}/作业单元 {workunit.Body!.WorkUnit}/组件 {body.Component} 重复");
                    }
                }
                else
                {
                    Log?.Info($"[加载公共组件] {(string.IsNullOrEmpty(Body.Name) ? "" : $"{Body.Name} ")}{Body.Component} --> {GetType().FullName}");

                    if (!line.Component.TryAdd(body.Component!, this))
                    {
                        throw new Exception($"产线 {line.Body!.Id}/公共组件 {body.Component} 重复");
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
        /// 初始化
        /// </summary>
        public virtual void Initial() { }

        /// <summary>
        /// 重置
        /// </summary>
        public virtual void Reset()
        {
            State = "重置";

            // 作业单元组件
            if (WorkUnit != null)
            {
                if ($"{WorkUnit.State}".Contains("异常"))
                {
                    // 作业单元无异常时
                    if (!WorkUnit.Component.Values.Any(x => $"{x.State}".Contains("异常")))
                    {
                        // 重置作业单元状态
                        WorkUnit.State = "启动";
                    }
                }
            }
            // 公共组件
            else if (Line != null &&
                     !Line.WorkUnit.Values.Any(x => $"{x.State}".Contains("异常")) &&
                     !Line.Component.Values.Any(x => $"{x.State}".Contains("异常")))
            {
                // 重置产线状态
                Line.State = "启动";
            }
        }

        /// <summary>
        /// 启动
        /// </summary>
        public virtual void Start()
        {
            // 非活动状态
            if (Body != null && Body.IsEnabled && !IsActived)
            {
                // 活动状态
                IsActived = true;
                Log?.Info($"{(WorkUnit == null ? "公共" : "")}组件: {Body.Name}[{Body.Component}] 启动");

                // 状态
                State = "启动";
                Suspending = 0;
            }
            else
            {
                // 状态
                State = null;
                Suspending = 0;
            }
        }

        /// <summary>
        /// 停止
        /// </summary>
        public virtual void Stop()
        {
            // 活动状态(不可判断挂起：Dispose时，强制调用Stop)
            if (Body != null && IsActived)
            {
                // 非活动状态
                IsActived = false;
                Log?.Info($"{(WorkUnit == null ? "公共" : "")}组件: {Body.Name}[{Body.Component}] 停止");

                // 状态
                State = "停止";
                Suspending = 0;
            }
        }

        /// <summary>
        /// 挂起
        /// </summary>
        public virtual void Suspend()
        {
            // 活动状态
            if (Body != null && IsActived && Suspending == 0)
            {
                // 状态
                State = "挂起";
                Log?.Info($"{(WorkUnit == null ? "公共" : "")}组件: {Body.Name}[{Body.Component}] 挂起");
                Suspending = 2;
            }
        }

        /// <summary>
        /// 清除组件
        /// </summary>
        public virtual void Dispose()
        {
            // 停止组件
            Stop();

            // 删除关联的作业单元
            if (WorkUnits.Any() && Body != null)
            {
                foreach (WorkUnit workUnit in WorkUnits.Values)
                {
                    if (workUnit.Component.Any())
                    {
                        workUnit.Component.Remove(Body.Component!, out _);
                    }
                }
            }

            WorkUnits.Clear();
        }

        /// <summary>
        /// 获取组件配置
        /// </summary>
        /// <param name="key">组件配置项</param>
        /// <param name="isEnabled">是否判断可用</param>
        /// <returns>组件配置</returns>
        public ComponentSetting? GetComponentSetting(string key, bool isEnabled = true)
        {
            IComponentSetting? componentSetting = Body?.ComponentSetting.Where(x => key.Equals(x.Key, StringComparison.OrdinalIgnoreCase) && (isEnabled ? x.IsEnabled : true)).FirstOrDefault();
            return componentSetting is not null ? new ComponentSetting(componentSetting, this) : null;
        }
    }
}
