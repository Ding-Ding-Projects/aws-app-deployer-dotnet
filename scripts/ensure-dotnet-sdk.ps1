param([switch]$Elevated)

$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path -Parent $PSScriptRoot
$sdkConfigPath = Join-Path $repositoryRoot 'global.json'

if (-not (Test-Path -LiteralPath $sdkConfigPath -PathType Leaf)) {
    Write-Error "The repository SDK pin is missing: $sdkConfigPath"
    exit 1
}

try {
    $sdkConfig = Get-Content -LiteralPath $sdkConfigPath -Raw | ConvertFrom-Json
    $requiredSdk = [string]$sdkConfig.sdk.version
    $rollForward = [string]$sdkConfig.sdk.rollForward
    $allowPrerelease = [bool]$sdkConfig.sdk.allowPrerelease
}
catch {
    Write-Error "The repository SDK pin could not be read: $($_.Exception.Message)"
    exit 1
}

if ($requiredSdk -notmatch '^(?<major>\d+)\.(?<minor>\d+)\.(?<patch>\d+)$' -or
    $rollForward -ne 'disable' -or $allowPrerelease) {
    Write-Error 'global.json must pin one stable SDK version with rollForward set to disable.'
    exit 1
}

$major = [int]$Matches.major
$minor = [int]$Matches.minor
$patch = [int]$Matches.patch
if ($patch -lt 100) {
    Write-Error "The pinned SDK version $requiredSdk has no supported .NET feature band."
    exit 1
}

$featureBand = [int][Math]::Floor($patch / 100)
$packageId = "dotnet-$major.$minor-sdk-$($featureBand)xx"

function Get-DotnetSdks {
    $dotnet = Get-Command dotnet.exe -ErrorAction SilentlyContinue
    if (-not $dotnet) { return @() }
    $rows = & $dotnet.Source --list-sdks 2>$null
    if ($LASTEXITCODE -ne 0) { return @() }
    return @($rows | ForEach-Object {
        if ($_ -match '^([0-9]+\.[0-9]+\.[0-9]+)\s') { $Matches[1] }
    } | Where-Object { $_ })
}

function Test-IsAdministrator {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = [Security.Principal.WindowsPrincipal]::new($identity)
    return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Add-InstalledPathsToProcessPath {
    $existing = @($env:Path -split ';' | Where-Object { $_ })
    foreach ($scope in @('Machine', 'User')) {
        $storedPath = [Environment]::GetEnvironmentVariable('Path', $scope)
        foreach ($entry in @($storedPath -split ';' | Where-Object { $_ })) {
            if (-not ($existing | Where-Object { $_.TrimEnd('\') -ieq $entry.TrimEnd('\') })) {
                $env:Path = "$env:Path;$entry"
                $existing += $entry
            }
        }
    }
}

function Get-SelectedRepositorySdk {
    Push-Location $repositoryRoot
    try {
        $selection = (& dotnet.exe --version 2>&1 | Out-String).Trim()
        if ($LASTEXITCODE -ne 0) { return $null }
        return $selection
    }
    catch {
        return $null
    }
    finally {
        Pop-Location
    }
}

$available = Get-DotnetSdks
if ($available -contains $requiredSdk) {
    $selectedSdk = Get-SelectedRepositorySdk
    if ($selectedSdk -ne $requiredSdk) {
        Write-Error "The repository selected SDK '$selectedSdk'; expected $requiredSdk."
        exit 1
    }
    Write-Output ".NET SDK $requiredSdk is already available."
    exit 0
}

if (-not (Test-IsAdministrator)) {
    try {
        $hostPath = (Get-Process -Id $PID).Path
        $argumentLine = "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -Elevated"
        $child = Start-Process -FilePath $hostPath -Verb RunAs -ArgumentList $argumentLine -Wait -PassThru
        exit $child.ExitCode
    }
    catch {
        Write-Error "The exact .NET SDK $requiredSdk is missing and the native consent prompt was cancelled or unavailable. No build was started."
        exit 1
    }
}

$choco = Get-Command choco.exe -ErrorAction SilentlyContinue
if (-not $choco) {
    $installer = Join-Path $env:TEMP ('install-chocolatey-' + [guid]::NewGuid().ToString('N') + '.ps1')
    try {
        Invoke-WebRequest -Uri 'https://community.chocolatey.org/install.ps1' -OutFile $installer
        & $installer
        if ($LASTEXITCODE -ne 0) { throw "Chocolatey bootstrap returned exit code $LASTEXITCODE." }
    }
    catch {
        Write-Error "Chocolatey could not be installed from its official HTTPS source: $($_.Exception.Message)"
        exit 1
    }
    finally {
        Remove-Item -LiteralPath $installer -Force -ErrorAction SilentlyContinue
    }
    Add-InstalledPathsToProcessPath
    $choco = Get-Command choco.exe -ErrorAction SilentlyContinue
}

if (-not $choco) {
    Write-Error 'Chocolatey installation completed without a usable choco.exe on PATH.'
    exit 1
}

$sdksBeforeInstall = @(Get-DotnetSdks)
Write-Output "Installing .NET SDK $requiredSdk from Chocolatey package $packageId at exact package version $requiredSdk."
& $choco.Source install $packageId "--version=$requiredSdk" --yes --no-progress
if ($LASTEXITCODE -ne 0) {
    Write-Error "Chocolatey could not install $packageId version $requiredSdk. Exit code: $LASTEXITCODE."
    exit 1
}

Add-InstalledPathsToProcessPath
$available = @(Get-DotnetSdks)
$missingPreviousSdks = @($sdksBeforeInstall | Where-Object { $_ -notin $available })
if ($missingPreviousSdks.Count -gt 0) {
    Write-Error "The SDK installation did not preserve previously available SDKs: $($missingPreviousSdks -join ', ')."
    exit 1
}
if ($requiredSdk -notin $available) {
    Write-Error "Chocolatey completed without a usable .NET SDK $requiredSdk."
    exit 1
}

 $selectedSdk = Get-SelectedRepositorySdk
if ($selectedSdk -ne $requiredSdk) {
    Write-Error "The repository selected SDK '$selectedSdk' after installation; expected $requiredSdk."
    exit 1
}

Write-Output ".NET SDK $requiredSdk is ready; existing SDKs were preserved."
exit 0
