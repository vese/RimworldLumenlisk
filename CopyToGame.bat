@echo off
setlocal

:: DEST берётся только из .env: переменная окружения с тем же именем не должна решать, какую папку удалять.
set "DEST="

set "ENV_FILE=%~dp0.env"

:: Чтение всех переменных из .env (строки с «;» в начале — комментарии)
for /f "usebackq eol=; delims=" %%i in (`type "%ENV_FILE%" 2^>nul`) do set "%%i"

setlocal EnableDelayedExpansion

if not defined DEST (
    echo ERROR: DEST variable not found in !ENV_FILE!
    pause
    exit /b 1
)

:: DLL не пересобираются и git не трогается: в игру уходят те DLL, что лежат в 1.6\Assemblies и 1.7\Assemblies.

:: Сохраняем PublishedFileId.txt (ID Workshop-предмета) из папки игры в репо,
:: иначе rd ниже полностью стирает папку мода и следующая публикация в Steam
:: создаёт НОВЫЙ предмет вместо обновления существующего.
:: Удаляется только папка самого мода: если папка существует, в ней должен лежать About\About.xml мода,
:: и это не может быть корень репозитория. Опечатка в .env — корень Mods, папка игры, репозиторий —
:: останавливает скрипт до удаления.
set "DEST_ERROR="
for %%I in ("!DEST!") do set "DEST_FULL=%%~fI"
for %%I in ("%~dp0.") do set "REPO_FULL=%%~fI"
if "!DEST_FULL:~-1!"=="\" set "DEST_FULL=!DEST_FULL:~0,-1!"
if exist "!DEST!" (
    if /i "!DEST_FULL!"=="!REPO_FULL!" set "DEST_ERROR=is the repository itself"
    findstr /i /c:"Lumenlisk" "!DEST!\About\About.xml" >nul 2>&1
    if errorlevel 1 set "DEST_ERROR=is not a Lumenlisk mod folder"
)
if defined DEST_ERROR (
    echo ERROR: DEST !DEST_ERROR!, nothing deleted: !DEST!
    pause
    exit /b 1
)

if exist "%DEST%\About\PublishedFileId.txt" copy /y "%DEST%\About\PublishedFileId.txt" "%~dp0About\PublishedFileId.txt" >nul

:: Не удалось удалить (папка занята игрой) — старая копия осталась бы под новой.
rd /s /q "!DEST!"
if exist "!DEST!" (
    echo ERROR: could not remove the mod folder - close the game and run again: !DEST!
    pause
    exit /b 1
)
set "SOURCE=%~dp0About"
xcopy "%SOURCE%" "%DEST%\About\" /e /i /h /k /y /r
set "SOURCE=%~dp01.6\Assemblies"
xcopy "%SOURCE%" "%DEST%\1.6\Assemblies\" /e /i /h /k /y /r
set "SOURCE=%~dp01.7\Assemblies"
xcopy "%SOURCE%" "%DEST%\1.7\Assemblies\" /e /i /h /k /y /r
set "SOURCE=%~dp0Defs"
xcopy "%SOURCE%" "%DEST%\Defs\" /e /i /h /k /y /r
set "SOURCE=%~dp0Patches"
xcopy "%SOURCE%" "%DEST%\Patches\" /e /i /h /k /y /r
set "SOURCE=%~dp0Languages"
xcopy "%SOURCE%" "%DEST%\Languages\" /e /i /h /k /y /r
set "SOURCE=%~dp0Textures"
xcopy "%SOURCE%" "%DEST%\Textures\" /e /i /h /k /y /r

start steam://rungameid/294100

:: pause
