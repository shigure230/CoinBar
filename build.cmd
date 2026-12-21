@echo off
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize /codepage:65001 ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.Net.Http.dll ^
  /out:"%~dp0CoinBar.exe" "%~dp0CoinBar.cs" "%~dp0SettingsUI.cs" "%~dp0Strings.cs"
if %errorlevel%==0 echo Build OK: %~dp0CoinBar.exe
