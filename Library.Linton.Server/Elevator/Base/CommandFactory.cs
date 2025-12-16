/*************************************************************************************
 * 文 件 名: CommandFactory
 * 描    述: 外部命令集工厂
 * 如需要增加外部命令，新建外部命令类继承抽象类CommandHandler，无需修改原有代码
 * CommandFactory.RegisterHandlers添加新外部命令
 * 创 建 者: clark.yang
 * 创建时间: 2025.1.17
 *************************************************************************************/

using Library.Linton.DaLian;
using Library.Linton.Server.Elevator.Base.Command;
using log4net;

namespace Library.Linton.Server.Elevator.Base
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
        private readonly ElevatorServiceCenterWorkUnit center;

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
        public CommandFactory(ElevatorServiceCenterWorkUnit workUnit, ILog? log)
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
            _commandHandlers["GetElevator"] = () => new CommandGetElevator(center, Log);
            _commandHandlers["UpdateElevator"] = () => new CommandUpdateElevator(center, Log);
            _commandHandlers["GetElevatorTask"] = () => new CommandGetElevatorTask(center, Log);
            _commandHandlers["UpdateElevatorTask"] = () => new CommandUpdateElevatorTask(center, Log);
            _commandHandlers["GetAvailableElevatorNo"] = () => new CommandGetAvailableElevatorNo(center, Log);
            _commandHandlers["ReserveElevator"] = () => new CommandReserveElevator(center, Log);
            _commandHandlers["CancelElevator"] = () => new CommandCancelElevator(center, Log);
            _commandHandlers["GoodsIntoComplated"] = () => new CommandGoodsIntoComplated(center, Log);
            _commandHandlers["StartTransit"] = () => new CommandStartTransit(center, Log);
            _commandHandlers["TransitComplated"] = () => new CommandTransitComplated(center, Log);
            _commandHandlers["TaskComplated"] = () => new CommandTaskComplated(center, Log);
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
