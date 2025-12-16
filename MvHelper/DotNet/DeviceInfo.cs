using MvCamCtrl.NET;
using MvHelperPlus;
using System.Collections.Concurrent;
using System.Drawing;
using System.Net;
using System.Timers;

namespace MvHelper
{
    /// <summary>
    /// 设备信息
    /// </summary>
    public class DeviceInfo
    {
        /// <summary>
        /// 设备
        /// </summary>
        public IntPtr Device { get; set; }
        public MyCamera.MV_CC_DEVICE_INFO Info;
        public MyCamera Camera { get; set; } = new MyCamera();

        /// <summary>
        /// 虚拟录像
        /// </summary>
        private VirtualRecord VirtualRecord { get; set; } = new VirtualRecord();

        /// <summary>
        /// 虚拟设备用
        /// </summary>
        public ConcurrentDictionary<string, object> VirtualProperty { get; set; } = new ConcurrentDictionary<string, object>();

        /// <summary>
        /// 显示控件句柄
        /// </summary>
        public IntPtr? DisplayHandle { get; set; }

        /// <summary>
        /// 显示帧信息
        /// </summary>
        public FrameInfo? FrameInfo { get; set; }

        /// <summary>
        /// 访问权限
        ///     1: 独占权限，其他APP只允许读CCP寄存器
        ///     2: 可以从5模式下抢占权限，然后以独占权限打开
        ///     3: 控制权限，其他APP允许读所有寄存器
        ///     4: 可以从5的模式下抢占权限，然后以控制权限打开
        ///     5: 以可被抢占的控制权限打开 
        ///     6: 可以从5的模式下抢占权限，然后以可被抢占的控制权限打开
        ///     7: 读模式打开设备，适用于控制权限下
        /// </summary>
        public uint AccessMode { get; set; } = 3u;

        /// <summary>
        /// 是否打开
        /// </summary>
        public bool IsOpened { get; set; } = false;

        /// <summary>
        /// 是否正在采集
        /// </summary>
        public bool IsGrabing { get; set; } = false;

        /// <summary>
        /// 是否正在录像
        /// </summary>
        public bool IsRecording { get; set; } = false;

        /// <summary>
        /// 用户自定义名称
        /// </summary>
        public string? UserDefinedName { get; set; }

        /// <summary>
        /// 设备类型 (1: GigE设备 ; 2: 1394-a/b设备; 4: USB3.0设备; 8: CameraLink设备; 以外: 未知设备类型;  )
        /// </summary>
        public uint Type { get; set; }

        /// <summary>
        /// IP地址
        /// </summary>
        public IPAddress? IP { get; set; }

        /// <summary>
        /// 子网掩码
        /// </summary>
        public IPAddress? SubnetMask { get; set; }

        /// <summary>
        /// 网关
        /// </summary>
        public IPAddress? GateWay { get; set; }

        /// <summary>
        /// 物理地址
        /// </summary>
        public string? Mac { get; set; }

        /// <summary>
        /// 厂商
        /// </summary>
        public string? ManufacturerName { get; set; }
        public string? ManufacturerSpecificInfo { get; set; }

        /// <summary>
        /// 型号
        /// </summary>
        public string? ModelName { get; set; }

        /// <summary>
        /// 序列号
        /// </summary>
        public string? SerialNumber { get; set; }

        /// <summary>
        /// 设备版本
        /// </summary>
        public string? DeviceVersion { get; set; }

        /// <summary>
        /// 是否是虚拟设备
        /// </summary>
        public bool IsVirtualDevice { get; set; }

        /// <summary>
        /// 图像路径
        /// </summary>
        public string? VirtualImagePath { get; set; }
        private List<string> VirtualImageFiles { get; set; } = new List<string>();
        private int CurrentVirtualImageIndex = -1;

        /// <summary>
        /// 事件回调委托
        /// </summary>
        public MyCamera.cbEventdelegateEx? EventCallbackDelegate;

        /// <summary>
        /// 事件回调
        /// </summary>
        /// <param name="eventName">事件</param>
        /// <param name="device">设备信息</param>
        public delegate void EventCallBackDelegate(string eventName, DeviceInfo device);
        public EventCallBackDelegate? CallBackEvent;

        /// <summary>
        /// 异常回调委托
        /// </summary>
        private MyCamera.cbExceptiondelegate? CallBackExceptionDelegate;

