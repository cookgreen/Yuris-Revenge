@echo off
setlocal
if not exist "%~dp0mods\yrsc\mod.yaml" (
    echo Missing yrsc manifest. Run generate-yrsc-mod.cmd after the translation importer is ported. 1>&2
    exit /b 1
)
set "YR_LAUNCH_MOD=yrsc"
call "%~dp0launch-game.cmd" %*
exit /b %errorlevel%
