@echo off
rem Windows ile gelen .NET Framework derleyicisini kullanir, baska kurulum gerekmez.
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /codepage:65001 /optimize+ /target:winexe /platform:anycpu /win32manifest:uygulama.manifest /out:..\GraveyardKeeperTurkce.exe /resource:..\ceviri.txt,ceviri.txt /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll Yama.cs Kurulum.cs Program.cs
if errorlevel 1 (echo Derleme basarisiz.) else (echo Tamam: GraveyardKeeperTurkce.exe)
pause
