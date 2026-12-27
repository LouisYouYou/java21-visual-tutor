@echo off
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0packaging\build_windows_package.ps1"
if errorlevel 1 (
  echo.
  echo [錯誤] 封裝程序失敗，請檢視上方訊息。
  pause
  exit /b 1
)
echo.
echo [完成] Windows 封裝成品已輸出至 dist\ 資料夾！
pause
