param(
    [Parameter(Mandatory = $true)][string]$RepositoryRoot,
    [string]$Version,
    [string]$PackagePath
)

$ErrorActionPreference = 'Stop'

function Get-HashHex([string]$FilePath, [string]$Algorithm) {
    $hasher = switch ($Algorithm.ToUpperInvariant()) {
        'SHA1' { [Security.Cryptography.SHA1]::Create() }
        'SHA256' { [Security.Cryptography.SHA256]::Create() }
        default { throw "Unsupported hash algorithm: $Algorithm" }
    }
    $stream = [IO.File]::OpenRead($FilePath)
    try { return [BitConverter]::ToString($hasher.ComputeHash($stream)).Replace('-', '') }
    finally {
        $stream.Dispose()
        $hasher.Dispose()
    }
}

$root = [IO.Path]::GetFullPath($RepositoryRoot)
$project = Join-Path $root 'src\AwsAppDeployer\AwsAppDeployer.csproj'
if ([string]::IsNullOrWhiteSpace($Version)) {
    $Version = ([xml](Get-Content -Raw $project)).Project.PropertyGroup.Version | Select-Object -First 1
}
if ($Version -notmatch '^[0-9]+\.[0-9]+\.[0-9]+(?:[-+][A-Za-z0-9.-]+)?$') { throw "Invalid package version: $Version" }

$artifactsRoot = [IO.Path]::GetFullPath((Join-Path $root 'artifacts'))
$artifactsPrefix = $artifactsRoot.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
$publishRoot = Join-Path $artifactsRoot 'publish\win-x64'
$publish = Join-Path $publishRoot $Version
$outputRoot = Join-Path $artifactsRoot 'installer\win-x64'
$output = Join-Path $outputRoot $Version
if ([string]::IsNullOrWhiteSpace($PackagePath)) {
    $PackagePath = Join-Path (Join-Path $artifactsRoot 'nuget') "AwsAppDeployer.$Version.nupkg"
}
$package = [IO.Path]::GetFullPath($PackagePath)

if (-not $package.StartsWith($artifactsPrefix, [StringComparison]::OrdinalIgnoreCase)) { throw "Package path must stay under artifacts: $package" }
if (-not (Test-Path -LiteralPath $publish -PathType Container)) { throw "Publish folder is missing: $publish" }
if (-not (Test-Path -LiteralPath $package -PathType Leaf)) { throw "NuGet package is missing: $package" }

$globalPackages = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $env:USERPROFILE '.nuget\packages' }
$squirrel = Join-Path $globalPackages 'squirrel.windows\2.0.1\tools\Squirrel.exe'
if (-not (Test-Path -LiteralPath $squirrel -PathType Leaf)) { throw "Squirrel.Windows 2.0.1 was not restored to the NuGet package cache: $squirrel" }

$resolvedOutput = [IO.Path]::GetFullPath($output)
if (-not $resolvedOutput.StartsWith($artifactsPrefix, [StringComparison]::OrdinalIgnoreCase)) { throw "Installer output path must stay under artifacts: $resolvedOutput" }
if (Test-Path -LiteralPath $resolvedOutput -PathType Container) { Remove-Item -LiteralPath $resolvedOutput -Recurse -Force }
New-Item -ItemType Directory -Force -Path $resolvedOutput | Out-Null

$arguments = '"--releasify=' + $package + '" "--releaseDir=' + $resolvedOutput + '" --no-msi --no-delta'
$startInfo = New-Object System.Diagnostics.ProcessStartInfo
$startInfo.FileName = $squirrel
$startInfo.Arguments = $arguments
$startInfo.WorkingDirectory = $resolvedOutput
$startInfo.UseShellExecute = $false
$startInfo.CreateNoWindow = $true
$process = [System.Diagnostics.Process]::Start($startInfo)
if ($null -eq $process) { throw 'Squirrel.Windows did not start.' }
try {
    $process.WaitForExit()
    $squirrelExitCode = $process.ExitCode
}
finally {
    $process.Dispose()
}
if ($squirrelExitCode -ne 0) { throw "Squirrel.Windows exited with code $squirrelExitCode." }
$setupPath = Join-Path $resolvedOutput 'Setup.exe'
$releasesPath = Join-Path $resolvedOutput 'RELEASES'
$fullPackageName = "AwsAppDeployer-$Version-full.nupkg"
$fullPackagePath = Join-Path $resolvedOutput $fullPackageName
if (-not (Test-Path -LiteralPath $setupPath -PathType Leaf) -or -not (Test-Path -LiteralPath $releasesPath -PathType Leaf) -or -not (Test-Path -LiteralPath $fullPackagePath -PathType Leaf)) {
    throw 'Squirrel.Windows returned success without producing Setup.exe, RELEASES, and the full package.'
}
$setupFile = Get-Item -LiteralPath $setupPath
$releasesFile = Get-Item -LiteralPath $releasesPath
$fullPackageFile = Get-Item -LiteralPath $fullPackagePath
if ($setupFile.Length -lt 1048576 -or $releasesFile.Length -eq 0 -or $fullPackageFile.Length -eq 0) {
    throw 'Squirrel.Windows produced an installer file with an invalid size.'
}
$setupStream = [IO.File]::OpenRead($setupPath)
try {
    $firstByte = $setupStream.ReadByte()
    $secondByte = $setupStream.ReadByte()
}
finally {
    $setupStream.Dispose()
}
if ($firstByte -ne 0x4D -or $secondByte -ne 0x5A) { throw 'Setup.exe does not have a valid executable header.' }
$setupVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo($setupPath).ProductVersion
if ([string]::IsNullOrWhiteSpace($setupVersion) -or -not $setupVersion.StartsWith($Version, [StringComparison]::Ordinal)) {
    throw "Setup.exe version $setupVersion does not match requested version $Version."
}
$releaseLines = @(Get-Content -LiteralPath $releasesPath)
if ($releaseLines.Count -ne 1) { throw 'RELEASES does not contain exactly one full-package entry.' }
$releaseFields = $releaseLines[0].Trim() -split '\s+'
$expectedFullSha1 = (Get-HashHex $fullPackagePath 'SHA1').ToLowerInvariant()
if ($releaseFields.Count -ne 3 -or $releaseFields[0] -ne $expectedFullSha1 -or $releaseFields[1] -ne $fullPackageName -or [long]$releaseFields[2] -ne $fullPackageFile.Length) {
    throw 'RELEASES does not match the full package SHA-1, filename, and size.'
}
$setupHash = Get-HashHex $setupPath 'SHA256'
$releasesHash = Get-HashHex $releasesPath 'SHA256'
$fullPackageHash = Get-HashHex $fullPackagePath 'SHA256'
$inputPackageHash = Get-HashHex $package 'SHA256'
Write-Output "Unsigned Squirrel installer verified for version $Version. Setup.exe bytes=$($setupFile.Length) SHA-256=$setupHash; RELEASES bytes=$($releasesFile.Length) SHA-256=$releasesHash; full package bytes=$($fullPackageFile.Length) SHA-256=$fullPackageHash; input package SHA-256=$inputPackageHash."
