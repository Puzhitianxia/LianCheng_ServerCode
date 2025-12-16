using InovanceHelper;
using Newtonsoft.Json.Linq;
using PlcController.Common;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json.Serialization;
using DateTime = System.DateTime;
using PLC = InovanceHelper.TagCom;
using Unities = PlcController.Common.Unities;

namespace PlcController
{
    public partial class frmInovance : Form
    {
        /// <summary>
        /// 程序集
        /// </summary>
        private List<Assembly> assemblies { get; set; } = new List<Assembly>();

        /// <summary>
        /// 设备信息
        /// </summary>
        private List<TerminalInformation>? terminals;

        /// <summary>
        /// 当前选择设备
        /// </summary>
        private TerminalInformation? selected { get; set; }

        /// <summary>
        /// PlcAPI Url
        /// </summary>
        private string? url => Unities.Url;

        /// <summary>
        /// 监控频率
        /// </summary>
        private int Interval { get; set; } = 1000;

        /// <summary>
        /// HttpClientHandler
        /// </summary>
        private static readonly HttpClientHandler httpClientHandler = new()
        {
            // 最大并发连接数
            MaxConnectionsPerServer = 512
        };

        /// <summary>
        /// HttpClient
        /// </summary>
        public static readonly HttpClient Client = new(httpClientHandler)
        {
            // 超时设置
            Timeout = TimeSpan.FromSeconds(60 * 60)
        };

        /// <summary>
        /// 设备
        /// </summary>
        private string terminal
        {
            get
            {
                string result = string.Empty;
                if (selected == null)
                {
                    if (cmbTerminal.Items.Count > 0 && cmbTerminal.SelectedIndex > 0)
                    {
                        selected = cmbTerminal.SelectedItem as TerminalInformation;
                    }
                }

                result = selected == null ? $"{ip}:{port}" : selected.Terminal;

                return result;
            }
        }

        /// <summary>
        /// 设备地址
        /// </summary>
        private string ip
        {
            get
            {
                string result = string.Empty;
                if (selected == null)
                {
                    if (cmbTerminal.Items.Count > 0 && cmbTerminal.SelectedIndex >= 0)
                    {
                        selected = cmbTerminal.SelectedItem as TerminalInformation;
                    }
                }

                result = selected == null ? txtAddress.Text.Split(':')[0] : selected!.Ip;
                return result;
            }
        }
        private string? lastIp = null;

        /// <summary>
        /// 设备端口
        /// </summary>
        private int port
        {
            get
            {
                int result = 0;
                if (selected == null)
                {
                    if (cmbTerminal.Items.Count > 0 && cmbTerminal.SelectedIndex >= 0)
                    {
                        selected = cmbTerminal.SelectedItem as TerminalInformation;
                    }
                    else
                    {
                        string[] address = txtAddress.Text.Split(':');
                        result = int.Parse(address.Length > 1 ? address[1] : "502");
                    }
                }

                result = selected == null ? result : selected!.Port;
                return result;
            }
        }
        private int? lastPort = null;

        /// <summary>
        /// CPU类型
        /// </summary>
        private uint comType
        {
            get
            {
                if (selected == null)
                {
                    if (cmbTerminal.Items.Count > 0 && cmbTerminal.SelectedIndex >= 0)
                    {
                        selected = cmbTerminal.SelectedItem as TerminalInformation;
                    }
                }

                uint result = selected != null ? uint.Parse(selected!.Type) : 1;
                return result;
            }
        }
        private uint? lastComType = null;

        /// <summary>
        /// 当前行
        /// </summary>
        private int row
        {
            get
            {
                return dgvFill.CurrentRow is null ? 0 : dgvFill.CurrentRow.Index + 1;
            }
        }

        /// <summary>
        /// 件数统计
        /// </summary>
        private int count
        {
            get
            {
                return dgvFill.Rows.Count;
            }
        }

        /// <summary>
        /// 表示类型变换前类型 0: Char、1: Hex、2: Dec、3: String
        /// </summary>
        private int lastDisplayType = 0;

        /// <summary>
        /// MySql存储时最大值
        /// </summary>
        private readonly float realMaxValue = 3.4028233E+38f;
        private readonly double lrealMaxValue = 1.7976931348623157E+308;

        /// <summary>
        /// 是否首次执行
        /// </summary>
        private bool isFirst = true;

        /// <summary>
        /// 全选是否有效
        /// </summary>
        private bool isChkAllEnabled = true;

        /// <summary>
        /// 点位配置信息
        /// </summary>
        private List<PlcPoint>? listPoint = null;

        /// <summary>
        /// 实耗时间
        /// </summary>
        private TimeSpan? elapsedTime = null;

        /// <summary>
        /// 构造函数
        /// </summary>
        public frmInovance()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 刷新底部状态栏
        /// </summary>
        /// <param name="span">时间</param>
        private void refreshFooter(TimeSpan? span = null)
        {
            lblCount.Text = $" 计：{row}/{count} 件";
            lblConsuming.Text = span != null ?
                $" 耗时：{span?.TotalMilliseconds:N0} ms {(elapsedTime != null ? $"({elapsedTime?.TotalMilliseconds:N0} ms)" : "")}" :
                "";
            elapsedTime = null;
        }

        /// <summary>
        /// 窗体加载事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void frmMain_Load(object sender, EventArgs e)
        {
            try
            {
                // 加载程序集
                AssemblyLoadContext alc = new AssemblyLoadContext($"{AppDomain.CurrentDomain.FriendlyName}", true);
                assemblies = Unities.LoadAssembly(alc);

                // 设置控件双缓冲
                dgvFill.SetDoubleBuffered(true);

                // 从配置文件中读取设备信息
                terminals = Unities.ReadJson<List<TerminalInformation>>($"Config/inovance.json");

                if (terminals != null && terminals.Any())
                {
                    // 加载设备
                    foreach (TerminalInformation item in terminals.OrderBy(x => x.Terminal))
                    {
                        cmbTerminal.Items.Add(item);
                    }
                    cmbTerminal.DisplayMember = "Name";
                    cmbTerminal.ValueMember = "Terminal";
                    cmbTerminal.SelectedIndex = 0;
                }
                else
                {
                    cmbTerminal.Visible = false;
                }

                txtAddress.Visible = !cmbTerminal.Visible;

                // 批量标签处理
                cmbBatch.SelectedIndex = 0;

                // 监控频率
                string? interval = Unities.GetConfig("Interval")?.ToObject<string>();
                if (!string.IsNullOrEmpty(interval))
                {
                    Interval = int.Parse(interval);
                }
                timer.Interval = Interval;

                // 初始值
                cmbValueType.SelectedIndex = 0;

                // 表示类型
                cmbDisplayType.SelectedIndex = 0;

                // 选全框位置
                dgvFill.Columns[0].Width = chkAll.Width * 2;
                chkAll.Location = new Point(dgvFill.RowHeadersWidth + (dgvFill.Columns[0].Width - chkAll.Width + 1) / 2 + 1, (dgvFill.ColumnHeadersHeight - chkAll.Height + 1) / 2 + 1);

                // 窗体宽度
                int formWidth = dgvFill.RowHeadersWidth + 4;
                foreach (DataGridViewColumn col in dgvFill.Columns)
                {
                    formWidth += (col.Visible ? col.Width : 0) + 4;
                }
                Width = formWidth;
            }
            catch (Exception ex)
            {
                _ = MessageBox.Show($"{ex.Message}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);

                // 画面不可用
                pnlTop.Enabled = false;
                pnlFill.Enabled = false;
            }

            lblActive.Text = "启动";
        }

        /// <summary>
        /// 设备变更事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void cmbTerminal_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbTerminal.SelectedItem != null)
            {
                selected = (TerminalInformation)cmbTerminal.SelectedItem;
                //PLC.Type = string.IsNullOrEmpty(selected?.Type) ? S7.Net.CpuType.S71500 : (S7.Net.CpuType)Enum.Parse(typeof(S7.Net.CpuType), selected.Type);
                Text = $"PLC ({ip}:{port})";

                // 加载点位
                cmbDbBlock.Items.Clear();
                cmbDbBlock.Items.AddRange(selected!.DBBlock.Select(x => x.Name).ToArray());
                cmbDbBlock.SelectedIndex = 0;
            }
        }

