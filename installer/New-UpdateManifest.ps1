#Requires -Version 7.0
param(
    [Parameter(Mandatory)] [string]$ReleaseDirectory,
    [Parameter(Mandatory)] [string]$SigningKey
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../TweakDeck/TweakDeck.csproj'
$metadataJson = & dotnet msbuild $project '-getProperty:Version,AssemblyVersion'
if ($LASTEXITCODE -ne 0) { throw 'Could not read the project version.' }
$metadata = ($metadataJson -join [Environment]::NewLine | ConvertFrom-Json).Properties
$binary = Get-Item -LiteralPath (Join-Path $ReleaseDirectory 'TweakDeck.exe')
$setup = Get-Item -LiteralPath (Join-Path $ReleaseDirectory 'TweakDeck-Setup.exe')
$portable = Get-Item -LiteralPath (Join-Path $ReleaseDirectory 'TweakDeck-Portable.zip')
foreach ($file in @($binary, $setup)) {
    $info = $file.VersionInfo
    $numericVersion = "$($info.FileMajorPart).$($info.FileMinorPart).$($info.FileBuildPart).$($info.FilePrivatePart)"
    if ($numericVersion -ne $metadata.AssemblyVersion) {
        throw "$($file.Name) does not match the project version."
    }
}

function Get-AssetMetadata($file) {
    @{
        size = $file.Length
        sha256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    }
}

$payload = @{
    version = $metadata.AssemblyVersion
    name = $metadata.Version
    setup = Get-AssetMetadata $setup
    portable = Get-AssetMetadata $portable
} | ConvertTo-Json -Compress
$payloadBytes = [Text.Encoding]::UTF8.GetBytes($payload)
$keyPath = (Resolve-Path -LiteralPath $SigningKey).Path
$privateKey = [Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($keyPath), $null, 'CurrentUser')
$signer = [Security.Cryptography.ECDsa]::Create()
try {
    $read = 0
    $signer.ImportPkcs8PrivateKey($privateKey, [ref]$read)
    $signature = $signer.SignData($payloadBytes, [Security.Cryptography.HashAlgorithmName]::SHA256)
    @{
        payload = [Convert]::ToBase64String($payloadBytes)
        signature = [Convert]::ToBase64String($signature)
    } | ConvertTo-Json -Compress | Set-Content -LiteralPath (Join-Path $ReleaseDirectory 'latest.json') -Encoding utf8NoBOM
} finally {
    [Array]::Clear($privateKey)
    $signer.Dispose()
}
