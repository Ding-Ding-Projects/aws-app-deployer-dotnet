@echo off
setlocal
set "ROOT=%~dp0"
set "REPO_ROOT=%ROOT:~0,-1%"
set "APP_VERSION=%~1"
if /i "%APP_VERSION%"=="/s" set "APP_VERSION=0.2.0"
if not defined APP_VERSION set "APP_VERSION=0.2.0"
call "%ROOT%build.bat"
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
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT%scripts\build-docs-pdf.ps1" -RepositoryRoot "%REPO_ROOT%" -Version "%APP_VERSION%" -SourceCommit "%SOURCE_COMMIT%"
if errorlevel 1 exit /b %errorlevel%
dotnet restore "%ROOT%packaging\Squirrel.Tools.csproj" --locked-mode
if errorlevel 1 exit /b %errorlevel%
dotnet publish "%ROOT%src\AwsAppDeployer\AwsAppDeployer.csproj" --configuration Release --runtime win-x64 --self-contained true -p:Version=%APP_VERSION% -p:PackageVersion=%APP_VERSION% -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:BuildTimeUtc="%BUILD_TIME_UTC%" -p:SourceCommit="%SOURCE_COMMIT%" -p:SourceBranch="%SOURCE_BRANCH%" --no-restore --output "%ROOT%artifacts\publish\win-x64\%APP_VERSION%"
if errorlevel 1 exit /b %errorlevel%
dotnet restore "%ROOT%packaging\AwsAppDeployer.Package.csproj" --locked-mode -p:PublishFolder="%ROOT%artifacts\publish\win-x64\%APP_VERSION%"
if errorlevel 1 exit /b %errorlevel%
dotnet pack "%ROOT%packaging\AwsAppDeployer.Package.csproj" --configuration Release -p:Version=%APP_VERSION% -p:PackageVersion=%APP_VERSION% -p:PublishFolder="%ROOT%artifacts\publish\win-x64\%APP_VERSION%" --no-restore --output "%ROOT%artifacts\nuget"
if errorlevel 1 exit /b %errorlevel%
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT%scripts\package-squirrel.ps1" -RepositoryRoot "%REPO_ROOT%" -Version "%APP_VERSION%" -PackagePath "%ROOT%artifacts\nuget\AwsAppDeployer.%APP_VERSION%.nupkg"
exit /b %errorlevel%
