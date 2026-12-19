@echo off
rem DimTray v4 build script
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" goto nocsc
cd /d "%~dp0"
"%CSC%" /nologo /codepage:65001 /target:winexe /out:DimTray.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll DimTray_v4.cs
if errorlevel 1 goto fail
echo Done: DimTray.exe
pause
exit /b 0
:nocsc
echo csc.exe not found
pause
exit /b 1
:fail
echo Build failed
pause
exit /b 1
