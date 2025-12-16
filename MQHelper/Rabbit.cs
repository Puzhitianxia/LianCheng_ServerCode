using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;

namespace MQHelper
{
    public class Rabbit
    {
        public static void ConsumeQueue(string param, int? line, string? workunit, Action<string> action)
        {
            RabbitMQHelper.QUEUE_IP = param.Split("|")[0];
            RabbitMQHelper.QUEUE_PORT = int.Parse(param.Split("|")[1]);
            RabbitMQHelper.QUEUE_USERNAME = param.Split("|")[2];
            RabbitMQHelper.QUEUE_PWD = param.Split("|")[3];
            IConnection connection = RabbitMQHelper.SharedConnection;

            List<Task<bool>> tasks = new List<Task<bool>>();

            tasks.Add(Task.Factory.StartNew(() => MessageWorkItemCallback(connection, $"{workunit}_{line}", action)));


            Task.WaitAll(tasks.ToArray());

        }

        /// <summary>
        /// 异步回调方法，使用ACK模式（注意单次调用需要小于30min，否则会重新出发ready）
        /// </summary>
        /// <param name="state">rabbitmq conn</param>
        /// <returns></returns>
        private static bool MessageWorkItemCallback(object state, string topic, Action<string> action)
        {
            bool syncResult = false;
            IModel? channel;
            try
            {
                IConnection? connection = state as IConnection;

                // 不能使用using (channel = connection.CreateModel())来创建信道，让RabbitMQ自动回收channel。
                if (connection != null)
                {
                    channel = connection.CreateModel();
                    // 定义quorum参数
                    var args = new Dictionary<string, object>
                {
                    { "x-queue-type", "quorum" } // 设置队列类型为quorum
                };
                    channel.QueueDeclare(queue: topic, durable: true, exclusive: false, autoDelete: false, arguments: null);
                    channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);
                    var consumer = new EventingBasicConsumer(channel);

                    // 注册received方法
                    consumer.Received += (model, ea) =>
                    {
                        try
                        {
                            // 消息body
                            var message = Encoding.UTF8.GetString(ea.Body.ToArray());

                            // 消费
                            //canvasFileService.Consumer(entity).GetAwaiter();
                            action(message);
                        }
                        catch (Exception)
                        {

                        }
                        finally
                        {
                            // ack回调
                            channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
                        }
                    };
                    channel.BasicConsume(queue: topic, autoAck: false, consumer: consumer);
                    syncResult = true;
                }
            }
            catch (Exception)
            {
                syncResult = false;
            }
            return syncResult;
        }
    
    }
}
