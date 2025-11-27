@echo off
"C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" Dental.csproj /p:Configuration=Debug /p:Platform=x86 /t:Build /v:minimal
