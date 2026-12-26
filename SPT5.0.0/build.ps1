[CmdletBinding()]
param(
    [string]$GamePath = 'D:\Games\Client.1.3.5.1.48982'
)

$ErrorActionPreference = 'Stop'
$game = (Resolve-Path -LiteralPath $GamePath).Path
$interop = Join-Path $game 'BepInEx\interop\Assembly-CSharp.dll'
if (!(Test-Path -LiteralPath $interop -PathType Leaf)) {
    throw "Missing $interop. Run the SPT 5.0.0 client once to generate the interop assemblies."
}

$project = Join-Path $PSScriptRoot 'PinnedSecureContainer.csproj'
$output = Join-Path $PSScriptRoot 'artifacts\bin'
& dotnet build $project -c Release -o $output "-p:GamePath=$game" --nologo | Out-Host
if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE." }
Get-Item -LiteralPath (Join-Path $output 'PinnedSecureContainer.dll')
