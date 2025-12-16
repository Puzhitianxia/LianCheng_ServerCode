using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using StackExchange.Redis;
using System.Collections.Concurrent;

namespace CoreLibrary.Component
{
    /// <summary>
    /// Redis组件
    /// </summary>
    public class RedisComponent : Class.Component
    {
        /// <summary>
        /// 连接字符串
        /// </summary>
        public string? Server {  get; set; }
        private string? server { get; set; }

        /// <summary>
        /// 转换器
        /// </summary>
        public ConnectionMultiplexer? Multiplexer { get; set; }

        /// <summary>
        /// 订阅哨兵事件
        /// </summary>
        public Dictionary<string, RedisChannel> SentinelChannel = new Dictionary<string, RedisChannel>();
        public Action<RedisChannel, RedisValue>? SentinelAction;

        /// <summary>
        /// DB块集合
        /// </summary>
        private ConcurrentDictionary<int, IDatabase> Database = new ConcurrentDictionary<int, IDatabase>();

        /// <summary>
        /// 订阅信道
        /// </summary>
        private ISubscriber? Subscriber { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        public RedisComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public RedisComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

        /// <summary>
        /// 初始化
        /// </summary>
        public override void Initial()
        {
            try
            {
                base.Initial();

                // 组件配置
                if (Body is not null && Body.ComponentSetting is not null)
                {
                    // 连接字符串
                    ComponentSetting? setting = GetComponentSetting("ConnectionString");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Server = setting.Body!.Value;
                    }
                }
            }
            catch
            {
                // 状态
                State = "初始化异常";
                throw;
            }
        }

        /// <summary>
        /// 重置
        /// </summary>
        public override void Reset()
        {
            base.Reset();
            Initial();

            if (Server != server && !string.IsNullOrEmpty(Server))
            {
                // 重新连接
                ConnectionMultiplexer connection = ConnectionMultiplexer.Connect(Server);

                if (Multiplexer != null)
                {
                    Multiplexer.Close();
                    Multiplexer.Dispose();
                }

                Multiplexer = connection;
            }
        }

        /// <summary>
        /// 启动
        /// </summary>
        public override void Start()
        {
            if (IsActived) return;

            base.Start();

            // 必须指定ConnectionString
            if (!string.IsNullOrEmpty(Server))
            {
                try
                {
                    // 连接
                    Connect();
                }
                catch
                {
                    State = "启动异常";

                    // 异常发给作业单元
                    if (WorkUnit != null)
                    {
                        WorkUnit.State = State;
                    }
                    // 异常发给产线
                    if (Line != null)
                    {
                        Line.State = State;
                    }
                    throw;
                }
            }
            else
            {
                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 未指定连接字符串");
                State = "启动异常";

                // 异常发给作业单元
                if (WorkUnit != null)
                {
                    WorkUnit.State = State;
                }
                // 异常发给产线
                if (Line != null)
                {
                    Line.State = State;
                }
            }
        }

        /// <summary>
        /// 停止
        /// </summary>
        public override void Stop()
        {
            if (IsActived && Multiplexer != null)
            {
                Multiplexer.Close();
                Multiplexer.Dispose();
                Multiplexer = null;
                SentinelChannel.Clear();

                Database = new ConcurrentDictionary<int, IDatabase>();
            }

            base.Stop();
        }

        /// <summary>
        /// 清除组件
        /// </summary>
        public override void Dispose()
        {
            // 停止
            Stop();

            // 清除组件
            base.Dispose();
        }

        /// <summary>
        /// 连接Redis服务
        /// </summary>
        public void Connect()
        {
            // 解析连接字符串
            ConfigurationOptions config = ConfigurationOptions.Parse($"{Server}");

            // 连接
            Multiplexer = ConnectionMultiplexer.Connect(config);

            // 判断是否使用哨兵
            if (!string.IsNullOrWhiteSpace(config.ServiceName))
            {
                // 主从切换事件
                SentinelChannel.Add("+switch-master", new RedisChannel("+switch-master", RedisChannel.PatternMode.Literal));
                // 主节点下线事件
                SentinelChannel.Add("+odown", new RedisChannel("+odown", RedisChannel.PatternMode.Literal));
                // 从节点下线事件
                SentinelChannel.Add("+sdown", new RedisChannel("+sdown", RedisChannel.PatternMode.Literal));

                // 订阅哨兵事件
                ISubscriber sentinel = Multiplexer.GetSubscriber();

                foreach (RedisChannel channel in SentinelChannel.Values)
                {
                    sentinel.Subscribe(channel, (channel, message) =>
                    {
                        // 回调订阅哨兵事件
                        SentinelAction?.Invoke(channel, message);
                    });
                }
            }
        }

        /// <summary>
        /// 获取DB块
        /// </summary>
        /// <param name="db">DB块</param>
        /// <param name="asyncState">状态对象</param>
        /// <returns>DB块</returns>
        public IDatabase GetDatabase(int db = -1, object? asyncState = null)
        {
            IDatabase database;

            // DB块存在
            if (Database.ContainsKey(db))
            {
                database = Database[db];
            }
            // DB块不存在
            else
            {
                // 获取DB块
                database = Multiplexer!.GetDatabase(db, asyncState);
                Database.TryAdd(db, database);
            }

            return database;
        }

