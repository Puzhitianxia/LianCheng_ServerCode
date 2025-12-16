using MvCamCtrl.NET;

namespace MvHelper
{
    public static class Common
    {
        /// <summary>
        /// 错误码表
        /// </summary>
        public static Dictionary<int, string> ErrorMessage { get; set; } = new Dictionary<int, string>()
        {
            // 正确码定义
            { MyCamera.MV_OK, "成功" },
            // 通用错误码定义
            { MyCamera.MV_E_HANDLE, "错误或无效的句柄" },
            { MyCamera.MV_E_SUPPORT, "不支持的功能" },
            { MyCamera.MV_E_BUFOVER, "缓存已满" },
            { MyCamera.MV_E_CALLORDER, "函数调用顺序有误" },
            { MyCamera.MV_E_PARAMETER, "错误的参数" },
            { MyCamera.MV_E_RESOURCE, "资源申请失败" },
            { MyCamera.MV_E_NODATA, "无数据" },
            { MyCamera.MV_E_PRECONDITION, "前置条件有误，或运行环境已发生变化" },
            { MyCamera.MV_E_VERSION, "版本不匹配" },
            { MyCamera.MV_E_NOENOUGH_BUF, "传入的内存空间不足" },
            { MyCamera.MV_E_ABNORMAL_IMAGE, "异常图像，可能是丢包导致图像不完整" },
            { MyCamera.MV_E_LOAD_LIBRARY, "动态导入DLL失败" },
            { MyCamera.MV_E_NOOUTBUF, "没有可输出的缓存" },
            { MyCamera.MV_E_ENCRYPT, "加密错误" },
            { MyCamera.MV_E_UNKNOW, "未知的错误" },
            // GenICam系列错误码
            { MyCamera.MV_E_GC_GENERIC, "通用错误" },
            { MyCamera.MV_E_GC_ARGUMENT, "参数非法" },
            { MyCamera.MV_E_GC_RANGE, "值超出范围" },
            { MyCamera.MV_E_GC_PROPERTY, "属性" },
            { MyCamera.MV_E_GC_RUNTIME, "运行环境有问题" },
            { MyCamera.MV_E_GC_LOGICAL, "逻辑错误" },
            { MyCamera.MV_E_GC_ACCESS, "节点访问条件有误" },
            { MyCamera.MV_E_GC_TIMEOUT, "超时" },
            { MyCamera.MV_E_GC_DYNAMICCAST, "转换异常" },
            { MyCamera.MV_E_GC_UNKNOW, "GenICam未知错误" },
            // GigE_STATUS对应的错误码
            { MyCamera.MV_E_NOT_IMPLEMENTED, "命令不被设备支持" },
            { MyCamera.MV_E_INVALID_ADDRESS, "访问的目标地址不存在" },
            { MyCamera.MV_E_WRITE_PROTECT, "目标地址不可写" },
            { MyCamera.MV_E_ACCESS_DENIED, "设备无访问权限" },
            { MyCamera.MV_E_BUSY, "设备忙，或网络断开" },
            { MyCamera.MV_E_PACKET, "网络包数据错误" },
            { MyCamera.MV_E_NETER, "网络相关错误" },
            // GigE相机特有的错误码 
            { MyCamera.MV_E_IP_CONFLICT, "设备IP冲突 " },
            // USB_STATUS对应的错误码
            { MyCamera.MV_E_USB_READ, "读USB出错" },
            { MyCamera.MV_E_USB_WRITE, "写USB出错" },
            { MyCamera.MV_E_USB_DEVICE, "设备异常" },
            { MyCamera.MV_E_USB_GENICAM, "GenICam相关错误" },
            { MyCamera.MV_E_USB_BANDWIDTH, "带宽不足，该错误码新增" },
            { MyCamera.MV_E_USB_DRIVER, "驱动不匹配或者未装驱动" },
            { MyCamera.MV_E_USB_UNKNOW, "USB未知的错误" },
            // 升级时对应的错误码
            { MyCamera.MV_E_UPG_FILE_MISMATCH, "升级固件不匹配" },
            { MyCamera.MV_E_UPG_LANGUSGE_MISMATCH, "升级固件语言不匹配" },
            { MyCamera.MV_E_UPG_CONFLICT, "升级冲突" },
            { MyCamera.MV_E_UPG_INNER_ERR, "升级时相机内部出现错误" },
            { MyCamera.MV_E_UPG_UNKNOW, "升级时未知错误" },
            // 异常错误码 
            { MyCamera.MV_EXCEPTION_DEV_DISCONNECT, "设备断开连接" },
            { MyCamera.MV_EXCEPTION_VERSION_CHECK, "SDK与驱动版本不匹配" },
            // 通用类型
            //{ MyCamera.MV_ALG_OK, "处理正确" },
            { MyCamera.MV_ALG_ERR, "不确定类型错误" },
            // 能力检查
            { MyCamera.MV_ALG_E_ABILITY_ARG, "能力集中存在无效参数" },
            // 内存检查
            { MyCamera.MV_ALG_E_MEM_NULL, "内存地址为空" },
            { MyCamera.MV_ALG_E_MEM_ALIGN, "内存对齐不满足要求" },
            { MyCamera.MV_ALG_E_MEM_LACK, "内存空间大小不够" },
            { MyCamera.MV_ALG_E_MEM_SIZE_ALIGN, "内存空间大小不满足对齐要求" },
            { MyCamera.MV_ALG_E_MEM_ADDR_ALIGN, "内存地址不满足对齐要求" },
            // 图像检查
            { MyCamera.MV_ALG_E_IMG_FORMAT, "图像格式不正确或者不支持" },
            { MyCamera.MV_ALG_E_IMG_SIZE, "图像宽高不正确或者超出范围" },
            { MyCamera.MV_ALG_E_IMG_STEP, "图像宽高与step参数不匹配" },
            { MyCamera.MV_ALG_E_IMG_DATA_NULL, "图像数据存储地址为空（某个分量）" },
            // 输入输出参数检查
            { MyCamera.MV_ALG_E_CFG_TYPE, "设置或者获取参数类型不正确" },
            { MyCamera.MV_ALG_E_CFG_SIZE, "设置或者获取参数的输入、输出结构体大小不正确" },
            { MyCamera.MV_ALG_E_PRC_TYPE, "处理类型不正确" },
            { MyCamera.MV_ALG_E_PRC_SIZE, "处理时输入、输出参数大小不正确" },
            { MyCamera.MV_ALG_E_FUNC_TYPE, "子处理类型不正确" },
            { MyCamera.MV_ALG_E_FUNC_SIZE, "子处理时输入、输出参数大小不正确" },
            // 能运行参数检查
            { MyCamera.MV_ALG_E_PARAM_INDEX, "index参数不正确" },
            { MyCamera.MV_ALG_E_PARAM_VALUE, "value参数不正确或者超出范围" },
            { MyCamera.MV_ALG_E_PARAM_NUM, "param_num参数不正确" },
            // 接口调用检查
            { MyCamera.MV_ALG_E_NULL_PTR, "函数参数指针为空" },
            { MyCamera.MV_ALG_E_OVER_MAX_MEM, "超过限定的最大内存" },
            { MyCamera.MV_ALG_E_CALL_BACK, "回调函数出错" },
            // 算法库加密相关检查
            { MyCamera.MV_ALG_E_ENCRYPT, "加密错误" },
            { MyCamera.MV_ALG_E_EXPIRE, "算法库使用期限错误" },
            // 内部模块返回的基本错误类型
            { MyCamera.MV_ALG_E_BAD_ARG, "参数范围不正确" },
            { MyCamera.MV_ALG_E_DATA_SIZE, "数据大小不正确" },
            { MyCamera.MV_ALG_E_STEP, "数据step不正确" },
            // cpu指令集支持错误码
            { MyCamera.MV_ALG_E_CPUID, "cpu不支持优化代码中的指令集" },
            { MyCamera.MV_ALG_WARNING, "警告" },
            { MyCamera.MV_ALG_E_TIME_OUT, "算法库超时" },
            { MyCamera.MV_ALG_E_LIB_VERSION, "算法版本号出错" },
            { MyCamera.MV_ALG_E_MODEL_VERSION, "模型版本号出错" },
            { MyCamera.MV_ALG_E_GPU_MEM_ALLOC, "GPU内存分配错误" },
            { MyCamera.MV_ALG_E_FILE_NON_EXIST, "文件不存在" },
            { MyCamera.MV_ALG_E_NONE_STRING, "字符串为空" },
            { MyCamera.MV_ALG_E_IMAGE_CODEC, "图像解码器错误" },
            { MyCamera.MV_ALG_E_FILE_OPEN, "打开文件错误" },
            { MyCamera.MV_ALG_E_FILE_READ, "文件读取错误" },
            { MyCamera.MV_ALG_E_FILE_WRITE, "文件写错误" },
            { MyCamera.MV_ALG_E_FILE_READ_SIZE, "文件读取大小错误" },
            { MyCamera.MV_ALG_E_FILE_TYPE, "文件类型错误" },
            { MyCamera.MV_ALG_E_MODEL_TYPE, "模型类型错误" },
            { MyCamera.MV_ALG_E_MALLOC_MEM, "分配内存错误" },
            { MyCamera.MV_ALG_E_BIND_CORE_FAILED, "线程绑核失败" },
            // 降噪特有错误码
            { MyCamera.MV_ALG_E_DENOISE_NE_IMG_FORMAT, "噪声特性图像格式错误" },
            { MyCamera.MV_ALG_E_DENOISE_NE_FEATURE_TYPE, "噪声特性类型错误" },
            { MyCamera.MV_ALG_E_DENOISE_NE_PROFILE_NUM, "噪声特性个数错误" },
            { MyCamera.MV_ALG_E_DENOISE_NE_GAIN_NUM, "噪声特性增益个数错误" },
            { MyCamera.MV_ALG_E_DENOISE_NE_GAIN_VAL, "噪声曲线增益值输入错误" },
            { MyCamera.MV_ALG_E_DENOISE_NE_BIN_NUM, "噪声曲线柱数错误" },
            { MyCamera.MV_ALG_E_DENOISE_NE_INIT_GAIN, "噪声估计初始化增益设置错误" },
            { MyCamera.MV_ALG_E_DENOISE_NE_NOT_INIT, "噪声估计未初始化" },
            { MyCamera.MV_ALG_E_DENOISE_COLOR_MODE, "颜色空间模式错误" },
            { MyCamera.MV_ALG_E_DENOISE_ROI_NUM, "图像ROI个数错误" },
            { MyCamera.MV_ALG_E_DENOISE_ROI_ORI_PT, "图像ROI原点错误" },
            { MyCamera.MV_ALG_E_DENOISE_ROI_SIZE, "图像ROI大小错误" },
            { MyCamera.MV_ALG_E_DENOISE_GAIN_NOT_EXIST, "输入的相机增益不存在(增益个数已达上限)" },
            { MyCamera.MV_ALG_E_DENOISE_GAIN_BEYOND_RANGE, "输入的相机增益不在范围内" },
            { MyCamera.MV_ALG_E_DENOISE_NP_BUF_SIZE, "输入的噪声特性内存大小错误" }
            // 自定义
        };

