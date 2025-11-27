@echo off
echo Restoring NuGet packages and building Dental project...

REM 使用MSBuild还原并编译
"C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" Dental.csproj /t:Restore;Build /p:Configuration=Debug /v:minimal

if errorlevel 1 (
    echo Build failed
    exit /b 1
) else (
    echo Build succeeded
    exit /b 0
)
