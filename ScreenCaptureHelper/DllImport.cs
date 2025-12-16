using System.Drawing;
using System.Runtime.InteropServices;

namespace ScreenCaptureHelper
{
    /// <summary>
    /// DllImport
    /// </summary>
    public static partial class DllImport
    {
        #region user32.dll
        /// <summary>
        /// 获取桌面窗口的句柄
        /// </summary>
        /// <returns></returns>
        [DllImport("user32.dll")]
        public static extern IntPtr GetDesktopWindow();

        /// <summary>
        /// 获取窗口区域
        /// </summary>
        /// <param name="hWnd">句柄</param>
        /// <param name="lpRect">区域</param>
        /// <returns></returns>
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        /// <summary>
        /// 获取窗口设备环境
        /// </summary>
        /// <param name="hWnd">句柄</param>
        /// <returns></returns>
        [DllImport("user32.dll")]
        public static extern IntPtr GetWindowDC(IntPtr hWnd);

        /// <summary>
        /// 获取光标信息
        /// </summary>
        /// <param name="pci">光标信息</param>
        /// <returns></returns>
        [DllImport("user32.dll")]
        public static extern bool GetCursorInfo(out CursorInfo pci);

        /// <summary>
        /// 获取光标位置
        /// </summary>
        /// <param name="lpPoint">光标位置</param>
        /// <returns></returns>
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetCursorPos(out System.Drawing.Point lpPoint);

        /// <summary>
        /// 把光标移到屏幕的指定位置
        /// </summary>
        /// <param name="x">X坐标</param>
        /// <param name="y">Y坐标</param>
        /// <returns></returns>
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetCursorPos(int x, int y);

        /// <summary>
        /// 鼠标事件
        /// </summary>
        /// <param name="dwFlags">类型</param>
        /// <param name="dx">X坐标</param>
        /// <param name="dy">Y坐标</param>
        /// <param name="dwData">移动量</param>
        /// <param name="dwExtraInfo">附加值</param>
        [DllImport("user32.dll")]
        public static extern void mouse_event(uint dwFlags, uint dx, uint dy, int dwData, uint dwExtraInfo);

        /// <summary>
        /// 键盘事件
        /// </summary>
        /// <param name="bVk">虚拟密钥代码</param>
        /// <param name="bScan">硬件扫描代码</param>
        /// <param name="dwFlags">类型</param>
        /// <param name="dwExtraInfo">附加值</param>
        [DllImport("user32.dll")]
        public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, nuint dwExtraInfo);

        /// <summary>
        /// 复制图标
        /// </summary>
        /// <param name="hIcon">图标句柄</param>
        /// <returns></returns>
        [DllImport("user32.dll")]
        public static extern IntPtr CopyIcon(IntPtr hIcon);

        /// <summary>
        /// 获取图标信息
        /// </summary>
        /// <param name="hIcon">图标句柄</param>
        /// <param name="piconinfo">图标信息</param>
        /// <returns></returns>
        [DllImport("user32.dll")]
        public static extern bool GetIconInfo(IntPtr hIcon, out IconInfo piconinfo);

        /// <summary>
        /// 释放图标
        /// </summary>
        /// <param name="hIcon">图标句柄</param>
        /// <returns></returns>
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll")]
        public static extern bool DrawIconEx(IntPtr hdc, int xLeft, int yTop, IntPtr hIcon, int cxWidth, int cyHeight, int istepIfAniCur, IntPtr hbrFlickerFreeDraw, int diFlags);

        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(SystemMetric smIndex);
        #endregion

        #region gdi32.dll
        /// <summary>
        /// 创建设备环境
        /// </summary>
        /// <param name="hdc">设备句柄</param>
        /// <returns>设备环境</returns>
        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        /// <summary>
        /// 创建设备环境位图
        /// </summary>
        /// <param name="hdc">设备句柄</param>
        /// <param name="nWidth">宽度像素</param>
        /// <param name="nHeight">高度像素</param>
        /// <returns>位图句柄</returns>

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

        /// <summary>
        /// 选择设备环境对象
        /// </summary>
        /// <param name="hdc">目标设备句柄</param>
        /// <param name="hgdiobj">对象句柄</param>
        /// <returns>取代的对象句柄</returns>
        [DllImport("gdi32.dll")]
        public static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        /// <summary>
        /// 删除设备环境对象
        /// </summary>
        /// <param name="hObject">对象句柄</param>
        /// <returns>是否成功</returns>
        [DllImport("gdi32.dll")]
        public static extern bool DeleteObject(IntPtr hObject);

        /// <summary>
        /// 删除设备环境
        /// </summary>
        /// <param name="hDC">设备句柄</param>
        /// <returns>是否成功</returns>
        [DllImport("gdi32.dll")]
        public static extern bool DeleteDC(IntPtr hDC);

        /// <summary>
        /// 释放设备环境
        /// </summary>
        /// <param name="hWnd">窗口句柄</param>
        /// <param name="hDC">设备句柄</param>
        /// <returns>是否成功</returns>
        [DllImport("user32.dll")]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        /// <summary>
        /// 像素转换
        /// </summary>
        /// <param name="hdc">目标设备环境句柄</param>
        /// <param name="nXDest">目标左上角X轴坐标</param>
        /// <param name="nYDest">目标左上角Y轴坐标</param>
        /// <param name="nWidth">目标宽度</param>
        /// <param name="nHeight">目标高度</param>
        /// <param name="hdcSrc">源设备环境句柄</param>
        /// <param name="nXSrc">源左上角X轴坐标</param>
        /// <param name="nYSrc">源左上角Y轴坐标</param>
        /// <param name="dwRop">像素操作</param>
        /// <returns>是否成功</returns>
        [DllImport("gdi32.dll")]
        public static extern bool BitBlt(IntPtr hdc, int nXDest, int nYDest, int nWidth, int nHeight, IntPtr hdcSrc, int nXSrc, int nYSrc, CopyPixelOperation dwRop);
        #endregion
    }
}
