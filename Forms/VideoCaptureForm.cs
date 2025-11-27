using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Dental.Business;
using Dental.Config;
using Dental.Utils;
using Dental.Video;

namespace Dental.Forms
{
    /// <summary>
    /// 设备切换请求事件参数
    /// </summary>
    public class DeviceChangeRequestedEventArgs : EventArgs
    {
        public int DeviceIndex { get; set; }
        public string MonikerString { get; set; }
    }

    /// <summary>
    /// 视频捕获窗体 - 提供视频设备配置和实时预览功能
    /// </summary>
    public class VideoCaptureForm : Form, IVideoFrameReceiver
    {
        #region 私有字段

        // 依赖注入的服务
        private VideoDeviceManager deviceManager;
        private VideoCapture videoCapture;
        private VideoCaptureHandler videoCaptureHandler;
        private ImageManager imageManager;
        private ConfigManager configManager;
        private LanguageManager languageManager;

        // 控件
        private PictureBox picPreview;
        private GroupBox grpVideoDevice;
        private ComboBox cmbVideoDevice;
        private GroupBox grpVideoSource;
        private ComboBox cmbVideoSource;
        private GroupBox grpCaptureSize;
        private ComboBox cmbCaptureSize;
        private Button btnSetting;
        private Button btnCapture;

        // 状态标志
        private bool isInitializing = true;

        #endregion

        #region 公共事件

        /// <summary>
        /// 设备切换请求事件
        /// </summary>
        public event EventHandler<DeviceChangeRequestedEventArgs> DeviceChangeRequested;

        /// <summary>
        /// 图像捕获完成事件
        /// </summary>
        public event EventHandler<string> OnImageCaptured;

        #endregion

        #region 构造函数

        /// <summary>
        /// 构造函数（依赖注入）
        /// </summary>
        public VideoCaptureForm(
            VideoDeviceManager devManager,
            VideoCapture vidCapture,
            VideoCaptureHandler vidHandler,
            ImageManager imgManager,
            ConfigManager cfgManager,
            LanguageManager langManager)
        {
            // 保存服务引用
            this.deviceManager = devManager;
            this.videoCapture = vidCapture;
            this.videoCaptureHandler = vidHandler;
            this.imageManager = imgManager;
            this.configManager = cfgManager;
            this.languageManager = langManager;

            // 初始化UI
            InitializeComponents();

            // 注册事件
            this.Load += VideoCaptureForm_Load;
            this.FormClosing += VideoCaptureForm_FormClosing;
            this.VisibleChanged += VideoCaptureForm_VisibleChanged;
            this.KeyDown += VideoCaptureForm_KeyDown;
        }

        #endregion

        #region UI初始化

