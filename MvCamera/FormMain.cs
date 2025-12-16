using MvHelper;
using System.Text;

namespace HikVisionCamera
{
    public partial class FormMain : Form
    {
        /// <summary>
        /// 设备
        /// </summary>
        public MvCamera Camera { get; set; } = new MvCamera();

        /// <summary>
        /// 设备
        /// </summary>
        private Dictionary<DeviceInfo, FormDevice> Devices { get; set; } = new Dictionary<DeviceInfo, FormDevice>();

        /// <summary>
        /// 虚拟设备
        /// </summary>
        private List<VirtualDeviceInfo>? VirtualDevice { get; set; }

        /// <summary>
        /// 显示属性表格
        /// </summary>
        private PropertyLayout? propertyLayout { get; set; }

        /// <summary>
        /// 自动处理
        /// </summary>
        private List<Automation>? automation { get; set; }

        /// <summary>
        /// 构造函数
        /// </summary>
        public FormMain()
        {
            InitializeComponent();

            if (Common.HIK_MVS_Version != null)
            {
                Text += $" (MVS SDK: {Common.HIK_MVS_Version})";
            }
        }

        /// <summary>
        /// 窗体加载事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void FormMain_Load(object sender, EventArgs e)
        {
            // 初始化设备参数项目
            propertyLayout = Unities.ReadJson<PropertyLayout>(Unities.LayoutPath);
            if (propertyLayout != null &&
                propertyLayout.Property != null && propertyLayout.Property.Any() &&
                propertyLayout.Layout != null && propertyLayout.Layout.Any())
            {
                ;
            }
            else
            {
                ShowErrorMessage($"配置文件有误: {Unities.LayoutPath}");
                Close();
            }

            // 自动处理
            automation = Unities.ReadJson<List<Automation>>(Unities.AutomationPath);

            // 添加设备时需同步添加MvCamera.LayerType，LayerType多少会影响效率
            // GigE根路径
            TreeNode gigeNode = new TreeNode();
            gigeNode.ToolTipText = "GigE";
            gigeNode.Tag = 1;   // MV_GIGE_DEVICE
            treeLeft.Nodes.Add(gigeNode);

            //// USB根路径
            //TreeNode usbNode = new TreeNode();
            //usbNode.ToolTipText = "USB";
            //usbNode.Tag = 4;   // MV_USB_DEVICE
            //treeLeft.Nodes.Add(usbNode);

            //// Camera Link根路径
            //TreeNode clNode = new TreeNode();
            //clNode.ToolTipText = "Camera Link";
            //clNode.Tag = 4;   // MV_CAMERALINK_DEVICE
            //treeLeft.Nodes.Add(clNode);

            //// GenTL
            //TreeNode tlNode = new TreeNode();
            //tlNode.ToolTipText = "GenTL";
            //tlNode.Tag = 2;   // MV_1394_DEVICE
            //treeLeft.Nodes.Add(tlNode);

            // 虚拟设备
            VirtualDevice = Unities.ReadJson<List<VirtualDeviceInfo>>(Unities.VirtualDevicePath);
            if (VirtualDevice != null && VirtualDevice.Any())
            {
                // VirtualCamera
                TreeNode virtualNode = new TreeNode();
                virtualNode.ToolTipText = "Virtual";
                virtualNode.Tag = 0;
                treeLeft.Nodes.Add(virtualNode);

                foreach (VirtualDeviceInfo item in VirtualDevice)
                {
                    if (!string.IsNullOrEmpty(item.UserDefinedName))
                    {
                        DeviceInfo info = new DeviceInfo()
                        {
                            UserDefinedName = item.UserDefinedName,
                            IsVirtualDevice = true,
                            VirtualImagePath = item.ImagePath,
                            VirtualProperty = item.Property ?? new System.Collections.Concurrent.ConcurrentDictionary<string, object>()
                        };

                        Camera.VirtualDevices.Add(item.UserDefinedName, info);

                        TreeNode node = new TreeNode()
                        {
                            Text = item.UserDefinedName,
                            ToolTipText = item.UserDefinedName,
                            Tag = info
                        };
                        // 追加节点
                        virtualNode.Nodes.Add(node);
                    }
                }
                virtualNode.ExpandAll();
            }

            // 创建设备列表
            _ = Camera.CreateDeviceListAsync(DeviceChanged);
            // 展开节点
            treeLeft.ExpandAll();
            // 设置设备数量
            SetDevieCount();

            timerDeviceList.Start();
        }

