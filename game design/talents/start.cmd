@echo off
py -3 -B "%~dp0server.py" --open %*
if errorlevel 1 pause