        /// <summary>
        /// 异常回调
        /// </summary>
        /// <param name="code">错误码</param>
        /// <param name="device">设备信息</param>
        public delegate void ExceptionCallBackDelegate(uint code, DeviceInfo device);
        public ExceptionCallBackDelegate? CallBackException;

        /// <summary>
        /// 输出回调委托
        /// </summary>
        private MyCamera.cbOutputExdelegate? CallBackOutputDelegate;

        /// <summary>
        /// 采集回调
        /// </summary>
        /// <param name="info">帧信息</param>
        /// <param name="device">设备信息</param>
        public delegate void GrabCallBackDelegate(int code, DeviceInfo device);
        public GrabCallBackDelegate? CallBackGrabbing;

        /// <summary>
        /// 设备是否可达 
        /// </summary>
        public bool IsDeviceAccessible => MyCamera.MV_CC_IsDeviceAccessible_NET(ref Info, AccessMode);

        /// <summary>
        /// 判断设备是否处于连接状态 
        /// </summary>
        public bool IsDeviceConnected => IsVirtualDevice ? IsOpened : Camera.MV_CC_IsDeviceConnected_NET();

        /// <summary>
        /// 虚拟采集时钟
        /// </summary>
        private System.Timers.Timer timerVirtualGrabbing { get; set; } = new System.Timers.Timer() { Enabled = false, Interval = 1000 };

        /// <summary>
        /// 构造函数
        /// </summary>
        public DeviceInfo() { }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="device">设备</param>
        public DeviceInfo(IntPtr device)
        {
            // 实例化回调委托函数
            EventCallbackDelegate = new MyCamera.cbEventdelegateEx(EventCallBackFunc);

            // 实例化异常回调函数
            CallBackExceptionDelegate = new MyCamera.cbExceptiondelegate(ExceptionCallBackFunc);

            // 实例化取流回调函数
            CallBackOutputDelegate = new MyCamera.cbOutputExdelegate(ImageCallBackFunc);
            
            // 初始化设备
            InitDevice(device);
        }

        /// <summary>
        /// 初始化设备
        /// </summary>
        /// <param name="device">设备</param>
        public void InitDevice(IntPtr device)
        {
            // 获取设备信息
            Device = device;
            Info = (MyCamera.MV_CC_DEVICE_INFO)System.Runtime.InteropServices.Marshal.PtrToStructure(device, typeof(MyCamera.MV_CC_DEVICE_INFO))!;
            Type = Info.nTLayerType;
            Mac = string.Join(":", BitConverter.GetBytes(Info.nMacAddrHigh).Reverse()
                .Concat(BitConverter.GetBytes(Info.nMacAddrLow).Reverse()).SkipWhile(b => b == 0).Select(b => b.ToString("X2")));

            // GigE设备
            if (Info.nTLayerType == MyCamera.MV_GIGE_DEVICE)
            {
                MyCamera.MV_GIGE_DEVICE_INFO gigeInfo = (MyCamera.MV_GIGE_DEVICE_INFO)MyCamera.ByteToStruct(Info.SpecialInfo.stGigEInfo, typeof(MyCamera.MV_GIGE_DEVICE_INFO));
                IP = IPAddress.Parse(gigeInfo.nCurrentIp.ToString());
                SubnetMask = IPAddress.Parse(gigeInfo.nCurrentSubNetMask.ToString());
                GateWay = IPAddress.Parse(gigeInfo.nDefultGateWay.ToString());
                ManufacturerName = gigeInfo.chManufacturerName;
                ManufacturerSpecificInfo = gigeInfo.chManufacturerSpecificInfo;
                ModelName = gigeInfo.chModelName;
                SerialNumber = gigeInfo.chSerialNumber;
                DeviceVersion = gigeInfo.chDeviceVersion;
                UserDefinedName = gigeInfo.chUserDefinedName;
            }
            // MV_1394_DEVICE
            else if (Info.nTLayerType == MyCamera.MV_1394_DEVICE)
            {

            }
            // USB3.0设备
            else if (Info.nTLayerType == MyCamera.MV_USB_DEVICE)
            {
                MyCamera.MV_USB3_DEVICE_INFO usbInfo = (MyCamera.MV_USB3_DEVICE_INFO)MyCamera.ByteToStruct(Info.SpecialInfo.stUsb3VInfo, typeof(MyCamera.MV_USB3_DEVICE_INFO));

            }
            // CameraLink设备
            else if (Info.nTLayerType == MyCamera.MV_CAMERALINK_DEVICE)
            {

            }
            // 未知设备类型
            else
            {

            }
        }

