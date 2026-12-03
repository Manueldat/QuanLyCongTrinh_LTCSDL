@echo off
chcp 65001 >nul
echo ============================================================
echo   CAU HINH KET NOI POSTGRESQL - HE THONG QUAN LY CONG TRINH
echo ============================================================
echo.
echo Script nay se tu dong tao file:
echo   ASP.NET\QuanLyCongTrinh\QLCT.API\appsettings.Development.json
echo (File nay da nam trong .gitignore nen khong bao gio bi day len GitHub)
echo.

set "PG_HOST=localhost"
set /p "PG_HOST=Nhap PostgreSQL Host [mac dinh: localhost]: "

set "PG_PORT=5432"
set /p "PG_PORT=Nhap PostgreSQL Port [mac dinh: 5432]: "

set "PG_DB=Project_QLCongTrinh_LTCSDL"
set /p "PG_DB=Nhap ten Database [mac dinh: Project_QLCongTrinh_LTCSDL]: "

set "PG_USER=postgres"
set /p "PG_USER=Nhap Username [mac dinh: postgres]: "

set "PG_PASS="
set /p "PG_PASS=Nhap mat khau PostgreSQL cua may ban: "

if "%PG_PASS%"=="" (
    echo.
    echo [LOI] Ban chua nhap mat khau PostgreSQL! Vui long chay lai script.
    pause
    exit /b 1
)

set "TARGET=%~dp0ASP.NET\QuanLyCongTrinh\QLCT.API\appsettings.Development.json"

powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$cfg = [ordered]@{ Logging = @{ LogLevel = @{ Default = 'Information'; 'Microsoft.AspNetCore' = 'Warning' } }; ConnectionStrings = @{ DefaultConnection = ('Host=' + $env:PG_HOST + ';Port=' + $env:PG_PORT + ';Database=' + $env:PG_DB + ';Username=' + $env:PG_USER + ';Password=' + $env:PG_PASS) } }; $cfg | ConvertTo-Json -Depth 5 | Set-Content -Path $env:TARGET -Encoding UTF8"

if errorlevel 1 (
    echo.
    echo [LOI] Khong the ghi file cau hinh!
    pause
    exit /b 1
)

echo.
echo [THANH CONG] Da tao xong file appsettings.Development.json!
echo Buoc tiep theo:
echo   1. Dam bao da chay file QLCongTrinh.sql trong pgAdmin 4.
echo   2. Mo ASP.NET\QuanLyCongTrinh\QuanLyCongTrinh.sln bang Visual Studio 2022.
echo   3. Nhan F5 de khoi chay (API :5000 + Web :5104).
echo.
pause
