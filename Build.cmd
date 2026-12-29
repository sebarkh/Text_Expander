@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "SIGN=E:\SebarkhCert\Sign.ps1"
if not exist bin mkdir bin
"%CSC%" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:Text_Expander.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:bin\Text_Expander.exe src\TextExpander.cs
if errorlevel 1 (echo BLAD KOMPILACJI & exit /b 1)
if exist "%SIGN%" powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%SIGN%" "%~dp0bin\Text_Expander.exe"
echo GOTOWE: bin\Text_Expander.exe