        /// <summary>
        /// 初始化窗体和控件
        /// </summary>
        private void InitializeComponents()
        {
            // 窗体属性
            this.Text = "视频捕获";
            this.ClientSize = new Size(880, 700);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.TopMost = true;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.BackColor = ColorTranslator.FromHtml("#F0F0F0");
            this.Font = new Font("Tahoma", 8F);
            this.KeyPreview = true;  // 启用键盘事件预览

            // === 左侧预览区域 ===
            picPreview = new PictureBox();
            picPreview.Location = new Point(20, 20);
            picPreview.Size = new Size(640, 600);
            picPreview.BackColor = Color.Black;
            picPreview.SizeMode = PictureBoxSizeMode.StretchImage;
            picPreview.BorderStyle = BorderStyle.FixedSingle;
            this.Controls.Add(picPreview);

            // === GroupBox 1: Video Device ===
            grpVideoDevice = new GroupBox();
            grpVideoDevice.Text = "Video Device";
            grpVideoDevice.Location = new Point(680, 20);
            grpVideoDevice.Size = new Size(180, 160);
            grpVideoDevice.Font = new Font("Tahoma", 8F);
            this.Controls.Add(grpVideoDevice);

            cmbVideoDevice = new ComboBox();
            cmbVideoDevice.Location = new Point(10, 60);
            cmbVideoDevice.Size = new Size(160, 44);
            cmbVideoDevice.BackColor = Color.White;
            cmbVideoDevice.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbVideoDevice.Font = new Font("Tahoma", 8F);
            cmbVideoDevice.SelectedIndexChanged += cmbVideoDevice_SelectedIndexChanged;
            grpVideoDevice.Controls.Add(cmbVideoDevice);

            // === GroupBox 2: Video Source ===
            grpVideoSource = new GroupBox();
            grpVideoSource.Text = "Video Source";
            grpVideoSource.Location = new Point(680, 200);
            grpVideoSource.Size = new Size(180, 160);
            grpVideoSource.Font = new Font("Tahoma", 8F);
            this.Controls.Add(grpVideoSource);

            cmbVideoSource = new ComboBox();
            cmbVideoSource.Location = new Point(10, 60);
            cmbVideoSource.Size = new Size(160, 44);
            cmbVideoSource.BackColor = Color.White;
            cmbVideoSource.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbVideoSource.Font = new Font("Tahoma", 8F);
            cmbVideoSource.SelectedIndexChanged += cmbVideoSource_SelectedIndexChanged;
            grpVideoSource.Controls.Add(cmbVideoSource);

            // === GroupBox 3: Capture Size ===
            grpCaptureSize = new GroupBox();
            grpCaptureSize.Text = "Capture Size";
            grpCaptureSize.Location = new Point(680, 380);
            grpCaptureSize.Size = new Size(180, 160);
            grpCaptureSize.Font = new Font("Tahoma", 8F);
            this.Controls.Add(grpCaptureSize);

            cmbCaptureSize = new ComboBox();
            cmbCaptureSize.Location = new Point(10, 60);
            cmbCaptureSize.Size = new Size(160, 44);
            cmbCaptureSize.BackColor = Color.White;
            cmbCaptureSize.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbCaptureSize.Font = new Font("Tahoma", 8F);
            cmbCaptureSize.SelectedIndexChanged += cmbCaptureSize_SelectedIndexChanged;
            grpCaptureSize.Controls.Add(cmbCaptureSize);

            // === 按钮：Setting ===
            btnSetting = new Button();
            btnSetting.Text = "Setting";
            btnSetting.Location = new Point(680, 560);
            btnSetting.Size = new Size(180, 60);
            btnSetting.Font = new Font("Tahoma", 8F);
            btnSetting.Click += btnSetting_Click;
            this.Controls.Add(btnSetting);

            // === 按钮：Capture ===
            btnCapture = new Button();
            btnCapture.Text = "Capture";
            btnCapture.Location = new Point(680, 640);
            btnCapture.Size = new Size(180, 60);
            btnCapture.Font = new Font("Tahoma", 8F);
            btnCapture.Click += btnCapture_Click;
            this.Controls.Add(btnCapture);
        }

        #endregion

        #region 窗体事件

