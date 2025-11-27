using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Dental.Business;
using Dental.Config;
using Dental.Database;
using Dental.HID;
using Dental.Models;
using Dental.Utils;
using Dental.Video;

namespace Dental.Forms
{
    /// <summary>
    /// 主窗口 - 核心业务界面，集成所有功能模块
    /// </summary>
    public class MainForm : Form, IVideoFrameReceiver
    {
        // 单例服务（从外部注入）
        private readonly PatientRepository patientRepository;
        private readonly ImageRepository imageRepository;
        private readonly ConfigManager configManager;
        private readonly LanguageManager languageManager;

        // 会话级服务（MainForm创建和管理）
        private VideoDeviceManager deviceManager;
        private VideoCapture videoCapture;
        private VideoCaptureHandler videoCaptureHandler;
        private HidButtonMonitor hidButtonMonitor;
        private ImageManager imageManager;
        private ThumbnailGenerator thumbnailGenerator;
        private PrintManager printManager;

        // 防抖Timer（响应式布局）
        private Timer resizeDebounceTimer;

        // 当前患者信息
        private Patient currentPatient;
        private int currentPatientNo;

        // UI控件 - 工具栏
        private Panel pnlToolbar;
        private Button btnSelectCancel;
        private Button btnCapture;
        private Button btnDelete;
        private Button btnSaveAs;
        private Button btnCompare;
        private Button btnPrint;
        private Button btnImageSource;
        private Button btnExit;

        // UI控件 - 左侧图像网格区域
        private GroupBox grpImageGrid;
        private Panel pnlThumbnails;

        // UI控件 - 右侧信息栏
        private GroupBox grpClient;
        private Label lblNoLabel;
        private Label lblNo;
        private Label lblNameLabel;
        private Label lblName;
        private Label lblIdCardLabel;
        private Label lblIdCard;
        private Label lblTelLabel;
        private Label lblTel;

        // UI控件 - 浮动预览窗口
        private Panel pnlFloatingPreview;
        private PictureBox picFloatingPreviewImage;
        private Point mouseOffset;
        private bool isFloatingPreviewDragging;

        // 右键菜单
        private ContextMenuStrip contextMenu;
        private ToolStripMenuItem menuLanguage;
        private ToolStripMenuItem menuEnglish;
        private ToolStripMenuItem menuSpanish;
        private ToolStripMenuItem menuChineseGB;
        private ToolStripMenuItem menuChineseBig5;
        private ToolStripMenuItem menuGerman;
        private ToolStripMenuItem menuImageNumber;

        // UI状态
        private List<string> tempImagePaths;  // temp目录中的所有图像路径
        private HashSet<int> selectedIndices;  // 选中的图像索引集合
        private int columnsPerRow;  // 一行显示的列数
        private bool isSelectMode;  // 是否处于选择模式
        private bool isDragging;  // 是否正在拖选
        private Point dragStartPoint;  // 拖选起始点

        // 子窗口
        private CompareForm compareForm;  // 对比窗口（单例）
        private VideoCaptureForm videoCaptureForm;  // 视频配置窗口

        /// <summary>
        /// 构造函数（依赖注入）
        /// </summary>
        public MainForm(
            Patient patient,
            PatientRepository patientRepo,
            ImageRepository imageRepo,
            ConfigManager cfgManager,
            LanguageManager langManager)
        {
            this.currentPatient = patient ?? throw new ArgumentNullException(nameof(patient));
            this.currentPatientNo = patient.No;
            this.patientRepository = patientRepo ?? throw new ArgumentNullException(nameof(patientRepo));
            this.imageRepository = imageRepo ?? throw new ArgumentNullException(nameof(imageRepo));
            this.configManager = cfgManager ?? throw new ArgumentNullException(nameof(cfgManager));
            this.languageManager = langManager ?? throw new ArgumentNullException(nameof(langManager));

            // 初始化UI状态
            this.tempImagePaths = new List<string>();
            this.selectedIndices = new HashSet<int>();
            this.isSelectMode = false;
            this.isDragging = false;

            // 创建UI
            InitializeComponents();

            // 注册事件
            this.Load += MainForm_Load;
            this.FormClosing += MainForm_FormClosing;
            this.KeyDown += MainForm_KeyDown;
            this.Resize += MainForm_Resize;
        }

        /// <summary>
        /// 初始化UI控件（纯代码创建，不使用Designer）
        /// </summary>
        private void InitializeComponents()
        {
            // 窗体属性
            this.Text = "Dental - Main Window";
            this.Size = new Size(1024, 768);
            this.MinimumSize = new Size(1024, 768);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = true;
            this.BackColor = ColorTranslator.FromHtml("#F0F0F0");
            this.Font = new Font("Tahoma", 8f);
            this.KeyPreview = true;

            // 工具栏
            CreateToolbar();

            // 左侧图像网格区域
            CreateImageGridArea();

            // 右侧信息栏
            CreateClientInfoArea();

            // 右键菜单
            CreateContextMenu();
        }

        /// <summary>
        /// 创建工具栏
        /// </summary>
        private void CreateToolbar()
        {
            pnlToolbar = new Panel
            {
                Height = 40,
                Dock = DockStyle.Top,
                BackColor = ColorTranslator.FromHtml("#F0F0F0")
            };

            // 创建8个按钮
            btnSelectCancel = CreateToolbarButton("Select / Cancel", 10, btnSelectCancel_Click);
            btnCapture = CreateToolbarButton("Capture", 110, btnCapture_Click);
            btnDelete = CreateToolbarButton("Delete", 210, btnDelete_Click);
            btnSaveAs = CreateToolbarButton("Save As", 310, btnSaveAs_Click);
            btnCompare = CreateToolbarButton("Compare", 410, btnCompare_Click);
            btnPrint = CreateToolbarButton("Print Image", 510, btnPrint_Click);
            btnImageSource = CreateToolbarButton("Image Source", 610, btnImageSource_Click);
            btnExit = CreateToolbarButton("Exit", 710, btnExit_Click);

            pnlToolbar.Controls.AddRange(new Control[] {
                btnSelectCancel, btnCapture, btnDelete, btnSaveAs,
                btnCompare, btnPrint, btnImageSource, btnExit
            });

            this.Controls.Add(pnlToolbar);
        }

