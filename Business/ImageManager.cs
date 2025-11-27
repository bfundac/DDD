using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Dental.Database;
using Dental.Models;
using Dental.Utils;

namespace Dental.Business
{
    /// <summary>
    /// 图像管理器 - 负责临时图片保存、正式图片转换、图片删除等核心业务逻辑
    /// </summary>
    public class ImageManager
    {
        // 依赖注入
        private readonly ImageRepository imageRepository;
        private readonly PatientRepository patientRepository;

        // 当前患者
        private Patient currentPatient;

        // 线程安全锁（静态，确保全局唯一）
        private static readonly object sequenceLock = new object();

        /// <summary>
        /// 构造函数（依赖注入）
        /// </summary>
        public ImageManager(ImageRepository imageRepo, PatientRepository patientRepo)
        {
            this.imageRepository = imageRepo ?? throw new ArgumentNullException(nameof(imageRepo));
            this.patientRepository = patientRepo ?? throw new ArgumentNullException(nameof(patientRepo));
        }

        /// <summary>
        /// 设置当前患者
        /// </summary>
        public void SetCurrentPatient(Patient patient)
        {
            this.currentPatient = patient ?? throw new ArgumentNullException(nameof(patient));
            DiagnosticLogger.Info($"ImageManager设置当前患者：NO={patient.No}, Name={patient.Name}");
        }

        /// <summary>
        /// 获取当前患者
        /// </summary>
        public Patient GetCurrentPatient()
        {
            return currentPatient;
        }

        /// <summary>
        /// 保存临时图片
        /// </summary>
        /// <param name="image">要保存的图片</param>
        /// <returns>保存成功返回文件路径，失败返回null</returns>
        public string SaveTemporaryImage(Bitmap image)
        {
            if (image == null)
                throw new ArgumentNullException(nameof(image));

            if (currentPatient == null)
                throw new InvalidOperationException("未设置当前患者，无法保存图片");

            try
            {
                // 获取下一个序号（线程安全）
                int nextNumber = GetNextImageNumber();

                // 生成临时文件名：001.png
                string fileName = $"{nextNumber:D3}.png";

                // 临时目录：Picture\temp\{患者NO}\
                string tempDir = Path.Combine(Application.StartupPath, "Picture", "temp", currentPatient.No.ToString());
                FileHelper.EnsureDirectoryExists(tempDir);

                // 完整路径
                string fullPath = Path.Combine(tempDir, fileName);

                // 保存图片（PNG格式，24位真彩色）
                image.Save(fullPath, ImageFormat.Png);

                DiagnosticLogger.Info($"保存临时图片成功：{fullPath}");

                return fullPath;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("保存临时图片失败", ex);
                return null;
            }
        }

        /// <summary>
        /// 获取下一个图片序号（线程安全）
        /// </summary>
        /// <returns>下一个序号（1-999）</returns>
        private int GetNextImageNumber()
        {
            lock (sequenceLock)
            {
                try
                {
                    // 临时目录
                    string tempDir = Path.Combine(Application.StartupPath, "Picture", "temp", currentPatient.No.ToString());

                    // 如果目录不存在，返回1
                    if (!Directory.Exists(tempDir))
                    {
                        return 1;
                    }

                    // 获取所有PNG文件
                    string[] files = Directory.GetFiles(tempDir, "*.png");

                    if (files.Length == 0)
                    {
                        return 1;
                    }

                    // 正则表达式：匹配 001.png 格式
                    Regex regex = new Regex(@"^(\d{3})\.png$", RegexOptions.IgnoreCase);

                    int maxNumber = 0;

                    foreach (string file in files)
                    {
                        string fileName = Path.GetFileName(file);
                        Match match = regex.Match(fileName);

                        if (match.Success)
                        {
                            int number = int.Parse(match.Groups[1].Value);
                            if (number > maxNumber)
                            {
                                maxNumber = number;
                            }
                        }
                    }

                    // 返回最大值+1
                    int nextNumber = maxNumber + 1;

                    // 边界检查（最大999）
                    if (nextNumber > 999)
                    {
                        DiagnosticLogger.Warning("图片序号已达上限999，建议清理临时图片");
                        throw new InvalidOperationException("临时图片数量已达上限（999张），请先转为正式图片或删除");
                    }

                    return nextNumber;
                }
                catch (Exception ex)
                {
                    DiagnosticLogger.Error("获取下一个图片序号失败", ex);
                    throw;
                }
            }
        }

