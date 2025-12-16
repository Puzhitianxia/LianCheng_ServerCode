using System.Text.Json;
using System.Text.Json.Serialization;

namespace CoreLibrary.Class
{
    /// <summary>
    /// 时间格式转换
    /// </summary>
    public class DateTimeConverter : JsonConverter<DateTime>
    {
        /// <summary>
        /// 格式化字符串
        /// </summary>
        public string FormatString = "yyyy-MM-dd HH:mm:ss.fff";

        /// <summary>
        /// 构造函数
        /// </summary>
        public DateTimeConverter() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="format">格式化字符串</param>
        public DateTimeConverter(string format)
        {
            FormatString = format;
        }

        /// <summary>
        /// 读取
        /// </summary>
        /// <param name="reader"></param>
        /// <param name="typeToConvert"></param>
        /// <param name="options"></param>
        /// <returns></returns>
        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            DateTime? result = null;

            if (reader.TokenType == JsonTokenType.String)
            {
                if (DateTime.TryParse(reader.GetString(), out DateTime date))
                {
                    result = date;
                }
            }

            return result ?? reader.GetDateTime();
        }

        /// <summary>
        /// 写入
        /// </summary>
        /// <param name="writer"></param>
        /// <param name="value"></param>
        /// <param name="options"></param>
        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToString(FormatString));
        }
    }
}
