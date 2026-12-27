@echo off
setlocal EnableExtensions

cd /d "%~dp0"

set "NO_PAUSE="
for %%A in (%*) do (
    if /i "%%~A"=="--no-pause" set "NO_PAUSE=1"
    if /i "%%~A"=="-no-pause" set "NO_PAUSE=1"
    if /i "%%~A"=="-NoPause" set "NO_PAUSE=1"
)

set "ORIGINAL_CP="
for /f "tokens=2 delims=:" %%A in ('chcp 2^>nul') do (
    for /f "tokens=1" %%B in ("%%A") do set "ORIGINAL_CP=%%B"
)
chcp 65001 >nul

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build-Exe.ps1" %*
set "EXIT_CODE=%ERRORLEVEL%"

if defined ORIGINAL_CP chcp %ORIGINAL_CP% >nul

echo.
echo Log salvo em:
echo %~dp0build-exe.log

if not defined NO_PAUSE pause
exit /b %EXIT_CODE%
