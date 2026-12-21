@echo off
setlocal
cd /d "%~dp0.." || exit /b 1
echo Building the original Moonshift player in a new Artifacts folder.
echo Use the same Windows sign-in as Unity Hub. No elevation is needed.
set "PYTHON_EXE=%USERPROFILE%\.cache\codex-runtimes\codex-primary-runtime\dependencies\python\python.exe"
where py.exe >nul 2>&1
if not errorlevel 1 (
    py -3 -c "import sys; sys.exit(sys.version_info < (3,10))" >nul 2>&1
    if not errorlevel 1 goto launcher
)
if exist "%PYTHON_EXE%" (
    "%PYTHON_EXE%" tools\build_windows.py
    goto done
)
python tools\build_windows.py
goto done
:launcher
py -3 tools\build_windows.py
:done
set "BUILD_RESULT=%ERRORLEVEL%"
if not "%BUILD_RESULT%"=="0" echo Build failed. Check the message above and the build log if created.
if "%BUILD_RESULT%"=="0" echo Build and offline player tests passed.
pause
exit /b %BUILD_RESULT%
