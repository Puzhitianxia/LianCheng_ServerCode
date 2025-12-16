using System.Text;

namespace S7Helper
{
    /// <summary>
    /// BOOL类型
    /// </summary>
    public class BOOL
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public bool Value { get; set; }

        /// <summary>
        /// 数值
        /// </summary>
        public sbyte Dec
        {
            get => (sbyte)(Value ? 1 : 0);
            set => Value = value == 1;
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => Value.ToString();
            set => Value = value == "1" || (value == "0" || value == "" ? false : bool.Parse(value));
        }
        public override string ToString() => String;
    }

    /// <summary>
    /// BYTE类型
    /// </summary>
    public class BYTE
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte Value { get; set; }

        /// <summary>
        /// 十六进制值
        /// </summary>
        public string Hex
        {
            get => string.Format("{0:X2}", Value);
            set => Value = Convert.ToByte(string.IsNullOrEmpty(value) ? "00" : value, 16);
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => Value.ToString();
            set => Value = string.IsNullOrEmpty(value) ? (byte)0 : byte.Parse(value);
        }
        public override string ToString() => String;
    }

    /// <summary>
    /// CHAR类型
    /// </summary>
    public class CHAR
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte Value { get; set; }

        /// <summary>
        /// Char值
        /// </summary>
        public char Char
        {
            get => (char)Value;
            set => Value = (byte)value;
        }

        /// <summary>
        /// 十进制值
        /// </summary>
        public byte Dec
        {
            get => Value;
            set => Value = value;
        }

        /// <summary>
        /// 十六进制值
        /// </summary>
        public string Hex
        {
            get => string.Format("{0:X2}", Dec);
            set => Value = Convert.ToByte(string.IsNullOrEmpty(value) ?　"00" : value, 16);
        }

        /// <summary>
        /// Base64编码串
        /// </summary>
        public string String
        {
            get => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{Char}"));
            set => Value = Convert.FromBase64String(value)[0];
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public override string ToString() => Char.ToString();
    }

    /// <summary>
    /// SINT类型
    /// </summary>
    public class SINT
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public sbyte Value { get; set; }

        /// <summary>
        /// 数值
        /// </summary>
        public sbyte Dec
        {
            get => Value;
            set => Value = value;
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => Dec.ToString();
            set => Dec = string.IsNullOrEmpty(value) ? (sbyte)0 : sbyte.Parse(value);
        }
        public override string ToString() => String;
    }

    /// <summary>
    /// INT类型
    /// </summary>
    public class INT
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[2];

        /// <summary>
        /// 数值
        /// </summary>
        public short Dec
        {
            get => BitConverter.ToInt16(Value.Reverse().ToArray(), 0);
            set => Value = BitConverter.GetBytes(value).Reverse().ToArray();
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => Dec.ToString();
            set => Dec = string.IsNullOrEmpty(value) ? (short)0 : short.Parse(value);
        }
        public override string ToString() => String;
    }

    /// <summary>
    /// DINT类型
    /// </summary>
    public class DINT
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[4];

        /// <summary>
        /// 数值
        /// </summary>
        public int Dec
        {
            get => BitConverter.ToInt32(Value.Reverse().ToArray(), 0);
            set => Value = BitConverter.GetBytes(value).Reverse().ToArray();
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => Dec.ToString();
            set => Dec = string.IsNullOrEmpty(value) ? (int)0 : int.Parse(value);
        }
        public override string ToString() => String;
    }

    /// <summary>
    /// LINT类型
    /// </summary>
    public class LINT
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[8];

        /// <summary>
        /// 数值
        /// </summary>
        public long Dec
        {
            get => BitConverter.ToInt64(Value.Reverse().ToArray(), 0);
            set => Value = BitConverter.GetBytes(value).Reverse().ToArray();
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => Dec.ToString();
            set => Dec = string.IsNullOrEmpty(value) ? (long)0 : long.Parse(value);
        }
        public override string ToString() => String;
    }

    /// <summary>
    /// USINT类型
    /// </summary>
    public class USINT
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte Value { get; set; }

        /// <summary>
        /// 数值
        /// </summary>
        public byte Dec
        {
            get => Value;
            set => Value = value;
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => Dec.ToString();
            set => Dec = string.IsNullOrEmpty(value) ? (byte)0 : byte.Parse(value);
        }
        public override string ToString() => String;
    }

    /// <summary>
    /// UINT类型
    /// </summary>
    public class UINT
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[2];

        /// <summary>
        /// 数值
        /// </summary>
        public ushort Dec
        {
            get => BitConverter.ToUInt16(Value.Reverse().ToArray(), 0);
            set => Value = BitConverter.GetBytes(value).Reverse().ToArray();
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => Dec.ToString();
            set => Dec = string.IsNullOrEmpty(value) ? (ushort)0 : ushort.Parse(value);
        }
        public override string ToString() => String;
    }

    /// <summary>
    /// UDINT类型
    /// </summary>
    public class UDINT
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[4];

        /// <summary>
        /// 数值
        /// </summary>
        public uint Dec
        {
            get => BitConverter.ToUInt32(Value.Reverse().ToArray(), 0);
            set => Value = BitConverter.GetBytes(value).Reverse().ToArray();
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => Dec.ToString();
            set => Dec = string.IsNullOrEmpty(value) ? (uint)0 : uint.Parse(value);
        }
        public override string ToString() => String;
    }

    /// <summary>
    /// ULINT类型
    /// </summary>
    public class ULINT
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[8];

        /// <summary>
        /// 数值
        /// </summary>
        public ulong Dec
        {
            get => BitConverter.ToUInt64(Value.Reverse().ToArray(), 0);
            set => Value = BitConverter.GetBytes(value).Reverse().ToArray();
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => Dec.ToString();
            set => Dec = string.IsNullOrEmpty(value) ? (ulong)0 : ulong.Parse(value);
        }
        public override string ToString() => String;
    }

    /// <summary>
    /// REAL类型
    /// </summary>
    public class REAL
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[4];

        /// <summary>
        /// 数值
        /// </summary>
        public float Dec
        {
            get => BitConverter.ToSingle(Value.Reverse().ToArray(), 0);
            set => Value = BitConverter.GetBytes(value).Reverse().ToArray();
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => Dec.ToString();
            set => Dec = string.IsNullOrEmpty(value) ? (float)0 : float.Parse(value);
        }
        public override string ToString() => String;
    }

    /// <summary>
    /// LREAL类型
    /// </summary>
    public class LREAL
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[8];

        /// <summary>
        /// 数值
        /// </summary>
        public double Dec
        {
            get => BitConverter.ToDouble(Value.Reverse().ToArray(), 0);
            set => Value = BitConverter.GetBytes(value).Reverse().ToArray();
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => Dec.ToString();
            set => Dec = string.IsNullOrEmpty(value) ? (double)0 : double.Parse(value);
        }
        public override string ToString() => String;
    }

    /// <summary>
    /// WORD类型
    /// </summary>
    public class WORD
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[2];

        /// <summary>
        /// 双字节字符串
        /// </summary>
        public string Char
        {
            get => Encoding.ASCII.GetString(Value[0] == 0 ? [Value[1], 0] : Value);
            set
            {
                if (!string.IsNullOrEmpty(value))
                {
                    byte[] bytes = Encoding.ASCII.GetBytes(value);
                    Value = (bytes.Length < 2 || bytes[1] == 0) ? [0, bytes[0]] : bytes;
                }
            }
        }

        /// <summary>
        /// 十进制值
        /// </summary>
        public ushort Dec
        {
            get => Convert.ToUInt16(Hex, 16);
            set => Value = BitConverter.GetBytes(value).Reverse().ToArray();
        }

        /// <summary>
        /// 十六进制值
        /// </summary>
        public string Hex
        {
            get => Convert.ToHexString(Value).PadLeft(4, '0');
            set => Dec = Convert.ToUInt16(value.PadLeft(4, '0'), 16);
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public char String
        {
            get => Convert.ToChar(Dec);
            set => Dec = Convert.ToUInt16(value);
        }
        public override string ToString() => Hex.ToString();
    }

    /// <summary>
    /// DWORD类型
    /// </summary>
    public class DWORD
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[4];

        /// <summary>
        /// 双字节字符串
        /// </summary>
        public string Char
        {
            get
            {
                byte[] bytes = new byte[Value.Length];
                Array.Copy(Value, bytes, Value.Length);

                for (int i = 0; i < bytes.Length; i += 2)
                {
                    if (bytes[i] == 0)
                    {
                        bytes[i] = bytes[i + 1];
                        bytes[i + 1] = 0;
                    }
                }

                if (bytes[0] == 0)
                {
                    for (int i = 0; i < bytes.Length && bytes[0] == 0; i += 2)
                    {
                        Array.Copy(bytes, 2, bytes, 0, bytes.Length - 2);
                        bytes[bytes.Length - 2] = 0;
                        bytes[bytes.Length - 1] = 0;
                    }
                }

                return Encoding.ASCII.GetString(bytes);
            }
            set
            {
                if (!string.IsNullOrEmpty(value))
                {
                    byte[] bytes = new byte[Value.Length];
                    byte[] convert = Encoding.ASCII.GetBytes(value);
                    Array.Copy(convert, 0, bytes, 0, Math.Min(convert.Length, bytes.Length));

                    for (int i = 1; i < bytes.Length; i += 2)
                    {
                        if (bytes[i] == 0)
                        {
                            bytes[i] = bytes[i - 1];
                            bytes[i - 1] = 0;
                        }
                    }

                    if (bytes[bytes.Length - 1] == 0)
                    {
                        for (int i = bytes.Length - 1; i >= 2 && bytes[i] == 0; i -= 2)
                        {
                            Array.Copy(bytes, 0, bytes, 2, bytes.Length - 2);
                            bytes[0] = 0;
                            bytes[1] = 0;
                        }
                    }

                    Value = bytes;
                }
            }
        }

        /// <summary>
        /// 十进制值
        /// </summary>
        public uint Dec
        {
            get => Convert.ToUInt32(Hex.Replace("_", ""), 16);
            set => Value = BitConverter.GetBytes(value).Reverse().ToArray();
        }

        /// <summary>
        /// 十六进制值
        /// </summary>
        public string Hex
        {
            get
            {
                string hex = Convert.ToHexString(Value).PadLeft(8, '0');
                return string.Join("_", Enumerable.Range(0, 2).Select(i => hex.Substring(i * 4, 4)));
            }
            set
            {
                string str = value.Replace("_", "").PadLeft(8, '0');
                Dec = Convert.ToUInt32(string.Concat(Enumerable.Range(0, 2).Select(i => str.Substring(i * 4, 4))), 16);
            }
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get
            {
                byte[] bytes = new byte[Value.Length];
                Array.Copy(Value, bytes, Value.Length);

                for (int i = 0; i < bytes.Length; i += 2)
                {
                    if (bytes[i] == 0)
                    {
                        bytes[i] = bytes[i + 1];
                        bytes[i + 1] = 0;
                    }
                }

                if (bytes[0] == 0)
                {
                    for (int i = 0; i < bytes.Length && bytes[0] == 0; i += 2)
                    {
                        Array.Copy(bytes, 2, bytes, 0, bytes.Length - 2);
                        bytes[bytes.Length - 2] = 0;
                        bytes[bytes.Length - 1] = 0;
                    }
                }

                return Encoding.Unicode.GetString(bytes);
            }
            set
            {
                byte[] bytes = new byte[Value.Length];
                byte[] convert = Encoding.Unicode.GetBytes(value);
                Array.Copy(convert, 0, bytes, 0, Math.Min(convert.Length, bytes.Length));

                for (int i = 1; i < bytes.Length; i += 2)
                {
                    if (bytes[i] == 0)
                    {
                        bytes[i] = bytes[i - 1];
                        bytes[i - 1] = 0;
                    }
                }

                if (bytes[bytes.Length - 1] == 0)
                {
                    for (int i = bytes.Length - 1; i >= 2 && bytes[bytes.Length - 1] == 0; i -= 2)
                    {
                        Array.Copy(bytes, 0, bytes, 2, bytes.Length - 2);
                        bytes[0] = 0;
                        bytes[1] = 0;
                    }
                }

                Value = bytes;
            }
        }
        public override string ToString() => Hex.ToString();
    }

    /// <summary>
    /// LWORD类型
    /// </summary>
    public class LWORD
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[8];

        /// <summary>
        /// 双字节字符串
        /// </summary>
        public string Char
        {
            get
            {
                byte[] bytes = new byte[Value.Length];
                Array.Copy(Value, bytes, Value.Length);

                for (int i = 0; i < bytes.Length; i += 2)
                {
                    if (bytes[i] == 0)
                    {
                        bytes[i] = bytes[i + 1];
                        bytes[i + 1] = 0;
                    }
                }

                if (bytes[0] == 0)
                {
                    for (int i = 0; i < bytes.Length && bytes[0] == 0; i += 2)
                    {
                        Array.Copy(bytes, 2, bytes, 0, bytes.Length - 2);
                        bytes[bytes.Length - 2] = 0;
                        bytes[bytes.Length - 1] = 0;
                    }
                }

                return Encoding.ASCII.GetString(bytes);
            }
            set
            {
                if (!string.IsNullOrEmpty(value))
                {
                    byte[] bytes = new byte[Value.Length];
                    byte[] convert = Encoding.ASCII.GetBytes(value);
                    Array.Copy(convert, 0, bytes, 0, Math.Min(convert.Length, bytes.Length));

                    for (int i = 1; i < bytes.Length; i += 2)
                    {
                        if (bytes[i] == 0)
                        {
                            bytes[i] = bytes[i - 1];
                            bytes[i - 1] = 0;
                        }
                    }

                    if (bytes[bytes.Length - 1] == 0)
                    {
                        for (int i = bytes.Length - 1; i >= 2 && bytes[bytes.Length - 1] == 0; i -= 2)
                        {
                            Array.Copy(bytes, 0, bytes, 2, bytes.Length - 2);
                            bytes[0] = 0;
                            bytes[1] = 0;
                        }
                    }

                    Value = bytes;
                }
            }
        }

        /// <summary>
        /// 十进制值
        /// </summary>
        public ulong Dec
        {
            get => Convert.ToUInt64(Hex.Replace("_", ""), 16);
            set => Value = BitConverter.GetBytes(value).Reverse().ToArray();
        }

        /// <summary>
        /// 十六进制值
        /// </summary>
        public string Hex
        {
            get
            {
                string hex = Convert.ToHexString(Value).PadRight(16, '0');
                return string.Join("_", Enumerable.Range(0, 4).Select(i => hex.Substring(i * 4, 4).PadRight(4, '0')));
            }
            set
            {
                string str = value.Replace("_", "").PadRight(16, '0');
                Dec = Convert.ToUInt64(string.Concat(Enumerable.Range(0, 4).Select(i => str.Substring(i * 4, 4))), 16);
            }
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get
            {
                byte[] bytes = new byte[Value.Length];
                Array.Copy(Value, bytes, Value.Length);

                for (int i = 0; i < bytes.Length; i += 2)
                {
                    if (bytes[i] == 0)
                    {
                        bytes[i] = bytes[i + 1];
                        bytes[i + 1] = 0;
                    }
                }

                if (bytes[0] == 0)
                {
                    for (int i = 0; i < bytes.Length && bytes[0] == 0; i += 2)
                    {
                        Array.Copy(bytes, 2, bytes, 0, bytes.Length - 2);
                        bytes[bytes.Length - 2] = 0;
                        bytes[bytes.Length - 1] = 0;
                    }
                }

                return Encoding.Unicode.GetString(bytes);
            }
            set
            {
                byte[] bytes = new byte[Value.Length];
                byte[] convert = Encoding.Unicode.GetBytes(value);
                Array.Copy(convert, 0, bytes, 0, Math.Min(convert.Length, bytes.Length));

                for (int i = 1; i < bytes.Length; i += 2)
                {
                    if (bytes[i] == 0)
                    {
                        bytes[i] = bytes[i - 1];
                        bytes[i - 1] = 0;
                    }
                }

                if (bytes[7] == 0)
                {
                    for (int i = bytes.Length - 1; i >= 2 && bytes[i] == 0; i -= 2)
                    {
                        Array.Copy(bytes, 0, bytes, 2, bytes.Length - 2);
                        bytes[0] = 0;
                        bytes[1] = 0;
                    }
                }

                Value = bytes;
            }
        }
        public override string ToString() => Hex.ToString();
    }

    /// <summary>
    /// DATE类型
    /// </summary>
    public class DATE
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[2];

        /// <summary>
        /// 数值
        /// </summary>
        public ushort Dec
        {
            get => BitConverter.ToUInt16(Value.Reverse().ToArray(), 0);
            set
            {
                if (value > Max)
                {
                    throw new InvalidDataException($"超出最大天数 {Max}");
                }
                else
                {
                    Value = BitConverter.GetBytes(value).Reverse().ToArray();
                }
            }
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => MinValue.AddDays(Dec).ToString("yyyy-MM-dd");
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    throw new ArgumentNullException("设定值为空");
                }

                DateTime date = DateTime.Parse(value);

                // 0001-01-01 <==> 1990-01-01
                if (date == DateTime.Parse("0001-01-01"))
                {
                    date = MinValue;
                }
                // 2168-12-31 <==> 9999-12-31
                else if (date == DateTime.Parse("9999-12-31"))
                {
                    date = MaxValue;
                }

                Dec = (ushort)(date - MinValue).TotalDays;
            }
        }
        public override string ToString() => String.ToString();

        /// <summary>
        /// 最大天数
        /// </summary>
        private readonly ushort Max = 65378;

        /// <summary>
        /// 开始日
        /// </summary>
        private readonly System.DateTime MinValue = new System.DateTime(1990, 1, 1);

        /// <summary>
        /// 结束日
        /// </summary>
        private readonly System.DateTime MaxValue = new System.DateTime(2168, 12, 31);
    }

    /// <summary>
    /// TIME类型
    /// </summary>
    public class TIME
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[4];

        /// <summary>
        /// 数值
        /// </summary>
        public int Dec
        {
            get => BitConverter.ToInt32(Value.Reverse().ToArray(), 0);
            set => Value = BitConverter.GetBytes(value).Reverse().ToArray();
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => Format(Dec);
            set
            {
                bool isDec = int.TryParse(value, out int total);
                if (isDec)
                {
                    Dec = total;
                }
                else
                {
                    (string str, bool isNegative) = value.StartsWith('-') ? (value[1..].ToLower(), true) : (value.ToLower(), false);

                    // 定义单位到毫秒的映射关系
                    Dictionary<string, int> units = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                    {
                        { "d", 1000 * 60 * 60 * 24 },
                        { "h", 1000 * 60 * 60 },
                        { "m", 1000 * 60 },
                        { "s", 1000 },
                        { "ms", 1 }
                    };

                    // 提取数值和单位
                    var matches = System.Text.RegularExpressions.Regex.Matches(str, @"(\d+)\s*(ms|[dhms])");

                    foreach (System.Text.RegularExpressions.Match match in matches)
                    {
                        if (match.Success)
                        {
                            string unit = match.Groups[2].Value;

                            if (!int.TryParse(match.Groups[1].Value, out int dec))
                                throw new FormatException($"数值无效: {match}");

                            total += dec * units[unit];
                        }
                    }

                    total *= isNegative ? -1 : 1;
                    if (Format(total) != value.ToUpper())
                    {
                        throw new FormatException("格式有误");
                    }

                    Dec = total;
                }
            }
        }
        public override string ToString() => String.ToString();

        /// <summary>
        /// 格式化
        /// </summary>
        /// <param name="dec">数值</param>
        /// <returns>显示值</returns>
        private string Format(int dec)
        {
            int total = Math.Abs(dec);
            int days = total / (1000 * 60 * 60 * 24);
            int hours = (total / (1000 * 60 * 60)) % 24;
            int minutes = (total / (1000 * 60)) % 60;
            int seconds = (total / 1000) % 60;
            int ms = total % 1000;

            List<string> format = new List<string>();
            if (days > 0) format.Add($"{days}D");
            if (hours > 0) format.Add($"{hours}H");
            if (minutes > 0) format.Add($"{minutes}M");
            if (seconds > 0) format.Add($"{seconds}S");
            if (ms > 0 || format.Count < 1) format.Add($"{ms}MS");

            return $"{(dec < 0 ? "-" : "")}{string.Join("_", format)}";
        }
    }

    /// <summary>
    /// DATE_TIME类型
    /// </summary>
    public class DATETIME
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[8];

        /// <summary>
        /// 星期
        /// </summary>
        public int WeekDay => Value[7] - 1;

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get
            {
                int[] datetime = new int[Value.Length];
                for(int i = 0; i < datetime.Length; i++)
                {
                    datetime[i] = int.Parse(string.Format("{0:X2}", Value[i]));
                }

                // 年
                datetime[0] += BitConverter.ToInt64(Value.Reverse().ToArray(), 0) == 0 ? 1990 : datetime[0] > 89 ? 1900 : 2000;
                // 月
                datetime[1] += datetime[1] == 0 ? 1 : 0;
                // 日
                datetime[2] += datetime[2] == 0 ? 1 : 0;

                return new System.DateTime(datetime[0], datetime[1], datetime[2], datetime[3], datetime[4], datetime[5], datetime[6]).ToString("yyyy-MM-dd HH:mm:ss");
            }
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    throw new ArgumentNullException("设定值为空");
                }

                DateTime datetime = DateTime.Parse(value);

                // 0001-01-01 <==> 1990-01-01
                if (datetime == DateTime.Parse("0001-01-01"))
                {
                    datetime = Start;
                }
                // 2089-12-31 23:59:59 <==> 9999-12-31
                else if (datetime == DateTime.Parse("9999-12-31"))
                {
                    datetime = End;
                }

                int year = Convert.ToInt32($"{datetime.Year}"[2..], 16);
                int month = Convert.ToInt32($"{datetime.Month}", 16);
                int day = Convert.ToInt32($"{datetime.Day}", 16);
                int hour = Convert.ToInt32($"{datetime.Hour}", 16);
                int minute = Convert.ToInt32($"{datetime.Minute}", 16);
                int second = Convert.ToInt32($"{datetime.Second}", 16);
                int weekday = (int)(datetime.DayOfWeek + 1);

                Value = [(byte)year, (byte)month, (byte)day, (byte)hour, (byte)minute, (byte)second, 0, (byte)weekday];
            }
        }
        public override string ToString() => String.ToString();

        /// <summary>
        /// 开始日
        /// </summary>
        private readonly System.DateTime Start = new System.DateTime(1990, 1, 1);

        /// <summary>
        /// 结束日
        /// </summary>
        private readonly System.DateTime End = new System.DateTime(2089, 12, 31, 23, 59, 59);
    }

    /// <summary>
    /// DATE_TIME_LONG类型
    /// </summary>
    public class DTL
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[12];

        /// <summary>
        /// 年
        /// </summary>
        public int Year
        {
            get => BitConverter.ToInt16([Value[1], Value[0]]);
            set
            {
                if (value is < 1970 or > 2262)
                {
                    throw new InvalidDataException($"不在有效范围内 1970 ～ 2262");
                }
                Array.Copy(BitConverter.GetBytes((short)value).Reverse().ToArray(), Value, 2);
            }
        }

        /// <summary>
        /// 月
        /// </summary>
        public int Month
        {
            get => Value[2];
            set
            {
                if (value is < 1 or > 12)
                {
                    throw new ArgumentOutOfRangeException($"不在有效范围内 1 ～ 12");
                }
                Value[2] = (byte)value;
            }
        }

        /// <summary>
        /// 日
        /// </summary>
        public int Day
        {
            get => Value[3];
            set
            {
                System.DateTime datetime = new System.DateTime(Math.Max(1970, Year), Math.Max(1, Month), value);
                Value[3] = (byte)datetime.Day;
                Value[4] = (byte)(datetime.DayOfWeek + 1);
            }
        }

        /// <summary>
        /// 星期
        /// </summary>
        public int WeekDay => Value[4];

        /// <summary>
        /// 时
        /// </summary>
        public int Hour
        {
            get => Value[5];
            set
            {
                if (value is < 0 or > 24)
                {
                    throw new ArgumentOutOfRangeException($"不在有效范围内 0 ～ 24");
                }
                Value[5] = (byte)value;
            }
        }

        /// <summary>
        /// 分
        /// </summary>
        public int Minute
        {
            get => Value[6];
            set
            {
                if (value is < 0 or > 59)
                {
                    throw new ArgumentOutOfRangeException($"不在有效范围内 0 ～ 59");
                }
                Value[6] = (byte)value;
            }
        }

        /// <summary>
        /// 秒
        /// </summary>
        public int Second
        {
            get => Value[7];
            set
            {
                if (value is < 0 or > 59)
                {
                    throw new ArgumentOutOfRangeException($"不在有效范围内 0 ～ 59");
                }
                Value[7] = (byte)value;
            }
        }

        /// <summary>
        /// 纳秒
        /// </summary>
        public uint Nanosecond
        {
            get => BitConverter.ToUInt32([Value[11], Value[10], Value[9], Value[8]]);
            set
            {
                if (value > 999999999)
                {
                    throw new ArgumentOutOfRangeException($"超过最大范围 {999999999}");
                }
                Array.Copy(BitConverter.GetBytes(value).Reverse().ToArray(), 0, Value, 8, 4);
            }
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => $"{Math.Max(1970, Year)}-{Math.Max(1, Month):D2}-{Math.Max(1, Day):D2} {Hour:D2}:{Minute:D2}:{Second:D2}{(Nanosecond == 0 ? "" : $".{Nanosecond}".TrimEnd('0'))}";
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    throw new ArgumentNullException("设定值为空");
                }

                string str = value;
                DateTime datetime = DateTime.Parse(str);

                // 0001-01-01 <==> 1970-01-01
                if (datetime == DateTime.Parse("0001-01-01"))
                {
                    str = "1970-01-01";
                }
                // 2089-12-31 23:59:59 <==> 9999-12-31
                else if (datetime == DateTime.Parse("9999-12-31"))
                {
                    str = "2262-12-31 23:59:59.999999999";
                }

                string[] splite = str.Split('.');
                datetime = System.DateTime.Parse(splite[0]);
                Year = datetime.Year;
                Month = datetime.Month;
                Day = datetime.Day;
                Hour = datetime.Hour;
                Minute = datetime.Minute;
                Second = datetime.Second;

                if (splite.Length > 1)
                {
                    Nanosecond = uint.Parse(splite[1].PadRight(9, '0'));
                }
            }
        }
        public override string ToString() => String.ToString();
    }

    /// <summary>
    /// STRING类型
    /// </summary>
    public class STRING
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[256];

        /// <summary>
        /// 长度
        /// </summary>
        public int Size
        {
            get => Value.Length - 2;
            set
            {
                if (value > Max)
                {
                    throw new InvalidDataException($"最大长度为 {Max}");
                }
                else if (value != Value.Length)
                {
                    Value = new byte[value + 2];
                    Value[0] = (byte)value;
                }
            }
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => Encoding.ASCII.GetString(Value, 2, Size).TrimEnd('\0', ' ');
            set
            {
                byte[] bytes = Encoding.ASCII.GetBytes(value);
                Value = new byte[Size + 2];
                Array.Copy(bytes, 0, Value, 2, Math.Min(bytes.Length, Size));
                Value[0] = (byte)Size;
                Value[1] = (byte)value.TrimEnd('\0', ' ').Length;
            }
        }
        public override string ToString() => String.ToString();

        /// <summary>
        /// 最大长度
        /// </summary>
        private int Max => 254;

        /// <summary>
        /// 有效长度
        /// </summary>
        public int Length => Value[1];
    }
}