        /// <summary>
        /// DB块选择变更事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void cmbDbBlock_SelectedIndexChanged(object sender, EventArgs e)
        {
            isFirst = true;
            listPoint = null;

            // 查找组件类型
            Type? type = assemblies.GetExportedType(selected!.DBBlock[cmbDbBlock.SelectedIndex].Type);
            // 模式
            string mode = selected!.DBBlock[cmbDbBlock.SelectedIndex].Mode;

            if (type != null)
            {
                // 实例化点位
                object? point = Activator.CreateInstance(type);

                if (point != null)
                {
                    btnRead.Enabled = true;
                    btnWrite.Enabled = true;
                    progressBar.Value = 0;
                    dgvFill.Rows.Clear();

                    // 件数
                    double count = 0;

                    // 取得DB块项目
                    PropertyInfo[] propertyInfo = point!.GetType().GetProperties();

                    // 刷新表格
                    foreach (PropertyInfo property in propertyInfo)
                    {
                        // 获取偏移量特性
                        Attribute? attributeOffset = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == "PlcOffsetAttribute");
                        object? offset = attributeOffset != null ? attributeOffset.GetType().GetProperty("Offset")?.GetValue(attributeOffset) : null;
                        // 类型
                        string colType = property.ConvertType();
                        // 长度
                        int? size = null;

                        if (colType == "STRING")
                        {
                            // 获取String特性类型
                            Type? typeString = property.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "StringAttribute")?.AttributeType;

                            if (typeString != null)
                            {
                                // 获取String特性
                                Attribute? attributeString = property.GetCustomAttribute(typeString!);
                                // 获取长度
                                size = (int?)attributeString!.GetValue("Length");
                            }
                            else
                            {
                                size = 80;
                            }
                        }
                        else
                        {
                            // 获取值
                            object? value = property.GetValue(point);
                            if (value != null)
                            {
                                size = value is Array array ? array.Length : null;
                            }
                        }

                        // 获取属性名特性
                        JsonPropertyNameAttribute? column = property.GetCustomAttribute(typeof(JsonPropertyNameAttribute)) as JsonPropertyNameAttribute;

                        int row = dgvFill.Rows.Add();
                        dgvFill.Rows[row].Cells["colCheck"].Value = chkAll.Checked;
                        dgvFill.Rows[row].Cells["colColumn"].Value = column?.Name;
                        dgvFill.Rows[row].Cells["colName"].Value = property.Name;
                        dgvFill.Rows[row].Cells["colType"].Value = colType;
                        dgvFill.Rows[row].Cells["colOffset"].Value = offset;
                        dgvFill.Rows[row].Cells["colSize"].Value = size;

                        // 进度
                        progressBar.Value = (int)(++count / propertyInfo.Length * 100);
                    }
                }
                else
                {
                    _ = MessageBox.Show("DB块导入错误！", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    btnRead.Enabled = false;
                    btnWrite.Enabled = false;
                }
            }
            else
            {
                // 读取点位配置文件
                listPoint = Unities.GetPoint<PlcPoint>(selected!.DBBlock[cmbDbBlock.SelectedIndex].Type);

                if (listPoint != null)
                {
                    btnRead.Enabled = true;
                    btnWrite.Enabled = true;
                    progressBar.Value = 0;
                    dgvFill.Rows.Clear();

                    // 件数
                    double count = 0;

                    // 刷新表格
                    foreach (PlcPoint point in listPoint)
                    {
                        if (mode.StartsWith("#", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(point.Offset) ||
                            !mode.StartsWith("#", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(point.Name))
                        {
                            ++count;
                            continue;
                        }

                        int row = dgvFill.Rows.Add();
                        dgvFill.Rows[row].Cells["colCheck"].Value = chkAll.Checked;
                        dgvFill.Rows[row].Cells["colColumn"].Value = point.Name;
                        dgvFill.Rows[row].Cells["colName"].Value = point.Name;
                        dgvFill.Rows[row].Cells["colType"].Value = point.Type.ToUpper();
                        dgvFill.Rows[row].Cells["colOffset"].Value = point.Offset;
                        dgvFill.Rows[row].Cells["colSize"].Value = point.Type.ToUpper() == "STRING" ? (point.Length ?? 80) : point.Length;

                        // 进度
                        progressBar.Value = (int)(++count / listPoint.Count * 100);
                    }
                }
                else
                {
                    _ = MessageBox.Show("DB块导入错误！", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    btnRead.Enabled = false;
                    btnWrite.Enabled = false;
                }
            }

            refreshFooter();
        }

        /// <summary>
        /// 读取按钮单击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void btnRead_Click(object sender, EventArgs e)
        {
            if (txtAddress.Visible && string.IsNullOrEmpty(txtAddress.Text))
            {
                _ = MessageBox.Show($"设备未指定！", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            DateTime start = DateTime.Now;
            lblActive.Text = ((Button)sender).Text;

            try
            {
                // 读取DB块
                read(selected!.DBBlock[cmbDbBlock.SelectedIndex].Name, start);

                // 刷新底部状态栏
                refreshFooter(DateTime.Now - start);
            }
            catch (Exception ex)
            {
                // 刷新底部状态栏
                refreshFooter(DateTime.Now - start);

                MessageBox.Show(ex.Message);
            }
        }

        /// <summary>
        /// 读取PLC
        /// </summary>
        /// <param name="model">模型</param>
        /// <param name="time">时间戳</param>
        private void read(string model, DateTime time)
        {
            progressBar.Value = 0;

            // 获取DB块
            DBBlock? db = selected?.DBBlock.Where(x => x.Name == model).FirstOrDefault();
            
            if (db == null)
            {
                _ = MessageBox.Show($"DB块有误！", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // 模式
            string mode = db.Mode;
            bool isAddress = mode.StartsWith("#", StringComparison.OrdinalIgnoreCase);

            // 批量标签处理
            if (cmbBatch.SelectedIndex == 0 || cmbBatch.SelectedIndex == 2)
            {
                // 读取 PLC
                object? point = Read(db);

                // 刷新表格
                refresh(point, time, lastDisplayType);
                isFirst = false;
            }
            // 单个标签处理(API读取)
            else if (!string.IsNullOrEmpty(url))
            {
                if (dgvFill.Rows.Cast<DataGridViewRow>().Any(x => (bool)(x.Cells["colCheck"].Value ?? false)))
                {
                    // 读取 PLC
                    object? point = Read(db);

                    // 刷新表格
                    refresh(point, time, lastDisplayType);
                    isFirst = false;
                }
                else
                {
                    _ = MessageBox.Show($"未有选择项", "警告", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            // 单个标签处理(本地读取)
            else
            {
                // 是否有更新
                bool isChanged = false;
                // 表示类型
                int display = lastDisplayType;
                // 是否有选定标签
                bool isChecked = false;

                // 遍历表格所有标签
                foreach (DataGridViewRow row in dgvFill.Rows)
                {
                    // 跳过无选定标签
                    if (!(bool)(row.Cells["colCheck"].Value ?? false))
                    {
                        continue;
                    }
                    else
                    {
                        isChecked = true;
                    }

                    string offset = $"{row.Cells["colOffset"].Value}";
                    string type = $"{row.Cells["colType"].Value}";
                    string name = $"{row.Cells["colColumn"].Value}";
                    string field = $"{row.Cells["colName"].Value}";
                    string address = $"{(isAddress ? offset : $"{(!string.IsNullOrEmpty(mode) ? $"{mode}." : string.Empty)}{(string.IsNullOrEmpty(name) ? field : name)}")}";

                    // 跳过无效标签
                    if (string.IsNullOrEmpty(address) || string.IsNullOrEmpty(type))
                    {
                        continue;
                    }

                    int size = int.Parse($"{row.Cells["colSize"].Value ?? "1"}");
                    string sourceValue = $"{row.Cells["colSourceValue"].Value}";
                    // 读PLC点位
                    object read = isAddress ? plcReadAddress(mode[1..], address, PLC.ConvertToType(type), size)! : plcRead(address, PLC.ConvertToType(type), size)!;
                    string readValue = read.ToString(2);
                    row.Cells["colValue"].Value = read.ToString(display);

                    if ($"{readValue}" != sourceValue || string.IsNullOrEmpty($"{row.Cells["colTimestamp"].Value}"))
                    {
                        // 时间戳
                        row.Cells["colTimestamp"].Value = time.ToString("HH:mm:ss.fff");
                        // 更新次数
                        int.TryParse($"{row.Cells["colUpdateCount"].Value}", out int count);
                        row.Cells["colUpdateCount"].Value = isFirst ? 0 : (count < int.MaxValue ? count + 1 : count);
                        // 有更新
                        isChanged = true;
                    }

                    progressBar.Value = (int)((double)row.Index / dgvFill.Rows.Count * 100);
                }

                if (isChecked)
                {
                    // 遍历表格
                    foreach (DataGridViewRow item in dgvFill.Rows)
                    {
                        // 跳过无选定标签
                        if (!(bool)(item.Cells["colCheck"].Value ?? false))
                        {
                            continue;
                        }

                        string offset = $"{item.Cells["colOffset"].Value}";
                        string type = $"{item.Cells["colType"].Value}";
                        string name = $"{item.Cells["colColumn"].Value}";
                        string field = $"{item.Cells["colName"].Value}";
                        string address = $"{(mode.StartsWith("#", StringComparison.OrdinalIgnoreCase) ? offset : !string.IsNullOrEmpty(mode) ? $"{mode}." : string.Empty)}{(string.IsNullOrEmpty(name) ? field : name)}";

                        // 跳过无效标签
                        if (string.IsNullOrEmpty(address) || string.IsNullOrEmpty(type))
                        {
                            continue;
                        }

                        int size = int.Parse($"{item.Cells["colSize"].Value ?? "1"}");
                        string sourceValue = $"{item.Cells["colSourceValue"].Value}";
                        object obj = PLC.ChangeType($"{item.Cells["colValue"].Value}", type, display, size)!;
                        string read = obj.ToString(2);

                        if ($"{read}" != sourceValue)
                        {
                            item.Cells["colSourceValue"].Value = read;

                            if (isChanged)
                            {
                                item.Cells["colValue"].Style.ForeColor = isFirst ? item.DefaultCellStyle.ForeColor : Color.Red;
                            }
                        }
                        else if (isChanged)
                        {
                            item.Cells["colValue"].Style.ForeColor = item.DefaultCellStyle.ForeColor;
                        }
                    }

                    if (!isFirst && isChanged)
                    {
                        // 遍历表格
                        foreach (DataGridViewRow item in dgvFill.Rows)
                        {
                            // 跳过无选定标签
                            if ((bool)(item.Cells["colCheck"].Value ?? false))
                            {
                                continue;
                            }

                            item.Cells["colValue"].Style.ForeColor = item.DefaultCellStyle.ForeColor;
                        }
                    }

                    isFirst &= !isChanged;
                }
                else
                {
                    _ = MessageBox.Show($"未有选择项", "警告", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }

            progressBar.Value = 100;
        }

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="tag">标签</param>
        /// <param name="type">类型</param>
        /// <param name="size">长度</param>
        /// <returns>PLC数据</returns>
        private object plcRead(string tag, Type type, int size = 1)
        {
            if (ip != lastIp || port != lastPort || comType != lastComType)
            {
                PLC.Connect(terminal, ip, comType);
                lastIp = ip;
                lastPort = port;
                lastComType = comType;
            }
            
            return PLC.Read(terminal, tag, type, size)!;
        }

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="tag">标签</param>
        /// <param name="obj">对象</param>
        /// <returns>PLC数据</returns>
        private object[] plcRead(string tag, object obj)
        {
            if (ip != lastIp || port != lastPort || comType != lastComType)
            {
                PLC.Connect(terminal, ip, comType);
                lastIp = ip;
                lastPort = port;
                lastComType = comType;
            }

            return PLC.Read(terminal, tag, obj)!;
        }

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="tag">标签</param>
        /// <param name="address">地址</param>
        /// <param name="type">类型</param>
        /// <param name="size">长度</param>
        /// <returns>PLC数据</returns>
        private object plcReadAddress(string tag, string address, Type type, int size = 1)
        {
            if (ip != lastIp || port != lastPort || comType != lastComType)
            {
                PLC.Connect(terminal, ip, comType);
                lastIp = ip;
                lastPort = port;
                lastComType = comType;
            }
            return PLC.ReadAddress(terminal, tag, address, type, size)!;
        }

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="tag">标签</param>
        /// <param name="type">地址类型</param>
        /// <param name="start">起始地址</param>
        /// <param name="size">长度</param>
        /// <returns></returns>
        private byte[] plcReadAddress(string tag, uint type, uint start, uint size)
        {
            if (ip != lastIp || port != lastPort || comType != lastComType)
            {
                PLC.Connect(terminal, ip, comType);
                lastIp = ip;
                lastPort = port;
                lastComType = comType;
            }
            return PLC.ReadAddress(terminal, tag, type, start, size)!;
        }

        /// <summary>
        /// 写入PLC
        /// </summary>
        /// <param name="tag">标签</param>
        /// <param name="value">写入内容</param>
        private void plcWrite(string tag, object value)
        {
            if (ip != lastIp || port != lastPort || comType != lastComType)
            {
                PLC.Connect(terminal, ip, comType);
                lastIp = ip;
                lastPort = port;
                lastComType = comType;
            }

            if (value is IDictionary<string, object> dict)
            {
                PLC.Write(terminal, tag, dict);
            }
            else if (value is IList<PlcPoint> list)
            {
                PLC.Write(terminal, tag, list);
            }
            else
            {
                PLC.Write(terminal, tag, value);
            }
        }

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="tag">标签</param>
        /// <param name="start">起始地址</param>
        /// <param name="value">写入内容</param>
        private void plcWriteAddress(string tag, string start, byte[] value)
        {
            if (ip != lastIp || port != lastPort || comType != lastComType)
            {
                PLC.Connect(terminal, ip, comType);
                lastIp = ip;
                lastPort = port;
                lastComType = comType;
            }

            PLC.WriteAddress(terminal, tag, start, value);
        }

        /// <summary>
        /// 写入 PLC
        /// </summary>
        /// <param name="tag">标签</param>
        /// <param name="type">地址类型</param>
        /// <param name="start">起始地址</param>
        /// <param name="value">写入内容</param>
        private void plcWriteAddress(string tag, uint type, uint start, byte[] value)
        {
            if (ip != lastIp || port != lastPort || comType != lastComType)
            {
                PLC.Connect(terminal, ip, comType);
                lastIp = ip;
                lastPort = port;
                lastComType = comType;
            }

            PLC.WriteAddress(terminal, tag, $"{(type == 2 ? "MW" : type == 3 ? "MD" : type == 4 ? "ML" : "MB")}{start}", value);
        }

        /// <summary>
        /// 写入按钮单击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void btnWrite_Click(object sender, EventArgs e)
        {
            if (txtAddress.Visible && string.IsNullOrEmpty(txtAddress.Text))
            {
                _ = MessageBox.Show($"设备未指定！", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // 批量标签处理
            if (cmbBatch.SelectedIndex == 1 && !dgvFill.Rows.Cast<DataGridViewRow>().Any(x => (bool)(x.Cells["colCheck"].Value ?? false)))
            {
                _ = MessageBox.Show($"未有选择项", "警告", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DateTime start = DateTime.Now;

            progressBar.Value = 0;

            lblActive.Text = "校验";
            StringBuilder error = validating();

            progressBar.Value = 100;

            if (error.Length > 0)
            {
                // 刷新底部状态栏
                refreshFooter(DateTime.Now - start);
                _ = MessageBox.Show($"以下标签输入的内容有误!\r\n{error}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            lblActive.Text = ((Button)sender).Text;
            progressBar.Value = 0;

            // PLC 写入
            error = write();
            progressBar.Value = 100;

            // 刷新底部状态栏
            refreshFooter(DateTime.Now - start);

            if (error.Length > 0)
            {
                _ = MessageBox.Show($"{error}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// 校验
        /// </summary>
        /// <returns>错误信息</returns>
        private StringBuilder validating()
        {
            StringBuilder error = new();
            int countChecked = 0;
            string mode = selected!.DBBlock[cmbDbBlock.SelectedIndex].Mode;

            // 遍历表格所有标签
            foreach (DataGridViewRow row in dgvFill.Rows)
            {
                if (cmbBatch.SelectedIndex == 1 && !(bool)(row.Cells["colCheck"].Value ?? false))
                {
                    continue;
                }

                progressBar.Value = (int)((double)row.Index / dgvFill.Rows.Count * 100);
                string column = $"{row.Cells["colColumn"].Value}";
                string name = $"{row.Cells["colName"].Value}";
                string type = $"{row.Cells["colType"].Value}";
                string offset = $"{row.Cells["colOffset"].Value}";
                string value = $"{row.Cells["colValue"].Value}";
                int size = int.Parse($"{row.Cells["colSize"].Value ?? "1"}");
                string address = $"{(mode.StartsWith("#", StringComparison.OrdinalIgnoreCase) ? offset : !string.IsNullOrEmpty(mode) ? $"{mode}." : string.Empty)}{(string.IsNullOrEmpty(column) ? name : column)}";

                // 跳过无选定标签
                if (cmbBatch.SelectedIndex == 1 && !(bool)(row.Cells["colCheck"].Value ?? false) || string.IsNullOrEmpty(address))
                {
                    continue;
                }

                // 检查类型
                if (string.IsNullOrEmpty(type))
                {
                    _ = error.AppendLine($"{column} : 类型未指定");
                }
                else
                {
                    // 批量标签处理
                    if (cmbBatch.SelectedIndex == 0)
                    {
                        if (string.IsNullOrEmpty(value))
                        {
                            if (type == "WORD" && (lastDisplayType == 0 || lastDisplayType == 3))
                            {
                                value = "\0\0";
                            }
                            else if (type == "STRING" || type == "CHAR" || type == "BYTE")
                            {
                                ;
                            }
                            else
                            {
                                _ = error.AppendLine($"{column} : 值未指定");
                            }
                        }
                        // 检查值
                        else if (!validating(type, value, lastDisplayType, size))
                        {
                            _ = error.AppendLine(column);
                        }
                        countChecked++;
                    }
                    // 单个标签处理
                    else
                    {
                        // 检查偏移量
                        if (string.IsNullOrEmpty(address))
                        {
                            _ = error.AppendLine($"{column} : 写入{(mode.StartsWith("#", StringComparison.OrdinalIgnoreCase) ? "地址" : "标签")}指定有误");
                        }

                        // 检查值
                        if (!validating(type, $"{value}", lastDisplayType, size))
                        {
                            _ = error.AppendLine(column);
                        }
                        countChecked++;
                    }
                }
            }

            return error;
        }

        /// <summary>
        /// PLC 写入
        /// </summary>
        private StringBuilder write()
        {
            StringBuilder error = new StringBuilder();

            // 获取DB块
            DBBlock? db = selected!.DBBlock[cmbDbBlock.SelectedIndex];

            if (db == null)
            {
                error.AppendLine("DB块取得有误！");
                return error;
            }

            // 模式
            string mode = db!.Mode;
            bool isAddress = mode.StartsWith("#", StringComparison.OrdinalIgnoreCase);

            // 批量标签处理
            if (cmbBatch.SelectedIndex == 0)
            {
                if (listPoint != null)
                {
                    DateTime time = DateTime.Now;
                    int row = 0;

                    foreach (PlcPoint point in listPoint)
                    {
                        if (isAddress && string.IsNullOrEmpty(point.Offset) ||
                            !isAddress && string.IsNullOrEmpty(point.Name))
                        {
                            continue;
                        }

                        object? writeObject = PLC.ChangeType($"{dgvFill.Rows[row].Cells["colValue"].Value}", point.Type, lastDisplayType, point.Length ?? 1);
                        point.Value = writeObject;

                        if (string.IsNullOrEmpty($"{dgvFill.Rows[row].Cells["colTimestamp"].Value}"))
                        {
                            // 更新原数据
                            dgvFill.Rows[row].Cells["colSourceValue"].Value = writeObject.ToString(2);
                            // 时间戳
                            dgvFill.Rows[row].Cells["colTimestamp"].Value = time.ToString("HH:mm:ss.fff");
                            // 更新次数
                            dgvFill.Rows[row].Cells["colUpdateCount"].Value = "0";
                        }

                        progressBar.Value = (int)((double)dgvFill.Rows[row].Index / dgvFill.Rows.Count * 100);
                        row++;
                    }

                    DateTime start = DateTime.Now;
                    // 全设备写入的场合
                    if (chkAllTerminal.Checked && !txtAddress.Visible)
                    {
                        // 并发执行所有设备写入
                        _ = Parallel.ForEach(terminals!, item =>
                        {
                            try
                            {
                                // 去重
                                Dictionary<string, object?> dict = new Dictionary<string, object?>();
                                if (!dict.ContainsKey(item.Ip))
                                {
                                    dict.Add(item.Ip, null);

                                    if (isAddress)
                                    {
                                        // 写入
                                        (uint, uint) address = listPoint.GetStartByteAddress();
                                        plcWriteAddress(mode[1..],
                                            $"{(address.Item1 == 1 ? "MB" : address.Item1 == 2 ? "MW" : address.Item1 == 3 ? "MD" : address.Item1 == 4 ? "ML" : "")}{address.Item2}",
                                            listPoint.ToBytes());
                                    }
                                    else
                                    {
                                        // 写入
                                        plcWrite(mode, listPoint);
                                    }
                                }
                            }
                            catch
                            {
                                error.AppendLine($"{item.Name} 写入有误!");
                            }
                        });
                    }
                    else if (string.IsNullOrEmpty(url))
                    {
                        try
                        {
                            if (isAddress)
                            {
                                // 写入
                                (uint, uint) startAddress = listPoint.GetStartByteAddress();
                                plcWriteAddress(mode[1..], startAddress.Item1, startAddress.Item2, listPoint.ToBytes());
                            }
                            else
                            {
                                // 写入
                                plcWrite(mode, listPoint);
                            }
                        }
                        catch (Exception ex)
                        {
                            error.AppendLine(ex.Message);
                        }
                    }
                    else
                    {
                        // PlcAPI 写入
                        WriteRequest(listPoint, db);
                    }
                    elapsedTime = DateTime.Now - start;
                }
                else
                {
                    // 查找组件类型
                    Type? typeModel = assemblies.GetExportedType(db.Type);

                    if (typeModel != null)
                    {
                        // 实例化点位
                        object? point = Activator.CreateInstance(typeModel);

                        if (point == null)
                        {
                            error.AppendLine("DB块取得有误！");
                            return error;
                        }

                        DateTime time = DateTime.Now;

                        // 遍历表格
                        foreach (DataGridViewRow row in dgvFill.Rows)
                        {
                            string field = $"{row.Cells["colName"].Value}";
                            string name = $"{row.Cells["colColumn"].Value}";
                            string offset = $"{row.Cells["colOffset"].Value}";
                            string type = $"{row.Cells["colType"].Value}";
                            string value = $"{row.Cells["colValue"].Value}";
                            int size = int.Parse($"{row.Cells["colSize"].Value ?? "1"}");
                            PropertyInfo? property = point.GetType().GetProperty(field);
                            object? writeObject = PLC.ChangeType(value, type, lastDisplayType, size);

                            if (property!.PropertyType.Namespace != "System")
                            {
                                if (size > 1)
                                {
                                    // 获取数组元素类型
                                    Type elementType = property.PropertyType.GetElementType()!;
                                    // 获取写入值
                                    object write = property.GetValue(point)!;

                                    for (int i = 0; i < size; i++)
                                    {
                                        // 实例化数组元素
                                        object element = Activator.CreateInstance(elementType)!;
                                        // 获取数组元素值
                                        object read = ((Array)writeObject).GetValue(i)!;
                                        // 设定数组元素值
                                        elementType.GetProperty("Value")!.SetValue(element, read.GetType().GetProperty("Value")!.GetValue(read));
                                        ((Array)write).SetValue(element, i);
                                    }
                                }
                                else
                                {
                                    // 实例化
                                    object element = Activator.CreateInstance(property.PropertyType)!;
                                    // 获取值
                                    property.PropertyType.GetProperty("Value")!.SetValue(element, writeObject!.GetType().GetProperty("Value")!.GetValue(writeObject));
                                    // 设定值
                                    property.SetValue(point, element);
                                }
                            }
                            else if (type == "STRING")
                            {
                                property?.SetValue(point, writeObject!.GetType().GetProperty("String")!.GetValue(writeObject));
                            }
                            else
                            {
                                property?.SetValue(point, writeObject, type == "LREAL" ? lrealMaxValue : realMaxValue);
                            }

                            if (string.IsNullOrEmpty($"{row.Cells["colTimestamp"].Value}"))
                            {
                                // 更新原数据
                                row.Cells["colSourceValue"].Value = writeObject.ToString(2);
                                // 时间戳
                                row.Cells["colTimestamp"].Value = time.ToString("HH:mm:ss.fff");
                                // 更新次数
                                row.Cells["colUpdateCount"].Value = "0";
                            }

                            progressBar.Value = (int)((double)row.Index / dgvFill.Rows.Count * 100);
                        }

                        DateTime start = DateTime.Now;
                        // 全设备写入的场合
                        if (chkAllTerminal.Checked && !txtAddress.Visible)
                        {
                            // 并发执行所有设备写入
                            _ = Parallel.ForEach(terminals!, item =>
                            {
                                try
                                {
                                    // 去重
                                    Dictionary<string, object?> dict = new Dictionary<string, object?>();
                                    if (!dict.ContainsKey(item.Ip))
                                    {
                                        dict.Add(item.Ip, null);

                                        if (isAddress)
                                        {
                                            // 写入
                                            (uint, uint) startAddress = point.GetStartByteAddress();
                                            plcWriteAddress(mode[1..], startAddress.Item1, startAddress.Item2, point.ToBytes());
                                        }
                                        else
                                        {
                                            // 写入
                                            plcWrite(mode, point);
                                        }
                                    }
                                }
                                catch
                                {
                                    error.AppendLine($"{item.Name} 写入有误!");
                                }
                            });
                        }
                        else if (string.IsNullOrEmpty(url))
                        {
                            try
                            {
                                if (isAddress)
                                {
                                    // 写入
                                    (uint, uint) startAddress = point.GetStartByteAddress();
                                    plcWriteAddress(mode[1..], startAddress.Item1, startAddress.Item2, point.ToBytes());
                                }
                                else
                                {
                                    // 写入
                                    plcWrite(mode, point);
                                }
                            }
                            catch (Exception ex)
                            {
                                error.AppendLine(ex.Message);
                            }
                        }
                        else
                        {
                            // PlcAPI 写入
                            WriteRequest(point, db);
                        }
                        elapsedTime = DateTime.Now - start;
                    }
                }
            }
            // 单个标签处理
            else
            {
                List<object> point = new List<object>();
                DateTime time = DateTime.Now;

                // 遍历表格所有标签
                foreach (DataGridViewRow row in dgvFill.Rows)
                {
                    if (!(bool)(row.Cells["colCheck"].Value ?? false))
                    {
                        continue;
                    }

                    string field = $"{row.Cells["colName"].Value}";
                    string name = $"{row.Cells["colColumn"].Value}";
                    string type = $"{row.Cells["colType"].Value}";
                    string offset = $"{row.Cells["colOffset"].Value}";
                    int size = int.Parse($"{row.Cells["colSize"].Value ?? "1"}");
                    object write = PLC.ChangeType($"{row.Cells["colValue"].Value}", type, lastDisplayType, size);
                    string value = write.ToString(2);
                    string sourceValue = $"{row.Cells["colSourceValue"].Value}";
                    string address = $"{(isAddress ? mode[1..] : $"{(!string.IsNullOrEmpty(mode) ? $"{mode}." : string.Empty)}{(string.IsNullOrEmpty(name) ? field : name)}")}";

                    // 值发生改变时，写入PLC
                    if (write.ToString(2) != sourceValue)
                    {
                        sourceValue = value;

                        if (string.IsNullOrEmpty(url))
                        {
                            try
                            {
                                if (isAddress)
                                {
                                    plcWriteAddress(address, offset, write.ToBytes());
                                }
                                else
                                {
                                    plcWrite(address, write);
                                }
                            }
                            catch (Exception ex)
                            {
                                _ = error.AppendLine(ex.Message);
                            }
                        }
                        else
                        {
                            // 追加点位信息
                            point.Add(new
                            {
                                Name = name,
                                Type = type,
                                Address = offset,
                                Length = size,
                                Value = value
                            });
                        }
                    }

                    if (string.IsNullOrEmpty($"{row.Cells["colTimestamp"].Value}"))
                    {
                        // 更新原数据
                        row.Cells["colSourceValue"].Value = sourceValue;
                        // 时间戳
                        row.Cells["colTimestamp"].Value = time.ToString("HH:mm:ss.fff");
                        // 更新次数
                        row.Cells["colUpdateCount"].Value = "0";
                        isFirst = false;
                    }

                    progressBar.Value = (int)((double)row.Index / dgvFill.Rows.Count * 100);
                }

                if (!string.IsNullOrEmpty(url) && point.Any())
                {
                    try
                    {
                        // 写入 PlcAPI
                        WriteRequest(point, db.DB, db.Type);
                    }
                    catch (Exception ex)
                    {
                        _ = error.AppendLine(ex.Message);
                    }
                }
            }

            progressBar.Value = 100;

            return error;
        }

        /// <summary>
        /// 批处理
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void btnBatch_Click(object sender, EventArgs e)
        {
            if (txtAddress.Visible && string.IsNullOrEmpty(txtAddress.Text))
            {
                _ = MessageBox.Show($"设备未指定！", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // 自动设置值
            if (MessageBox.Show("确认是否自动设置值？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.No)
            {
                return;
            }

            DateTime start = DateTime.Now;
            lblActive.Text = ((Button)sender).Text;
            progressBar.Value = 0;
            cmbBatch.SelectedIndex = 0;

            List<StringBuilder> error = new List<StringBuilder>();

            for (int idx = 0; idx < cmbDbBlock.Items.Count; idx++)
            {
                // 遍历DB块
                cmbDbBlock.SelectedIndex = idx;

                auto();
                // PLC 写入
                error.Add(write());

                progressBar.Value = (int)((double)idx / cmbDbBlock.Items.Count * 100);
            }

            // 刷新底部状态栏
            progressBar.Value = 100;
            refreshFooter(DateTime.Now - start);
        }

        /// <summary>
        /// 检索按钮单击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void btnSearch_Click(object sender, EventArgs e)
        {
            lblActive.Text = ((Button)sender).Text;
            DataGridViewRow currentRow = dgvFill.CurrentRow;

            // 从当前行的下一行开始遍历表格直到最后一行
            for (int row = currentRow.Index + 1; row < dgvFill.Rows.Count; row++)
            {
                // 是否与名称匹配（模糊匹配）
                bool matchName = string.IsNullOrEmpty(txtName.Text) || $"{dgvFill.Rows[row].Cells["colColumn"].Value}".ToLower().Contains(txtName.Text.ToLower());
                // 是否与类型匹配
                bool matchType = string.IsNullOrEmpty(cmbType.Text) || cmbType.Text.ToUpper() == $"{dgvFill.Rows[row].Cells["colType"].Value}".ToUpper();

                // 有与条件内容匹配的记录
                if (matchName && matchType)
                {
                    // 设定该行的值为当前单元格
                    dgvFill.CurrentCell = dgvFill.Rows[row].Cells["colValue"];
                    return;
                }
            }

            // 从第一行开始遍历表格当直到前行
            for (int row = 0; row <= currentRow.Index; row++)
            {
                // 是否与名称匹配（模糊匹配）
                bool matchName = string.IsNullOrEmpty(txtName.Text) || $"{dgvFill.Rows[row].Cells["colColumn"].Value}".ToLower().Contains(txtName.Text.ToLower());
                // 是否与类型匹配
                bool matchType = string.IsNullOrEmpty(cmbType.Text) || cmbType.Text.ToUpper() == $"{dgvFill.Rows[row].Cells["colType"].Value}".ToUpper();

                // 有与条件内容匹配的记录
                if (matchName && matchType)
                {
                    // 设定该行的值为当前单元格
                    dgvFill.CurrentCell = dgvFill.Rows[row].Cells["colValue"];
                    return;
                }
            }

            _ = MessageBox.Show($"没有符合条件的项目", "检索", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>
        /// 设定值按钮单击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void btnSetValue_Click(object sender, EventArgs e)
        {
            // 批量标签处理
            if (cmbBatch.SelectedIndex == 1 && !dgvFill.Rows.Cast<DataGridViewRow>().Any(r => (bool)(r.Cells["colCheck"].Value ?? false)))
            {
                _ = MessageBox.Show($"未有选择项", "警告", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DateTime start = DateTime.Now;
            lblActive.Text = cmbValueType.Text;
            progressBar.Value = 0;

            switch (cmbValueType.SelectedIndex)
            {
                case 0:
                    // 初始值
                    setInitValue();
                    break;
                case 1:
                    // 最大值
                    setMaxValue();
                    break;
                case 2:
                    // 自动值
                    auto();
                    break;
            }

            // 刷新底部状态栏
            progressBar.Value = 100;
            refreshFooter(DateTime.Now - start);
        }

        /// <summary>
        /// 设置初始值
        /// </summary>
        private void setInitValue()
        {
            // 读取模式
            string mode = selected!.DBBlock[cmbDbBlock.SelectedIndex].Mode;

            // 遍历表格
            foreach (DataGridViewRow row in dgvFill.Rows)
            {
                progressBar.Value = (int)((double)row.Index / dgvFill.Rows.Count * 100);

                // 单个标签处理的场合，跳过无选定标签
                if (cmbBatch.SelectedIndex == 1 && !(bool)(row.Cells["colCheck"].Value ?? false))
                {
                    continue;
                }

                string type = $"{row.Cells["colType"].Value}";
                string name = $"{row.Cells["colColumn"].Value}";
                string offset = $"{row.Cells["colOffset"].Value}";

                // 跳过无效标签
                if (mode.StartsWith("#", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(offset) ||
                    !mode.StartsWith("#", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(name) ||
                    string.IsNullOrEmpty(type))
                {
                    continue;
                }

                // 根据类型设定初期值
                int size = int.Parse($"{row.Cells["colSize"].Value ?? "1"}");
                if (size > 1)
                {
                    if (type == "CHAR")
                    {
                        row.Cells["colValue"].Value = PLC.ChangeType(string.Join(",", Enumerable.Repeat("32", size).ToArray()), type, 2, size).ToString(lastDisplayType);
                    }
                    else if (type == "STRING")
                    {
                        row.Cells["colValue"].Value = PLC.ChangeType("", type, 0, size).ToString(lastDisplayType);
                    }
                    else if (type == "DATE" || type == "DATETIME")
                    {
                        row.Cells["colValue"].Value = PLC.ChangeType("0001-01-01", type, 0, size).ToString(lastDisplayType);
                    }
                    else
                    {
                        row.Cells["colValue"].Value = PLC.ChangeType(string.Join(",", Enumerable.Repeat("0", size).ToArray()), type, 2, size).ToString(lastDisplayType);
                    }
                }
                else
                {
                    if (type == "CHAR")
                    {
                        row.Cells["colValue"].Value = PLC.ChangeType("32", type, 2, size).ToString(lastDisplayType);
                    }
                    else if (type == "STRING")
                    {
                        row.Cells["colValue"].Value = PLC.ChangeType("", type, 0, size).ToString(lastDisplayType);
                    }
                    else if (type == "DATE" || type == "DATETIME")
                    {
                        row.Cells["colValue"].Value = PLC.ChangeType("0001-01-01", type, 0, size).ToString(lastDisplayType);
                    }
                    else
                    {
                        row.Cells["colValue"].Value = PLC.ChangeType("0", type, 2, size).ToString(lastDisplayType);
                    }
                }
            }
        }

        /// <summary>
        /// 设置最大值
        /// </summary>
        private void setMaxValue()
        {
            // 读取模式
            string mode = selected!.DBBlock[cmbDbBlock.SelectedIndex].Mode;

            // 遍历表格
            foreach (DataGridViewRow row in dgvFill.Rows)
            {
                progressBar.Value = (int)((double)row.Index / dgvFill.Rows.Count * 100);

                // 单个标签处理的场合，跳过无选定标签
                if (cmbBatch.SelectedIndex == 1 && !(bool)(row.Cells["colCheck"].Value ?? false))
                {
                    continue;
                }

                string type = $"{row.Cells["colType"].Value}";
                string name = $"{row.Cells["colColumn"].Value}";
                string offset = $"{row.Cells["colOffset"].Value}";

                // 跳过无效标签
                if (mode.StartsWith("#", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(offset) ||
                    !mode.StartsWith("#", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(name) ||
                    string.IsNullOrEmpty(type))
                {
                    continue;
                }

                int size = int.Parse($"{row.Cells["colSize"].Value ?? "1"}");

                // 根据类型设定最大值
                switch (type)
                {
                    case "BOOL":
                        if (size > 1)
                        {
                            row.Cells["colValue"].Value = string.Join(",", Enumerable.Repeat((byte)1, size).ToArray());
                        }
                        else
                        {
                            row.Cells["colValue"].Value = PLC.ChangeType("1", type, 2, size).ToString(lastDisplayType);
                        }
                        break;
                    case "BYTE":
                        row.Cells["colValue"].Value = string.Join(",", Enumerable.Repeat(byte.MaxValue, size).ToArray());
                        break;
                    case "CHAR":
                        object objChar = PLC.ChangeType("*".PadRight(size, '*'), type, 0, size)!;
                        row.Cells["colValue"].Value = string.Join(",", objChar.ToString(lastDisplayType));
                        break;
                    case "SINT":
                        row.Cells["colValue"].Value = string.Join(",", Enumerable.Repeat(sbyte.MaxValue, size).ToArray());
                        break;
                    case "INT":
                        row.Cells["colValue"].Value = string.Join(",", Enumerable.Repeat(short.MaxValue, size).ToArray());
                        break;
                    case "DINT":
                        row.Cells["colValue"].Value = string.Join(",", Enumerable.Repeat(int.MaxValue, size).ToArray());
                        break;
                    case "LINT":
                        row.Cells["colValue"].Value = string.Join(",", Enumerable.Repeat(long.MaxValue, size).ToArray());
                        break;
                    case "USINT":
                        row.Cells["colValue"].Value = string.Join(",", Enumerable.Repeat(byte.MaxValue, size).ToArray());
                        break;
                    case "UINT":
                        row.Cells["colValue"].Value = string.Join(",", Enumerable.Repeat(ushort.MaxValue, size).ToArray());
                        break;
                    case "UDINT":
                        row.Cells["colValue"].Value = string.Join(",", Enumerable.Repeat(uint.MaxValue, size).ToArray());
                        break;
                    case "ULINT":
                        row.Cells["colValue"].Value = string.Join(",", Enumerable.Repeat(long.MaxValue, size).ToArray());
                        break;
                    case "REAL":
                        row.Cells["colValue"].Value = string.Join(",", Enumerable.Repeat(realMaxValue, size).ToArray());
                        break;
                    case "LREAL":
                        row.Cells["colValue"].Value = string.Join(",", Enumerable.Repeat(lrealMaxValue, size).ToArray());
                        break;
                    case "WORD":
                        row.Cells["colValue"].Value = PLC.ChangeType("".PadRight(size * 2, '*'), type, 0, size).ToString(lastDisplayType);
                        break;
                    case "DWORD":
                        row.Cells["colValue"].Value = PLC.ChangeType("".PadRight(size * 4, '*'), type, 0, size).ToString(lastDisplayType);
                        break;
                    case "LWORD":
                        row.Cells["colValue"].Value = PLC.ChangeType("".PadRight(size * 8, '*'), type, 0, size).ToString(lastDisplayType);
                        break;
                    case "DATE":
                        row.Cells["colValue"].Value = PLC.ChangeType(string.Join(",", Enumerable.Repeat("9999-12-31", size).ToArray()), type, 3, size).ToString(lastDisplayType);
                        break;
                    case "TIME":
                        row.Cells["colValue"].Value = PLC.ChangeType(string.Join(",", Enumerable.Repeat(int.MaxValue, size).ToArray()), type, 2, size).ToString(lastDisplayType);
                        break;
                    case "DATETIME":
                        row.Cells["colValue"].Value = PLC.ChangeType(string.Join(",", Enumerable.Repeat("2106-02-06 06:28:15", size).ToArray()), type, 3, size).ToString(lastDisplayType);
                        break;
                    case "STRING":
                        row.Cells["colValue"].Value = "*".PadRight(size, '*');
                        break;
                }
            }
        }

        /// <summary>
        /// 设置自动值
        /// </summary>
        private void auto()
        {
            bool boolValue = true;
            byte byteValue = 10;
            sbyte sintValue = 0;
            short intValue = 20;
            int dintValue = 100;
            byte usintValue = 128;
            long lintValue = 200;
            ushort uintValue = 300;
            uint udintValue = 400;
            ulong ulintValue = 500;
            float realValue = 600;
            float lrealValue = 700;
            char wordValue = '!';
            char dwordValue = '!';
            char ldwordValue = '!';
            DateTime dateValue = DateTime.Parse("2000-01-01");
            uint timeValue = 10 * 24 * 60 * 60 * 1000;
            char charValue = '!';
            char stringValue = '!';
            
            // 读取模式
            string mode = selected!.DBBlock[cmbDbBlock.SelectedIndex].Mode;

            foreach (DataGridViewRow row in dgvFill.Rows)
            {
                progressBar.Value = (int)((double)row.Index / dgvFill.Rows.Count * 100);

                // 单个标签处理的场合，跳过无选定标签
                if (cmbBatch.SelectedIndex == 1 && !(bool)(row.Cells["colCheck"].Value ?? false))
                {
                    continue;
                }

                string type = $"{row.Cells["colType"].Value}";
                string name = $"{row.Cells["colColumn"].Value}";
                string offset = $"{row.Cells["colOffset"].Value}";

                // 跳过无效标签
                if (mode.StartsWith("#", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(offset) ||
                    !mode.StartsWith("#", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(name) ||
                    string.IsNullOrEmpty(type))
                {
                    continue;
                }

                int length = int.Parse($"{row.Cells["colSize"].Value ?? "1"}");

                switch (type)
                {
                    case "BOOL":
                        if (length > 1)
                        {
                            row.Cells["colValue"].Value = string.Join(",", Enumerable.Range(boolValue ? 1 : 0, length).Select(i => i % 2));
                        }
                        else
                        {
                            row.Cells["colValue"].Value = boolValue;
                        }
                        boolValue = !boolValue;
                        break;
                    case "BYTE":
                        if (length > 1)
                        {
                            byte[] array = new byte[length];
                            for (int i = 0; i < length; i++)
                            {
                                array[i] = byteValue;

                                if (byteValue + 1 >= byte.MaxValue)
                                {
                                    byteValue = 10;
                                }
                                else
                                {
                                    byteValue += 1;
                                }
                            }

                            row.Cells["colValue"].Value = PLC.ChangeType(string.Join(",", array), type, 0, length).ToString(lastDisplayType);
                        }
                        else
                        {
                            row.Cells["colValue"].Value = PLC.ChangeType($"{byteValue}", type, 0, length).ToString(lastDisplayType);

                            if (byteValue + 1 >= byte.MaxValue)
                            {
                                byteValue = 10;
                            }
                            else
                            {
                                byteValue += 1;
                            }
                        }
                        break;
                    case "SINT":
                        if (length > 1)
                        {
                            sbyte[] array = new sbyte[length];
                            for (int i = 0; i < length; i++)
                            {
                                array[i] = sintValue;

                                if (sintValue + 1 >= sbyte.MaxValue)
                                {
                                    sintValue = 0;
                                }
                                else
                                {
                                    sintValue += 1;
                                }
                            }

                            row.Cells["colValue"].Value = string.Join(",", array);
                        }
                        else
                        {
                            row.Cells["colValue"].Value = sintValue;

                            if (sintValue + 1 >= sbyte.MaxValue)
                            {
                                sintValue = 0;
                            }
                            else
                            {
                                sintValue += 1;
                            }
                        }
                        break;
                    case "INT":
                        if (length > 1)
                        {
                            short[] array = new short[length];
                            for (int i = 0; i < length; i++)
                            {
                                array[i] = intValue;

                                if (intValue + 10 >= short.MaxValue)
                                {
                                    intValue = 20;
                                }
                                else
                                {
                                    intValue += 10;
                                }
                            }

                            row.Cells["colValue"].Value = string.Join(",", array);
                        }
                        else
                        {
                            row.Cells["colValue"].Value = intValue;

                            if (intValue + 10 >= short.MaxValue)
                            {
                                intValue = 20;
                            }
                            else
                            {
                                intValue += 10;
                            }
                        }
                        break;
                    case "DINT":
                        if (length > 1)
                        {
                            int[] array = new int[length];
                            for (int i = 0; i < length; i++)
                            {
                                array[i] = dintValue;

                                if (dintValue + 10 >= int.MaxValue)
                                {
                                    dintValue = 100;
                                }
                                else
                                {
                                    dintValue += 10;
                                }
                            }

                            row.Cells["colValue"].Value = string.Join(",", array);
                        }
                        else
                        {
                            row.Cells["colValue"].Value = dintValue;

                            if (dintValue + 10 >= int.MaxValue)
                            {
                                dintValue = 100;
                            }
                            else
                            {
                                dintValue += 10;
                            }
                        }
                        break;
                    case "LINT":
                        if (length > 1)
                        {
                            long[] array = new long[length];
                            for (int i = 0; i < length; i++)
                            {
                                array[i] = lintValue;

                                if (lintValue + 100 >= long.MaxValue)
                                {
                                    lintValue = 200;
                                }
                                else
                                {
                                    lintValue += 100;
                                }
                            }

                            row.Cells["colValue"].Value = string.Join(",", array);
                        }
                        else
                        {
                            row.Cells["colValue"].Value = lintValue;

                            if (lintValue + 100 >= long.MaxValue)
                            {
                                lintValue = 200;
                            }
                            else
                            {
                                lintValue += 100;
                            }
                        }
                        break;
                    case "USINT":
                        if (length > 1)
                        {
                            byte[] array = new byte[length];
                            for (int i = 0; i < length; i++)
                            {
                                array[i] = usintValue;

                                if (usintValue + 1 >= byte.MaxValue)
                                {
                                    usintValue = 128;
                                }
                                else
                                {
                                    usintValue += 1;
                                }
                            }

                            row.Cells["colValue"].Value = string.Join(",", array);
                        }
                        else
                        {
                            row.Cells["colValue"].Value = usintValue;

                            if (usintValue + 1 >= byte.MaxValue)
                            {
                                usintValue = 128;
                            }
                            else
                            {
                                usintValue += 1;
                            }
                        }
                        break;
                    case "UINT":
                        if (length > 1)
                        {
                            ushort[] array = new ushort[length];
                            for (int i = 0; i < length; i++)
                            {
                                array[i] = uintValue;

                                if (uintValue + 10 >= ushort.MaxValue)
                                {
                                    uintValue = 300;
                                }
                                else
                                {
                                    uintValue += 10;
                                }
                            }

                            row.Cells["colValue"].Value = string.Join(",", array);
                        }
                        else
                        {
                            row.Cells["colValue"].Value = uintValue;

                            if (uintValue + 10 >= ushort.MaxValue)
                            {
                                uintValue = 300;
                            }
                            else
                            {
                                uintValue += 10;
                            }
                        }
                        break;
                    case "UDINT":
                        if (length > 1)
                        {
                            uint[] array = new uint[length];
                            for (int i = 0; i < length; i++)
                            {
                                array[i] = udintValue;

                                if (udintValue + 10 >= uint.MaxValue)
                                {
                                    udintValue = 400;
                                }
                                else
                                {
                                    udintValue += 10;
                                }
                            }

                            row.Cells["colValue"].Value = string.Join(",", array);
                        }
                        else
                        {
                            row.Cells["colValue"].Value = udintValue;

                            if (udintValue + 10 >= uint.MaxValue)
                            {
                                udintValue = 400;
                            }
                            else
                            {
                                udintValue += 10;
                            }
                        }
                        break;
                    case "ULINT":
                        if (length > 1)
                        {
                            ulong[] array = new ulong[length];
                            for (int i = 0; i < length; i++)
                            {
                                array[i] = ulintValue;

                                if (ulintValue + 100 >= ulong.MaxValue)
                                {
                                    ulintValue = 500;
                                }
                                else
                                {
                                    ulintValue += 100;
                                }
                            }

                            row.Cells["colValue"].Value = string.Join(",", array);
                        }
                        else
                        {
                            row.Cells["colValue"].Value = ulintValue;

                            if (ulintValue + 100 >= ulong.MaxValue)
                            {
                                ulintValue = 500;
                            }
                            else
                            {
                                ulintValue += 100;
                            }
                        }
                        break;
                    case "REAL":
                        if (length > 1)
                        {
                            string[] array = new string[length];
                            for (int i = 0; i < length; i++)
                            {
                                array[i] = $"{realValue}.001";

                                if (realValue + 10 >= realMaxValue)
                                {
                                    realValue = 600;
                                }
                                else
                                {
                                    realValue += 10;
                                }
                            }

                            row.Cells["colValue"].Value = string.Join(",", array);
                        }
                        else
                        {
                            row.Cells["colValue"].Value = $"{realValue}.001";

                            if (realValue + 10 >= realMaxValue)
                            {
                                realValue = 600;
                            }
                            else
                            {
                                realValue += 10;
                            }
                        }
                        break;
                    case "LREAL":
                        if (length > 1)
                        {
                            string[] array = new string[length];
                            for (int i = 0; i < length; i++)
                            {
                                array[i] = $"{lrealValue}.001";

                                if (lrealValue + 10 >= lrealMaxValue)
                                {
                                    lrealValue = 600;
                                }
                                else
                                {
                                    lrealValue += 10;
                                }
                            }

                            row.Cells["colValue"].Value = string.Join(",", array);
                        }
                        else
                        {
                            row.Cells["colValue"].Value = $"{lrealValue}.001";

                            if (lrealValue + 10 >= lrealMaxValue)
                            {
                                lrealValue = 700;
                            }
                            else
                            {
                                lrealValue += 10;
                            }
                        }
                        break;
                    case "WORD":
                        char[] wordArray = new char[length * 2];

                        for (int i = 0; i < length; i++)
                        {
                            wordArray[i * 2] = wordValue;
                            wordArray[i * 2 + 1] = (char)(wordValue + 1);

                            if (wordValue + 2 > '~')
                            {
                                wordValue = '!';
                            }
                            else
                            {
                                wordValue = (char)(wordValue + 2);
                            }
                        }

                        row.Cells["colValue"].Value = PLC.ChangeType(string.Concat(wordArray), type, 0, length).ToString(lastDisplayType);
                        break;
                    case "DWORD":
                        char[] dwordArray = new char[length * 4];

                        for (int i = 0; i < length; i++)
                        {
                            for (int j = 0; j < 4; j++)
                            {
                                dwordArray[i * 4 + j] = (char)(dwordValue + j);
                            }

                            if (dwordValue + 4 > '~')
                            {
                                dwordValue = '!';
                            }
                            else
                            {
                                dwordValue = (char)(dwordValue + 4);
                            }
                        }

                        row.Cells["colValue"].Value = PLC.ChangeType(string.Concat(dwordArray), type, 0, length).ToString(lastDisplayType);
                        break;
                    case "LWORD":
                        char[] ldwordArray = new char[length * 8];

                        for (int i = 0; i < length; i++)
                        {
                            for (int j = 0; j < 8; j++)
                            {
                                ldwordArray[i * 8 + j] = (char)(ldwordValue + j);
                            }

                            if (ldwordValue + 8 > '~')
                            {
                                ldwordValue = '!';
                            }
                            else
                            {
                                ldwordValue = (char)(ldwordValue + 8);
                            }
                        }

                        row.Cells["colValue"].Value = PLC.ChangeType(string.Concat(ldwordArray), type, 0, length).ToString(lastDisplayType);
                        break;
                    case "DATE":
                        DATE[] dateArray = new DATE[length];

                        for (int i = 0; i < length; i++)
                        {
                            dateArray[i] = new DATE
                            {
                                String = dateValue.ToString("yyyy-MM-dd")
                            };

                            if (dateValue.AddDays(1) > DateTime.Parse("2106-02-06"))
                            {
                                dateValue = DateTime.Parse("2000-01-01");
                            }
                            else
                            {
                                dateValue = dateValue.AddDays(1);
                            }
                        }
                        row.Cells["colValue"].Value = dateArray.ToString(lastDisplayType);
                        break;
                    case "TIME":
                        TIME[] timeArray = new TIME[length];

                        for (int i = 0; i < length; i++)
                        {
                            timeArray[i] = new TIME
                            {
                                Dec = timeValue
                            };
                            timeValue = timeValue + (60 * 60 * 1000 + 10 * 60 * 1000 + 10 * 1000 + 100); // 1H_10M_10S_100MS
                        }
                        row.Cells["colValue"].Value = timeArray.ToString(lastDisplayType);
                        break;
                    case "DATETIME":
                        DATETIME[] datetimeArray = new DATETIME[length];
                        DateTime dateTime = DateTime.Now;
                        double days = 0;
                        double hours = 0;
                        double minutes = 0;
                        double seconds = 0;

                        for (int i = 0; i < length; i++)
                        {
                            datetimeArray[i] = new DATETIME
                            {
                                String = dateTime.AddDays(days).AddHours(hours).AddMinutes(minutes).AddSeconds(seconds).ToString("yyyy-MM-dd HH:mm:ss")
                            };
                            days += 1;
                            hours += 1;
                            minutes += 1;
                            seconds += 10;
                        }
                        row.Cells["colValue"].Value = datetimeArray.ToString(lastDisplayType);
                        break;
                    case "STRING":
                        int sizeString = int.Parse($"{row.Cells["colSize"].Value ?? "1"}");
                        char[] str = new char[sizeString];
                        for (int i = 0; i < sizeString; i++)
                        {
                            str[i] = stringValue;

                            if (stringValue + 1 > '~')
                            {
                                stringValue = '!';
                            }
                            else
                            {
                                stringValue = (char)(stringValue + 1);
                            }
                        }
                        row.Cells["colValue"].Value = new string(str);

                        break;
                    case "CHAR":
                        int sizeChar = int.Parse($"{row.Cells["colSize"].Value ?? "1"}");
                        char[] charArray = new char[sizeChar];
                        for (int i = 0; i < sizeChar; i++)
                        {
                            charArray[i] = (char)(charValue + 1);

                            if (charValue + 1 > '~')
                            {
                                charValue = '!';
                            }
                            else
                            {
                                charValue = (char)(charValue + 1);
                            }
                        }

                        row.Cells["colValue"].Value = PLC.ChangeType(string.Concat(charArray), type, 0, length).ToString(lastDisplayType);
                        break;
                }
            }
        }

        /// <summary>
        /// 类型转换
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void cmbDisplayType_SelectedIndexChanged(object sender, EventArgs e)
        {
            // 遍历表格
            foreach (DataGridViewRow row in dgvFill.Rows)
            {
                // 类型
                string type = $"{row.Cells["colType"].Value}".ToUpper();

                // 跳过未指定类型的记录
                string[] checkType = ["BYTE", "CHAR", "WORD", "DWORD", "LWORD", "DATE", "TIME", "DATETIME"];
                if (!checkType.Contains(type))
                {
                    continue;
                }

                // 跳过未初始化的记录
                if (row.Cells["colValue"].Value is null)
                {
                    continue;
                }

                // 值
                string value = $"{row.Cells["colValue"].Value}";
                // 长度
                int size = int.Parse($"{row.Cells["colSize"].Value ?? 1}");

                // 跳过未指定值的记录
                if (string.IsNullOrEmpty(value))
                {
                    if (lastDisplayType == 0)
                    {
                        value = "\0";
                    }
                    else
                    {
                        continue;
                    }
                }

                row.Cells["colValue"].Value = PLC.ChangeType(value, type, lastDisplayType, size)!.ToString(cmbDisplayType.SelectedIndex);
            }

            lastDisplayType = cmbDisplayType.SelectedIndex;
        }

        /// <summary>
        /// 全选复选框值变更事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void chkAll_CheckedChanged(object sender, EventArgs e)
        {
            // 判断全选是否有效
            if (isChkAllEnabled)
            {
                isChkAllEnabled = false;
                foreach (DataGridViewRow row in dgvFill.Rows)
                {
                    // 全选的场合、将有任务名称的任务设为选中状态
                    // 未全选的场合、将所任务设为未选中状态
                    row.Cells["colCheck"].Value = !string.IsNullOrEmpty(row.Cells["colName"].Value?.ToString()) && chkAll.Checked;
                }
                isChkAllEnabled = true;
            }
        }

        /// <summary>
        /// 单元格单击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void dgvFill_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            // 选择
            if (e.ColumnIndex == dgvFill.Columns["colCheck"].Index)
            {
                dgvFill.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
            // 追加
            else if (e.ColumnIndex == dgvFill.Columns["colAdd"].Index)
            {
                lblActive.Text = "追加";
                dgvFill.Rows.Insert(e.RowIndex);
            }
            // 删除
            else if (e.ColumnIndex == dgvFill.Columns["colRemove"].Index)
            {
                lblActive.Text = "删除";
                dgvFill.Rows.RemoveAt(e.RowIndex);

                // 最少显示一行
                if (dgvFill.Rows.Count < 1)
                {
                    dgvFill.Rows.Add();
                }
            }
        }

        /// <summary>
        /// 单元格值变更事件
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void dgvFill_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            // 选择列
            if (e.ColumnIndex == 0 && isChkAllEnabled)
            {
                isChkAllEnabled = false;
                chkAll.Checked = dgvFill.Rows.Cast<DataGridViewRow>().All(r => (bool)(r.Cells["colCheck"].Value ?? false));
                isChkAllEnabled = true;
            }
        }

        /// <summary>
        /// 单元格校验事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void dgvFill_CellValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {
            DataGridViewRow currentRow = ((DataGridView)sender).CurrentRow;

            // 取得单元格内容
            string value = $"{e.FormattedValue}";
            // 取得内容长度
            int size = int.Parse($"{currentRow.Cells["colSize"].Value ?? "1"}");

            // 类型
            if (e.ColumnIndex == dgvFill.Columns["colType"].Index)
            {
                if (string.IsNullOrEmpty(value))
                {
                    return;
                }

                string checkValue = $"{currentRow.Cells["colValue"].Value}";
                if (!string.IsNullOrEmpty(checkValue) && !validating(value, checkValue, lastDisplayType, size))
                {
                    e.Cancel = true;
                    _ = MessageBox.Show($"类型选择有误！\r\n{value}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            // 值
            else if (e.ColumnIndex == dgvFill.Columns["colValue"].Index)
            {
                string type = $"{currentRow.Cells["colType"].Value}";

                if (type == "BOOL" && size == 1)
                {
                    value = value == "1" ? "True" : (value == "0" || string.IsNullOrEmpty(value)) ? "False" : value;
                    BeginInvoke(() =>
                    {
                        if (currentRow.Index > -1)
                        {
                            currentRow.Cells["colValue"].Value = value;
                        }
                    });
                }
                else if (string.IsNullOrEmpty(value))
                {
                    return;
                }

                if (!validating(type, value, lastDisplayType, size))
                {
                    e.Cancel = true;
                    _ = MessageBox.Show($"输入内容有误！\r\n{value}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    BeginInvoke(() =>
                    {
                        if (currentRow.Index > -1)
                        {
                            currentRow.Cells["colValue"].Value = PLC.ChangeType(value, type, lastDisplayType, size).ToString(lastDisplayType);
                        }
                    });
                }
            }
        }

        /// <summary>
        /// 表格键盘按下事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void dgvFill_KeyDown(object sender, KeyEventArgs e)
        {
            DataGridViewRow currentRow = ((DataGridView)sender).CurrentRow;
            DataGridViewCell currentCell = ((DataGridView)sender).CurrentCell;

            // Check
            if (ModifierKeys == Keys.None && e.KeyCode == Keys.Space)
            {
                // 选择列
                if (currentCell.ColumnIndex == dgvFill.Columns["colCheck"].Index)
                {
                    foreach (DataGridViewCell cell in dgvFill.SelectedCells)
                    {
                        // 当前单元格以外的选择列
                        if (cell.ColumnIndex == 0 && cell != currentCell)
                        {
                            // 变更高亮选择的行的选中状态
                            cell.Value = !(bool)currentCell.Value;
                        }
                    }
                }
            }
            // Delete
            else if (ModifierKeys == Keys.None && e.KeyCode == Keys.Delete)
            {
                string type = $"{currentRow.Cells["colType"].Value}";
                int size = int.Parse($"{currentRow.Cells["colSize"].Value ?? "1"}");

                switch (type)
                {
                    case "BOOL":
                        currentCell.Value = size > 1 ? string.Join(',', new byte[size]) : "False";
                        break;
                    case "STRING":
                        currentCell.Value = "";
                        break;
                    case "CHAR":
                        currentCell.Value = new CHAR() { Dec = 0 }.ToString(lastDisplayType);
                        break;
                    case "WORD":
                        currentCell.Value = new WORD() { Dec = 0 }.ToString(lastDisplayType);
                        break;
                    case "DWORD":
                        currentCell.Value = new DWORD() { Dec = 0 }.ToString(lastDisplayType);
                        break;
                    case "LWORD":
                        currentCell.Value = new LWORD() { Dec = 0 }.ToString(lastDisplayType);
                        break;
                    case "DATE":
                        currentCell.Value = new DATE() { Dec = 0 }.ToString(lastDisplayType);
                        break;
                    case "TIME":
                        currentCell.Value = new TIME() { Dec = 0 }.ToString(lastDisplayType);
                        break;
                    case "DATETIME":
                        currentCell.Value = new DATETIME() { String = "0001-01-01" }.ToString(lastDisplayType);
                        break;
                    default:
                        currentCell.Value = size > 1 ? string.Join(',', new byte[size]) : 0;
                        break;
                }

            }
            // Ctrl + V
            else if (ModifierKeys == Keys.Control && e.KeyCode == Keys.V)
            {
                // 值列
                if (currentCell != null && currentCell.ColumnIndex == dgvFill.Columns["colValue"].Index)
                {
                    string value = Clipboard.GetText();
                    int size = int.Parse($"{currentRow.Cells["colSize"].Value ?? "1"}");

                    if (!validating($"{currentRow.Cells["colType"].Value}", value, lastDisplayType, size))
                    {
                        _ = MessageBox.Show($"粘贴内容！\r\n{value}", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    else
                    {
                        currentCell.Value = value;
                    }
                }
            }
        }

        /// <summary>
        /// 表格行追加事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void dgvFill_RowsAdded(object sender, DataGridViewRowsAddedEventArgs e)
        {
            // 刷新底部状态栏
            refreshFooter();
        }

        /// <summary>
        /// 表格行删除事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void dgvFill_RowsRemoved(object sender, DataGridViewRowsRemovedEventArgs e)
        {
            // 刷新底部状态栏
            refreshFooter();
        }

        /// <summary>
        /// 当前单元格变更事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void dgvFill_CurrentCellChanged(object sender, EventArgs e)
        {
            // 刷新底部状态栏
            refreshFooter();
        }

        /// <summary>
        /// 表格行绘制事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void dgvFill_RowPostPaint(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            DataGridView grid = (DataGridView)sender;

            // 设置偶数行背景色
            if (e.RowIndex % 2 != 0)
            {
                grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.AliceBlue;
            }
        }

        /// <summary>
        /// 右下角活动显示文本框值改变事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void lblActive_TextChanged(object sender, EventArgs e)
        {
            // 刷新文本框
            lblActive.Refresh();
        }

        /// <summary>
        /// 标签检索框键盘敲击事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void txtName_KeyPress(object sender, KeyPressEventArgs e)
        {
            // 回车
            if (e.KeyChar == (char)Keys.Enter)
            {
                // 同检按钮
                btnSearch_Click(btnSearch, new EventArgs());
            }
        }

        /// <summary>
        /// 刷新表格
        /// </summary>
        /// <param name="db">DB块数据</param>
        /// <param name="time">时间戳</param>
        /// <param name="display">0: Char、1: Hex、2: Dec、3: String</param>
        private void refresh(object? db, DateTime time, int display = 0)
        {
            if (db == null)
            {
                return;
            }

            // 行号
            int row = 0;
            // 变更行
            List<int> changedRow = new List<int>();

            // 读取模式
            string mode = selected!.DBBlock[cmbDbBlock.SelectedIndex].Mode;

            if (db is List<PlcPoint> list)
            {
                // 刷新表格
                foreach (PlcPoint point in list)
                {
                    if (mode.StartsWith("#", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(point.Offset) ||
                        !mode.StartsWith("#", StringComparison.OrdinalIgnoreCase) && string.IsNullOrEmpty(point.Name))
                    {
                        continue;
                    }

                    // 单个标签处理(API读取)时，跳过无选定标签
                    if (cmbBatch.SelectedIndex == 1 && !(bool)(dgvFill.Rows[row].Cells["colCheck"].Value ?? false))
                    {
                        row++;
                        continue;
                    }

                    string type = $"{dgvFill.Rows[row].Cells["colType"].Value}";
                    int size = int.Parse($"{dgvFill.Rows[row].Cells["colSize"].Value ?? "1"}");
                    string sourceValue = $"{dgvFill.Rows[row].Cells["colSourceValue"].Value}";
                    object obj = point.Value!;
                    string read = obj.ToString(2);
                    dgvFill.Rows[row].Cells["colValue"].Value = obj.ToString(display);

                    if (read != sourceValue || string.IsNullOrEmpty($"{dgvFill.Rows[row].Cells["colTimestamp"].Value}"))
                    {
                        // 源值
                        dgvFill.Rows[row].Cells["colSourceValue"].Value = read;
                        // 时间戳
                        dgvFill.Rows[row].Cells["colTimestamp"].Value = time.ToString("HH:mm:ss.fff");
                        // 更新次数
                        int.TryParse($"{dgvFill.Rows[row].Cells["colUpdateCount"].Value}", out int count);
                        dgvFill.Rows[row].Cells["colUpdateCount"].Value = isFirst ? 0 : (count < int.MaxValue ? count + 1 : count);
                        // 变更行
                        changedRow.Add(row);
                    }

                    row++;
                    progressBar.Value = (int)((double)dgvFill.Rows.Count / list.Count * 100);
                }
            }
            else
            {
                // 取得DB块项目
                PropertyInfo[] propertyInfo = db.GetType().GetProperties();

                // 刷新表格
                foreach (PropertyInfo property in propertyInfo)
                {
                    if (mode.StartsWith("#", StringComparison.OrdinalIgnoreCase))
                    {
                        // 获取偏移量特性
                        Attribute? attribute = property.GetCustomAttributes().FirstOrDefault(x => x.GetType().Name == "PlcOffsetAttribute");
                        if (attribute == null) continue;
                    }
                    else
                    {
                        // 获取属性名特性
                        JsonPropertyNameAttribute? column = property.GetCustomAttribute(typeof(JsonPropertyNameAttribute)) as JsonPropertyNameAttribute;
                        // 标签
                        string name = string.IsNullOrEmpty(column?.Name) ? property.Name : column.Name;
                        if (string.IsNullOrEmpty(name)) continue;
                    }

                    // 单个标签处理(API读取)时，跳过无选定标签
                    if (cmbBatch.SelectedIndex == 1 && !(bool)(dgvFill.Rows[row].Cells["colCheck"].Value ?? false))
                    {
                        row++;
                        continue;
                    }

                    string type = $"{dgvFill.Rows[row].Cells["colType"].Value}";
                    int size = int.Parse($"{dgvFill.Rows[row].Cells["colSize"].Value ?? "1"}");
                    string sourceValue = $"{dgvFill.Rows[row].Cells["colSourceValue"].Value}";
                    object obj = property.GetValue(db)!.ChangeType(property)!;
                    string read = obj.ToString(2);
                    dgvFill.Rows[row].Cells["colValue"].Value = obj.ToString(display);
                    
                    if (read != sourceValue || string.IsNullOrEmpty($"{dgvFill.Rows[row].Cells["colTimestamp"].Value}"))
                    {
                        // 源值
                        dgvFill.Rows[row].Cells["colSourceValue"].Value = read;
                        // 时间戳
                        dgvFill.Rows[row].Cells["colTimestamp"].Value = time.ToString("HH:mm:ss.fff");
                        // 更新次数
                        int.TryParse($"{dgvFill.Rows[row].Cells["colUpdateCount"].Value}", out int count);
                        dgvFill.Rows[row].Cells["colUpdateCount"].Value = isFirst ? 0 : (count < int.MaxValue ? count + 1 : count);
                        // 变更行
                        changedRow.Add(row);
                    }

                    row++;
                    progressBar.Value = (int)((double)dgvFill.Rows.Count / propertyInfo.Length * 100);
                }
            }

            // 有变更
            if (changedRow.Any())
            {
                row = 0;
                // 遍历表格（更新色）
                foreach (DataGridViewRow item in dgvFill.Rows)
                {
                    item.Cells["colValue"].Style.ForeColor = isFirst ? item.DefaultCellStyle.ForeColor : Color.Red;

                    if (changedRow.Contains(row))
                    {
                        item.Cells["colValue"].Style.ForeColor = isFirst ? item.DefaultCellStyle.ForeColor : Color.Red;
                    }
                    else
                    {
                        item.Cells["colValue"].Style.ForeColor = item.DefaultCellStyle.ForeColor;
                    }
                    row++;
                }
            }
        }

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="model">模型</param>
        /// <returns>实体对象</returns>
        public object? Read(DBBlock db)
        {
            object? point = null;

            DateTime time;

            if (listPoint != null)
            {
                if (string.IsNullOrEmpty(url))
                {
                    // 地址读取
                    if (db.Mode.StartsWith("#", StringComparison.OrdinalIgnoreCase))
                    {
                        // 获取起始地址
                        (uint, uint) start = listPoint.GetStartByteAddress();
                        // 获取字节长度
                        uint size = listPoint.GetByteLength();

                        time = DateTime.Now;
                        byte[] bytes = plcReadAddress(db.Mode[1..], start.Item1, start.Item2, size - start.Item2);
                        elapsedTime = DateTime.Now - time;
                        listPoint.FromBytes(bytes);
                    }
                    // 标签读取
                    else
                    {
                        // 读取PLC
                        time = DateTime.Now;
                        object[] read = plcRead(db.Mode, listPoint);
                        elapsedTime = DateTime.Now - time;
                        listPoint.FromObjects(read);
                    }
                }
                else
                {
                    // 读取点位内容
                    time = DateTime.Now;
                    JObject? record = ReadRequest(db);
                    elapsedTime = DateTime.Now - time;

                    if (record != null)
                    {
                        string? context = record.GetValue($"{terminal}")?.ToObject<JObject>()?.GetValue($"{db.Type}")?.ToString();

                        if (!string.IsNullOrEmpty(context))
                        {
                            // 反序列化
                            listPoint.FromBytes(Convert.FromBase64String(context));
                        }
                    }
                    else
                    {
                        _ = MessageBox.Show($"DB块有误！", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return point;
                    }
                }
                point = listPoint;
            }
            else
            {
                // 查找类型
                Type? type = assemblies.GetExportedType(db.Type);

                if (type != null)
                {
                    // 实例化点位
                    point = Activator.CreateInstance(type);

                    if (point == null)
                    {
                        _ = MessageBox.Show($"DB块有误！", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return point;
                    }

                    if (string.IsNullOrEmpty(url))
                    {
                        // 地址读取
                        if (db.Mode.StartsWith("#", StringComparison.OrdinalIgnoreCase))
                        {
                            // 获取起始地址
                            (uint, uint) start = point.GetStartByteAddress();
                            // 获取字节长度
                            uint size = point.GetByteLength();

                            time = DateTime.Now;
                            byte[] bytes = plcReadAddress(db.Mode[1..], start.Item1, start.Item2, size - start.Item2);
                            elapsedTime = DateTime.Now - time;
                            point.FromBytes(bytes);
                        }
                        // 标签读取
                        else
                        {
                            time = DateTime.Now;
                            object[] read = plcRead(db.Mode, point);
                            elapsedTime = DateTime.Now - time;
                            point.FromObjects(read);
                        }
                    }
                    else
                    {
                        // 读取点位内容
                        time = DateTime.Now;
                        JObject? record = ReadRequest(db);
                        elapsedTime = DateTime.Now - time;

                        if (record != null)
                        {
                            string? context = record.GetValue($"{terminal}")?.ToObject<JObject>()?.GetValue($"{db.Type}")?.ToString();

                            if (!string.IsNullOrEmpty(context))
                            {
                                // 反序列化
                                point.FromBytes(Convert.FromBase64String(context));
                            }
                        }
                        else
                        {
                            _ = MessageBox.Show($"DB块有误！", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return point;
                        }
                    }
                }
                else
                {
                    _ = MessageBox.Show($"DB块有误！", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return point;
                }
            }

            return point;
        }

        /// <summary>
        /// 读取 PLC
        /// </summary>
        /// <param name="db">DB块</param>
        /// <returns>结果</returns>
        public JObject? ReadRequest(DBBlock db)
        {
            JObject? read = null;

            if (selected != null && !string.IsNullOrEmpty(url))
            {
                // 请求内容
                object body = new
                {
                    selected.Terminal,
                    selected.Ip,
                    selected.Port,
                    selected.Type,
                    Db = db.DB,
                    Module = db.Type,
                    db.Mode
                };

                // 请求读取PLC
                read = Client.RequestPost($"{url}/Inovance/Read?isRecord=True&isCompress=True", new List<object>() { body });

                if (read == null)
                {
                    _ = MessageBox.Show($"读取PLC {url}/Inovance/Read?isRecord=True&isCompress=True Body: {body.ConvertJosn()} 失败");
                }
                else if ($"{read.GetValue("StatusCode")}" != "200")
                {
                    _ = MessageBox.Show(read.ToString());
                }
                else
                {
                    read = read.GetValue($"Record", StringComparison.OrdinalIgnoreCase)?.ToObject<JObject>();
                }
            }

            return read;
        }

        /// <summary>
        /// 写入 PlcAPI
        /// </summary>
        /// <param name="point">写入对象</param>
        /// <param name="db">DB块</param>
        /// <returns>实体对象</returns>
        public JObject? WriteRequest(object point, DBBlock db)
        {
            JObject? write = null;

            if (selected != null && !string.IsNullOrEmpty(url))
            {
                // 请求内容
                object body = new
                {
                    Terminal = new
                    {
                        selected.Terminal,
                        selected.Ip,
                        selected.Port,
                        selected.Type,
                        Db = db.DB,
                        Module = db.Type,
                        db.Mode
                    },
                    Context = point.ToBytes()
                };

                // 请求写入PLC
                write = Client.RequestPost($"{url}/Inovance/Write", new List<object>() { body });

                if (write == null)
                {
                    _ = MessageBox.Show($"写入PLC {url}/Inovance/Write Body: {body.ConvertJosn()} 失败");
                }
                else if ($"{write.GetValue("StatusCode")}" != "200")
                {
                    _ = MessageBox.Show(write.ToString());
                }
            }

            return write;
        }

        /// <summary>
        /// 写入 PlcAPI
        /// </summary>
        /// <param name="points">点位信息</param>
        /// <param name="db">DB块</param>
        /// <returns></returns>
        public JObject? WriteRequest(object points, int db, string module)
        {
            JObject? write = null;

            if (selected != null && !string.IsNullOrEmpty(url))
            {
                // 获取DB块
                DBBlock? dbBlock = selected.DBBlock.Where(x => x.Type == module).FirstOrDefault();

                // 请求内容
                object body = new
                {
                    Terminal = new
                    {
                        selected.Terminal,
                        selected.Ip,
                        selected.Port,
                        Db = db,
                        Module = module,
                        dbBlock?.Mode
                    },
                    Point = points
                };

                // 请求写入PLC
                write = Client.RequestPost($"{url}/Inovance/Write", new List<object>() { body });

                if (write == null)
                {
                    _ = MessageBox.Show($"写入PLC {url}/Inovance/Write Body: {body.ConvertJosn()} 失败");
                }
                else if ($"{write.GetValue("StatusCode")}" != "200")
                {
                    _ = MessageBox.Show(write.ToString());
                }
            }

            return write;
        }

        /// <summary>
        /// 实时监控处理
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void timer_Tick(object sender, EventArgs e)
        {
            timer.Stop();

            // 实时监控处理
            if (cmbBatch.SelectedIndex == 2)
            {
                // 获取DB块
                DBBlock? db = selected!.DBBlock[cmbDbBlock.SelectedIndex];

                if (db != null)
                {
                    DateTime start = DateTime.Now;
                    lblActive.Text = cmbBatch.Text;
                    progressBar.Value = 0;

                    // 读取 PLC
                    object? point = Read(db);

                    // 刷新表格
                    refresh(point, DateTime.Now, lastDisplayType);

                    // 刷新底部状态栏
                    refreshFooter(DateTime.Now - start);
                    progressBar.Value = 100;

                    isFirst = false;

                    timer.Start();
                }
            }
        }

        /// <summary>
        /// 处理类型变更事件
        /// </summary>
        /// <param name="sender">控件</param>
        /// <param name="e">参数</param>
        private void cmbBatch_SelectedIndexChanged(object sender, EventArgs e)
        {
            // 实时监控处理
            bool isRealTime = cmbBatch.SelectedIndex == 2;

            // 设备
            cmbTerminal.Enabled = !isRealTime;
            txtAddress.Enabled = !isRealTime;
            // DB块
            cmbDbBlock.Enabled = !isRealTime;
            // 读取
            //btnRead.Enabled = !isRealTime;
            // 写入
            btnWrite.Enabled = !isRealTime;
            // 全设备写入
            chkAllTerminal.Enabled = !isRealTime;
            // 批处理
            btnBatch.Enabled = !isRealTime;
            // 设定值
            cmbValueType.Enabled = !isRealTime;
            btnSetValue.Enabled = !isRealTime;

            // 实时监控处理
            if (isRealTime)
            {
                // 监控启动
                timer.Start();
            }
        }

        /// <summary>
        /// 校验
        /// </summary>
        /// <param name="type">类型</param>
        /// <param name="value">值</param>
        /// <param name="display">0: Char、1: Hex、2: Dec、3: String</param>
        /// <param name="size">长度</param>
        /// <returns>结果</returns>
        private bool validating(string type, string value, int display, int size = 1)
        {
            bool valid = true;

            try
            {
                _ = PLC.ChangeType(value, type, display, size);
            }
            catch
            {
                valid = false;
            }

            return valid;
        }
    }
}