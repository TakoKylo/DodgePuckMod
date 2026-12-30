#!/bin/bash
# Builds the builder and draws props in the studio: ./look.sh "Name(args);wall:Name" [camera] [picture]
cd "$(dirname "$0")/builder" || exit 1
rm -f "../out/looks/${3:-props}.png"
if ! dotnet build -c Release -v q -nologo > ../out/build.log 2>&1; then grep -E " error " ../out/build.log | sed -E 's/\[C:.*//; s/.*builder\\//' | sort -u | head -${LINES_MAX:-30}; exit 1; fi
dotnet bin/Release/net10.0/GymBuilder.dll prop "$@" 2>&1 | grep -E "triangles|xcep|noth|no pic| at Hall" | head -40
