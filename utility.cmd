@echo off
setlocal
pushd "%~dp0" || exit /b 1
call sdk-env.cmd OpenRA.Utility
if errorlevel 1 (popd & exit /b 1)
if "%~1"=="" goto interactive
dotnet bin\OpenRA.Utility.dll %*
set "result=%errorlevel%"
popd
exit /b %result%

:interactive
set "command="
set /p "command=OpenRA.Utility %MOD_ID% (enter --exit to quit) "
if /i "%command%"=="--exit" (popd & exit /b 0)
dotnet bin\OpenRA.Utility.dll %MOD_ID% %command%
goto interactive
