using Library.Linton.DaLian.Models;

namespace Library.Linton.Server.Elevator.Base.Command
{
    /// <summary>
    /// 默认命令处理器
    /// </summary>
    public class CommandDefault : CommandHandler
    {
        public override ServiceResult Run(string[] args)
        {
            // 命令未定义时返回
            return new ServiceResult { success=false,message= "命令未定义默认命令处理器" };
        }
    }
}
