@echo off
setlocal
cd /d "%~dp0"
set "runtime=%USERPROFILE%\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe"
if exist "%runtime%" (
  "%runtime%" tools\build.py %*
) else (
  py -3 tools\build.py %*
)
if errorlevel 1 (
  echo Build failed. No installation was attempted.
  pause
  exit /b 1
)
echo Local package ready in build\WrathLingua.
pause
