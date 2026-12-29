@echo off
:: The console switches to UTF-8 to read .env (saved as UTF-8): a Cyrillic path in DEST used to turn into
:: garbage under the OEM code page, and the copy went to a misnamed folder - without any error.
:: This file must stay ASCII-only: after chcp, cmd resumes a batch file by byte offsets taken from text that
:: was decoded in the old code page, so any non-ASCII byte (a comment too) breaks the parsing of the rest.
for /f "tokens=2 delims=:" %%c in ('chcp') do set "CONSOLE_CP=%%c"
chcp 65001 >nul
setlocal

:: DEST comes from .env only: an environment variable of the same name must not decide which folder is deleted.
set "DEST="

set "ENV_FILE=%~dp0.env"

:: All variables from .env (lines starting with ";" are comments).
for /f "usebackq eol=; delims=" %%i in (`type "%ENV_FILE%" 2^>nul`) do set "%%i"

setlocal EnableDelayedExpansion

:: .env saved in an old code page (866 or 1251 - what this script needed for a Cyrillic path before the console was
:: switched to UTF-8) reads as garbage here, and "if exist" cannot tell a broken name from a folder that does not
:: exist yet: the copy would go to a new misnamed folder, with exit code 0. So before anything is deleted or copied,
:: PowerShell reads the bytes of .env strictly - valid UTF-8 without NUL and without a BOM (the for loop above would
:: glue a BOM to the first line) - and checks that the DEST just read holds no replacement character (U+FFFD). The
:: file path and DEST reach PowerShell through the environment, not through the command line. Exit code: 0 - fine (or
:: no .env at all - the DEST check below reports it), 10 - not UTF-8 (a BOM included), anything else - the check
:: itself did not run; both stop the script.
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -NonInteractive -Command "try {$p=$env:ENV_FILE; if(-not [IO.File]::Exists($p)){exit 0}; $b=[IO.File]::ReadAllBytes($p); $i=0; if($b.Length -ge 3 -and $b[0] -eq 0xEF -and $b[1] -eq 0xBB -and $b[2] -eq 0xBF){exit 10}; $u=New-Object -TypeName Text.UTF8Encoding -ArgumentList $false,$true; try {$null=$u.GetString($b,$i,$b.Length-$i)} catch [Text.DecoderFallbackException] {exit 10}; if($b -contains 0 -or ([string]$env:DEST).IndexOf([char]0xFFFD) -ge 0){exit 10}; exit 0} catch {exit 2}" >nul 2>&1
set "ENV_CHECK=%errorlevel%"
if "%ENV_CHECK%"=="10" (
    echo ERROR: !ENV_FILE! is not UTF-8 or DEST in it holds a broken character - re-save it in UTF-8 without BOM; nothing deleted or copied
    pause
    chcp %CONSOLE_CP% >nul
    exit /b 1
)
if not "%ENV_CHECK%"=="0" (
    echo ERROR: cannot check that !ENV_FILE! is UTF-8 - PowerShell exit code %ENV_CHECK%; nothing deleted or copied
    pause
    chcp %CONSOLE_CP% >nul
    exit /b 1
)

if not defined DEST (
    echo ERROR: DEST variable not found in !ENV_FILE!
    pause
    chcp %CONSOLE_CP% >nul
    exit /b 1
)

:: DLLs are not rebuilt and git is not touched: the game gets the DLLs from 1.6\Assemblies and 1.7\Assemblies as they are.

:: Keep PublishedFileId.txt (the Workshop item id) from the game folder: otherwise the rd below wipes the mod
:: folder, and the next upload to Steam creates a NEW item instead of updating the existing one.
:: Only the mod's own folder is deleted: if it exists, it must hold the mod's About\About.xml and must not be
:: the repository itself. A typo in .env - the Mods root, the game folder, the repository - stops the script
:: before anything is deleted. A repository is also recognised by its content - this script or a .git inside
:: the folder: the same place written otherwise (a short 8.3 name, a junction) does not match as a string.
:: About.xml is read through type: findstr cannot open a file whose path has
:: letters outside the ANSI code page, but it reads the text from the pipe fine.
:: The mod folder is recognised by its name element, <name>Lumenlisk</name>, not by the word alone: another
:: mod may mention Lumenlisk in its description or dependencies, and its folder must not be deleted.
set "DEST_ERROR="
for %%I in ("!DEST!") do set "DEST_FULL=%%~fI"
for %%I in ("%~dp0.") do set "REPO_FULL=%%~fI"
if "!DEST_FULL:~-1!"=="\" set "DEST_FULL=!DEST_FULL:~0,-1!"
if exist "!DEST!" (
    if /i "!DEST_FULL!"=="!REPO_FULL!" set "DEST_ERROR=is the repository itself"
    if not defined DEST_ERROR if exist "!DEST!\CopyToGame.bat" set "DEST_ERROR=holds CopyToGame.bat - a repository, not a mod folder"
    if not defined DEST_ERROR if exist "!DEST!\.git" set "DEST_ERROR=holds .git - a repository, not a mod folder"
    type "!DEST!\About\About.xml" 2>nul | findstr /i /c:"<name>Lumenlisk</name>" >nul 2>&1
    if not defined DEST_ERROR if errorlevel 1 set "DEST_ERROR=is not a Lumenlisk mod folder"
)
if defined DEST_ERROR (
    echo ERROR: DEST !DEST_ERROR!, nothing deleted: !DEST!
    pause
    chcp %CONSOLE_CP% >nul
    exit /b 1
)

:: A failed copy (About\PublishedFileId.txt in the repository is read-only or held by another program) stops the script
:: before the rd below: with the mod folder gone, the Workshop item id would be lost for good.
if exist "!DEST!\About\PublishedFileId.txt" (
    copy /y "!DEST!\About\PublishedFileId.txt" "%~dp0About\PublishedFileId.txt" >nul
    if errorlevel 1 (
        echo ERROR: could not copy PublishedFileId.txt from the mod folder to About\ of the repository - the file is read-only or held by another program; fix it and run again, nothing deleted: !DEST!
        pause
        chcp %CONSOLE_CP% >nul
        exit /b 1
    )
)

:: Failed to remove (the folder is held by the game) - the old copy would stay under the new one.
rd /s /q "!DEST!"
if exist "!DEST!" (
    echo ERROR: could not remove the mod folder - close the game and run again: !DEST!
    pause
    chcp %CONSOLE_CP% >nul
    exit /b 1
)
set "SOURCE=%~dp0About"
xcopy "%SOURCE%" "!DEST!\About\" /e /i /h /k /y /r
set "SOURCE=%~dp01.6\Assemblies"
xcopy "%SOURCE%" "!DEST!\1.6\Assemblies\" /e /i /h /k /y /r
set "SOURCE=%~dp01.7\Assemblies"
xcopy "%SOURCE%" "!DEST!\1.7\Assemblies\" /e /i /h /k /y /r
set "SOURCE=%~dp0Defs"
xcopy "%SOURCE%" "!DEST!\Defs\" /e /i /h /k /y /r
set "SOURCE=%~dp0Patches"
xcopy "%SOURCE%" "!DEST!\Patches\" /e /i /h /k /y /r
set "SOURCE=%~dp0Languages"
xcopy "%SOURCE%" "!DEST!\Languages\" /e /i /h /k /y /r
set "SOURCE=%~dp0Textures"
xcopy "%SOURCE%" "!DEST!\Textures\" /e /i /h /k /y /r

chcp %CONSOLE_CP% >nul
start steam://rungameid/294100

:: pause
