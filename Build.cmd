@echo off
setlocal
cd /d "%~dp0"
set "fw=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
"%fw%\csc.exe" /nologo /target:winexe /platform:x86 /optimize+ /codepage:65001 /lib:"%fw%\WPF" /r:WindowsBase.dll,PresentationCore.dll,PresentationFramework.dll,System.Xaml.dll /resource:Player.xaml /win32icon:LecturePlayer.ico /out:LecturePlayer.exe Midad.cs Playback.cs Recording.cs Features.cs Export.cs Theme.cs
exit /b %errorlevel%