        /// <summary>
        /// 创建设备
        /// </summary>
        /// <returns>错误码</returns>
        public int CreateDevice() => IsVirtualDevice ? 0 : Camera.MV_CC_CreateDevice_NET(ref Info);

        /// <summary>
        /// 打开设备
        /// </summary>
        /// <param name="accessMode">访问权限</param>
        /// <param name="switchoverKey">切换访问权限时的密钥</param>
        /// <returns>错误码</returns>
        public int OpenDevice(uint accessMode = 3u, ushort switchoverKey = 0)
        {
            int result = IsVirtualDevice ? 0 : Camera.MV_CC_OpenDevice_NET(accessMode, switchoverKey);

            if (result == MyCamera.MV_OK)
            {
                if (!IsVirtualDevice)
                {
                    result = Camera.MV_CC_RegisterExceptionCallBack_NET(CallBackExceptionDelegate, IntPtr.Zero);
                }
                else
                {
                    object? value;

                    if (!VirtualProperty.TryGetValue("AcquisitionFrameRate", out value))
                    {
                        // 默认帧率(1 fps)
                        VirtualProperty["AcquisitionFrameRate"] = 1d;
                    }

                    if (!VirtualProperty.TryGetValue("TriggerMode", out value))
                    {
                        // 默认触发模式(关闭)
                        VirtualProperty["TriggerMode"] = 1u;
                    }

                    if (!VirtualProperty.TryGetValue("TriggerSoftware", out value))
                    {
                        // 默认触发模式(关闭)
                        VirtualProperty["TriggerSoftware"] = false;
                    }

                    if (!VirtualProperty.TryGetValue("TriggerDelay", out value))
                    {
                        // 默认触发延迟(0us)
                        VirtualProperty["TriggerDelay"] = 0f;
                    }

                    result = 0;
                }

                AccessMode = accessMode;
                IsOpened = true;
            }
            return result;
        }

        /// <summary>
        /// 关闭设备
        /// </summary>
        /// <returns></returns>
        public int CloseDevice()
        {
            if (IsGrabing)
            {
                StopGrabbing();
            }

            int result = IsVirtualDevice ? 0 : Camera.MV_CC_CloseDevice_NET();

            return result;
        }

        /// <summary>
        /// 销毁设备
        /// </summary>
        /// <returns>错误码</returns>
        public int DestroyDevice()
        {
            int result = IsVirtualDevice ? 0 : Camera.MV_CC_DestroyDevice_NET();

            if (result == MyCamera.MV_OK)
            {
                IsOpened = false;
            }
            return result;
        }

        /// <summary>
        /// 开始采集
        /// </summary>
        /// <returns>错误码</returns>
        public int StartGrabbing()
        {
            // 注册回调函数
            int result = IsVirtualDevice ? 0 : Camera.MV_CC_RegisterImageCallBackEx_NET(CallBackOutputDelegate, Device);

            if (result == MyCamera.MV_OK)
            {
                if (!IsVirtualDevice)
                {
                    // 开始取流
                    result = Camera.MV_CC_StartGrabbing_NET();
                }
                else
                {
                    if (!VirtualImageFiles.Any())
                    {
                        // 加载虚拟图像
                        if (Directory.Exists(VirtualImagePath))
                        {
                            VirtualImageFiles = Directory.GetFiles(VirtualImagePath).ToList();
                        }
                    }
                    
                    if (VirtualImageFiles.Any())
                    {
                        // 首次采集
                        VirtualGrabbing();
                        // 开始任务事件
                        timerVirtualGrabbing.Elapsed += TimerVirtualGrabbing_Elapsed;

                        float value = (float)this.GetValue("AcquisitionFrameRate", out _)!;
                        timerVirtualGrabbing.Interval = 1000d / value;
                        timerVirtualGrabbing.Start();
                        result = MyCamera.MV_OK;
                    }
                    else
                    {
                        result = MyCamera.MV_E_RESOURCE;
                    }
                }
            }
            // 是否正在采集
            IsGrabing = result == MyCamera.MV_OK;

            return result;
        }

