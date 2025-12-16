using CoreLibrary.Interface;
using log4net;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Concurrent;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace CoreLibrary.Class
{
    /// <summary>
    /// 共通类
    /// </summary>
    public static class Common
    {
        /// <summary>
        /// ServiceAPI Url
        /// </summary>
        public static List<(string, string)> ServiceUrl { get; set; } = new List<(string, string)>();

        /// <summary>
        /// PlcAPI Url
        /// </summary>
        public static string? PlcUrl { get; set; } = null;

        /// <summary>
        /// Redis Server地址
        /// </summary>
        public static string? RedisServer { get; set; } = null;

        /// <summary>
        /// 用户标识
        /// </summary>
        public static ConcurrentDictionary<string, Models.SignalRUser> SignalRIdentifiers { get; set; } = new ConcurrentDictionary<string, Models.SignalRUser>();

        /// <summary>
        /// 获取ServiceAPI Url
        /// </summary>
        /// <param name="db">数据库名称</param>
        /// <returns>ServiceAPI Url</returns>
        public static string? GetServiceUrl(string? db = null)
        {
            return (string.IsNullOrEmpty(db) ?
                Common.ServiceUrl.FirstOrDefault() :
                Common.ServiceUrl.FirstOrDefault(x => x.Item1 == db)).Item2;
        }

        /// <summary>
        /// 设置ServiceAPI Url
        /// </summary>
        /// <param name="db">数据库名称</param>
        /// <param name="url">URL</param>
        public static void SetServiceUrl(string db, string url)
        {
            int index = Common.ServiceUrl.FindIndex(x => x.Item1 == db);

            // 新建
            if (index < 0)
            {
                Common.ServiceUrl.Add((db, url));
            }
            // 更新
            else
            {
                Common.ServiceUrl[index] = (db, url);
            }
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

#pragma warning disable CS8714 // 类型不能用作泛型类型或方法中的类型参数。类型参数的为 Null 性与 "notnull" 约束不匹配。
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
        /// 克隆 Dictionary
        /// </summary>
        /// <typeparam name="T1">键类型</typeparam>
        /// <typeparam name="T2">值类型</typeparam>
        /// <param name="dictionary">克隆源</param>
        /// <returns></returns>
        public static ConcurrentDictionary<T1, T2> Clone<T1, T2>(this ConcurrentDictionary<T1, T2> dictionary) where T2 : new()
        {
            return JsonConvert.DeserializeObject<ConcurrentDictionary<T1, T2>>(JsonConvert.SerializeObject(dictionary)) ?? new ConcurrentDictionary<T1, T2>();
        }
#pragma warning restore CS8714 // 类型不能用作泛型类型或方法中的类型参数。类型参数的为 Null 性与 "notnull" 约束不匹配。

        /// <summary>
        /// 将对象转换为Josn字符串
        /// </summary>
        /// <param name="obj">变换对象</param>
        /// <param name="indented">是否缩排表示</param>
        /// <param name="ignoreNull">是否忽略空值</param>
        /// <param name="isNewtonsoft">是否使用Newtonsoft</param>
        /// <returns>Josn文字</returns>
        public static string ConvertJosn(this object obj, bool indented = false, bool ignoreNull = true, bool isNewtonsoft = true)
        {
            //return System.Text.Json.JsonSerializer.Serialize(obj, new JsonSerializerOptions { WriteIndented = indented }).UnescapeUnicode();

            string result;

            if (isNewtonsoft)
            {
                JsonSerializerSettings settings = new JsonSerializerSettings()
                {
                    // 缩排
                    Formatting = indented ? Formatting.Indented : Formatting.None,
                    // 是否忽略空值
                    NullValueHandling = ignoreNull ? NullValueHandling.Ignore : NullValueHandling.Include
                };

                result = JsonConvert.SerializeObject(obj, settings);
            }
            else
            {
                JsonSerializerOptions setting = new JsonSerializerOptions()
                {
                    // 缩排
                    WriteIndented = indented,
                    // 是否忽略空值
                    DefaultIgnoreCondition = ignoreNull ? JsonIgnoreCondition.WhenWritingNull : JsonIgnoreCondition.WhenWritingNull,
                };

                result = System.Text.Json.JsonSerializer.Serialize(obj, setting).UnescapeUnicode();
            }

            return result;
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
        /// 更新产线
        /// </summary>
        /// <param name="target">目标产线</param>
        /// <param name="source">源产线</param>
        /// <returns>是否有变更</returns>
        public static bool Update(this IProductLine target, IProductLine source)
        {
            // 是否有变更
            bool isChanged = false;

            // 名称
            if (source.Name != null && target.Name != source.Name)
            {
                target.Name = source.Name;
                isChanged = true;
            }

            // 描述
            if (source.Description != null && target.Description != source.Description)
            {
                target.Description = source.Description;
                isChanged = true;
            }

            // 区域
            if (source.Area != null && target.Area != source.Area)
            {
                target.Area = source.Area;
                isChanged = true;
            }

            // 类别
            if (source.Category != null && target.Category != source.Category)
            {
                target.Category = source.Category;
                isChanged = true;
            }

            // IP地址
            if (source.IP != null && target.IP != source.IP)
            {
                target.IP = source.IP;
                isChanged = true;
            }

            // 端口
            if (source.Port != null && target.Port != source.Port)
            {
                target.Port = source.Port;
                isChanged = true;
            }

            // 目录
            if (target.Directory != source.Directory)
            {
                target.Directory = source.Directory;
                isChanged = true;
            }

            // 引用
            if (target.Reference != source.Reference)
            {
                target.Reference = source.Reference;
                isChanged = true;
            }

            // 程序集
            if (!target.Assembly.OrderBy(x => x).SequenceEqual(source.Assembly.OrderBy(x => x)))
            {
                target.Assembly = source.Assembly;
                isChanged = true;
            }

            return isChanged;
        }

        /// <summary>
        /// 更新作业单元配置
        /// </summary>
        /// <param name="target">目标作业单元</param>
        /// <param name="source">源作业单元</param>
        /// <returns>是否有变更</returns>
        public static bool Update(this IWorkUnit target, IWorkUnit source)
        {
            // 是否有变更
            bool isChanged = false;

            // 名称
            if (source.Name != null && target.Name != source.Name)
            {
                target.Name = source.Name;
                isChanged = true;
            }

            // 描述
            if (source.Description != null && target.Description != source.Description)
            {
                target.Description = source.Description;
                isChanged = true;
            }

            // 引用项
            if (source.Reference != null && target.Reference != source.Reference)
            {
                target.Reference = source.Reference;
                isChanged = true;
            }

            // 是否可用
            if (source.IsEnabled != target.IsEnabled)
            {
                target.IsEnabled = source.IsEnabled;
                isChanged = true;
            }

            return isChanged;
        }

        /// <summary>
        /// 更新组件
        /// </summary>
        /// <param name="target">目标组件</param>
        /// <param name="source">源组件</param>
        /// <returns>是否有变更</returns>
        public static bool Update(this IComponent target, IComponent source)
        {
            // 是否有变更
            bool isChanged = false;

            // 名称
            if (source.Name != null && target.Name != source.Name)
            {
                target.Name = source.Name;
                isChanged = true;
            }

            // 描述
            if (source.Description != null && target.Description != source.Description)
            {
                target.Description = source.Description;
                isChanged = true;
            }

            // 引用项
            if (source.Reference != null && target.Reference != source.Reference)
            {
                target.Reference = source.Reference;
                isChanged = true;
            }

            // 是否可用
            if (source.IsEnabled != target.IsEnabled)
            {
                target.IsEnabled = source.IsEnabled;
                isChanged = true;
            }

            return isChanged;
        }

        /// <summary>
        /// 更新作业单元
        /// </summary>
        /// <param name="target">目标作业单元配置</param>
        /// <param name="source">源作业单元配置</param>
        /// <returns>是否有变更</returns>
        public static bool Update(this IWorkUnitSetting target, IWorkUnitSetting source)
        {
            // 是否有变更
            bool isChanged = false;

            // 名称
            if (source.Name != null && target.Name != source.Name)
            {
                target.Name = source.Name;
                isChanged = true;
            }

            // 值
            if (source.Value != null && target.Value != source.Value)
            {
                target.Value = source.Value;
                isChanged = true;
            }

            // 描述
            if (source.Description != null && target.Description != source.Description)
            {
                target.Description = source.Description;
                isChanged = true;
            }

            // 是否可用
            if (source.IsEnabled != target.IsEnabled)
            {
                target.IsEnabled = source.IsEnabled;
                isChanged = true;
            }

            return isChanged;
        }

        /// <summary>
        /// 更新组件配置
        /// </summary>
        /// <param name="target">目标作业单元配置</param>
        /// <param name="source">源作业单元配置</param>
        /// <returns>是否有变更</returns>
        public static bool Update(this IComponentSetting target, IComponentSetting source)
        {
            // 是否有变更
            bool isChanged = false;

            // 名称
            if (source.Name != null && target.Name != source.Name)
            {
                target.Name = source.Name;
                isChanged = true;
            }

            // 值
            if (source.Value != null && target.Value != source.Value)
            {
                target.Value = source.Value;
                isChanged = true;
            }

            // 描述
            if (source.Description != null && target.Description != source.Description)
            {
                target.Description = source.Description;
                isChanged = true;
            }

            // 是否可用
            if (source.IsEnabled != target.IsEnabled)
            {
                target.IsEnabled = source.IsEnabled;
                isChanged = true;
            }

            return isChanged;
        }

        /// <summary>
        /// 查找产线
        /// </summary>
        /// <param name="dictionary">产线列表</param>
        /// <param name="line">产线</param>
        /// <returns></returns>
        public static ProductLine Find(this ConcurrentDictionary<int, ProductLine> dictionary, int line)
        {
            ProductLine result;

            string path = $"产线 {line}";

            // 检查产线是否存在
            if (line > 0 && dictionary.ContainsKey(line))
            {
                // 获取产线
                result = dictionary[line];
            }
            else
            {
                throw new Exception($"{path} 不存在");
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
                type = item.ExportedTypes.Where(x => x.FullName != null && (x.FullName == reference || x.FullName.EndsWith($".{reference}"))).FirstOrDefault();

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
        /// 获取属性值
        /// </summary>
        /// <param name="property">属性</param>
        /// <param name="obj">对象</param>
        /// <returns>值</returns>
        public static object? GetValue(this PropertyInfo property, object obj)
        {
            // 返回值
            object? result = null;

            // 获取值
            object? value = property.GetValue(obj);

            if (value != null)
            {
                // 获取typeS7Char特性类型
                Type? typeS7Char = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "S7CharAttribute")?.AttributeType;
                if (typeS7Char != null)
                {
                    if (value != null)
                    {
                        // 获取属性值
                        if (value is Array)
                        {
                            if (((byte[])value)[0] == 0)
                            {
                                result = null;
                            }
                            else
                            {
                                result = Encoding.ASCII.GetString((byte[])value).TrimEnd(['\0', ' ']);
                            }
                        }
                    }
                }
                // 数组的场合
                else if (property.PropertyType.IsArray)
                {
                    // Array of BOOL
                    if (property.PropertyType == typeof(bool[]))
                    {
                        result = string.Join(",", ((bool[])value).Select(b => b ? "1" : "0"));
                    }
                    // Array of BYTE
                    else if (property.PropertyType == typeof(byte[]))
                    {
                        result = string.Join(",", ((byte[])value));
                    }
                    // Array of INT
                    else if (property.PropertyType == typeof(short[]))
                    {
                        result = string.Join(",", ((short[])value));
                    }
                    // Array of UINT
                    else if (property.PropertyType == typeof(ushort[]))
                    {
                        result = string.Join(",", ((ushort[])value));
                    }
                    // Array of REAL
                    else if (property.PropertyType == typeof(float[]))
                    {
                        result = string.Join(",", ((float[])value));
                    }
                }
                else
                {
                    result = value;
                }
            }

            return result;
        }

        /// <summary>
        /// 请求
        /// </summary>
        /// <param name="client">HttpClient</param>
        /// <param name="url">请求地址</param>
        /// <param name="body">请求内容</param>
        /// <param name="retry">重试次数</param>
        /// <param name="log">日志</param>
        /// <returns>结果</returns>
        public static JObject? Request(this HttpClient client, HttpMethod method, string url, object body, int retry = 3, ILog? log = null)
        {
            JObject? result = null;
            //log?.Debug($"Url: {url} Body: {body.ConvertJosn()}");

            try
            {
                StringContent content = new(body.ConvertJosn(ignoreNull: true), Encoding.UTF8, "application/json");

                // 创建请求消息
                HttpRequestMessage request = new HttpRequestMessage
                {
                    Method = method,
                    RequestUri = new Uri(url),
                    Content = content
                };

                // 请求
                using (HttpResponseMessage response = client.SendAsync(request).Result)
                {
                    // 判断请求结果
                    if (response.StatusCode == HttpStatusCode.OK)
                    {
                        // 解析返回结果
                        result = JsonConvert.DeserializeObject<JObject>(response.Content.ReadAsStringAsync().Result);
                    }
                    else
                    {
                        throw new Exception($"{response.ReasonPhrase}");
                    }
                }
            }
            catch (Exception ex)
            {
                // 重试
                if (retry > 0)
                {
                    Thread.Sleep(500);
                    result = Request(client, method, url, body, retry - 1, log);
                }
                else
                {
                    log?.Error(ex.ToString());
                }
            }

            return result;
        }

        /// <summary>
        /// 请求
        /// </summary>
        /// <param name="client">HttpClient</param>
        /// <param name="url">请求地址</param>
        /// <param name="retry">重试次数</param>
        /// <param name="log">日志</param>
        /// <returns>结果</returns>
        public static JObject? Request(this HttpClient client, string url, int retry = 3, ILog? log = null)
        {
            JObject? result = null;
            log?.Debug($"Url: {url}");

            try
            {
                // GET请求
                using (HttpResponseMessage response = client.GetAsync(url).Result)
                {
                    // 判断请求结果
                    if (response.StatusCode == HttpStatusCode.OK)
                    {
                        string json = response.Content.ReadAsStringAsync().Result;

                        if (json.ToLower() == $"{true}".ToLower())
                        {
                            // 解析返回结果
                            result = JsonConvert.DeserializeObject<JObject>("{ StatusCode : 200 }");
                        }
                        else
                        {
                            // 解析返回结果
                            result = JsonConvert.DeserializeObject<JObject>(response.Content.ReadAsStringAsync().Result);
                        }
                    }
                    else
                    {
                        throw new Exception($"{response.ReasonPhrase}");
                    }
                }
            }
            catch (Exception ex)
            {
                // 重试
                if (retry > 1)
                {
                    Thread.Sleep(500);
                    result = Request(client, url, retry - 1, log);
                }
                else
                {
                    log?.Error(ex.ToString());
                }
            }

            return result;
        }

        /// <summary>
        /// 比较文件是否一致
        /// </summary>
        /// <param name="file1">文件1</param>
        /// <param name="file2">文件2</param>
        /// <returns>是否一致</returns>
        public static bool CompareFilesBySHA256(string file1, string file2)
        {
            string hash1 = CalculateFileHashSHA256(file1);
            string hash2 = CalculateFileHashSHA256(file2);
            return hash1 == hash2;
        }

        /// <summary>
        /// 计算文件SHA-256哈希值
        /// </summary>
        /// <param name="file">文件</param>
        /// <param name="retry">重试</param>
        /// <returns>SHA-256哈希值</returns>
        public static string CalculateFileHashSHA256(string file, int retry = 3)
        {
            string result;

            // 此方法与前面计算单个文件哈希值的方法相同
            using (SHA256 sha256 = SHA256.Create())
            {
                try
                {
                    using (FileStream fileStream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
                    {
                        byte[] hashBytes = sha256.ComputeHash(fileStream);
                        result = BitConverter.ToString(hashBytes);
                    }
                }
                catch
                {
                    // 重试
                    if (retry > 1)
                    {
                        Thread.Sleep(500);
                        result = CalculateFileHashSHA256(file, retry - 1);
                    }
                    else
                    {
                        throw;
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 复制文件
        /// </summary>
        /// <param name="source">复制源</param>
        /// <param name="destination">复制目标</param>
        /// <param name="size">缓存大小</param>
        /// <returns>是否成功(0: 成功, -1: 失败, -2: 复制源不存在)</returns>
        public static int FileCopy(string source, string destination, int size = 10 *1024)
        {
            int result = -1;

            try
            {
                // 复制源是否存在
                if (File.Exists(source))
                {
                    // 获取源文件长度
                    long length = new FileInfo(source).Length;

                    using (FileStream sourceStream = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read))
                    using (FileStream destinationStream = new FileStream(destination, FileMode.Create, FileAccess.Write))
                    {
                        byte[] buffer = new byte[length];
                        int bytesRead;
                        while ((bytesRead = sourceStream.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            destinationStream.Write(buffer, 0, bytesRead);
                        }
                    }

                    // 复制成功
                    result = 0;
                }
                else
                {
                    // 复制源不存在
                    result = -2;
                }
            }
            catch
            {
                throw;
            }

            return result;
        }

        /// <summary>
        /// 压缩处理
        /// </summary>
        /// <param name="source">源</param>
        /// <returns>目标</returns>
        public static byte[] Compress(this byte[] source)
        {
            using (MemoryStream desc = new MemoryStream())
            {
                using (System.IO.Compression.GZipStream gzip = new System.IO.Compression.GZipStream(desc, System.IO.Compression.CompressionMode.Compress))
                {
                    gzip.Write(source, 0, source.Length);
                    gzip.Close();
                    return desc.ToArray();
                }
            }
        }

        /// <summary>
        /// 压缩处理
        /// </summary>
        /// <param name="source">源</param>
        /// <param name="zoom">缩放比</param>
        /// <param name="encoder">格式</param>
        /// <param name="quality">质量</param>
        /// <returns></returns>
        public static byte[] Compress(this object source, float zoom = 1, string? encoder = null, long quality = 0)
        {
            byte[] result;

            using (Image image = (source is Image img ? img.Clone() as Image : ((byte[])source).ConvertToBitmap())!)
            {
                if (zoom == 1)
                {
                    using (MemoryStream stream = ConverToStream(image, encoder, quality))
                    {
                        byte[] bytes = stream.ToArray().Compress();
                        result = new byte[bytes.Length];
                        Buffer.BlockCopy(bytes, 0, result, 0, bytes.Length);
                    }
                }
                else
                {
                    // 变更大小
                    int width = (int)(image.Width * zoom);
                    int height = (int)(image.Height * zoom);

                    using (Image pic = image.ResizeImage(width, height))
                    {
                        // 压缩
                        using (MemoryStream stream = ConverToStream(pic, encoder, quality))
                        {
                            byte[] bytes = stream.ToArray().Compress();
                            result = new byte[bytes.Length];
                            Buffer.BlockCopy(bytes, 0, result, 0, bytes.Length);
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 调整画面大小
        /// </summary>
        /// <param name="bitmap">图像</param>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <returns>调整后图像</returns>
        public static Image ResizeImage(this Image image, int width, int height)
        {
            Bitmap result = new Bitmap(width, height);
            using (Graphics g = Graphics.FromImage(result))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                
                using (Image img = (Image)image.Clone())
                {
                    g.DrawImage(img, 0, 0, width, height);
                }
            }
            return result;
        }

        /// <summary>
        /// 调整画面比例
        /// </summary>
        /// <param name="image">图像</param>
        /// <param name="zoom">缩放比</param>
        /// <returns>调整后图像</returns>
        public static Image ResizeImage(this Image image, float zoom = 1)
            => ResizeImage(image, (int)(image.Width * zoom), (int)(image.Height * zoom));

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="image">图像</param>
        /// <param name="encoder">格式</param>
        /// <param name="quality">质量</param>
        /// <returns>字节数组</returns>
        public static byte[] ConvertToBytes(this Image image, string? encoder = null, long quality = 0)
        {
            byte[] result;

            using (Image img = (Image)image.Clone())
            {
                using (MemoryStream stream = ConverToStream(img, encoder, quality))
                {
                    result = new byte[stream.Length];
                    Buffer.BlockCopy(stream.ToArray(), 0, result, 0, result.Length);
                }
            }
            return result;
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="data">输入图片</param>
        /// <returns>位图</returns>
        public static Image ConvertToBitmap(this IntPtr data, uint length)
        {
            byte[] buffer = new byte[(int)length!];
            System.Runtime.InteropServices.Marshal.Copy(data!, buffer, 0, (int)length!);
            return buffer.ConvertToBitmap();
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="bytes">输入图片</param>
        /// <returns>位图</returns>
        public static Image ConvertToBitmap(this byte[] bytes)
        {
            using MemoryStream stream = new MemoryStream(bytes);
            return new Bitmap(stream);
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="bitmap">位图</param>
        /// <param name="encoder">格式</param>
        /// <param name="quality">质量</param>
        /// <returns></returns>
        /// <exception cref="ArgumentException"></exception>
        public static MemoryStream ConverToStream(this Image image, string? encoder = null, long quality = 0)
        {
            Microsoft.IO.RecyclableMemoryStreamManager recyclableMemoryStreamManager = new Microsoft.IO.RecyclableMemoryStreamManager();
            MemoryStream stream = recyclableMemoryStreamManager.GetStream();
            ImageCodecInfo? imageCodecInfo = GetImageCoderInfo(encoder ?? "jpeg");

            if (imageCodecInfo == null)
            {
                throw new ArgumentException($"编码格式无效 {encoder}");
            }

            EncoderParameters? param = null;
            if (quality > 0)
            {
                param = new EncoderParameters();
                param.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
            }
            image.Save(stream, imageCodecInfo, param);
            return stream;
        }

        /// <summary>
        /// 获取图像编码信息
        /// </summary>
        /// <param name="encoder">编码</param>
        /// <returns>编码信息</returns>
        public static ImageCodecInfo? GetImageCoderInfo(string encoder)
        {
            if (encoder.Equals("jpg", StringComparison.OrdinalIgnoreCase))
            {
                encoder = "jpeg";
            }
            return ImageCodecInfo.GetImageEncoders().FirstOrDefault(x => $"image/{encoder}".Equals(x.MimeType, StringComparison.OrdinalIgnoreCase));
        }
    }
}
