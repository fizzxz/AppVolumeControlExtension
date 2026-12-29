[Setup]
AppId={{e0d771af-3006-4f0e-a536-daac17577880}
AppName=App Volume Control Extension
AppVersion=1.0.0.0
AppPublisher=Fizzxz
DefaultDirName={autopf}\AppVolumeControlExtension
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=installer
OutputBaseFilename=AppVolumeControlExtension-Setup-1.0.0.0-x64

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Registry]
Root: HKCU; Subkey: "SOFTWARE\Classes\CLSID\{{a72fd3d0-ba9f-4c49-ba3a-3f1764d2b430}"; Flags: uninsdeletekey
Root: HKCU; Subkey: "SOFTWARE\Classes\CLSID\{{a72fd3d0-ba9f-4c49-ba3a-3f1764d2b430}\LocalServer32"; ValueType: string; ValueData: """{app}\AppVolumeControlExtension.exe"" -RegisterProcessAsComServer"