; Ascandir Xeneon Toolsuite – Installer (NSIS, ohne Adminrechte)
; Still: Setup.exe /S        Still + danach starten: Setup.exe /S /RESTART
Unicode true
ManifestDPIAware true
RequestExecutionLevel user
SetCompressor /SOLID lzma

!ifndef VERSION
  !define VERSION "1.0.0"
!endif
!ifndef OUTDIR
  !define OUTDIR "..\dist"
!endif
!define APPNAME "Ascandir Xeneon Toolsuite"
!define EXE "AscandirXeneonToolsuite.exe"
!define UNINSTKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\AscandirXeneonToolsuite"

Name "${APPNAME}"
OutFile "${OUTDIR}\AscandirXeneonToolsuite-Setup.exe"
InstallDir "$LOCALAPPDATA\Programs\${APPNAME}"
InstallDirRegKey HKCU "Software\Ascandir\XeneonToolsuite" "InstallDir"
BrandingText "${APPNAME} ${VERSION}"
VIProductVersion "${VERSION}.0"
VIAddVersionKey "ProductName" "${APPNAME}"
VIAddVersionKey "FileDescription" "Installer für ${APPNAME}"
VIAddVersionKey "FileVersion" "${VERSION}"
VIAddVersionKey "CompanyName" "Ascandir"
VIAddVersionKey "LegalCopyright" "Ascandir"

!include "MUI2.nsh"
!include "FileFunc.nsh"

!define MUI_ICON "app.ico"
!define MUI_UNICON "app.ico"
!define MUI_WELCOMEPAGE_TITLE "Ascandir Xeneon Toolsuite"
!define MUI_WELCOMEPAGE_TEXT "Die Toolsuite bündelt alle Ascandir-Tools für deine Corsair Xeneon Edge in einer App mit einem einzigen Symbol im Infobereich.$\r$\n$\r$\nModule wie die WoW-Forever-Widgets oder den Edge Switcher installierst und aktualisierst du danach direkt in der Toolsuite.$\r$\n$\r$\nAdminrechte sind nicht nötig."
!define MUI_DIRECTORYPAGE_TEXT_TOP "Wähle den Ordner für die Toolsuite. Hier landet ALLES: die Toolsuite, alle Module, ihre Einstellungen und Zwischenspeicher (z. B. die WoW-Karten). Auf Laufwerk C: wird nichts weiter abgelegt.$\r$\n$\r$\nTipp: Einen Ordner auf einem anderen Laufwerk wählen, z. B. D:\Ascandir\Xeneon Toolsuite. Nicht unter C:\Program Files – dort darf die Toolsuite ohne Adminrechte nichts speichern."
!define MUI_FINISHPAGE_RUN "$INSTDIR\${EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "Toolsuite jetzt starten"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "German"

Section "Toolsuite"
  nsExec::Exec 'taskkill /IM ${EXE} /F'
  Sleep 500
  SetOutPath "$INSTDIR"
  File "..\build\${EXE}"
  File "..\build\${EXE}.config"
  File "app.ico"
  WriteUninstaller "$INSTDIR\uninstall.exe"
  CreateShortcut "$SMPROGRAMS\${APPNAME}.lnk" "$INSTDIR\${EXE}" "" "$INSTDIR\app.ico"
  WriteRegStr HKCU "Software\Ascandir\XeneonToolsuite" "InstallDir" "$INSTDIR"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${APPNAME}" '"$INSTDIR\${EXE}" --tray'
  WriteRegStr HKCU "${UNINSTKEY}" "DisplayName" "${APPNAME}"
  WriteRegStr HKCU "${UNINSTKEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINSTKEY}" "Publisher" "Ascandir"
  WriteRegStr HKCU "${UNINSTKEY}" "DisplayIcon" "$INSTDIR\app.ico"
  WriteRegStr HKCU "${UNINSTKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTKEY}" "UninstallString" '"$INSTDIR\uninstall.exe"'
  WriteRegStr HKCU "${UNINSTKEY}" "URLInfoAbout" "https://github.com/Ascandir/Ascandir---Xeneon-Toolsuite"
  WriteRegDWORD HKCU "${UNINSTKEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTKEY}" "NoRepair" 1
SectionEnd

Function .onInstSuccess
  IfSilent 0 done
    ${GetParameters} $0
    ClearErrors
    ${GetOptions} $0 "/RESTART" $1
    IfErrors done
      Exec '"$INSTDIR\${EXE}" --tray'
  done:
FunctionEnd

Section "Uninstall"
  nsExec::Exec 'taskkill /IM ${EXE} /F'
  Sleep 500
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "${APPNAME}"
  DeleteRegKey HKCU "${UNINSTKEY}"
  DeleteRegKey HKCU "Software\Ascandir\XeneonToolsuite"
  Delete "$SMPROGRAMS\${APPNAME}.lnk"
  Delete "$INSTDIR\${EXE}"
  Delete "$INSTDIR\${EXE}.config"
  Delete "$INSTDIR\app.ico"
  Delete "$INSTDIR\uninstall.exe"
  MessageBox MB_YESNO "Installierte Module und alle ihre Daten (Einstellungen, WoW-Karten, Zwischenspeicher) ebenfalls löschen?" /SD IDNO IDNO keep
    RMDir /r "$INSTDIR\modules"
    RMDir /r "$INSTDIR\data"
    RMDir /r "$INSTDIR\downloads"
    Delete "$INSTDIR\toolsuite.json"
    Delete "$INSTDIR\protokoll.txt"
    Delete "$INSTDIR\protokoll.txt.alt"
    RMDir /r "$LOCALAPPDATA\${APPNAME}"
  keep:
  RMDir "$INSTDIR"
SectionEnd
