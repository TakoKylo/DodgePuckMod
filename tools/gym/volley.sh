#!/bin/bash
# volley.sh [Quick|Build] [shader]: the volleyball court that is put up in the hall, its floor and its ball, and their bundle. Quick (about 45 s) is for
# looking at something, Build (about 90 s) for what goes out. Then unity/Build/volley.bundle goes to assets/volley in the mod. It needs what the hall's own
# build has left in out (go.sh). "shader": only the bundle again, from what the builder wrote last.
cd "$(dirname "$0")"; dotnet build builder/GymBuilder.csproj -c Release -v q -nologo 2>&1 | grep -E "error" | sort -u | head
make="$(ls builder/bin/Release/*/GymBuilder.exe | head -1)"
if [ "$2" != shader ]; then
    "$make" volley $([ "$1" = Build ] && echo 1 || echo 0.6) | tail -3
    # The ball only when it is new, or for good
    if [ "$1" = Build ] || [ ! -f out/volley/skin.bin ] || [ builder/Ball.Volley.cs -nt out/volley/skin.bin ]; then "$make" volleyball | tail -1; fi
fi
./unity.sh VolleyMaker.${1:-Quick} 60
