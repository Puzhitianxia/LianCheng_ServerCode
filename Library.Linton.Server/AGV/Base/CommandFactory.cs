using Library.Linton.DaLian;
using Library.Linton.Server.AGV.Base.Command;
using log4net;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library.Linton.Server.AGV.Base
{
    /// <summary>
    /// 外部命令集工厂
    /// </summary>
    public class CommandFactory
    {
        /// <summary>
        /// 外部命令集
        /// </summary>
        private readonly Dictionary<string, Func<CommandHandler>> _commandHandlers;
        /// <summary>
        /// 电梯调度中心
        /// </summary>
        private readonly AgvServiceCenterWorkUnit center;

        /// <summary>
        /// 日志
        /// </summary>
        ILog? Log;

        /// <summary>
        /// 默认命令处理器
        /// </summary>
        private readonly CommandHandler _defaultCommandHandler;
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="workUnit"></param>
        /// <param name="log"></param>
        public CommandFactory(AgvServiceCenterWorkUnit workUnit, ILog? log)
        {
            _commandHandlers = new Dictionary<string, Func<CommandHandler>>();
            _defaultCommandHandler = new CommandDefault();
            this.center = workUnit;
            RegisterHandlers();
            Log = log;
        }

        /// <summary>
        /// 注册命令集
        /// </summary>
        private void RegisterHandlers()
        {
            // 使用lambda表达式延迟实例化命令处理器
            _commandHandlers["CreateTask"] = () => new CommandCreateTask(center, Log);
            _commandHandlers["CreateTask"] = () => new CommandCreateTask(center,Log);
            
            // 注册其他命令处理器...
        }

        /// <summary>
        /// 获得对应的命令处理器
        /// </summary>
        /// <param name="commandName"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentException"></exception>
        public CommandHandler GetHandler(string commandName)
        {
            if (_commandHandlers.TryGetValue(commandName, out var handlerFactory))
            {
                return handlerFactory(); // 调用工厂方法实例化命令处理器
            }
            // 未找到返回默认处理器
            return _defaultCommandHandler;
        }
    }
}
