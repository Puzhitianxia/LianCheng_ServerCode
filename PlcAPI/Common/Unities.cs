using Newtonsoft.Json;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;

namespace PlcAPI
{
    public static class Unities
    {
        /// <summary>
        /// 日志
        /// </summary>
        public static ILogger<object>? Logger;

        /// <summary>
        /// appsettings.json
        /// </summary>
        public static IConfiguration? Configuration;

        /// <summary>
        /// 程序集
        /// </summary>
        public static ConcurrentDictionary<string, AssemblyLoadContext> AssemblyLoadContexts { get; set; } = new ConcurrentDictionary<string, AssemblyLoadContext>();
        public static ConcurrentDictionary<string, Assembly> Assemblies { get; set; } = new ConcurrentDictionary<string, Assembly> { };
        public static ConcurrentDictionary<string, object> AssemblyLock { get; set; } = new ConcurrentDictionary<string, object> { };

        /// <summary>
        /// 配置文件路径
        /// </summary>
        public static string Cwd { get; set; } = AppDomain.CurrentDomain.BaseDirectory;

        /// <summary>
        /// 点位信息路径
        /// </summary>
        public static string? PointPath { get; set; }

        /// <summary>
        /// 模拟PLC
        /// </summary>
        public static bool IsSimulator { get; set; } = false;

        /// <summary>
        /// HttpClientHandler
        /// </summary>
        private static readonly HttpClientHandler httpClientHandler = new()
        {
            // 最大并发连接数
            MaxConnectionsPerServer = 512
        };

        /// <summary>
        /// HttpClient
        /// </summary>
        private static readonly HttpClient client = new(httpClientHandler)
        {
            // 超时设置
            Timeout = TimeSpan.FromSeconds(60 * 60)
        };

        /// <summary>
        /// ServiceAPI URL
        /// </summary>
        private static List<string>? resource = null;
        public static List<string> Resource
        {
            get
            {
                if (resource == null)
                {
                    resource = new List<string>();

                    IEnumerable<IConfigurationSection>? sections = Configuration?.GetSection("ServiceAPI").GetChildren();
                    if (sections?.Count() > 0)
                    {
                        foreach (IConfigurationSection section in sections)
                        {
                            if (!string.IsNullOrEmpty(section.Value))
                            {
                                resource.Add($"{section.Value}");
                            }
                        }
                    }
                }

                return resource;
            }
            set
            {
                resource = value;
            }
        }

        /// <summary>
        /// 取得请求源
        /// </summary>
        /// <param name="terminal">设备</param>
        /// <returns>请求源</returns>
        public static List<string> GetResource(string terminal)
        {
            List<string> host = new List<string>();

            // ServiceAPI URL
            host = Resource;

            return host.Distinct().ToList();
        }

        /// <summary>
        /// 取得当前函数名
        /// </summary>
        /// <returns>当前函数名</returns>
        public static string? GetMethod()
        {
            // 函数名
            string? method = null;

            // 当前函数取得
            MethodBase? methodBase = MethodBase.GetCurrentMethod();
            if (methodBase != null)
            {
                // 堆栈追踪
                StackTrace trance = new(true);
                StackFrame[] frames = trance.GetFrames();

                // 栈帧遍历
                foreach (StackFrame frame in frames)
                {
                    // 函数取得
                    MethodBase? frameMethod = frame.GetMethod();
                    if (frameMethod != null)
                    {
                        // 当前函数除外
                        if (frameMethod.DeclaringType != methodBase.DeclaringType)
                        {
                            // 函数名取得
                            method = frameMethod.Name;
                            break;
                        }
                    }
                }
            }

            // 返回函数名
            return method;
        }

        /// <summary>
        /// 开始轨迹日志
        /// </summary>
        /// <param name="logger">日志</param>
        public static void BeginTrace(this ILogger logger)
        {
            // 函数名取得
            string? method = GetMethod();
            method += method is null ? string.Empty : " ";

            logger.LogTrace(message: $"{method}开始");
        }

        /// <summary>
        /// 结束轨迹日志
        /// </summary>
        /// <param name="logger">日志</param>
        public static void EndTrace(this ILogger logger)
        {
            // 函数名取得
            string? method = GetMethod();
            method += method is null ? string.Empty : " ";

            logger.LogTrace($"{method}结束");
        }

        /// <summary>
        /// 将对象转换为Josn字符串
        /// </summary>
        /// <param name="obj">变换对象</param>
        /// <param name="indented">是否缩排表示</param>
        /// <returns>Josn文字</returns>
        public static string ConvertJosn(this object obj, bool indented = false)
        {
            return System.Text.Json.JsonSerializer.Serialize(obj, new System.Text.Json.JsonSerializerOptions { WriteIndented = indented }).UnescapeUnicode();
        }

