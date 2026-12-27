@echo off
chcp 65001 >nul
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Package_MSIX.ps1" -RebuildApp
if %ERRORLEVEL% NEQ 0 (
    echo.
    echo [ERROR] MSIX 封裝失敗，請檢查上方錯誤訊息。
    pause
    exit /b %ERRORLEVEL%
)
echo.
pause
