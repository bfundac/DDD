using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using Dental.Utils;

namespace Dental.Business
{
    /// <summary>
    /// 缩略图生成器 - 负责生成高质量缩略图
    /// </summary>
    public class ThumbnailGenerator
    {
        // 缩略图缓存（文件路径 -> Bitmap）
        private Dictionary<string, Bitmap> thumbnailCache;

        // 缓存锁
        private readonly object cacheLock = new object();

        // 默认缩略图尺寸
        private const int DEFAULT_WIDTH = 100;
        private const int DEFAULT_HEIGHT = 75;

        /// <summary>
        /// 构造函数
        /// </summary>
        public ThumbnailGenerator()
        {
            thumbnailCache = new Dictionary<string, Bitmap>();
        }

        /// <summary>
        /// 生成缩略图（使用默认尺寸100×75）
        /// </summary>
        /// <param name="sourceImagePath">源图片路径</param>
        /// <returns>缩略图Bitmap对象</returns>
        public Bitmap GenerateThumbnail(string sourceImagePath)
        {
            return GenerateThumbnail(sourceImagePath, DEFAULT_WIDTH, DEFAULT_HEIGHT);
        }

        /// <summary>
        /// 生成缩略图（指定尺寸）
        /// </summary>
        /// <param name="sourceImagePath">源图片路径</param>
        /// <param name="width">缩略图宽度</param>
        /// <param name="height">缩略图高度</param>
        /// <returns>缩略图Bitmap对象</returns>
        public Bitmap GenerateThumbnail(string sourceImagePath, int width, int height)
        {
            if (string.IsNullOrWhiteSpace(sourceImagePath))
                throw new ArgumentException("源图片路径不能为空", nameof(sourceImagePath));

            if (width <= 0 || height <= 0)
                throw new ArgumentException("缩略图尺寸必须大于0");

            try
            {
                // 检查文件是否存在
                if (!File.Exists(sourceImagePath))
                {
                    DiagnosticLogger.Warning($"源图片不存在：{sourceImagePath}");
                    return null;
                }

                // 检查缓存
                string cacheKey = $"{sourceImagePath}_{width}x{height}";
                lock (cacheLock)
                {
                    if (thumbnailCache.ContainsKey(cacheKey))
                    {
                        DiagnosticLogger.Info($"从缓存获取缩略图：{cacheKey}");
                        return thumbnailCache[cacheKey];
                    }
                }

                // 加载源图片
                Bitmap thumbnail = null;
                using (Bitmap sourceImage = new Bitmap(sourceImagePath))
                {
                    // 创建缩略图
                    thumbnail = CreateHighQualityThumbnail(sourceImage, width, height);
                }

                // 添加到缓存
                lock (cacheLock)
                {
                    if (!thumbnailCache.ContainsKey(cacheKey))
                    {
                        thumbnailCache[cacheKey] = thumbnail;
                        DiagnosticLogger.Info($"生成缩略图成功并缓存：{cacheKey}");
                    }
                }

                return thumbnail;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"生成缩略图失败：{sourceImagePath}", ex);
                return null;
            }
        }

        /// <summary>
        /// 创建高质量缩略图（使用HighQualityBicubic插值）
        /// </summary>
        /// <param name="sourceImage">源图片</param>
        /// <param name="width">缩略图宽度</param>
        /// <param name="height">缩略图高度</param>
        /// <returns>缩略图Bitmap对象</returns>
        private Bitmap CreateHighQualityThumbnail(Bitmap sourceImage, int width, int height)
        {
            // 创建目标Bitmap
            Bitmap thumbnail = new Bitmap(width, height, PixelFormat.Format24bppRgb);

            // 使用Graphics绘制高质量缩略图
            using (Graphics graphics = Graphics.FromImage(thumbnail))
            {
                // 设置高质量渲染参数
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.SmoothingMode = SmoothingMode.HighQuality;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.CompositingQuality = CompositingQuality.HighQuality;

                // 绘制缩放后的图片
                graphics.DrawImage(sourceImage, 0, 0, width, height);
            }

            return thumbnail;
        }

        /// <summary>
        /// 从Bitmap对象生成缩略图（不读取文件）
        /// </summary>
        /// <param name="sourceImage">源图片Bitmap对象</param>
        /// <param name="width">缩略图宽度</param>
        /// <param name="height">缩略图高度</param>
        /// <returns>缩略图Bitmap对象</returns>
        public Bitmap GenerateThumbnailFromBitmap(Bitmap sourceImage, int width, int height)
        {
            if (sourceImage == null)
                throw new ArgumentNullException(nameof(sourceImage));

            if (width <= 0 || height <= 0)
                throw new ArgumentException("缩略图尺寸必须大于0");

            try
            {
                return CreateHighQualityThumbnail(sourceImage, width, height);
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("从Bitmap生成缩略图失败", ex);
                return null;
            }
        }

        /// <summary>
        /// 清除缩略图缓存
        /// </summary>
        public void ClearCache()
        {
            lock (cacheLock)
            {
                // 释放所有缓存的Bitmap
                foreach (var bitmap in thumbnailCache.Values)
                {
                    bitmap?.Dispose();
                }

                thumbnailCache.Clear();
                DiagnosticLogger.Info("缩略图缓存已清除");
            }
        }

