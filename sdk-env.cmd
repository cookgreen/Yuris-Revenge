@echo off
rem Called after pushd to the mod root. Caller owns setlocal and popd.
for /f "usebackq eol=# tokens=1,* delims==" %%A in ("mod.config") do set "%%A=%%~B"
if exist user.config for /f "usebackq eol=# tokens=1,* delims==" %%A in ("user.config") do set "%%A=%%~B"
if not "%ENGINE_DIRECTORY%"=="./engine" goto missing
if not exist "engine\bin\%~1.dll" goto missing
if not exist "engine\VERSION" goto missing
set "CURRENT_VERSION="
set /p CURRENT_VERSION=<"engine\VERSION"
if not "%CURRENT_VERSION%"=="%ENGINE_VERSION%" goto missing
set "ENGINE_DIR=.."
set "MOD_SEARCH_PATHS=%~dp0mods,%~dp0engine\mods"
cd /d "%~dp0engine"
exit /b 0

:missing
echo Required OpenRA %ENGINE_VERSION% files missing. Run make.cmd all. 1>&2
exit /b 1
