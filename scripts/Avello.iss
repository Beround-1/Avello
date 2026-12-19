#define Version GetVersionNumbersString("..\publish\Avello.exe")
[Setup]
AppId=Avello.Browser
AppName=Avello
AppVersion={#Version}
AppPublisher=Avello
AppPublisherURL=https://anisolo.online/avello/
DefaultDirName={localappdata}\Programs\Avello
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=yes
WizardStyle=modern
SetupIconFile=..\ui\avello.ico
UninstallDisplayIcon={app}\Avello.exe
OutputDir=..\publish
OutputBaseFilename=AvelloSetup
Compression=zip/1
VersionInfoVersion={#Version}
AppMutex=Local\Avello_Desktop
CloseApplications=no
ChangesAssociations=yes
[Languages]
Name: ru; MessagesFile: compiler:Languages\Russian.isl
[Files]
Source: "..\publish\Avello.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\publish\WebView2Setup.exe"; Flags: dontcopy
Source: "..\publish\Avello.installed"; DestDir: "{app}"; Flags: ignoreversion
[Icons]
Name: "{userprograms}\Avello"; Filename: "{app}\Avello.exe"
Name: "{userdesktop}\Avello"; Filename: "{app}\Avello.exe"; Check: CreateDesktop
[Registry]
Root: HKCU; Subkey: "Software\Classes\AvelloURL"; ValueType: string; ValueData: "Avello URL"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Classes\AvelloURL"; ValueType: string; ValueName: "URL Protocol"; ValueData: ""
Root: HKCU; Subkey: "Software\Classes\AvelloURL\DefaultIcon"; ValueType: string; ValueData: """{app}\Avello.exe"",0"
Root: HKCU; Subkey: "Software\Classes\AvelloURL\shell\open\command"; ValueType: string; ValueData: """{app}\Avello.exe"" --url ""%1"""
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Avello"; ValueType: string; ValueData: "Avello"; Flags: uninsdeletekey
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Avello\DefaultIcon"; ValueType: string; ValueData: """{app}\Avello.exe"",0"
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Avello\shell\open\command"; ValueType: string; ValueData: """{app}\Avello.exe"""
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Avello\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "Avello"
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Avello\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "Браузер Avello для Windows"
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Avello\Capabilities"; ValueType: string; ValueName: "ApplicationIcon"; ValueData: """{app}\Avello.exe"",0"
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Avello\Capabilities\URLAssociations"; ValueType: string; ValueName: "http"; ValueData: "AvelloURL"
Root: HKCU; Subkey: "Software\Clients\StartMenuInternet\Avello\Capabilities\URLAssociations"; ValueType: string; ValueName: "https"; ValueData: "AvelloURL"
Root: HKCU; Subkey: "Software\RegisteredApplications"; ValueType: string; ValueName: "Avello"; ValueData: "Software\Clients\StartMenuInternet\Avello\Capabilities"; Flags: uninsdeletevalue
[Run]
Filename: "{app}\Avello.exe"; Description: "Запустить Avello"; Flags: postinstall nowait skipifsilent
Filename: "ms-settings:defaultapps?registeredAppUser=Avello"; Description: "Открыть настройки Windows для выбора Avello браузером по умолчанию"; Flags: shellexec postinstall unchecked skipifsilent nowait
[Code]
function CreateDesktop: Boolean;
begin
  Result := (ExpandConstant('{param:UPDATE|0}') <> '1') or FileExists(ExpandConstant('{userdesktop}\Avello.lnk'));
end;

function HasRuntime: Boolean;
var
  V: String;
  K: String;
begin
  K := 'Software\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';
  Result := (RegQueryStringValue(HKLM32, K, 'pv', V) and (V <> '') and (V <> '0.0.0.0')) or
            (RegQueryStringValue(HKCU, K, 'pv', V) and (V <> '') and (V <> '0.0.0.0'));
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
begin
  Result := '';
  if not HasRuntime then begin
    ExtractTemporaryFile('WebView2Setup.exe');
    if not Exec(ExpandConstant('{tmp}\WebView2Setup.exe'), '/silent /install', '', SW_HIDE, ewWaitUntilTerminated, Code)
       or not HasRuntime then
      Result := 'Не удалось установить Microsoft Edge WebView2. Проверьте интернет и повторите установку.';
  end;
end;