        /// <summary>
        /// 创建工具栏按钮
        /// </summary>
        private Button CreateToolbarButton(string text, int left, EventHandler clickHandler)
        {
            Button btn = new Button
            {
                Text = text,
                Size = new Size(90, 30),
                Location = new Point(left, 5),
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleRight,
                ImageAlign = ContentAlignment.MiddleLeft
            };

            btn.Click += clickHandler;

            return btn;
        }

        /// <summary>
        /// 创建左侧图像网格区域
        /// </summary>
        private void CreateImageGridArea()
        {
            grpImageGrid = new GroupBox
            {
                Text = "",
                Size = new Size(874, 700),
                Location = new Point(10, 50),
                BackColor = ColorTranslator.FromHtml("#808080"),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom | AnchorStyles.Right
            };

            pnlThumbnails = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = ColorTranslator.FromHtml("#808080")
            };

            grpImageGrid.Controls.Add(pnlThumbnails);
            this.Controls.Add(grpImageGrid);
        }

        /// <summary>
        /// 创建右侧患者信息栏
        /// </summary>
        private void CreateClientInfoArea()
        {
            grpClient = new GroupBox
            {
                Text = "Client",
                Size = new Size(130, 700),
                Location = new Point(894, 50),
                BackColor = ColorTranslator.FromHtml("#FFC0CB"),
                Anchor = AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom
            };

            // 创建患者信息标签（底部对齐）
            // 患者信息总跨度：155px（startY到最后一个Label） + 18px（Label高度） = 173px
            // GroupBox可用高度约680px，startY=480时底部约653px，留出约27px空间
            int startY = 480;  // 大幅向上移动，确保所有内容可见

            lblNoLabel = new Label
            {
                Text = "NO:",
                Location = new Point(10, startY),
                Size = new Size(110, 18),
                Font = new Font("Tahoma", 8f),
                ForeColor = Color.Black
            };

            lblNo = new Label
            {
                Text = "",
                Location = new Point(10, startY + 20),
                Size = new Size(110, 18),
                Font = new Font("Tahoma", 8f, FontStyle.Bold),
                ForeColor = Color.Black
            };

            lblNameLabel = new Label
            {
                Text = "NAME:",
                Location = new Point(10, startY + 45),
                Size = new Size(110, 18),
                Font = new Font("Tahoma", 8f),
                ForeColor = Color.Black
            };

            lblName = new Label
            {
                Text = "",
                Location = new Point(10, startY + 65),
                Size = new Size(110, 18),
                Font = new Font("Tahoma", 8f, FontStyle.Bold),
                ForeColor = Color.Black
            };

            lblIdCardLabel = new Label
            {
                Text = "ID CARD:",
                Location = new Point(10, startY + 90),
                Size = new Size(110, 18),
                Font = new Font("Tahoma", 8f),
                ForeColor = Color.Black
            };

            lblIdCard = new Label
            {
                Text = "",
                Location = new Point(10, startY + 110),
                Size = new Size(110, 18),
                Font = new Font("Tahoma", 8f, FontStyle.Bold),
                ForeColor = Color.Black
            };

            lblTelLabel = new Label
            {
                Text = "TEL:",
                Location = new Point(10, startY + 135),
                Size = new Size(110, 18),
                Font = new Font("Tahoma", 8f),
                ForeColor = Color.Black
            };

            lblTel = new Label
            {
                Text = "",
                Location = new Point(10, startY + 155),
                Size = new Size(110, 18),
                Font = new Font("Tahoma", 8f, FontStyle.Bold),
                ForeColor = Color.Black
            };

            grpClient.Controls.AddRange(new Control[] {
                lblNoLabel, lblNo, lblNameLabel, lblName,
                lblIdCardLabel, lblIdCard, lblTelLabel, lblTel
            });

            this.Controls.Add(grpClient);
        }

        /// <summary>
        /// 创建右键菜单
        /// </summary>
        private void CreateContextMenu()
        {
            contextMenu = new ContextMenuStrip();

            menuLanguage = new ToolStripMenuItem("Language");
            menuEnglish = new ToolStripMenuItem("English", null, MenuLanguage_Click);
            menuSpanish = new ToolStripMenuItem("Español", null, MenuLanguage_Click);
            menuChineseGB = new ToolStripMenuItem("简体中文", null, MenuLanguage_Click);
            menuChineseBig5 = new ToolStripMenuItem("繁體中文", null, MenuLanguage_Click);
            menuGerman = new ToolStripMenuItem("Deutsch", null, MenuLanguage_Click);

            menuLanguage.DropDownItems.AddRange(new ToolStripItem[] {
                menuEnglish, menuSpanish, menuChineseGB, menuChineseBig5, menuGerman
            });

            menuImageNumber = new ToolStripMenuItem("Image Number", null, MenuImageNumber_Click);

            contextMenu.Items.AddRange(new ToolStripItem[] { menuLanguage, menuImageNumber });

            this.ContextMenuStrip = contextMenu;
        }

