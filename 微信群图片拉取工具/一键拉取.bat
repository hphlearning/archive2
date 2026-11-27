@echo off
chcp 65001 >nul
cd /d "%~dp0"
title WeChat Photo Fetcher

echo ============================================================
echo   WeChat group photo fetcher
echo ============================================================
echo.
echo Before start:
echo   1. WeChat must be logged in and its window visible
echo   2. Do NOT move mouse or use keyboard while running
echo   3. Photos are auto-sorted into date folders (e.g. 2026-11-18)
echo      under the inbox folder, by reading the date watermark.
echo   4. After fetching, open Archive software and use
echo      "Load image folder" to select the date folder you want.
echo.
echo To change group / save folder: edit DEFAULT_GROUP / DEFAULT_OUT
echo near line 37 of wechat_fetch.py (a UTF-8 text file).
echo.
echo Press any key to start...
pause >nul

set PY=C:\Users\admin\.workbuddy\binaries\python\versions\3.13.12\python.exe
if not exist "%PY%" set PY=python

"%PY%" wechat_fetch.py --max 100

echo.
echo Finished. Press any key to exit...
pause >nul
