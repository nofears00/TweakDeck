#Requires -Version 7.0
param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot 'out'),
    [string]$IsccPath = 'ISCC.exe'
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../TweakDeck/TweakDeck.csproj'
$compiler = Get-Command $IsccPath -CommandType Application -ErrorAction Stop
$metadataJson = & dotnet msbuild $project '-getProperty:Version,AssemblyVersion'
if ($LASTEXITCODE -ne 0) { throw 'Could not read the project version.' }
$metadata = ($metadataJson -join [Environment]::NewLine | ConvertFrom-Json).Properties

$output = New-Item -ItemType Directory -Force -Path $OutputDirectory
$staging = New-Item -ItemType Directory -Force -Path (Join-Path $output.FullName 'staging')

& dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $staging.FullName
if ($LASTEXITCODE -ne 0) { throw 'Could not build TweakDeck.' }

$binary = Join-Path $output.FullName 'TweakDeck.exe'
Copy-Item -LiteralPath (Join-Path $staging.FullName 'TweakDeck.exe') -Destination $binary
& $compiler.Source "/DAppVersion=$($metadata.Version)" "/DAppFileVersion=$($metadata.AssemblyVersion)" "/DAppBinary=$binary" "/O$($output.FullName)" (Join-Path $PSScriptRoot 'TweakDeck.iss')
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the Windows installer.' }

Compress-Archive -LiteralPath $binary -DestinationPath (Join-Path $output.FullName 'TweakDeck-Portable.zip') -CompressionLevel Optimal -Force
