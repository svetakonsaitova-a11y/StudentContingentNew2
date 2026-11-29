@echo off
chcp 65001 >nul
setlocal
cd /d "%~dp0"
if not exist "StudentContingent.sln" goto wrong_folder
title StudentContingent.API - http://localhost:5080
set "DatabaseProvider=Sqlite"
set "ConnectionStrings__Database=Data Source=student-demo.db"
set "InitializeDatabase=true"
set "Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command=Warning"
powershell -NoProfile -Command "$Host.UI.RawUI.WindowTitle = 'StudentContingent - http://localhost:5080'; & dotnet run --project StudentContingent.API --launch-profile http 2>&1 | ForEach-Object { Write-Host $_; if ($_ -match 'Content root path:') { Write-Host ''; Write-Host '============================================================' -ForegroundColor Cyan; Write-Host 'АДРЕС СЕРВЕРА (API): http://localhost:5080' -ForegroundColor Cyan; Write-Host 'ДОКУМЕНТАЦИЯ API: http://localhost:5080/swagger' -ForegroundColor Cyan; Write-Host '============================================================' -ForegroundColor Cyan } }; exit $LASTEXITCODE"
pause
exit /b
:wrong_folder
echo Положите этот файл в папку с StudentContingent.sln.
pause
