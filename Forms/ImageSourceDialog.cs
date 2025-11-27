using System;
using System.Drawing;
using System.Windows.Forms;
using Dental.Config;
using Dental.Video;
using Dental.Utils;

namespace Dental.Forms
{
    /// <summary>
    /// 图像源选择对话框 - 视频设备切换，支持失败回滚
    /// </summary>
    public class ImageSourceDialog : Form
    {
        // 控件
        private ListBox listBoxDevices;
        private Button btnOK;
        private Button btnCancel;

        // 依赖注入对象
        private VideoDeviceManager deviceManager;
        private VideoCapture videoCapture;
        private VideoCaptureHandler videoCaptureHandler;

        // 当前设备索引
        private int currentDeviceIndex;
        private int originalDeviceIndex;

        // 公共属性
        public int SelectedDeviceIndex { get; private set; }
        public bool IsInDegradedMode { get; private set; }

        /// <summary>
        /// 构造函数（依赖注入）
        /// </summary>
        public ImageSourceDialog(
            VideoDeviceManager deviceManager,
            VideoCapture videoCapture,
            VideoCaptureHandler videoCaptureHandler,
            int currentDeviceIndex)
        {
            this.deviceManager = deviceManager ?? throw new ArgumentNullException(nameof(deviceManager));
            this.videoCapture = videoCapture ?? throw new ArgumentNullException(nameof(videoCapture));
            this.videoCaptureHandler = videoCaptureHandler ?? throw new ArgumentNullException(nameof(videoCaptureHandler));
            this.currentDeviceIndex = currentDeviceIndex;
            this.originalDeviceIndex = currentDeviceIndex;
            this.SelectedDeviceIndex = currentDeviceIndex;
            this.IsInDegradedMode = false;

            InitializeComponents();
        }

        /// <summary>
        /// 初始化窗体和控件（代码设计UI）
        /// </summary>
        private void InitializeComponents()
        {
            // === 窗体属性设置 ===
            this.Text = LanguageManager.Instance.GetText("ImageSourceDialog.Text");
            this.Size = new Size(300, 200);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowInTaskbar = false;
            this.BackColor = ColorTranslator.FromHtml("#F0F0F0");
            this.Font = new Font("Tahoma", 8F);

            // === ListBox控件 ===
            listBoxDevices = new ListBox();
            listBoxDevices.Location = new Point(10, 10);
            listBoxDevices.Size = new Size(270, 110);
            listBoxDevices.BackColor = Color.White;
            listBoxDevices.SelectionMode = SelectionMode.One;
            listBoxDevices.IntegralHeight = false;
            listBoxDevices.DisplayMember = "DisplayName";
            listBoxDevices.Font = new Font("Tahoma", 8F);
            this.Controls.Add(listBoxDevices);

            // === OK按钮 ===
            btnOK = new Button();
            btnOK.Text = LanguageManager.Instance.GetText("btnOK.Text");
            btnOK.Location = new Point(85, 130);
            btnOK.Size = new Size(90, 30);
            btnOK.Font = new Font("Tahoma", 8F);
            btnOK.Click += btnOK_Click;
            this.Controls.Add(btnOK);

            // === Cancel按钮 ===
            btnCancel = new Button();
            btnCancel.Text = LanguageManager.Instance.GetText("btnCancel.Text");
            btnCancel.Location = new Point(185, 130);
            btnCancel.Size = new Size(90, 30);
            btnCancel.Font = new Font("Tahoma", 8F);
            btnCancel.DialogResult = DialogResult.Cancel;
            btnCancel.Click += btnCancel_Click;
            this.Controls.Add(btnCancel);

            // === 注册Load事件 ===
            this.Load += ImageSourceDialog_Load;
        }

        /// <summary>
        /// 窗体加载事件 - 枚举设备并填充列表
        /// </summary>
        private void ImageSourceDialog_Load(object sender, EventArgs e)
        {
            PopulateDeviceList();
        }

