@echo off
setlocal
pushd "%~dp0"
title Zajel build
echo ============================================
echo  Zajel - build script
echo ============================================
echo.

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" goto nocsc

echo Compiler: %CSC%
echo.

"%CSC%" /nologo /target:winexe /optimize+ /codepage:65001 /out:Zajel.exe ^
 /reference:System.dll ^
 /reference:System.Core.dll ^
 /reference:System.Drawing.dll ^
 /reference:System.Windows.Forms.dll ^
 /reference:System.Web.Extensions.dll ^
 Program.cs Text.cs RequestBuilder.cs CurlExecutor.cs Logger.cs CurlImporter.cs InputDialog.cs ^
 MainForm.cs MainForm.Actions.cs MainForm.Menu.cs

if errorlevel 1 goto failed

echo.
if not exist Zajel.exe goto failed
echo Build finished. Zajel.exe is next to this script.
echo Double-click Zajel.exe to start it.
echo.
pause
exit /b 0

:nocsc
echo ERROR: could not find csc.exe in
echo   %WINDIR%\Microsoft.NET\Framework64\v4.0.30319\
echo This file ships with Windows 10 and Windows 11. If it is missing,
echo the .NET Framework 4.x is not installed on this machine.
echo.
pause
exit /b 1

:failed
echo.
echo ERROR: the compiler reported errors above. Zajel.exe was not created.
echo.
pause
exit /b 1
