@echo off
REM =====================================================================
REM  ADALYA NATIF - Construction de l'application Windows (C# WinForms)
REM  AUCUNE installation requise : utilise le compilateur C# livre AVEC
REM  Windows (.NET Framework). Fonctionne sur Windows 7/8/10/11,
REM  y compris directement sur le vieux PC de la caisse.
REM =====================================================================
setlocal
cd /d "%~dp0"
echo.
echo ============================================================
echo   ADALYA NATIF - Construction
echo ============================================================
echo.

set "CSC="
if exist "%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not defined CSC if exist "%WINDIR%\Microsoft.NET\Framework\v3.5\csc.exe" set "CSC=%WINDIR%\Microsoft.NET\Framework\v3.5\csc.exe"

if not defined CSC (
  echo [ERREUR] Compilateur C# introuvable.
  echo Sur Windows 7 : activez ".NET Framework 3.5" dans
  echo "Panneau de configuration > Programmes > Activer des fonctionnalites Windows"
  echo ou installez .NET Framework 4.0.
  pause
  exit /b 1
)

echo Compilateur : %CSC%
echo.

"%CSC%" /nologo /t:winexe /out:Adalya.exe /win32icon:icon.ico /codepage:65001 ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll ^
  /r:System.Windows.Forms.dll /r:System.Xml.dll ^
  Program.cs MiniJson.cs Models.cs Ui.cs Printing.cs EmailReports.cs LoginForm.cs MainForm.cs PageOrder.cs PageReports.cs PageAdmin.cs

if errorlevel 1 (
  echo.
  echo [ERREUR] La compilation a echoue. Photographiez les messages
  echo ci-dessus et envoyez-les pour correction.
  pause
  exit /b 1
)

echo.
echo ============================================================
echo   TERMINE !  ->  Adalya.exe est pret dans ce dossier.
echo   Double-cliquez dessus pour lancer la caisse.
echo   (Les donnees seront enregistrees dans le sous-dossier "data")
echo ============================================================
echo.
pause
