param([string]$Filter = '', [switch]$Online)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$out = Join-Path $root 'out'
New-Item -ItemType Directory -Force $out | Out-Null
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs = @('System.Xaml','System.Web.Extensions','System.Windows.Forms','Microsoft.CSharp') | ForEach-Object { '/r:' + (Join-Path $fw ($_ + '.dll')) }
$refs += @('WindowsBase','PresentationCore','PresentationFramework') | ForEach-Object { '/r:' + (Join-Path $fw ('WPF\' + $_ + '.dll')) }
$src = @(Get-ChildItem (Join-Path $root 'src') -Filter *.cs -ErrorAction SilentlyContinue | Where-Object { $_.Name -ne 'Program.cs' } | ForEach-Object FullName)
$tests = @(Get-ChildItem (Join-Path $root 'tests') -Filter *.cs | ForEach-Object FullName)
$exe = Join-Path $out 'JupJup.Tests.exe'
& (Join-Path $fw 'csc.exe') /nologo /codepage:65001 /platform:x64 /target:exe /debug:pdbonly $refs ('/out:' + $exe) $src $tests
if ($LASTEXITCODE -ne 0) { Write-Host 'BUILD FAILED'; exit 100 }
if ($Online) { $env:JUPJUP_ONLINE = '1' } else { Remove-Item Env:JUPJUP_ONLINE -ErrorAction SilentlyContinue }
Push-Location $root
try { & $exe $Filter; exit $LASTEXITCODE } finally { Pop-Location }
