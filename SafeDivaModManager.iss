[Setup]
AppId=SafeDivaModManager.DMM.Guard
AppName=Safe Diva Mod Manager
AppVersion=1.7.5
AppVerName=Safe Diva Mod Manager 1.7.5
AppPublisher=Safe Diva Mod Manager
DefaultDirName={localappdata}\Programs\Safe Diva Mod Manager
DefaultGroupName=Safe Diva Mod Manager
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
MinVersion=10.0.22621
SetupIconFile=dmm\DivaModManager\Assets\miku.ico
UninstallDisplayIcon={app}\Safe Diva Mod Manager.exe
WizardStyle=modern
#ifdef LocalSign
SignTool=localsign
SignedUninstaller=yes
#endif
Compression=lzma2/fast
SolidCompression=yes
OutputDir=..\..\outputs\v1.7.5
OutputBaseFilename=Safe-Diva-Mod-Manager-Setup
ChangesAssociations=yes
CloseApplications=yes
CloseApplicationsFilter=*.exe,*.dll
RestartApplications=no
VersionInfoDescription=Safe Diva Mod Manager 安裝程式
VersionInfoVersion=1.7.5.0
ShowLanguageDialog=yes
[Languages]
Name: "chinesetraditional"; MessagesFile: "ChineseTraditional.isl"; InfoBeforeFile: "Readme-TW.txt"
Name: "english"; MessagesFile: "compiler:Default.isl"; InfoBeforeFile: "Readme-EN.txt"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"; InfoBeforeFile: "Readme-JP.txt"
[CustomMessages]
chinesetraditional.SDLocked=無法替換 %1。請關閉所有 Safe Diva Mod Manager 視窗後重試。若仍失敗，請檢查安裝資料夾的寫入權限。Windows 錯誤 %2。
english.SDLocked=Cannot replace %1. Close all Safe Diva Mod Manager windows and retry. If this persists, check write access to the installation folder. Windows error %2.
japanese.SDLocked=%1 を置き換えられません。Safe Diva Mod Manager をすべて終了し、再試行してください。解決しない場合はインストール先の書き込み権限を確認してください。Windows エラー %2。
chinesetraditional.SDDesktop=建立 Safe Diva Mod Manager 桌面捷徑
english.SDDesktop=Create a Safe Diva Mod Manager desktop shortcut
japanese.SDDesktop=デスクトップにショートカットを作成
chinesetraditional.SDLinks=使用 Safe Diva Mod Manager 開啟 divamodmanager 一鍵安裝連結（取代目前使用者的舊關聯）
english.SDLinks=Use Safe Diva Mod Manager for divamodmanager links (replaces your current association)
japanese.SDLinks=divamodmanager リンクを本ツールで開く（現在の関連付けを置き換えます）
chinesetraditional.SDCheck=執行防護自我檢查（不安裝模組）
english.SDCheck=Run self-check without installing mods
japanese.SDCheck=MOD を導入せずにセルフチェックを実行
chinesetraditional.SDLaunch=啟動 Safe Diva Mod Manager
english.SDLaunch=Launch Safe Diva Mod Manager
japanese.SDLaunch=Safe Diva Mod Manager を起動
chinesetraditional.SDDiag=防護自我檢查
english.SDDiag=Protection self-check
japanese.SDDiag=保護機能のセルフチェック
chinesetraditional.SDGuide=使用說明
english.SDGuide=User guide
japanese.SDGuide=操作ガイド
chinesetraditional.SDFailed=無法設定一鍵安裝。請從 Safe Diva Mod Manager 內下載模組。
english.SDFailed=Could not register links. Download from inside the manager.
japanese.SDFailed=関連付けに失敗しました。管理画面からダウンロードしてください。
[Tasks]
Name: "desktopicon"; Description: "{cm:SDDesktop}"
Name: "oneclick"; Description: "{cm:SDLinks}"
[Files]
Source: "Readme-EN.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "Readme-JP.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "dist\*"; Excludes: "DivaModManager.exe,*.pdb,*.gguf,*.nupkg,runtimes\win-x64\native\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs
Source: "dist\DivaModManager.exe"; DestDir: "{app}"; DestName: "Safe Diva Mod Manager.exe"; Flags: ignoreversion
Source: "Readme-TW.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "SafeDivaModManager-source.zip"; DestDir: "{app}"; Flags: ignoreversion
Source: "dmm\LICENSE"; DestDir: "{app}\Licenses"; DestName: "Safe Diva Mod Manager-GPL-3.0.txt"; Flags: ignoreversion
[Icons]
Name: "{group}\Safe Diva Mod Manager"; Filename: "{app}\Safe Diva Mod Manager.exe"; WorkingDir: "{app}"
Name: "{group}\{cm:SDDiag}"; Filename: "{app}\Safe Diva Mod Manager.exe"; Parameters: "--check"; WorkingDir: "{app}"
Name: "{group}\{cm:SDGuide}"; Filename: "{app}\README.md"
Name: "{userdesktop}\Safe Diva Mod Manager"; Filename: "{app}\Safe Diva Mod Manager.exe"; WorkingDir: "{app}"; Tasks: desktopicon
[Run]
Filename: "{app}\Safe Diva Mod Manager.exe"; WorkingDir: "{app}"; Flags: nowait skipifnotsilent; Check: IsManagerUpdate
Filename: "{app}\Safe Diva Mod Manager.exe"; Parameters: "--check"; Description: "{cm:SDCheck}"; Flags: postinstall skipifsilent waituntilterminated
Filename: "{app}\Safe Diva Mod Manager.exe"; Description: "{cm:SDLaunch}"; WorkingDir: "{app}"; Flags: postinstall skipifsilent nowait unchecked
[Code]
const
  ProtocolKey='Software\Classes\DivaModManager';
  CommandKey='Software\Classes\DivaModManager\shell\open\command';
  SavedKey='Software\Safe Diva Mod Manager\Backup';
