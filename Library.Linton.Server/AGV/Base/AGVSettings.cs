/*************************************************************************************
 * 文 件 名:AGVSettings
 * 描    述:配置文件实体
 * 创 建 者:clark.yang
 * 创建时间:2024.08.23
*************************************************************************************/

namespace Library.Linton.Server.AGV
{
    /// <summary>
    /// 配置文件实体
    /// </summary>
    public class AGVSettings
    {
        /// <summary>
        /// AGV超时时间，单位分钟
        /// </summary>
        public int AGVOverTime { get; set; } = 360;
        /// <summary>
        /// 第三方厂商
        /// </summary>
        public string? ThirdPart { get; set; }
        /// <summary>
        /// 第三方厂商接口BaseUrl
        /// </summary>
        public string? ThirdPartUrl { get; set; }
        /// <summary>
        /// 持久化方式 MySQL,Memory,DBComponent,ServerComponent
        /// </summary>
        public string? Persistent { get; set; }
        /// <summary>
        /// DBComponent,ServerComponent 对应连接串
        /// </summary>
        public string? ComponentPath { get; set; }
        /// <summary>
        /// 服务端向客户端通信方式 SignalR(SSE,SOCKET,LONG POLLING),RabbitMQ
        /// </summary>
        public string? BtoC { get; set; }

        /// <summary>
        /// 如果持久化MySQL方式
        /// </summary>
        public string? DbConn { get; set; }
        /// <summary>
        /// 消息队列连接串
        /// </summary>
        public string? RabbitMQ { get; set; }

        /// <summary>
        /// 客户端回调地址
        /// </summary>
        public string? ClientURL { get; set; }
        /// <summary>
        /// json文本所在位置
        /// </summary>
        public string? JsonPath { get; set; }
    }
}
