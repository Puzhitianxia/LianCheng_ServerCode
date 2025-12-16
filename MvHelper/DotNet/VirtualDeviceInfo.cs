using System.Collections.Concurrent;

namespace MvHelper
{
    /// <summary>
    /// 虚拟设备信息
    /// </summary>
    public class VirtualDeviceInfo
    {
        /// <summary>
        /// 用户自定义名称
        /// </summary>
        public string? UserDefinedName { get; set; }

        /// <summary>
        /// 图像目录
        /// </summary>
        public string? ImagePath { get; set; }

        /// <summary>
        /// 默认属性
        /// </summary>
        public ConcurrentDictionary<string, object>? Property { get; set; }
    }
}
