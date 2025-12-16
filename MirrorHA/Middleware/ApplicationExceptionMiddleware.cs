/*************************************************************************************
 * 文 件 名: ApplicationExceptionMiddleware
 * 描    述: 全局异常中间件
 * 创 建 者: clark.yang
 * 创建时间: 2024.08.23
 *************************************************************************************/
using Newtonsoft.Json.Serialization;
using Newtonsoft.Json;
using System.Net;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using MirrorHA.Common;

namespace MirrorHA.Middleware
{
    /// <summary>
    /// 全局异常中间件
    /// </summary>
    public class ApplicationExceptionMiddleware
    {
        // 请求委托
        private readonly RequestDelegate _next;

        /// <summary>
        /// 构造方法依赖注入方式
        /// </summary>
        /// <param name="next">管道请求</param>
        public ApplicationExceptionMiddleware(RequestDelegate next)
        {
            this._next = next;
        }

        /// <summary>
        /// 管道执行
        /// </summary>
        /// <param name="context">上下文</param>
        /// <returns></returns>
        public async Task Invoke(HttpContext context)
        {
            try
            {
                // 执行下一个中间件
                await this._next(context);
            }
            catch (Exception ex)
            {
                // 采用显示方法获取调用类堆栈
                string codeStack = EnhancedStackTrace(new StackTrace(true));
                Unities.Log?.Error(codeStack);
                // 捕获异常处理
                await HandleExceptionAsync(context, ex);
            }
        }

        /// <summary>
        /// 返回当前代码整个调用堆栈信息（仅 custom code）
        /// </summary>
        /// <param name="st">当前上下文堆栈</param>
        /// <returns>堆栈信息字符串</returns>
        public static string EnhancedStackTrace(StackTrace st)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < st.FrameCount; i++)
            {
                StackFrame? sf = st.GetFrame(i);

                if (sf != null)
                {
                    int lineno = sf.GetFileLineNumber();
                    // 仅记录当前项目内代码栈
                    if (!lineno.Equals(0))
                    {
                        sb.Append(StackFrameToString(sf));
                    }
                }
            }
            sb.Append(Environment.NewLine);
            return sb.ToString();
        }

        /// <summary>
        /// 将 StackFrame 对象转换为格式化的字符串。
        /// </summary>
        /// <param name="sf">StackFrame 对象，包含方法调用的具体信息。</param>
        /// <returns>格式化的字符串，包含方法调用的详细信息。</returns>
        public static string StackFrameToString(StackFrame sf)
        {
            // 创建 StringBuilder 对象，用于构建最终的字符串
            StringBuilder sb = new StringBuilder();

            // 获取当前堆栈帧对应的方法信息
            MemberInfo? mi = sf.GetMethod();

            // 拼接方法的命名空间、类名和方法名
            sb.Append("   "); // 前缀空格
            sb.Append(mi?.DeclaringType?.Namespace); // 命名空间
            sb.Append("."); // 分隔符
            sb.Append(mi?.DeclaringType?.Name); // 类名
            sb.Append("."); // 分隔符
            sb.Append(mi?.Name); // 方法名
            sb.Append("("); // 开始括号

            // 获取方法的所有参数信息
            ParameterInfo[]? parameters = sf.GetMethod()?.GetParameters();
            if (parameters != null)
            {
                // 遍历所有参数
                foreach (ParameterInfo param in parameters)
                {
                    sb.Append(param.ParameterType.Name); // 参数类型
                    sb.Append(" "); // 空格分隔
                    sb.Append(param.Name); // 参数名称

                    // 如果当前参数不是最后一个参数，则添加逗号
                    if (param != parameters[parameters.Length - 1])
                    {
                        sb.Append(", ");
                    }
                }
            }

            // 结束括号
            sb.Append(")");

            // 添加换行符
            sb.Append("<br/>");

            // 添加缩进
            sb.Append("       ");

            // 处理文件名和行号
            if (string.IsNullOrEmpty(sf.GetFileName()))
            {
                // 如果文件名未知，则使用默认格式
                sb.Append("(unknown file)");
                sb.Append(": N "); // 前缀
                sb.Append(String.Format("{0:#00000}", sf.GetNativeOffset())); // 本地偏移量
            }
            else
            {
                // 如果文件名已知，则拼接文件名、行号和列号
                sb.Append(System.IO.Path.GetFileName(sf.GetFileName())); // 文件名
                sb.Append(": line "); // 行号前缀
                sb.Append(String.Format("{0:#0000}", sf.GetFileLineNumber())); // 行号
                sb.Append(", col "); // 列号前缀
                sb.Append(String.Format("{0:#00}", sf.GetFileColumnNumber())); // 列号

                // 如果有 IL 偏移量，则添加 IL 偏移量信息
                if (sf.GetILOffset() != StackFrame.OFFSET_UNKNOWN)
                {
                    sb.Append(", IL "); // IL 前缀
                    sb.Append(String.Format("{0:#0000}", sf.GetILOffset())); // IL 偏移量
                }
            }

            // 添加换行符
            sb.Append("<br/>");

            // 返回格式化的字符串
            return sb.ToString();
        }

        /// <summary>
        /// 捕获异常处理
        /// </summary>
        /// <param name="context">上下文</param>
        /// <param name="e">异常</param>
        /// <returns></returns>
        private async Task HandleExceptionAsync(HttpContext context, Exception e)
        {
            // 没有异常实例，跳过
            if (e == null) return;

            // 创建响应对象
            var res = new HandleResponse
            {
                StatusCode = 500,
                Message = e.Message
            };

            // 记录日志
            Unities.Log?.Error(e);

            // 写入异常信息
            await WriteExceptionAsync(context, res).ConfigureAwait(false);
        }

        /// <summary>
        /// 构造返回值
        /// </summary>
        /// <param name="context">上下文</param>
        /// <param name="response">响应对象</param>
        /// <returns></returns>
        private static async Task WriteExceptionAsync(HttpContext context, HandleResponse response)
        {
            // 设置 HTTP 状态码为 OK
            context.Response.StatusCode = (int)HttpStatusCode.OK;

            // 设置响应内容类型为 JSON
            context.Response.ContentType = "application/json";

            // 设置 JSON 序列化设置
            var serializerSettings = new JsonSerializerSettings
            {
                // 设置为驼峰命名
                ContractResolver = new CamelCasePropertyNamesContractResolver()
            };

            // 序列化并写入响应
            await context.Response.WriteAsync(JsonConvert.SerializeObject(response, Formatting.None, serializerSettings)).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// 客户端通用返回实体
    /// </summary>
    public class HandleResponse
    {
        /// <summary>
        /// 200正常，其他异常
        /// </summary>
        public int StatusCode { get; set; } = 200;
        /// <summary>
        /// 异常消息
        /// </summary>
        public string? Message { get; set; } = string.Empty;
        /// <summary>
        /// 业务数据
        /// </summary>
        public object? Data { get; set; }
    }
}