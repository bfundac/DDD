using System;
using Dental.Database;
using Dental.Config;
using Dental.Models;

/// <summary>
/// 快速功能测试（C# 5.0兼容版本）
/// 编译: csc /r:Dental.exe /r:System.Data.SQLite.dll QuickTest.cs
/// </summary>
class QuickTest
{
    private static int passCount = 0;
    private static int failCount = 0;

    static void Main()
    {
        Console.WriteLine("========== 快速功能测试 ==========\n");

        // 数据库测试
        TestPatientAdd();
        TestImageAdd();

        // 配置测试
        TestConfigLoad();
        TestConfigGetSet();

        // 输出结果
        Console.WriteLine("\n========== 测试完成 ==========");
        Console.WriteLine("通过: " + passCount);
        Console.WriteLine("失败: " + failCount);
        if (passCount + failCount > 0)
        {
            double rate = (passCount * 100.0 / (passCount + failCount));
            Console.WriteLine("通过率: " + rate.ToString("F1") + "%");
        }

        Console.WriteLine("\n按任意键退出...");
        Console.ReadKey();
    }

    static void TestPatientAdd()
    {
        try
        {
            PatientRepository repo = new PatientRepository();
            Patient patient = new Patient
            {
                Name = "测试患者_" + DateTime.Now.Ticks.ToString()
            };

            int newId = repo.Add(patient);

            if (newId > 0)
            {
                Pass("PatientRepository.Add - 添加患者成功");
            }
            else
            {
                Fail("PatientRepository.Add - 添加患者失败");
            }
        }
        catch (Exception ex)
        {
            Fail("PatientRepository.Add - 异常: " + ex.Message);
        }
    }

    static void TestImageAdd()
    {
        try
        {
            ImageRepository imageRepo = new ImageRepository();
            PatientRepository patientRepo = new PatientRepository();

            // 创建患者
            Patient patient = new Patient { Name = "图像测试患者" };
            int patientId = patientRepo.Add(patient);

            // 添加图像
            ImageInfo image = new ImageInfo
            {
                PatientId = patientId,
                FileName = "test.png",
                FilePath = "D:\\test\\test.png",
                ImageWidth = 1920,
                ImageHeight = 1080,
                FileSize = 1024000,
                PatientDeleted = false
            };

            int newId = imageRepo.Add(image);

            if (newId > 0)
            {
                Pass("ImageRepository.Add - 添加图像记录成功");
            }
            else
            {
                Fail("ImageRepository.Add - 添加图像记录失败");
            }
        }
        catch (Exception ex)
        {
            Fail("ImageRepository.Add - 异常: " + ex.Message);
        }
    }

    static void TestConfigLoad()
    {
        try
        {
            ConfigManager config = ConfigManager.Instance;
            config.Load();
            Pass("ConfigManager.Load - 配置加载成功");
        }
        catch (Exception ex)
        {
            Fail("ConfigManager.Load - 异常: " + ex.Message);
        }
    }

    static void TestConfigGetSet()
    {
        try
        {
            ConfigManager config = ConfigManager.Instance;
            config.Load();

            string testValue = "TestValue_" + DateTime.Now.Ticks.ToString();
            config.SetValue("Test", "TestKey", testValue);

            string readValue = config.GetValue("Test", "TestKey", "");

            if (readValue == testValue)
            {
                Pass("ConfigManager.SetValue/GetValue - 设置和读取成功");
            }
            else
            {
                Fail("ConfigManager.SetValue/GetValue - 值不匹配");
            }
        }
        catch (Exception ex)
        {
            Fail("ConfigManager.SetValue/GetValue - 异常: " + ex.Message);
        }
    }

    static void Pass(string message)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("[PASS] " + message);
        Console.ResetColor();
        passCount++;
    }

    static void Fail(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("[FAIL] " + message);
        Console.ResetColor();
        failCount++;
    }
}