        /// <summary>
        /// 停止采集
        /// </summary>
        /// <returns>错误码</returns>
        public int StopGrabbing()
        {
            // 停止取流 
            int result;

            if (!IsVirtualDevice)
            {
                result = Camera.MV_CC_StopGrabbing_NET();
            }
            else
            {
                if (IsRecording)
                {
                    StopRecord();
                }

                // 停止任务事件
                timerVirtualGrabbing.Stop();
                timerVirtualGrabbing.Elapsed -= TimerVirtualGrabbing_Elapsed;
                result = 0;
            }

            // 是否正在采集
            IsGrabing = false;
            return result;
        }

        /// <summary>
        /// 虚拟采集事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void TimerVirtualGrabbing_Elapsed(object? sender, ElapsedEventArgs e) => VirtualGrabbing();

        /// <summary>
        /// 设置命令型属性值
        /// </summary>
        /// <param name="command">命令</param>
        /// <returns>错误码</returns>
        public int SetCommandValue(string command)
        {
            int result;

            if (!IsVirtualDevice)
            {
                result = Camera.MV_CC_SetCommandValue_NET(command);
            }
            else
            {
                if (IsGrabing && command.Equals("TriggerSoftware", StringComparison.OrdinalIgnoreCase))
                {
                    this.SetValue("TriggerSoftware", true);
                }
                result = 0;
            }

            return result;
        }

        /// <summary>
        /// 探测网络最佳包大小(只对GigE相机有效)
        /// </summary>
        /// <returns>包大小</returns>
        public int GetOptimalPacketSize() => Camera.MV_CC_GetOptimalPacketSize_NET();

        /// <summary>
        /// 设定网络最佳包大小(只对GigE相机有效)
        /// </summary>
        /// <returns></returns>
        public int SetOptimalPacketSize()
        {
            int result = 0;

            if (Type == MyCamera.MV_GIGE_DEVICE)
            {
                // 探测网络最佳包大小(只对GigE相机有效)
                int size = Camera.MV_CC_GetOptimalPacketSize_NET();
                if (size > 0)
                {
                    // 设定网络大小
                    _ = this.SetValue("GevSCPSPacketSize", (uint)size);
                }
                else
                {
                    // 网络包数据错误
                    result = MyCamera.MV_E_PACKET;
                }
            }
            return result;
        }

        /// <summary>
        /// 启动设备
        /// </summary>
        /// <param name="accessMode">访问权限</param>
        /// <param name="switchoverKey">切换访问权限时的密钥</param>
        /// <returns>错误码</returns>
        public int StartDevice(uint accessMode = 3u, ushort switchoverKey = 0)
        {
            // 创建设备
            int result = CreateDevice();
            // 初始化
            CurrentVirtualImageIndex = -1;

            if (MyCamera.MV_OK == result)
            {
                // 打开设备
                result = OpenDevice(accessMode);
            }

            if (MyCamera.MV_OK == result && accessMode != 7u)
            {
                // 设定网络最佳包大小
                result = SetOptimalPacketSize();
            }

            return result;
        }

        /// <summary>
        /// 保存图片
        /// </summary>
        /// <param name="path">保存路径</param>
        /// <param name="type">类型</param>
        /// <param name="pixelType">像素格式</param>
        /// <param name="quality">编码质量</param>
        /// <param name="Method">Bayer插值方法 0: 快速;1;均衡;2: 最优</param>
        /// <returns>错误码</returns>
        public int SaveImage(string path, uint type = 1u, uint? pixelType = null, uint quality = 99u, uint Method = 2u)
        {
            int result = 0;

            if (FrameInfo != null)
            {
                string filename = $"{path}{(type == 1u ? ".bmp" : type == 2u ? ".jpg" : type == 3u ? ".png" : type == 4u ? ".tif" : "")}";

                if (!IsVirtualDevice)
                {
                    MyCamera.MV_SAVE_IMG_TO_FILE_PARAM saveImageParam = new MyCamera.MV_SAVE_IMG_TO_FILE_PARAM()
                    {
                        enImageType = (MyCamera.MV_SAVE_IAMGE_TYPE)type,
                        enPixelType = (MyCamera.MvGvspPixelType)(pixelType ?? FrameInfo.PixelType),
                        pData = FrameInfo.Data,
                        nDataLen = FrameInfo.FrameLen,
                        nWidth = FrameInfo.Width,
                        nHeight = FrameInfo.Height,
                        nQuality = type == 3u && quality > 10 ? (quality / 10) : quality,
                        iMethodValue = Method,
                        pImagePath = filename
                    };

                    result = Camera.MV_CC_SaveImageToFile_NET(ref saveImageParam);
                }
                // 虚拟设备
                else if (FrameInfo.Image != null)
                {
                    try
                    {
                        FrameInfo.Image.Save(filename);
                        result = 0;
                    }
                    catch
                    {
                        result = MyCamera.MV_E_ABNORMAL_IMAGE;
                    }                    
                }
            }
            else
            {
                result = MyCamera.MV_E_NODATA;
            }
            return result;
        }

