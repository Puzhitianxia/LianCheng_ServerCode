using Library.Linton.Server.Models;

namespace Library.Linton.Server.AGV.Base
{
    public abstract class CommandHandler
    {
        /// <summary>
        /// 命令处理(固定模板先验证,再执行实际命令；虽代码允许 如无必要 不要重写此方法)
        /// </summary>
        /// <param name="args"></param>
        /// <returns></returns>
        public virtual HandleResponse Handle(string? args)
        {
            // 参数验证
            if (!ValidParam(args, out HandleResponse? result))
            {
                return result == null ? new HandleResponse() : result;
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
        public virtual bool ValidParam(string? args, out HandleResponse? result)
        {
            result = null;
            return true;
        }

        /// <summary>
        /// 命令执行，子类必须重写
        /// </summary>
        /// <param name="args"></param>
        /// <returns></returns>
        public abstract HandleResponse Run(string? args);

       
    }
}
