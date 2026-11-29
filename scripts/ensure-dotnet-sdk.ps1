param([switch]$Elevated)

$ErrorActionPreference = 'Stop'
$minimumMajor = 10

function Get-DotnetSdks {
    $dotnet = Get-Command dotnet.exe -ErrorAction SilentlyContinue
    if (-not $dotnet) { return @() }
    $rows = & $dotnet.Source --list-sdks 2>$null
    if ($LASTEXITCODE -ne 0) { return @() }
    return @($rows | ForEach-Object {
        if ($_ -match '^([0-9]+)\.([0-9]+)\.([0-9]+)\s') { '{0}.{1}.{2}' -f $Matches[1], $Matches[2], $Matches[3] }
    } | Where-Object { $_ })
}

function Test-IsAdministrator {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = [Security.Principal.WindowsPrincipal]::new($identity)
    return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

$available = Get-DotnetSdks
if ($available | Where-Object { ([version]$_).Major -eq $minimumMajor }) {
    Write-Output ".NET SDK major $minimumMajor is already available."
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
        Write-Error "The .NET SDK is missing and the native elevation prompt was cancelled or unavailable. No build was started."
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
    $machinePath = [Environment]::GetEnvironmentVariable('Path', 'Machine')
    $userPath = [Environment]::GetEnvironmentVariable('Path', 'User')
    $env:Path = "$machinePath;$userPath"
    $choco = Get-Command choco.exe -ErrorAction SilentlyContinue
}

if (-not $choco) {
    Write-Error 'Chocolatey installation completed without a usable choco.exe on PATH.'
    exit 1
}

Write-Output 'Installing the .NET 10 SDK through Chocolatey.'
& $choco.Source install dotnet-10.0-sdk --yes --no-progress
if ($LASTEXITCODE -ne 0) {
    Write-Error "Chocolatey could not install dotnet-10.0-sdk. Exit code: $LASTEXITCODE."
    exit 1
}

$machinePath = [Environment]::GetEnvironmentVariable('Path', 'Machine')
$userPath = [Environment]::GetEnvironmentVariable('Path', 'User')
$env:Path = "$machinePath;$userPath"
$available = Get-DotnetSdks
if (-not ($available | Where-Object { ([version]$_).Major -eq $minimumMajor })) {
    Write-Error '.NET 10 installation finished without a usable .NET 10 SDK.'
    exit 1
}

Write-Output 'The .NET 10 SDK is ready.'
exit 0
