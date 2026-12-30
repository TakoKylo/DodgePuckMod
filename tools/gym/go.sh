#!/bin/bash
# go.sh [quality]: model and light -> bundle. Without a quality only the bundle is made again.
# With gym-lab, the render copy of the game, next door and running, the bundle also goes up in there.
cd "$(dirname "$0")" || exit 1
if [ -n "$1" ]; then (set -o pipefail; cd builder && ! dotnet build -c Release -v q -nologo 2>&1 | grep -E "error CS" | sort -u && dotnet bin/Release/net10.0/GymBuilder.dll hall "$1" 2>&1 | grep -vE "corners .* triangles$|^bounce") || { echo "no model"; exit 1; }; fi
./unity.sh Gym.Quick
bundle="$(cygpath -m "$PWD/unity/Build/gym.bundle")"
cd ../gym-lab 2>/dev/null || exit 0
T=30 ./x.sh Poc Put "$bundle"
curl -s -m 5 http://127.0.0.1:7873/errors | head -8