        /// <summary>
        /// 属性键值<键, 类型>
        /// </summary>
        public static Dictionary<string, Type?> PropertyKey { get; set; } = new Dictionary<string, Type?>()
        {
            // Device Control 设备控制
            { "DeviceType", typeof(MyCamera.MVCC_ENUMVALUE) },                                      // 设备类型
            { "DeviceScanType", typeof(MyCamera.MVCC_ENUMVALUE) },                                  // 设备sensor的扫描方式,表明是线阵相机还是面阵相机
            { "DeviceVendorName", typeof(string) },                                                 // 设备的制造商名称
            { "DeviceModelName", typeof(string) },                                                  // 设备型号
            { "DeviceManufacturerInfo", typeof(string) },                                           // 设备的制造商信息
            { "DeviceVersion", typeof(string) },                                                    // 设备版本
            { "DeviceFirmwareVersion", typeof(string) },                                            // 固件版本
            { "DeviceSerialNumber", typeof(string) },                                               // 设备序列号
            { "DeviceID", typeof(string) },                                                         // 设备ID
            { "DeviceUserID", typeof(string) },                                                     // 用户自定义的名称
            { "DeviceUptime", typeof(MyCamera.MVCC_INTVALUE) },                                     // 设备运行时间(s)
            { "BoardDeviceType", typeof(MyCamera.MVCC_INTVALUE) },                                  // 设备类型
            { "DeviceConnectionSelector", typeof(MyCamera.MVCC_INTVALUE) },                         // 设备连接选择(Mbps)
            { "DeviceConnectionSpeed", typeof(MyCamera.MVCC_INTVALUE) },                            // 设备连接速度
            { "DeviceConnectionStatus", typeof(MyCamera.MVCC_ENUMVALUE) },                          // 设备连接状态
            { "DeviceLinkSelector", typeof(MyCamera.MVCC_INTVALUE) },                               // 设备连接选择
            { "DeviceLinkSpeed", typeof(MyCamera.MVCC_INTVALUE) },                                  // 设备连接速度(Mbps)
            { "DeviceLinkConnectionCount", typeof(MyCamera.MVCC_INTVALUE) },                        // 设备连接数量
            { "DeviceLinkHeartbeatMode", typeof(MyCamera.MVCC_ENUMVALUE) },                         // 是否需要心跳
            { "DeviceLinkHeartbeatTimeout", typeof(MyCamera.MVCC_INTVALUE) },                       // 心跳超时时间
            { "DeviceStreamChannelCount", typeof(MyCamera.MVCC_INTVALUE) },                         // 流通道数量
            { "DeviceStreamChannelSelector", typeof(MyCamera.MVCC_INTVALUE) },                      // 流通道选择
            { "DeviceStreamChannelType", typeof(MyCamera.MVCC_ENUMVALUE) },                         // 流通道类型
            { "DeviceStreamChannelLink", typeof(MyCamera.MVCC_INTVALUE) },                          // 流通道连接数量
            { "DeviceStreamChannelEndianness", typeof(MyCamera.MVCC_ENUMVALUE) },                   // 图像数据的字节序
            { "DeviceStreamChannelPacketSize", typeof(MyCamera.MVCC_INTVALUE) },                    // 接收端流数据的包大小
            { "DeviceEventChannelCount", typeof(MyCamera.MVCC_INTVALUE) },                          // 设备支持的
            { "DeviceCharacterSet", typeof(MyCamera.MVCC_ENUMVALUE) },                              // 设备寄存器中使用的字符集
            { "DeviceReset", null },                                                                // 重启设备
            { "FindMe", null },                                                                     // 发现当前设备
            { "DeviceMaxThroughput", typeof(MyCamera.MVCC_INTVALUE) },                              // 设备最大吞吐量(带宽Kbps)
            { "DevicePJNumber", typeof(string) },                                                   // 

            // Image Format Control 图像格式控制
            { "WidthMax", typeof(MyCamera.MVCC_INTVALUE) },                                         // 图像最大宽度,binning之后的数据
            { "HeightMax", typeof(MyCamera.MVCC_INTVALUE) },                                        // 图像最大高度,binning之后的数据
            { "RegionSelector", typeof(MyCamera.MVCC_ENUMVALUE) },                                  // 区域选择器
            { "RegionDestination", typeof(MyCamera.MVCC_ENUMVALUE) },                               // 区域码流
            { "Width", typeof(MyCamera.MVCC_INTVALUE) },                                            // 宽度
            { "Height", typeof(MyCamera.MVCC_INTVALUE) },                                           // 高度
            { "OffsetX", typeof(MyCamera.MVCC_INTVALUE) },                                          // 水平偏移
            { "OffsetY", typeof(MyCamera.MVCC_INTVALUE) },                                          // 垂直偏移
            { "ReverseX", typeof(bool) },                                                           // 是否需要水平翻转
            { "ReverseY", typeof(bool) },                                                           // 是否需要竖直翻转
            { "ReverseScanDirection", typeof(bool) },                                               // 转换扫描方向
            { "PixelFormat", typeof(MyCamera.MVCC_ENUMVALUE) },                                     // 图像像素格式，不同型号的相机，支持的像素格式有差异，以实际的为准
            { "PixelSize", typeof(MyCamera.MVCC_ENUMVALUE) },                                       // 一个像素包含的比特数
            { "ImageCompressionMode", typeof(MyCamera.MVCC_ENUMVALUE) },                            // 图像压缩模式
            { "ImageCompressionQuality", typeof(MyCamera.MVCC_INTVALUE) },                          // 图像压缩质量
            { "TestPatternGeneratorSelector", typeof(MyCamera.MVCC_ENUMVALUE) },                    // 测试图像生成器选择
            { "TestPattern", typeof(MyCamera.MVCC_ENUMVALUE) },                                     // 测试图像选择
            { "BinningSelector", typeof(MyCamera.MVCC_ENUMVALUE) },                                 // 像素合并选择
            { "BinningHorizontal", typeof(MyCamera.MVCC_ENUMVALUE) },                               // 水平像素合并
            { "BinningVertical", typeof(MyCamera.MVCC_ENUMVALUE) },                                 // 垂直像素合并
            { "DecimationHorizontal", typeof(MyCamera.MVCC_ENUMVALUE) },                            // 水平像素采样
            { "DecimationVertical", typeof(MyCamera.MVCC_ENUMVALUE) },                              // 垂直像素采样
            { "FrameSpecInfoSelector", typeof(MyCamera.MVCC_ENUMVALUE) },                           // 水印信息选择
            { "FrameSpecInfo", typeof(bool) },                                                      // 是否使能该水印信息

            // Acquisition Control 采集控制
            { "AcquisitionMode", typeof(MyCamera.MVCC_ENUMVALUE) },                                 // 采集模式，单帧、多帧、连续
            { "AcquisitionStart", null },                                                           // 开始取流
            { "AcquisitionStop", null },                                                            // 结束取流
            { "AcquisitionBurstFrameCount", typeof(MyCamera.MVCC_INTVALUE) },                       // 一次触发采集的帧数
            { "AcquisitionFrameRate", typeof(MyCamera.MVCC_FLOATVALUE) },                           // 采集帧率(fps),Trigger,Mode是off的时候该值生效
            { "AcquisitionFrameRateEnable", typeof(bool) },                                         // 设置的帧速率是否起效
            { "AcquisitionLineRate", typeof(MyCamera.MVCC_INTVALUE) },                              // 行频设置
            { "AcquisitionLineRateEnable", typeof(bool) },                                          // 行频控制使能
            { "ResultingLineRate", typeof(MyCamera.MVCC_INTVALUE) },                                // 实际行频
            { "ResultingFrameRate", typeof(MyCamera.MVCC_FLOATVALUE) },                             // 实际帧速率(Fps)
            { "TriggerSelector", typeof(MyCamera.MVCC_ENUMVALUE) },                                 // 触发事件选择
            { "TriggerMode", typeof(MyCamera.MVCC_ENUMVALUE) },                                     // 触发模式
            { "TriggerSoftware", null },                                                            // 执行一次软触发
            { "TriggerSource", typeof(MyCamera.MVCC_ENUMVALUE) },                                   // 触发源
            { "TriggerActivation", typeof(MyCamera.MVCC_ENUMVALUE) },                               // 触发极性(上升沿、下降沿、高电平、低电平等)
            { "TriggerDelay", typeof(MyCamera.MVCC_FLOATVALUE) },                                   // 触发延时
            { "TriggerCacheEnable", typeof(bool) },                                                 // 是否使能触发缓存
            { "SensorShutterMode", typeof(MyCamera.MVCC_ENUMVALUE) },                               // 设置传感器曝光模式
            { "ExposureMode", typeof(MyCamera.MVCC_ENUMVALUE) },                                    // 曝光模式选择
            { "ExposureTime", typeof(MyCamera.MVCC_FLOATVALUE) },                                   // 曝光时间
            { "ExposureAuto", typeof(MyCamera.MVCC_ENUMVALUE) },                                    // 自动曝光
            { "AutoExposureTimeLowerLimit", typeof(MyCamera.MVCC_INTVALUE) },                       // 自动曝光下限
            { "AutoExposureTimeUpperLimit", typeof(MyCamera.MVCC_INTVALUE) },                       // 自动曝光上限
            { "GainShutPrior", typeof(MyCamera.MVCC_ENUMVALUE) },                                   // 设置增益和曝光的优先级
            { "FrameTimeoutEnable", typeof(bool) },                                                 // 帧超时使能
            { "FrameTimeoutTime", typeof(MyCamera.MVCC_INTVALUE) },                                 // 帧超时时间
            { "HDREnable", typeof(bool) },                                                          // 是否使能宽动态
            { "HDRSelector", typeof(MyCamera.MVCC_INTVALUE) },                                      // HDR选择器
            { "HDRShuter", typeof(MyCamera.MVCC_INTVALUE) },                                        // HDR曝光值
            { "HDRGain", typeof(MyCamera.MVCC_FLOATVALUE) },                                        // HDR增益值

            // Analog Control 模拟控制
            { "Gain", typeof(MyCamera.MVCC_FLOATVALUE) },                                           // 增益值
            { "GainAuto", typeof(MyCamera.MVCC_ENUMVALUE) },                                        // 自动增益
            { "AutoGainLowerLimit", typeof(MyCamera.MVCC_FLOATVALUE) },                             // 自动增益下限
            { "AutoGainUpperLimit", typeof(MyCamera.MVCC_FLOATVALUE) },                             // 自动增益上限
            { "ADCGainEnable", typeof(bool) },                                                      // ADC,增益使能
            { "DigitalShift", typeof(MyCamera.MVCC_FLOATVALUE) },                                   // 数字偏移调节
            { "DigitalShiftEnable", typeof(bool) },                                                 // 数字偏移使能
            { "Brightness", typeof(MyCamera.MVCC_INTVALUE) },                                       // 亮度
            { "BlackLevel", typeof(MyCamera.MVCC_INTVALUE) },                                       // 黑电平调节
            { "BlackLevelEnable", typeof(bool) },                                                   // 黑电平调节使能
            { "BlackLevelAuto", typeof(MyCamera.MVCC_ENUMVALUE) },                                  // 黑电平调节方式
            { "BalanceWhiteAuto", typeof(MyCamera.MVCC_ENUMVALUE) },                                // 自动白平衡
            { "BalanceRatioSelector", typeof(MyCamera.MVCC_ENUMVALUE) },                            // 白平衡比例选择
            { "BalanceRatio", typeof(MyCamera.MVCC_INTVALUE) },                                     // 白平衡值
            { "Gamma", typeof(MyCamera.MVCC_FLOATVALUE) },                                          // 伽马调节
            { "GammaSelector", typeof(MyCamera.MVCC_ENUMVALUE) },                                   // Gamma选择
            { "GammaEnable", typeof(bool) },                                                        // Gamma使能
            { "Sharpness", typeof(MyCamera.MVCC_INTVALUE) },                                        // 图像锐度
            { "SharpnessEnable", typeof(bool) },                                                    // 启用/禁用锐度调节
            { "SharpnessAuto", typeof(MyCamera.MVCC_ENUMVALUE) },                                   // 锐度自动调节类型
            { "Hue", typeof(MyCamera.MVCC_INTVALUE) },                                              // 色度值调节
            { "HueEnable", typeof(bool) },                                                          // 色度使能
            { "HueAuto", typeof(MyCamera.MVCC_ENUMVALUE) },                                         // 灰度自动调节类型
            { "Saturation", typeof(MyCamera.MVCC_INTVALUE) },                                       // 饱和度值调节
            { "SaturationEnable", typeof(bool) },                                                   // 饱和度使能
            { "SaturationAuto", typeof(MyCamera.MVCC_ENUMVALUE) },                                  // 饱和度自动调节类型
            { "DigitalNoiseReductionMode", typeof(MyCamera.MVCC_ENUMVALUE) },                       // 数字降噪等级选择
            { "NoiseReduction", typeof(MyCamera.MVCC_INTVALUE) },                                   // 降噪值
            { "AirspaceNoiseReduction", typeof(MyCamera.MVCC_INTVALUE) },                           // 空域降噪
            { "TemporalNoiseReduction", typeof(MyCamera.MVCC_INTVALUE) },                           // 时域降噪
            { "AutoFunctionAOISelector", typeof(MyCamera.MVCC_ENUMVALUE) },                         // 自动AOI选择
            { "AutoFunctionAOIWidth", typeof(MyCamera.MVCC_INTVALUE) },                             // 自动AOI宽
            { "AutoFunctionAOIHeight", typeof(MyCamera.MVCC_INTVALUE) },                            // 自动AOI高
            { "AutoFunctionAOIOffsetX", typeof(MyCamera.MVCC_INTVALUE) },                           // 自动AOI水平方向偏移
            { "AutoFunctionAOIOffsetY", typeof(MyCamera.MVCC_INTVALUE) },                           // 自动AOI竖直方向偏移
            { "AutoFunctionAOIUsageIntensity", typeof(bool) },                                      // 根据AOI区域自动曝光
            { "AutoFunctionAOIUsageWhiteBalance", typeof(bool) },                                   // 根据AOI区域自动白平衡

            // LUT Control 显示查找表控制
            { "LUTSelector", typeof(MyCamera.MVCC_ENUMVALUE) },                                     // 亮度、R\G\B
            { "LUTEnable", typeof(bool) },                                                          // 使能
            { "LUTIndex", typeof(MyCamera.MVCC_INTVALUE) },                                         // 索引号
            { "LUTValue", typeof(MyCamera.MVCC_INTVALUE) },                                         // 值

            // Digital IO Control 数字IO控制
            { "LineSelector", typeof(MyCamera.MVCC_ENUMVALUE) },                                    // I/O选择
            { "LineMode", typeof(MyCamera.MVCC_ENUMVALUE) },                                        // I/O模式
            { "LineInverter", typeof(bool) },                                                       // I/O电平转换
            { "LineTermination", typeof(bool) },                                                    // I/O单端差分选择
            { "LineStatus", typeof(bool) },                                                         // I/O,状态
            { "LineStatusAll", typeof(MyCamera.MVCC_INTVALUE) },                                    // 所有I/O状态
            { "LineSource", typeof(MyCamera.MVCC_ENUMVALUE) },                                      // 输出的事件源
            { "StrobeEnable", typeof(bool) },                                                       // 
            { "LineDebouncerTime", typeof(MyCamera.MVCC_INTVALUE) },                                // I/O去抖时间
            { "StrobeLineDuration", typeof(MyCamera.MVCC_INTVALUE) },                               // 输出电平持续时间，单位us
            { "StrobeLineDelay", typeof(MyCamera.MVCC_INTVALUE) },                                  // 输出延时，单位us
            { "StrobeLinePreDelay", typeof(MyCamera.MVCC_INTVALUE) },                               // 预延时，单位us

            // Action Control


            // Counter And Timer Control 计数器和定时器控制
            { "CounterSelector", typeof(MyCamera.MVCC_ENUMVALUE) },                                 // 计数器选择
            { "CounterEventSource", typeof(MyCamera.MVCC_ENUMVALUE) },                              // 计数器事件源
            { "CounterResetSource", typeof(MyCamera.MVCC_ENUMVALUE) },                              // 计数器复位源
            { "CounterReset", null },                                                               // 计数器复位
            { "CounterValue", typeof(MyCamera.MVCC_INTVALUE) },                                     // 计数器值
            { "CounterCurrentValue", typeof(MyCamera.MVCC_INTVALUE) },                              // 计数器当前值

            // File Access Control


            // Event Control


            // Chunk Data Control


            // Transport Layer Control
            { "PayloadSize",typeof(MyCamera.MVCC_INTVALUE) },                                       // 一帧数据的大小
            { "GevVersionMajor",typeof(MyCamera.MVCC_INTVALUE) },                                   // GEV主版本号
            { "GevVersionMinor",typeof(MyCamera.MVCC_INTVALUE) },                                   // GEV子版本号
            { "GevDeviceModeIsBigEndian",typeof(bool) },                                            // 大端
            { "GevDeviceModeCharacterSet",typeof(MyCamera.MVCC_ENUMVALUE) },                        // 字符集
            { "GevInterfaceSelector",typeof(MyCamera.MVCC_INTVALUE) },                              // GEV接口数
            { "GevMACAddress",typeof(MyCamera.MVCC_INTVALUE) },                                     // MAC地址
            { "GevSupportedOptionSelector",typeof(MyCamera.MVCC_ENUMVALUE) },                       // 相机可以支持的功能选项
            { "GevSupportedOption",typeof(bool) },                                                  // 相机是否支持Selector,选择的功能
            { "GevCurrentIPConfigurationLLA",typeof(bool) },                                        // IP是否为LLA
            { "GevCurrentIPConfigurationDHC",typeof(bool) },                                        // IP是否为DHCP
            { "GevCurrentIPConfigurationPersistentI",typeof(bool) },                                // IP是否为静态IP
            { "GevPAUSEFrameReception",typeof(bool) },                                              // 控制PAUSE帧是否开启
            { "GevCurrentIPAddress",typeof(MyCamera.MVCC_INTVALUE) },                               // IP地址
            { "GevCurrentSubnetMask",typeof(MyCamera.MVCC_INTVALUE) },                              // 子网掩码
            { "GevCurrentDefaultGateway",typeof(MyCamera.MVCC_INTVALUE) },                          // 默认网关
            { "GevFirstURL",typeof(string) },                                                       // XML第一选择路径
            { "GevSecondURL",typeof(string) },                                                      // XML第二选择路径
            { "GevNumberOfInterfaces",typeof(MyCamera.MVCC_INTVALUE) },                             // GEV接口数
            { "GevPersistentIPAddress",typeof(MyCamera.MVCC_INTVALUE) },                            // 静态IP地址
            { "GevPersistentSubnetMask",typeof(MyCamera.MVCC_INTVALUE) },                           // 静态子网掩码
            { "GevPersistentDefaultGateway",typeof(MyCamera.MVCC_INTVALUE) },                       // 静态默认网关
            { "GevLinkSpeed",typeof(MyCamera.MVCC_INTVALUE) },                                      // 网络速率
            { "GevMessageChannelCount",typeof(MyCamera.MVCC_INTVALUE) },                            // 消息通道数
            { "GevStreamChannelCount",typeof(MyCamera.MVCC_INTVALUE) },                             // 流通道
            { "GevHeartbeatTimeout",typeof(MyCamera.MVCC_INTVALUE) },                               // 心跳超时时间
            { "GevGVCPHeartbeatDisable",typeof(bool) },                                             // 关闭心跳
            { "GevTimestampTickFrequency",typeof(MyCamera.MVCC_INTVALUE) },                         // 时间戳频率
            { "GevTimestampControlLatch",null },                                                    // 获取时间戳
            { "GevTimestampControlReset",null },                                                    // 复位时间戳
            { "GevTimestampControlLatchReset",null },                                               // 复位时间戳同时获取时间戳
            { "GevTimestampValue",typeof(MyCamera.MVCC_INTVALUE) },                                 // 时间戳值
            { "GevCCP",typeof(MyCamera.MVCC_ENUMVALUE) },                                           // App端的控制权限
            { "GevStreamChannelSelector",typeof(MyCamera.MVCC_INTVALUE) },                          // 流通道选择
            { "GevSCPInterfaceIndex",typeof(MyCamera.MVCC_INTVALUE) },                              // GEV接口索引
            { "GevSCPHostPort",typeof(MyCamera.MVCC_INTVALUE) },                                    // 主机端口
            { "GevSCPDirection",typeof(MyCamera.MVCC_INTVALUE) },                                   // 表明流通道方向
            { "GevSCPSFireTestPacket",typeof(bool) },                                               // Fire,Test,Packet使能
            { "GevSCPSDoNotFragment",typeof(bool) },                                                // Fire,Test,Packet使能
            { "GevSCPSBigEndian",typeof(bool) },                                                    // 流数据大小端
            { "PacketUnorderSupport",typeof(bool) },                                                // 是否支持GVSP包乱序发送
            { "GevSCPSPacketSize",typeof(MyCamera.MVCC_INTVALUE) },                                 // 网络包大小
            { "GevSCPD",typeof(MyCamera.MVCC_INTVALUE) },                                           // 发包延时
            { "GevSCDA",typeof(MyCamera.MVCC_INTVALUE) },                                           // 流数据的目的地址
            { "GevSCSP",typeof(MyCamera.MVCC_INTVALUE) },                                           // 流数据的源端口
            { "TLParamsLocked",typeof(MyCamera.MVCC_INTVALUE) },                                    // 取流时为1

            // User Set Control
        };

