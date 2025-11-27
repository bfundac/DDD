using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;
using Dental.Utils;

namespace Dental.Business
{
    /// <summary>
    /// 打印管理器 - 负责图片打印布局和打印任务管理
    /// </summary>
    public class PrintManager
    {
        // 打印文档对象
        private PrintDocument printDocument;

        // 待打印的图片列表
        private List<Bitmap> imagesToPrint;

        // 当前打印页索引
        private int currentPageIndex;

        // 每页打印的图片数量
        private int imagesPerPage;

        // 页面边距（像素）
        private const int PAGE_MARGIN = 20;

        // 图片间距（像素）
        private const int IMAGE_SPACING = 10;

        /// <summary>
        /// 构造函数
        /// </summary>
        public PrintManager()
        {
            printDocument = new PrintDocument();
            imagesToPrint = new List<Bitmap>();
            currentPageIndex = 0;
            imagesPerPage = 4; // 默认2×2布局

            // 注册打印事件
            printDocument.PrintPage += PrintDocument_PrintPage;
        }

        /// <summary>
        /// 设置待打印的图片
        /// </summary>
        /// <param name="images">图片列表</param>
        public void SetImages(List<Bitmap> images)
        {
            if (images == null)
                throw new ArgumentNullException(nameof(images));

            this.imagesToPrint = images;
            this.currentPageIndex = 0;

            DiagnosticLogger.Info($"设置待打印图片：{images.Count}张");
        }

        /// <summary>
        /// 设置每页打印的图片数量（自动计算布局）
        /// </summary>
        /// <param name="count">图片数量（1, 2, 4, 6, 9, 12, 16）</param>
        public void SetImagesPerPage(int count)
        {
            // 验证支持的布局
            int[] supportedCounts = { 1, 2, 4, 6, 9, 12, 16 };
            if (!supportedCounts.Contains(count))
            {
                DiagnosticLogger.Warning($"不支持的每页图片数量：{count}，使用默认值4");
                this.imagesPerPage = 4;
                return;
            }

            this.imagesPerPage = count;
            DiagnosticLogger.Info($"设置每页打印图片数量：{count}");
        }

        /// <summary>
        /// 开始打印
        /// </summary>
        /// <returns>成功返回true，失败返回false</returns>
        public bool Print()
        {
            try
            {
                if (imagesToPrint == null || imagesToPrint.Count == 0)
                {
                    DiagnosticLogger.Warning("没有待打印的图片");
                    return false;
                }

                // 重置页索引
                currentPageIndex = 0;

                // 显示打印对话框
                PrintDialog printDialog = new PrintDialog();
                printDialog.Document = printDocument;

                if (printDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    // 用户点击确定，开始打印
                    printDocument.Print();
                    DiagnosticLogger.Info("打印任务已提交");
                    return true;
                }
                else
                {
                    DiagnosticLogger.Info("用户取消打印");
                    return false;
                }
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("打印失败", ex);
                return false;
            }
        }

        /// <summary>
        /// 打印预览
        /// </summary>
        /// <returns>成功返回true，失败返回false</returns>
        public bool PrintPreview()
        {
            try
            {
                if (imagesToPrint == null || imagesToPrint.Count == 0)
                {
                    DiagnosticLogger.Warning("没有待打印的图片");
                    return false;
                }

                // 重置页索引
                currentPageIndex = 0;

                // 显示打印预览对话框
                PrintPreviewDialog previewDialog = new PrintPreviewDialog();
                previewDialog.Document = printDocument;
                previewDialog.ShowDialog();

                DiagnosticLogger.Info("显示打印预览");
                return true;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("打印预览失败", ex);
                return false;
            }
        }

        /// <summary>
        /// 打印页面事件处理
        /// </summary>
        private void PrintDocument_PrintPage(object sender, PrintPageEventArgs e)
        {
            try
            {
                // 计算当前页的图片索引范围
                int startIndex = currentPageIndex * imagesPerPage;
                int endIndex = Math.Min(startIndex + imagesPerPage, imagesToPrint.Count);

                if (startIndex >= imagesToPrint.Count)
                {
                    // 没有更多图片，结束打印
                    e.HasMorePages = false;
                    return;
                }

                // 获取当前页的图片
                List<Bitmap> currentPageImages = imagesToPrint.GetRange(startIndex, endIndex - startIndex);

                // 计算布局
                var layout = CalculateLayout(currentPageImages.Count);

                // 计算可用打印区域
                Rectangle printArea = e.MarginBounds;

                // 绘制图片
                DrawImagesOnPage(e.Graphics, currentPageImages, printArea, layout);

                // 移到下一页
                currentPageIndex++;

                // 判断是否还有更多页
                e.HasMorePages = (currentPageIndex * imagesPerPage) < imagesToPrint.Count;

                DiagnosticLogger.Info($"打印页面{currentPageIndex}：图片{startIndex + 1}-{endIndex}");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("打印页面处理失败", ex);
                e.HasMorePages = false;
            }
        }

        /// <summary>
        /// 计算打印布局（行数×列数）
        /// </summary>
        /// <param name="imageCount">图片数量</param>
        /// <returns>(行数, 列数)</returns>
        private (int rows, int cols) CalculateLayout(int imageCount)
        {
            if (imageCount <= 0)
                return (0, 0);

            // 根据imagesPerPage确定布局
            switch (imagesPerPage)
            {
                case 1:
                    return (1, 1); // 1×1
                case 2:
                    return (1, 2); // 1×2
                case 4:
                    return (2, 2); // 2×2
                case 6:
                    return (2, 3); // 2×3
                case 9:
                    return (3, 3); // 3×3
                case 12:
                    return (3, 4); // 3×4
                case 16:
                    return (4, 4); // 4×4
                default:
                    return (2, 2); // 默认2×2
            }
        }

