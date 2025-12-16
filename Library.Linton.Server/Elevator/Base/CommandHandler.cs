/*************************************************************************************
 * 文 件 名: CommandHandler
 * 描    述: 处理外部命令抽象类
 * 如需要增加外部命令，新建外部命令类继承抽象类CommandHandler，无需修改原有代码
 * CommandFactory.RegisterHandlers添加新外部命令
 * 创 建 者: clark.yang
 * 创建时间: 2025.1.17
 *************************************************************************************/

using Library.Linton.DaLian.Models;

namespace Library.Linton.Server.Elevator
{
    /// <summary>
    /// 处理外部命令抽象类
    /// </summary>
    public abstract class CommandHandler
    {
        /// <summary>
        /// 命令处理(固定模板先验证,再执行实际命令；虽代码允许 如无必要 不要重写此方法)
        /// </summary>
        /// <param name="args"></param>
        /// <returns></returns>
        public virtual ServiceResult Handle(string[] args)
        {
            // 参数验证
            if (!ValidParam(args,out ServiceResult? result))
            {
                return result==null?new ServiceResult():result;
            }
            else
            {
                // 执行实际命令
                return Run(args);
            }
        }

        /// <summary>
        /// 参数验证,如果不需参数验证，不用重写此方法
        /// </summary>
        /// <param name="args"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        public virtual bool ValidParam(string[] args,out ServiceResult? result)
        {
            result = null;
            return true;
        }

        /// <summary>
        /// 命令执行，子类必须重写
        /// </summary>
        /// <param name="args"></param>
        /// <returns></returns>
        public abstract ServiceResult Run(string[] args);
    }
}
