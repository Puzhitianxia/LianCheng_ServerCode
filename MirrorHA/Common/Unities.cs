using log4net;
using MirrorHA.Module;
using Newtonsoft.Json;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MirrorHA.Common
{
    public static class Unities
    {
        /// <summary>
        /// appsettings.json
        /// </summary>
        public static IConfiguration? Configuration;

        /// <summary>
        /// 日志
        /// </summary>
        public static ILog? Log { get; set; }

        /// <summary>
        /// 配置
        /// </summary>
        public static Config? Config { get; set; }

        /// <summary>
        /// 配置文件路径
        /// </summary>
        public static string ConfigPath => $"{Cwd}{(string.IsNullOrEmpty(Cwd) ? "" : "/")}Config/config.json";

        /// <summary>
        /// 配置文件路径
        /// </summary>
        public static string Cwd { get; set; } = AppDomain.CurrentDomain.BaseDirectory;

        /// <summary>
        /// 是否活动
        /// </summary>
        public static bool? IsActived
        {
            get => isActived;
            set
            {
                foreach (CoreLibrary.Component.FileWatcherComponent watcher in FileWatcher.Watchers)
                {
                    watcher.IsMirror = !(value ?? false);
                }
                isActived = value;
            }
        }
        private static bool? isActived { get; set; }

        /// <summary>
        /// 心跳
        /// </summary>
        public static Heartbeat? Heartbeat { get; set; }

        /// <summary>
        /// 文件监听
        /// </summary>
        public static FileWatcher FileWatcher { get; set; } = new FileWatcher();

        /// <summary>
        /// 进程监控
        /// </summary>
        public static Monitor Monitor { get; set; } = new Monitor();

        /// <summary>
        /// 数据库监控
        /// </summary>
        public static Database Database { get; set; } = new Database();

        /// <summary>
        /// 取得当前函数名
        /// </summary>
        /// <param name="isFullName">是否显示全名</param>
        /// <returns>当前函数名</returns>
        public static string? GetMethod(bool isFullName = false)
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
                            method = isFullName && frameMethod.DeclaringType is not null ? $"{frameMethod.DeclaringType!.FullName} - {frameMethod.Name}" : frameMethod.Name;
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
            logger.LogTrace(message: $"{GetMethod(true)} 开始");
        }
        public static void BeginTrace(this ILog logger)
        {
            logger.Debug(message: $"{GetMethod(true)} 开始");
        }

        /// <summary>
        /// 结束轨迹日志
        /// </summary>
        /// <param name="logger">日志</param>
        public static void EndTrace(this ILogger logger)
        {
            logger.LogTrace(message: $"{GetMethod(true)} 结束");
        }
        public static void EndTrace(this ILog logger)
        {
            logger.Debug(message: $"{GetMethod(true)} 结束");
        }

        /// <summary>
        /// ILogger => ILog
        /// </summary>
        /// <param name="logger">日志</param>
        /// <param name="message">内容</param>
        public static void LogInformation(this ILog logger, object message) => logger.Info(message);
        public static void LogDebug(this ILog logger, object message) => logger.Debug(message);
        public static void LogError(this ILog logger, object message) => logger.Debug(message);

        /// <summary>
        /// 将对象转换为Josn字符串
        /// </summary>
        /// <param name="obj">变换对象</param>
        /// <param name="indented">是否缩排表示</param>
        /// <param name="ignoreNull">是否忽略空值</param>
        /// <returns>Josn文字</returns>
        public static string ConvertJosn(this object obj, bool indented = false, bool ignoreNull = true)
        {
            //return System.Text.Json.JsonSerializer.Serialize(obj, new JsonSerializerOptions { WriteIndented = indented }).UnescapeUnicode();

            JsonSerializerSettings settings = new JsonSerializerSettings()
            {
                // 缩排
                Formatting = indented ? Formatting.Indented : Formatting.None,
                // 是否忽略空值
                NullValueHandling = ignoreNull ? NullValueHandling.Ignore : NullValueHandling.Include,
            };

            return JsonConvert.SerializeObject(obj, settings);
        }

        /// <summary>
        /// 将Unicode序列解码为字符串
        /// </summary>
        /// <param name="str">Unicode序列</param>
        /// <returns>解码文字</returns>
        public static string UnescapeUnicode(this string str)
        {
            return System.Text.RegularExpressions.Regex.Unescape(str);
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
            // 移除单行注释
            json = Regex.Replace($"{json}", @"(?m)^\s*//.*$", "", RegexOptions.Multiline);
            // 移除块注释
            json = Regex.Replace($"{json}", @"/\*.*?\*/", "", RegexOptions.Singleline);

            return string.IsNullOrEmpty(json) ? new T() :
                System.Text.Json.JsonSerializer.Deserialize<T>(json,
                new JsonSerializerOptions()
                {
                    PropertyNameCaseInsensitive = true
                });
            //return json is null ? new T() : JsonConvert.DeserializeObject<T>(json);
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
        /// 写入Json文件
        /// </summary>
        /// <param name="json"></param>
        /// <param name="path">路径</param>
        /// <returns>文件内容</returns>
        public static bool WriteJson(this object json, string path)
        {
            bool result = false;

            try
            {
                // 写入文件
                using (StreamWriter writer = new(path))
                {
                    writer.Write(json.ConvertJosn(true));
                    result = true;
                }
            }
            catch
            {
                ;
            }

            return result;
        }

        /// <summary>
        /// 比较列表是否相等
        /// </summary>
        /// <param name="source">源</param>
        /// <param name="target">目标</param>
        /// <param name="ignoreCase">忽略大小写</param>
        /// <returns>是否相等</returns>
        public static bool ListCompare(List<string>? source, List<string>? target, bool? ignoreCase = null)
        {
            if (source == null && target == null) return true;
            if (source == null || target == null) return false;
            if (source.Count != target.Count) return false;

            Dictionary<string, int> groupSource;
            Dictionary<string, int> groupTarget;

            if (ignoreCase ?? (Environment.OSVersion.Platform == PlatformID.Win32NT ? true : false))
            {
                groupSource = source.GroupBy(x => x.ToLowerInvariant()).ToDictionary(g => g.Key, g => g.Count());
                groupTarget = target.GroupBy(x => x.ToLowerInvariant()).ToDictionary(g => g.Key, g => g.Count());
            }
            else
            {
                groupSource = source.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
                groupTarget = target.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
            }

            return groupSource.Count == groupTarget.Count && !groupSource.Except(groupTarget).Any();
        }

        /// <summary>
        /// 比较字符串是否相等
        /// </summary>
        /// <param name="source">源</param>
        /// <param name="target">目标</param>
        /// <param name="ignoreCase">忽略大小写</param>
        /// <returns>是否相等</returns>
        public static bool StringCompare(string? source, string? target, bool? ignoreCase = null)
            => ignoreCase ?? (Environment.OSVersion.Platform == PlatformID.Win32NT) ?
               string.Equals(source, target, StringComparison.OrdinalIgnoreCase) :
               string.Equals(source, target);
    }
}