        /// <summary>
        /// 将临时图片转为正式图片（事务性保证）
        /// </summary>
        /// <param name="tempFileName">临时文件名（如 001.png）</param>
        /// <returns>成功返回ImageInfo对象，失败返回null</returns>
        public ImageInfo SavePermanently(string tempFileName)
        {
            if (string.IsNullOrWhiteSpace(tempFileName))
                throw new ArgumentException("临时文件名不能为空", nameof(tempFileName));

            if (currentPatient == null)
                throw new InvalidOperationException("未设置当前患者");

            string tempFilePath = null;
            string permanentFilePath = null;

            try
            {
                // 1. 构造临时文件路径
                string tempDir = Path.Combine(Application.StartupPath, "Picture", "temp", currentPatient.No.ToString());
                tempFilePath = Path.Combine(tempDir, tempFileName);

                // 2. 验证临时文件是否存在
                if (!File.Exists(tempFilePath))
                {
                    DiagnosticLogger.Warning($"临时文件不存在：{tempFilePath}");
                    return null;
                }

                // 3. 提取序号（从001.png提取001）
                Match match = Regex.Match(tempFileName, @"^(\d{3})\.png$", RegexOptions.IgnoreCase);
                if (!match.Success)
                {
                    DiagnosticLogger.Warning($"临时文件名格式不正确：{tempFileName}");
                    return null;
                }

                string sequence = match.Groups[1].Value;

                // 4. 生成正式文件名：001_20250104_143025.png
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string permanentFileName = $"{sequence}_{timestamp}.png";

                // 5. 正式目录：Picture\{患者NO}\
                string permanentDir = Path.Combine(Application.StartupPath, "Picture", currentPatient.No.ToString());
                FileHelper.EnsureDirectoryExists(permanentDir);

                permanentFilePath = Path.Combine(permanentDir, permanentFileName);

                // 6. 复制文件到正式目录（保留临时文件，等待成功后删除）
                File.Copy(tempFilePath, permanentFilePath, overwrite: false);

                DiagnosticLogger.Info($"文件复制成功：{tempFilePath} -> {permanentFilePath}");

                // 7. 创建ImageInfo对象
                ImageInfo imageInfo = new ImageInfo
                {
                    PatientId = currentPatient.Id,
                    FileName = permanentFileName,
                    FilePath = Path.Combine("Picture", currentPatient.No.ToString(), permanentFileName),
                    CaptureDate = DateTime.Now,
                    PatientDeleted = false
                };

                // 8. 保存到数据库
                int imageId = imageRepository.Add(imageInfo);

                if (imageId <= 0)
                {
                    // 数据库保存失败，删除已复制的正式文件（回滚）
                    DiagnosticLogger.Error("数据库保存失败，删除已复制的正式文件");
                    if (File.Exists(permanentFilePath))
                    {
                        File.Delete(permanentFilePath);
                    }
                    return null;
                }

                imageInfo.Id = imageId;

                // 9. 数据库保存成功，删除临时文件
                if (File.Exists(tempFilePath))
                {
                    File.Delete(tempFilePath);
                    DiagnosticLogger.Info($"删除临时文件：{tempFilePath}");
                }

                DiagnosticLogger.Info($"临时图片转正式成功：ImageId={imageId}, FileName={permanentFileName}");

                return imageInfo;
            }
            catch (Exception ex)
            {
                // 异常发生，回滚文件操作
                DiagnosticLogger.Error("临时图片转正式失败，执行回滚", ex);

                // 如果正式文件已创建，删除它
                if (!string.IsNullOrEmpty(permanentFilePath) && File.Exists(permanentFilePath))
                {
                    try
                    {
                        File.Delete(permanentFilePath);
                        DiagnosticLogger.Info($"回滚：删除正式文件 {permanentFilePath}");
                    }
                    catch (Exception deleteEx)
                    {
                        DiagnosticLogger.Error("回滚删除正式文件失败", deleteEx);
                    }
                }

                return null;
            }
        }

        /// <summary>
        /// 删除图片（软删除，仅标记数据库）
        /// </summary>
        /// <param name="imageId">图片ID</param>
        /// <returns>成功返回true，失败返回false</returns>
        public bool DeleteImage(int imageId)
        {
            try
            {
                if (imageId <= 0)
                {
                    DiagnosticLogger.Warning($"无效的图片ID：{imageId}");
                    return false;
                }

                // 调用Repository的软删除方法
                bool success = imageRepository.SoftDelete(imageId);

                if (success)
                {
                    DiagnosticLogger.Info($"软删除图片成功：ImageId={imageId}");
                }
                else
                {
                    DiagnosticLogger.Warning($"软删除图片失败：ImageId={imageId}");
                }

                return success;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"删除图片失败：ImageId={imageId}", ex);
                return false;
            }
        }

