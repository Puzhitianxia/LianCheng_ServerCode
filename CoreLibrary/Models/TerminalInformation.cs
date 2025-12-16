namespace CoreLibrary.Models
{
    /// <summary>
    /// 设备信息
    /// </summary>
    public class TerminalInformation
    {
        /// <summary>
        /// 设备编号
        /// </summary>
        public string Terminal { get; set; } = string.Empty;

        /// <summary>
        /// 设备名
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// IP地址
        /// </summary>
        public string Ip { get; set; } = string.Empty;

        /// <summary>
        /// 端口
        /// </summary>
        public int Port { get; set; }

        /// <summary>
        /// 类型
        /// </summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>
        /// DB块
        /// </summary>
        public List<DBBlock> DBBlock { get; set; } = new List<DBBlock>();

        /// <summary>
        /// 显示内容
        /// </summary>
        /// <returns></returns>
        public override string ToString()
        {
            return Terminal;
        }
    }
}
