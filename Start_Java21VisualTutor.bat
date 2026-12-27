@echo off
chcp 65001 >nul
cd /d "%~dp0"
if exist "dist\Java21VisualTutor\Java21VisualTutor.exe" (
  start "" "dist\Java21VisualTutor\Java21VisualTutor.exe"
) else (
  python -m app.main --host 127.0.0.1 --port 18990
)
