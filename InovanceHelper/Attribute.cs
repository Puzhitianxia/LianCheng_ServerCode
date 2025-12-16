namespace InovanceHelper
{
    /// <summary>
    /// 偏移量属性
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public class PlcOffsetAttribute : Attribute
    {
        private string? offset;

        /// <summary>
        /// 偏移量
        /// </summary>
        public string Offset => offset ?? string.Empty;

        /// <summary>
        /// 构造函数
        /// </summary>
        public PlcOffsetAttribute()
        {
            offset = "";
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="offset">偏移量</param>
        public PlcOffsetAttribute(string offset)
        {
            this.offset = offset;
        }
    }

    /// <summary>
    /// Char 类型特性
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public class CharAttribute : Attribute
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        public CharAttribute() { }
    }

    /// <summary>
    /// Word 类型特性
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public class WordAttribute : Attribute
    {
        /// <summary>
        /// 构造函数
        /// </summary>
        public WordAttribute() { }
    }
}