#!/bin/bash
# release.sh: everything for what goes out, about 6 minutes: model and light in full quality, what the floor mirrors (a picture taken in
# the lab, which has to be running), and the packed bundles. Then unity/Build/gym*.bundle go to assets/gym in the mod.
cd "$(dirname "$0")" || exit 1; here="$(cygpath -m "$PWD")"
./go.sh 1 || exit 1
if [ -d ../gym-lab ]; then (cd ../gym-lab && T=60 ./x.sh Poc Cube "$here/out/cube.bin"); fi
WAIT=290 ./unity.sh Gym.Build
ls -la unity/Build/gym*.bundle | awk '{s += $5; print $5, $9} END {printf "%.1f MB\n", s / 1e6}'
