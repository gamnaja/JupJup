$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$out = Join-Path $root 'out'
New-Item -ItemType Directory -Force $out | Out-Null
$fw = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs = @('System.Xaml','System.Web.Extensions','System.Windows.Forms','Microsoft.CSharp') | ForEach-Object { '/r:' + (Join-Path $fw ($_ + '.dll')) }
$refs += @('WindowsBase','PresentationCore','PresentationFramework') | ForEach-Object { '/r:' + (Join-Path $fw ('WPF\' + $_ + '.dll')) }
$src = @(Get-ChildItem (Join-Path $root 'src') -Filter *.cs | ForEach-Object FullName)
$src += @(Get-ChildItem (Join-Path $root 'ui') -Filter *.cs -ErrorAction SilentlyContinue | ForEach-Object FullName)
$res = @()
$main = Join-Path $root 'ui\MainWindow.xaml'; if (Test-Path $main) { $res += '/resource:' + $main + ',ui.xaml' }
$cookie = Join-Path $root 'ui\CookieDialog.xaml'; if (Test-Path $cookie) { $res += '/resource:' + $cookie + ',cookie.xaml' }
$exe = Join-Path $out 'JupJup.exe'
& (Join-Path $fw 'csc.exe') /nologo /optimize+ /codepage:65001 /platform:x64 /target:winexe $refs $res ('/out:' + $exe) ('/win32manifest:' + (Join-Path $root 'app.manifest')) ('/win32icon:' + (Join-Path $root 'app.ico')) $src
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
Write-Host "Built $exe"
