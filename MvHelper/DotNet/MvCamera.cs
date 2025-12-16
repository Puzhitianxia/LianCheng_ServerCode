using MvCamCtrl.NET;
using System.Collections.Concurrent;

namespace MvHelper
{
    public class MvCamera
    {
        /// <summary>
        /// 设备<指针, 信息>
        /// </summary>
        public ConcurrentDictionary<IntPtr, DeviceInfo> Devices { get; set; } = new ConcurrentDictionary<IntPtr, DeviceInfo>();

        /// <summary>
        /// 虚拟设备<标识, 信息>
        /// </summary>
        public Dictionary<string, DeviceInfo> VirtualDevices { get; set; } = new Dictionary<string, DeviceInfo>();

        /// <summary>
        /// 自动处理
        /// </summary>
        public Dictionary<string, List<string>> Automations { get; set; } = new Dictionary<string, List<string>>();

        /// <summary>
        /// 设备类型
        /// </summary>
        public uint LayerType { get; set; } = MyCamera.MV_GIGE_DEVICE;   // | MyCamera.MV_USB_DEVICE | MyCamera.MV_CAMERALINK_DEVICE | MyCamera.MV_1394_DEVICE

        /// <summary>
        /// 设备列表变更事件
        /// </summary>
        public delegate void DeviceChanged();

        /// <summary>
        /// 创建设备列表
        /// </summary>
        /// <param name="callback">回调</param>
        /// <returns>设备数</returns>
        /// <exception cref="Exception">异常</exception>
        public virtual async Task<uint> CreateDeviceListAsync(DeviceChanged? callback)
        {
            List<DeviceInfo> changed = new List<DeviceInfo>();
            MyCamera.MV_CC_DEVICE_INFO_LIST deviceInfoList = new MyCamera.MV_CC_DEVICE_INFO_LIST();
            
            // 枚举设备
            int code = 0;

            await Task.Run(() =>
            {
                code = Common.HIK_MVS_Version != null ? MyCamera.MV_CC_EnumDevices_NET(LayerType, ref deviceInfoList) : 0;   // LayerType指定的多少会影响效率
            });

            if (code != MyCamera.MV_OK)
            {
                throw new Exception($"枚举设备失败");
            }

            foreach (nint item in Devices.Keys)
            {
                // 判断断连设备
                if (!deviceInfoList.pDeviceInfo!.Contains(item))
                {
                    if (!Devices[item].IsOpened)
                    {
                        changed.Add(Devices[item]);
                    }
                }
            }

            if (changed.Any())
            {
                // 删除断连设备
                foreach (DeviceInfo device in changed)
                {
                    // 从设备表中移除旧设备
                    Devices.TryRemove(device.Device, out _);
                }
            }

            for (int i = 0; i < deviceInfoList.nDeviceNum; i++)
            {
                if (!Devices.ContainsKey(deviceInfoList.pDeviceInfo![i]))
                {
                    DeviceInfo info = new DeviceInfo(deviceInfoList.pDeviceInfo[i]);
                    KeyValuePair<nint, DeviceInfo> device = Devices.FirstOrDefault(
                        x => x.Value.UserDefinedName == info.UserDefinedName && x.Value.ModelName == info.ModelName && x.Value.SerialNumber == info.SerialNumber);

                    // 从设备表中更新设备
                    if (device.Key > 0)
                    {
                        info.IsOpened = device.Value.IsOpened;
                        info.IsGrabing = device.Value.IsGrabing;
                        info.IsRecording = device.Value.IsRecording;

                        _ = Devices.TryRemove(device.Key, out _);
                    }

                    _ = Devices.TryAdd(info.Device, info);
                    changed.Add(info);
                }
            }

            if (changed.Any())
            {
                callback?.Invoke();
            }

            return deviceInfoList.nDeviceNum;
        }

        /// <summary>
        /// 创建设备
        /// </summary>
        /// <param name="identity">标识</param>
        /// <param name="device">设备</param>
        /// <returns>错误码</returns>
        public virtual int CreateDevice(string identity, out DeviceInfo? device)
        {
            device = null;
            MyCamera.MV_CC_DEVICE_INFO_LIST deviceInfoList = new MyCamera.MV_CC_DEVICE_INFO_LIST();
            int code = MyCamera.MV_CC_EnumDevices_NET(LayerType, ref deviceInfoList);   // LayerType指定的多少会影响效率

            if (code == MyCamera.MV_OK)
            {
                for (int i = 0; i < deviceInfoList.nDeviceNum; i++)
                {
                    DeviceInfo info = new DeviceInfo(deviceInfoList.pDeviceInfo[i]);
                    if ($"{info.IP}" == identity || $"{(string.IsNullOrEmpty(info.UserDefinedName) ? info.ModelName : info.UserDefinedName)} ({info.SerialNumber})" == identity)
                    {
                        device = info;

                        info.CreateDevice();
                        break;
                    }
                }
            }

            return code;
        }

        /// <summary>
        /// 启动设备
        /// </summary>
        /// <param name="identity">标识</param>
        /// <param name="accessMode">访问权限</param>
        /// <param name="switchoverKey">切换访问权限时的密钥</param>
        /// <returns>错误码</returns>
        public virtual int StartDevice(string identity, out DeviceInfo? device, uint accessMode = 3u, ushort switchoverKey = 0)
        {
            device = Devices.Values.FirstOrDefault(
                x => $"{x.IP}" == identity || $"{(string.IsNullOrEmpty(x.UserDefinedName) ? x.ModelName : x.UserDefinedName)} ({x.SerialNumber})" == identity);
            return device != null ? device.StartDevice(accessMode, switchoverKey) : MyCamera.MV_E_INVALID_ADDRESS;
        }

        /// <summary>
        /// 设备数量
        /// </summary>
        /// <param name="type">设备类型</param>
        /// <returns>设备数</returns>
        public virtual int DeviceCount(int type)
            => (type > 0 ? Devices.Values : VirtualDevices.Values).Count(d => d.Type == type);

        /// <summary>
        /// 连接设备数量
        /// </summary>
        /// <param name="type">设备类型</param>
        /// <returns>连接设备数</returns>
        public virtual int DeviceConnectedCount(int type)
            => (type > 0 ? Devices.Values : VirtualDevices.Values).Count(d => d.Type == type && d.IsOpened && d.IsDeviceConnected);

        /// <summary>
        /// 错误码消息
        /// </summary>
        /// <param name="code">错误码</param>
        /// <returns>错误消息</returns>
        public string CodeToMessage(int code)
            => Common.ErrorMessage.TryGetValue(code, out string? message) ? message : "未知错误";
    }
}
