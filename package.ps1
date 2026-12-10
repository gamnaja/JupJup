# Builds JupJup.exe and writes the release zip and its SHA-256 next to it in out\.
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$out = Join-Path $root 'out'
& (Join-Path $root 'build.ps1')
$exe = Join-Path $out 'JupJup.exe'
$version = (Get-Item $exe).VersionInfo.ProductVersion -replace '\.0$', ''
$name = "JupJup-$version-win-x64.zip"
$zip = Join-Path $out $name
$stage = Join-Path $out 'package'
if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }
New-Item -ItemType Directory $stage | Out-Null
Copy-Item $exe, (Join-Path $root 'LICENSE'), (Join-Path $root 'README.md'), (Join-Path $root 'README.ko.md') $stage
if (Test-Path $zip) { Remove-Item -Force $zip }
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip
Remove-Item -Recurse -Force $stage
$hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
$sums = Join-Path $out 'SHA256SUMS.txt'
[IO.File]::WriteAllText($sums, "$hash  $name`n", (New-Object Text.UTF8Encoding($false)))
Write-Host "Packaged $zip"
Write-Host "SHA-256 $hash"
