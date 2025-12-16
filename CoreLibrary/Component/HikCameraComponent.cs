using CoreLibrary.Class;
using CoreLibrary.Interface;
using log4net;
using MvHelper;
using System.Net;
using Common = CoreLibrary.Class.Common;

namespace CoreLibrary.Component
{
    /// <summary>
    /// 海康相机组件
    /// </summary>
    public class HikCameraComponent : Class.Component
    {
        /// <summary>
        /// 设备
        /// </summary>
        public MvCamera Camera { get; set; } = new MvCamera();

        /// <summary>
        /// 设备信息
        /// </summary>
        public DeviceInfo? DeviceInfo { get; set; }

        /// <summary>
        /// 访问权限
        /// </summary>
        public uint AccessMode { set => accessMode = value; }
        public uint accessMode { get; set; } = 3u;

        /// <summary>
        /// 地址
        /// </summary>
        public string? IpAddress { set => ipAddress = value; }
        private string? ipAddress { get; set; }

        /// <summary>
        /// 用户自定义名称
        /// </summary>
        public string? UserDefinedName { set => userDefinedName = value; }
        private string? userDefinedName { get; set; }

        /// <summary>
        /// 型号
        /// </summary>
        public string? ModelName { set => modelName = value; }
        private string? modelName { get; set; }

        /// <summary>
        /// 序列号
        /// </summary>
        public string? SerialNumber { set => serialNumber = value; }
        private string? serialNumber { get; set; }

        /// <summary>
        /// 拍照保存路径
        /// </summary>
        public string CapturePath { get; set; } = @"Capture";

        /// <summary>
        /// 录像保存路径
        /// </summary>
        public string RecordPath { get; set; } = @"Record";

        /// <summary>
        /// 录像文件路径
        /// </summary>
        private string? RecordFilePath { get; set; }

        /// <summary>
        /// 是否清除录像文件
        /// </summary>
        private bool IsClearRecord { get; set; }

        /// <summary>
        /// 虚拟设备配置路径
        /// </summary>
        public static string VirtualDevicePath { get; set; } = "virtual.json";

        /// <summary>
        /// 事件回调
        /// </summary>
        public DeviceInfo.EventCallBackDelegate? CallBackEvent;

        /// <summary>
        /// 异常回调
        /// </summary>
        public DeviceInfo.ExceptionCallBackDelegate? CallBackException;

        /// <summary>
        /// 采集回调
        /// </summary>
        public DeviceInfo.GrabCallBackDelegate? CallBackGrabbing;

        /// <summary>
        /// 构造函数
        /// </summary>
        public HikCameraComponent() : base() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="body">组件</param>
        /// <param name="line">产线</param>
        /// <param name="workunit">作业单元</param>
        /// <param name="log">日志</param>
        public HikCameraComponent(IComponent body, ProductLine line, WorkUnit? workunit, ILog? log) : base(body, line, workunit, log) { }

        /// <summary>
        /// 初始化
        /// </summary>
        public override void Initial()
        {
            try
            {
                base.Initial();

                // 组件配置
                if (Body != null && Body.ComponentSetting != null && Body.ComponentSetting.Any())
                {
                    // 设备类型
                    ComponentSetting? setting = GetComponentSetting("LayerType");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        Camera.LayerType = uint.Parse(setting.Body!.Value);
                    }

                    // 地址
                    setting = GetComponentSetting("IpAddress");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        IpAddress = IPAddress.Parse(setting.Body!.Value).ToString();
                    }

                    // 用户自定义名称
                    setting = GetComponentSetting("UserDefinedName");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        UserDefinedName = setting.Body!.Value;
                    }

                    // 型号
                    setting = GetComponentSetting("ModelName");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        ModelName = setting.Body!.Value;
                    }