        /// <summary>
        /// 填充设备列表
        /// </summary>
        private void PopulateDeviceList()
        {
            try
            {
                // 枚举设备
                var devices = deviceManager.EnumerateDevices();

                // 清空列表
                listBoxDevices.Items.Clear();

                // 填充设备
                foreach (var device in devices)
                {
                    listBoxDevices.Items.Add(device);
                }

                // 高亮当前设备
                if (currentDeviceIndex >= 0 && currentDeviceIndex < listBoxDevices.Items.Count)
                {
                    listBoxDevices.SelectedIndex = currentDeviceIndex;
                }

                // 如果没有设备
                if (listBoxDevices.Items.Count == 0)
                {
                    MessageBox.Show("未检测到视频设备，请检查摄像头连接！", "提示",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                DiagnosticLogger.Info($"枚举视频设备：{listBoxDevices.Items.Count}个");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("枚举视频设备失败", ex);
                MessageBox.Show($"枚举视频设备失败：{ex.Message}", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// OK按钮点击事件 - 切换设备
        /// </summary>
        private void btnOK_Click(object sender, EventArgs e)
        {
            // 检查是否选中设备
            if (listBoxDevices.SelectedIndex < 0)
            {
                MessageBox.Show("请选择一个视频设备", "提示",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int newDeviceIndex = listBoxDevices.SelectedIndex;

            // 如果选择的是当前设备，直接关闭
            if (newDeviceIndex == currentDeviceIndex)
            {
                this.DialogResult = DialogResult.OK;
                this.Close();
                return;
            }

            // 切换设备
            bool success = SwitchDevice(newDeviceIndex);

            if (success)
            {
                // 切换成功
                this.SelectedDeviceIndex = newDeviceIndex;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            else
            {
                // 切换失败，已回滚到原设备
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            }
        }

        /// <summary>
        /// 切换设备（包含回滚逻辑）
        /// </summary>
        private bool SwitchDevice(int newDeviceIndex)
        {
            try
            {
                DiagnosticLogger.Info($"开始切换设备：{currentDeviceIndex} -> {newDeviceIndex}");

                // 1. 停止当前预览
                if (videoCapture != null)
                {
                    videoCapture.Stop();
                    DiagnosticLogger.Info("已停止当前预览");
                }

                // 2. 初始化新设备（Initialize内部会自动Dispose旧设备）
                string newMoniker = deviceManager.Devices[newDeviceIndex].MonikerString;
                videoCapture.Initialize(newMoniker);
                DiagnosticLogger.Info("新设备初始化成功");

                // 3. 启动预览
                videoCapture.Start();
                DiagnosticLogger.Info("新设备预览已启动");

                // 4. 重新连接事件处理器
                videoCaptureHandler.Initialize(videoCapture);

                // 6. 更新当前设备索引
                currentDeviceIndex = newDeviceIndex;

                DiagnosticLogger.Info($"设备切换成功：设备索引 {newDeviceIndex}");
                return true;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"设备切换失败：{ex.Message}", ex);

                // 显示错误提示
                MessageBox.Show("视频设备启动失败，请检查设备是否被其他程序占用！", "错误",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);

                // 回滚到原设备
                RollbackToOriginalDevice();

                return false;
            }
        }

        /// <summary>
        /// 回滚到原设备
        /// </summary>
        private void RollbackToOriginalDevice()
        {
            try
            {
                DiagnosticLogger.Warning($"开始回滚到原设备：设备索引 {originalDeviceIndex}");

                // 停止当前预览
                if (videoCapture != null)
                {
                    videoCapture.Stop();
                }

                // 重新初始化原设备（Initialize内部会自动Dispose旧设备）
                string originalMoniker = deviceManager.Devices[originalDeviceIndex].MonikerString;
                videoCapture.Initialize(originalMoniker);
                videoCapture.Start();

                // 重新连接事件处理器
                videoCaptureHandler.Initialize(videoCapture);

                // 恢复原设备索引
                currentDeviceIndex = originalDeviceIndex;

                DiagnosticLogger.Info("已成功回滚到原设备");
            }
            catch (Exception ex)
            {
                // 回滚失败，进入降级模式
                DiagnosticLogger.Error("设备回滚失败，进入降级模式", ex);

                MessageBox.Show(
                    "无法恢复视频设备！\n\n" +
                    "建议：\n" +
                    "1. 关闭所有可能占用摄像头的程序\n" +
                    "2. 重启本程序\n\n" +
                    "程序将以无视频设备模式继续运行，您可以查看已有图像。",
                    "严重错误",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                // 进入降级模式
                EnterDegradedMode();
            }
        }

        /// <summary>
        /// 进入降级模式
        /// </summary>
        private void EnterDegradedMode()
        {
            // 设置降级模式标志位
            this.IsInDegradedMode = true;

            // 禁用所有视频相关控件（在对话框中）
            listBoxDevices.Enabled = false;
            btnOK.Enabled = false;

            DiagnosticLogger.Warning("已进入降级模式，视频功能已禁用");
        }

        /// <summary>
        /// Cancel按钮点击事件
        /// </summary>
        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
