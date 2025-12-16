using MvHelper;
using System.Text;

namespace HikVisionCamera
{
    /// <summary>
    /// 设备采集
    /// </summary>
    public partial class FormDevice : Form
    {
        /// <summary>
        /// 容器
        /// </summary>
        public SplitContainer Controller => splitContainer;

        /// <summary>
        /// 设备
        /// </summary>
        public MvCamera Camera { get; set; }
        public DeviceInfo Device { get; set; }

        /// <summary>
        /// 属性
        /// </summary>
        private PropertyLayout propertyLayout { get; set; }

        /// <summary>
        /// 提示信息
        /// </summary>
        private string? tooltips { get; set; }

        /// <summary>
        /// 图像缩放
        /// </summary>
        private FormZoom FormZoom { get; set; } = new FormZoom();

        /// <summary>
        /// 构造函数
        /// </summary>
        public FormDevice(MvCamera camera, DeviceInfo device, PropertyLayout property)
        {
            InitializeComponent();

            // 设置控件双缓冲
            dgvProperty.SetDoubleBuffered(true);
            picCaramera.SetDoubleBuffered(true);

            // 设备
            Camera = camera;
            Device = device;

            // 初始化显示属性表格
            propertyLayout = property;

            for (int i = 0; i < propertyLayout.Layout!.Count; i++)
            {
                ShowLayout item = propertyLayout.Layout[i];

                if (i == 0)
                {
                    tabPage0.Name = $"tabPage{i}";
                    tabPage0.Text = item.Name;
                    tabPage0.ToolTipText = item.ToolTipText;
                    tabPage0.Controls.Add(dgvProperty);
                    dgvProperty.Dock = DockStyle.Fill;
                }
                else
                {
                    tabRight.Controls.Add(new TabPage()
                    {
                        Name = $"tabPage{i}",
                        Text = item.Name,
                        ToolTipText = item.ToolTipText
                    });
                }
            }
            // 获取参数
            _ = GetParameterAsync(device);

            dgvProperty.Visible = true;
            // 采集准备
            pnlFill.Visible = true;
            lblFrameInfo.Text = string.Empty;

            // 绑定采集回调函数
            Device.CallBackGrabbing = CallBackGrabbing;

            timerParameter.Start();
        }

        /// <summary>
        /// 窗体关闭事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void FormDevice_FormClosing(object sender, FormClosingEventArgs e)
        {
            // 禁止刷新设备参数
            timerParameter.Enabled = false;
            // 禁止自动触发
            timerTriggerAuto.Enabled = false;
        }

        /// <summary>
        /// 属性选项卡变更事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private async void tabRight_SelectedAsync(object sender, TabControlEventArgs e)
        {
            if (e.TabPage != null)
            {
                await GetParameterAsync(Device, false);
                e.TabPage.Controls.Add(dgvProperty);
            }
        }

        /// <summary>
        /// 属性单元格单击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void dgvProperty_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (dgvProperty.CurrentCell is DataGridViewComboBoxCell combbox && !dgvProperty.CurrentCell.ReadOnly)
            {
                // 开始编辑状态
                dgvProperty.BeginEdit(false);

                // 获取编辑控件
                DataGridViewComboBoxEditingControl? comboBoxEditingControl = dgvProperty.EditingControl as DataGridViewComboBoxEditingControl;

                if (comboBoxEditingControl != null)
                {
                    // 显示下拉列表
                    comboBoxEditingControl.DroppedDown = true;
                }
            }
        }

        /// <summary>
        /// 属性单元格内容单击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void dgvProperty_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            int code = 0;
            string key = $"{dgvProperty.Rows[e.RowIndex].Cells["colKey"].Value}";