        /// <summary>
        /// 窗体加载事件
        /// </summary>
        private void VideoCaptureForm_Load(object sender, EventArgs e)
        {
            try
            {
                isInitializing = true;

                // 1. 应用多语言
                ApplyLanguage();

                // 2. 枚举视频设备
                List<VideoDeviceInfo> devices = deviceManager.EnumerateDevices();

                // 3. 检查设备数量
                if (devices.Count == 0)
                {
                    MessageBox.Show("未检测到视频设备，请检查摄像头连接！",
                        "设备检测", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    // 禁用所有控件
                    DisableAllControls();
                    return;
                }

                // 4. 填充Video Device下拉框
                cmbVideoDevice.Items.Clear();
                foreach (var device in devices)
                {
                    cmbVideoDevice.Items.Add($"{device.Name} (VID:{device.VID} PID:{device.PID})");
                }

                // 5. 读取配置并选择设备
                int savedDeviceIndex = configManager.GetInt("Video", "DeviceIndex", 0);
                if (savedDeviceIndex >= 0 && savedDeviceIndex < devices.Count)
                {
                    cmbVideoDevice.SelectedIndex = savedDeviceIndex;
                }
                else
                {
                    cmbVideoDevice.SelectedIndex = 0;
                }

                // 6. 填充Video Source下拉框
                cmbVideoSource.Items.Clear();
                cmbVideoSource.Items.Add("Video Tuner");
                cmbVideoSource.Items.Add("Composite");
                cmbVideoSource.Items.Add("S-Video");

                string savedSource = configManager.GetValue("Video", "VideoSource", "Video Tuner");
                int sourceIndex = cmbVideoSource.Items.IndexOf(savedSource);
                cmbVideoSource.SelectedIndex = (sourceIndex >= 0) ? sourceIndex : 0;

                // 7. 加载并填充Capture Size下拉框
                LoadCaptureSizes();

                // 8. 订阅VideoCaptureHandler，实现IVideoFrameReceiver接口接收视频帧
                videoCaptureHandler.Subscribe(this);

                isInitializing = false;

                DiagnosticLogger.Info("VideoCaptureForm初始化完成");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"窗体初始化失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                DiagnosticLogger.Error("VideoCaptureForm初始化失败", ex);
            }
        }

        /// <summary>
        /// 窗体关闭事件
        /// </summary>
        private void VideoCaptureForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                // 1. 阻止窗口关闭
                e.Cancel = true;

                // 2. 隐藏窗口
                this.Hide();

                // 3. 取消订阅（窗口隐藏时取消，避免不必要的帧处理）
                videoCaptureHandler.Unsubscribe(this);

                // 4. 记录日志
                DiagnosticLogger.Info("VideoCaptureForm已隐藏（预览继续）");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("窗口关闭处理失败", ex);
            }
        }

