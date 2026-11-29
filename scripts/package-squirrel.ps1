param(
    [Parameter(Mandatory = $true)][string]$RepositoryRoot,
    [string]$Version,
    [string]$PackagePath
)

$ErrorActionPreference = 'Stop'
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
if (-not (Test-Path -LiteralPath (Join-Path $resolvedOutput 'Setup.exe') -PathType Leaf) -or -not (Test-Path -LiteralPath (Join-Path $resolvedOutput 'RELEASES') -PathType Leaf)) {
    throw 'Squirrel.Windows returned success without producing Setup.exe and RELEASES.'
}
Write-Output "Squirrel installer files created in $resolvedOutput for version $Version."
