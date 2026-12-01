$ErrorActionPreference = 'Stop'
$source = 'https://raw.githubusercontent.com/oleg-kuibar/taskbar-meter/main'
$dir = Join-Path $env:LOCALAPPDATA 'TaskbarMeter'
$exe = Join-Path $dir 'TaskbarMeter.exe'

Get-Process TaskbarMeter -ErrorAction SilentlyContinue | Stop-Process -Force -PassThru | Wait-Process
foreach ($attempt in 1..20) {
    Remove-Item $exe -Force -ErrorAction SilentlyContinue
    if (-not (Test-Path $exe)) { break }
    Start-Sleep -Milliseconds 250
}
New-Item -ItemType Directory -Force $dir | Out-Null
foreach ($file in 'TaskbarMeter.cs', 'build.cmd') {
    Invoke-WebRequest "$source/$file" -OutFile (Join-Path $dir $file) -UseBasicParsing
}
cmd /c (Join-Path $dir 'build.cmd')
if ($LASTEXITCODE -ne 0) { throw 'Build failed. See the compiler output above.' }

$shortcut = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path ([Environment]::GetFolderPath('Startup')) 'TaskbarMeter.lnk'))
$shortcut.TargetPath = $exe
$shortcut.Save()

Start-Process $exe
Write-Host "TaskbarMeter is running from $dir and will start with Windows."
