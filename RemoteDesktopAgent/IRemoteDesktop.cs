namespace RemoteDesktopAgent
{
    public interface IRemoteDesktop
    {
        /// <summary>
        /// Windows 环境截图
        /// </summary>
        /// <param name="imagecode">格式</param>
        /// <param name="hasCursor">是否包含鼠标</param>
        /// <param name="quality">质量</param>
        /// <param name="zoom">缩放</param>
        /// <returns></returns>
        public byte[] CaptureFullScreen(string imagecode, bool hasCursor, long quality, string zoom);

        /// <summary>
        /// 鼠标事件
        /// </summary>
        /// <param name="json">消息体</param>
        public void Mouse_Event(string json);

        /// <summary>
        /// 键盘事件
        /// </summary>
        /// <param name="json">消息体</param>
        public void Keyboard_Event(string json);
    }
}
