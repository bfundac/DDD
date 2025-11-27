using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Dental.Business;
using Dental.Config;
using Dental.Utils;

namespace Dental.Forms
{
    /// <summary>
    /// 对比窗口 - 用于并排显示多张图像进行对比
    /// </summary>
    public class CompareForm : Form
    {
        // 依赖注入
        private readonly LanguageManager languageManager;
        private readonly ConfigManager configManager;
        private readonly ThumbnailGenerator thumbnailGenerator;

        // UI控件
        private Panel pnlCompareImages;

        // 数据
        private List<string> imagePaths;

        // 固定列数
        private const int COLUMNS_PER_ROW = 3;

        /// <summary>
        /// 构造函数（依赖注入）
        /// </summary>
        public CompareForm(
            LanguageManager langManager,
            ConfigManager cfgManager,
            ThumbnailGenerator thumbGenerator)
        {
            this.languageManager = langManager ?? throw new ArgumentNullException(nameof(langManager));
            this.configManager = cfgManager ?? throw new ArgumentNullException(nameof(cfgManager));
            this.thumbnailGenerator = thumbGenerator ?? throw new ArgumentNullException(nameof(thumbGenerator));

            this.imagePaths = new List<string>();

            // 创建UI
            InitializeComponents();

            // 注册事件
            this.Load += CompareForm_Load;
            this.Resize += CompareForm_Resize;
        }

        /// <summary>
        /// 初始化UI控件（纯代码创建，不使用Designer）
        /// </summary>
        private void InitializeComponents()
        {
            // 窗体属性
            this.Text = "Dental - Compare Window";
            this.Size = new Size(400, 320);
            this.MinimumSize = new Size(400, 320);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = true;
            this.BackColor = ColorTranslator.FromHtml("#F0F0F0");
            this.Font = new Font("Tahoma", 8f);

            // 创建图像显示面板
            pnlCompareImages = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = ColorTranslator.FromHtml("#F0F0F0"),
                Padding = new Padding(10)
            };

            this.Controls.Add(pnlCompareImages);
        }

        /// <summary>
        /// 窗体加载事件
        /// </summary>
        private void CompareForm_Load(object sender, EventArgs e)
        {
            try
            {
                ApplyLanguage();

                DiagnosticLogger.Info("CompareForm加载完成");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("CompareForm初始化失败", ex);
            }
        }

        /// <summary>
        /// 窗体调整大小事件
        /// </summary>
        private void CompareForm_Resize(object sender, EventArgs e)
        {
            try
            {
                // 重新渲染图像以适应新尺寸
                RenderImages();
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("CompareForm调整大小失败", ex);
            }
        }

        /// <summary>
        /// 加载图像到CompareForm
        /// </summary>
        public void LoadImages(List<string> imagePathList)
        {
            try
            {
                // 【调试日志7】LoadImages接收参数
                DiagnosticLogger.Info("========== CompareForm.LoadImages 开始 ==========");
                DiagnosticLogger.Info($"接收到的参数: imagePathList={(imagePathList == null ? "null" : $"Count={imagePathList.Count}")}");
                if (imagePathList != null && imagePathList.Count > 0)
                {
                    DiagnosticLogger.Info($"第一个路径: {imagePathList[0]}");
                }

                // 保存图像路径列表
                this.imagePaths.Clear();
                if (imagePathList != null)
                {
                    this.imagePaths.AddRange(imagePathList);
                }

                // 【调试日志8】保存后的状态
                DiagnosticLogger.Info($"保存到imagePaths后: imagePaths.Count={imagePaths.Count}");

                // 刷新显示
                RenderImages();

                DiagnosticLogger.Info($"CompareForm加载图像完成：{imagePaths.Count}张");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("CompareForm加载图像失败", ex);
            }
        }

