@echo off
REM =====================================================================
REM  ADALYA - Cree un raccourci sur le Bureau (avec l'icone Adalya)
REM  + option : demarrage automatique avec Windows.
REM  A lancer depuis le dossier de l'application (ex : C:\Adalya).
REM =====================================================================
setlocal
set "SCRIPT=%TEMP%\adalya_raccourci.vbs"

> "%SCRIPT%" echo Set oWS = WScript.CreateObject("WScript.Shell")
>> "%SCRIPT%" echo sLink = oWS.SpecialFolders("Desktop") ^& "\Adalya.lnk"
>> "%SCRIPT%" echo Set oLink = oWS.CreateShortcut(sLink)
>> "%SCRIPT%" echo oLink.TargetPath = "%~dp0Adalya.exe"
>> "%SCRIPT%" echo oLink.WorkingDirectory = "%~dp0"
>> "%SCRIPT%" echo oLink.IconLocation = "%~dp0Adalya.exe, 0"
>> "%SCRIPT%" echo oLink.Description = "Adalya - Systeme de Caisse"
>> "%SCRIPT%" echo oLink.Save
cscript //nologo "%SCRIPT%"
del "%SCRIPT%" >nul 2>nul
echo.
echo  [OK] Raccourci "Adalya" cree sur le Bureau.
echo.

set /p REP="Lancer Adalya automatiquement au demarrage de Windows ? (O/N) : "
if /i "%REP%"=="O" (
  copy /y "%USERPROFILE%\Desktop\Adalya.lnk" "%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\" >nul
  echo  [OK] Adalya se lancera a chaque demarrage du PC.
)
echo.
pause
