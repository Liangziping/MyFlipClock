# FlipClock (WPF) 构建脚本：src\*.cs → FlipClock.exe + FlipClock.scr
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src  = Join-Path $root 'src'
$tmp  = Join-Path $root '.tmp'
New-Item -ItemType Directory -Force -Path $tmp | Out-Null

$env:TMP  = $tmp
$env:TEMP = $tmp

$fw  = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fw 'csc.exe'
if (-not (Test-Path $csc)) { throw "找不到 csc.exe: $csc" }

$out = Join-Path $root 'FlipClock.exe'
$files = @(Get-ChildItem -Path (Join-Path $src '*.cs') | ForEach-Object { $_.FullName })

$cscArgs = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/platform:anycpu',
    ('/r:' + (Join-Path $fw 'System.dll')),
    ('/r:' + (Join-Path $fw 'System.Core.dll')),
    ('/r:' + (Join-Path $fw 'System.Drawing.dll')),
    ('/r:' + (Join-Path $fw 'System.Windows.Forms.dll')),
    ('/r:' + (Join-Path $fw 'System.Xaml.dll')),
    ('/r:' + (Join-Path $fw 'WPF\PresentationCore.dll')),
    ('/r:' + (Join-Path $fw 'WPF\PresentationFramework.dll')),
    ('/r:' + (Join-Path $fw 'WPF\WindowsBase.dll')),
    ('/win32icon:' + (Join-Path $root 'app.ico')),
    ('/win32manifest:' + (Join-Path $root 'app.manifest')),
    ('/out:' + $out)
) + $files

Write-Host "编译 -> $out"
$lines = & $csc $cscArgs 2>&1
if ($LASTEXITCODE -ne 0) {
    $lines | ForEach-Object { Write-Host $_ }
    throw "编译失败（exit $LASTEXITCODE）"
}
$lines | ForEach-Object { Write-Host $_ }

Copy-Item -Force $out (Join-Path $root 'FlipClock.scr')
$exe = Get-Item $out
$scr = Get-Item (Join-Path $root 'FlipClock.scr')
Write-Host ("完成: FlipClock.exe {0:N0} 字节 / FlipClock.scr {1:N0} 字节" -f $exe.Length, $scr.Length)
