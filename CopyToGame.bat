@echo off

set "ENV_FILE=%~dp0.env"

:: Чтение всех переменных из .env (строки с «;» в начале — комментарии)
for /f "usebackq eol=; delims=" %%i in (`type "%ENV_FILE%" 2^>nul`) do set "%%i"

if not defined DEST (
    echo ERROR: DEST variable not found in %ENV_FILE%
    pause
    exit /b 1
)

:: DLL не пересобираются и git не трогается: в игру уходят те DLL, что лежат в 1.6\Assemblies и 1.7\Assemblies.

:: Сохраняем PublishedFileId.txt (ID Workshop-предмета) из папки игры в репо,
:: иначе rd ниже полностью стирает папку мода и следующая публикация в Steam
:: создаёт НОВЫЙ предмет вместо обновления существующего.
if exist "%DEST%\About\PublishedFileId.txt" copy /y "%DEST%\About\PublishedFileId.txt" "%~dp0About\PublishedFileId.txt" >nul

rd /s /q "%DEST%"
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
