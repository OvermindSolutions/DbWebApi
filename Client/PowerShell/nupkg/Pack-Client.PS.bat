@ECHO OFF
CD /D %~dp0
REM Needs nuget.exe on PATH (https://www.nuget.org/downloads); the copy under .nuget\ was removed with the .NET Framework build.
nuget pack DataBooster.DbWebApi.Client.PS.nuspec
