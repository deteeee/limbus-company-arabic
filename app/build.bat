@echo off
rem Builds LimbusArabic.exe with the C# compiler that is part of Windows.
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize /target:winexe /codepage:65001 /win32icon:icon.ico /resource:logo.png /resource:back.png /out:LimbusArabic.exe /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:Microsoft.CSharp.dll LimbusArabic.cs Repo.cs
