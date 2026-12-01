$dir = Join-Path $env:LOCALAPPDATA 'TaskbarMeter'
Get-Process TaskbarMeter -ErrorAction SilentlyContinue | Stop-Process -Force -PassThru | Wait-Process
Remove-Item (Join-Path ([Environment]::GetFolderPath('Startup')) 'TaskbarMeter.lnk') -ErrorAction SilentlyContinue
foreach ($attempt in 1..20) {
    Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
    if (-not (Test-Path $dir)) { break }
    Start-Sleep -Milliseconds 250
}
if (Test-Path $dir) { Write-Warning "Could not delete $dir. Delete it by hand." } else { Write-Host 'TaskbarMeter removed.' }
