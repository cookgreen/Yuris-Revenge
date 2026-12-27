@echo off
setlocal
call "%~dp0utility.cmd" yr --import-translation-string chinese yrsc translation_fonts/FontsSetting.yaml
if errorlevel 1 exit /b %errorlevel%
call "%~dp0launch-yrsc.cmd"
exit /b %errorlevel%
