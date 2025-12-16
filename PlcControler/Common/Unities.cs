using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;

namespace PlcController.Common
{
    public static class Unities
    {
        /// <summary>
        /// PlcAPI Url
        /// </summary>
        public static string? Url { get; set; }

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
        /// 读取Json文件
        /// </summary>
        /// <typeparam name="T">反回类型</typeparam>
        /// <param name="path">路径</param>
        /// <returns>文件内容</returns>
        public static T? ReadJson<T>(string path) where T : new()
        {
            string? json = ReadJson(path);
            return json is null ? new T() :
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
        /// 将对象转换为Josn字符串
        /// </summary>
        /// <param name="obj">变换对象</param>
        /// <param name="indented">是否缩排表示</param>
        /// <returns>Josn文字</returns>
        public static string ConvertJosn(this object obj, bool indented = false)
        {
            //return System.Text.Json.JsonSerializer.Serialize(obj, new JsonSerializerOptions { WriteIndented = indented }).UnescapeUnicode();
            return JsonConvert.SerializeObject(obj, indented ? Formatting.Indented : Formatting.None);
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
        /// 设置控件双缓冲
        /// </summary>
        /// <param name="obj">控件</param>
        /// <param name="value">值</param>
        internal static void SetDoubleBuffered(this DataGridView grid, object? value)
        {
            grid.GetType()
                .GetProperty("DoubleBuffered", BindingFlags.NonPublic | BindingFlags.Instance)?
                .SetValue(grid, value, null);
        }

        /// <summary>
        /// 加载程序集
        /// </summary>
        /// <returns>程序集</returns>
        public static List<Assembly> LoadAssembly(AssemblyLoadContext alc)
        {
            List<Assembly> assemblies = new List<Assembly>();

            // 从配置文件中读取点位路径
            string? pointPath = GetConfig("PointPath")?.ToString();

            // 从配置文件中读取程序集
            JToken[]? jAssembly = GetConfig("Assembly")?.ToArray();

            if (jAssembly != null && jAssembly.Any())
            {
                foreach (JToken item in jAssembly)
                {
                    // 程序集
                    string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Path.Combine($"{pointPath}", $"{item}"));
                    Assembly assembly = alc.LoadFromStream(
                        new MemoryStream(File.ReadAllBytes($"{path}.dll")),
                        File.Exists($"{path}.pdb") ? new MemoryStream(File.ReadAllBytes($"{path}.pdb")) : null);

                    assemblies.Add(assembly);
                }
            }

            return assemblies;
        }

        /// <summary>
        /// 从配置文件中读取信息
        /// </summary>
        /// <param name="field">项目</param>
        /// <returns>JToken</returns>
        public static JToken? GetConfig(string field)
        {
            JToken? result = null;

            // 从配置文件中读取配置信息
            string? json = ReadJson($"Config/config.json");

            if (!string.IsNullOrEmpty(json))
            {
                // 解析返回结果
                JObject? jConfig = JsonConvert.DeserializeObject<JObject>(json);

                if (jConfig != null)
                {
                    result = jConfig.GetValue(field, StringComparison.OrdinalIgnoreCase);
                }
            }

            return result;
        }

        /// <summary>
        /// 获取点位配置
        /// </summary>
        /// <param name="path">路径</param>
        /// <returns>点位配置</returns>
        public static List<T>? GetPoint<T>(string path)
        {
            List<T>? result = null;

            // 从配置文件中读取点位路径
            string? pointPath = GetConfig("PointPath")?.ToString();

            // 读取配置信息
            string? json = ReadJson($"{Path.Combine($"{pointPath}", path)}");

            if (!string.IsNullOrEmpty(json))
            {
                // 解析返回结果
                result = JsonConvert.DeserializeObject<List<T>>(json);
            }

            return result;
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
                type = item.ExportedTypes.Where(x => x.Name == reference || x.FullName == reference).FirstOrDefault();

                // 存在的场合退出
                if (type != null)
                {
                    assembly = item;
                    break;
                }
            }

            return type;
        }

        /// <summary>
        /// POST 请求
        /// </summary>
        /// <param name="client">HttpClient</param>
        /// <param name="url">请求地址</param>
        /// <param name="body">请求内容</param>
        /// <param name="retry">重试次数</param>
        /// <param name="log">日志</param>
        /// <returns>结果</returns>
        public static JObject? RequestPost(this HttpClient client, string url, object body, int retry = 3)
        {
            JObject? result = null;

            try
            {
                StringContent content = new(body.ConvertJosn(), Encoding.UTF8, "application/json");

                // GET请求
                using (HttpResponseMessage response = client.PostAsync(url, content).Result)
                {
                    // 判断请求结果
                    if (response.StatusCode == HttpStatusCode.OK)
                    {
                        // 解析返回结果
                        result = JObject.Parse(response.Content.ReadAsStringAsync().Result);
                    }
                }
            }
            catch (Exception ex)
            {
                // 重试
                if (retry > 1)
                {
                    result = RequestPost(client, url, body, retry - 1);
                }
                else
                {
                    MessageBox.Show(ex.Message);
                }
            }

            return result;
        }
    }
}
