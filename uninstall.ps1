Get-Process TaskbarMeter -ErrorAction SilentlyContinue | Stop-Process -Force -PassThru | Wait-Process
Remove-Item (Join-Path ([Environment]::GetFolderPath('Startup')) 'TaskbarMeter.lnk') -ErrorAction SilentlyContinue
Remove-Item (Join-Path $env:LOCALAPPDATA 'TaskbarMeter') -Recurse -Force -ErrorAction SilentlyContinue
Write-Host 'TaskbarMeter removed.'
