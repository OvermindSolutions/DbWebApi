@ECHO OFF
CD /D %~dp0
REM Builds the script bundle from Client\web (needs Node.js 22.22+), then packs it.
REM Needs nuget.exe on PATH (https://www.nuget.org/downloads).
PUSHD ..\..\web
CALL npm ci || EXIT /B 1
CALL npm run build -w dbwebapi-client -w dbwebapi-client-jquery || EXIT /B 1
POPD
nuget pack DataBooster.DbWebApi.Client.JS.nuspec
