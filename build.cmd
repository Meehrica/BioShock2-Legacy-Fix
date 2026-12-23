@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /codepage:65001 /out:Launcher.exe /platform:x64 /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /resource:checks.txt,checks Patch.cs Window.cs Scenes.cs

if errorlevel 1 exit /b 1
python pack.py