        /// <summary>
        /// 窗体关闭事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void FormMain_FormClosed(object sender, FormClosedEventArgs e)
        {
            foreach (DeviceInfo info in Camera.Devices.Values)
            {
                // 关闭设备
                info.CloseDevice();
                info.DestroyDevice();
            }
        }

        /// <summary>
        /// 查找设备
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void tsmiFindDevice_Click(object sender, EventArgs e)
        {
            // 创建设备列表
            _ = Camera.CreateDeviceListAsync(DeviceChanged);
        }

        /// <summary>
        /// 打开设备点击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void tsmiOpenDevice_Click(object sender, EventArgs e)
        {
            TreeNode node = treeLeft.SelectedNode;

            if (node != null && node.Tag is DeviceInfo info)
            {
                if (!info.IsOpened || !info.IsDeviceConnected)
                {
                    if (OpenDevice(info))
                    {
                        node.ForeColor = Color.Red;

                        // 打开设备
                        tsmiOpenDevice.Enabled = false;
                        // 关闭设备
                        tsmiCloseDevice.Enabled = !tsmiOpenDevice.Enabled;
                    }
                }
            }
        }

        /// <summary>
        /// 关闭设备点击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void tsmiCloseDevice_Click(object sender, EventArgs e)
        {
            TreeNode node = treeLeft.SelectedNode;

            if (node != null && node.Tag is DeviceInfo info)
            {
                // 判断是否连接
                if (info.IsOpened && info.IsDeviceConnected)
                {
                    CloseDevice(info);
                    node.ForeColor = Color.Black;

                    // 打开设备
                    tsmiOpenDevice.Enabled = true;
                    // 关闭设备
                    tsmiCloseDevice.Enabled = !tsmiOpenDevice.Enabled;
                }
            }
        }

        /// <summary>
        /// 内容选定后事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void treeLeft_AfterSelect(object sender, TreeViewEventArgs e)
        {
            // 移除设备页面
            splFill.Panel2.Controls.Clear();

            if (e.Node != null && e.Node.Tag is DeviceInfo info)
            {
                // 设备名称
                txtUserDefinedName.Text = info.UserDefinedName;
                // 物理地址
                txtMac.Text = info.Mac;
                // IP地址
                txtIP.Text = $"{info.IP}";
                // 子网掩码
                txtSubnetMask.Text = $"{info.SubnetMask}";
                // 网关
                txtGateWay.Text = $"{info.GateWay}";
                // 厂商
                txtManufacturerName.Text = info.ManufacturerName;
                // 型号
                txtModelName.Text = info.ModelName;
                // 序列号
                txtSerialNumber.Text = info.SerialNumber;
                // 设备版本
                txtDeviceVersion.Text = info.DeviceVersion;

                // 显示设备信息
                pnlDeviceInfo.Visible = true;

                if (info.IsOpened)
                {            
                    // 加载设备页面
                    splFill.Panel2.Controls.Add(Devices[info].Controller);
                }

                // 打开设备
                tsmiOpenDevice.Enabled = !info.IsOpened;
                // 关闭设备
                tsmiCloseDevice.Enabled = !tsmiOpenDevice.Enabled;
            }
            else
            {
                // 隐藏设备信息
                pnlDeviceInfo.Visible = false;
                // 打开设备
                tsmiOpenDevice.Enabled = false;
                // 关闭设备
                tsmiCloseDevice.Enabled = false;
            }
        }

        /// <summary>
        /// 设备双击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void treeLeft_NodeMouseDoubleClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            if (e.Node != null && e.Node.Tag is DeviceInfo info)
            {
                // 判断是否连接
                if (info.IsOpened && info.IsDeviceConnected)
                {
                    CloseDevice(info);
                    e.Node.ForeColor = Color.Black;
                }
                else if (OpenDevice(info))
                {
                    e.Node.ForeColor = Color.Red;
                }
            }
        }

