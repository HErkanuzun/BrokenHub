; Broken Hub - kurulum paketi (Inno Setup 6)
; Derleme: paketle.bat  (ya da: ISCC.exe /DAppVersion=1.0 installer\BrokenHub.iss, önce build.bat)
;
; - Yalnızca bu kullanıcı için kurulur (%LocalAppData%\Programs); yönetici izni istemez.
; - Program kuruluysa aynı yere üzerine kurar (güncelleme); çalışan kopya önce düzgünce kapatılır.
; - Windows "Uygulamalar" listesinde sürümüyle görünür. Kaldırırken ayarların da silinip silinmeyeceği sorulur.

#ifndef AppVersion
  #define AppVersion "1.0"
#endif
#define AppName "Broken Hub"
#define AppExe "BrokenHub.exe"
#define AppUrl "https://github.com/HErkanuzun/BrokenHub"

[Setup]
; AppId hiç değişmemeli: güncellemenin eski kurulumu bulması buna bağlı
AppId={{AB4E0799-CAAE-465C-BCED-14F73AACA452}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=HErkanuzun
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
AppCopyright=Copyright (c) 2026 HErkanuzun. MIT License.
VersionInfoVersion={#AppVersion}.0.0
VersionInfoProductName={#AppName}
VersionInfoDescription={#AppName} Setup
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
UsePreviousAppDir=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
LicenseFile=..\LICENSE
SetupIconFile=..\src\app.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
OutputDir=..\dist
OutputBaseFilename=BrokenHub-{#AppVersion}-Setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
ShowLanguageDialog=auto

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
turkish.DeleteData=Ayarlar da silinsin mi?%n%n(%1)
english.DeleteData=Also delete the settings?%n%n(%1)

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\bin\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "..\packaging\README.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent runasoriginaluser
; Hub kendini güncellerken (/RESTARTHUB=1): sessiz kurulum bitince yeni sürüm açılır
Filename: "{app}\{#AppExe}"; Flags: nowait; Check: RestartHub

[UninstallRun]
; Açık kopya varsa önce düzgünce kapatılır
Filename: "{app}\{#AppExe}"; Parameters: "--exit"; Flags: waituntilterminated runhidden; RunOnceId: "CloseApp"

[Code]
function RestartHub: Boolean;
begin
  Result := ExpandConstant('{param:RESTARTHUB|0}') = '1';
end;

// Dosyalar değiştirilmeden önce çalışan kopya düzgünce kapatılır:
// yeni exe geçici klasörden "--exit" ile çalıştırılır.
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ResultCode: Integer;
begin
  ExtractTemporaryFile('{#AppExe}');
  Exec(ExpandConstant('{tmp}\{#AppExe}'), '--exit', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Result := '';
end;

// Kaldırma bitince kullanıcı verisi sorulur (sessiz kaldırmada dokunulmaz)
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataDir: String;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    DataDir := ExpandConstant('{userappdata}\BrokenHub');
    if DirExists(DataDir) and not UninstallSilent then
      if MsgBox(FmtMessage(CustomMessage('DeleteData'), [DataDir]), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
        DelTree(DataDir, True, True, True);
  end;
end;
