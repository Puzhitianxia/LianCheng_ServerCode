namespace CoreLibrary.Models
{
    public class SignalRUser
    {
        /// <summary>
        /// ID
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// 用户
        /// </summary>
        public string? User { get; set; }

        /// <summary>
        /// 组
        /// </summary>
        public List<string> Group { get; set; } = new List<string>();

        /// <summary>
        /// 显示值
        /// </summary>
        /// <returns></returns>
        public override string ToString() => User ?? Id;
    }
}
