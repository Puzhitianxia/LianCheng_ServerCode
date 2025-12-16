using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ScreenCaptureHelper;
using System.Drawing;

namespace RemoteDesktopAgent
{
    public class Windows : IRemoteDesktop
    {
        /// <summary>
        /// 屏幕原始宽度
        /// </summary>
        private int screenWidth;

        /// <summary>
        /// 屏幕原始高度
        /// </summary>
        private int screenHeight;

        /// <summary>
        /// Windows 环境截图
        /// </summary>
        /// <param name="imagecode">格式</param>
        /// <param name="hasCursor">是否包含鼠标</param>
        /// <param name="quality">质量</param>
        /// <param name="zoom">缩放</param>
        /// <returns></returns>
        public byte[] CaptureFullScreen(string imagecode, bool hasCursor, long quality, string zoom)
        {
            Screenshot? screen = null;

            if (!string.IsNullOrEmpty(zoom))
            {
                string[] parts = zoom.Split(',');
                if (parts.Length == 2 &&
                    int.TryParse(parts[0].Trim(), out int width) &&
                    int.TryParse(parts[1].Trim(), out int height))
                {
                    // 实例化
                    screen = new Screenshot()
                    {
                        ImageCode = imagecode,
                        HasCursor = hasCursor,
                        Size = new Size(width, height)
                    };
                }
                else if (float.TryParse(zoom, out float value))
                {
                    // 实例化
                    screen = new Screenshot()
                    {
                        ImageCode = imagecode,
                        HasCursor = hasCursor,
                        Zoom = value / 100
                    };
                }
            }

            if (screen == null)
            {
                // 实例化
                screen = new Screenshot()
                {
                    ImageCode = imagecode,
                    HasCursor = hasCursor
                };
            }

            // 全屏截取
            Bitmap bitmap = screen.CaptureFullScreen(out screenWidth, out screenHeight);
            // 类型变换
            byte[] bytes = screen.ConvertToBytes(bitmap, quality: quality);
            // 压缩返回
            return screen.Compress(bytes);
        }

        /// <summary>
        /// 事件
        /// </summary>
        /// <param name="json">消息体</param>
        public void Mouse_Event(string json)
        {
            JObject? wm_msg = JsonConvert.DeserializeObject<JObject>(json);

            if (wm_msg != null)
            {
                if (uint.TryParse($"{wm_msg["k"]}", out uint k))
                {
                    switch (k)
                    {
                        // WM_MOUSEMOVE
                        case 0x0001:
                            float.TryParse($"{wm_msg["x"]}", out float xPercent);
                            float.TryParse($"{wm_msg["y"]}", out float yPercent);
                            _ = DllImport.SetCursorPos((int)(xPercent * screenWidth), (int)(yPercent * screenHeight));
                            break;
                        default:
                            uint.TryParse($"{wm_msg["x"]}", out uint x);
                            uint.TryParse($"{wm_msg["y"]}", out uint y);
                            int.TryParse($"{wm_msg["d"]}", out int d);
                            DllImport.mouse_event(k, x, y, d, 0);
                            break;
                    }
                }
            }
        }

        /// <summary>
        /// 键盘事件
        /// </summary>
        /// <param name="json">消息体</param>
        public void Keyboard_Event(string json)
        {
            JObject? wm_msg = JsonConvert.DeserializeObject<JObject>(json);

            if (wm_msg != null)
            {
                if (byte.TryParse($"{wm_msg["k"]}", out byte k))
                {
                    byte.TryParse($"{wm_msg["s"]}", out byte s);
                    uint.TryParse($"{wm_msg["f"]}", out uint f);
                    DllImport.keybd_event(k, s, f, 0);
                }
            }
        }
    }
}
