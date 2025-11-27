using System;
using System.Drawing;
using System.IO;

namespace Dental.Models
{
    /// <summary>
    /// 图像文件的元数据信息
    /// </summary>
    public class ImageInfo
    {
        /// <summary>
        /// 主键ID（数据库自增）
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 关联患者ID（NOT NULL，外键）
        /// </summary>
        public int PatientId { get; set; }

        /// <summary>
        /// 文件名（NOT NULL）
        /// </summary>
        public string FileName { get; set; }

        /// <summary>
        /// 相对路径（NOT NULL）
        /// </summary>
        public string FilePath { get; set; }

        /// <summary>
        /// 捕获时间（默认当前时间）
        /// </summary>
        public DateTime CaptureDate { get; set; }

        /// <summary>
        /// 图像宽度（像素）
        /// </summary>
        public int ImageWidth { get; set; }

        /// <summary>
        /// 图像高度（像素）
        /// </summary>
        public int ImageHeight { get; set; }

        /// <summary>
        /// 文件大小（字节）
        /// </summary>
        public long FileSize { get; set; }

        /// <summary>
        /// 备注信息（可选）
        /// </summary>
        public string Notes { get; set; }

        /// <summary>
        /// 患者是否已删除（默认false）
        /// </summary>
        public bool PatientDeleted { get; set; }

        /// <summary>
        /// 默认构造函数
        /// </summary>
        public ImageInfo()
        {
            CaptureDate = DateTime.Now;
            PatientDeleted = false;
        }

        /// <summary>
        /// 带参数的构造函数
        /// </summary>
        /// <param name="patientId">患者ID</param>
        /// <param name="fileName">文件名</param>
        /// <param name="filePath">相对路径</param>
        public ImageInfo(int patientId, string fileName, string filePath) : this()
        {
            PatientId = patientId;
            FileName = fileName;
            FilePath = filePath;
        }

        /// <summary>
        /// 从文件加载元数据（宽高、文件大小）
        /// </summary>
        /// <param name="fullPath">文件完整路径</param>
        public void LoadMetadataFromFile(string fullPath)
        {
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException($"图像文件不存在: {fullPath}");
            }

            // 读取文件大小
            FileInfo fileInfo = new FileInfo(fullPath);
            FileSize = fileInfo.Length;

            // 读取图像尺寸
            using (Image img = Image.FromFile(fullPath))
            {
                ImageWidth = img.Width;
                ImageHeight = img.Height;
            }
        }

        /// <summary>
        /// 获取完整路径
        /// </summary>
        /// <returns>应用根目录 + FilePath</returns>
        public string GetFullPath()
        {
            string appPath = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(appPath, FilePath);
        }
    }
}