        /// <summary>
        /// 窗体加载事件
        /// </summary>
        private void MainForm_Load(object sender, EventArgs e)
        {
            try
            {
                // 1. 创建会话级服务实例
                deviceManager = new VideoDeviceManager();
                videoCapture = new VideoCapture();
                videoCaptureHandler = new VideoCaptureHandler();
                hidButtonMonitor = new HidButtonMonitor();
                imageManager = new ImageManager(imageRepository, patientRepository);
                thumbnailGenerator = new ThumbnailGenerator();
                printManager = new PrintManager();

                // 2. 设置ImageManager当前患者
                imageManager.SetCurrentPatient(currentPatient);

                // 3. 初始化VideoCapture
                int savedDeviceIndex = configManager.GetInt("Video", "DeviceIndex", 0);
                int deviceCount = deviceManager.GetAvailableDevicesCount();

                if (deviceCount == 0)
                {
                    MessageBox.Show(
                        "未检测到视频设备，请检查摄像头连接！",
                        "设备检测",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
                else
                {
                    List<VideoDeviceInfo> devices = deviceManager.EnumerateDevices();
                    int deviceIndex = (savedDeviceIndex >= 0 && savedDeviceIndex < devices.Count) ? savedDeviceIndex : 0;
                    string monikerString = devices[deviceIndex].MonikerString;

                    bool success = videoCapture.Initialize(monikerString, 640, 480);
                    if (success)
                    {
                        bool startSuccess = videoCapture.Start();
                        if (startSuccess && videoCapture.IsRunning)
                        {
                            videoCaptureHandler.Initialize(videoCapture);
                            deviceManager.CurrentDeviceIndex = deviceIndex;
                            DiagnosticLogger.Info($"VideoCapture初始化成功：设备索引={deviceIndex}");

                            // 创建视频捕获窗体
                            videoCaptureForm = new VideoCaptureForm(
                                deviceManager,
                                videoCapture,
                                videoCaptureHandler,
                                imageManager,
                                configManager,
                                languageManager);

                            // 订阅捕获完成事件
                            videoCaptureForm.OnImageCaptured += VideoCaptureForm_OnImageCaptured;
                            DiagnosticLogger.Info("VideoCaptureForm已创建并订阅事件");
                        }
                        else
                        {
                            DiagnosticLogger.Warning($"视频预览启动失败：startSuccess={startSuccess}, IsRunning={videoCapture.IsRunning}");
                            MessageBox.Show(
                                "摄像头初始化成功但无法启动预览！\n\n可能原因：\n1. 设备被其他程序占用\n2. 驱动程序问题\n\n请关闭占用摄像头的程序后重启本程序。",
                                "摄像头启动失败",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);
                        }
                    }
                    else
                    {
                        DiagnosticLogger.Warning("VideoCapture初始化失败");
                    }
                }

                // 4. 启动HID按钮监控
                hidButtonMonitor.Start();

                // 5. 显示患者信息
                lblNo.Text = currentPatient.No.ToString();
                lblName.Text = currentPatient.Name;
                lblIdCard.Text = currentPatient.IdentityCard ?? "";
                lblTel.Text = currentPatient.Tel ?? "";

                // 6. 读取网格列数配置
                columnsPerRow = configManager.GetInt("System", "Num", 6);

                // 7. 加载缩略图
                LoadThumbnails();

                // 8. 订阅视频帧事件
                if (videoCaptureHandler != null)
                {
                    videoCaptureHandler.Subscribe(this);
                }

                // 9. 订阅手柄按钮事件
                if (hidButtonMonitor != null)
                {
                    hidButtonMonitor.ButtonPressed += OnHidButtonPressed;
                }

                // 10. 应用多语言
                ApplyLanguage();

                // 11. 初始化浮动预览窗口
                InitializeFloatingPreview();

                // 12. 更新按钮状态
                UpdateToolbarButtonStates();

                DiagnosticLogger.Info($"MainForm加载完成：患者NO={currentPatientNo}");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"初始化失败：{ex.Message}",
                    "错误",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                DiagnosticLogger.Error("MainForm初始化失败", ex);
            }
        }

        /// <summary>
        /// 初始化浮动预览窗口
        /// </summary>
        private void InitializeFloatingPreview()
        {
            pnlFloatingPreview = new Panel
            {
                Size = new Size(400, 320),
                BackColor = Color.Black,
                Location = new Point(100, 100),
                BorderStyle = BorderStyle.FixedSingle,
                Visible = false
            };

            pnlFloatingPreview.Paint += (s, e) =>
            {
                ControlPaint.DrawBorder(e.Graphics, pnlFloatingPreview.ClientRectangle,
                    ColorTranslator.FromHtml("#0078D7"), 2, ButtonBorderStyle.Solid,
                    ColorTranslator.FromHtml("#0078D7"), 2, ButtonBorderStyle.Solid,
                    ColorTranslator.FromHtml("#0078D7"), 2, ButtonBorderStyle.Solid,
                    ColorTranslator.FromHtml("#0078D7"), 2, ButtonBorderStyle.Solid);
            };

            picFloatingPreviewImage = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Black
            };

            pnlFloatingPreview.Controls.Add(picFloatingPreviewImage);

            pnlFloatingPreview.MouseDown += FloatingPreview_MouseDown;
            pnlFloatingPreview.MouseMove += FloatingPreview_MouseMove;
            pnlFloatingPreview.MouseUp += FloatingPreview_MouseUp;

            this.Controls.Add(pnlFloatingPreview);
            pnlFloatingPreview.BringToFront();
        }

        /// <summary>
        /// 视频捕获窗体捕获图片完成事件
        /// </summary>
        private void VideoCaptureForm_OnImageCaptured(object sender, string filePath)
        {
            LoadThumbnails();
            DiagnosticLogger.Info($"接收到捕获事件，已刷新缩略图：{filePath}");
        }

        /// <summary>
        /// 加载缩略图
        /// </summary>
        private void LoadThumbnails()
        {
            try
            {
                // 保存当前选中状态（用于窗口调整大小后恢复）
                HashSet<int> savedSelectedIndices = new HashSet<int>(selectedIndices);

                string tempDir = Path.Combine(
                    Application.StartupPath,
                    "Picture",
                    "temp",
                    currentPatientNo.ToString());

                if (!Directory.Exists(tempDir))
                {
                    FileHelper.EnsureDirectoryExists(tempDir);
                    tempImagePaths.Clear();
                    pnlThumbnails.Controls.Clear();
                    return;
                }

                string[] files = Directory.GetFiles(tempDir, "*.png");

                Array.Sort(files, (a, b) =>
                {
                    string nameA = Path.GetFileNameWithoutExtension(a);
                    string nameB = Path.GetFileNameWithoutExtension(b);

                    if (int.TryParse(nameA, out int numA) && int.TryParse(nameB, out int numB))
                    {
                        return numA.CompareTo(numB);
                    }

                    return string.Compare(nameA, nameB, StringComparison.Ordinal);
                });

                tempImagePaths.Clear();
                tempImagePaths.AddRange(files);

                // 释放控件自身（不Dispose Image，由ThumbnailGenerator缓存管理）
                foreach (Control control in pnlThumbnails.Controls)
                {
                    control.Dispose();
                }

                pnlThumbnails.Controls.Clear();
                selectedIndices.Clear();

                // 使用容器实际宽度（响应式布局）
                int containerWidth = pnlThumbnails.ClientSize.Width;
                if (containerWidth <= 0) containerWidth = 874; // 防御性编程（窗体未完全加载时）
                int thumbnailWidth = (containerWidth - 8) / columnsPerRow;
                int thumbnailHeight = thumbnailWidth;

                for (int i = 0; i < tempImagePaths.Count; i++)
                {
                    string filePath = tempImagePaths[i];

                    Bitmap thumbnail = thumbnailGenerator.GenerateThumbnail(filePath, thumbnailWidth, thumbnailHeight);

                    PictureBox picBox = new PictureBox
                    {
                        Image = thumbnail,
                        Size = new Size(thumbnailWidth, thumbnailHeight),
                        SizeMode = PictureBoxSizeMode.Zoom,  // Zoom模式下Padding可见，用于显示蓝色边框
                        BorderStyle = BorderStyle.None,
                        BackColor = Color.Transparent,
                        Padding = new Padding(0),
                        Tag = i,
                        Cursor = Cursors.Hand
                    };

                    int col = i % columnsPerRow;
                    int row = i / columnsPerRow;
                    picBox.Location = new Point(col * thumbnailWidth, row * thumbnailHeight);

                    picBox.Click += Thumbnail_Click;
                    picBox.MouseDown += Thumbnail_MouseDown;
                    picBox.MouseMove += Thumbnail_MouseMove;
                    picBox.MouseUp += Thumbnail_MouseUp;

                    pnlThumbnails.Controls.Add(picBox);
                }

                // 恢复有效的选中状态（过滤掉无效的索引）
                foreach (int index in savedSelectedIndices)
                {
                    if (index < tempImagePaths.Count)
                    {
                        selectedIndices.Add(index);
                    }
                }

                // 刷新边框显示
                if (isSelectMode && selectedIndices.Count > 0)
                {
                    RefreshThumbnailBorders();
                }

                DiagnosticLogger.Info($"加载缩略图：共{tempImagePaths.Count}张");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("加载缩略图失败", ex);
            }
        }

        /// <summary>
        /// 窗体大小改变事件 - 防抖后刷新缩略图（响应式布局）
        /// </summary>
        private void MainForm_Resize(object sender, EventArgs e)
        {
            try
            {
                // 最小化时不处理
                if (this.WindowState == FormWindowState.Minimized)
                    return;

                // 停止之前的Timer
                if (resizeDebounceTimer != null)
                {
                    resizeDebounceTimer.Stop();
                    resizeDebounceTimer.Dispose();
                }

                // 创建新的防抖Timer（300ms延迟）
                resizeDebounceTimer = new Timer { Interval = 300 };
                resizeDebounceTimer.Tick += (s, ev) =>
                {
                    resizeDebounceTimer.Stop();
                    resizeDebounceTimer.Dispose();
                    resizeDebounceTimer = null;

                    // 延迟执行：刷新缩略图
                    LoadThumbnails();
                    DiagnosticLogger.Info("窗体大小改变，已刷新缩略图");
                };
                resizeDebounceTimer.Start();
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("窗体Resize事件处理失败", ex);
            }
        }

        /// <summary>
        /// 实现IVideoFrameReceiver接口：接收视频帧
        /// </summary>
        public void OnFrameReceived(Bitmap frame)
        {
            try
            {
                if (picFloatingPreviewImage.InvokeRequired)
                {
                    picFloatingPreviewImage.Invoke(new Action(() => UpdateFloatingPreview(frame)));
                }
                else
                {
                    UpdateFloatingPreview(frame);
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("更新浮动预览窗口失败", ex);
            }
        }

        /// <summary>
        /// 更新浮动预览窗口
        /// </summary>
        private void UpdateFloatingPreview(Bitmap frame)
        {
            if (picFloatingPreviewImage.Image != null)
            {
                picFloatingPreviewImage.Image.Dispose();
            }
            picFloatingPreviewImage.Image = (Bitmap)frame.Clone();
        }

        /// <summary>
        /// 显示选中图像到浮动预览窗口
        /// </summary>
        private void ShowImageInFloatingPreview(string imagePath)
        {
            try
            {
                if (picFloatingPreviewImage.Image != null)
                {
                    picFloatingPreviewImage.Image.Dispose();
                }

                picFloatingPreviewImage.Image = Image.FromFile(imagePath);

                DiagnosticLogger.Info($"浮动预览窗口显示图像：{Path.GetFileName(imagePath)}");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"加载图像失败：{imagePath}", ex);
            }
        }

        #region 浮动预览窗口拖动

        private void FloatingPreview_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                isFloatingPreviewDragging = true;
                mouseOffset = e.Location;
            }
        }

        private void FloatingPreview_MouseMove(object sender, MouseEventArgs e)
        {
            if (isFloatingPreviewDragging)
            {
                Point newLocation = pnlFloatingPreview.PointToScreen(e.Location);
                newLocation.Offset(-mouseOffset.X, -mouseOffset.Y);
                newLocation = this.PointToClient(newLocation);

                int maxX = this.ClientSize.Width - pnlFloatingPreview.Width;
                int maxY = this.ClientSize.Height - pnlFloatingPreview.Height;

                newLocation.X = Math.Max(0, Math.Min(newLocation.X, maxX));
                newLocation.Y = Math.Max(0, Math.Min(newLocation.Y, maxY));

                pnlFloatingPreview.Location = newLocation;
            }
        }

        private void FloatingPreview_MouseUp(object sender, MouseEventArgs e)
        {
            isFloatingPreviewDragging = false;
        }

        #endregion

        #region 缩略图选择和拖选

        private void Thumbnail_Click(object sender, EventArgs e)
        {
            try
            {
                PictureBox picBox = sender as PictureBox;
                int index = (int)picBox.Tag;

                // 【调试日志4】缩略图点击
                DiagnosticLogger.Info($"Thumbnail_Click: index={index}, isSelectMode={isSelectMode}, selectedIndices.Count={selectedIndices.Count}");

                if (!isSelectMode)
                {
                    // 非选择模式：显示图像到浮动预览窗口
                    ShowImageInFloatingPreview(tempImagePaths[index]);
                    return;
                }

                // 选择模式：切换选中状态
                if (Control.ModifierKeys == Keys.Control)
                {
                    if (selectedIndices.Contains(index))
                    {
                        selectedIndices.Remove(index);
                    }
                    else
                    {
                        selectedIndices.Add(index);
                    }
                }
                else
                {
                    selectedIndices.Clear();
                    selectedIndices.Add(index);
                }

                // 【调试日志5】选择状态更新后
                DiagnosticLogger.Info($"选择状态更新后: selectedIndices.Count={selectedIndices.Count}, 内容=[{string.Join(", ", selectedIndices)}]");

                RefreshThumbnailBorders();
                OnSelectionChanged();
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("缩略图Click事件处理失败", ex);
            }
        }

        private void Thumbnail_MouseDown(object sender, MouseEventArgs e)
        {
            try
            {
                if (!isSelectMode)
                {
                    return;
                }

                PictureBox picBox = sender as PictureBox;
                int index = (int)picBox.Tag;

                if (e.Button == MouseButtons.Left)
                {
                    selectedIndices.Clear();
                    dragStartPoint = pnlThumbnails.PointToClient(Cursor.Position);
                    isDragging = true;
                    selectedIndices.Add(index);
                    RefreshThumbnailBorders();
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("缩略图MouseDown事件处理失败", ex);
            }
        }

        private void Thumbnail_MouseMove(object sender, MouseEventArgs e)
        {
            try
            {
                if (!isDragging)
                {
                    return;
                }

                Point currentPoint = pnlThumbnails.PointToClient(Cursor.Position);

                int logicalStartX = dragStartPoint.X + pnlThumbnails.HorizontalScroll.Value;
                int logicalStartY = dragStartPoint.Y + pnlThumbnails.VerticalScroll.Value;
                int logicalCurrentX = currentPoint.X + pnlThumbnails.HorizontalScroll.Value;
                int logicalCurrentY = currentPoint.Y + pnlThumbnails.VerticalScroll.Value;

                Rectangle dragRect = new Rectangle(
                    Math.Min(logicalStartX, logicalCurrentX),
                    Math.Min(logicalStartY, logicalCurrentY),
                    Math.Abs(logicalCurrentX - logicalStartX),
                    Math.Abs(logicalCurrentY - logicalStartY));

                selectedIndices.Clear();

                int thumbnailWidth = (874 - 8) / columnsPerRow;
                int thumbnailHeight = thumbnailWidth;

                for (int i = 0; i < tempImagePaths.Count; i++)
                {
                    int col = i % columnsPerRow;
                    int row = i / columnsPerRow;

                    Rectangle thumbRect = new Rectangle(
                        col * thumbnailWidth,
                        row * thumbnailHeight,
                        thumbnailWidth,
                        thumbnailHeight);

                    if (dragRect.IntersectsWith(thumbRect))
                    {
                        selectedIndices.Add(i);
                    }
                }

                RefreshThumbnailBorders();
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("缩略图MouseMove事件处理失败", ex);
            }
        }

        private void Thumbnail_MouseUp(object sender, MouseEventArgs e)
        {
            try
            {
                if (isDragging)
                {
                    isDragging = false;
                    OnSelectionChanged();
                    DiagnosticLogger.Info($"拖选完成：选中{selectedIndices.Count}张图像");
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("缩略图MouseUp事件处理失败", ex);
            }
        }

        private void RefreshThumbnailBorders()
        {
            foreach (Control control in pnlThumbnails.Controls)
            {
                if (control is PictureBox picBox)
                {
                    int index = (int)picBox.Tag;

                    if (selectedIndices.Contains(index))
                    {
                        // 选中：双层灰色边框（外层细边 + 内层粗边）
                        picBox.BorderStyle = BorderStyle.FixedSingle;  // 外层细灰边
                        picBox.BackColor = ColorTranslator.FromHtml("#808080");  // 内层深灰色
                        picBox.Padding = new Padding(4);  // 4px 粗边
                    }
                    else
                    {
                        // 未选中：透明
                        picBox.BorderStyle = BorderStyle.None;
                        picBox.BackColor = Color.Transparent;
                        picBox.Padding = new Padding(0);
                    }
                }
            }
        }

        #endregion

        /// <summary>
        /// 退出选择模式（统一方法）
        /// </summary>
        private void ExitSelectMode()
        {
            if (!isSelectMode)
                return;  // 已经退出，无需重复操作

            isSelectMode = false;
            btnSelectCancel.Text = "Select";
            selectedIndices.Clear();
            RefreshThumbnailBorders();
            // 不调用OnSelectionChanged(),避免清空已打开的CompareForm
            UpdateToolbarButtonStates();  // 只更新按钮状态
            DiagnosticLogger.Info("退出选择模式");
        }

        #region 工具栏按钮事件

        private void btnSelectCancel_Click(object sender, EventArgs e)
        {
            try
            {
                // 【调试日志6】Select/Cancel按钮点击前
                DiagnosticLogger.Info($"===== btnSelectCancel_Click: 当前isSelectMode={isSelectMode}, selectedIndices.Count={selectedIndices.Count}");

                // 切换选择模式状态
                isSelectMode = !isSelectMode;

                if (isSelectMode)
                {
                    // 进入选择模式
                    btnSelectCancel.Text = "Cancel";
                    DiagnosticLogger.Info("【进入选择模式】");
                }
                else
                {
                    // 退出选择模式
                    DiagnosticLogger.Info($"【退出选择模式】清空前selectedIndices.Count={selectedIndices.Count}");
                    btnSelectCancel.Text = "Select";
                    selectedIndices.Clear();
                    DiagnosticLogger.Info($"【退出选择模式】清空后selectedIndices.Count={selectedIndices.Count}");
                    RefreshThumbnailBorders();
                    OnSelectionChanged();
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("切换选择模式失败", ex);
            }
        }

        private void btnCapture_Click(object sender, EventArgs e)
        {
            try
            {
                // 0. 退出选择模式
                ExitSelectMode();

                // 1. 检查窗体是否初始化
                if (videoCaptureForm == null || videoCaptureForm.IsDisposed)
                {
                    MessageBox.Show(
                        "视频捕获窗体未初始化！\n\n" +
                        "可能原因：摄像头启动失败\n\n" +
                        "建议：通过[Image Source]重新选择摄像头",
                        "错误",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    DiagnosticLogger.Warning("打开捕获窗体失败：窗体未初始化");
                    return;
                }

                // 2. 检查视频流是否运行
                if (!videoCapture.IsRunning)
                {
                    MessageBox.Show(
                        "摄像头预览未启动，无法打开捕获窗体！\n\n" +
                        "可能原因：\n" +
                        "1. 摄像头被其他程序占用\n" +
                        "2. 摄像头连接异常\n\n" +
                        "建议：通过[Image Source]重新选择摄像头",
                        "错误",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    DiagnosticLogger.Warning("打开捕获窗体失败：视频流未运行");
                    return;
                }

                // 3. 打开模态窗体
                videoCaptureForm.ShowDialog();
                DiagnosticLogger.Info("打开VideoCaptureForm");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"打开视频捕获窗体失败：{ex.Message}",
                    "错误",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                DiagnosticLogger.Error("打开视频捕获窗体失败", ex);
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            try
            {
                if (selectedIndices.Count == 0)
                {
                    MessageBox.Show(
                        "请先选择要删除的图像！",
                        "提示",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                int count = selectedIndices.Count;
                DialogResult result = MessageBox.Show(
                    $"确定要删除选中的{count}张图像吗？",
                    "删除确认",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result != DialogResult.Yes)
                {
                    return;
                }

                foreach (int index in selectedIndices)
                {
                    string filePath = tempImagePaths[index];
                    string tempFileName = Path.GetFileName(filePath);

                    try
                    {
                        imageManager.DeleteTemporaryImage(tempFileName);
                        DiagnosticLogger.Info($"删除图像：{filePath}");
                    }
                    catch (Exception ex)
                    {
                        DiagnosticLogger.Error($"删除图像失败：{filePath}", ex);
                    }
                }

                LoadThumbnails();
                ExitSelectMode();  // 删除完成后退出选择模式

                MessageBox.Show(
                    $"已删除{count}张图像！",
                    "删除成功",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                DiagnosticLogger.Info($"删除图像成功：共{count}张");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"删除图像失败：{ex.Message}",
                    "错误",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                DiagnosticLogger.Error("删除图像失败", ex);
            }
        }

        private void btnSaveAs_Click(object sender, EventArgs e)
        {
            try
            {
                if (selectedIndices.Count == 0)
                {
                    MessageBox.Show(
                        "请先选择要保存的图像！",
                        "提示",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                using (FolderBrowserDialog folderDialog = new FolderBrowserDialog())
                {
                    string defaultDir = Path.Combine(
                        Application.StartupPath,
                        "Picture",
                        currentPatientNo.ToString());

                    folderDialog.SelectedPath = defaultDir;
                    folderDialog.Description = "选择保存目录";

                    if (folderDialog.ShowDialog() != DialogResult.OK)
                    {
                        return;
                    }

                    string userSelectedDir = folderDialog.SelectedPath;

                    string normalizedDefaultDir = Path.GetFullPath(defaultDir).TrimEnd('\\').ToLowerInvariant();
                    string normalizedUserDir = Path.GetFullPath(userSelectedDir).TrimEnd('\\').ToLowerInvariant();

                    bool isDefaultPath = (normalizedUserDir == normalizedDefaultDir);

                    List<string> selectedFilePaths = new List<string>();
                    foreach (int index in selectedIndices)
                    {
                        selectedFilePaths.Add(tempImagePaths[index]);
                    }

                    if (isDefaultPath)
                    {
                        SavePermanently(selectedFilePaths);
                    }
                    else
                    {
                        ExportImages(selectedFilePaths, userSelectedDir);
                    }

                    DiagnosticLogger.Info($"保存图像成功：{selectedFilePaths.Count}张，路径={userSelectedDir}");
                    ExitSelectMode();  // 保存完成后退出选择模式
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"保存图像失败：{ex.Message}",
                    "错误",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                DiagnosticLogger.Error("保存图像失败", ex);
            }
        }

        private void SavePermanently(List<string> tempFilePaths)
        {
            try
            {
                int successCount = 0;
                int failCount = 0;

                foreach (string tempFilePath in tempFilePaths)
                {
                    try
                    {
                        string tempFileName = Path.GetFileName(tempFilePath);
                        ImageInfo imageInfo = imageManager.SavePermanently(tempFileName);
                        if (imageInfo != null)
                        {
                            successCount++;
                        }
                        else
                        {
                            failCount++;
                        }
                    }
                    catch (Exception ex)
                    {
                        DiagnosticLogger.Error($"正式保存失败：{tempFilePath}", ex);
                        failCount++;
                    }
                }

                LoadThumbnails();
                selectedIndices.Clear();
                OnSelectionChanged();

                string message = $"成功保存{successCount}张图像到正式目录！";
                if (failCount > 0)
                {
                    message += $"\n失败{failCount}张。";
                }

                MessageBox.Show(
                    message,
                    "保存结果",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                DiagnosticLogger.Info($"正式保存：成功{successCount}张，失败{failCount}张");
            }
            catch (Exception ex)
            {
                throw new Exception($"正式保存失败：{ex.Message}", ex);
            }
        }

        private void ExportImages(List<string> tempFilePaths, string targetDirectory)
        {
            try
            {
                List<string> tempFileNames = tempFilePaths.Select(path => Path.GetFileName(path)).ToList();

                int exportCount = imageManager.ExportImages(tempFileNames, targetDirectory);

                MessageBox.Show(
                    $"已导出{exportCount}张图像到：\n{targetDirectory}",
                    "导出成功",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                DiagnosticLogger.Info($"导出图像：{exportCount}张 -> {targetDirectory}");
            }
            catch (Exception ex)
            {
                throw new Exception($"导出图像失败：{ex.Message}", ex);
            }
        }

        private void btnCompare_Click(object sender, EventArgs e)
        {
            try
            {
                // 【调试日志1】btnCompare_Click开始
                DiagnosticLogger.Info("========== btnCompare_Click 开始 ==========");
                DiagnosticLogger.Info($"当前状态: isSelectMode={isSelectMode}");
                DiagnosticLogger.Info($"选中索引数量: selectedIndices.Count={selectedIndices.Count}");
                DiagnosticLogger.Info($"临时图片数量: tempImagePaths.Count={tempImagePaths.Count}");
                if (selectedIndices.Count > 0)
                {
                    DiagnosticLogger.Info($"选中索引内容: [{string.Join(", ", selectedIndices)}]");
                }

                List<string> selectedImagePaths = new List<string>();

                foreach (int index in selectedIndices)
                {
                    selectedImagePaths.Add(tempImagePaths[index]);
                }

                // 【调试日志2】收集路径完成
                DiagnosticLogger.Info($"路径收集完成: selectedImagePaths.Count={selectedImagePaths.Count}");
                if (selectedImagePaths.Count > 0)
                {
                    DiagnosticLogger.Info($"第一个路径: {selectedImagePaths[0]}");
                    DiagnosticLogger.Info($"最后一个路径: {selectedImagePaths[selectedImagePaths.Count - 1]}");
                }

                // 检查是否有选中的图片
                if (selectedImagePaths.Count == 0)
                {
                    MessageBox.Show("请先选择要对比的图片", "提示",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (compareForm == null || compareForm.IsDisposed)
                {
                    compareForm = new CompareForm(languageManager, configManager, thumbnailGenerator);
                    compareForm.Owner = this;
                    DiagnosticLogger.Info("创建新的CompareForm实例");
                }
                else
                {
                    DiagnosticLogger.Info("复用现有CompareForm实例");
                }

                // 【调试日志3】调用LoadImages前
                DiagnosticLogger.Info($"准备调用LoadImages，传递{selectedImagePaths.Count}个路径");

                compareForm.LoadImages(selectedImagePaths);

                if (!compareForm.Visible)
                {
                    compareForm.Show();
                }
                else
                {
                    compareForm.BringToFront();
                }

                DiagnosticLogger.Info($"打开对比窗口：{selectedImagePaths.Count}张图像");
                ExitSelectMode();  // 打开对比窗口后退出选择模式
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"打开对比窗口失败：{ex.Message}",
                    "错误",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                DiagnosticLogger.Error("打开对比窗口失败", ex);
            }
        }

        private void btnPrint_Click(object sender, EventArgs e)
        {
            try
            {
                if (selectedIndices.Count == 0)
                {
                    MessageBox.Show(
                        "请先选择要打印的图像！",
                        "提示",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                List<string> selectedImagePaths = new List<string>();

                foreach (int index in selectedIndices)
                {
                    selectedImagePaths.Add(tempImagePaths[index]);
                }

                bool success = printManager.PrintImages(selectedImagePaths);

                if (success)
                {
                    MessageBox.Show(
                        "打印任务已发送！",
                        "打印",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    DiagnosticLogger.Info($"打印图像：{selectedImagePaths.Count}张");
                }
                else
                {
                    MessageBox.Show(
                        "打印已取消",
                        "提示",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }

                ExitSelectMode();  // 打印完成后退出选择模式
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"打印图像失败：{ex.Message}",
                    "错误",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                DiagnosticLogger.Error("打印图像失败", ex);
            }
        }

        private void btnImageSource_Click(object sender, EventArgs e)
        {
            try
            {
                // 退出选择模式
                ExitSelectMode();

                using (ImageSourceDialog dialog = new ImageSourceDialog(
                    deviceManager,
                    videoCapture,
                    videoCaptureHandler,
                    deviceManager.CurrentDeviceIndex))
                {
                    if (dialog.ShowDialog() == DialogResult.OK)
                    {
                        DiagnosticLogger.Info("摄像头设备切换成功");

                        selectedIndices.Clear();
                        RefreshThumbnailBorders();
                        OnSelectionChanged();

                        if (compareForm != null && !compareForm.IsDisposed)
                        {
                            compareForm.Close();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"切换摄像头设备失败：{ex.Message}",
                    "错误",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                DiagnosticLogger.Error("切换摄像头设备失败", ex);
            }
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        #endregion

        #region 选中状态变化处理

        private void OnSelectionChanged()
        {
            UpdateToolbarButtonStates();

            if (compareForm != null && !compareForm.IsDisposed && compareForm.Visible)
            {
                List<string> selectedImagePaths = new List<string>();
                foreach (int index in selectedIndices)
                {
                    selectedImagePaths.Add(tempImagePaths[index]);
                }
                compareForm.LoadImages(selectedImagePaths);

                DiagnosticLogger.Info($"Compare窗口已同步：{selectedImagePaths.Count}张图像");
            }
        }

        private void UpdateToolbarButtonStates()
        {
            bool hasSelection = selectedIndices.Count > 0;

            btnDelete.Enabled = hasSelection;
            btnSaveAs.Enabled = hasSelection;
            btnCompare.Enabled = hasSelection;  // 只有选中图片时才可用
            btnPrint.Enabled = hasSelection;
        }

        #endregion

        #region 右键菜单事件

        private void MenuLanguage_Click(object sender, EventArgs e)
        {
            try
            {
                ToolStripMenuItem menuItem = sender as ToolStripMenuItem;

                int languageIndex = 0;
                if (menuItem == menuEnglish) languageIndex = 0;
                else if (menuItem == menuSpanish) languageIndex = 1;
                else if (menuItem == menuChineseGB) languageIndex = 2;
                else if (menuItem == menuChineseBig5) languageIndex = 3;
                else if (menuItem == menuGerman) languageIndex = 4;

                languageManager.SetLanguage(languageIndex);
                configManager.SetValue("Video", "Language", (languageIndex + 1).ToString());

                ApplyLanguage();

                selectedIndices.Clear();
                RefreshThumbnailBorders();
                OnSelectionChanged();

                // 关闭对比窗口（TDD要求）
                if (compareForm != null && !compareForm.IsDisposed)
                {
                    compareForm.Close();
                }

                MessageBox.Show(
                    "语言已切换，部分界面将在重启后生效。",
                    "提示",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                DiagnosticLogger.Info($"切换语言：{languageIndex}");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("切换语言失败", ex);
            }
        }

        private void MenuImageNumber_Click(object sender, EventArgs e)
        {
            try
            {
                using (ImageNumberDialog dialog = new ImageNumberDialog())
                {
                    if (dialog.ShowDialog() == DialogResult.OK)
                    {
                        columnsPerRow = dialog.SelectedNumber;
                        configManager.SetValue("System", "Num", columnsPerRow.ToString());

                        selectedIndices.Clear();
                        LoadThumbnails();
                        OnSelectionChanged();

                        // 关闭对比窗口（TDD要求）
                        if (compareForm != null && !compareForm.IsDisposed)
                        {
                            compareForm.Close();
                        }

                        DiagnosticLogger.Info($"调整网格列数：{columnsPerRow}");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"设置列数失败：{ex.Message}",
                    "错误",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                DiagnosticLogger.Error("设置列数失败", ex);
            }
        }

        #endregion

        #region HID按钮事件

        private void OnHidButtonPressed(object sender, EventArgs e)
        {
            btnCapture_Click(sender, e);
        }

        #endregion

        #region 快捷键

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            try
            {
                if (e.KeyCode == Keys.Space)
                {
                    btnCapture_Click(sender, e);
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Delete)
                {
                    btnDelete_Click(sender, e);
                    e.Handled = true;
                }
                else if (e.Control && e.KeyCode == Keys.S)
                {
                    btnSaveAs_Click(sender, e);
                    e.Handled = true;
                }
                else if (e.Control && e.KeyCode == Keys.P)
                {
                    btnPrint_Click(sender, e);
                    e.Handled = true;
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    btnExit_Click(sender, e);
                    e.Handled = true;
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("快捷键处理失败", ex);
            }
        }

        #endregion

        #region 多语言应用

        private void ApplyLanguage()
        {
            try
            {
                this.Text = languageManager.GetText("MainForm.Text");
                btnSelectCancel.Text = isSelectMode ?
                    languageManager.GetText("btnSelectCancel.Cancel") :
                    languageManager.GetText("btnSelectCancel.Select");
                btnCapture.Text = languageManager.GetText("btnCapture.Text");
                btnDelete.Text = languageManager.GetText("btnDelete.Text");
                btnSaveAs.Text = languageManager.GetText("btnSaveAs.Text");
                btnCompare.Text = languageManager.GetText("btnCompare.Text");
                btnPrint.Text = languageManager.GetText("btnPrint.Text");
                btnImageSource.Text = languageManager.GetText("btnImageSource.Text");
                btnExit.Text = languageManager.GetText("btnExit.Text");

                grpClient.Text = languageManager.GetText("grpClient.Text");
                lblNoLabel.Text = languageManager.GetText("lblNoLabel.Text");
                lblNameLabel.Text = languageManager.GetText("lblNameLabel.Text");
                lblIdCardLabel.Text = languageManager.GetText("lblIdCardLabel.Text");
                lblTelLabel.Text = languageManager.GetText("lblTelLabel.Text");

                menuLanguage.Text = languageManager.GetText("menuLanguage.Text");
                menuImageNumber.Text = languageManager.GetText("menuImageNumber.Text");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("应用多语言失败", ex);
            }
        }

        #endregion

        #region 窗体关闭

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                // 释放防抖Timer
                if (resizeDebounceTimer != null)
                {
                    resizeDebounceTimer.Stop();
                    resizeDebounceTimer.Dispose();
                    resizeDebounceTimer = null;
                }

                if (videoCaptureHandler != null)
                {
                    videoCaptureHandler.Unsubscribe(this);
                }

                // 先停止(快速操作)
                if (hidButtonMonitor != null)
                {
                    hidButtonMonitor.Stop();
                }

                if (videoCapture != null)
                {
                    videoCapture.Stop();
                }

                // Dispose放到后台线程，避免阻塞UI
                System.Threading.ThreadPool.QueueUserWorkItem(_ =>
                {
                    try
                    {
                        if (hidButtonMonitor != null)
                            hidButtonMonitor.Dispose();
                        if (videoCapture != null)
                            videoCapture.Dispose();
                    }
                    catch { }
                });

                if (compareForm != null && !compareForm.IsDisposed)
                {
                    compareForm.Close();
                }

                if (videoCaptureForm != null && !videoCaptureForm.IsDisposed)
                {
                    videoCaptureForm.Close();
                }

                DiagnosticLogger.Info("MainForm关闭，资源已释放");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("MainForm关闭处理失败", ex);
            }
        }

        #endregion
    }
}
