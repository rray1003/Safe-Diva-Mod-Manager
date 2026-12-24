[Setup]
AppId=SafeDivaModManager.DMM.Guard
AppName=Safe Diva Mod Manager
AppVersion=1.6.0
AppVerName=Safe Diva Mod Manager 1.6
AppPublisher=Safe Diva Mod Manager
DefaultDirName={localappdata}\Programs\Safe Diva Mod Manager
DefaultGroupName=Safe Diva Mod Manager
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
MinVersion=10.0.22621
SetupIconFile=dmm\DivaModManager\Assets\safe.ico
UninstallDisplayIcon={app}\Safe Diva Mod Manager.exe
WizardStyle=modern
#ifdef LocalSign
SignTool=localsign
SignedUninstaller=yes
#endif
Compression=lzma2/fast
SolidCompression=yes
OutputDir=..\outputs
OutputBaseFilename=Safe-Diva-Mod-Manager-Setup
ChangesAssociations=yes
CloseApplications=no
RestartApplications=no
VersionInfoDescription=Safe Diva Mod Manager 安裝程式
VersionInfoVersion=1.6.0.0
InfoBeforeFile=Readme-TW.txt
[Languages]
Name: "chinesetraditional"; MessagesFile: "ChineseTraditional.isl"
[Tasks]
Name: "desktopicon"; Description: "建立 Safe Diva Mod Manager 桌面捷徑"
Name: "oneclick"; Description: "使用 Safe Diva Mod Manager 開啟 divamodmanager 一鍵安裝連結（取代目前使用者的舊關聯）"
[Files]
Source: "dist\*"; Excludes: "DivaModManager.exe,*.pdb"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "dist\DivaModManager.exe"; DestDir: "{app}"; DestName: "Safe Diva Mod Manager.exe"; Flags: ignoreversion
Source: "Readme-TW.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "SafeDivaModManager-source.zip"; DestDir: "{app}"; Flags: ignoreversion
Source: "dmm\LICENSE"; DestDir: "{app}\Licenses"; DestName: "Safe Diva Mod Manager-GPL-3.0.txt"; Flags: ignoreversion
[Icons]
Name: "{group}\Safe Diva Mod Manager"; Filename: "{app}\Safe Diva Mod Manager.exe"; WorkingDir: "{app}"
Name: "{group}\防護自我檢查"; Filename: "{app}\Safe Diva Mod Manager.exe"; Parameters: "--check"; WorkingDir: "{app}"
Name: "{group}\使用說明"; Filename: "{app}\Readme-TW.txt"
Name: "{userdesktop}\Safe Diva Mod Manager"; Filename: "{app}\Safe Diva Mod Manager.exe"; WorkingDir: "{app}"; Tasks: desktopicon
[Run]
Filename: "{app}\Safe Diva Mod Manager.exe"; Parameters: "--check"; Description: "執行防護自我檢查（不安裝模組）"; Flags: postinstall skipifsilent waituntilterminated
Filename: "{app}\Safe Diva Mod Manager.exe"; Description: "啟動 Safe Diva Mod Manager"; WorkingDir: "{app}"; Flags: postinstall skipifsilent nowait unchecked
[Code]
const
  ProtocolKey='Software\Classes\DivaModManager';
  CommandKey='Software\Classes\DivaModManager\shell\open\command';
  SavedKey='Software\Safe Diva Mod Manager\Backup';
function Handler: string;
begin
  Result := ExpandConstant('"{app}\Safe Diva Mod Manager.exe" -download "%1"');
end;
procedure SaveValue(Key: string; Name: string; Backup: string);
var Value: string;
begin
  if RegQueryStringValue(HKCU, Key, Name, Value) then
    RegWriteStringValue(HKCU, SavedKey, Backup, Value)
  else
    RegDeleteValue(HKCU, SavedKey, Backup);
end;
procedure RestoreValue(Key: string; Name: string; Backup: string);
var Value: string;
begin
  if RegQueryStringValue(HKCU, SavedKey, Backup, Value) then
    RegWriteStringValue(HKCU, Key, Name, Value)
  else
    RegDeleteValue(HKCU, Key, Name);
end;
procedure Restore;
var Current: string;
begin
  if RegKeyExists(HKCU,SavedKey) and RegQueryStringValue(HKCU,CommandKey,'',Current) and (Current=Handler) then begin
    RestoreValue(CommandKey,'','Command');
    RestoreValue(ProtocolKey,'','Name');
    RestoreValue(ProtocolKey,'URL Protocol','Protocol');
    RegDeleteKeyIfEmpty(HKCU,CommandKey);
    RegDeleteKeyIfEmpty(HKCU,ProtocolKey+'\shell\open');
    RegDeleteKeyIfEmpty(HKCU,ProtocolKey+'\shell');
    RegDeleteKeyIfEmpty(HKCU,ProtocolKey);
  end;
  RegDeleteKeyIncludingSubkeys(HKCU,SavedKey);
  RegDeleteKeyIfEmpty(HKCU,'Software\Safe Diva Mod Manager');
end;
procedure CurStepChanged(CurStep: TSetupStep);
var Current: string;
begin
  if CurStep=ssPostInstall then begin
    if WizardIsTaskSelected('oneclick') then begin
      Current:='';
      RegQueryStringValue(HKCU,CommandKey,'',Current);
      if Current<>Handler then begin
        SaveValue(CommandKey,'','Command');
        SaveValue(ProtocolKey,'','Name');
        SaveValue(ProtocolKey,'URL Protocol','Protocol');
        RegWriteStringValue(HKCU,SavedKey,'Saved','1');
        RegWriteStringValue(HKCU,ProtocolKey,'','URL:divamodmanager');
        RegWriteStringValue(HKCU,ProtocolKey,'URL Protocol','');
        if not RegWriteStringValue(HKCU,CommandKey,'',Handler) then
          MsgBox('無法設定一鍵安裝。請從 Safe Diva Mod Manager 內下載模組。',mbError,MB_OK);
      end;
    end else Restore;
  end;
end;
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep=usUninstall then Restore;
end;

