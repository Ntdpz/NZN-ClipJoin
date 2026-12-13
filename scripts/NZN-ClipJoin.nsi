Unicode true
!include "LogicLib.nsh"
!include "x64.nsh"

Name "NZN-ClipJoin"
Caption "NZN-ClipJoin"
BrandingText "NZN-ClipJoin"
OutFile "${PackageFile}"
Icon "..\src\NZN.ClipJoin.App\Assets\NZN-ClipJoin.ico"
RequestExecutionLevel user
SetCompressor /SOLID zlib
VIProductVersion "${AppVersion}.0"
VIAddVersionKey "ProductName" "NZN-ClipJoin"
VIAddVersionKey "ProductVersion" "${AppVersion}"
VIAddVersionKey "FileVersion" "${AppVersion}"
VIAddVersionKey "FileDescription" "NZN-ClipJoin for Windows x64"
VIAddVersionKey "LegalCopyright" "NZN-ClipJoin contributors"

!ifdef Standalone
    InstallDir "$LOCALAPPDATA\NZN-ClipJoin\Standalone\${PayloadId}"
    Page instfiles
    AutoCloseWindow true
!else
    !include "MUI2.nsh"
    !define UninstallKey "Software\Microsoft\Windows\CurrentVersion\Uninstall\NZN-ClipJoin"
    InstallDir "$LOCALAPPDATA\Programs\NZN-ClipJoin"
    InstallDirRegKey HKCU "${UninstallKey}" "InstallLocation"
    UninstallIcon "..\src\NZN.ClipJoin.App\Assets\NZN-ClipJoin.ico"
    !define MUI_FINISHPAGE_RUN "$INSTDIR\NZN-ClipJoin.exe"
    !insertmacro MUI_PAGE_WELCOME
    !insertmacro MUI_PAGE_DIRECTORY
    !insertmacro MUI_PAGE_INSTFILES
    !insertmacro MUI_PAGE_FINISH
    !insertmacro MUI_UNPAGE_CONFIRM
    !insertmacro MUI_UNPAGE_INSTFILES
    !insertmacro MUI_LANGUAGE "English"
!endif

Function .onInit
    ${IfNot} ${RunningX64}
        MessageBox MB_ICONSTOP "NZN-ClipJoin requires 64-bit Windows." /SD IDOK
        SetErrorLevel 1
        Abort
    ${EndIf}
    SetShellVarContext current
    SetRegView 64
!ifdef Standalone
    StrCpy $INSTDIR "$LOCALAPPDATA\NZN-ClipJoin\Standalone\${PayloadId}"
    System::Call 'kernel32::CreateMutexW(p 0, i 0, w "Local\NZN-ClipJoin-Standalone-${PayloadId}") p .r0 ?e'
    Pop $1
    ${If} $0 == 0
    ${OrIf} $1 == 183
        MessageBox MB_OK|MB_ICONINFORMATION "NZN-ClipJoin is already preparing its files." /SD IDOK
        Abort
    ${EndIf}
!endif
FunctionEnd

!macro CheckAppClosed
    ${If} ${FileExists} "$INSTDIR\NZN-ClipJoin.exe"
        ClearErrors
        FileOpen $0 "$INSTDIR\NZN-ClipJoin.exe" a
        ${If} ${Errors}
            MessageBox MB_ICONSTOP "Close NZN-ClipJoin and try again." /SD IDOK
            SetErrorLevel 1
            Abort
        ${EndIf}
        FileClose $0
    ${EndIf}
!macroend

Section "NZN-ClipJoin"
!ifdef Standalone
    ${If} ${FileExists} "$INSTDIR\.ready"
    ${AndIf} ${FileExists} "$INSTDIR\NZN-ClipJoin.exe"
    ${AndIf} ${FileExists} "$INSTDIR\tools\ffmpeg.exe"
    ${AndIf} ${FileExists} "$INSTDIR\tools\ffprobe.exe"
        Goto launch
    ${EndIf}
!endif
    !insertmacro CheckAppClosed
    ClearErrors
    SetOutPath "$INSTDIR"
    File /r "${PayloadDir}\*"
    ${If} ${Errors}
        MessageBox MB_ICONSTOP "NZN-ClipJoin could not write its files. Check the available space and folder permissions." /SD IDOK
        SetErrorLevel 1
        Abort
    ${EndIf}
!ifdef Standalone
    ClearErrors
    FileOpen $0 "$INSTDIR\.ready" w
    ${IfNot} ${Errors}
        FileClose $0
    ${EndIf}
    launch:
        SetOutPath "$INSTDIR"
        ClearErrors
        Exec '"$INSTDIR\NZN-ClipJoin.exe"'
        ${If} ${Errors}
            MessageBox MB_ICONSTOP "NZN-ClipJoin could not start." /SD IDOK
            SetErrorLevel 1
            Abort
        ${EndIf}
!else
    ClearErrors
    WriteUninstaller "$INSTDIR\Uninstall.exe"
    ${If} ${Errors}
        MessageBox MB_ICONSTOP "Setup could not create the uninstaller." /SD IDOK
        SetErrorLevel 1
        Abort
    ${EndIf}
    CreateShortcut "$SMPROGRAMS\NZN-ClipJoin.lnk" "$INSTDIR\NZN-ClipJoin.exe"
    WriteRegStr HKCU "${UninstallKey}" "DisplayName" "NZN-ClipJoin"
    WriteRegStr HKCU "${UninstallKey}" "DisplayVersion" "${AppVersion}"
    WriteRegStr HKCU "${UninstallKey}" "Publisher" "NZN-ClipJoin contributors"
    WriteRegStr HKCU "${UninstallKey}" "InstallLocation" "$INSTDIR"
    WriteRegStr HKCU "${UninstallKey}" "DisplayIcon" "$INSTDIR\NZN-ClipJoin.exe"
    WriteRegStr HKCU "${UninstallKey}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
    WriteRegStr HKCU "${UninstallKey}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
    WriteRegDWORD HKCU "${UninstallKey}" "NoModify" 1
    WriteRegDWORD HKCU "${UninstallKey}" "NoRepair" 1
!endif
SectionEnd

!ifndef Standalone
Function un.onInit
    SetShellVarContext current
    SetRegView 64
FunctionEnd

Section "Uninstall"
    !insertmacro CheckAppClosed
    !include "${UninstallFiles}"
    Delete "$SMPROGRAMS\NZN-ClipJoin.lnk"
    DeleteRegKey HKCU "${UninstallKey}"
    Delete "$INSTDIR\Uninstall.exe"
    RMDir "$INSTDIR"
SectionEnd
!endif
