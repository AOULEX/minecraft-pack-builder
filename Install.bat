@echo off
chcp 65001 >nul
title Minecraft Resource Pack Studio Installer
cls
echo ==========================================================
echo      Minecraft Resource Pack Creator Studio - Installer
echo ==========================================================
echo.
echo Installing application to Windows...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1"
echo.
echo Press Enter to exit...
pause >nul