        /// <summary>
        /// 删除临时图片
        /// </summary>
        /// <param name="tempFileName">临时文件名（如 001.png）</param>
        /// <returns>成功返回true，失败返回false</returns>
        public bool DeleteTemporaryImage(string tempFileName)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(tempFileName))
                {
                    DiagnosticLogger.Warning("临时文件名为空");
                    return false;
                }

                if (currentPatient == null)
                {
                    DiagnosticLogger.Warning("未设置当前患者");
                    return false;
                }

                // 临时目录
                string tempDir = Path.Combine(Application.StartupPath, "Picture", "temp", currentPatient.No.ToString());
                string tempFilePath = Path.Combine(tempDir, tempFileName);

                if (!File.Exists(tempFilePath))
                {
                    DiagnosticLogger.Warning($"临时文件不存在：{tempFilePath}");
                    return false;
                }

                // 删除文件
                File.Delete(tempFilePath);
                DiagnosticLogger.Info($"删除临时图片成功：{tempFilePath}");

                return true;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"删除临时图片失败：{tempFileName}", ex);
                return false;
            }
        }

        /// <summary>
        /// 获取患者的所有图片（不包括已删除的）
        /// </summary>
        /// <param name="patientNo">患者编号</param>
        /// <returns>图片列表</returns>
        public List<ImageInfo> GetPatientImages(int patientNo)
        {
            try
            {
                // 根据NO查询患者
                Patient patient = patientRepository.GetByNo(patientNo);

                if (patient == null)
                {
                    DiagnosticLogger.Warning($"患者不存在：NO={patientNo}");
                    return new List<ImageInfo>();
                }

                // 获取患者的所有图片
                List<ImageInfo> images = imageRepository.GetByPatientId(patient.Id);

                // 过滤掉已软删除的图片
                images = images.Where(img => !img.PatientDeleted).ToList();

                // 按捕获时间排序
                images = images.OrderBy(img => img.CaptureDate).ToList();

                DiagnosticLogger.Info($"获取患者图片：NO={patientNo}, Count={images.Count}");

                return images;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error($"获取患者图片失败：NO={patientNo}", ex);
                return new List<ImageInfo>();
            }
        }

        /// <summary>
        /// 获取当前患者的所有临时图片文件名
        /// </summary>
        /// <returns>临时图片文件名列表</returns>
        public List<string> GetTemporaryImages()
        {
            try
            {
                if (currentPatient == null)
                {
                    DiagnosticLogger.Warning("未设置当前患者");
                    return new List<string>();
                }

                // 临时目录
                string tempDir = Path.Combine(Application.StartupPath, "Picture", "temp", currentPatient.No.ToString());

                if (!Directory.Exists(tempDir))
                {
                    return new List<string>();
                }

                // 获取所有PNG文件
                string[] files = Directory.GetFiles(tempDir, "*.png");

                // 提取文件名（不含路径）
                List<string> fileNames = files.Select(f => Path.GetFileName(f)).ToList();

                // 按文件名排序
                fileNames.Sort();

                return fileNames;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("获取临时图片列表失败", ex);
                return new List<string>();
            }
        }

        /// <summary>
        /// 清空当前患者的所有临时图片
        /// </summary>
        /// <returns>成功返回true，失败返回false</returns>
        public bool ClearTemporaryImages()
        {
            try
            {
                if (currentPatient == null)
                {
                    DiagnosticLogger.Warning("未设置当前患者");
                    return false;
                }

                // 临时目录
                string tempDir = Path.Combine(Application.StartupPath, "Picture", "temp", currentPatient.No.ToString());

                if (!Directory.Exists(tempDir))
                {
                    return true; // 目录不存在，视为已清空
                }

                // 获取所有PNG文件
                string[] files = Directory.GetFiles(tempDir, "*.png");

                // 删除所有文件
                foreach (string file in files)
                {
                    File.Delete(file);
                }

                DiagnosticLogger.Info($"清空临时图片成功：共{files.Length}个文件");

                return true;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("清空临时图片失败", ex);
                return false;
            }
        }

        /// <summary>
        /// 导出图片到目标目录（用于MainForm的图片导出功能）
        /// </summary>
        /// <param name="tempFileNames">临时文件名列表（如 001.png）</param>
        /// <param name="targetDirectory">目标目录路径</param>
        /// <returns>成功导出的文件数量</returns>
        public int ExportImages(List<string> tempFileNames, string targetDirectory)
        {
            if (tempFileNames == null || tempFileNames.Count == 0)
            {
                DiagnosticLogger.Warning("导出图片列表为空");
                return 0;
            }

            if (string.IsNullOrWhiteSpace(targetDirectory))
            {
                DiagnosticLogger.Warning("目标目录为空");
                return 0;
            }

            if (currentPatient == null)
            {
                DiagnosticLogger.Warning("未设置当前患者");
                return 0;
            }

            try
            {
                // 确保目标目录存在
                FileHelper.EnsureDirectoryExists(targetDirectory);

                int successCount = 0;

                // 临时目录
                string tempDir = Path.Combine(Application.StartupPath, "Picture", "temp", currentPatient.No.ToString());

                foreach (string tempFileName in tempFileNames)
                {
                    try
                    {
                        // 源文件路径
                        string sourceFile = Path.Combine(tempDir, tempFileName);

                        if (!File.Exists(sourceFile))
                        {
                            DiagnosticLogger.Warning($"临时文件不存在：{sourceFile}");
                            continue;
                        }

                        // 目标文件路径（保持原文件名）
                        string targetFile = Path.Combine(targetDirectory, tempFileName);

                        // 复制文件
                        File.Copy(sourceFile, targetFile, overwrite: true);

                        successCount++;
                    }
                    catch (Exception ex)
                    {
                        DiagnosticLogger.Error($"导出图片失败：{tempFileName}", ex);
                    }
                }

                DiagnosticLogger.Info($"导出图片完成：成功{successCount}个，失败{tempFileNames.Count - successCount}个");

                return successCount;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("导出图片失败", ex);
                return 0;
            }
        }
    }
}