function IsManagerUpdate: Boolean;
begin
  Result := WizardSilent and (StrToIntDef(ExpandConstant('{param:SDMMUPDATE|0}'),0)>0);
end;
function OpenProcess(Access: LongWord; Inherit: Integer; Pid: LongWord): THandle;
  external 'OpenProcess@kernel32.dll stdcall';
function WaitForSingleObject(Handle: THandle; Timeout: LongWord): LongWord;
  external 'WaitForSingleObject@kernel32.dll stdcall';
function CloseHandle(Handle: THandle): Integer;
  external 'CloseHandle@kernel32.dll stdcall';
function InitializeSetup: Boolean;
var Parent: THandle;
begin
  Result := True;
  if IsManagerUpdate then begin
    Parent := OpenProcess($00100000,0,StrToInt(ExpandConstant('{param:SDMMUPDATE}')));
    if Parent<>0 then begin
      Result := WaitForSingleObject(Parent,60000)=0;
      CloseHandle(Parent);
    end else Result := DLLGetLastError=87;
  end;
end;
function OpenExistingFile(Name: string; Access, Share, Security, Disposition, Flags, Template: LongWord): THandle;
  external 'CreateFileW@kernel32.dll stdcall';
function CheckReplacement(Name: string): string;
var Path: string; H: THandle; Err: Integer;
begin
  Result := '';
  Path := ExpandConstant('{app}\')+Name;
  if not FileExists(Path) then exit;
  // Request write and delete access without modifying the existing file.
  H := OpenExistingFile(Path,$40010000,7,0,3,0,0);
  if H = THandle(-1) then begin
    Err := DLLGetLastError;
    Result := FmtMessage(CustomMessage('SDLocked'), [Path,IntToStr(Err)]);
  end else CloseHandle(H);
end;
function PrepareToInstall(var NeedsRestart: Boolean): string;
begin
  Result := CheckReplacement('Accessibility.dll');
  if Result='' then Result := CheckReplacement('Safe Diva Mod Manager.exe');
  if Result='' then Result := CheckReplacement('DivaModManager.dll');
end;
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
  if (CurStep=ssPostInstall) and not IsManagerUpdate then begin
    if not FileExists(ExpandConstant('{localappdata}\SafeDivaModManager\language.txt')) then begin
      ForceDirectories(ExpandConstant('{localappdata}\SafeDivaModManager'));
      if ActiveLanguage='japanese' then
        SaveStringToFile(ExpandConstant('{localappdata}\SafeDivaModManager\language.txt'),'JP'+#13#10+'1',False)
      else if ActiveLanguage='english' then
        SaveStringToFile(ExpandConstant('{localappdata}\SafeDivaModManager\language.txt'),'EN'+#13#10+'1',False);
    end;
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
          MsgBox(CustomMessage('SDFailed'),mbError,MB_OK);
      end;
    end else Restore;
  end;
end;
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep=usUninstall then Restore;
end;
