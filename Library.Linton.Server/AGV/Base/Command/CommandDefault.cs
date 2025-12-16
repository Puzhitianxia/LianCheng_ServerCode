using Library.Linton.Server.Models;

namespace Library.Linton.Server.AGV.Base.Command
{
    /// <summary>
    /// 默认命令处理器
    /// </summary>
    public class CommandDefault : CommandHandler
    {
        public override HandleResponse Run(string? args)
        {
            // 命令未定义时返回
            return new HandleResponse { StatusCode = 400, Message = "命令未定义默认命令处理器" };
        }
    }
}
