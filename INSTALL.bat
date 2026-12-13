@echo off
REM =====================================================================
REM  ADALYA 2 — installation independante (projet seul)
REM  Double-cliquez ce fichier. Rien a voir avec une autre caisse.
REM =====================================================================
setlocal EnableExtensions
cd /d "%~dp0"

echo.
echo ============================================================
echo   ADALYA 2 — Installation
echo   Dossier : C:\Adalya2
echo ============================================================
echo.
pause

set "DEST=C:\Adalya2"

if not exist "%DEST%" mkdir "%DEST%"
if errorlevel 1 (
  echo [ERREUR] Impossible de creer %DEST% — cliquez droit ^> Executer en tant qu'administrateur.
  pause
  exit /b 1
)

if not exist "%~dp0Program.cs" (
  echo [ERREUR] Program.cs introuvable.
  echo Ouvrez le dossier extrait du ZIP ^(qacher-main^) puis lancez INSTALL.bat dedans.
  pause
  exit /b 1
)

echo Copie des fichiers...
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
  echo [ERREUR] Compilateur C# introuvable.
  echo Activez .NET Framework 3.5 ou 4.x dans Windows.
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
  echo [ERREUR] Compilation echouee. Lisez les messages ci-dessus.
  popd
  pause
  exit /b 1
)
popd

if not exist "%DEST%\Adalya2.exe" (
  echo [ERREUR] Adalya2.exe n'a pas ete cree.
  pause
  exit /b 1
)

set "SCRIPT=%TEMP%\adalya2_raccourci.vbs"
> "%SCRIPT%" echo Set oWS = WScript.CreateObject("WScript.Shell")
>> "%SCRIPT%" echo sLink = oWS.SpecialFolders("Desktop") ^& "\Adalya 2.lnk"
>> "%SCRIPT%" echo Set oLink = oWS.CreateShortcut(sLink)
>> "%SCRIPT%" echo oLink.TargetPath = "%DEST%\Adalya2.exe"
>> "%SCRIPT%" echo oLink.WorkingDirectory = "%DEST%"
>> "%SCRIPT%" echo oLink.IconLocation = "%DEST%\Adalya2.exe, 0"
>> "%SCRIPT%" echo oLink.Description = "Adalya 2"
>> "%SCRIPT%" echo oLink.Save
cscript //nologo "%SCRIPT%"
del "%SCRIPT%" >nul 2>nul

echo.
echo ============================================================
echo   OK
echo   Programme : %DEST%\Adalya2.exe
echo   Raccourci : Bureau \ Adalya 2
echo ============================================================
echo.
echo Ouvrez "Adalya 2" depuis le Bureau.
echo.
pause
start "" "%DEST%\Adalya2.exe"