        /// <summary>
        /// MVS SDK版本
        /// </summary>
        public static string? HIK_MVS_Version
            => Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\HIK_MVS", "DisplayVersion", null) as string;

        /// <summary>
        /// 获取属性值
        /// </summary>
        /// <param name="device">设备</param>
        /// <param name="key">键</param>
        /// <param name="code">错误码</param>
        /// <returns>属性值</returns>
        public static object? GetValue(this DeviceInfo device, string key, out int code)
        {
            code = -1;
            object? value = null;

            if (!device.IsVirtualDevice)
            {
                // 判断键值是否存在
                if (PropertyKey.TryGetValue(key, out Type? type))
                {
                    if (type == typeof(MyCamera.MVCC_INTVALUE))
                    {
                        MyCamera.MVCC_INTVALUE intValue = new MyCamera.MVCC_INTVALUE();
                        code = device.Camera.MV_CC_GetIntValue_NET(key, ref intValue);
                        value = intValue.nCurValue;
                    }
                    else if (type == typeof(MyCamera.MVCC_FLOATVALUE))
                    {
                        MyCamera.MVCC_FLOATVALUE floatValue = new MyCamera.MVCC_FLOATVALUE();
                        code = device.Camera.MV_CC_GetFloatValue_NET(key, ref floatValue);
                        value = floatValue.fCurValue;
                    }
                    else if (type == typeof(MyCamera.MVCC_ENUMVALUE))
                    {
                        MyCamera.MVCC_ENUMVALUE enumValue = new MyCamera.MVCC_ENUMVALUE();
                        code = device.Camera.MV_CC_GetEnumValue_NET(key, ref enumValue);
                        value = enumValue.nCurValue;
                    }
                    else if (type == typeof(MyCamera.MVCC_STRINGVALUE))
                    {
                        MyCamera.MVCC_STRINGVALUE strValue = new MyCamera.MVCC_STRINGVALUE();
                        code = device.Camera.MV_CC_GetStringValue_NET(key, ref strValue);
                        value = strValue.chCurValue;
                    }
                    else if (type == typeof(bool))
                    {
                        bool boolValue = false;
                        code = device.Camera.MV_CC_GetBoolValue_NET(key, ref boolValue);
                        value = boolValue;
                    }
                }
            }
            // 虚拟设备
            else
            {
                // 判断键值是否存在
                if (PropertyKey.TryGetValue(key, out Type? type))
                {
                    if (device.VirtualProperty.TryGetValue(key, out object? obj))
                    {
                        if (type == typeof(MyCamera.MVCC_INTVALUE))
                        {
                            value = uint.Parse($"{obj ?? 0u}");
                            code = 0;
                        }
                        else if (type == typeof(MyCamera.MVCC_FLOATVALUE))
                        {
                            value = float.Parse($"{obj ?? 0f}");
                            code = 0;
                        }
                        else if (type == typeof(MyCamera.MVCC_ENUMVALUE))
                        {
                            value = uint.Parse($"{obj ?? 0u}");
                            code = 0;
                        }
                        else if (type == typeof(MyCamera.MVCC_STRINGVALUE))
                        {
                            value = $"{obj}";
                            code = 0;
                        }
                        else if (type == typeof(bool))
                        {
                            value = bool.Parse($"{obj ?? "false"}");
                            code = 0;
                        }
                        else if (type == null)
                        {
                            code = 0;
                            value = obj;
                        }
                    }
                }
            }