        /// <summary>
        /// 渲染图像
        /// </summary>
        private void RenderImages()
        {
            try
            {
                // 【调试日志9】RenderImages开始
                DiagnosticLogger.Info($"========== RenderImages 开始: imagePaths.Count={imagePaths.Count} ==========");

                // 清空旧控件的图像引用(不Dispose,因为可能是缓存的Bitmap)
                foreach (Control ctrl in pnlCompareImages.Controls)
                {
                    if (ctrl is PictureBox pb && pb.Image != null)
                    {
                        pb.Image = null;  // 只清空引用,让ThumbnailGenerator管理缓存生命周期
                    }
                }

                // 清空现有控件
                pnlCompareImages.Controls.Clear();

                if (imagePaths.Count == 0)
                {
                    // 【调试日志10】imagePaths为空
                    DiagnosticLogger.Warning("imagePaths为空，显示提示文本");

                    // 无图像：显示提示文本
                    Label lblEmpty = new Label
                    {
                        Text = "没有选中的图像",
                        AutoSize = true,
                        Location = new Point(10, 10),
                        Font = new Font("Tahoma", 10f),
                        ForeColor = Color.Gray
                    };

                    pnlCompareImages.Controls.Add(lblEmpty);
                    return;
                }

                // 计算缩略图尺寸（固定3列）
                int availableWidth = this.ClientSize.Width - 10 * 2;  // 减去Padding
                int thumbnailWidth = availableWidth / COLUMNS_PER_ROW;

                // 添加最小值限制，防止窗口过小时出现负数或0（防止参数错误异常）
                if (thumbnailWidth < 50) thumbnailWidth = 50;
                if (thumbnailWidth > availableWidth) thumbnailWidth = availableWidth - 10;

                int thumbnailHeight = thumbnailWidth;  // 正方形

                // 【调试日志11】开始渲染循环
                DiagnosticLogger.Info($"开始渲染{imagePaths.Count}张图片，缩略图尺寸: {thumbnailWidth}x{thumbnailHeight}");

                // 生成并显示缩略图
                int successCount = 0;
                for (int i = 0; i < imagePaths.Count; i++)
                {
                    string filePath = imagePaths[i];
                    DiagnosticLogger.Info($"处理第{i + 1}张: {filePath}");

                    if (!File.Exists(filePath))
                    {
                        DiagnosticLogger.Warning($"图像文件不存在：{filePath}");
                        continue;
                    }

                    // 使用ThumbnailGenerator生成缩略图
                    Bitmap thumbnail = thumbnailGenerator.GenerateThumbnail(filePath, thumbnailWidth, thumbnailHeight);

                    if (thumbnail == null)
                    {
                        DiagnosticLogger.Warning($"生成缩略图失败：{filePath}");
                        continue;
                    }

                    // 创建PictureBox
                    PictureBox picBox = new PictureBox
                    {
                        Image = thumbnail,
                        Size = new Size(thumbnailWidth, thumbnailHeight),
                        SizeMode = PictureBoxSizeMode.Zoom,
                        BorderStyle = BorderStyle.None
                    };

                    // 计算位置（3列布局）
                    int col = i % COLUMNS_PER_ROW;
                    int row = i / COLUMNS_PER_ROW;
                    picBox.Location = new Point(10 + col * thumbnailWidth, 10 + row * thumbnailHeight);

                    // 添加到面板
                    pnlCompareImages.Controls.Add(picBox);
                    successCount++;
                    DiagnosticLogger.Info($"成功添加第{i + 1}张图片到面板");
                }

                // 【调试日志12】渲染完成
                DiagnosticLogger.Info($"渲染完成: 成功{successCount}/{imagePaths.Count}张");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("CompareForm渲染图像失败", ex);
            }
        }

        /// <summary>
        /// 应用多语言
        /// </summary>
        private void ApplyLanguage()
        {
            try
            {
                this.Text = languageManager.GetText("CompareForm.Text");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("CompareForm应用多语言失败", ex);
            }
        }
    }
}
