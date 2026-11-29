@echo off
setlocal
set "ROOT=%~dp0"
call "%ROOT%download-dependencies.bat"
if errorlevel 1 exit /b %errorlevel%
dotnet build "%ROOT%src\AwsAppDeployer\AwsAppDeployer.csproj" --configuration Release --no-restore
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT%scripts\compose-site.ps1"
exit /b %errorlevel%
