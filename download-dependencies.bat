@echo off
setlocal
set "ROOT=%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%ROOT%scripts\ensure-dotnet-sdk.ps1"
if errorlevel 1 exit /b %errorlevel%
dotnet restore "%ROOT%src\AwsAppDeployer\AwsAppDeployer.csproj" --locked-mode --runtime win-x64 -p:SelfContained=true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true
if errorlevel 1 exit /b %errorlevel%
exit /b 0
