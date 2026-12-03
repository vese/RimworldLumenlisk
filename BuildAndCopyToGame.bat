@echo off

:: Собирает мод и копирует его в игру тем же скриптом, что и без сборки.

dotnet build "%~dp0Lumenlisk.sln" -c Release
if errorlevel 1 (
    echo ERROR: build failed
    pause
    exit /b 1
)

call "%~dp0CopyToGame.bat"