        /// <summary>
        /// 获取图片
        /// </summary>
        /// <param name="data">输出图片</param>
        /// <param name="length">输出图片大小</param>
        /// <param name="type">类型 1: Bmp; 0: Jpeg</param>
        /// <param name="pixelType">像素格式</param>
        /// <param name="quality">编码质量</param>
        /// <param name="Method">Bayer插值方法 0: 快速;1;均衡;2: 最优</param>
        /// <param name="size">缓存长度(Bmp时需要大于帧的长度)</param>
        /// <returns>错误码</returns>
        public int GetImage(out IntPtr data, out uint length, uint type = 0u, uint? pixelType = null, uint quality = 99u, uint Method = 2u, uint? size = null)
        {
            int result;

            if (FrameInfo != null && !IsVirtualDevice)
            {
                // 实例化输出图片缓存
                IntPtr buffer = System.Runtime.InteropServices.Marshal.AllocHGlobal((int)(type == 0u ? FrameInfo.FrameLen : FrameInfo.FrameLen * 2));

                MyCamera.MV_SAVE_IMAGE_PARAM_EX param = new MyCamera.MV_SAVE_IMAGE_PARAM_EX
                {
                    enImageType = type == 0u ? MyCamera.MV_SAVE_IAMGE_TYPE.MV_Image_Jpeg : MyCamera.MV_SAVE_IAMGE_TYPE.MV_Image_Bmp,
                    pData = FrameInfo.Data,
                    nDataLen = FrameInfo.FrameLen,
                    enPixelType = (MyCamera.MvGvspPixelType)(pixelType ?? FrameInfo.PixelType),
                    nWidth = FrameInfo.Width,
                    nHeight = FrameInfo.Height,
                    pImageBuffer = buffer,
                    nBufferSize = size ?? (type == 0u ? FrameInfo.FrameLen : FrameInfo.FrameLen * 2),
                    nJpgQuality = quality,
                    iMethodValue = Method,
                };

                result = Camera.MV_CC_SaveImageEx_NET(ref param);
                data = param.pImageBuffer;
                length = param.nImageLen;
            }
            else
            {
                result = MyCamera.MV_E_NODATA;
                data = IntPtr.Zero;
                length = 0u;
            }

            return result;
        }

        /// <summary>
        /// 释放输出图片
        /// </summary>
        /// <param name="data">输出图片</param>
        public void FreeImage(IntPtr data)
        {
            System.Runtime.InteropServices.Marshal.FreeHGlobal(data);
        }

        /// <summary>
        /// 开始录像
        /// </summary>
        /// <param name="path">保存路径</param>
        /// <param name="pixelType">像素格式</param>
        /// <param name="bitRate">码率</param>
        /// <returns>错误码</returns>
        public int StartRecord(string path, uint? pixelType = null, uint? bitRate = null)
        {
            int result = 0;

            if (FrameInfo != null)
            {
                if (!IsVirtualDevice)
                {
                    MyCamera.MV_CC_RECORD_PARAM recordParam = new MyCamera.MV_CC_RECORD_PARAM()
                    {
                        enRecordFmtType = MyCamera.MV_RECORD_FORMAT_TYPE.MV_FormatType_AVI,
                        enPixelType = (MyCamera.MvGvspPixelType)(pixelType ?? FrameInfo.PixelType),
                        nWidth = FrameInfo.Width,
                        nHeight = FrameInfo.Height,
                        fFrameRate = FrameInfo.FrameRate,
                        nBitRate = bitRate ?? FrameInfo.BitRate,
                        strFilePath = $"{path}.avi"
                    };

                    // 开始录像
                    result = Camera.MV_CC_StartRecord_NET(ref recordParam);
                }
                else
                {
                    // 开始虚拟录像
                    try
                    {
                        VirtualRecord.StartRecord($"{path}.avi");
                        result = 0;
                    }
                    catch
                    {
                        result = MyCamera.MV_E_UNKNOW;
                        Task.Run(() => ExceptionCallBackFunc((uint)result, IntPtr.Zero));
                    }
                }

                if (result == 0)
                {
                    result = SaveRecord();
                    IsRecording = result ==0;
                }
            }
            else
            {
                result = MyCamera.MV_E_NODATA;
            }
            return result;
        }

