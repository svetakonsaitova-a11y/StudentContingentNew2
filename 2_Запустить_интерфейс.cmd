@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"
if not exist "StudentContingent.sln" goto wrong_folder
title StudentContingent.Front - http://localhost:5090
powershell -NoProfile -Command "$Host.UI.RawUI.WindowTitle = 'StudentContingent - http://localhost:5090'; & dotnet run --project StudentContingent.Front --launch-profile http 2>&1 | ForEach-Object { Write-Host $_; if ($_ -match 'Content root path:') { Write-Host ''; Write-Host '============================================================' -ForegroundColor Cyan; Write-Host 'ОТКРОЙ В БРАУЗЕРЕ: http://localhost:5090' -ForegroundColor Cyan; Write-Host '============================================================' -ForegroundColor Cyan } }; exit $LASTEXITCODE"
pause
exit /b
:wrong_folder
echo Положите этот файл в папку с StudentContingent.sln.
pause