        /// <summary>
        /// 刷新设备参数
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void timerDeviceList_Tick(object sender, EventArgs e)
        {
            timerDeviceList.Stop();

            // 创建设备列表
            _ = Camera.CreateDeviceListAsync(DeviceChanged);

            // 判断设备是否可达
            if (treeLeft.Nodes.Count > 0)
            {
                foreach (TreeNode root in treeLeft.Nodes)
                {
                    foreach (TreeNode node in root.Nodes)
                    {
                        if (node.Tag is DeviceInfo info && !info.IsOpened)
                        {
                            node.ForeColor = info.IsDeviceAccessible || info.IsVirtualDevice ? Color.Black : Color.Gray;
                        }
                    }
                }
            }

            timerDeviceList.Start();
        }

        /// <summary>
        /// 打开设备
        /// </summary>
        /// <param name="device">设备</param>
        /// <param name="isShowMessage">是否显示异常消息</param>
        private bool OpenDevice(DeviceInfo device, bool isShowMessage = true)
        {
            bool result = false;

            // 启动设备
            int code = device.StartDevice();

            if (code == 0)
            {
                // 绑定异常回调函数
                device.CallBackException = CallBackException;

                // 加载设备页面
                FormDevice form = new FormDevice(Camera, device, propertyLayout!);
                Devices.Add(device, form);
                splFill.Panel2.Controls.Add(form.Controller);
                result = true;
            }
            else if (isShowMessage)
            {
                ShowErrorMessage(code);
            }

            // 重置设备数量
            SetDevieCount();

            return result;
        }

        /// <summary>
        /// 关闭设备
        /// </summary>
        /// <param name="device">设备</param>
        private void CloseDevice(DeviceInfo device)
        {
            // 关闭设备
            int code = device.CloseDevice();

            if (code == 0)
            {
                // 销毁设备
                _ = device.DestroyDevice();
                Devices[device].Close();
                _ = Devices.Remove(device);
                splFill.Panel2.Controls.Clear();
            }
            else
            {
                ShowErrorMessage(code);
            }

            // 重置设备数量
            SetDevieCount();
        }