        /// <summary>
        /// 清除指定文件的缩略图缓存
        /// </summary>
        /// <param name="sourceImagePath">源图片路径</param>
        public void ClearCache(string sourceImagePath)
        {
            if (string.IsNullOrWhiteSpace(sourceImagePath))
                return;

            lock (cacheLock)
            {
                // 查找所有相关的缓存键
                List<string> keysToRemove = new List<string>();

                foreach (string key in thumbnailCache.Keys)
                {
                    if (key.StartsWith(sourceImagePath + "_"))
                    {
                        keysToRemove.Add(key);
                    }
                }

                // 移除缓存
                foreach (string key in keysToRemove)
                {
                    thumbnailCache[key]?.Dispose();
                    thumbnailCache.Remove(key);
                }

                if (keysToRemove.Count > 0)
                {
                    DiagnosticLogger.Info($"清除缩略图缓存：{sourceImagePath}，共{keysToRemove.Count}个");
                }
            }
        }

        /// <summary>
        /// 获取缓存大小（缓存的缩略图数量）
        /// </summary>
        public int GetCacheSize()
        {
            lock (cacheLock)
            {
                return thumbnailCache.Count;
            }
        }

        /// <summary>
        /// 批量生成缩略图
        /// </summary>
        /// <param name="sourceImagePaths">源图片路径列表</param>
        /// <param name="width">缩略图宽度</param>
        /// <param name="height">缩略图高度</param>
        /// <returns>缩略图字典（路径 -> Bitmap）</returns>
        public Dictionary<string, Bitmap> GenerateThumbnails(List<string> sourceImagePaths, int width, int height)
        {
            Dictionary<string, Bitmap> thumbnails = new Dictionary<string, Bitmap>();

            if (sourceImagePaths == null || sourceImagePaths.Count == 0)
                return thumbnails;

            foreach (string path in sourceImagePaths)
            {
                try
                {
                    Bitmap thumbnail = GenerateThumbnail(path, width, height);
                    if (thumbnail != null)
                    {
                        thumbnails[path] = thumbnail;
                    }
                }
                catch (Exception ex)
                {
                    DiagnosticLogger.Error($"批量生成缩略图失败：{path}", ex);
                }
            }

            DiagnosticLogger.Info($"批量生成缩略图完成：成功{thumbnails.Count}/{sourceImagePaths.Count}");

            return thumbnails;
        }

        /// <summary>
        /// 保存缩略图到文件
        /// </summary>
        /// <param name="thumbnail">缩略图Bitmap对象</param>
        /// <param name="outputPath">输出路径</param>
        /// <returns>成功返回true，失败返回false</returns>
        public bool SaveThumbnail(Bitmap thumbnail, string outputPath)
        {
            if (thumbnail == null)
                throw new ArgumentNullException(nameof(thumbnail));

            if (string.IsNullOrWhiteSpace(outputPath))
                throw new ArgumentException("输出路径不能为空", nameof(outputPath));

            try
            {
                // 确保输出目录存在
                string directory = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    FileHelper.EnsureDirectoryExists(directory);
                }

                // 保存为PNG格式
                thumbnail.Save(outputPath, ImageFormat.Png);

                DiagnosticLogger.Info($"保存缩略图成功：{outputPath}");

                return true;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"保存缩略图失败：{outputPath}", ex);
                return false;
            }
        }

        /// <summary>
        /// 计算保持宽高比的缩略图尺寸
        /// </summary>
        /// <param name="originalWidth">原图宽度</param>
        /// <param name="originalHeight">原图高度</param>
        /// <param name="maxWidth">最大宽度</param>
        /// <param name="maxHeight">最大高度</param>
        /// <returns>缩略图尺寸（宽度，高度）</returns>
        public static (int width, int height) CalculateThumbnailSize(
            int originalWidth, int originalHeight, int maxWidth, int maxHeight)
        {
            if (originalWidth <= 0 || originalHeight <= 0)
                throw new ArgumentException("原图尺寸必须大于0");

            if (maxWidth <= 0 || maxHeight <= 0)
                throw new ArgumentException("最大尺寸必须大于0");

            // 计算宽高比
            double aspectRatio = (double)originalWidth / originalHeight;

            int thumbnailWidth = maxWidth;
            int thumbnailHeight = maxHeight;

            // 根据宽高比调整尺寸
            if (originalWidth > originalHeight)
            {
                // 横向图片：按宽度缩放
                thumbnailHeight = (int)(maxWidth / aspectRatio);
                if (thumbnailHeight > maxHeight)
                {
                    thumbnailHeight = maxHeight;
                    thumbnailWidth = (int)(maxHeight * aspectRatio);
                }
            }
            else
            {
                // 纵向或正方形图片：按高度缩放
                thumbnailWidth = (int)(maxHeight * aspectRatio);
                if (thumbnailWidth > maxWidth)
                {
                    thumbnailWidth = maxWidth;
                    thumbnailHeight = (int)(maxWidth / aspectRatio);
                }
            }

            return (thumbnailWidth, thumbnailHeight);
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            ClearCache();
        }
    }
}
