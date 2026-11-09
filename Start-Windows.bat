@echo off
setlocal
cd /d "%~dp0"
if exist "artifacts\windows\UkenSearch.App.exe" (
    start "" /D "%~dp0artifacts\windows" "%~dp0artifacts\windows\UkenSearch.App.exe"
) else (
    echo First run: powershell -ExecutionPolicy Bypass -File build.ps1 -Target Windows
    pause
)
