@echo off
setlocal
set "ROOT=%~dp0"
set "REPO_ROOT=%ROOT:~0,-1%"
call "%ROOT%download-dependencies.bat"
if errorlevel 1 exit /b %errorlevel%
for /f "delims=" %%I in ('powershell.exe -NoLogo -NoProfile -Command "[DateTimeOffset]::UtcNow.ToString([string][char]111)"') do set "BUILD_TIME_UTC=%%I"
set "SOURCE_COMMIT=unavailable"
for /f "delims=" %%I in ('git -C "%REPO_ROOT%" rev-parse HEAD 2^>nul') do set "SOURCE_COMMIT=%%I"
if not defined BUILD_TIME_UTC exit /b 1
if "%SOURCE_COMMIT%"=="unavailable" (
  echo ERROR: Source commit provenance is required. Run this entrypoint from a source control checkout.
  exit /b 1
)
set "SOURCE_BRANCH=detached"
for /f "delims=" %%I in ('git -C "%REPO_ROOT%" branch --show-current 2^>nul') do set "SOURCE_BRANCH=%%I"
echo Build provenance: %SOURCE_COMMIT% on %SOURCE_BRANCH% at %BUILD_TIME_UTC%
dotnet build "%ROOT%src\AwsAppDeployer\AwsAppDeployer.csproj" --configuration Release --no-restore -p:BuildTimeUtc="%BUILD_TIME_UTC%" -p:SourceCommit="%SOURCE_COMMIT%" -p:SourceBranch="%SOURCE_BRANCH%"
if errorlevel 1 exit /b %errorlevel%
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT%scripts\compose-site.ps1"
exit /b %errorlevel%
