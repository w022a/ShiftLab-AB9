@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "OPTS=-std=c++17 -O2 -Wall -Wextra -Werror -static -s"
x86_64-w64-mingw32-g++ %OPTS% tests.cpp -o tests.exe || exit /b 1
tests.exe || exit /b 1
i686-w64-mingw32-g++ %OPTS% probe.cpp -ldinput8 -ldxguid -o Probe32.exe || exit /b 1
x86_64-w64-mingw32-g++ %OPTS% probe.cpp -ldinput8 -ldxguid -o Probe64.exe || exit /b 1
x86_64-w64-mingw32-g++ %OPTS% -municode -mwindows main.cpp -ldinput8 -ldxguid -lshell32 -ladvapi32 -lgdi32 -o AB9-Visibility.exe || exit /b 1
