[CmdletBinding()]
param(
    [string]$GamePath = 'D:\Games\Client.1.3.5.1.48982'
)

$ErrorActionPreference = 'Stop'
$dll = & (Join-Path $PSScriptRoot 'build.ps1') -GamePath $GamePath
$version = [Reflection.AssemblyName]::GetAssemblyName($dll.FullName).Version.ToString(3)
$dist = Join-Path $PSScriptRoot 'artifacts\dist'
$null = New-Item -ItemType Directory -Path $dist -Force
$zipPath = Join-Path $dist "PinnedSecureContainer-$version-SPT5.0.0.zip"
$tempPath = Join-Path $dist ([IO.Path]::GetRandomFileName())
try {
    $archive = [IO.Compression.ZipFile]::Open($tempPath, 'Create')
    try {
        $null = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
            $archive, $dll.FullName, 'BepInEx/plugins/PinnedSecureContainer.dll')
    } finally {
        $archive.Dispose()
    }
    [IO.File]::Move($tempPath, $zipPath, $true)
} finally {
    [IO.File]::Delete($tempPath)
}
Get-Item -LiteralPath $zipPath
