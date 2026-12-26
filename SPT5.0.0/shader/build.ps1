[CmdletBinding()]
param(
    [string]$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.5.7f1\Editor\Unity.exe'
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '..\artifacts\ShaderProject'
$assets = Join-Path $project 'Assets'
$editor = Join-Path $assets 'Editor'
$packages = Join-Path $project 'Packages'
$null = New-Item -ItemType Directory -Force -Path $editor,$packages,(Join-Path $project 'ProjectSettings')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Backdrop.shader') -Destination $assets -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'BuildBackdrop.cs') -Destination $editor -Force
'{"dependencies":{"com.unity.ugui":"2.5.0"}}' | Set-Content -LiteralPath (Join-Path $packages 'manifest.json') -Encoding utf8
$log = Join-Path $project 'build.log'
& $Unity -batchmode -quit -nographics -projectPath $project -executeMethod BuildBackdrop.Build -logFile $log | Out-Host
if ($LASTEXITCODE -ne 0) { throw "Unity build failed. See $log" }
Copy-Item -LiteralPath (Join-Path $project 'Bundles\psc-backdrop') -Destination (Join-Path $PSScriptRoot 'psc-backdrop.bundle') -Force
