#!/bin/bash
# ball.sh [Quick|Build]: the ball's maps and its bundle (about 25 s). Then unity/Build/ball.bundle goes to assets/ball in the mod.
cd "$(dirname "$0")"; dotnet build builder/GymBuilder.csproj -c Release -v q -nologo 2>&1 | grep -E "error" | sort -u | head
[ "$2" = shader ] || $(ls builder/bin/Release/*/GymBuilder.exe | head -1) ball | tail -2
./unity.sh BallMaker.${1:-Quick} 30
