using System.Text;

namespace OmronHelper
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
            get => BitConverter.ToInt16(Value, 0);
            set => Value = BitConverter.GetBytes(value);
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
            get => BitConverter.ToInt32(Value, 0);
            set => Value = BitConverter.GetBytes(value);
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
            get => BitConverter.ToInt64(Value, 0);
            set => Value = BitConverter.GetBytes(value);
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
            get => BitConverter.ToUInt16(Value, 0);
            set => Value = BitConverter.GetBytes(value);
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
            get => BitConverter.ToUInt32(Value, 0);
            set => Value = BitConverter.GetBytes(value);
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
            get => BitConverter.ToUInt64(Value, 0);
            set => Value = BitConverter.GetBytes(value);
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
            get => BitConverter.ToSingle(Value, 0);
            set => Value = BitConverter.GetBytes(value);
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
            get => BitConverter.ToDouble(Value, 0);
            set => Value = BitConverter.GetBytes(value);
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
            get
            {
                byte[] bytes = new byte[Value.Length];
                if (Value[1] == 0)
                {
                    bytes[0] = 0;
                    bytes[1] = Value[0];
                }
                else
                {
                    bytes[1] = Value[0];
                    bytes[0] = Value[1];
                }

                return Encoding.ASCII.GetString(bytes);
            }
            set
            {
                if (!string.IsNullOrEmpty(value))
                {
                    byte[] bytes = Encoding.ASCII.GetBytes(value);
                    Value = (bytes.Length < 2) ? [bytes[0], 0] : bytes.Reverse().ToArray();
                }
            }
        }

        /// <summary>
        /// 十进制值
        /// </summary>
        public ushort Dec
        {
            get => Convert.ToUInt16(Hex, 16);
            set => Value = BitConverter.GetBytes(value);
        }

        /// <summary>
        /// 十六进制值
        /// </summary>
        public string Hex
        {
            get => Convert.ToHexString(Value.Reverse().ToArray()).PadLeft(4, '0');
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
                Array.Copy(Value.Reverse().ToArray(), bytes, Value.Length);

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
                    byte[] convert = Encoding.ASCII.GetBytes(value).Reverse().ToArray();
                    Array.Copy(convert, 0, bytes, 0, Math.Min(convert.Length, bytes.Length));

                    for (int i = 0; i < bytes.Length - 1; i += 2)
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
            set => Value = BitConverter.GetBytes(value);
        }

        /// <summary>
        /// 十六进制值
        /// </summary>
        public string Hex
        {
            get
            {
                string hex = Convert.ToHexString(Value.Reverse().ToArray()).PadLeft(8, '0');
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
                Array.Copy(Value.Reverse().ToArray(), bytes, Value.Length);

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
                byte[] convert = Encoding.Unicode.GetBytes(value).Reverse().ToArray();
                Array.Copy(convert, 0, bytes, 0, Math.Min(convert.Length, bytes.Length));

                for (int i = 0; i < bytes.Length - 1; i += 2)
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
                Array.Copy(Value.Reverse().ToArray(), bytes, Value.Length);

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
                    byte[] convert = Encoding.ASCII.GetBytes(value).Reverse().ToArray();
                    Array.Copy(convert, 0, bytes, 0, Math.Min(convert.Length, bytes.Length));

                    for (int i = 0; i < bytes.Length - 1; i += 2)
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
            set => Value = BitConverter.GetBytes(value);
        }

        /// <summary>
        /// 十六进制值
        /// </summary>
        public string Hex
        {
            get
            {
                string hex = Convert.ToHexString(Value.Reverse().ToArray()).PadRight(16, '0');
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
                Array.Copy(Value.Reverse().ToArray(), bytes, Value.Length);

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
                byte[] convert = Encoding.Unicode.GetBytes(value).Reverse().ToArray();
                Array.Copy(convert, 0, bytes, 0, Math.Min(convert.Length, bytes.Length));

                for (int i = 0; i < bytes.Length - 1; i += 2)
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
        public byte[] Value { get; set; } = new byte[8];

        /// <summary>
        /// 数值(纳秒)
        /// </summary>
        public long Dec
        {
            get => BitConverter.ToInt64(Value, 0);
            set
            {
                if (value > (MaxValue - MinValue).TotalNanoseconds)
                {
                    throw new ArgumentOutOfRangeException("超出有效范围");
                }

                Value = BitConverter.GetBytes(value);
            }
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => MinValue.AddTicks(Dec / 100).ToString("yyyy-MM-dd");
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    throw new ArgumentNullException("设定值为空");
                }

                DateTime date = DateTime.Parse(value);

                // 0001-01-01 <==> 1970-01-01
                if (date == DateTime.Parse("0001-01-01"))
                {
                    date = MinValue;
                }
                // 2106-02-06 <==> 9999-12-31
                else if (date == DateTime.Parse("9999-12-31"))
                {
                    date = MaxValue;
                }

                if (MinValue <= date && date <= MaxValue)
                {
                    Dec = (long)(date - MinValue).TotalNanoseconds;
                }
                else
                {
                    throw new ArgumentOutOfRangeException($"{value} 超出有效范围 1970-01-01 至 2106-02-06");
                }
            }
        }
        public override string ToString() => String.ToString();

        /// <summary>
        /// 开始日
        /// </summary>
        private readonly System.DateTime MinValue = new System.DateTime(1970, 1, 1);

        /// <summary>
        /// 结束日
        /// </summary>
        private readonly System.DateTime MaxValue = new System.DateTime(2106, 2, 6);
    }

    /// <summary>
    /// TIME类型
    /// </summary>
    public class TIME
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[8];

        /// <summary>
        /// 数值(小数位可能不精确，实际存储为long型，后6位为小数位)
        /// </summary>
        public double Dec
        {
            get => (double)BitConverter.ToInt64(Value, 0) / 1000000;
            set => Value = BitConverter.GetBytes((long)(value * 1000000));
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => Format(Dec);
            set
            {
                bool isDec = double.TryParse(value, out double total);
                if (isDec)
                {
                    Dec = total;
                }
                else
                {
                    (string str, bool isNegative) = value.StartsWith('-') ? (value[1..].ToLower(), true) : (value.ToLower(), false);

                    // 定义单位到毫秒的映射关系
                    Dictionary<string, double> units = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
                    {
                        { "d", 1000 * 60 * 60 * 24 },
                        { "h", 1000 * 60 * 60 },
                        { "m", 1000 * 60 },
                        { "s", 1000 },
                        { "ms", 1 }
                    };

                    // 提取数值和单位
                    var matches = System.Text.RegularExpressions.Regex.Matches(str, @"(\d+)(?:\.\d+)?\s*(ms|[dhms])");

                    foreach (System.Text.RegularExpressions.Match match in matches)
                    {
                        if (match.Success)
                        {
                            string unit = match.Groups[2].Value;

                            if (!double.TryParse(unit == "ms" ? match.Groups[0].Value[..^2] : match.Groups[1].Value, out double dec))
                                throw new FormatException($"数值无效: {match}");

                            total += dec * units[unit];
                        }
                    }

                    total *= isNegative ? -1 : 1;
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
        private string Format(double dec)
        {
            double total = Math.Abs(dec);
            double ticks = total;

            int days = (int)(total / (1000 * 60 * 60 * 24));
            ticks %= (1000 * 60 * 60 * 24);

            int hours = (int)((total / (1000 * 60 * 60)) % 24);
            ticks %= (1000 * 60 * 60);

            int minutes = (int)((total / (1000 * 60)) % 60);
            ticks %= (1000 * 60);
            int seconds = (int)((total / 1000) % 60);
            double ms = ticks % 1000;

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
        /// UTC日期
        /// </summary>
        public DateTime UTC
        {
            get
            {
                return MinValue.AddTicks(BitConverter.ToInt64(Value, 0) / 100).ToUniversalTime();
            }
            set
            {
                DateTime dateTime = value == DateTime.MinValue ? MinValue :
                                    value == DateTime.MaxValue ? MaxValue : value.ToLocalTime();

                if (MinValue <= dateTime && dateTime < new DateTime(2106, 2, 7))
                {
                    Value = BitConverter.GetBytes((dateTime - MinValue).Ticks * 100);
                }
                else
                {
                    throw new ArgumentOutOfRangeException($"{dateTime} 超出有效范围 {MinValue:yyyy-MM-dd HH:mm:ss}.{MaxValue.Millisecond}{MaxValue.Microsecond}{MaxValue.Nanosecond} 至 {MaxValue:yyyy-MM-dd HH:mm:ss}.{MaxValue.Millisecond}{MaxValue.Microsecond}{MaxValue.Nanosecond}");
                }
            }
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get
            {
                DateTime dateTime = UTC.ToLocalTime();
                return $"{dateTime:yyyy-MM-dd HH:mm:ss}.{dateTime.Millisecond}{dateTime.Microsecond}{dateTime.Nanosecond}";
            }
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    throw new ArgumentNullException("设定值为空");
                }

                DateTime datetime = DateTime.Parse(value);

                datetime = datetime == DateTime.MinValue ? MinValue :
                           datetime == DateTime.MaxValue ? MaxValue : datetime;

                if (MinValue <= datetime && datetime < new DateTime(2106, 2, 7))
                {
                    Value = BitConverter.GetBytes((long)(datetime - MinValue).TotalNanoseconds);
                }
                else
                {
                    throw new ArgumentOutOfRangeException($"{value} 超出有效范围 {MinValue:yyyy-MM-dd HH:mm:ss}.{MaxValue.Millisecond}{MaxValue.Microsecond}{MaxValue.Nanosecond} 至 {MaxValue:yyyy-MM-dd HH:mm:ss}.{MaxValue.Millisecond}{MaxValue.Microsecond}{MaxValue.Nanosecond}");
                }
            }
        }
        public override string ToString() => String.ToString();

        /// <summary>
        /// 开始日
        /// </summary>
        private readonly System.DateTime MinValue = new System.DateTime(1970, 1, 1);

        /// <summary>
        /// 结束日
        /// </summary>
        private readonly System.DateTime MaxValue = new System.DateTime(2106, 2, 7).AddTicks(-1);
    }

    /// <summary>
    /// STRING类型
    /// </summary>
    public class STRING
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[257];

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
                    byte[] len = BitConverter.GetBytes((ushort)value);
                    Value[0] = len[0];
                    Value[1] = len[1];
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
        /// 最大长度(默认255，最大1985)
        /// </summary>
        private int Max => 1985;

        /// <summary>
        /// 有效长度
        /// </summary>
        public int Length => Value[1];
    }
}