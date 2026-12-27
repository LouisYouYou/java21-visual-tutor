@echo off
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build.ps1" %*
if errorlevel 1 (
    echo.
    echo [ERROR] 建置或驗證失敗，請檢查上方訊息。
    pause
    exit /b 1
)
