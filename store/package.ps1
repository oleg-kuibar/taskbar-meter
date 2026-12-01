param(
    [string]$Name = 'TaskbarMeter.Dev',
    [string]$Publisher = 'CN=TaskbarMeterDev',
    [string]$PublisherDisplayName = 'oleg-kuibar',
    [version]$Version = '1.0.0.0'
)
$ErrorActionPreference = 'Stop'
if ($Version.Revision -ne 0) { throw 'The Store requires the last part of the version to be 0, for example 1.2.0.0.' }

$repo = Split-Path $PSScriptRoot
$out = Join-Path $PSScriptRoot 'out'
$layout = Join-Path $out 'layout'
$assets = Join-Path $layout 'Assets'
$buildTools = '10.0.28000.2957'
$tools = Join-Path $out "buildtools-$buildTools"
$bin = Join-Path $tools 'bin\10.0.28000.0\x64'

if (-not (Test-Path (Join-Path $bin 'makeappx.exe'))) {
    New-Item -ItemType Directory -Force $tools | Out-Null
    $zip = Join-Path $out 'buildtools.zip'
    Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/microsoft.windows.sdk.buildtools/$buildTools/microsoft.windows.sdk.buildtools.$buildTools.nupkg" -OutFile $zip -UseBasicParsing
    Expand-Archive $zip $tools -Force
    Remove-Item $zip
}

cmd /c (Join-Path $repo 'build.cmd')
if ($LASTEXITCODE -ne 0) { throw 'Build failed. See the compiler output above.' }

Remove-Item $layout -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $assets | Out-Null
Copy-Item (Join-Path $repo 'TaskbarMeter.exe') $layout
Copy-Item (Join-Path $repo 'LICENSE') $layout

$manifest = [xml](Get-Content -Raw (Join-Path $PSScriptRoot 'AppxManifest.xml'))
$manifest.Package.Identity.Name = $Name
$manifest.Package.Identity.Publisher = $Publisher
$manifest.Package.Identity.Version = $Version.ToString()
$manifest.Package.Properties.PublisherDisplayName = $PublisherDisplayName
$manifest.Save((Join-Path $layout 'AppxManifest.xml'))

Add-Type -AssemblyName System.Drawing
function Save-Logo([string]$file, [int]$width, [int]$height, [double]$iconSize) {
    $bitmap = New-Object System.Drawing.Bitmap $width, $height
    $g = [System.Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)
    $thickness = $iconSize * 0.16
    $step = $iconSize * 0.3
    $left = ($width - $iconSize * 0.84) / 2 + $thickness / 2
    $length = $iconSize * 0.84 - $thickness
    $top = ($height - 2 * $step) / 2
    $bars = @(
        @{ Fill = 0.4; Color = [System.Drawing.Color]::FromArgb(96, 205, 255) },
        @{ Fill = 0.65; Color = [System.Drawing.Color]::FromArgb(255, 196, 0) },
        @{ Fill = 0.85; Color = [System.Drawing.Color]::FromArgb(255, 99, 99) }
    )
    for ($i = 0; $i -lt 3; $i++) {
        $y = [single]($top + $i * $step)
        foreach ($segment in @(@{ Color = [System.Drawing.Color]::FromArgb(90, 128, 128, 128); Fill = 1.0 }, $bars[$i])) {
            $pen = New-Object System.Drawing.Pen $segment.Color, ([single]$thickness)
            $pen.StartCap = 'Round'
            $pen.EndCap = 'Round'
            $g.DrawLine($pen, [single]$left, $y, [single]($left + $length * $segment.Fill), $y)
            $pen.Dispose()
        }
    }
    $g.Dispose()
    $bitmap.Save($file, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
}

foreach ($scale in 100, 200) {
    $f = $scale / 100
    Save-Logo "$assets\Square44x44Logo.scale-$scale.png" (44 * $f) (44 * $f) (44 * $f)
    Save-Logo "$assets\Square150x150Logo.scale-$scale.png" (150 * $f) (150 * $f) (75 * $f)
    Save-Logo "$assets\Wide310x150Logo.scale-$scale.png" (310 * $f) (150 * $f) (75 * $f)
    Save-Logo "$assets\StoreLogo.scale-$scale.png" (50 * $f) (50 * $f) (50 * $f)
}
foreach ($size in 16, 24, 32, 48, 256) {
    Save-Logo "$assets\Square44x44Logo.targetsize-$size.png" $size $size $size
    Save-Logo "$assets\Square44x44Logo.targetsize-${size}_altform-unplated.png" $size $size $size
}
Save-Logo "$out\StoreListingLogo-300x300.png" 300 300 300

$priConfig = Join-Path $out 'priconfig.xml'
& (Join-Path $bin 'makepri.exe') createconfig /cf $priConfig /dq en-US /pv 10.0.0 /o | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'makepri createconfig failed.' }
$config = [xml](Get-Content -Raw $priConfig)
$config.resources.RemoveChild($config.resources.packaging) | Out-Null
$config.Save($priConfig)
& (Join-Path $bin 'makepri.exe') new /pr $layout /cf $priConfig /mn (Join-Path $layout 'AppxManifest.xml') /of (Join-Path $layout 'resources.pri') /o
if ($LASTEXITCODE -ne 0) { throw 'makepri failed.' }

$msix = Join-Path $out "TaskbarMeter_${Version}_x64.msix"
& (Join-Path $bin 'makeappx.exe') pack /d $layout /p $msix /o
if ($LASTEXITCODE -ne 0) { throw 'makeappx failed.' }
Write-Host "Package: $msix"
