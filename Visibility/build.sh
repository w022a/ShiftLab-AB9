#!/bin/sh
set -eu
flags="-std=c++17 -O2 -Wall -Wextra -Werror -static -s"
testbin=$(mktemp)
trap 'rm -f "$testbin"' EXIT
g++ -std=c++17 -Wall -Wextra -Werror tests.cpp -o "$testbin"
"$testbin"
i686-w64-mingw32-g++-posix $flags probe.cpp -ldinput8 -ldxguid -o Probe32.exe
x86_64-w64-mingw32-g++-posix $flags probe.cpp -ldinput8 -ldxguid -o Probe64.exe
x86_64-w64-mingw32-g++-posix $flags -municode -mwindows main.cpp -ldinput8 -ldxguid -lshell32 -ladvapi32 -lgdi32 -o AB9-Visibility.exe
