using RabbitMQ.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MQHelper
{
    public static class RabbitMQHelper
    {
        private static IConnection? sharedConnection;
        private static int ChannelCount { get; set; }
        private static readonly object _locker = new object();

        public static string? QUEUE_IP;
        public static string? QUEUE_USERNAME;
        public static string? QUEUE_PWD;
        public static int QUEUE_PORT;

        /// <summary>
        /// 获取mq连接串
        /// </summary>
        public static IConnection SharedConnection
        {
            get
            {
                if (ChannelCount >= 1000)
                {
                    if (sharedConnection != null && sharedConnection.IsOpen)
                    {
                        sharedConnection.Close();
                    }
                    sharedConnection = null;
                    ChannelCount = 0;
                }
                if (sharedConnection == null)
                {
                    lock (_locker)
                    {
                        if (sharedConnection == null)
                        {
                            sharedConnection = GetConnection();
                            ChannelCount++;
                        }
                    }
                }
                return sharedConnection;
            }
        }

        /// <summary>
        /// 建立Connection
        /// </summary>
        /// <returns></returns>
        private static IConnection GetConnection()
        {
            var factory = new ConnectionFactory
            {
                HostName = QUEUE_IP,
                UserName = QUEUE_USERNAME,
                Password = QUEUE_PWD,
                Port = QUEUE_PORT,//5672
                VirtualHost = ConnectionFactory.DefaultVHost,//使用默认值："/"
                AutomaticRecoveryEnabled = true
            };

            return factory.CreateConnection();
        }
    }
}
