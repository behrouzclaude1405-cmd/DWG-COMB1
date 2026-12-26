@echo off
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo .NET Framework 4 compiler not found.
  pause
  exit /b 1
)
if not exist "out" mkdir out
"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /out:out\COMB.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /win32icon:app.ico /resource:logo.png,logo.png /resource:combine.lsp,combine.lsp Program.cs
if errorlevel 1 (
  echo BUILD FAILED
  pause
  exit /b 1
)
echo OK: %CD%\out\COMB.exe
pause
