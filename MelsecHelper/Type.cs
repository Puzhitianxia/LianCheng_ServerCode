using System.Text;

namespace MelsecHelper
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
        public short Dec
        {
            get => (short)(Value ? 1 : 0);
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
            set => Value = Convert.ToByte(string.IsNullOrEmpty(value) ? "00" : value, 16);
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
        /// 数值
        /// </summary>
        public ushort Dec
        {
            get => BitConverter.ToUInt16(Value.ToArray(), 0);
            set => Value = BitConverter.GetBytes(value).ToArray();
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
        public string String
        {
            get => Dec.ToString();
            set => Dec = string.IsNullOrEmpty(value) ? (ushort)0 : ushort.Parse(value);
        }
        public override string ToString() => String;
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
        /// 数值
        /// </summary>
        public uint Dec
        {
            get => BitConverter.ToUInt32(Value.ToArray(), 0);
            set => Value = BitConverter.GetBytes(value).ToArray();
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
            get => Dec.ToString();
            set => Dec = string.IsNullOrEmpty(value) ? (uint)0 : uint.Parse(value);
        }
        public override string ToString() => String;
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
            get => BitConverter.ToInt32(Value.ToArray(), 0);
            set => Value = BitConverter.GetBytes(value).ToArray();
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
                    var matches = System.Text.RegularExpressions.Regex.Matches(str, @"(\d+)(?:\.\d+)?\s*(ms|[dhms])");

                    foreach (System.Text.RegularExpressions.Match match in matches)
                    {
                        if (match.Success)
                        {
                            string unit = match.Groups[2].Value;

                            if (!int.TryParse(unit == "ms" ? match.Groups[0].Value[..^2] : match.Groups[1].Value, out int dec))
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
        private string Format(int dec)
        {
            long total = Math.Abs((long)dec);
            long days = total / (1000 * 60 * 60 * 24);
            long hours = (total / (1000 * 60 * 60)) % 24;
            long minutes = (total / (1000 * 60)) % 60;
            long seconds = (total / 1000) % 60;
            long ms = total % 1000;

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
    /// STRING类型
    /// </summary>
    public class STRING
    {
        /// <summary>
        /// 存储值
        /// </summary>
        public byte[] Value { get; set; } = new byte[255];

        /// <summary>
        /// 长度
        /// </summary>
        public int Size
        {
            get => Value.Length;
            set
            {
                if (value > Max)
                {
                    throw new InvalidDataException($"最大长度为 {Max}");
                }
                else if (value != Value.Length)
                {
                    Value = new byte[value];
                }
            }
        }

        /// <summary>
        /// 显示值
        /// </summary>
        public string String
        {
            get => Encoding.ASCII.GetString(Value, 0, Size).TrimEnd('\0', ' ');
            set
            {
                byte[] bytes = Encoding.ASCII.GetBytes(value);
                Value = new byte[Size];
                Array.Copy(bytes, 0, Value, 0, Math.Min(bytes.Length, Size));
            }
        }
        public override string ToString() => String.ToString();

        /// <summary>
        /// 最大长度(默认255)
        /// </summary>
        private int Max => 255;

        /// <summary>
        /// 有效长度
        /// </summary>
        public int Length => String.Length;
    }
}