                    // 序列号
                    setting = GetComponentSetting("SerialNumber");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        SerialNumber = setting.Body!.Value;
                    }

                    // 访问权限
                    setting = GetComponentSetting("AccessMode");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        AccessMode = uint.Parse(setting.Body!.Value);
                    }

                    // 拍照保存路径
                    setting = GetComponentSetting("CapturePath");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        CapturePath = setting.Body!.Value;
                    }

                    // 录像保存路径
                    setting = GetComponentSetting("RecordPath");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        RecordPath = setting.Body!.Value;
                    }

                    // 是否清除录像文件
                    setting = GetComponentSetting("ClearRecord");
                    if (setting != null && !string.IsNullOrEmpty(setting.Body!.Value))
                    {
                        IsClearRecord = bool.Parse(setting.Body!.Value);
                    }
                }
            }
            catch
            {
                // 状态
                State = "初始化异常";
                throw;
            }
        }

        /// <summary>
        /// 启动
        /// </summary>
        public override void Start()
        {
            if (IsActived) return;
            string error = string.Empty;

            // 创建设备
            string identity = !string.IsNullOrEmpty(ipAddress) ? ipAddress : !string.IsNullOrEmpty(userDefinedName) ? userDefinedName : $"{modelName} ({serialNumber})";

            int code = 0;
            DeviceInfo? deviceInfo = null;

            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"{Line?.Body?.Directory}");
            List<VirtualDeviceInfo>? VirtualDevice = Common.ReadJson<List<VirtualDeviceInfo>>(Path.Combine(path, VirtualDevicePath));

            // 检查虚拟设备
            if (VirtualDevice != null && VirtualDevice.Any())
            {
                VirtualDeviceInfo? device = VirtualDevice.FirstOrDefault(x => $"{x.UserDefinedName}".Equals(userDefinedName, StringComparison.OrdinalIgnoreCase));

                if (device != null)
                {
                    deviceInfo = new DeviceInfo()
                    {
                        UserDefinedName = userDefinedName,
                        IsVirtualDevice = true,
                        VirtualImagePath = Path.IsPathRooted(device.ImagePath) ? device.ImagePath : Path.Combine(path, device.ImagePath!),
                        VirtualProperty = device.Property ?? new System.Collections.Concurrent.ConcurrentDictionary<string, object>()
                    };
                }
            }

            // 检查物理设备
            if (deviceInfo == null)
            {
                code = Camera.CreateDevice(identity, out deviceInfo);

                if (deviceInfo == null)
                {
                    // Retry
                    Thread.Sleep(2000);
                    code = Camera.CreateDevice(identity, out deviceInfo);
                }
            }

            if (code == 0 && deviceInfo != null)
            {
                // 绑定异常回调函数
                deviceInfo.CallBackException = CallBackExceptionFunc;
                // 绑定事件回调函数
                deviceInfo.CallBackEvent = CallBackEventFunc;
                // 绑定采集回调函数
                deviceInfo.CallBackGrabbing = CallBackGrabbingFunc;
                // 绑定设备
                DeviceInfo = deviceInfo;
                // 启动设备
                code = deviceInfo.OpenDevice(accessMode);

                if (code == 0 && accessMode != 7u && !DeviceInfo.IsVirtualDevice)
                {
                    // 设定网络最佳包大小
                    code = deviceInfo.SetOptimalPacketSize();
                }
            }
            
            if (code != 0)
            {
                error = $"设备: {identity} {Camera.CodeToMessage(code)}";
            }
            else if (deviceInfo == null)
            {
                error = $"设备: {identity} 创建失败";
            }

            if (error.Length == 0)
            {
                base.Start();
            }
            else
            {
                Log?.Error($"{(WorkUnit == null ? "公共" : "")}组件: {Body?.Name}[{Body?.Component}] 设备: {identity} {error}");
                Stop();
                State = "启动异常";

                // 异常发给作业单元
                if (WorkUnit != null)
                {
                    WorkUnit.State = State;
                }
                // 异常发给产线
                if (Line != null)
                {
                    Line.State = State;
                }
            }
        }

        /// <summary>
        /// 停止
        /// </summary>
        public override void Stop()
        {
            if (IsActived)
            {
                if (DeviceInfo != null)
                {
                    // 判断是否正在采集
                    if (DeviceInfo.IsGrabing)
                    {
                        // 停止采集
                        _ = DeviceInfo.StopGrabbing();
                    }

                    // 判断是否正在录像
                    if (DeviceInfo.IsRecording)
                    {
                        // 停止录像
                        _ = DeviceInfo.StopRecord();
                    }

                    // 关闭设备
                    _ = DeviceInfo.CloseDevice();
                    // 销毁设备
                    _ = DeviceInfo.DestroyDevice();
                    DeviceInfo = null;
                }

                base.Stop();
            }
        }

        /// <summary>
        /// 采集回调函数
        /// </summary>
        /// <param name="info">帧信息</param>
        /// <param name="device">设备信息</param>
        private void CallBackGrabbingFunc(int code, DeviceInfo device) => CallBackGrabbing?.Invoke(code, device);

        /// <summary>
        /// 事件回调函数
        /// </summary>
        /// <param name="eventName">事件</param>
        /// <param name="device">设备信息</param>
        private void CallBackEventFunc(string eventName, DeviceInfo device) => CallBackEvent?.Invoke(eventName, device);

        /// <summary>
        /// 异常回调函数
        /// </summary>
        /// <param name="code">错误码</param>
        /// <param name="device">设备信息</param>
        private void CallBackExceptionFunc(uint code, DeviceInfo device) => CallBackException?.Invoke(code, device);

        /// <summary>
        /// 开始采集
        /// </summary>
        /// <returns>错误码</returns>
        public int StartGrabbing() => DeviceInfo != null ? DeviceInfo.StartGrabbing() : -2147483132; // MyCamera.MV_E_BUSY

        /// <summary>
        /// 停止采集
        /// </summary>
        /// <returns>错误码</returns>
        public int StopGrabbing() => DeviceInfo != null ? DeviceInfo.StopGrabbing() : -2147483132; // MyCamera.MV_E_BUSY

        /// <summary>
        /// 获取图片
        /// </summary>
        /// <param name="type">文件类型 0u: Jpeg; 1u: Bmp</param>
        /// <returns>错误码</returns>
        public int GetImage(out object? image, uint type = 1u)
        {
            int code = -2147483641;     // MyCamera.MV_E_NODATA
            image = null;

            if (DeviceInfo != null)
            {
                if (DeviceInfo.FrameInfo == null)
                {
                    Thread.Sleep(1000);
                }

                if (!DeviceInfo.IsVirtualDevice)
                {
                    // type: 文件类型 0u(Jpeg); 1u(Bmp)
                    code = DeviceInfo.GetImage(out IntPtr data, out uint length, type);
                    if (code == 0)
                    {
                        byte[] buffer = new byte[(int)length!];
                        System.Runtime.InteropServices.Marshal.Copy(data!, buffer, 0, (int)length!);
                        image = buffer;
                    }
                    // 释放输出图片
                    DeviceInfo.FreeImage(data);
                }
                else if (DeviceInfo.FrameInfo?.Image != null)
                {
                    try
                    {
                        image = DeviceInfo.FrameInfo.Image;
                        code = 0;
                    }
                    catch
                    {
                        code = 268435492;   // MyCamera.MV_ALG_E_IMAGE_CODEC
                    }
                }
            }

            return code;
        }

        /// <summary>
        /// 开始录像
        /// </summary>
        /// <param name="pixelType">像素格式</param>
        /// <param name="bitRate">码率</param>
        /// <returns>错误码</returns>
        public int StartRecord(uint? pixelType = null, uint? bitRate = null)
        {
            int code = -2147483641;     // MyCamera.MV_E_NODATA

            if (DeviceInfo != null)
            {
                if (DeviceInfo.FrameInfo == null)
                {
                    Thread.Sleep(1000);
                }

                if (DeviceInfo.FrameInfo != null)
                {
                    string floder = Path.Combine(Line!.Cwd, RecordPath);
                    string device = $"{(string.IsNullOrEmpty(DeviceInfo.UserDefinedName) ? $"{DeviceInfo.ModelName} ({DeviceInfo.SerialNumber})" : DeviceInfo.UserDefinedName)}";
                    string dir = $"{Path.Combine(floder, device)}";

                    // 判断路径是否存在
                    if (!Directory.Exists(dir))
                    {
                        _ = Directory.CreateDirectory(dir);
                    }

                    string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
                    string path = Path.Combine(dir, $"{DeviceInfo.FrameInfo!.Width}x{DeviceInfo.FrameInfo.Height}_{timestamp}");
                    code = DeviceInfo.StartRecord($".{path[Environment.CurrentDirectory.Length..]}", pixelType, bitRate);
                    RecordFilePath = $"{path}.avi";
                }
            }

            return code;
        }

        /// <summary>
        /// 停止录像
        /// </summary>
        /// <param name="bytes">录像内容</param>
        /// <returns>错误码</returns>
        public int StopRecord(out byte[]? bytes, out string? path)
        {
            int code = -2147483641;     // MyCamera.MV_E_NODATA
            bytes = null;
            path = null;


            if (DeviceInfo != null)
            {
                // 停止录像
                code = DeviceInfo.StopRecord();
                // 获取文件
                try
                {
                    bytes = GetFile(RecordFilePath!);

                    // 是否清除录像文件
                    if (IsClearRecord)
                    {
                        File.Delete(RecordFilePath!);

                        // 获取文件夹
                        string? dir = Path.GetDirectoryName(RecordFilePath!);
                        // 文件夹为空时删除
                        while (dir != null)
                        {
                            if (!Directory.EnumerateFiles(dir).Any())
                            {
                                Directory.Delete(dir);
                                dir = Path.GetDirectoryName(dir);
                            }
                            else
                            {
                                dir = null;
                            }
                        }
                    }
                    
                }
                catch { }
                string device = $"{(string.IsNullOrEmpty(DeviceInfo.UserDefinedName) ? $"{DeviceInfo.ModelName} ({DeviceInfo.SerialNumber})" : DeviceInfo.UserDefinedName)}";
                path = $"{device}_{Path.GetFileName(RecordFilePath)}";
                RecordFilePath = null;
            }

            return code;
        }

        /// <summary>
        /// 获取文件
        /// </summary>
        /// <param name="path">路径</param>
        /// <returns>文件内容</returns>
        private byte[] GetFile(string path)
        {
            FileStream fileStream = new FileStream(RecordFilePath!, FileMode.Open, FileAccess.Read);
            byte[] bytes = new byte[fileStream.Length];
            fileStream.Read(bytes, 0, bytes.Length);
            fileStream.Close();
            fileStream.Dispose();
            return bytes;
        }

        /// <summary>
        /// 获取属性值
        /// </summary>
        /// <param name="key">键</param>
        /// <param name="code">错误码</param>
        /// <returns>属性值</returns>
        public object? GetValue(string key, out int code)
        {
            object? result = null;
            code = -2147483132; // MyCamera.MV_E_BUSY

            if (DeviceInfo != null)
            {
                result = DeviceInfo.GetValue(key, out code);
            }
            return result;
        }

        /// <summary>
        /// 设定属性值
        /// </summary>
        /// <param name="key">键</param>
        /// <param name="value">属性值</param>
        /// <returns>错误码</returns>
        public int SetValue(string key, object value) => DeviceInfo != null ? DeviceInfo.SetValue(key, value) : -2147483132; // MyCamera.MV_E_BUSY


        /// <summary>
        /// 设置命令型属性值
        /// </summary>
        /// <param name="command">命令</param>
        /// <returns>错误码</returns>
        public int SetCommandValue(string command) => DeviceInfo != null ? DeviceInfo.SetCommandValue(command) : -2147483132; // MyCamera.MV_E_BUSY
    }
}
