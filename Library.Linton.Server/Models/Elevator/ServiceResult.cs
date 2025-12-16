/*************************************************************************************
 * 文 件 名: ServiceResult
 * 描    述: 电梯通用返回值对象
 * 创 建 者: clark.yang
 * 创建时间: 2024.12.24
 *************************************************************************************/

namespace Library.Linton.DaLian.Models
{
    /// <summary>
    /// 电梯通用返回值对象
    /// </summary>
    public class ServiceResult
    {
        /// <summary>
        /// 成功标识
        /// </summary>
        public bool success { get; set; } = true;
        /// <summary>
        /// 失败原因
        /// </summary>
        public string message { get; set; } = string.Empty;
        /// <summary>
        /// 数据对象
        /// </summary>
        public object? data { get; set; }
    }
}
