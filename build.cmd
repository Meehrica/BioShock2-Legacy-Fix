@echo off
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /codepage:65001 /out:BioShock2-Legacy-Fix.exe /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /resource:checks.txt,checks Patch.cs Window.cs Scenes.cs
