using Newtonsoft.Json;
using System.Text.Json.Serialization;
using System.Text.Json;

namespace RemoteDesktopAgent
{
    public static class Unities
    {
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
    }
}