        /// <summary>
        /// 将Unicode序列解码为字符串
        /// </summary>
        /// <param name="str">Unicode序列</param>
        /// <returns>解码文字</returns>
        public static string UnescapeUnicode(this string str)
        {
            return (System.Text.RegularExpressions.Regex.Unescape(str));
        }

        /// <summary>
        /// 读取Json文件
        /// </summary>
        /// <typeparam name="T">反回类型</typeparam>
        /// <param name="path">路径</param>
        /// <returns>文件内容</returns>
        public static T? ReadJson<T>(string path) where T : new()
        {
            string? json = ReadJson(path);
            return json is null ? default : JsonConvert.DeserializeObject<T>(json);
        }

        /// <summary>
        /// 读取Json文件
        /// </summary>
        /// <param name="path">路径</param>
        /// <returns>文件内容</returns>
        public static string? ReadJson(string path)
        {
            string? result = null;

            try
            {
                // 打开文件
                using StreamReader read = new(path);
                // 取得文字内容
                result = read.ReadToEnd();
            }
            catch
            {
                ;
            }

            return result;
        }

        /// <summary>
        /// 克隆
        /// </summary>
        /// <typeparam name="T">类型</typeparam>
        /// <param name="obj">克隆源</param>
        /// <returns></returns>
        public static T Clone<T>(this object obj) where T : new()
        {
            return JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(obj)) ?? new T();
        }

        /// <summary>
        /// 初始化服务
        /// </summary>
        /// <returns>状态</returns>
        public static bool InitServiceSynch()
        {
            bool result = true;

            // 开始时间
            DateTime start = DateTime.Now;

            // 保持长连接
            client.DefaultRequestHeaders.Connection.Add("keep-alive");

            // 结束时间
            DateTime end = DateTime.Now;
            //Logger?.LogDebug($"[Initialize] consuming: {(end - start).TotalMilliseconds} ms");

            return result;
        }

        /// <summary>
        /// 加载程序集
        /// </summary>
        /// <param name="references">引用</param>
        public static void LoadAssembly(List<string> references)
        {
            // 点位信息路径是否为绝对路径
            bool isAbsolutePath = Path.IsPathRooted(PointPath);

            foreach (string reference in references)
            {
                // 加载程序集
                AssemblyLoadContext alc = new AssemblyLoadContext($"{reference}", true);

                // 程序集
                string path = isAbsolutePath ?
                    Path.Combine($"{PointPath}", @$"{reference}") :
                    Path.Combine(Cwd, Path.Combine($"{PointPath}", @$"{reference}"));
                Assembly assembly = alc.LoadFromStream(
                        new MemoryStream(File.ReadAllBytes($"{path}.dll")),
                        File.Exists($"{path}.pdb") ? new MemoryStream(File.ReadAllBytes($"{path}.pdb")) : null);

                // 存在的场合
                if (AssemblyLock.ContainsKey(reference))
                {
                    lock (AssemblyLock[reference])
                    {
                        // 删除
                        AssemblyLoadContexts[reference].Unload();
                        AssemblyLoadContexts.Remove(reference, out _);
                        Assemblies.Remove(reference, out _);

                        // 追加程序集
                        AssemblyLoadContexts.TryAdd(reference, alc);
                        Assemblies.TryAdd(reference, assembly);
                    }
                }
                else
                {
                    // 追加程序集
                    AssemblyLoadContexts.TryAdd(reference, alc);
                    Assemblies.TryAdd(reference, assembly);
                    // 追加程序集锁
                    AssemblyLock.TryAdd(reference, new object());
                }
            }
        }

        /// <summary>
        /// 卸载程序集
        /// </summary>
        /// <param name="references">引用</param>
        public static void UnloadAssembly(List<string> references)
        {
            foreach (string reference in references)
            {
                // 存在的场合
                if (AssemblyLock.ContainsKey(reference))
                {
                    lock (AssemblyLock[reference])
                    {
                        // 删除
                        AssemblyLoadContexts[reference].Unload();
                        AssemblyLoadContexts.Remove(reference, out _);
                        AssemblyLock.Remove(reference, out _);
                    }
                }
            }
        }

        /// <summary>
        /// 获取程序集类型
        /// </summary>
        /// <param name="assemblies">程序集</param>
        /// <param name="reference">引用</param>
        /// <returns>(程序集, 类型)</returns>
        public static Type? GetExportedType(this ICollection<Assembly> assemblies, string reference)
        {
            Type? type = null;
            Assembly? assembly = null;

            foreach (Assembly item in assemblies)
            {
                // 获取类型
                type = item.ExportedTypes.Where(x => x.Name == reference).FirstOrDefault();

                // 存在的场合退出
                if (type != null)
                {
                    assembly = item;
                    break;
                }
            }

            return type;
        }
    }
}