        /// <summary>
        /// 窗口可见性变化事件
        /// </summary>
        private void VideoCaptureForm_VisibleChanged(object sender, EventArgs e)
        {
            try
            {
                if (this.Visible)
                {
                    // 窗口显示时重新订阅
                    videoCaptureHandler.Subscribe(this);
                    DiagnosticLogger.Info("VideoCaptureForm显示，重新订阅视频帧");
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("处理窗口可见性变化失败", ex);
            }
        }

        #endregion

        #region IVideoFrameReceiver实现

        /// <summary>
        /// 实现IVideoFrameReceiver接口：接收视频帧并显示预览画面
        /// </summary>
        public void OnFrameReceived(Bitmap frame)
        {
            try
            {
                if (picPreview.InvokeRequired)
                {
                    picPreview.Invoke(new Action(() =>
                    {
                        UpdatePreview(frame);
                    }));
                }
                else
                {
                    UpdatePreview(frame);
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("显示预览帧失败", ex);
            }
        }

        /// <summary>
        /// 更新预览画面
        /// </summary>
        private void UpdatePreview(Bitmap frame)
        {
            try
            {
                // 防御性检查
                if (frame == null)
                    return;

                // 释放旧图像
                if (picPreview.Image != null)
                {
                    picPreview.Image.Dispose();
                }

                // 显示新帧（克隆避免线程冲突）
                picPreview.Image = (Bitmap)frame.Clone();
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("更新预览画面失败", ex);
            }
        }

        #endregion

        #region 设备切换

        /// <summary>
        /// 设备切换处理：触发事件通知MainForm
        /// </summary>
        private void cmbVideoDevice_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                // 初始化期间不触发切换
                if (isInitializing)
                {
                    return;
                }

                // 1. 获取选中的设备索引
                int newDeviceIndex = cmbVideoDevice.SelectedIndex;

                if (newDeviceIndex < 0)
                {
                    return;  // 无效选择
                }

                // 2. 获取设备的MonikerString
                List<VideoDeviceInfo> devices = deviceManager.EnumerateDevices();
                if (newDeviceIndex >= devices.Count)
                {
                    DiagnosticLogger.Warning($"设备索引{newDeviceIndex}超出范围");
                    return;
                }

                VideoDeviceInfo device = devices[newDeviceIndex];
                string monikerString = device.MonikerString;

                // 3. 触发事件，通知MainForm处理设备切换
                DeviceChangeRequested?.Invoke(this, new DeviceChangeRequestedEventArgs
                {
                    DeviceIndex = newDeviceIndex,
                    MonikerString = monikerString
                });

                DiagnosticLogger.Info($"请求切换到设备：Index={newDeviceIndex}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"设备切换请求失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                DiagnosticLogger.Error($"设备切换请求失败：Index={cmbVideoDevice.SelectedIndex}", ex);
            }
        }

        /// <summary>
        /// 设备切换完成后的回调方法（由MainForm调用，刷新UI）
        /// </summary>
        public void OnDeviceChangedCallback(int newDeviceIndex)
        {
            try
            {
                // 保存设备索引到Sys.ini
                configManager.SetValue("Video", "DeviceIndex", newDeviceIndex.ToString());
                deviceManager.CurrentDeviceIndex = newDeviceIndex;

                // 重新加载Capture Size下拉框（新设备支持的分辨率可能不同）
                LoadCaptureSizes();

                DiagnosticLogger.Info($"设备切换完成：Index={newDeviceIndex}");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("设备切换回调处理失败", ex);
            }
        }

        #endregion

        #region 分辨率设置

        /// <summary>
        /// 加载并填充Capture Size下拉框
        /// </summary>
        private void LoadCaptureSizes()
        {
            try
            {
                // 1. 获取当前设备索引
                int deviceIndex = cmbVideoDevice.SelectedIndex;

                if (deviceIndex < 0)
                {
                    return;
                }

                // 2. 获取设备支持的分辨率列表
                List<VideoCapability> capabilities = deviceManager.GetDeviceCapabilities(deviceIndex);

                if (capabilities.Count == 0)
                {
                    DiagnosticLogger.Warning($"设备{deviceIndex}未返回分辨率列表");
                    return;
                }

                // 3. 填充Capture Size下拉框
                cmbCaptureSize.Items.Clear();

                foreach (var cap in capabilities)
                {
                    string sizeText = $"{cap.Width}×{cap.Height}";

                    // 避免重复分辨率（有些设备会返回多个相同分辨率但帧率不同）
                    if (!cmbCaptureSize.Items.Contains(sizeText))
                    {
                        cmbCaptureSize.Items.Add(sizeText);
                    }
                }

                // 4. 读取配置并选择分辨率
                string savedSize = configManager.GetValue("Video", "CaptureSize", "640×480");
                int sizeIndex = cmbCaptureSize.Items.IndexOf(savedSize);

                if (sizeIndex >= 0)
                {
                    cmbCaptureSize.SelectedIndex = sizeIndex;
                }
                else
                {
                    // 如果配置的分辨率不支持，选择第一个
                    if (cmbCaptureSize.Items.Count > 0)
                    {
                        cmbCaptureSize.SelectedIndex = 0;
                    }
                }

                DiagnosticLogger.Info($"加载分辨率列表：共{cmbCaptureSize.Items.Count}个选项");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("加载分辨率列表失败", ex);
            }
        }

        /// <summary>
        /// Capture Size下拉框选择事件
        /// </summary>
        private void cmbCaptureSize_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                // 初始化期间不处理
                if (isInitializing)
                {
                    return;
                }

                if (cmbCaptureSize.SelectedIndex < 0)
                {
                    return;
                }

                // 获取选中的分辨率
                string selectedSize = cmbCaptureSize.SelectedItem.ToString();

                // 解析宽度和高度（格式："640×480"）
                string[] parts = selectedSize.Split('×');
                if (parts.Length != 2)
                {
                    DiagnosticLogger.Warning($"分辨率格式错误：{selectedSize}");
                    return;
                }

                int width = int.Parse(parts[0]);
                int height = int.Parse(parts[1]);

                // 保存到Sys.ini
                configManager.SetValue("Video", "CaptureSize", selectedSize);

                DiagnosticLogger.Info($"设置分辨率：{selectedSize}");

                // 触发设备重启以使新分辨率立即生效
                if (cmbVideoDevice.SelectedIndex >= 0)
                {
                    List<VideoDeviceInfo> devices = deviceManager.EnumerateDevices();
                    if (cmbVideoDevice.SelectedIndex < devices.Count)
                    {
                        string monikerString = devices[cmbVideoDevice.SelectedIndex].MonikerString;

                        DeviceChangeRequested?.Invoke(this, new DeviceChangeRequestedEventArgs
                        {
                            DeviceIndex = cmbVideoDevice.SelectedIndex,
                            MonikerString = monikerString
                        });

                        DiagnosticLogger.Info($"已触发设备重启，使分辨率立即生效");
                    }
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("设置分辨率失败", ex);
            }
        }

