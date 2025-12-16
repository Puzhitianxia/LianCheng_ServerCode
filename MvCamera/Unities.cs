using Newtonsoft.Json;
using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace HikVisionCamera
{
    public static class Unities
    {
        /// <summary>
        /// 配置文件路径
        /// </summary>
        public static string Cwd { get; set; } = AppDomain.CurrentDomain.BaseDirectory;

        /// <summary>
        /// 设备参数配置路径
        /// </summary>
        public static string LayoutPath { get; set; } = Path.Combine("Config", "layout.json");

        /// <summary>
        /// 自动处理配置路径
        /// </summary>
        public static string AutomationPath { get; set; } = Path.Combine("Config", "automation.json");
        public static bool IsAutomationEnable { get; set; } = false;

        /// <summary>
        /// 虚拟设备配置路径
        /// </summary>
        public static string VirtualDevicePath { get; set; } = Path.Combine("Config", "virtual.json");

        /// <summary>
        /// 拍照保存路径
        /// </summary>
        public static string CapturePath { get; set; } = @"Capture";

        /// <summary>
        /// 录像保存路径
        /// </summary>
        public static string RecordPath { get; set; } = @"Record";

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

            return string.IsNullOrEmpty(json) ? default :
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
        /// 设置控件双缓冲
        /// </summary>
        /// <param name="obj">控件</param>
        /// <param name="value">值</param>
        public static void SetDoubleBuffered(this Control control, object? value)
        {
            control.GetType()
                .GetProperty("DoubleBuffered", BindingFlags.NonPublic | BindingFlags.Instance)?
                .SetValue(control, value, null);
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="data">输入图片</param>
        /// <returns>位图</returns>
        public static Bitmap ConvertToBitmap(this IntPtr data, uint length)
        {
            byte[] buffer = new byte[(int)length!];
            System.Runtime.InteropServices.Marshal.Copy((IntPtr)data!, buffer, 0, (int)length!);
            return buffer.ConvertToBitmap();
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="bytes">输入图片</param>
        /// <returns>位图</returns>
        public static Bitmap ConvertToBitmap(this byte[] bytes) => new Bitmap(new MemoryStream(bytes));
    }
}
