@echo off
REM Kill any orphaned Eiphorus_Airlines processes before build
taskkill /F /IM Eiphorus_Airlines.exe /T >nul 2>&1
exit /b 0
