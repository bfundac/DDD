# Dental 发布包创建脚本
Write-Host "===================================="
Write-Host "   Dental 发布包打包工具"
Write-Host "===================================="
Write-Host ""

$SOURCE = "D:\bfundfuzhou\hui1218\zhang\Dev\Dental\bin\Debug"
$TARGET = "D:\bfundfuzhou\hui1218\zhang\Dev\Dental_发布包_v1.0"

# 清理旧包
Write-Host "[1/6] 清理旧的发布包..."
if (Test-Path $TARGET) {
    Remove-Item -Path $TARGET -Recurse -Force
}

# 创建目录
Write-Host "[2/6] 创建发布目录..."
New-Item -ItemType Directory -Path $TARGET -Force | Out-Null
New-Item -ItemType Directory -Path "$TARGET\x86" -Force | Out-Null
New-Item -ItemType Directory -Path "$TARGET\x64" -Force | Out-Null
New-Item -ItemType Directory -Path "$TARGET\Database" -Force | Out-Null
New-Item -ItemType Directory -Path "$TARGET\Logs" -Force | Out-Null
New-Item -ItemType Directory -Path "$TARGET\Picture" -Force | Out-Null

# 复制主程序
Write-Host "[3/6] 复制主程序文件..."
Copy-Item "$SOURCE\Dental.exe" -Destination $TARGET
Copy-Item "$SOURCE\Dental.exe.config" -Destination $TARGET
Copy-Item "$SOURCE\Sys.ini" -Destination $TARGET
Copy-Item "$SOURCE\Language.sil" -Destination $TARGET

# 复制依赖库
Write-Host "[4/6] 复制依赖库..."
Copy-Item "$SOURCE\AForge.dll" -Destination $TARGET
Copy-Item "$SOURCE\AForge.Video.dll" -Destination $TARGET
Copy-Item "$SOURCE\AForge.Video.DirectShow.dll" -Destination $TARGET
Copy-Item "$SOURCE\System.Data.SQLite.dll" -Destination $TARGET
Copy-Item "$SOURCE\x86\SQLite.Interop.dll" -Destination "$TARGET\x86\"
Copy-Item "$SOURCE\x64\SQLite.Interop.dll" -Destination "$TARGET\x64\"

# 复制手柄DLL
Write-Host "[5/6] 复制手柄DLL（暂不可用）..."
Copy-Item "$SOURCE\Capture.dll" -Destination $TARGET
Copy-Item "$SOURCE\emDLL.dll" -Destination $TARGET

# 复制数据库
Write-Host "[6/6] 复制数据库文件..."
if (Test-Path "$SOURCE\Database") {
    Copy-Item "$SOURCE\Database\*" -Destination "$TARGET\Database\" -Recurse -Force
}

# 使用说明文件已单独创建，这里不重复生成

Write-Host ""
Write-Host "===================================="
Write-Host "   打包完成！"
Write-Host "===================================="
Write-Host ""
Write-Host "发布包位置: $TARGET"
Write-Host ""
Write-Host "后续步骤:"
Write-Host "1. 压缩整个目录为 ZIP 文件"
Write-Host "2. 发送给用户"
Write-Host ""
