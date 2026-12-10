# Builds JupJup.exe and writes the release files to out\release: JupJup.exe and SHA256SUMS.txt.
# The exe keeps the same name in every release, so .../releases/latest/download/JupJup.exe always works.
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$out = Join-Path $root 'out'
& (Join-Path $root 'build.ps1')
$release = Join-Path $out 'release'
if (Test-Path $release) { Remove-Item -Recurse -Force $release }
New-Item -ItemType Directory $release | Out-Null
$exe = Join-Path $release 'JupJup.exe'
Copy-Item (Join-Path $out 'JupJup.exe') $exe
$version = (Get-Item $exe).VersionInfo.ProductVersion
$hash = (Get-FileHash $exe -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $release 'SHA256SUMS.txt'), "$hash  JupJup.exe`n", (New-Object Text.UTF8Encoding($false)))
Write-Host "Packaged $exe ($version)"
Write-Host "SHA-256 $hash"
