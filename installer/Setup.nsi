Unicode True
!include "MUI2.nsh"
!include "x64.nsh"
Name "Deck Keyboard 3.1.0-beta"
OutFile "dist\DeckKeyboard-3.1.0-beta-Setup.exe"
InstallDir "$LOCALAPPDATA\DeckKeyboard\Application"
RequestExecutionLevel user
SetCompressor zlib
VIProductVersion "3.1.0.0"
VIAddVersionKey "ProductName" "Deck Keyboard"
VIAddVersionKey "FileDescription" "Deck Keyboard installer"
VIAddVersionKey "LegalCopyright" "Deck Keyboard contributors"
VIAddVersionKey "FileVersion" "3.1.0-beta"
!define MUI_ICON "src\DeckKeyboard\DeckKeyboard.ico"
!define MUI_UNICON "src\DeckKeyboard\DeckKeyboard.ico"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Russian"
!insertmacro MUI_LANGUAGE "English"

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "Deck Keyboard requires Windows x64."
    Abort
  ${EndIf}
  SetShellVarContext current
FunctionEnd

Section "Deck Keyboard (required)"
  SectionIn RO
  SetOutPath "$INSTDIR"
  SetOverwrite try
  ClearErrors
  File "dist\win-x64\DeckKeyboard.exe"
  IfErrors 0 +3
    MessageBox MB_ICONSTOP "Close Deck Keyboard before updating it."
    Abort
  File "src\DeckKeyboard\DeckKeyboard.ico"
  File "THIRD-PARTY-NOTICES.md"
  File "LICENSE"
  SetOutPath "$INSTDIR\licenses"
  File "licenses\*.txt"
  File "licenses\microsoft.windowsdesktop.app.runtime.win-x64-LICENSE"
  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateDirectory "$SMPROGRAMS\Deck Keyboard"
  CreateShortcut "$SMPROGRAMS\Deck Keyboard\Deck Keyboard.lnk" "$INSTDIR\DeckKeyboard.exe" "--show" "$INSTDIR\DeckKeyboard.exe" 0
  CreateShortcut "$SMPROGRAMS\Deck Keyboard\Uninstall.lnk" "$INSTDIR\Uninstall.exe"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DeckKeyboard" "DisplayName" "Deck Keyboard"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DeckKeyboard" "DisplayVersion" "3.1.0-beta"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DeckKeyboard" "DisplayIcon" "$INSTDIR\DeckKeyboard.exe"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DeckKeyboard" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DeckKeyboard" "NoModify" 1
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DeckKeyboard" "NoRepair" 1
SectionEnd

Section /o "Start Deck Keyboard at sign-in"
  CreateShortcut "$SMSTARTUP\Deck Keyboard.lnk" "$INSTDIR\DeckKeyboard.exe" "--startup" "$INSTDIR\DeckKeyboard.exe" 0
SectionEnd

Section "Uninstall"
  SetShellVarContext current
  ClearErrors
  Delete "$INSTDIR\DeckKeyboard.ico"
  ExecWait '"$INSTDIR\DeckKeyboard.exe" --remove-own-startup'
  Delete "$INSTDIR\DeckKeyboard.exe"
  IfErrors 0 +3
    MessageBox MB_ICONSTOP "Exit Deck Keyboard from the tray, then run Uninstall again."
    Abort
  Delete "$INSTDIR\THIRD-PARTY-NOTICES.md"
  Delete "$INSTDIR\LICENSE"
  Delete "$SMPROGRAMS\Deck Keyboard\Deck Keyboard.lnk"
  Delete "$SMPROGRAMS\Deck Keyboard\Uninstall.lnk"
  RMDir "$SMPROGRAMS\Deck Keyboard"
  DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DeckKeyboard"
  Delete "$INSTDIR\licenses\microsoft.netcore.app.runtime.win-x64-LICENSE.TXT"
  Delete "$INSTDIR\licenses\microsoft.netcore.app.runtime.win-x64-THIRD-PARTY-NOTICES.TXT"
  Delete "$INSTDIR\licenses\microsoft.windowsdesktop.app.runtime.win-x64-LICENSE"
  Delete "$INSTDIR\licenses\NSIS-COPYING.txt"
  RMDir "$INSTDIR\licenses"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
SectionEnd