        /// <summary>
        /// 停止录像
        /// </summary>
        /// <returns>错误码</returns>
        public int StopRecord()
        {
            int result = 0;

            if (FrameInfo != null)
            {
                // 停止录像
                IsRecording = false;

                if (!IsVirtualDevice)
                {
                    result = Camera.MV_CC_StopRecord_NET();
                }
                else
                {
                    try
                    {
                        VirtualRecord.StopRecord();
                    }
                    catch
                    {
                        result = MyCamera.MV_E_UNKNOW;
                    }
                }
            }
            else
            {
                result = MyCamera.MV_E_NODATA;
            }

            return result;
        }

        /// <summary>
        /// 保存录像
        /// </summary>
        /// <param name="pData">图像数据</param>
        /// <returns>错误码</returns>
        public int SaveRecord()
        {
            int result = 0;

            if (FrameInfo != null)
            {
                if (!IsVirtualDevice)
                {
                    // 录像信息
                    MyCamera.MV_CC_INPUT_FRAME_INFO frameInfo = new MyCamera.MV_CC_INPUT_FRAME_INFO()
                    {
                        pData = FrameInfo!.Data,
                        nDataLen = FrameInfo!.FrameLen
                    };

                    // 输入录像数据
                    result = Camera.MV_CC_InputOneFrame_NET(ref frameInfo);
                }
                // 虚拟设备
                else
                {
                    try
                    {
                        VirtualRecord.InputOneFrame(FrameInfo.Image!);
                    }
                    catch (Exception ex)
                    {
                        result = MyCamera.MV_ALG_E_IMAGE_CODEC;
                    }
                }
            }
            else
            {
                result = MyCamera.MV_E_NODATA;
            }

            return result;
        }

        /// <summary>
        /// 虚拟采集
        /// </summary>
        private void VirtualGrabbing()
        {
            // 连续触发、或软触发有效
            uint mode = (uint)this.GetValue("TriggerMode", out _)!;
            bool trigger = (bool)this.GetValue("TriggerSoftware", out _)!;
            if (mode == 0u || trigger)
            {
                if (trigger) this.SetValue("TriggerSoftware", false);

                CurrentVirtualImageIndex = (CurrentVirtualImageIndex + 1) % VirtualImageFiles.Count;
                string path = VirtualImageFiles[CurrentVirtualImageIndex];

                if (File.Exists(path))
                {
                    using (Image image = Image.FromFile(path))
                    {
                        FrameInfo frame = new FrameInfo
                        {
                            Width = (ushort)image.Width,
                            Height = (ushort)image.Height,
                            FrameLen = (uint)(image.Width * image.Height),
                            PixelType = (uint)image.PixelFormat,
                            FrameNum = (FrameInfo?.FrameCounter ?? 0) + 1,
                            Image = (Image)image.Clone()
                        };

                        // 清除原有帧
                        if (FrameInfo?.Image != null)
                        {
                            FrameInfo.Image.Dispose();
                        }

                        FrameInfo = frame;
                        image.Dispose();
                    }

                    int code = MyCamera.MV_OK;

                    // 判断是否有显示控件
                    if (DisplayHandle != null)
                    {
                        Common.DrawImage((IntPtr)DisplayHandle, FrameInfo.Image);
                    }

                    // 判断是否正在录像
                    if (IsRecording)
                    {
                        code = SaveRecord();
                    }

                    // 采集回调
                    CallBackGrabbing?.Invoke(code, this);
                }
                else
                {
                    // 采集回调
                    CallBackGrabbing?.Invoke(MyCamera.MV_ALG_E_IMAGE_CODEC, this);
                }
            }
        }

