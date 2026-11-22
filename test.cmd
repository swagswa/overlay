@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist bin mkdir bin
"%CSC%" /nologo /target:exe /codepage:65001 /out:bin\tests.exe /main:GlassOverlay.Tests.SettingsRoundTrip ^
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
    /recurse:src\*.cs tests\*.cs
if errorlevel 1 exit /b 1
bin\tests.exe
