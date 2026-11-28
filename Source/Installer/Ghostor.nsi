Unicode true
!include "MUI2.nsh"
!include "x64.nsh"
!include "LogicLib.nsh"
Name "Ghostor Client (experimental)"
OutFile "../../dist/GhostorSetup.exe"
InstallDir "$LOCALAPPDATA\Programs\Ghostor Client"
RequestExecutionLevel user
SetCompressor /SOLID lzma
AllowSkipFiles off
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\GhostorClient"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
Function .onInit
  SetShellVarContext current
  StrCpy $INSTDIR "$LOCALAPPDATA\Programs\Ghostor Client"
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "Ghostor requires 64-bit Windows." /SD IDOK
    SetErrorLevel 1
    Quit
  ${EndIf}
  SetRegView 64
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 528040
    MessageBox MB_ICONSTOP "Install Microsoft .NET Framework 4.8 or newer, then run this installer again." /SD IDOK
    SetErrorLevel 1
    Quit
  ${EndIf}
FunctionEnd
; Do not overwrite a launcher or DLL that is still in use.
!macro CheckFile PATH
  ${If} ${FileExists} "${PATH}"
  System::Call 'kernel32::CreateFileW(w "${PATH}", i 0xC0000000, i 0, p 0, i 3, i 0, p 0) p.r0'
  ${If} $0 == -1
    MessageBox MB_ICONSTOP "Close Ghostor and Minecraft before installing or uninstalling." /SD IDOK
    SetErrorLevel 2
    Abort
  ${EndIf}
  System::Call 'kernel32::CloseHandle(p r0)'
  ${EndIf}
!macroend
Section "Install"
  !insertmacro CheckFile "$INSTDIR\Ghostor.exe"
  !insertmacro CheckFile "$INSTDIR\GhostorClient.dll"
  SetOutPath "$INSTDIR"
  File "../../dist/Ghostor.exe"
  File "../../dist/GhostorClient.dll"
  File /oname=README.md "../../README.md"
  File /oname=SECURITY-REVIEW.md "../../docs/security-review.md"
  StrCpy $0 -1
  ExecWait '"$INSTDIR\Ghostor.exe" --verify-files' $0
  ${If} $0 != 0
    MessageBox MB_ICONSTOP "Installed files could not be verified. Run the installer again." /SD IDOK
    SetErrorLevel 3
    Abort
  ${EndIf}
  ClearErrors
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateDirectory "$SMPROGRAMS\Ghostor Client"
  CreateShortCut "$SMPROGRAMS\Ghostor Client\Ghostor Client.lnk" "$INSTDIR\Ghostor.exe" "" "$INSTDIR\Ghostor.exe"
  WriteRegStr HKCU "${KEY}" "DisplayName" "Ghostor Client (experimental)"
  WriteRegStr HKCU "${KEY}" "DisplayVersion" "0.1.0"
  WriteRegStr HKCU "${KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\Ghostor.exe"
  WriteRegStr HKCU "${KEY}" "UninstallString" '$\"$INSTDIR\Uninstall.exe$\"'
  WriteRegStr HKCU "${KEY}" "QuietUninstallString" '$\"$INSTDIR\Uninstall.exe$\" /S'
  WriteRegDWORD HKCU "${KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${KEY}" "NoRepair" 1
  IfErrors 0 +4
    MessageBox MB_ICONSTOP "Could not register Ghostor. Run the installer again." /SD IDOK
    SetErrorLevel 4
    Abort
SectionEnd
Function un.onInit
  SetShellVarContext current
  SetRegView 64
FunctionEnd
Section "Uninstall"
  !insertmacro CheckFile "$INSTDIR\Ghostor.exe"
  !insertmacro CheckFile "$INSTDIR\GhostorClient.dll"
  ClearErrors
  Delete "$INSTDIR\Ghostor.exe"
  Delete "$INSTDIR\GhostorClient.dll"
  Delete "$INSTDIR\README.md"
  Delete "$INSTDIR\SECURITY-REVIEW.md"
  IfErrors 0 +4
    MessageBox MB_ICONSTOP "Some files could not be removed. Close Ghostor and Minecraft and retry." /SD IDOK
    SetErrorLevel 5
    Abort
  Delete "$SMPROGRAMS\Ghostor Client\Ghostor Client.lnk"
  RMDir "$SMPROGRAMS\Ghostor Client"
  DeleteRegKey HKCU "${KEY}"
  Delete "$INSTDIR\Uninstall.exe"
  ; Never recursively remove the install folder or user-added files.
  RMDir "$INSTDIR"
SectionEnd
