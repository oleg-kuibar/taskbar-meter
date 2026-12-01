@echo off
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
"%FW%\csc.exe" /nologo /target:winexe /optimize /out:"%~dp0TaskbarMeter.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xaml.dll /r:"%FW%\WPF\PresentationCore.dll" /r:"%FW%\WPF\PresentationFramework.dll" /r:"%FW%\WPF\WindowsBase.dll" /r:"%FW%\WPF\UIAutomationClient.dll" /r:"%FW%\WPF\UIAutomationTypes.dll" "%~dp0TaskbarMeter.cs"
