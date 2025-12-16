using Newtonsoft.Json;
using Polly;
using Polly.Timeout;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library.Linton.Server.AGV.Base
{
    public static class HttpClientHelper
    {
        private static readonly HttpClient _httpClient = new HttpClient();
        private static readonly IAsyncPolicy<HttpResponseMessage> _retryPolicy;

        static HttpClientHelper()
        {
            // 不设置 BaseAddress

            // 定义重试策略
            var retryPolicy = Policy<HttpResponseMessage>
            // 一般http异常
            .Handle<HttpRequestException>()
            // 超时异常
            .Or<TimeoutRejectedException>()
            // 如下httpstatus 也进行重试
            .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.InternalServerError)
            .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.NotFound)
            .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            // 本身调用+重试2次一共三次
            .RetryAsync(2, (exception, i) =>
            {
                Console.WriteLine($"开始第{i}次重试...");
            });

            // 创建超时策略
            var timeoutPolicy = Policy.TimeoutAsync<HttpResponseMessage>(TimeSpan.FromSeconds(30));
            // 结合超时和重试策略,必须 重试策略.Warp(超时策略) 
            _retryPolicy = retryPolicy.WrapAsync(timeoutPolicy);
        }

        public static async Task<HttpResponseMessage> PostAsync(string fullUrl,object data)
        {
            return await _retryPolicy.ExecuteAsync(async () =>
            {
                var jsonContent = JsonConvert.SerializeObject(data);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");
                HttpResponseMessage response = await _httpClient.PostAsync(fullUrl, content);
                return response;
            });
        }

        public static async Task<HttpResponseMessage> PostAsync(string fullUrl, StringContent content)
        {
            return await _retryPolicy.ExecuteAsync(async () =>
            {                
                HttpResponseMessage response = await _httpClient.PostAsync(fullUrl, content);
                return response;
            });
        }
    }
}