        /// <summary>
        /// 返回哈希字段值
        /// </summary>
        /// <param name="db">DB</param>
        /// <param name="key">键</param>
        /// <param name="hashField">字段</param>
        /// <param name="flags">操作标志</param>
        /// <returns>哈希字段值</returns>
        public RedisValue HashGet(int db, RedisKey key, RedisValue hashField, CommandFlags flags = CommandFlags.None)
            => GetDatabase(db).HashGet(key, hashField, flags);
        public RedisValue HashGet(RedisKey key, RedisValue hashField, CommandFlags flags = CommandFlags.None)
            => GetDatabase().HashGet(key, hashField, flags);

        /// <summary>
        /// 设置哈希字段值
        /// </summary>
        /// <param name="db">DB</param>
        /// <param name="key">键</param>
        /// <param name="hashField">字段</param>
        /// <param name="value">哈希字段值</param>
        /// <param name="when">设置字段值的条件</param>
        /// <param name="flags">操作标志</param>
        /// <returns>True：追加、False：更新</returns>
        public bool HashSet(int db, RedisKey key, RedisValue hashField, RedisValue value, When when = When.Always, CommandFlags flags = CommandFlags.None)
            => GetDatabase(db).HashSet(key, hashField, value, when, flags);
        public bool HashSet(RedisKey key, RedisValue hashField, RedisValue value, When when = When.Always, CommandFlags flags = CommandFlags.None)
            => GetDatabase().HashSet(key, hashField, value, when, flags);

        /// <summary>
        /// 插入到列表开头
        /// </summary>
        /// <param name="db">DB</param>
        /// <param name="key">键</param>
        /// <param name="value">哈希字段值</param>
        /// <param name="when">设置字段值的条件</param>
        /// <param name="flags">操作标志</param>
        /// <returns>列表长度</returns>
        public long ListLeftPush(int db, RedisKey key, RedisValue value, When when = When.Always, CommandFlags flags = CommandFlags.None)
            => GetDatabase(db).ListLeftPush(key, value, when, flags);
        public long ListLeftPush(RedisKey key, RedisValue value, When when = When.Always, CommandFlags flags = CommandFlags.None)
            => GetDatabase().ListLeftPush(key, value, when, flags);

        /// <summary>
        /// 插入到列表尾部
        /// </summary>
        /// <param name="db">DB</param>
        /// <param name="key">键</param>
        /// <param name="value">哈希字段值</param>
        /// <param name="when">设置字段值的条件</param>
        /// <param name="flags">操作标志</param>
        /// <returns>列表长度</returns>
        public long ListRightPush(int db, RedisKey key, RedisValue value, When when = When.Always, CommandFlags flags = CommandFlags.None)
            => GetDatabase(db).ListRightPush(key, value, when, flags);
        public long ListRightPush(RedisKey key, RedisValue value, When when = When.Always, CommandFlags flags = CommandFlags.None)
            => GetDatabase().ListRightPush(key, value, when, flags);

        /// <summary>
        /// 删除并返回存储在列表的第一个元素
        /// </summary>
        /// <param name="db">DB</param>
        /// <param name="key">键</param>
        /// <param name="flags">操作标志</param>
        /// <returns>列表元素</returns>
        public RedisValue ListLeftPop(int db, RedisKey key, CommandFlags flags = CommandFlags.None)
            => GetDatabase(db).ListLeftPop(key, flags);
        public RedisValue ListLeftPop(RedisKey key, CommandFlags flags = CommandFlags.None)
            => GetDatabase().ListLeftPop(key, flags);

        /// <summary>
        /// 删除并返回存储在列表的最后一个元素
        /// </summary>
        /// <param name="db">DB</param>
        /// <param name="key">键</param>
        /// <param name="flags">操作标志</param>
        /// <returns>列表元素</returns>
        public RedisValue ListRightPop(int db, RedisKey key, CommandFlags flags = CommandFlags.None)
            => GetDatabase(db).ListRightPop(key, flags);
        public RedisValue ListRightPop(RedisKey key, CommandFlags flags = CommandFlags.None)
            => GetDatabase().ListRightPop(key, flags);

        /// <summary>
        /// 指定范围内的列表元素
        /// </summary>
        /// <param name="db">DB</param>
        /// <param name="key">键</param>
        /// <param name="start">开始索引</param>
        /// <param name="stop">结束索引</param>
        /// <param name="flags">操作标志</param>
        /// <returns>列表元素</returns>
        public RedisValue[] ListRange(int db, RedisKey key, long start = 0, long stop = -1, CommandFlags flags = CommandFlags.None)
            => GetDatabase(db).ListRange(key, start, stop, flags);
        public RedisValue[] ListRange(RedisKey key, long start = 0, long stop = -1, CommandFlags flags = CommandFlags.None)
            => GetDatabase().ListRange(key, start, stop, flags);

        /// <summary>
        /// 获取订阅信道
        /// </summary>
        /// <param name="asyncState">状态对象</param>
        /// <returns>订阅信道</returns>
        public ISubscriber GetSubscriber(object? asyncState = null)
            => Subscriber ??= Multiplexer!.GetSubscriber(asyncState);
    }
}