        #endregion

        #region 其他功能按钮

        /// <summary>
        /// 高级设置按钮：打开DirectShow设备属性页
        /// </summary>
        private void btnSetting_Click(object sender, EventArgs e)
        {
            try
            {
                // 调用VideoCapture的ShowPropertyPage方法（已在单元2中实现）
                videoCapture.ShowPropertyPage(this.Handle);

                DiagnosticLogger.Info("用户打开了设备属性页");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"打开设备属性页失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                DiagnosticLogger.Error("打开设备属性页失败", ex);
            }
        }

        /// <summary>
        /// 捕获图像按钮
        /// </summary>
        private void btnCapture_Click(object sender, EventArgs e)
        {
            try
            {
                // 1. 捕获当前帧
                Bitmap frame = videoCapture.CaptureFrame();

                if (frame == null)
                {
                    MessageBox.Show("捕获失败，请检查视频预览是否正常！", "错误",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // 2. 保存图像到temp目录（ImageManager已通过SetCurrentPatient设置患者，内部处理序号生成和文件保存，线程安全）
                string tempFilePath = imageManager.SaveTemporaryImage(frame);

                if (string.IsNullOrEmpty(tempFilePath))
                {
                    MessageBox.Show("保存图像失败，请检查磁盘空间和权限！", "错误",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // 3. 提示用户
                string fileName = Path.GetFileName(tempFilePath);
                MessageBox.Show($"图像已捕获！\n文件：{fileName}", "捕获成功",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                // 4. 触发事件通知MainForm刷新缩略图
                OnImageCaptured?.Invoke(this, tempFilePath);

                // 5. 记录日志
                DiagnosticLogger.Info($"捕获图像成功：{tempFilePath}");

                // 6. 释放Bitmap
                frame.Dispose();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"捕获图像失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                DiagnosticLogger.Error("捕获图像失败", ex);
            }
        }

        /// <summary>
        /// 键盘按键事件 - 回车键捕获图片
        /// </summary>
        private void VideoCaptureForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                // 触发Capture按钮点击
                btnCapture_Click(sender, e);
                e.Handled = true;  // 标记事件已处理
            }
        }

        /// <summary>
        /// Video Source下拉框选择事件
        /// </summary>
        private void cmbVideoSource_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                // 初始化期间不处理
                if (isInitializing)
                {
                    return;
                }

                if (cmbVideoSource.SelectedIndex < 0)
                {
                    return;
                }

                // 1. 获取选中的视频源
                string selectedSource = cmbVideoSource.SelectedItem.ToString();

                // 2. 保存到Sys.ini（仅保存配置，AForge.NET不支持Video Source设置）
                configManager.SetValue("Video", "VideoSource", selectedSource);

                // 3. 记录日志
                DiagnosticLogger.Info($"设置视频源（配置已保存，但AForge.NET不支持）：{selectedSource}");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("设置视频源失败", ex);
            }
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 禁用所有控件（无设备时）
        /// </summary>
        private void DisableAllControls()
        {
            cmbVideoDevice.Enabled = false;
            cmbVideoSource.Enabled = false;
            cmbCaptureSize.Enabled = false;
            btnSetting.Enabled = false;
            btnCapture.Enabled = false;
        }

        /// <summary>
        /// 应用多语言
        /// </summary>
        private void ApplyLanguage()
        {
            try
            {
                // 1. 从Sys.ini读取语言索引（1-5，1-based）
                int langIndex = configManager.GetInt("Video", "Language", 2);  // 默认2=简体中文

                // 2. 设置LanguageManager的当前语言（转换为0-based索引）
                languageManager.SetLanguage(langIndex - 1);

                // 3. 应用到所有控件
                languageManager.ApplyLanguage(this);

                DiagnosticLogger.Info($"应用语言：索引={langIndex - 1}");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("应用多语言失败", ex);
            }
        }

        #endregion
    }
}
