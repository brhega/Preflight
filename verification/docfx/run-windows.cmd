@echo off
setlocal
rem A server started under another access token can deny writes to a fresh worktree.
set "DOTNET_CLI_USE_MSBUILD_SERVER=0"
set "MSBUILDDISABLENODEREUSE=1"
set "UseSharedCompilation=false"

for /f "tokens=1 delims=." %%v in ('node --version 2^>nul') do if "%%v"=="v24" goto run
if not exist "%NVM_HOME%\v24.11.0\nodevars.bat" (
    echo DocFX requires Node 24. Check the Windows prerequisites in README.md. 1>&2
    exit /b 2
)
call "%NVM_HOME%\v24.11.0\nodevars.bat"
if errorlevel 1 exit /b %errorlevel%

:run
preflight run --config "%~dp0docfx-windows.json" %*
exit /b %errorlevel%
