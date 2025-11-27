; Dental 牙科影像系统安装脚本
; 使用 Inno Setup 编译

#define MyAppName "Dental牙科影像系统"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "福州惠医疗"
#define MyAppExeName "Dental.exe"
#define SourcePath "D:\bfundfuzhou\hui1218\zhang\Dev\Dental\bin\Debug"

[Setup]
; 应用程序基本信息
AppId={{8B5F7A9D-6C3E-4F2B-9A1D-3E7C8F4B2A5E}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\Dental
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=D:\bfundfuzhou\hui1218\zhang\Dev\Dental\Setup\Output
OutputBaseFilename=Dental_Setup_v{#MyAppVersion}
Compression=lzma
SolidCompression=yes
WizardStyle=modern

; 系统要求
MinVersion=6.1sp1
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

; 权限
PrivilegesRequired=admin

; 界面
SetupIconFile={#SourcePath}\Dental.exe
UninstallDisplayIcon={app}\{#MyAppExeName}

[Languages]
Name: "chinesesimplified"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; GroupDescription: "附加图标:"

[Files]
; 主程序
Source: "{#SourcePath}\Dental.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourcePath}\Dental.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourcePath}\Dental.pdb"; DestDir: "{app}"; Flags: ignoreversion

; 配置文件
Source: "{#SourcePath}\Sys.ini"; DestDir: "{app}"; Flags: ignoreversion onlyifdoesntexist
Source: "{#SourcePath}\Language.sil"; DestDir: "{app}"; Flags: ignoreversion

; AForge.NET 库
Source: "{#SourcePath}\AForge.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourcePath}\AForge.Video.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourcePath}\AForge.Video.DirectShow.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourcePath}\AForge.xml"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourcePath}\AForge.Video.xml"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourcePath}\AForge.Video.DirectShow.xml"; DestDir: "{app}"; Flags: ignoreversion

; SQLite 数据库库
Source: "{#SourcePath}\System.Data.SQLite.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourcePath}\System.Data.SQLite.xml"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourcePath}\x86\SQLite.Interop.dll"; DestDir: "{app}\x86"; Flags: ignoreversion
Source: "{#SourcePath}\x64\SQLite.Interop.dll"; DestDir: "{app}\x64"; Flags: ignoreversion

; 手柄DLL (可选，目前不可用)
Source: "{#SourcePath}\Capture.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourcePath}\emDLL.dll"; DestDir: "{app}"; Flags: ignoreversion

; 数据库目录
Source: "{#SourcePath}\Database\*"; DestDir: "{app}\Database"; Flags: ignoreversion recursesubdirs createallsubdirs

[Dirs]
; 创建必要目录
Name: "{app}\Logs"; Permissions: users-full
Name: "{app}\Picture"; Permissions: users-full
Name: "{app}\Database"; Permissions: users-full

[Icons]
; 开始菜单快捷方式
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\卸载 {#MyAppName}"; Filename: "{uninstallexe}"

; 桌面快捷方式
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
; 安装完成后运行
Filename: "{app}\{#MyAppExeName}"; Description: "运行 {#MyAppName}"; Flags: nowait postinstall skipifsilent

[Code]
// 检测 .NET Framework 4.8
function IsDotNetDetected(version: string; service: cardinal): boolean;
var
    key: string;
    install, release, serviceCount: cardinal;
    success: boolean;
begin
    // .NET Framework 4.8 检测
    key := 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full';
    success := RegQueryDWordValue(HKLM, key, 'Release', release);

    // .NET 4.8 = release >= 528040
    Result := success and (release >= 528040);
end;

function InitializeSetup(): Boolean;
begin
    if not IsDotNetDetected('v4\Full', 0) then
    begin
        MsgBox('本软件需要 .NET Framework 4.8 或更高版本。' #13#13
            '请先安装 .NET Framework 4.8，然后重新运行安装程序。' #13#13
            '下载地址: https://dotnet.microsoft.com/download/dotnet-framework/net48',
            mbCritical, MB_OK);
        Result := False;
    end
    else
        Result := True;
end;
