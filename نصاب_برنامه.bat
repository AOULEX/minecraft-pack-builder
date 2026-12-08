@echo off
chcp 65001 >nul
title نصاب استودیوی ریدورس‌پک ماینکرفت
cls
echo ==========================================================
echo      نصاب استودیوی ساخت و طراحی ریدورس‌پک ماینکرفت
echo ==========================================================
echo.
echo در حال نصب برنامه روی ویندوز...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1"
echo.
echo برای اتمام کلید Enter را بزنید...
pause >nul