            // 软触发
            if (key == "TriggerSoftware")
            {
                // 非自动触发
                if (!timerTriggerAuto.Enabled)
                {
                    code = Device.SetCommandValue(key);
                }
            }
            // 恢复至最大画幅
            else if (key == "ResetMaxRegion")
            {
                Dictionary<string, ShowProperty> deviceProperty = propertyLayout.Property!;

                // 获取最大宽度
                uint widthMax = 3072;
                if (deviceProperty.TryGetValue("WidthMax", out ShowProperty? maxWidth))
                {
                    widthMax = (uint)(maxWidth.Value ?? widthMax);
                }
                else
                {
                    object? value = Device.GetValue(key, out code);
                    if (code == 0)
                    {
                        widthMax = (uint)(value ?? 0u);
                    }
                }

                // 获取宽度
                uint width = 3072;
                if (deviceProperty.TryGetValue("Width", out ShowProperty? Width))
                {
                    width = (uint)(Width.Value ?? 0u);
                }
                else
                {
                    object? value = Device.GetValue(key, out code);
                    if (code == 0)
                    {
                        width = (uint)(value ?? 0u);
                    }
                }

                // 获取最大高度
                uint heightMax = 2048;
                if (deviceProperty.TryGetValue("HeightMax", out ShowProperty? maxHeight))
                {
                    heightMax = (uint)(maxHeight.Value ?? heightMax);
                }
                else
                {
                    object? value = Device.GetValue(key, out code);
                    if (code == 0)
                    {
                        heightMax = (uint)(value ?? 0u);
                    }
                }

                // 获取高度
                uint height = 2048;
                if (deviceProperty.TryGetValue("Height", out ShowProperty? Height))
                {
                    height = (uint)(Height.Value ?? 0u);
                }
                else
                {
                    object? value = Device.GetValue(key, out code);
                    if (code == 0)
                    {
                        height = (uint)(value ?? 0u);
                    }
                }

                // 设定最大宽度
                if (width != widthMax)
                {
                    code = Device.SetValue("Width", widthMax);
                }
                // 设定最大高度
                if (height != heightMax && code == 0)
                {
                    code = Device.SetValue("Height", heightMax);
                }
            }

