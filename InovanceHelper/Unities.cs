using System.Collections;
using System.Reflection;
using System.Text.Json.Serialization;

namespace InovanceHelper
{
    public static class Unities
    {
        /// <summary>
        /// 字符串显示
        /// </summary>
        /// <param name="obj">对象</param>
        /// <param name="display">-1: Default、0: Char、1: Hex、2: Dec、3: String</param>
        /// <param name="separator">数组分隔符</param>
        /// <returns>显示内容</returns>
        public static string ToString(this object obj, int display = -1, string separator = ",")
        {
            string result;
            Type type = obj.GetType();

            if (type.IsArray)
            {
                if (type == typeof(BOOL[]))
                {
                    BOOL[] bitArray = (BOOL[])obj;
                    result = bitArray.Length == 1 ? $"{bitArray[0]}" : string.Join(separator, ((BOOL[])obj).Select(x => x.Value ? "1" : "0"));
                }
                else if (type == typeof(BYTE[]))
                {
                    // Hex
                    if (display == 1)
                    {
                        result = string.Join("-", ((BYTE[])obj).Select(x => x.Hex));
                    }
                    else
                    {
                        result = string.Join(",", ((BYTE[])obj).Select(x => x.Value.ToString()));
                    }
                }
                else if (type == typeof(CHAR[]))
                {
                    // Hex
                    if (display == 1)
                    {
                        result = string.Join("-", ((CHAR[])obj).Select(x => x.Hex));
                    }
                    // Dec
                    else if (display == 2)
                    {
                        result = string.Join(",", ((CHAR[])obj).Select(x => x.Dec.ToString()));
                    }
                    // String
                    else if (display == 3)
                    {
                        result = string.Join("", Convert.ToBase64String(((CHAR[])obj).Select(x => x.Value).ToArray()));
                    }
                    // Char
                    else
                    {
                        result = string.Concat(((CHAR[])obj).Select(x => x.Char.ToString()));
                    }
                }
                else if (type == typeof(SINT[]))
                {
                    result = string.Join(separator, ((SINT[])obj).Select(x => x.ToString()));
                }
                else if (type == typeof(INT[]))
                {
                    result = string.Join(separator, ((INT[])obj).Select(x => x.ToString()));
                }
                else if (type == typeof(DINT[]))
                {
                    result = string.Join(separator, ((DINT[])obj).Select(x => x.ToString()));
                }
                else if (type == typeof(LINT[]))
                {
                    result = string.Join(separator, ((LINT[])obj).Select(x => x.ToString()));
                }
                else if (type == typeof(USINT[]))
                {
                    result = string.Join(separator, ((USINT[])obj).Select(x => x.ToString()));
                }
                else if (type == typeof(UINT[]))
                {
                    result = string.Join(separator, ((UINT[])obj).Select(x => x.ToString()));
                }
                else if (type == typeof(UDINT[]))
                {
                    result = string.Join(separator, ((UDINT[])obj).Select(x => x.ToString()));
                }
                else if (type == typeof(ULINT[]))
                {
                    result = string.Join(separator, ((ULINT[])obj).Select(x => x.ToString()));
                }
                else if (type == typeof(REAL[]))
                {
                    result = string.Join(separator, ((REAL[])obj).Select(x => x.ToString()));
                }
                else if (type == typeof(LREAL[]))
                {
                    result = string.Join(separator, ((LREAL[])obj).Select(x => x.ToString()));
                }
                else if (type == typeof(WORD[]))
                {
                    // Char
                    if (display == 0)
                    {
                        result = string.Join("", ((WORD[])obj).Select(x => x.Char.ToString()));
                    }
                    // Hex
                    else if (display == 1)
                    {
                        result = string.Join("-", ((WORD[])obj).Select(x => x.Hex));
                    }
                    // Dec
                    else if (display == 2)
                    {
                        result = string.Join(",", ((WORD[])obj).Select(x => x.Dec.ToString()));
                    }
                    // String
                    else if (display == 3)
                    {
                        result = string.Join("", ((WORD[])obj).Select(x => x.String));
                    }
                    // Default
                    else
                    {
                        result = string.Join("-", ((WORD[])obj).Select(x => x.Hex));
                    }
                }
                else if (type == typeof(DWORD[]))
                {
                    // Char
                    if (display == 0)
                    {
                        result = string.Join("", ((DWORD[])obj).Select(x => x.Char.ToString()));
                    }
                    // Hex
                    else if (display == 1)
                    {
                        result = string.Join("-", ((DWORD[])obj).Select(x => x.Hex));
                    }
                    // Dec
                    else if (display == 2)
                    {
                        result = string.Join(",", ((DWORD[])obj).Select(x => x.Dec.ToString()));
                    }
                    // String
                    else if (display == 3)
                    {
                        result = string.Join("", ((DWORD[])obj).Select(x => x.String));
                    }
                    // Default
                    else
                    {
                        result = string.Join("-", ((DWORD[])obj).Select(x => x.Hex));
                    }
                }
                else if (type == typeof(LWORD[]))
                {
                    // Char
                    if (display == 0)
                        {
                        result = string.Join("", ((LWORD[])obj).Select(x => x.Char.ToString()));
                    }
                    // Hex
                    else if (display == 1)
                    {
                        result = string.Join("-", ((LWORD[])obj).Select(x => x.Hex));
                    }
                    // Dec
                    else if (display == 2)
                    {
                        result = string.Join(",", ((LWORD[])obj).Select(x => x.Dec.ToString()));
                    }
                    // String
                    else if (display == 3)
                    {
                        result = string.Join("", ((LWORD[])obj).Select(x => x.String));
                    }
                    // Default
                    else
                    {
                        result = string.Join("-", ((LWORD[])obj).Select(x => x.Hex));
                    }
                }
                else if (type == typeof(DATE[]))
                {
                    // Dec
                    if (display == 2)
                    {
                        result = string.Join(",", ((DATE[])obj).Select(x => x.Dec.ToString()));
                    }
                    // String
                    else
                    {
                        result = string.Join(",", ((DATE[])obj).Select(x => x.String));
                    }
                }
                else if (type == typeof(TIME[]))
                {
                    // Dec
                    if (display == 2)
                    {
                        result = string.Join(",", ((TIME[])obj).Select(x => x.Dec.ToString()));
                    }
                    // String
                    else
                    {
                        result = string.Join(",", ((TIME[])obj).Select(x => x.String));
                    }
                }
                else if (type == typeof(DATETIME[]))
                {
                    // Dec
                    if (display == 2)
                    {
                        result = string.Join(",", ((DATETIME[])obj).Select(x => x.Dec.ToString()));
                    }
                    // String
                    else
                    {
                        result = string.Join(",", ((DATETIME[])obj).Select(x => x.String));
                    }
                }
                else
                {
                    result = string.Empty;
                }
            }
            else if (type == typeof(BOOL))
            {
                result = ((BOOL)obj).ToString();
            }
            else if (type == typeof(BYTE))
            {
                // Hex
                if (display == 1)
                {
                    result = ((BYTE)obj).Hex;
                }
                else
                {
                    result = ((BYTE)obj).String;
                }
            }
            else if (type == typeof(CHAR))
            {
                // Char
                if (display == 0)
                {
                    result = $"{((CHAR)obj).Char}";
                }
                // Hex
                else if (display == 1)
                {
                    result = ((CHAR)obj).Hex;
                }
                // Dec
                else if (display == 2)
                {
                    result = $"{((CHAR)obj).Dec}";
                }
                // String
                else if (display == 3)
                {
                    result = ((CHAR)obj).String;
                }
                // Default
                else
                {
                    result = $"{((CHAR)obj).Char}";
                }
            }
            else if (type == typeof(char))
            {
                // Char
                if (display == 0)
                {
                    result = $"{obj}";
                }
                // Hex
                else if (display == 1)
                {
                    result = new CHAR { Char = (char)obj }.Hex;
                }
                // Dec
                else if (display == 2)
                {
                    result = $"{new CHAR { Char = (char)obj }.Dec}";
                }
                // String
                else if (display == 3)
                {
                    result = new CHAR { Char = (char)obj }.String;
                }
                // Default
                else
                {
                    result = $"{obj}";
                }
            }
            else if (type == typeof(WORD))
            {
                // Char
                if (display == 0)
                {
                    result = ((WORD)obj).Char;
                }
                // Hex
                else if (display == 1)
                {
                    result = ((WORD)obj).Hex;
                }
                // Dec
                else if (display == 2)
                {
                    result = $"{((WORD)obj).Dec}";
                }
                // String
                else if (display == 3)
                {
                    result = $"{((WORD)obj).String}";
                }
                // Default
                else
                {
                    result = ((WORD)obj).ToString();
                }
            }
            else if (type == typeof(DWORD))
            {
                // Char
                if (display == 0)
                {
                    result = ((DWORD)obj).Char;
                }
                // Hex
                else if (display == 1)
                {
                    result = ((DWORD)obj).Hex;
                }
                // Dec
                else if (display == 2)
                {
                    result = $"{((DWORD)obj).Dec}";
                }
                // String
                else if (display == 3)
                {
                    result = $"{((DWORD)obj).String}";
                }
                // Default
                else
                {
                    result = ((DWORD)obj).ToString();
                }
            }
            else if (type == typeof(LWORD))
            {
                // Char
                if (display == 0)
                {
                    result = ((LWORD)obj).Char;
                }
                // Hex
                else if (display == 1)
                {
                    result = ((LWORD)obj).Hex;
                }
                // Dec
                else if (display == 2)
                {
                    result = $"{((LWORD)obj).Dec}";
                }
                // String
                else if (display == 3)
                {
                    result = $"{((LWORD)obj).String}";
                }
                // Default
                else
                {
                    result = ((LWORD)obj).ToString();
                }
            }
            else if (type == typeof(DATE))
            {
                if (display == 2)
                {
                    result = $"{((DATE)obj).Dec}";
                }
                else
                {
                    result = ((DATE)obj).String;
                }
            }
            else if (type == typeof(TIME))
            {
                if (display == 2)
                {
                    result = $"{((TIME)obj).Dec}";
                }
                else
                {
                    result = ((TIME)obj).String;
                }
            }
            else if (type == typeof(DATETIME))
            {
                if (display == 2)
                {
                    result = $"{((DATETIME)obj).Dec}";
                }
                else
                {
                    result = ((DATETIME)obj).String;
                }
            }
            else if (type == typeof(STRING))
            {
                result = ((STRING)obj).String;
            }
            else
            {
                result = $"{obj}";
            }

            return result;
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="source">源对象</param>
        /// <param name="info">补充信息</param>
        /// <returns>
        ///   变更对象
        ///     InovanceHelper -> byte[]
        ///     PlcPoint -> InovanceHelper
        /// </returns>
        public static object? ChangeType(this object source, object? info = null)
        {
            // 返回值
            object? result = null;

            // 空对象返回
            if (source == null) return null;

            // 获取类型
            Type sourceType = source.GetType();

            if (sourceType.Namespace == "InovanceHelper")
            {
                if (sourceType.IsArray)
                {
                    if (sourceType == typeof(BOOL[]))
                    {
                        // 获取Byte大小
                        int length = (((BOOL[])source).Length + 7) / 8;
                        byte[] bytes = new byte[length];
                        // 获取Value值
                        BitArray bitArray = new BitArray(((BOOL[])source).Select(b => b.Value).ToArray());
                        bitArray.CopyTo(bytes, 0);
                        result = bytes;
                    }
                    else if (sourceType == typeof(BYTE[]))
                    {
                        result = ((BYTE[])source).Select(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(CHAR[]))
                    {
                        result = ((CHAR[])source).Select(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(SINT[]))
                    {
                        result = ((SINT[])source).Select(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(INT[]))
                    {
                        result = ((INT[])source).SelectMany(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(DINT[]))
                    {
                        result = ((DINT[])source).SelectMany(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(LINT[]))
                    {
                        result = ((LINT[])source).SelectMany(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(USINT[]))
                    {
                        result = ((USINT[])source).Select(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(UINT[]))
                    {
                        result = ((UINT[])source).SelectMany(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(UDINT[]))
                    {
                        result = ((UDINT[])source).SelectMany(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(ULINT[]))
                    {
                        result = ((ULINT[])source).SelectMany(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(REAL[]))
                    {
                        result = ((REAL[])source).SelectMany(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(LREAL[]))
                    {
                        result = ((LREAL[])source).SelectMany(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(WORD[]))
                    {
                        result = ((WORD[])source).SelectMany(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(DWORD[]))
                    {
                        result = ((DWORD[])source).SelectMany(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(LWORD[]))
                    {
                        result = ((LWORD[])source).SelectMany(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(DATE[]))
                    {
                        result = ((DATE[])source).SelectMany(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(TIME[]))
                    {
                        result = ((TIME[])source).SelectMany(b => b.Value).ToArray();
                    }
                    else if (sourceType == typeof(DATETIME[]))
                    {
                        result = ((DATETIME[])source).SelectMany(b => b.Value).ToArray();
                    }
                }
                else
                {
                    // 获取Value值
                    result = sourceType.GetProperty("Value")!.GetValue(source)!;
                }
            }
            else
            {
                // 变换类型
                Type? type = Assembly.GetExecutingAssembly().GetType($"InovanceHelper.{sourceType.Name}");

                // 有效类型的场合
                if (type != null)
                {
                    // 数组的场合
                    if (type.IsArray)
                    {
                        // 获取数组长度
                        int length = ((Array)source).Length;

                        // 创建实例
                        result = Activator.CreateInstance(type, length)!;

                        // 获取数组元素类型
                        Type elementType = type.GetElementType()!;

                        for (int i = 0; i < length; i++)
                        {
                            // 实例化数组元素
                            object element = Activator.CreateInstance(elementType)!;
                            // 获取源值
                            object? value = ((Array)source).GetValue(i)?.GetValue("Value");

                            if (value != null)
                            {
                                // 设定属性值
                                elementType.GetProperty("Value")!.SetValue(element, value);
                            }
                            // 设定数组元素值
                            ((Array)result).SetValue(element, i);
                        }
                    }
                    else
                    {
                        // 获取值
                        object value = sourceType.GetProperty("Value")!.GetValue(source)!;

                        // 创建实例
                        result = Activator.CreateInstance(type)!;

                        // 设定值
                        type.GetProperty("Value")!.SetValue(result, value);
                    }
                }
                else if (sourceType.Namespace == "System" && info != null)
                {
                    PropertyInfo? property = info as PropertyInfo;
                    PlcPoint? point = info as PlcPoint;

                    // BOOL类型
                    if (property?.PropertyType == typeof(bool) || property?.PropertyType.Name == "BOOL" || (point?.Type == "BOOL" && (point?.Length ?? 0) <= 1))
                    {
                        result = new BOOL() { Value = $"{source}".Trim() == "1" || $"{source}".Trim().ToLower() == "true" };
                    }
                    // BOOL数组
                    else if (property?.PropertyType == typeof(bool[]) || property?.PropertyType.Name == "BOOL[]" || (point?.Type == "BOOL" && (point?.Length ?? 0) > 1))
                    {
                        // Boolean值
                        if (sourceType == typeof(bool[]))
                        {
                            result = ((bool[])source).Select(b => new BOOL { Value = b }).ToArray();
                        }
                        // 字符串
                        else if (sourceType == typeof(string))
                        {
                            result = $"{source}".Split(',').Select(b => new BOOL { Value = $"{b}".Trim() == "1" || $"{b}".Trim().ToLower() == "true" }).ToArray();
                        }
                    }
                    // BYTE类型
                    else if (property?.PropertyType == typeof(byte) || property?.PropertyType.Name == "BYTE" || (point?.Type == "BYTE" && (point?.Length ?? 0) <= 1))
                    {
                        // CHAR类型
                        if (property?.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "CharAttribute")?.AttributeType != null)
                        {
                            // Char值
                            if (source is char c)
                            {
                                result = new CHAR() { Char = c };
                            }
                            // 十六进制
                            else if (sourceType == typeof(string))
                            {
                                result = new CHAR() { Hex = $"{source}".Trim() };
                            }
                            // 十进制
                            else
                            {
                                result = new CHAR() { Dec = byte.Parse($"{source}".Trim()) };
                            }
                        }
                        else if (source is string str)
                        {
                            result = new BYTE() { Hex = str };
                        }
                        else
                        {
                            result = new BYTE() { Value = byte.Parse($"{source}") };
                        }
                    }
                    // BYTE数组
                    else if (property?.PropertyType == typeof(byte[]) || property?.PropertyType.Name == "BYTE[]" || (point?.Type == "BYTE" && (point?.Length ?? 0) > 1))
                    {
                        // CHAR类型
                        if (property?.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "CharAttribute")?.AttributeType != null)
                        {
                            byte[] read = source is string str ? str.Select(c => (byte)c).ToArray() : source is char[] chars ? Array.ConvertAll(chars, c => (byte)c) : (byte[])source;

                            // 数组
                            if (read.Length > 1)
                            {
                                result = (read).Select(b => new CHAR { Value = b }).ToArray();
                            }
                            else
                            {
                                result = new CHAR() { Value = read[0] };
                            }
                        }
                        // BYTE数组
                        else if (sourceType == typeof(byte[]))
                        {
                            result = ((byte[])source).Select(b => new BYTE { Value = b }).ToArray();
                        }
                        // 字符串
                        else if (sourceType == typeof(string))
                        {
                            result = $"{source}".Split(',').Select(b => new BYTE { Value = byte.Parse(b.Trim()) }).ToArray();
                        }
                    }
                    // CHAR类型
                    else if (property?.PropertyType == typeof(char) || property?.PropertyType.Name == "CHAR" || (point?.Type == "CHAR" && (point?.Length ?? 0) <= 1))
                    {
                        // Char值
                        if (sourceType == typeof(char))
                        {
                            result = new CHAR() { Char = (char)source };
                        }
                        // 十六进制
                        else if (sourceType == typeof(string))
                        {
                            result = new CHAR() { Hex = $"{source}".Trim() };
                        }
                        // 十进制
                        else
                        {
                            result = new CHAR() { Dec = byte.Parse($"{source}".Trim()) };
                        }
                    }
                    // CHAR数组
                    else if (property?.PropertyType == typeof(char[]) || property?.PropertyType.Name == "CHAR[]" || (point?.Type == "CHAR" && (point?.Length ?? 0) > 1))
                    {
                        // Char值
                        if (sourceType == typeof(char[]))
                        {
                            result = ((char[])source).Select(c => new CHAR { Value = (byte)c }).ToArray();
                        }
                        // 字符串
                        else if (sourceType == typeof(string))
                        {
                            result = $"{source}".Select(c => new CHAR { Value = (byte)c }).ToArray();
                        }
                    }
                    // SINT类型
                    else if (property?.PropertyType == typeof(sbyte) || property?.PropertyType.Name == "SINT" || (point?.Type == "SINT" && (point?.Length ?? 0) <= 1))
                    {
                        result = new SINT() { Dec = sbyte.Parse($"{source}") };
                    }
                    // SINT数组
                    else if (property?.PropertyType == typeof(sbyte[]) || property?.PropertyType.Name == "SINT[]" || (point?.Type == "SINT" && (point?.Length ?? 0) > 1))
                    {
                        // 数值
                        if (sourceType == typeof(sbyte[]))
                        {
                            result = ((sbyte[])source).Select(d => new SINT { Dec = d }).ToArray();
                        }
                        // 数值
                        else if (sourceType == typeof(byte[]))
                        {
                            result = ((byte[])source).Select(d => new SINT { Dec = (sbyte)d }).ToArray();
                        }
                        // 字符串
                        else if (sourceType == typeof(string))
                        {
                            result = $"{source}".Split(',').Select(d => new SINT { Dec = sbyte.Parse(d.Trim()) }).ToArray();
                        }
                    }
                    // USINT类型
                    else if (property?.PropertyType.Name == "USINT" || (point?.Type == "USINT" && (point?.Length ?? 0) <= 1))
                    {
                        result = new USINT() { Dec = byte.Parse($"{source}") };
                    }
                    // USINT数组
                    else if (property?.PropertyType.Name == "USINT[]" || (point?.Type == "USINT" && (point?.Length ?? 0) > 1))
                    {
                        // 数值
                        if (sourceType == typeof(byte[]))
                        {
                            result = ((byte[])source).Select(d => new USINT { Dec = d }).ToArray();
                        }
                        // 字符串
                        else if (sourceType == typeof(string))
                        {
                            result = $"{source}".Split(',').Select(d => new USINT { Dec = byte.Parse(d.Trim()) }).ToArray();
                        }
                    }
                    // INT类型
                    else if (property?.PropertyType == typeof(short) || property?.PropertyType.Name == "INT" || (point?.Type == "INT" && (point?.Length ?? 0) <= 1))
                    {
                        result = new INT() { Dec = short.Parse($"{source}") };
                    }
                    // INT数组
                    else if (property?.PropertyType == typeof(short[]) || property?.PropertyType.Name == "INT[]" || (point?.Type == "INT" && (point?.Length ?? 0) > 1))
                    {
                        // 数值
                        if (sourceType == typeof(short[]))
                        {
                            result = ((short[])source).Select(d => new INT { Dec = d }).ToArray();
                        }
                        // 数值
                        else if (sourceType == typeof(int[]))
                        {
                            result = ((int[])source).Select(d => new INT { Dec = (short)d }).ToArray();
                        }
                        // 字符串
                        else if (sourceType == typeof(string))
                        {
                            result = $"{source}".Split(',').Select(d => new INT { Dec = short.Parse(d.Trim()) }).ToArray();
                        }
                    }
                    // UINT类型 or WORD类型
                    else if (property?.PropertyType == typeof(ushort) || property?.PropertyType.Name == "UINT" || (point?.Type == "UINT" && (point?.Length ?? 0) <= 1) ||
                             property?.PropertyType.Name == "WORD" || (point?.Type == "WORD" && (point?.Length ?? 0) <= 1))
                    {
                        // WORD类型
                        if (property?.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "WordAttribute")?.AttributeType != null ||
                            property?.PropertyType.Name == "WORD" || point?.Type == "WORD")
                        {
                            // 十六进制
                            if (sourceType == typeof(string))
                            {
                                result = new WORD() { Hex = $"{source}" };
                            }
                            // 十进制
                            else
                            {
                                result = new WORD() { Dec = ushort.Parse($"{source}") };
                            }
                        }
                        // UINT类型
                        else
                        {
                            result = new UINT() { Dec = ushort.Parse($"{source}") };
                        }
                    }
                    // UINT数组 or WORD数组
                    else if (property?.PropertyType == typeof(ushort[]) || property?.PropertyType.Name == "UINT[]" || (point?.Type == "UINT" && (point?.Length ?? 0) > 1) ||
                             property?.PropertyType.Name == "WORD[]" || (point?.Type == "WORD" && (point?.Length ?? 0) > 1))
                    {
                        // WORD类型
                        if (property?.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "WordAttribute")?.AttributeType != null ||
                            property?.PropertyType.Name == "WORD[]" || point?.Type == "WORD")
                        {
                            // 十六进制
                            if (sourceType == typeof(string))
                            {
                                result = $"{source}".Split('-').Select(h => new WORD { Hex = h.Trim() }).ToArray();
                            }
                            // 十进制
                            else
                            {
                                result = ((ushort[])source).Select(d => new WORD { Dec = d }).ToArray();
                            }
                        }
                        // UINT类型
                        else if (sourceType == typeof(ushort[]))
                        {
                            result = ((ushort[])source).Select(d => new UINT { Dec = d }).ToArray();
                        }
                        else
                        {
                            result = $"{source}".Split(',').Select(d => new UINT { Dec = ushort.Parse(d.Trim()) }).ToArray();
                        }
                    }
                    // DINT类型
                    else if (property?.PropertyType == typeof(int) || property?.PropertyType.Name == "DINT" || (point?.Type == "DINT" && (point?.Length ?? 0) <= 1))
                    {
                        result = new DINT() { Dec = int.Parse($"{source}") };
                    }
                    // DINT数组
                    else if (property?.PropertyType == typeof(int[]) || property?.PropertyType.Name == "DINT[]" || (point?.Type == "DINT" && (point?.Length ?? 0) > 1))
                    {
                        // 数值
                        if (sourceType == typeof(int[]))
                        {
                            result = ((int[])source).Select(d => new DINT { Dec = d }).ToArray();
                        }
                        // 字符串
                        else if (sourceType == typeof(string))
                        {
                            result = $"{source}".Split(',').Select(d => new DINT { Dec = short.Parse(d.Trim()) }).ToArray();
                        }
                    }
                    // UDINT类型 or DWORD类型
                    else if (property?.PropertyType == typeof(uint) || property?.PropertyType.Name == "UDINT" || (point?.Type == "UDINT" && (point?.Length ?? 0) <= 1) ||
                             property?.PropertyType.Name == "DWORD" || (point?.Type == "DWORD" && (point?.Length ?? 0) <= 1))
                    {
                        // WORD类型
                        if (property?.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "WordAttribute")?.AttributeType != null ||
                            property?.PropertyType.Name == "DWORD" || point?.Type == "DWORD")
                        {
                            // 十六进制
                            if (sourceType == typeof(string))
                            {
                                result = new DWORD() { Hex = $"{source}" };
                            }
                            // 十进制
                            else
                            {
                                result = new DWORD() { Dec = uint.Parse($"{source}") };
                            }
                        }
                        // UDINT类型
                        else
                        {
                            result = new UDINT() { Dec = uint.Parse($"{source}") };
                        }
                    }
                    // UDINT数组 or DWORD数组
                    else if (property?.PropertyType == typeof(uint[]) || property?.PropertyType.Name == "UDINT[]" || (point?.Type == "UDINT" && (point?.Length ?? 0) > 1) ||
                             property?.PropertyType.Name == "DWORD[]" || (point?.Type == "DWORD" && (point?.Length ?? 0) > 1))
                    {
                        // DWORD类型
                        if (property?.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "WordAttribute")?.AttributeType != null ||
                            property?.PropertyType.Name == "DWORD[]" || point?.Type == "DWORD")
                        {
                            // 十六进制
                            if (sourceType == typeof(string))
                            {
                                result = $"{source}".Split('-').Select(h => new DWORD { Hex = h.Trim() }).ToArray();
                            }
                            // 十进制
                            else
                            {
                                result = ((uint[])source).Select(d => new DWORD { Dec = d }).ToArray();
                            }
                        }
                        // UDINT类型
                        else if (sourceType == typeof(uint[]))
                        {
                            result = ((uint[])source).Select(d => new UDINT { Dec = d }).ToArray();
                        }
                        else
                        {
                            result = $"{source}".Split(',').Select(d => new UDINT { Dec = uint.Parse(d.Trim()) }).ToArray();
                        }
                    }
                    // LINT类型
                    else if (property?.PropertyType == typeof(long) || property?.PropertyType.Name == "LINT" || (point?.Type == "LINT" && (point?.Length ?? 0) <= 1))
                    {
                        result = new LINT() { Dec = long.Parse($"{source}") };
                    }
                    // LINT数组
                    else if (property?.PropertyType == typeof(long[]) || property?.PropertyType.Name == "LINT[]" || (point?.Type == "LINT" && (point?.Length ?? 0) > 1))
                    {
                        // 数值
                        if (sourceType == typeof(long[]))
                        {
                            result = ((long[])source).Select(d => new LINT { Dec = d }).ToArray();
                        }
                        // 字符串
                        else if (sourceType == typeof(string))
                        {
                            result = $"{source}".Split(',').Select(d => new LINT { Dec = long.Parse(d.Trim()) }).ToArray();
                        }
                    }
                    // ULINT类型 or LWORD类型
                    else if (property?.PropertyType == typeof(ulong) || property?.PropertyType.Name == "ULINT" || (point?.Type == "ULINT" && (point?.Length ?? 0) <= 1) ||
                             property?.PropertyType.Name == "LWORD" || (point?.Type == "LWORD" && (point?.Length ?? 0) <= 1))
                    {
                        // WORD类型
                        if (property?.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "WordAttribute")?.AttributeType != null ||
                            property?.PropertyType.Name == "LWORD" || point?.Type == "LWORD")
                        {
                            // 十六进制
                            if (sourceType == typeof(string))
                            {
                                result = new LWORD() { Hex = $"{source}" };
                            }
                            // 十进制
                            else
                            {
                                result = new LWORD() { Dec = ulong.Parse($"{source}") };
                            }
                        }
                        // LWORD类型
                        else
                        {
                            result = new ULINT() { Dec = ulong.Parse($"{source}") };
                        }
                    }
                    // ULINT数组 or LWORD数组
                    else if (property?.PropertyType == typeof(ulong[]) || property?.PropertyType.Name == "ULINT[]" || (point?.Type == "ULINT" && (point?.Length ?? 0) > 1) ||
                             property?.PropertyType.Name == "LWORD[]" || (point?.Type == "LWORD" && (point?.Length ?? 0) > 1))
                    {
                        // LWORD类型
                        if (property?.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "WordAttribute")?.AttributeType != null ||
                            property?.PropertyType.Name == "LWORD[]" || point?.Type == "LWORD")
                        {
                            // 十六进制
                            if (sourceType == typeof(string))
                            {
                                result = $"{source}".Split('-').Select(h => new LWORD { Hex = h.Trim() }).ToArray();
                            }
                            // 十进制
                            else
                            {
                                result = ((ulong[])source).Select(d => new LWORD { Dec = d }).ToArray();
                            }
                        }
                        // ULINT类型
                        else if (sourceType == typeof(ulong[]))
                        {
                            result = ((ulong[])source).Select(d => new ULINT { Dec = d }).ToArray();
                        }
                        else
                        {
                            result = $"{source}".Split(',').Select(d => new ULINT { Dec = ulong.Parse(d.Trim()) }).ToArray();
                        }
                    }
                    // REAL类型
                    else if (property?.PropertyType == typeof(float) || property?.PropertyType.Name == "REAL" || (point?.Type == "REAL" && (point?.Length ?? 0) <= 1))
                    {
                        result = new REAL() { Dec = float.Parse($"{source}") };
                    }
                    // REAL数组
                    else if (property?.PropertyType == typeof(float[]) || property?.PropertyType.Name == "REAL[]" || (point?.Type == "REAL" && (point?.Length ?? 0) > 1))
                    {
                        // 数值
                        if (sourceType == typeof(float[]))
                        {
                            result = ((float[])source).Select(d => new REAL { Dec = d }).ToArray();
                        }
                        // 字符串
                        else if (sourceType == typeof(string))
                        {
                            result = $"{source}".Split(',').Select(d => new REAL { Dec = float.Parse(d.Trim()) }).ToArray();
                        }
                    }
                    // LREAL类型
                    else if (property?.PropertyType == typeof(double) || property?.PropertyType.Name == "LREAL" || (point?.Type == "LREAL" && (point?.Length ?? 0) <= 1))
                    {
                        result = new LREAL() { Dec = double.Parse($"{source}") };
                    }
                    // LREAL数组
                    else if (property?.PropertyType == typeof(double[]) || property?.PropertyType.Name == "LREAL[]" || (point?.Type == "LREAL" && (point?.Length ?? 0) > 1))
                    {
                        // 数值
                        if (sourceType == typeof(double[]))
                        {
                            result = ((double[])source).Select(d => new LREAL { Dec = d }).ToArray();
                        }
                        // 字符串
                        else if (sourceType == typeof(string))
                        {
                            result = $"{source}".Split(',').Select(d => new LREAL { Dec = double.Parse(d.Trim()) }).ToArray();
                        }
                    }
                    // STRING类型
                    else if (property?.PropertyType == typeof(string))
                    {
                        CustomAttributeData? attirbute = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "StringAttribute");
                        if ((int)(attirbute?.ConstructorArguments[0].Value ?? 0) == 0)
                        {
                            // 长度
                            int length = (int)(attirbute?.ConstructorArguments[1].Value ?? 254);
                            result = new STRING()
                            {
                                Size = length,
                                String = $"{source}"
                            };
                        }
                    }
                    // STRING类型
                    else if (point?.Type == "STRING")
                    {
                        // 长度
                        int length = point.Length ?? 254;
                        result = new STRING()
                        {
                            Size = length,
                            String = $"{source}"
                        };
                    }
                    // DATE类型
                    else if (property?.PropertyType.Name == "DATE" || (point?.Type == "DATE" && (point?.Length ?? 0) <= 1))
                    {
                        if (source is string)
                        {
                            result = new DATE() { String = $"{source}" };
                        }
                        else
                        {
                            result = new DATE() { Dec = uint.Parse($"{source}") };
                        }
                    }
                    // DATE数组
                    else if (property?.PropertyType.Name == "DATE[]" || (point?.Type == "DATE" && (point?.Length ?? 0) > 1))
                    {
                        // 数值
                        if (sourceType == typeof(ushort[]))
                        {
                            result = ((ushort[])source).Select(d => new DATE { Dec = d }).ToArray();
                        }
                        // 数值
                        else if (sourceType == typeof(int[]))
                        {
                            result = ((int[])source).Select(d => new DATE { Dec = (uint)d }).ToArray();
                        }
                        // 日期
                        else if (source is DateTime[] date)
                        {
                            result = date.Select(d => new DATE { String = d.ToString() }).ToArray();
                        }
                        // 字符串
                        else if (source is string[] strs)
                        {
                            result = strs.Select(s => new DATE { String = s }).ToArray();
                        }
                        // 字符串
                        else if (source is string)
                        {
                            result = $"{source}".Split(',').Select(d => new DATE { String = d.Trim() }).ToArray();
                        }
                    }
                    // TIME类型
                    else if (property?.PropertyType.Name == "TIME" || (point?.Type == "TIME" && (point?.Length ?? 0) <= 1))
                    {
                        if (source is string)
                        {
                            result = new TIME() { String = $"{source}" };
                        }
                        else
                        {
                            result = new TIME() { Dec = uint.Parse($"{source}") };
                        }
                    }
                    // TIME数组
                    else if (property?.PropertyType.Name == "TIME[]" || (point?.Type == "TIME" && (point?.Length ?? 0) > 1))
                    {
                        // 数值
                        if (sourceType == typeof(int[]))
                        {
                            result = ((int[])source).Select(d => new TIME { Dec = (uint)d }).ToArray();
                        }
                        // 字符串
                        else if (source is string)
                        {
                            result = $"{source}".Split(',').Select(d => new TIME { String = d.Trim() }).ToArray();
                        }
                    }
                    // DATETIME类型
                    else if (property?.PropertyType.Name == "DATETIME" || (point?.Type == "DATETIME" && (point?.Length ?? 0) <= 1))
                    {
                        result = new DATETIME() { String = $"{source}" };
                    }
                    // DATETIME数组
                    else if (property?.PropertyType.Name == "DATETIME[]" || (point?.Type == "DATETIME" && (point?.Length ?? 0) > 1))
                    {
                        // 日期
                        if (source is DateTime[] datetime)
                        {
                            result = datetime.Select(d => new DATETIME { String = d.ToString("yyyy-MM-dd HH:mm:ss") }).ToArray();
                        }
                        // 字符串
                        else if (source is string[] strs)
                        {
                            result = strs.Select(d => new DATETIME { String = d.Trim() }).ToArray();
                        }
                        // 字符串
                        else if (source is string)
                        {
                            result = $"{source}".Split(',').Select(d => new DATETIME { String = d.Trim() }).ToArray();
                        }
                    }
                    else
                    {
                        result = source;
                    }
                }
                else
                {
                    result = source;
                }
            }

            return result;
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <typeparam name="T">泛型</typeparam>
        /// <param name="source">源对象</param>
        /// <returns>变换对象</returns>
        public static object? ChangeType<T>(this object source)
        {
            object? result = null;
            Type type = source.GetType();

            if (source is Array array)
            {
                // 实例化数组
                Array copy = Array.CreateInstance(typeof(T), array.Length);
                for (int i = 0; i < array.Length; i++)
                {
                    copy.SetValue((T)(array.GetValue(i)!.ChangeType<T>())!, i);
                }
                result = copy;
            }
            else if (type.Name is "BOOL" or "BYTE" or "SINT" or "USINT")
            {
                PropertyInfo? property = type.GetProperty("Value");
                if (property != null)
                {
                    result = (T)property.GetValue(source)!;
                }
            }
            else if (type.Name is "CHAR")
            {
                result = (T)type.GetProperty("Char")!.GetValue(source)!;
            }
            else if (type.Name is "INT" or "DINT" or "LINT" or "UINT" or "UDINT" or "ULINT" or "REAL" or "LREAL")
            {
                result = (T)type.GetProperty("Dec")!.GetValue(source)!;
            }
            else if (type.Name is "WORD" or "DWORD" or "LWORD")
            {
                result = (T)type.GetProperty("Dec")!.GetValue(source)!;
            }
            else
            {
                result = (T)type.GetProperty("String")!.GetValue(source)!;
            }

            return result;
        }

        /// <summary>
        /// 类型变换
        /// </summary>
        /// <param name="value">表示值</param>
        /// <param name="type">类型</param>
        /// <param name="display">0: Char、1: Hex、2: Dec、3: String</param>
        /// <param name="size">长度</param>
        /// <returns>变换对象</returns>
        public static object ChangeType(string value, string type, int display = 1, int size = 1)
        {
            // 返回值
            object result;

            // 变换类型
            Type? inovanceType = Assembly.GetExecutingAssembly().GetType($"InovanceHelper.{type}{(size > 1 && type != "STRING" ? "[]" : "")}");

            // 有效类型的场合
            if (inovanceType != null)
            {
                // 数组的场合
                if (inovanceType.IsArray)
                {
                    // 创建实例
                    result = Activator.CreateInstance(inovanceType, size)!;
                    // 获取数组元素类型
                    Type elementType = inovanceType.GetElementType()!;

                    // 分割数组值
                    string[] array;
                    if (type == "BYTE")
                    {
                        // Hex
                        if (display == 1)
                        {
                            string[] read = value.Split('-');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Hex")!.SetValue(element, (i < size && i < read.Length) ? read[i] : "00");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        else
                        {
                            array = value.Split(',');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("String")!.SetValue(element, (i < size && i < array.Length) ? array[i] : "0");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                    }
                    else if (type == "CHAR")
                    {
                        // Char
                        if (display == 0)
                        {
                            byte[] read = System.Text.Encoding.ASCII.GetBytes(value);

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Dec")!.SetValue(element, (i < size && i < read.Length) ? read[i] : (byte)32);
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // Hex
                        else if (display == 1)
                        {
                            string[] read = value.Split('-');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Hex")!.SetValue(element, (i < size && i < read.Length) ? read[i] : "20");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // Dec
                        else if (display == 2)
                        {
                            string[] read = value.Split(',');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Dec")!.SetValue(element, (i < size && i < read.Length) ? string.IsNullOrEmpty(read[i]) ? (byte)32 : Convert.ChangeType(read[i], elementType.GetProperty("Dec")!.PropertyType) : (byte)32);
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // String
                        else if (display == 3)
                        {
                            byte[] read = Convert.FromBase64String(value);

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Dec")!.SetValue(element, (i < size && i < read.Length) ? read[i] : (byte)32);
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                    }
                    else if (type == "WORD")
                    {
                        // Char
                        if (display == 0)
                        {
                            byte[] charArray = value.Select(c => (byte)c).ToArray();

                            for (int i = 0; i < charArray.Length; i += 2)
                            {
                                byte[] bytes = new byte[2];

                                if (i < charArray.Length)
                                {
                                    if ((i + 1) < charArray.Length)
                                    {
                                        if (charArray[i + 1] != 0)
                                        {
                                            bytes[0] = charArray[i + 1];
                                            bytes[1] = charArray[i];
                                        }
                                        else
                                        {
                                            bytes[0] = charArray[i];
                                        }
                                    }
                                    else
                                    {
                                        bytes[1] = charArray[i];
                                    }
                                }

                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Value")!.SetValue(element, bytes);
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i / 2);
                            }
                        }
                        // Hex
                        else if (display == 1)
                        {
                            string[] read = value.Split('-');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Hex")!.SetValue(element, (i < size && i < read.Length) ? read[i] : "00");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // Dec
                        else if (display == 2)
                        {
                            string[] read = value.Split(',');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Dec")!.SetValue(element, (i < size && i < read.Length) ? Convert.ChangeType(read[i], elementType.GetProperty("Dec")!.PropertyType) : (ushort)0);
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // String
                        else if (display == 3)
                        {
                            string[] read = value.Select(c => ((int)c).ToString("X2")).ToArray();

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Hex")!.SetValue(element, (i < size && i < read.Length) ? read[i] : "00");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                    }
                    else if (type == "DWORD")
                    {
                        // Char
                        if (display == 0)
                        {
                            string[] read = Enumerable.Range(0, (int)Math.Ceiling((double)value.Length / 4)).Select(i => value.Substring(i * 4, Math.Min(4, value.Length - i * 4))).ToArray();

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Char")!.SetValue(element, i < read.Length ? read[i] : "\0\0\0\0");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // Hex
                        else if (display == 1)
                        {
                            string[] read = value.Split('-');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Hex")!.SetValue(element, (i < size && i < read.Length) ? read[i] : "00");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // Dec
                        else if (display == 2)
                        {
                            string[] read = value.Split(',');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Dec")!.SetValue(element, (i < size && i < read.Length) ? Convert.ChangeType(read[i], elementType.GetProperty("Dec")!.PropertyType) : (uint)0);
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // String
                        else if (display == 3)
                        {
                            string[] read = Enumerable.Range(0, value.Length).Where(i => i % 2 == 0).Select(i => i + 1 < value.Length ? value.Substring(i, 2) : value.Substring(i, 1)).ToArray();

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("String")!.SetValue(element, (i < read.Length) ? read[i] : "");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                    }
                    else if (type == "LWORD")
                    {
                        // Char
                        if (display == 0)
                        {
                            string[] read = Enumerable.Range(0, (int)Math.Ceiling((double)value.Length / 8)).Select(i => value.Substring(i * 8, Math.Min(8, value.Length - i * 8))).ToArray();

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Char")!.SetValue(element, i < read.Length ? read[i] : "\0\0\0\0\0\0\0\0");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // Hex
                        else if (display == 1)
                        {
                            string[] read = value.Split('-');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Hex")!.SetValue(element, (i < size && i < read.Length) ? read[i] : "00");
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // Dec
                        else if (display == 2)
                        {
                            string[] read = value.Split(',');

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;
                                // 设定属性值
                                elementType.GetProperty("Dec")!.SetValue(element, (i < size && i < read.Length) ? Convert.ChangeType(read[i], elementType.GetProperty("Dec")!.PropertyType) : (short)0);
                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                        // String
                        else if (display == 3)
                        {
                            byte[] read = System.Text.Encoding.Unicode.GetBytes(value);
                            List<byte[]> bytes = Enumerable.Range(0, (int)Math.Ceiling((double)read.Length / 8)).Select(i => read.Skip(i * 8).Take(8).ToArray()).ToList();

                            for (int i = 0; i < size; i++)
                            {
                                // 实例化数组元素
                                object element = Activator.CreateInstance(elementType)!;

                                if (i < bytes.Count)
                                {
                                    byte[] write = new byte[bytes[i].Length];

                                    for (int j = 0; j < bytes[i].Length / 2; j++)
                                    {
                                        if (bytes[i][j * 2 + 1] == 0)
                                        {
                                            write[j * 2] = bytes[i][j * 2 + 1];
                                            write[j * 2 + 1] = bytes[i][j * 2];
                                        }
                                        else
                                        {
                                            write[j * 2] = bytes[i][j * 2];
                                            write[j * 2 + 1] = bytes[i][j * 2 + 1];
                                        }
                                    }

                                    if (write[write.Length - 1] == 0)
                                    {
                                        for (int j = write.Length - 1; j >= 2 && write[write.Length - 1] == 0; j -= 2)
                                        {
                                            Array.Copy(write, 0, write, 2, write.Length - 2);
                                            write[0] = 0;
                                            write[1] = 0;
                                        }
                                    }

                                    // 设定属性值
                                    elementType.GetProperty("Hex")!.SetValue(element, BitConverter.ToString(write).Replace("-", "").PadLeft(8, '0'));
                                }
                                else
                                {
                                    // 设定属性值
                                    elementType.GetProperty("Hex")!.SetValue(element, "");
                                }

                                // 设定数组元素值
                                ((Array)result).SetValue(element, i);
                            }
                        }
                    }
                    else if (type == "DATE")
                    {
                        array = value.Split(',');

                        for (int i = 0; i < size; i++)
                        {
                            // 实例化数组元素
                            object element = Activator.CreateInstance(elementType)!;

                            // Dec
                            if (display == 2)
                            {
                                // 设定属性值
                                elementType.GetProperty("Dec")!.SetValue(element, (i < size && i < array.Length) ? uint.Parse(array[i]) : (uint)0);
                            }
                            else
                            {
                                // 设定属性值
                                elementType.GetProperty("String")!.SetValue(element, (i < size && i < array.Length) ? array[i] : "1970-01-01");
                            }
                            // 设定数组元素值
                            ((Array)result).SetValue(element, i);
                        }
                    }
                    else if (type == "TIME")
                    {
                        array = value.Split(',');

                        for (int i = 0; i < size; i++)
                        {
                            // 实例化数组元素
                            object element = Activator.CreateInstance(elementType)!;
                            // 设定属性值
                            elementType.GetProperty("String")!.SetValue(element, (i < size && i < array.Length) ? array[i] : "0MS");
                            // 设定数组元素值
                            ((Array)result).SetValue(element, i);
                        }
                    }
                    else if (type == "DATETIME")
                    {
                        array = value.Split(',');

                        for (int i = 0; i < size; i++)
                        {
                            // 实例化数组元素
                            object element = Activator.CreateInstance(elementType)!;

                            // Dec
                            if (display == 2)
                            {
                                // 设定属性值
                                elementType.GetProperty("Dec")!.SetValue(element, (i < size && i < array.Length) ? uint.Parse(array[i]) : (uint)0);
                            }
                            else
                            {
                                // 设定属性值
                                elementType.GetProperty("String")!.SetValue(element, (i < size && i < array.Length) ? array[i] : "1970-01-01");
                            }
                            // 设定数组元素值
                            ((Array)result).SetValue(element, i);
                        }
                    }
                    else
                    {
                        array = value.Split(',');

                        for (int i = 0; i < size; i++)
                        {
                            // 实例化数组元素
                            object element = Activator.CreateInstance(elementType)!;
                            // 设定属性值
                            elementType.GetProperty("String")!.SetValue(element, (i < size && i < array.Length) ? array[i] : "0");
                            // 设定数组元素值
                            ((Array)result).SetValue(element, i);
                        }
                    }
                }
                else
                {
                    // 创建实例
                    result = Activator.CreateInstance(inovanceType)!;

                    // Char
                    if (display == 0)
                    {
                        // 获取Char属性
                        PropertyInfo? property = inovanceType.GetProperty("Char");
                        if (property != null)
                        {
                            // 设定值
                            property.SetValue(result, type == "CHAR" ? (!string.IsNullOrEmpty(value) ? value : " ").ToCharArray()[0] : value);
                        }
                        else
                        {
                            // 获取String属性
                            property = inovanceType.GetProperty("String");
                            if (property != null)
                            {
                                // 设定值
                                property!.SetValue(result, value);
                            }
                        }
                    }
                    // Hex
                    else if (display == 1)
                    {
                        // 获取Hex属性
                        PropertyInfo? property = inovanceType.GetProperty("Hex");
                        if (property != null)
                        {
                            // 设定值
                            property.SetValue(result, value);
                        }
                        else
                        {
                            // 获取String属性
                            property = inovanceType.GetProperty("String");
                            if (property != null)
                            {
                                // 设定值
                                property!.SetValue(result, value);
                            }
                        }
                    }
                    // Dec
                    else if (display == 2)
                    {
                        // 获取Dec属性
                        PropertyInfo? property = inovanceType.GetProperty("Dec");
                        if (property != null && type != "BOOL")
                        {
                            // 设定值
                            property.SetValue(result, Convert.ChangeType(value, property.PropertyType));
                        }
                        else
                        {
                            // 获取String属性
                            property = inovanceType.GetProperty("String");
                            if (property != null)
                            {
                                // 设定值
                                property!.SetValue(result, value);
                            }
                        }
                    }
                    // String
                    else if (display == 3)
                    {
                        // 获取Dec属性
                        PropertyInfo? property = inovanceType.GetProperty("String");
                        if (property != null)
                        {
                            // 设定值
                            property.SetValue(result, type == "WORD" ? value[0] : value);
                        }
                    }
                }
            }
            else
            {
                result = value;
            }

            return result;
        }

        /// <summary>
        /// 转换为PLC类型
        /// </summary>
        /// <param name="property">属性</param>
        /// <returns>PLC类型</returns>
        public static string ConvertType(this PropertyInfo property)
        {
            string? result = null;
            string type = property.PropertyType.Name.TrimEnd('[', ']');

            switch (type)
            {
                case nameof(Boolean):
                    result = "BOOL";
                    break;
                case nameof(SByte):
                    result = "SINT";
                    break;
                case nameof(Byte):
                    result = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "CharAttribute")?.AttributeType != null ? "CHAR" : "BYTE";
                    break;
                case nameof(Char):
                    result = "CHAR";
                    break;
                case nameof(Int16):
                    result = "INT";
                    break;
                case nameof(Int32):
                    result = "DINT";
                    break;
                case nameof(Int64):
                    result = "LINT";
                    break;
                case nameof(Single):
                    result = "REAL";
                    break;
                case nameof(Double):
                    result = "LREAL";
                    break;
                case nameof(UInt16):
                    result = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "WordAttribute")?.AttributeType != null ? "WORD" : "UINT";
                    break;
                case nameof(UInt32):
                    result = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "WordAttribute")?.AttributeType != null ? "DWORD" : "UDINT";
                    break;
                case nameof(UInt64):
                    result = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "WordAttribute")?.AttributeType != null ? "LWORD" : "ULINT";
                    break;
                case nameof(String):
                    result = "STRING";
                    break;
                default:
                    result = type;
                    break;
            }

            return result ?? string.Empty;
        }

        /// <summary>
        /// 获取点位值
        /// </summary>
        /// <param name="point">点位</param>
        /// <param name="tag">标签</param>
        /// <returns></returns>
        public static object? GetValue(this object point, string tag)
        {
            Type type = point.GetType();
            PropertyInfo? property = type.GetProperty(tag);
            return property?.GetValue(point);
        }

        /// <summary>
        /// 项目设定
        /// </summary>
        /// <param name="property">项目属性</param>
        /// <param name="entity">表</param>
        /// <param name="realMaxValue">real类型最大值</param>
        /// <param name="value">设定值</param>
        public static bool SetValue(this PropertyInfo property, object entity, object value, double? realMaxValue = null)
        {
            try
            {
                // Boolean
                if (property.PropertyType == typeof(bool))
                {
                    property.SetValue(entity, $"{value}" == "1" || $"{value}".ToLower() == "true");
                }
                // Array of Boolean
                else if (property.PropertyType == typeof(bool[]))
                {
                    bool[] conver = $"{value.ToString(2)}"
                        .Trim('[', ']')
                        .Split(',')
                        .Select(s => s.Trim() == "1" ? true : s.Trim() == "0" ? false : Convert.ToBoolean(s.Trim()))
                        .ToArray();
                    property.SetValue(entity, conver);
                }
                // Sint
                else if (property.PropertyType == typeof(sbyte))
                {
                    sbyte conver = Convert.ToSByte($"{value}");
                    property.SetValue(entity, conver);
                }
                // Array of Sint
                else if (property.PropertyType == typeof(sbyte[]))
                {
                    sbyte[] conver = $"{value.ToString(2)}"
                        .Trim('[', ']')
                        .Split(',')
                        .Select(s => Convert.ToSByte(s.Trim()))
                        .ToArray();
                    property.SetValue(entity, conver);
                }
                // Byte
                else if (property.PropertyType == typeof(byte))
                {
                    byte conver = Convert.ToByte($"{value.ToString(2)}");
                    property.SetValue(entity, conver);
                }
                // Array of Char or Array of Byte
                else if (property.PropertyType == typeof(byte[]))
                {
                    byte[] read = value is CHAR c ? [c.Value] :
                                  value is BYTE b ? [b.Value] :
                                  value is BYTE[] bytes ? bytes.Select(b => b.Value).ToArray() :
                                  value is CHAR[] chars ? chars.Select(b => b.Value).ToArray() :
                                  Convert.FromBase64String($"{value}".Trim('"'));
                    byte[] write = (byte[])property.GetValue(entity)!;

                    for (int i = 0; i < write.Length; i++)
                    {
                        if (i < read.Length)
                        {
                            write[i] = read[i];
                        }
                        else
                        {
                            // 空格
                            write[i] = 32;
                        }
                    }
                    property.SetValue(entity, write);
                }
                // Char
                else if (property.PropertyType == typeof(char))
                {
                    char conver = Convert.ToChar($"{value}");
                    property.SetValue(entity, conver);
                }
                // Array of Char
                else if (property.PropertyType == typeof(char[]))
                {
                    property.SetValue(entity, ((CHAR[])value).Select(c => c.Char).ToArray());
                }
                // Int
                else if (property.PropertyType == typeof(short))
                {
                    short conver = Convert.ToInt16($"{value}");
                    property.SetValue(entity, conver);
                }
                // Array of Int
                else if (property.PropertyType == typeof(short[]))
                {
                    short[] conver = $"{value.ToString(2)}"
                        .Trim('[', ']')
                        .Split(',')
                        .Select(s => Convert.ToInt16(s.Trim()))
                        .ToArray();
                    property.SetValue(entity, conver);
                }
                // DInt
                else if (property.PropertyType == typeof(int))
                {
                    int conver = Convert.ToInt32($"{value}");
                    property.SetValue(entity, conver);
                }
                // Array of DInt
                else if (property.PropertyType == typeof(int[]))
                {
                    int[] conver = $"{value.ToString(2)}"
                        .Trim('[', ']')
                        .Split(',')
                        .Select(s => Convert.ToInt32(s.Trim()))
                        .ToArray();
                    property.SetValue(entity, conver);
                }
                // LInt
                else if (property.PropertyType == typeof(long))
                {
                    long conver = Convert.ToInt64($"{value}");
                    property.SetValue(entity, conver);
                }
                // Array of LInt
                else if (property.PropertyType == typeof(long[]))
                {
                    long[] conver = $"{value.ToString(2)}"
                        .Trim('[', ']')
                        .Split(',')
                        .Select(s => Convert.ToInt64(s.Trim()))
                        .ToArray();
                    property.SetValue(entity, conver);
                }
                // UInt or Word
                else if (property.PropertyType == typeof(ushort))
                {
                    ushort conver = Convert.ToUInt16(value is WORD word ? $"{word.Dec}" : value is UINT uInt ? $"{uInt.Dec}" : $"{value}");
                    property.SetValue(entity, conver);
                }
                // Array of UInt or Word
                else if (property.PropertyType == typeof(ushort[]))
                {
                    ushort[] conver = $"{value.ToString(2)}"
                        .Trim('[', ']')
                        .Split(',')
                        .Select(s => Convert.ToUInt16(s.Trim()))
                        .ToArray();
                    property.SetValue(entity, conver);
                }
                // UDInt or DWord
                else if (property.PropertyType == typeof(uint))
                {
                    uint conver = Convert.ToUInt32(value is DWORD word ? $"{word.Dec}" : value is UDINT uInt ? $"{uInt.Dec}" : $"{value}");
                    property.SetValue(entity, conver);
                }
                // Array of UDInt or DWord
                else if (property.PropertyType == typeof(uint[]))
                {
                    uint[] conver = $"{value.ToString(2)}"
                        .Trim('[', ']')
                        .Split(',')
                        .Select(s => Convert.ToUInt32(s.Trim()))
                        .ToArray();
                    property.SetValue(entity, conver);
                }
                // ULInt or LWord
                else if (property.PropertyType == typeof(ulong))
                {
                    ulong conver = Convert.ToUInt64(value is LWORD word ? $"{word.Dec}" : value is ULINT uInt ? $"{uInt.Dec}" : $"{value}");
                    property.SetValue(entity, conver);
                }
                // Array of ULInt or LWord
                else if (property.PropertyType == typeof(ulong[]))
                {
                    ulong[] conver = $"{value.ToString(2)}"
                        .Trim('[', ']')
                        .Split(',')
                        .Select(s => Convert.ToUInt64(s.Trim()))
                        .ToArray();
                    property.SetValue(entity, conver);
                }
                // Real
                else if (property.PropertyType == typeof(float))
                {
                    float conver = Convert.ToSingle($"{value.ToString(2)}");

                    // 解决Real精度问题
                    if (realMaxValue != null && conver > realMaxValue)
                    {
                        conver = (float)realMaxValue;
                    }
                    property.SetValue(entity, conver);
                }
                // Array of Real
                else if (property.PropertyType == typeof(float[]))
                {
                    float[] conver = $"{value.ToString(2)}"
                        .Trim('[', ']')
                        .Split(',')
                        .Select(s => Convert.ToSingle(s.Trim()))
                        .ToArray();
                    property.SetValue(entity, conver);
                }
                // LReal
                else if (property.PropertyType == typeof(double))
                {
                    double conver = Convert.ToDouble($"{value.ToString(2)}");

                    // 解决Real精度问题
                    if (realMaxValue != null && conver > realMaxValue)
                    {
                        conver = (double)realMaxValue;
                    }
                    property.SetValue(entity, conver);
                }
                // Array of LReal
                else if (property.PropertyType == typeof(double[]))
                {
                    double[] conver = $"{value.ToString(2)}"
                        .Trim('[', ']')
                        .Split(',')
                        .Select(s => Convert.ToDouble(s.Trim()))
                        .ToArray();
                    property.SetValue(entity, conver);
                }
                // String
                else if (property.PropertyType == typeof(string))
                {
                    property.SetValue(entity, $"{value}");
                }
                else
                {
                    throw new Exception($"{property.Name} 类型有误: {property.PropertyType}");
                }
            }
            catch (FormatException ex)
            {
                throw new FormatException($"{property.Name}: {ex.Message}", ex);
            }

            return true;
        }

        /// <summary>
        /// 类型比较
        /// </summary>
        /// <param name="source">源对象</param>
        /// <param name="target">比较对象</param>
        /// <returns></returns>
        public static new bool Equals(object source, object? target)
        {
            bool result = false;

            if (source.Equals(target))
            {
                result = true;
            }
            else if (target != null)
            {
                Type type = source.GetType();

                if (type.Namespace == "System")
                {
                    result = source is Array ?
                        source is bool[]? ((bool[])source).SequenceEqual((bool[])target) :
                        source is sbyte[]? ((sbyte[])source).SequenceEqual((sbyte[])target) :
                        source is byte[]? ((byte[])source).SequenceEqual((byte[])target) :
                        source is char[]? ((char[])source).SequenceEqual((char[])target) :
                        source is short[]? ((short[])source).SequenceEqual((short[])target) :
                        source is int[]? ((int[])source).SequenceEqual((int[])target) :
                        source is long[]? ((long[])source).SequenceEqual((long[])target) :
                        source is ushort[]? ((ushort[])source).SequenceEqual((ushort[])target) :
                        source is uint[]? ((uint[])source).SequenceEqual((uint[])target) :
                        source is ulong[]? ((ulong[])source).SequenceEqual((ulong[])target) :
                        source is float[]? ((float[])source).SequenceEqual((float[])target) :
                        source is double[]? ((double[])source).SequenceEqual((double[])target) :
                        ((byte[])source).SequenceEqual((byte[])target) : source.Equals(target);
                }
                else if (source is Array array)
                {
                    // 获取Value属性
                    PropertyInfo? property = type.GetElementType()?.GetProperty("Value");

                    if (property != null)
                    {
                        // 数组元素比较
                        for (int i = 0; i < array.Length; i++)
                        {
                            result = property.PropertyType.IsArray ?
                                ((byte[])property.GetValue(array.GetValue(i))!).SequenceEqual((byte[])property.GetValue(((Array)target).GetValue(i))!) :
                                property.GetValue(array.GetValue(i))!.Equals(property.GetValue(((Array)target).GetValue(i)));

                            if (!result)
                            {
                                break;
                            }
                        }
                    }
                }
                else
                {
                    // 获取Value属性
                    PropertyInfo? property = type.GetProperty("Value");

                    if (property != null)
                    {
                        result = property.PropertyType.IsArray ?
                            ((byte[])property.GetValue(source)!).SequenceEqual((byte[])property.GetValue(target)!) :
                            property.GetValue(source)!.Equals(property.GetValue(target));
                    }
                    else
                    {
                        bool isConsistent = true;
                        PropertyInfo[] properties = type.GetProperties();
                        for (int i = 0; i < properties.Length; i++)
                        {
                            property = properties[i];
                            if (!Equals(property.GetValue(source)!, property.GetValue(target)))
                            {
                                isConsistent = false;
                                break;
                            }
                        }
                        result = isConsistent;
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 获取地址
        /// </summary>
        /// <param name="obj">实体</param>
        /// <param name="tag">标签</param>
        /// <returns>地址</returns>
        public static List<string> GetAddress(this object obj, string tag)
        {
            // 地址
            List<string> address = new List<string>();

            if (obj is List<PlcPoint> list)
            {
                foreach (PlcPoint item in list)
                {
                    // 数组
                    if (item.Length > 1 && item.Type != "STRING")
                    {
                        for (int i = 0; i < item.Length; i++)
                        {
                            address.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : string.Empty)}{item.Name}[{i}]");
                        }
                    }
                    else
                    {
                        address.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : string.Empty)}{item.Name}");
                    }
                }
            }
            else
            {
                Type type = obj.GetType();

                // 取得DB块项目
                PropertyInfo[] propertyInfo = type.GetProperties();

                foreach (PropertyInfo property in propertyInfo)
                {
                    // 获取属性名特性
                    JsonPropertyNameAttribute? column = property.GetCustomAttribute(typeof(JsonPropertyNameAttribute)) as JsonPropertyNameAttribute;
                    // 标签
                    string name = string.IsNullOrEmpty(column?.Name) ? property.Name : column.Name;

                    // 数组
                    if (property.PropertyType.IsArray)
                    {
                        // 获取值
                        Array array = (Array)property.GetValue(obj)!;
                        for (int i = 0; i < array.Length; i++)
                        {
                            address.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : string.Empty)}{name}[{i}]");
                        }
                    }
                    // 非数组
                    else
                    {
                        address.Add($"{(!string.IsNullOrEmpty(tag) ? $"{tag}." : string.Empty)}{name}");
                    }
                }
            }

            return address;
        }
    }
}
