@echo off
setlocal
set "ROOT=%~dp0"
set "REPO_ROOT=%ROOT:~0,-1%"
set "APP_VERSION=%~1"
if not defined APP_VERSION set "APP_VERSION=0.1.0"
call "%ROOT%build.bat"
if errorlevel 1 exit /b %errorlevel%
dotnet restore "%ROOT%packaging\Squirrel.Tools.csproj" --use-lock-file
if errorlevel 1 exit /b %errorlevel%
dotnet publish "%ROOT%src\AwsAppDeployer\AwsAppDeployer.csproj" --configuration Release --runtime win-x64 --self-contained true -p:Version=%APP_VERSION% -p:PackageVersion=%APP_VERSION% -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:RestorePackagesWithLockFile=true --output "%ROOT%artifacts\publish\win-x64\%APP_VERSION%"
if errorlevel 1 exit /b %errorlevel%
dotnet pack "%ROOT%packaging\AwsAppDeployer.Package.csproj" --configuration Release -p:Version=%APP_VERSION% -p:PackageVersion=%APP_VERSION% -p:PublishFolder="%ROOT%artifacts\publish\win-x64\%APP_VERSION%" --output "%ROOT%artifacts\nuget"
if errorlevel 1 exit /b %errorlevel%
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT%scripts\package-squirrel.ps1" -RepositoryRoot "%REPO_ROOT%" -Version "%APP_VERSION%" -PackagePath "%ROOT%artifacts\nuget\AwsAppDeployer.%APP_VERSION%.nupkg"
exit /b %errorlevel%
