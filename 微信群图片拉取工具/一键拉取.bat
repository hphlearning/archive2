@echo off
chcp 65001 >nul
cd /d "%~dp0"
title WeChat Photo Fetcher

set PY=C:\Users\admin\.workbuddy\binaries\python\versions\3.13.12\python.exe
if not exist "%PY%" set PY=python

"%PY%" menu.py
