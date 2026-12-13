@echo off
REM =====================================================================
REM  Installe ADALYA 2 a cote de l'ancienne version.
REM  - N'efface RIEN dans C:\Adalya (ou autre dossier de l'ancien exe)
REM  - Cree C:\Adalya2\ avec Adalya2.exe + ses propres donnees
REM  - Raccourci Bureau : "Adalya 2"
REM  A lancer sur le PC caisse apres avoir copie ce dossier projet.
REM =====================================================================
setlocal EnableExtensions
cd /d "%~dp0"

set "DEST=C:\Adalya2"
echo.
echo ============================================================
echo   Installation Adalya 2  (sans toucher l'ancien)
echo   Destination : %DEST%
echo ============================================================
echo.

if not exist "%DEST%" mkdir "%DEST%"
if errorlevel 1 (
  echo [ERREUR] Impossible de creer %DEST% — essayez en Administrateur.
  pause
  exit /b 1
)

REM Copier les sources + icone (pas l'ancien Adalya.exe du depot)
copy /y "%~dp0Program.cs" "%DEST%\" >nul
copy /y "%~dp0MiniJson.cs" "%DEST%\" >nul
copy /y "%~dp0Models.cs" "%DEST%\" >nul
copy /y "%~dp0Ui.cs" "%DEST%\" >nul
copy /y "%~dp0Printing.cs" "%DEST%\" >nul
copy /y "%~dp0LoginForm.cs" "%DEST%\" >nul
copy /y "%~dp0MainForm.cs" "%DEST%\" >nul
copy /y "%~dp0PageOrder.cs" "%DEST%\" >nul
copy /y "%~dp0PageReports.cs" "%DEST%\" >nul
copy /y "%~dp0PageAdmin.cs" "%DEST%\" >nul
copy /y "%~dp0EmailReports.cs" "%DEST%\" >nul
copy /y "%~dp0icon.ico" "%DEST%\" >nul
copy /y "%~dp0Adalya.exe.config" "%DEST%\Adalya2.exe.config" >nul 2>nul

set "CSC="
if exist "%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not defined CSC if exist "%WINDIR%\Microsoft.NET\Framework\v3.5\csc.exe" set "CSC=%WINDIR%\Microsoft.NET\Framework\v3.5\csc.exe"

if not defined CSC (
  echo [ERREUR] Compilateur C# introuvable (.NET Framework).
  pause
  exit /b 1
)

echo Compilation de Adalya2.exe ...
pushd "%DEST%"
"%CSC%" /nologo /t:winexe /out:Adalya2.exe /win32icon:icon.ico /codepage:65001 ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll ^
  /r:System.Windows.Forms.dll /r:System.Xml.dll ^
  Program.cs MiniJson.cs Models.cs Ui.cs Printing.cs EmailReports.cs LoginForm.cs MainForm.cs PageOrder.cs PageReports.cs PageAdmin.cs
if errorlevel 1 (
  echo [ERREUR] Compilation echouee.
  popd
  pause
  exit /b 1
)
popd

REM Raccourci Bureau "Adalya 2"
set "SCRIPT=%TEMP%\adalya2_raccourci.vbs"
> "%SCRIPT%" echo Set oWS = WScript.CreateObject("WScript.Shell")
>> "%SCRIPT%" echo sLink = oWS.SpecialFolders("Desktop") ^& "\Adalya 2.lnk"
>> "%SCRIPT%" echo Set oLink = oWS.CreateShortcut(sLink)
>> "%SCRIPT%" echo oLink.TargetPath = "%DEST%\Adalya2.exe"
>> "%SCRIPT%" echo oLink.WorkingDirectory = "%DEST%"
>> "%SCRIPT%" echo oLink.IconLocation = "%DEST%\Adalya2.exe, 0"
>> "%SCRIPT%" echo oLink.Description = "Adalya 2 - Nouvelle caisse"
>> "%SCRIPT%" echo oLink.Save
cscript //nologo "%SCRIPT%"
del "%SCRIPT%" >nul 2>nul

echo.
echo ============================================================
echo   OK — Ancienne version : inchangee
echo   Nouvelle version     : %DEST%\Adalya2.exe
echo   Donnees separees     : %DEST%\data\
echo   Raccourci Bureau     : Adalya 2
echo ============================================================
echo.
echo Vous pouvez lancer les DEUX applications sur le meme PC.
echo.
pause