            if (code != 0)
            {
                ShowErrorMessage(code);
            }
        }

        /// <summary>
        /// 属性单元格状态事件
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void dgvProperty_CurrentCellDirtyStateChanged(object? sender, EventArgs e)
        {
            if (dgvProperty.IsCurrentCellDirty)
            {
                if (dgvProperty.CurrentCell is not DataGridViewTextBoxCell)
                {
                    // 提交编辑
                    dgvProperty.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
            }
        }

        /// <summary>
        /// 属性单元格值变更事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void dgvProperty_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (dgvProperty.CurrentCell != null && !dgvProperty.CurrentCell.ReadOnly && dgvProperty.CurrentCell is not DataGridViewButtonCell)
            {
                int code = 0;
                object value = dgvProperty.CurrentCell.Value;
                object refresh = dgvProperty.CurrentRow.Cells["colRefresh"].Value;
                string key = $"{dgvProperty.CurrentRow.Cells["colKey"].Value}";

                // 触发模式
                if (key == "TriggerMode")
                {
                    if ($"{value}" == "0")
                    {
                        timerTriggerAuto.Enabled = false;
                    }

                    // 更新设备值
                    code = Device.SetValue(key, value);
                }
                // 自动触发使能
                else if (key == "TriggerAutoEnable")
                {
                    if (value is bool isTriggerAutoEnable)
                    {
                        timerTriggerAuto.Enabled = isTriggerAutoEnable;
                    }
                }
                // 自动触发时间 (ms)
                else if (key == "TriggerAutoTime")
                {
                    if (int.TryParse($"{value}", out int interval))
                    {
                        timerTriggerAuto.Interval = interval;
                    }
                }
                // 宽度
                else if (key == "Width")
                {
                    // 更新设备值(步进值: 4)
                    value = uint.Parse($"{value}") / 4 * 4;
                    code = Device.SetValue(key, value);
                }
                // 高度
                else if (key == "Height")
                {
                    // 更新设备值(步进值: 2)
                    value = uint.Parse($"{value}") / 2 * 2;
                    code = Device.SetValue(key, value);
                }
                else if ($"{value}" != $"{refresh}")
                {
                    // 更新设备值
                    code = Device.SetValue(key, value);
                }

                if (code == 0)
                {
                    dgvProperty.CurrentRow.Cells["colRefresh"].Value = value;
                }
                else
                {
                    // 结束编辑
                    dgvProperty.EndEdit();

                    // 显示错误信息
                    ShowErrorMessage(code);
                }
            }
        }

        /// <summary>
        /// 采集按钮点击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void tsbGrabbing_Click(object sender, EventArgs e)
        {
            // 判断是否连接
            if (Device.IsOpened && Device.IsDeviceConnected)
            {
                int code = Grabbing();

                if (code != 0)
                {
                    ShowErrorMessage(code);
                }
            }
            else
            {
                ShowErrorMessage("设备断开连接");
            }
        }

        /// <summary>
        /// 采集开始/结束
        /// </summary>
        /// <returns>错误码</returns>
        public int Grabbing()
        {
            int code = 0;

            // 判断是否连接
            if (Device.IsOpened && Device.IsDeviceConnected)
            {
                // 绑定显示控件句柄
                Device.DisplayHandle = picCaramera.Handle;
                // 开始采集 or 停止采集
                bool isStart = tsbStartGrabbing.Visible;
                code = isStart ? Device.StartGrabbing() : Device.StopGrabbing();

                if (code == 0)
                {
                    // 采集按钮切换
                    tsbStartGrabbing.Visible = tsbStopGrabbing.Visible;
                    tsbStopGrabbing.Visible = !tsbStopGrabbing.Visible;

                    // 抓拍是否可用
                    tsbCapture.Enabled = Device.IsGrabing && tsmiCapture.Enabled && Device.FrameInfo != null;
                    // 录像 or 自动抓拍 是否可用
                    tsbRecording.Enabled = Device.IsGrabing && Device.FrameInfo != null;
                }

                if (!isStart && tsbRecording.Text == "停止录像")
                {
                    // 停止录像
                    _ = StopRecord();

                    tsbRecording.Text = "开始录像";
                    tsbRecording.ToolTipText = tsbRecording.ToolTipText;
                    tsbRecording.Image = Properties.Resources.video;
                    tsbRecording.Tag = null;

                    tsmiRecording.Text = tsmiRecording.Text;
                    tsmiRecording.ToolTipText = tsmiRecording.Text;
                    tsmiRecording.Image = tsbRecording.Image;

                    // 显示帧信息
                    tooltips = null;
                    ShowFrameInfo();
                }
                else if (!isStart && tsbRecording.Text == "停止抓拍图像")
                {
                    tsbRecording.Tag = false;

                    tsmiCapture.Text = "自动抓拍图像";
                    tsmiCapture.ToolTipText = tsmiCapture.Text;
                    tsmiCapture.Image = Properties.Resources.capture;

                    tsbRecording.Text = tsmiCapture.Text;
                    tsbRecording.ToolTipText = tsmiCapture.ToolTipText;
                    tsbRecording.Image = tsmiCapture.Image;

                    // 显示帧信息
                    tooltips = null;
                    ShowFrameInfo();
                }
            }

            return code;
        }

        /// <summary>
        /// 抓拍图像按钮点击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void tsbCapture_Click(object sender, EventArgs e)
        {
            // 抓拍图像
            int code = SaveCapture();

            if (code == 0)
            {
                string path = Path.Combine(Unities.Cwd, Unities.CapturePath);

                DialogResult result = MessageBox.Show(
                    $"抓拍图像保存到路径:{Environment.NewLine}{path}{Environment.NewLine}是否打开保存路径",
                    "确认",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    _ = System.Diagnostics.Process.Start("explorer.exe", path);
                }
            }
            else
            {
                ShowErrorMessage(code);
            }
        }

        /// <summary>
        /// 开始录像/自动抓拍图像 点击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void tsbRecording_ButtonClick(object sender, EventArgs e)
        {
            if (tsbRecording.Text == "开始录像")
            {
                int code = StartRecord();
                if (code == 0)
                {
                    tsbRecording.Text = "停止录像";
                    tsbRecording.ToolTipText = tsbRecording.ToolTipText;
                    tsbRecording.Image = Properties.Resources.stop_video;
                    tsbRecording.Tag = DateTime.Now;
                    tooltips = "00:00:00";

                    tsmiRecording.Text = tsmiRecording.Text;
                    tsmiRecording.ToolTipText = tsmiRecording.Text;
                    tsmiRecording.Image = tsbRecording.Image;

                    // 显示帧信息
                    ShowFrameInfo();
                }
                else
                {
                    ShowErrorMessage(code);
                }
            }
            else if (tsbRecording.Text == "停止录像")
            {
                int code = StopRecord();
                if (code != 0)
                {
                    ShowErrorMessage(code);
                }

                tsbRecording.Text = "开始录像";
                tsbRecording.ToolTipText = tsbRecording.ToolTipText;
                tsbRecording.Image = Properties.Resources.video;
                tsbRecording.Tag = null;

                tsmiRecording.Text = tsmiRecording.Text;
                tsmiRecording.ToolTipText = tsmiRecording.Text;
                tsmiRecording.Image = tsbRecording.Image;

                // 显示帧信息
                ShowFrameInfo();
            }
            else if (tsmiCapture.Text == "自动抓拍图像")
            {
                tsbRecording.Tag = true;
            }
            else if (tsmiCapture.Text == "停止抓拍图像")
            {
                tsbRecording.Tag = false;

                tsmiCapture.Text = "自动抓拍图像";
                tsmiCapture.ToolTipText = tsmiCapture.Text;
                tsmiCapture.Image = Properties.Resources.capture;

                tsbRecording.Text = tsmiCapture.Text;
                tsbRecording.ToolTipText = tsmiCapture.ToolTipText;
                tsbRecording.Image = tsmiCapture.Image;
            }
        }

        /// <summary>
        /// 开始录像点击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void tsmiRecording_Click(object sender, EventArgs e)
        {
            // 更新图标
            tsbRecording.Image = tsmiRecording.Image;
            tsbRecording.Text = tsmiRecording.Text;
            tsbRecording.ToolTipText = tsmiRecording.ToolTipText;
            tsmiCapture.Visible = true;
            tsmiRecording.Visible = false;
        }

        /// <summary>
        /// 自动抓拍图像点击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void tsmiCapture_Click(object sender, EventArgs e)
        {
            // 更新图标
            tsbRecording.Image = tsmiCapture.Image;
            tsbRecording.Text = tsmiCapture.Text;
            tsbRecording.ToolTipText = tsmiCapture.ToolTipText;
            tsmiRecording.Visible = true;
            tsmiCapture.Visible = false;
        }

        /// <summary>
        /// 图像控件鼠标双击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void picCaramera_DoubleClick(object sender, EventArgs e)
        {
            FormZoom.Show();
            FormZoom.Device = Device;
        }

        /// <summary>
        /// 刷新设备参数
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private async void timerParameter_Tick(object sender, EventArgs e)
        {
            timerParameter.Stop();

            // 刷新设备参数
            await GetParameterAsync(Device, true);

            timerParameter.Start();
        }

        /// <summary>
        /// 自动触发
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void timerTriggerAuto_Tick(object sender, EventArgs e)
        {
            if (tsbStartGrabbing.Visible) return;

            timerTriggerAuto.Stop();

            int code = Device.SetCommandValue("TriggerSoftware");

            if (code != 0)
            {

            }

            timerTriggerAuto.Start();
        }

        /// <summary>
        /// 抓拍图像
        /// </summary>
        /// <returns>错误码</returns>
        private int SaveCapture()
        {
            string dir = Path.Combine(Unities.CapturePath, $"{(string.IsNullOrEmpty(Device.UserDefinedName) ? $"{Device.ModelName} ({Device.SerialNumber})" : Device.UserDefinedName)}");
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");

            // 判断路径是否存在
            if (!Directory.Exists(dir))
            {
                _ = Directory.CreateDirectory(dir);
            }

            return Device.SaveImage(Path.Combine(dir, $"{Device.FrameInfo!.Width}x{Device.FrameInfo.Height}_{timestamp}"));
        }

        /// <summary>
        /// 开始录像
        /// </summary>
        /// <returns>错误码</returns>
        private int StartRecord()
        {
            string dir = Path.Combine(Unities.RecordPath, $"{(string.IsNullOrEmpty(Device.UserDefinedName) ? $"{Device.ModelName} ({Device.SerialNumber})" : Device.UserDefinedName)}");
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");

            // 判断路径是否存在
            if (!Directory.Exists(dir))
            {
                _ = Directory.CreateDirectory(dir);
            }
            return Device.StartRecord(Path.Combine(dir, $"{Device.FrameInfo!.Width}x{Device.FrameInfo.Height}_{timestamp}"));
        }

        /// <summary>
        /// 停止录像
        /// </summary>
        /// <returns>错误码</returns>
        private int StopRecord() => Device.StopRecord();

        /// <summary>
        /// 获取设备参数
        /// </summary>
        /// <param name="device">设备</param>
        /// <param name="isRefreshOnly">是否只刷新</param>
        private async Task GetParameterAsync(DeviceInfo device, bool isRefreshOnly = false)
        {
            Dictionary<string, ShowProperty> deviceProperty = propertyLayout.Property!;

            // 获取设备参数
            await Parallel.ForEachAsync(deviceProperty.Keys, async (key, _) =>
            //foreach (string key in deviceProperty.Keys)
            {
                if (!string.IsNullOrEmpty(deviceProperty[key].Name))
                {
                    await Task.Run(() =>
                    {
                        deviceProperty[key].Value = device.GetValue(key, out int code);
                        deviceProperty[key].IsVisible = code == 0;
                    });
                }
            });

            if (!isRefreshOnly)
            {
                // 初始化
                dgvProperty.Rows.Clear();
            }

            List<string> keys = propertyLayout!.Layout![tabRight.SelectedIndex].Property!;


            int index = -1;
            DataGridViewRow row;

            foreach (string key in keys)
            {
                ShowProperty property = deviceProperty[key];

                if (!isRefreshOnly)
                {
                    index = dgvProperty.Rows.Add();
                    row = dgvProperty.Rows[index];
                    row.Cells["colKey"].Value = key;
                    row.Cells["colName"].Value = property.Alias;
                    //row.Cells["colName"].Style.ForeColor = SystemColors.Highlight;
                    row.Visible = property.IsVisible;
                    row.Cells["colRefresh"].Value = property.Value;

                    if ($"{property.Controller}".Equals("Splitter", StringComparison.OrdinalIgnoreCase))
                    {
                        row.ReadOnly = true;
                        row.DefaultCellStyle.ForeColor = SystemColors.HighlightText;
                        row.DefaultCellStyle.BackColor = SystemColors.Highlight;
                    }
                    else if ($"{property.Controller}".StartsWith("Button", StringComparison.OrdinalIgnoreCase))
                    {
                        DataGridViewButtonCell cell = new DataGridViewButtonCell();
                        cell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                        cell.Value = string.IsNullOrEmpty($"{property.Note}") ? $"执行" : property.Note;
                        row.Cells["colValue"] = cell;
                        row.DefaultCellStyle.SelectionForeColor = SystemColors.ControlText;
                        row.DefaultCellStyle.SelectionBackColor = SystemColors.Window;
                    }
                    else if ($"{property.Controller}".Equals("ComboBox", StringComparison.OrdinalIgnoreCase))
                    {
                        DataGridViewComboBoxCell cell = new DataGridViewComboBoxCell();
                        cell.Value = property.Value;
                        row.Cells["colValue"] = cell;
                        row.DefaultCellStyle.SelectionForeColor = SystemColors.ControlText;
                        row.DefaultCellStyle.SelectionBackColor = SystemColors.Window;
                    }
                    else if ($"{property.Controller}".Equals("CheckBox", StringComparison.OrdinalIgnoreCase))
                    {
                        DataGridViewCheckBoxCell cell = new DataGridViewCheckBoxCell();
                        cell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                        cell.Value = false;
                        row.Cells["colValue"] = cell;
                        row.DefaultCellStyle.SelectionForeColor = SystemColors.ControlText;
                        row.DefaultCellStyle.SelectionBackColor = SystemColors.Window;
                    }
                    else if (property.Value != null)
                    {
                        if (property.Value is bool boolValue)
                        {
                            DataGridViewCheckBoxCell cell = new DataGridViewCheckBoxCell();
                            cell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                            cell.Value = boolValue;
                            row.Cells["colValue"] = cell;
                        }
                        else
                        {
                            row.Cells["colValue"].Value = property.Value;
                        }

                        row.DefaultCellStyle.SelectionForeColor = SystemColors.ControlText;
                        row.DefaultCellStyle.SelectionBackColor = SystemColors.Window;
                    }

                    // 只读
                    if (property.IsReadonly || device.AccessMode == 7u)
                    {
                        row.Cells["colValue"].ReadOnly = true;
                        row.Cells["colValue"].Style.BackColor = SystemColors.ControlDark;
                    }
                    // 分隔
                    else if ($"{property.Controller}".Equals("Splitter", StringComparison.OrdinalIgnoreCase))
                    {
                        row.Cells["colValue"].ReadOnly = true;
                    }

                    // 鼠标悬停
                    if (!string.IsNullOrEmpty($"{property.Note}"))
                    {
                        row.Cells["colValue"].ToolTipText = $"{property.Note}";
                    }
                }
                else
                {
                    row = dgvProperty.Rows[++index];

                    if (property.Value != null)
                    {
                        if (!$"{property.Controller}".StartsWith("Button", StringComparison.OrdinalIgnoreCase))
                        {
                            row.Cells["colValue"].Value = property.Value;
                            row.Cells["colRefresh"].Value = property.Value;
                        }

                        row.Visible = property.IsVisible;
                    }
                }

                // 自动曝光
                if (key == "ExposureAuto")
                {
                    if (dgvProperty.Rows[index].Cells["colValue"] is DataGridViewComboBoxCell cell)
                    {
                        if (cell.Items.Count == 0)
                        {
                            cell.DataSource = new List<ItemData>
                            {
                                new ItemData() { Name = "Off", Display = "关闭", Value = 0u },
                                new ItemData() { Name = "Once", Display = "一次", Value = 1u },
                                new ItemData() { Name = "Continuous", Display = "连续", Value = 2u }
                            };
                            cell.DisplayMember = "Display";
                            cell.ValueMember = "Value";
                        }
                    }
                }
                // 自动增益
                else if (key == "GainAuto")
                {
                    if (dgvProperty.Rows[index].Cells["colValue"] is DataGridViewComboBoxCell cell)
                    {
                        if (cell.Items.Count == 0)
                        {
                            cell.DataSource = new List<ItemData>
                            {
                                new ItemData() { Name = "Off", Display = "关闭", Value = 0u },
                                new ItemData() { Name = "Once", Display = "一次", Value = 1u },
                                new ItemData() { Name = "Continuous", Display = "连续", Value = 2u }
                            };
                            cell.DisplayMember = "Display";
                            cell.ValueMember = "Value";
                        }
                    }

                }
                // 伽马校正选择器
                else if (key == "GammaSelector")
                {
                    if (dgvProperty.Rows[index].Cells["colValue"] is DataGridViewComboBoxCell cell)
                    {
                        if (cell.Items.Count == 0)
                        {
                            cell.DataSource = new List<ItemData>
                            {
                                new ItemData() { Name = "User", Display = "用户", Value = 1u },
                                new ItemData() { Name = "sRGB", Display = "sRGB", Value = 2u }
                            };
                            cell.DisplayMember = "Display";
                            cell.ValueMember = "Value";
                        }
                    }
                }
                // 亮度
                else if (key == "Brightness")
                {
                    // 自动曝光 or 自动增益 != 关闭
                    dgvProperty.Rows[index].Visible = ((uint)(deviceProperty["ExposureAuto"].Value ?? 0u) != 0u || (uint)(deviceProperty["GainAuto"].Value ?? 0u) != 0u);
                }
                // 黑电平调节
                else if (key == "BlackLevel")
                {
                    // 黑电平调节使能亮度 = True
                    dgvProperty.Rows[index].ReadOnly = !(bool)(deviceProperty["BlackLevelEnable"].Value ?? false);
                }
                // 触发器选择器
                else if (key == "TriggerSelector")
                {
                    if (dgvProperty.Rows[index].Cells["colValue"] is DataGridViewComboBoxCell cell)
                    {
                        if (cell.Items.Count == 0)
                        {
                            cell.DataSource = new List<ItemData>
                            {
                                new ItemData() { Name = "FrameBurstStart", Display = "帧突发开始", Value = 6u }
                            };
                            cell.DisplayMember = "Display";
                            cell.ValueMember = "Value";
                        }
                    }
                }
                // 触发模式
                else if (key == "TriggerMode")
                {
                    if (dgvProperty.Rows[index].Cells["colValue"] is DataGridViewComboBoxCell cell)
                    {
                        if (cell.Items.Count == 0)
                        {
                            cell.DataSource = new List<ItemData>
                            {
                                new ItemData() { Name = "Off", Display = "关闭", Value = 0u },
                                new ItemData() { Name = "On", Display = "打开", Value = 1u }
                            };
                            cell.DisplayMember = "Display";
                            cell.ValueMember = "Value";

                            if (property.Value != null)
                            {
                                property.Value = uint.Parse(property.Value.ToString()!);
                                cell.Value = property.Value;
                                row.Cells["colRefresh"].Value = property.Value;
                            }
                        }
                    }
                }
                // 自动触发时间 (ms)
                else if (key == "TriggerAutoTime")
                {
                    // 触发模式 = 打开
                    dgvProperty.Rows[index].Visible = !(property.IsReadonly || device.AccessMode == 7u) &&
                        (uint)(deviceProperty["TriggerMode"].Value ?? 0) == 1u && (uint)(deviceProperty["TriggerSource"].Value ?? 0) == 7u;

                    dgvProperty.Rows[index].Cells["colValue"].Value = timerTriggerAuto.Interval;
                }
                // 自动触发使能
                else if (key == "TriggerAutoEnable")
                {
                    // 触发模式 = 打开
                    dgvProperty.Rows[index].Visible = !(property.IsReadonly || device.AccessMode == 7u) &&
                        (uint)(deviceProperty["TriggerMode"].Value ?? 0) == 1u && (uint)(deviceProperty["TriggerSource"].Value ?? 0) == 7u;

                    dgvProperty.Rows[index].Cells["colValue"].Value = timerTriggerAuto.Enabled;
                }
                // 软触发
                else if (key == "TriggerSoftware")
                {
                    // 触发模式 = 打开
                    dgvProperty.Rows[index].Visible = !(property.IsReadonly || device.AccessMode == 7u) &&
                        (uint)(deviceProperty["TriggerMode"].Value ?? 0) == 1u && (uint)(deviceProperty["TriggerSource"].Value ?? 0) == 7u;
                }
                // 触发源
                else if (key == "TriggerSource")
                {
                    if (dgvProperty.Rows[index].Cells["colValue"] is DataGridViewComboBoxCell cell)
                    {
                        if (cell.Items.Count == 0)
                        {
                            cell.DataSource = new List<ItemData>
                            {
                                new ItemData() { Name = "Software", Display = "软触发", Value = 7u },
                                new ItemData() { Name = "Line0", Display = "线路0", Value = 0u },
                                new ItemData() { Name = "Line2", Display = "线路2", Value = 2u },
                                new ItemData() { Name = "Counter0", Display = "计数器0", Value = 4u },
                                new ItemData() { Name = "Action1", Display = "动作1", Value = 9u },
                                new ItemData() { Name = "Anyway", Display = "多路", Value = 13u }
                            };
                            cell.DisplayMember = "Display";
                            cell.ValueMember = "Value";

                            if (property.Value != null)
                            {
                                property.Value = uint.Parse(property.Value.ToString()!);
                                cell.Value = property.Value;
                                row.Cells["colRefresh"].Value = property.Value;
                            }
                        }
                    }
                }
                // 触发极性
                else if (key == "TriggerActivation")
                {
                    // 判断触发源
                    uint source = (uint)(deviceProperty["TriggerSource"].Value ?? 0);
                    bool isVisible = source is not 7u or 9u;
                    dgvProperty.Rows[index].Visible = isVisible;

                    if (isVisible && dgvProperty.Rows[index].Cells["colValue"] is DataGridViewComboBoxCell cell)
                    {
                        List<ItemData> list = source is 0u or 2u ? new List<ItemData>()
                        {
                            new ItemData() { Name = "RisingEdge", Display = "上升沿", Value = 0u },
                            new ItemData() { Name = "FallingEdge", Display = "下降沿", Value = 1u },
                            new ItemData() { Name = "LevelHigh", Display = "高电平", Value = 2u },
                            new ItemData() { Name = "LevelLow", Display = "低电平", Value = 3u }
                        } : new List<ItemData>()
                        {
                            new ItemData() { Name = "RisingEdge", Display = "上升沿", Value = 0u },
                            new ItemData() { Name = "FallingEdge", Display = "下降沿", Value = 1u }
                        };

                        if (cell.Items.Count != list.Count)
                        {
                            cell.DataSource = list;
                            cell.DisplayMember = "Display";
                            cell.ValueMember = "Value";

                            if (property.Value != null)
                            {
                                property.Value = uint.Parse(property.Value.ToString()!);
                                cell.Value = property.Value;
                                row.Cells["colRefresh"].Value = property.Value;
                            }
                        }
                    }
                }
                // 区域选择器
                else if (key == "RegionSelector")
                {
                    if (dgvProperty.Rows[index].Cells["colValue"] is DataGridViewComboBoxCell cell)
                    {
                        if (cell.Items.Count == 0)
                        {
                            cell.DataSource = new List<ItemData>
                            {
                                new ItemData() { Name = "Region0", Display = "区域0", Value = 0u }
                            };
                            cell.DisplayMember = "Display";
                            cell.ValueMember = "Value";

                            if (property.Value != null)
                            {
                                property.Value = uint.Parse(property.Value.ToString()!);
                                cell.Value = property.Value;
                                row.Cells["colRefresh"].Value = property.Value;
                            }
                        }
                    }
                }
                // 图像像素格式
                else if (key == "PixelFormat")
                {
                    if (dgvProperty.Rows[index].Cells["colValue"] is DataGridViewComboBoxCell cell)
                    {
                        if (cell.Items.Count == 0)
                        {
                            cell.DataSource = new List<ItemData>
                            {
                                new ItemData() { Name = "Mono8", Display = "Mono 8", Value = 0x01080001u },
                                new ItemData() { Name = "Mono10", Display = "Mono 10", Value = 0x01100003u },
                                new ItemData() { Name = "Mono10Packed", Display = "Mono 10 Packed", Value = 0x010C0004u },
                                new ItemData() { Name = "Mono12", Display = "Mono 12", Value = 0x01100005u },
                                new ItemData() { Name = "Mono12Packed", Display = "Mono 12 Packed", Value = 0x010C0006u }
                            };
                            cell.DisplayMember = "Display";
                            cell.ValueMember = "Value";

                            if (property.Value != null)
                            {
                                property.Value = uint.Parse(property.Value.ToString()!);
                                cell.Value = property.Value;
                                row.Cells["colRefresh"].Value = property.Value;
                            }
                        }
                    }
                }
                // 宽度
                else if (key == "Width")
                {
                    DataGridViewCell cell = row.Cells["colValue"];

                    if (!string.IsNullOrEmpty(cell.ToolTipText))
                    {
                        if (deviceProperty.TryGetValue("WidthMax", out ShowProperty? maxWidth))
                        {
                            cell.ToolTipText = cell.ToolTipText.Replace("max", $"{maxWidth.Value}", StringComparison.OrdinalIgnoreCase);
                        }
                        else
                        {
                            object? value = device.GetValue(key, out int code);
                            if (code == 0)
                            {
                                cell.ToolTipText = cell.ToolTipText.Replace("max", $"{value}", StringComparison.OrdinalIgnoreCase);
                            }
                            else
                            {
                                cell.ToolTipText = null;
                            }
                        }
                    }
                }
                // 高度
                else if (key == "Height")
                {
                    DataGridViewCell cell = dgvProperty.Rows[index].Cells["colValue"];

                    if (!string.IsNullOrEmpty(cell.ToolTipText))
                    {
                        if (deviceProperty.TryGetValue("HeightMax", out ShowProperty? maxHeight))
                        {
                            cell.ToolTipText = cell.ToolTipText.Replace("max", $"{maxHeight.Value}", StringComparison.OrdinalIgnoreCase);
                        }
                        else
                        {
                            object? value = device.GetValue(key, out int code);
                            if (code == 0)
                            {
                                cell.ToolTipText = cell.ToolTipText.Replace("max", $"{value}", StringComparison.OrdinalIgnoreCase);
                            }
                            else
                            {
                                cell.ToolTipText = null;
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 采集回调函数
        /// </summary>
        /// <param name="info">采集信息</param>
        /// <param name="device">用户</param>
        private void CallBackGrabbing(int code, DeviceInfo device)
        {
            // 抓拍是否可用
            tsbCapture.Enabled = Device.IsGrabing && tsmiCapture.Enabled && Device.FrameInfo != null;
            // 录像 or 自动抓拍 是否可用
            tsbRecording.Enabled = Device.IsGrabing && Device.FrameInfo != null;

            if (tsbRecording.Tag is bool isCapture && isCapture)
            {
                tsbRecording.Tag = false;
                //Control.CheckForIllegalCrossThreadCalls = false;

                // 抓拍图像
                code = code == 0 ? SaveCapture() : code;

                lblFrameInfo.BeginInvoke(() =>
                {
                    if (code == 0)
                    {
                        tsbRecording.Text = "停止抓拍图像";
                        tsbRecording.ToolTipText = tsbRecording.Text;
                        tsbRecording.Image = Properties.Resources.stop_capture;

                        tsmiCapture.Text = tsbRecording.Text;
                        tsmiCapture.ToolTipText = tsbRecording.ToolTipText;
                        tsmiCapture.Image = tsbRecording.Image;

                        tooltips = "1";
                    }
                    else
                    {
                        tsmiCapture.Text = "自动抓拍图像";
                        tsmiCapture.ToolTipText = tsmiCapture.Text;
                        tsmiCapture.Image = Properties.Resources.capture;
                        tsbRecording.Text = tsmiCapture.Text;
                        tsbRecording.ToolTipText = tsmiCapture.ToolTipText;
                        tsbRecording.Image = tsmiCapture.Image;

                        ShowErrorMessage(code);
                    }
                });
            }
            else if (tsmiCapture.Text == "停止抓拍图像")
            {
                // 抓拍图像
                _ = SaveCapture();

                tooltips = $"{ulong.Parse(tooltips ?? "0") + 1}";
            }

            // 显示帧信息
            if (lblFrameInfo.InvokeRequired)
            {
                _ = lblFrameInfo.BeginInvoke(ShowFrameInfo);
            }

            // 图像缩放
            if (FormZoom.Visible && device.FrameInfo != null)
            {
                FormZoom.Device = device;
            }
        }

        /// <summary>
        /// 显示帧信息
        /// </summary>
        /// <param name="info">帧信息</param>
        private void ShowFrameInfo()
        {
            FrameInfo info = Device.FrameInfo!;
            StringBuilder stringBuilder = new StringBuilder();

            if (tsmiResolution.Checked) stringBuilder.Append($"分辨率:{info.Width}x{info.Height} | ");
            if (tsmiThroughput.Checked) stringBuilder.Append($"带宽:{((uint)(propertyLayout.Property!["DeviceMaxThroughput"].Value ?? 0u) / 1000).ToString("F1")}Mbps | ");
            if (tsmiThrowFrameCount.Checked) stringBuilder.Append($"丢包数:{info.ThrowFrameCount} | ");
            if (tsmiRequestResendPacketCount.Checked) stringBuilder.Append($"请求重发包数:{info.RequestResendPacketCount} | ");
            if (tsmiResendPacketCount.Checked) stringBuilder.Append($"重发包数:{info.ResendPacketCount} | ");

            if (!string.IsNullOrEmpty(tooltips))
            {
                if (tsbRecording.Tag is DateTime datetime)
                {
                    tooltips = $"{(DateTime.Now - datetime).ToString(@"hh\:mm\:ss")}";
                    stringBuilder.Append($"录像时长: {tooltips}");
                }
                else
                {
                    stringBuilder.Append($"抓拍图像数: {tooltips}");
                }
            }

            lblFrameInfo.Text = stringBuilder.ToString();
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
