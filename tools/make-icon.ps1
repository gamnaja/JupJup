param([string]$PreviewDir)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$refs = @('WindowsBase','PresentationCore','PresentationFramework') | ForEach-Object { '/r:' + (Join-Path $fw ('WPF\' + $_ + '.dll')) }
$refs += '/r:' + (Join-Path $fw 'System.Xaml.dll')
$out = Join-Path $root 'out'
New-Item -ItemType Directory -Force $out | Out-Null
$exe = Join-Path $out 'MakeIcon.exe'
& (Join-Path $fw 'csc.exe') /nologo /codepage:65001 /platform:x64 /target:exe $refs ('/out:' + $exe) (Join-Path $PSScriptRoot 'MakeIcon.cs')
if ($LASTEXITCODE -ne 0) { exit 1 }
$args2 = @((Join-Path $root 'app.ico'))
if ($PreviewDir) { $args2 += $PreviewDir }
& $exe @args2
exit $LASTEXITCODE