        /// <summary>
        /// 在页面上绘制图片
        /// </summary>
        /// <param name="graphics">图形对象</param>
        /// <param name="images">图片列表</param>
        /// <param name="printArea">打印区域</param>
        /// <param name="layout">布局（行数，列数）</param>
        private void DrawImagesOnPage(Graphics graphics, List<Bitmap> images, Rectangle printArea, (int rows, int cols) layout)
        {
            int rows = layout.rows;
            int cols = layout.cols;

            if (rows == 0 || cols == 0)
                return;

            // 计算每个图片的显示区域尺寸
            int cellWidth = (printArea.Width - (cols - 1) * IMAGE_SPACING) / cols;
            int cellHeight = (printArea.Height - (rows - 1) * IMAGE_SPACING) / rows;

            // 绘制每张图片
            for (int i = 0; i < images.Count; i++)
            {
                // 计算行列位置
                int row = i / cols;
                int col = i % cols;

                // 计算绘制位置
                int x = printArea.Left + col * (cellWidth + IMAGE_SPACING);
                int y = printArea.Top + row * (cellHeight + IMAGE_SPACING);

                // 创建绘制区域
                Rectangle cellRect = new Rectangle(x, y, cellWidth, cellHeight);

                // 绘制图片（保持宽高比）
                DrawImageInCell(graphics, images[i], cellRect);
            }
        }

        /// <summary>
        /// 在单元格中绘制图片（保持宽高比）
        /// </summary>
        /// <param name="graphics">图形对象</param>
        /// <param name="image">图片</param>
        /// <param name="cellRect">单元格矩形</param>
        private void DrawImageInCell(Graphics graphics, Bitmap image, Rectangle cellRect)
        {
            if (image == null)
                return;

            // 计算保持宽高比的绘制矩形
            float imageAspect = (float)image.Width / image.Height;
            float cellAspect = (float)cellRect.Width / cellRect.Height;

            Rectangle drawRect;

            if (imageAspect > cellAspect)
            {
                // 图片更宽，按宽度缩放
                int drawWidth = cellRect.Width;
                int drawHeight = (int)(cellRect.Width / imageAspect);
                int offsetY = (cellRect.Height - drawHeight) / 2;

                drawRect = new Rectangle(cellRect.X, cellRect.Y + offsetY, drawWidth, drawHeight);
            }
            else
            {
                // 图片更高，按高度缩放
                int drawHeight = cellRect.Height;
                int drawWidth = (int)(cellRect.Height * imageAspect);
                int offsetX = (cellRect.Width - drawWidth) / 2;

                drawRect = new Rectangle(cellRect.X + offsetX, cellRect.Y, drawWidth, drawHeight);
            }

            // 绘制图片
            graphics.DrawImage(image, drawRect);
        }

        /// <summary>
        /// 获取打印机列表
        /// </summary>
        /// <returns>打印机名称列表</returns>
        public static List<string> GetPrinters()
        {
            try
            {
                List<string> printers = new List<string>();

                foreach (string printer in PrinterSettings.InstalledPrinters)
                {
                    printers.Add(printer);
                }

                DiagnosticLogger.Info($"获取打印机列表：{printers.Count}个");

                return printers;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("获取打印机列表失败", ex);
                return new List<string>();
            }
        }

        /// <summary>
        /// 设置默认打印机
        /// </summary>
        /// <param name="printerName">打印机名称</param>
        public void SetPrinter(string printerName)
        {
            if (string.IsNullOrWhiteSpace(printerName))
                return;

            try
            {
                printDocument.PrinterSettings.PrinterName = printerName;
                DiagnosticLogger.Info($"设置打印机：{printerName}");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"设置打印机失败：{printerName}", ex);
            }
        }

        /// <summary>
        /// 获取当前打印机名称
        /// </summary>
        public string GetCurrentPrinter()
        {
            return printDocument.PrinterSettings.PrinterName;
        }

        /// <summary>
        /// 打印图片（包装方法，用于MainForm）
        /// </summary>
        /// <param name="imagePaths">图片路径列表</param>
        /// <returns>成功返回true，失败返回false</returns>
        public bool PrintImages(List<string> imagePaths)
        {
            if (imagePaths == null || imagePaths.Count == 0)
            {
                DiagnosticLogger.Warning("打印图片列表为空");
                return false;
            }

            try
            {
                // 加载所有图片
                List<Bitmap> bitmaps = new List<Bitmap>();

                foreach (string imagePath in imagePaths)
                {
                    try
                    {
                        if (!System.IO.File.Exists(imagePath))
                        {
                            DiagnosticLogger.Warning($"图片文件不存在：{imagePath}");
                            continue;
                        }

                        // 加载图片
                        Bitmap bitmap = new Bitmap(imagePath);
                        bitmaps.Add(bitmap);
                    }
                    catch (Exception ex)
                    {
                        DiagnosticLogger.Error($"加载图片失败：{imagePath}", ex);
                    }
                }

                if (bitmaps.Count == 0)
                {
                    DiagnosticLogger.Warning("没有可打印的图片");
                    return false;
                }

                // 使用现有的打印方法
                SetImages(bitmaps);
                bool result = Print();

                // 释放Bitmap资源
                foreach (Bitmap bitmap in bitmaps)
                {
                    bitmap?.Dispose();
                }

                return result;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("打印图片失败", ex);
                return false;
            }
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            printDocument?.Dispose();
            imagesToPrint?.Clear();
        }
    }
}