            return value;
        }

        /// <summary>
        /// 设定属性值
        /// </summary>
        /// <param name="device">设备</param>
        /// <param name="key">键</param>
        /// <param name="value">属性值</param>
        /// <returns>错误码</returns>
        public static int SetValue(this DeviceInfo device, string key, object value)
        {
            int result = 0;

            if (!device.IsVirtualDevice)
            {
                // 判断键值是否存在
                if (PropertyKey.TryGetValue(key, out Type? type))
                {
                    if (type == typeof(MyCamera.MVCC_INTVALUE))
                    {
                        result = device.Camera.MV_CC_SetIntValue_NET(key, uint.Parse($"{value}"));
                    }
                    else if (type == typeof(MyCamera.MVCC_FLOATVALUE))
                    {
                        result = device.Camera.MV_CC_SetFloatValue_NET(key, float.Parse($"{value}"));
                    }
                    else if (type == typeof(MyCamera.MVCC_ENUMVALUE))
                    {
                        result = device.Camera.MV_CC_SetEnumValue_NET(key, uint.Parse($"{value}"));
                    }
                    else if (type == typeof(MyCamera.MVCC_STRINGVALUE))
                    {
                        result = device.Camera.MV_CC_SetStringValue_NET(key, $"{value}");
                    }
                    else if (type == typeof(bool))
                    {
                        result = device.Camera.MV_CC_SetBoolValue_NET(key, bool.Parse($"{value}"));
                    }
                }
                else
                {
                    result = MyCamera.MV_E_GC_GENERIC;
                }
            }
            // 虚拟设备
            else
            {
                // 判断键值是否存在
                if (PropertyKey.TryGetValue(key, out Type? type))
                {
                    try
                    {
                        if (type == typeof(MyCamera.MVCC_INTVALUE))
                        {
                            device.VirtualProperty[key] = (uint)value;
                            result = 0;
                        }
                        else if (type == typeof(MyCamera.MVCC_FLOATVALUE))
                        {
                            device.VirtualProperty[key] = (float)value;
                            result = 0;
                        }
                        else if (type == typeof(MyCamera.MVCC_ENUMVALUE))
                        {
                            device.VirtualProperty[key] = (uint)value;
                            result = 0;
                        }
                        else if (type == typeof(MyCamera.MVCC_STRINGVALUE))
                        {
                            device.VirtualProperty[key] = $"{value}";
                            result = 0;
                        }
                        else if (type == typeof(bool))
                        {
                            device.VirtualProperty[key] = (bool)value;
                            result = 0;
                        }
                        else if (type == null)
                        {
                            device.VirtualProperty[key] = value;
                            result = 0;
                        }
                    }
                    catch
                    {
                        result = MyCamera.MV_E_GC_GENERIC;
                    }
                }
                else
                {
                    result = MyCamera.MV_E_GC_GENERIC;
                }
            }
            
            return result;
        }

        /// <summary>
        /// 绘制图像
        /// </summary>
        /// <param name="handle">控件</param>
        /// <param name="image">图像</param>
        /// <param name="length">长度</param>
        /// <param name="isJoinImage">是否关联图像属性</param>
        /// <param name="sizeMode">关联图像属性时有效</param>
        public static void DrawImage(IntPtr handle, System.Drawing.Image image, int? width = null, int? height = null, bool isJoinImage = false, uint sizeMode = 1u)
            => MvHelperPlus.Unities.DrawImage(handle, image, width, height, isJoinImage, sizeMode);
    }
}
