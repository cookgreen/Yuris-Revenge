@echo off
setlocal
pushd "%~dp0" || exit /b 1
call sdk-env.cmd OpenRA.Server
if errorlevel 1 (popd & exit /b 1)
if not defined Name set "Name=Dedicated Server"
if not defined ListenPort set "ListenPort=1234"
if not defined AdvertiseOnline set "AdvertiseOnline=True"
if not defined EnableSingleplayer set "EnableSingleplayer=False"
:loop
dotnet bin\OpenRA.Server.dll Game.Mod=%MOD_ID% Engine.EngineDir=.. "Server.Name=%Name%" Server.ListenPort=%ListenPort% Server.AdvertiseOnline=%AdvertiseOnline% Server.EnableSingleplayer=%EnableSingleplayer% "Server.Password=%Password%" %*
if not errorlevel 1 goto loop
set "result=%errorlevel%"
popd
exit /b %result%
