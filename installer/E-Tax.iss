; Inno Setup script cho E-Tax. Biên dịch bằng installer\publish-v1.ps1 (truyền /DAppVersion, /DSourceDir, /DOutputDir).
; Bộ cài nhỏ: chỉ chứa E-Tax (bản cần .NET). Máy thiếu thì bộ cài tự cài nốt:
;   - .NET 8 Desktop Runtime: tải từ Microsoft (aka.ms) rồi cài im lặng (Windows hỏi quyền admin một lần).
;   - Microsoft Edge WebView2 Runtime: bộ cài chính thức của Microsoft đóng kèm, cài im lặng.
; Cài E-Tax theo từng người dùng. Gỡ cài đặt KHÔNG xóa dữ liệu trong %AppData%\E-Tax và %LocalAppData%\E-Tax.
#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish\E-Tax-win-x64"
#endif
#ifndef OutputDir
  #define OutputDir "..\artifacts"
#endif

#define DotNetUrl "https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe"
#define WebView2Setup "MicrosoftEdgeWebview2Setup.exe"

[Setup]
AppId={{6F1B7C52-3A94-4E0D-9B8A-5D2C71E4A3F9}
AppName=E-Tax
AppVersion={#AppVersion}
AppPublisher=E-Tax
DefaultDirName={localappdata}\Programs\E-Tax
DefaultGroupName=E-Tax
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutputDir}
OutputBaseFilename=E-Tax-Setup
Compression=lzma2/ultra64
SolidCompression=yes
UninstallDisplayIcon={app}\E-Tax.exe
DisableProgramGroupPage=yes
DisableDirPage=yes
DisableReadyPage=yes
WizardStyle=modern
SetupIconFile=..\E-Tax\app.ico

[Messages]
; Inno Setup không có sẵn tiếng Việt: Việt hóa các câu người dùng thấy
SetupAppTitle=Cài đặt E-Tax
SetupWindowTitle=Cài đặt E-Tax
ButtonNext=&Tiếp
ButtonInstall=&Cài đặt
ButtonBack=< &Quay lại
ButtonCancel=Hủy
ButtonFinish=&Xong
ButtonYes=&Có
ButtonNo=&Không
WizardReady=Sẵn sàng cài đặt
ReadyLabel1=E-Tax sẽ được cài vào máy này.
ReadyLabel2a=Bấm Cài đặt để bắt đầu. Nếu máy thiếu thành phần của Microsoft (.NET 8, WebView2), bộ cài sẽ tự tải và cài luôn.
ReadyLabel2b=Bấm Cài đặt để bắt đầu. Nếu máy thiếu thành phần của Microsoft (.NET 8, WebView2), bộ cài sẽ tự tải và cài luôn.
WizardPreparing=Đang chuẩn bị
PreparingDesc=Đang chuẩn bị cài E-Tax.
WizardInstalling=Đang cài đặt
InstallingLabel=Vui lòng chờ trong khi E-Tax được cài vào máy.
StatusExtractFiles=Đang chép file...
StatusCreateIcons=Đang tạo lối tắt...
StatusSavingUninstall=Đang lưu thông tin gỡ cài đặt...
StatusRunProgram=Đang hoàn tất...
FinishedHeadingLabel=Đã cài xong E-Tax
FinishedLabelNoIcons=E-Tax đã được cài vào máy.
FinishedLabel=E-Tax đã được cài vào máy. Có thể mở từ biểu tượng trên màn hình hoặc menu Start.
ClickFinish=Bấm Xong để đóng bộ cài.
ExitSetupTitle=Thoát cài đặt
ExitSetupMessage=Chưa cài xong. Thoát bây giờ thì E-Tax sẽ chưa được cài.%n%nThoát cài đặt?
ErrorTitle=Lỗi
DownloadingLabel2=Đang tải...

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "{#WebView2Setup}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#SourceDir}\{#WebView2Setup}"; Flags: dontcopy

[Icons]
Name: "{userprograms}\E-Tax"; Filename: "{app}\E-Tax.exe"
Name: "{userdesktop}\E-Tax"; Filename: "{app}\E-Tax.exe"

[Run]
Filename: "{app}\E-Tax.exe"; Description: "Mở E-Tax"; Flags: nowait postinstall skipifsilent runasoriginaluser
; Cập nhật từ trong app (bộ cài chạy im lặng với /RELAUNCH=1): cài xong tự mở lại E-Tax
Filename: "{app}\E-Tax.exe"; Flags: nowait runasoriginaluser; Check: IsRelaunch

; Không có mục [UninstallDelete] cho %AppData%\E-Tax hay %LocalAppData%\E-Tax: dữ liệu người dùng được giữ lại.

[Code]
var
  DownloadPage: TDownloadWizardPage;

{ .NET 8 Desktop Runtime (x64) đã có chưa: tìm thư mục shared\Microsoft.WindowsDesktop.App\8.* }
function HasDotNet8Desktop: Boolean;
var
  FindRec: TFindRec;
begin
  Result := FindFirst(ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\8.*'), FindRec);
  if Result then FindClose(FindRec);
end;

function WebView2Version(RootKey: Integer; Key: String): String;
begin
  if not RegQueryStringValue(RootKey, Key, 'pv', Result) then Result := '';
end;

{ WebView2 Runtime đã có chưa (máy hoặc người dùng) }
function HasWebView2: Boolean;
var
  V: String;
begin
  V := WebView2Version(HKLM, 'SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}');
  if (V = '') or (V = '0.0.0.0') then
    V := WebView2Version(HKCU, 'Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}');
  Result := (V <> '') and (V <> '0.0.0.0');
end;

function IsRelaunch: Boolean;
begin
  Result := WizardSilent and (ExpandConstant('{param:RELAUNCH|0}') = '1');
end;

procedure InitializeWizard;
begin
  DownloadPage := CreateDownloadPage('Đang chuẩn bị', 'Tải thành phần cần thiết từ Microsoft...', nil);
end;

{ Cài .NET trước khi chép file (bước Sẵn sàng bị ẩn nên chạy ở trang Chào mừng → Tiếp) }
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ResultCode: Integer;
  Installer: String;
begin
  Result := '';
  if HasDotNet8Desktop then Exit;

  DownloadPage.Clear;
  DownloadPage.Add('{#DotNetUrl}', 'windowsdesktop-runtime-8-x64.exe', '');
  DownloadPage.Show;
  try
    try
      DownloadPage.Download;
    except
      Result := 'Không tải được .NET 8 Desktop Runtime từ Microsoft. Hãy kiểm tra Internet rồi chạy lại bộ cài.' + #13#10 + GetExceptionMessage;
      Exit;
    end;
    DownloadPage.SetText('Đang cài .NET 8 Desktop Runtime...', 'Windows có thể hỏi quyền quản trị, hãy bấm Có.');
    Installer := ExpandConstant('{tmp}\windowsdesktop-runtime-8-x64.exe');
    { runas: .NET cài cho cả máy nên cần quyền admin }
    if not ShellExec('runas', Installer, '/install /quiet /norestart', '', SW_SHOW, ewWaitUntilTerminated, ResultCode) then
      Result := 'Không chạy được bộ cài .NET 8 (có thể đã bấm Không ở hộp hỏi quyền).'
    else if (ResultCode <> 0) and (ResultCode <> 3010) and (ResultCode <> 1638) then
      Result := 'Cài .NET 8 Desktop Runtime không thành công (mã ' + IntToStr(ResultCode) + ').'
    else if ResultCode = 3010 then
      NeedsRestart := True;
  finally
    DownloadPage.Hide;
  end;
end;

{ Cài WebView2 sau khi chép file (không cần quyền admin) }
procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
begin
  if (CurStep = ssPostInstall) and not HasWebView2 then
  begin
    WizardForm.StatusLabel.Caption := 'Đang cài Microsoft Edge WebView2 Runtime...';
    ExtractTemporaryFile('{#WebView2Setup}');
    Exec(ExpandConstant('{tmp}\{#WebView2Setup}'), '/silent /install', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  end;
end;
