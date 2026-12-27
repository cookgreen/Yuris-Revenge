@echo off
setlocal
pushd "%~dp0" || exit /b 1
call sdk-env.cmd OpenRA
if errorlevel 1 (popd & exit /b 1)
if defined YR_LAUNCH_MOD set "MOD_ID=%YR_LAUNCH_MOD%"
dotnet bin\OpenRA.dll Game.Mod=%MOD_ID% Engine.EngineDir=.. "Engine.LaunchPath=%~f0" "Engine.ModSearchPaths=%MOD_SEARCH_PATHS%" %*
set "result=%errorlevel%"
popd
exit /b %result%