        /// <summary>
        /// 设备列表变更事件
        /// </summary>
        private void DeviceChanged()
        {
            // 追加设备
            List<IntPtr> devices = new List<IntPtr>();

            if (treeLeft.Nodes.Count > 0)
            {
                foreach (TreeNode root in treeLeft.Nodes)
                {
                    if ($"{root.Tag}" == "0") continue;

                    // 删除设备(CallBackException中关闭设备)
                    List<TreeNode> removeDevice = new List<TreeNode>();

                    foreach (TreeNode node in root.Nodes)
                    {
                        if (node.Tag is DeviceInfo camera)
                        {
                            if (Camera.Devices.ContainsKey(camera.Device))
                            {
                                devices.Add(camera.Device);
                            }
                            else
                            {
                                KeyValuePair<nint, DeviceInfo> device = Camera.Devices.FirstOrDefault(x => x.Value.UserDefinedName == camera.UserDefinedName && x.Value.ModelName == camera.ModelName && x.Value.SerialNumber == camera.SerialNumber);

                                if (device.Key > 0)
                                {
                                    // 更新设备
                                    node.Tag = device.Value;
                                    devices.Add(device.Key);
                                }
                                else
                                {
                                    // 删除设备
                                    removeDevice.Add(node);
                                }
                            }
                        }
                        else
                        {
                            removeDevice.Add(node);
                        }
                    }

                    foreach (TreeNode node in removeDevice)
                    {
                        root.Nodes.Remove(node);
                    }

                    StringBuilder error = new StringBuilder();
                    int count = root.GetNodeCount(false);
                    
                    foreach (DeviceInfo info in Camera.Devices.Values.Where(d => d.Type == (int)root.Tag))
                    {
                        // 发现新设备
                        if (!devices.Contains(info.Device))
                        {
                            TreeNode node = new TreeNode()
                            {
                                Text = $"{(string.IsNullOrEmpty(info.UserDefinedName) ? info.ModelName : info.UserDefinedName)} ({info.SerialNumber})",
                                ToolTipText = $"{info.IP}",
                                Tag = info,
                            };
                            // 追加节点
                            root.Nodes.Add(node);

                            // 设备是否可达
                            if (info.IsDeviceAccessible)
                            {
                                // 判断自动处理设备有无
                                if (Unities.IsAutomationEnable && automation != null && automation.Any())
                                {
                                    // 查找有效设备
                                    Automation? item = automation.FirstOrDefault(x => x.Enabled &&
                                        (!string.IsNullOrEmpty(x.IpAddress) ? info.IP?.ToString() == x.IpAddress :
                                         !string.IsNullOrEmpty(x.UserDefinedName) ? x.UserDefinedName == info.UserDefinedName :
                                            x.ModelName == info.ModelName && x.SerialNumber == info.SerialNumber));

                                    // 判断自动处理设定有无
                                    if (item != null && item.Settings != null && item.Settings.Any())
                                    {
                                        // 未连接的场合自动连接
                                        if (!info.IsOpened || !info.IsDeviceConnected)
                                        {
                                            if (OpenDevice(info, false))
                                            {
                                                node.ForeColor = Color.Red;

                                                foreach (string cmd in item.Settings)
                                                {
                                                    string[] split = cmd.Split(':');

                                                    // 更新值
                                                    if (split.Length > 1)
                                                    {
                                                        object? value = info.GetValue(split[0], out int code);
                                                        if (code == 0 && $"{value}" != split[1])
                                                        {
                                                            code = info.SetValue(split[0], split[1]);
                                                            if (code != 0)
                                                            {
                                                                error.AppendLine($"{node.Text} {Camera.CodeToMessage(code)}");
                                                            }
                                                        }
                                                    }
                                                    // 命令
                                                    else
                                                    {
                                                        int code;
                                                        if (cmd.Equals("StartGrabbing", StringComparison.OrdinalIgnoreCase))
                                                        {
                                                            code = Devices[info].Grabbing();
                                                            if (code != 0)
                                                            {
                                                                error.AppendLine($"{node.Text} {Camera.CodeToMessage(code)}");
                                                            }
                                                        }
                                                        else
                                                        {
                                                            code = info.SetCommandValue(cmd);
                                                        }

                                                        if (code != 0)
                                                        {
                                                            error.AppendLine($"{node.Text} {Camera.CodeToMessage(code)}");
                                                        }
                                                    }
                                                }
                                            }
                                            else
                                            {
                                                error.AppendLine($"{node.Text} 启动失败");
                                            }
                                        }
                                    }
                                }
                            }
                            else
                            {
                                // 设备不可达
                                node.ForeColor = Color.Gray;
                            }
                        }
                    }

                    if (count == 0)
                    {
                        // 展开节点
                        root.ExpandAll();
                    }

                    if (error.Length > 0)
                    {
                        ShowErrorMessage($"自动处理有误\r\n{error.ToString()}");
                    }
                }
            }

            // 设置设备数量
            SetDevieCount();
        }

        /// <summary>
        /// 设置设备数量
        /// </summary>
        /// <returns></returns>
        private void SetDevieCount()
        {
            // 遍历根节点
            foreach (TreeNode node in treeLeft.Nodes)
            {
                node.Text = $"{node.ToolTipText} ({Camera.DeviceConnectedCount((int)node.Tag)} / {Camera.DeviceCount((int)node.Tag)})";
            }
        }

        /// <summary>
        /// 异常回调函数
        /// </summary>
        /// <param name="code">错误码</param>
        /// <param name="device">设备信息</param>
        private void CallBackException(uint code, DeviceInfo device)
        {
            // 关闭设备
            _ = device.CloseDevice();
            Devices[device].Close();
            _ = Devices.Remove(device);

            BeginInvoke(() =>
            {
                // 创建设备列表
                _ = Camera.CreateDeviceListAsync(DeviceChanged);
            });

        }

        /// <summary>
        /// 显示错误信息
        /// </summary>
        /// <param name="code">错误码</param>
        private void ShowErrorMessage(int code) => MessageBox.Show($"{Camera.CodeToMessage(code)}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);

        /// <summary>
        /// 显示错误信息
        /// </summary>
        /// <param name="message">错误信息</param>
        private void ShowErrorMessage(string message) => MessageBox.Show(message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
