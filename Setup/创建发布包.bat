@echo off
chcp 65001 >nul
echo ====================================
echo    Dental 发布包打包工具
echo ====================================
echo.

set SOURCE=D:\bfundfuzhou\hui1218\zhang\Dev\Dental\bin\Debug
set TARGET=D:\bfundfuzhou\hui1218\zhang\Dev\Dental_发布包_v1.0

echo [1/6] 清理旧的发布包...
if exist "%TARGET%" (
    rmdir /s /q "%TARGET%"
)

echo [2/6] 创建发布目录...
mkdir "%TARGET%"
mkdir "%TARGET%\x86"
mkdir "%TARGET%\x64"
mkdir "%TARGET%\Database"
mkdir "%TARGET%\Logs"
mkdir "%TARGET%\Picture"

echo [3/6] 复制主程序文件...
copy "%SOURCE%\Dental.exe" "%TARGET%\" >nul
copy "%SOURCE%\Dental.exe.config" "%TARGET%\" >nul
copy "%SOURCE%\Sys.ini" "%TARGET%\" >nul
copy "%SOURCE%\Language.sil" "%TARGET%\" >nul

echo [4/6] 复制依赖库...
copy "%SOURCE%\AForge.dll" "%TARGET%\" >nul
copy "%SOURCE%\AForge.Video.dll" "%TARGET%\" >nul
copy "%SOURCE%\AForge.Video.DirectShow.dll" "%TARGET%\" >nul
copy "%SOURCE%\System.Data.SQLite.dll" "%TARGET%\" >nul
copy "%SOURCE%\x86\SQLite.Interop.dll" "%TARGET%\x86\" >nul
copy "%SOURCE%\x64\SQLite.Interop.dll" "%TARGET%\x64\" >nul

echo [5/6] 复制手柄DLL（暂不可用）...
copy "%SOURCE%\Capture.dll" "%TARGET%\" >nul
copy "%SOURCE%\emDLL.dll" "%TARGET%\" >nul

echo [6/6] 复制数据库文件...
if exist "%SOURCE%\Database\*" (
    xcopy "%SOURCE%\Database\*" "%TARGET%\Database\" /s /e /y >nul
)

echo.
echo ====================================
echo    打包完成！
echo ====================================
echo.
echo 发布包位置: %TARGET%
echo.
echo 后续步骤:
echo 1. 压缩整个目录为 ZIP 文件
echo 2. 发送给用户
echo 3. 用户解压后直接运行 Dental.exe
echo.
echo 注意: 用户需要安装 .NET Framework 4.8
echo.
pause