        /// <summary>
        /// 取流回调函数
        /// </summary>
        /// <param name="pData">图像数据</param>
        /// <param name="pFrameInfo">输出帧的信息</param>
        /// <param name="pUser">用户</param>
        private void ImageCallBackFunc(IntPtr pData, ref MyCamera.MV_FRAME_OUT_INFO_EX pFrameInfo, IntPtr pUser)
        {
            int code = MyCamera.MV_OK;

            // 判断是否有显示控件
            if (DisplayHandle != null)
            {
                // 显示信息
                MyCamera.MV_DISPLAY_FRAME_INFO displayInfo = new MyCamera.MV_DISPLAY_FRAME_INFO
                {
                    hWnd = (IntPtr)DisplayHandle,
                    pData = pData,
                    nDataLen = pFrameInfo.nFrameLen,
                    nWidth = pFrameInfo.nWidth,
                    nHeight = pFrameInfo.nHeight,
                    enPixelType = pFrameInfo.enPixelType
                };
                // 显示一帧图像 
                code = Camera.MV_CC_DisplayOneFrame_NET(ref displayInfo);
            }

            // 判断是否正在录像
            if (IsRecording)
            {
                code = SaveRecord();
            }

            // 获取网络传输信息
            MyCamera.MV_NETTRANS_INFO pTransinfo = new MyCamera.MV_NETTRANS_INFO();
            _ = Camera.MV_GIGE_GetNetTransInfo_NET(ref pTransinfo);

            FrameInfo = new FrameInfo()
            {
                Width = pFrameInfo.nWidth,
                Height = pFrameInfo.nHeight,
                PixelType = (uint)pFrameInfo.enPixelType,
                FrameNum = pFrameInfo.nFrameNum,
                FrameLen = pFrameInfo.nFrameLen,
                FrameCounter = pFrameInfo.nFrameCounter,
                RecvFrameCount = pTransinfo.nNetRecvFrameCount,
                ThrowFrameCount = pTransinfo.nThrowFrameCount,
                RequestResendPacketCount = pTransinfo.nRequestResendPacketCount,
                ResendPacketCount = pTransinfo.nResendPacketCount,
                DevTimeStampHigh = pFrameInfo.nDevTimeStampHigh,
                DevTimeStampLow = pFrameInfo.nDevTimeStampLow,
                HostTimeStamp = pFrameInfo.nHostTimeStamp,
                SecondCount = pFrameInfo.nSecondCount,
                CycleCount = pFrameInfo.nCycleCount,
                CycleOffset = pFrameInfo.nCycleOffset,
                Gain = pFrameInfo.fGain,
                ExposureTime = pFrameInfo.fExposureTime,
                AverageBrightness = pFrameInfo.nAverageBrightness,
                Red = pFrameInfo.nRed,
                Green = pFrameInfo.nGreen,
                Blue = pFrameInfo.nBlue,
                TriggerIndex = pFrameInfo.nTriggerIndex,
                Input = pFrameInfo.nInput,
                Output = pFrameInfo.nOutput,
                OffsetX = pFrameInfo.nOffsetX,
                OffsetY = pFrameInfo.nOffsetY,
                ChunkWidth = pFrameInfo.nChunkWidth,
                ChunkHeight = pFrameInfo.nChunkHeight,
                LostPacket = pFrameInfo.nLostPacket,
                UnparsedChunkNum = pFrameInfo.nUnparsedChunkNum,
                Data = pData
            };
            CallBackGrabbing?.Invoke(code, this);
        }

        /// <summary>
        /// 异常回调函数
        /// </summary>
        /// <param name="nMsgType">错误码</param>
        /// <param name="pUser">用户</param>
        private void ExceptionCallBackFunc(uint nMsgType, IntPtr pUser)
        {
            // 断开连接
            if (nMsgType == MyCamera.MV_EXCEPTION_DEV_DISCONNECT)
            {
                if (IsGrabing)
                {
                    // 停止采集
                    _ = StopGrabbing();
                }

                if (IsOpened)
                {
                    // 关闭设备
                    _ = CloseDevice();

                    // 销毁设备
                    _ =DestroyDevice();
                }
            }

            // 异常回调(在回调中重连，断开连接时设备指针需要重新获取)
            CallBackException?.Invoke(nMsgType, this);
        }

        /// <summary>
        /// 事件回调函数
        /// </summary>
        /// <param name="pEventInfo">事件回调信息</param>
        /// <param name="pUser">用户</param>
        private void EventCallBackFunc(ref MyCamera.MV_EVENT_OUT_INFO pEventInfo, IntPtr pUser)
        {
            CallBackEvent?.Invoke(pEventInfo.EventName, this);
        }
    }
}
