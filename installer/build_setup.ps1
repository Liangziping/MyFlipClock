# Build FlipClock setup exe.
# Prereq: build.ps1 has produced FlipClock.exe / FlipClock.scr in the repo root.
$ErrorActionPreference = 'Stop'

$instDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repo = Split-Path -Parent $instDir
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fw 'csc.exe'
$build = Join-Path $instDir '.build'
New-Item -ItemType Directory -Force -Path $build | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $repo 'dist') | Out-Null
$env:TMP = $build
$env:TEMP = $build

$refs = @(
    ('/r:' + (Join-Path $fw 'System.dll')),
    ('/r:' + (Join-Path $fw 'System.Core.dll')),
    ('/r:' + (Join-Path $fw 'System.Drawing.dll')),
    ('/r:' + (Join-Path $fw 'System.Windows.Forms.dll')),
    ('/r:' + (Join-Path $fw 'System.Xaml.dll')),
    ('/r:' + (Join-Path $fw 'WPF\PresentationCore.dll')),
    ('/r:' + (Join-Path $fw 'WPF\PresentationFramework.dll')),
    ('/r:' + (Join-Path $fw 'WPF\WindowsBase.dll'))
)

# 1) uninstaller
$uninstOut = Join-Path $build 'uninstaller.exe'
$ua = @('/nologo', '/target:winexe', '/optimize+', ('/win32icon:' + (Join-Path $repo 'app.ico')), ('/out:' + $uninstOut)) + $refs + @((Join-Path $instDir 'Uninstaller.cs'))
$out = & $csc $ua 2>&1
if ($LASTEXITCODE -ne 0) { $out | ForEach-Object { Write-Host $_ }; throw "uninstaller compile failed" }
Write-Host "uninstaller.exe OK"

# 2) installer (embeds payload)
$setupOut = Join-Path $repo 'dist\FlipClock-Setup-1.0.4.exe'
$ia = @('/nologo', '/target:winexe', '/optimize+', ('/win32icon:' + (Join-Path $repo 'app.ico')), ('/out:' + $setupOut)) + $refs + @(
    ('/resource:' + (Join-Path $repo 'FlipClock.exe') + ',FlipClock.exe'),
    ('/resource:' + (Join-Path $repo 'FlipClock.scr') + ',FlipClock.scr'),
    ('/resource:' + (Join-Path $repo 'README.md') + ',README.md'),
    ('/resource:' + $uninstOut + ',uninstaller.exe'),
    (Join-Path $instDir 'Installer.cs'),
    (Join-Path $repo 'src\Squircle.cs'),
    (Join-Path $repo 'src\Theme.cs'),
    (Join-Path $repo 'src\Native.cs'),
    (Join-Path $repo 'src\UiControls.cs'),
    (Join-Path $repo 'src\Dialogs.cs'),
    (Join-Path $repo 'src\AppSettings.cs')
)
$out2 = & $csc $ia 2>&1
if ($LASTEXITCODE -ne 0) { $out2 | ForEach-Object { Write-Host $_ }; throw "installer compile failed" }
Write-Host "setup OK: $setupOut"
Write-Host ("size: {0:N0} bytes" -f (Get-Item $setupOut).Length)
