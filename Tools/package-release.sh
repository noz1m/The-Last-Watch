#!/bin/bash
# Run on macOS so the app bundle keeps its executable bits and symbolic links.
set -euo pipefail
cd "$(dirname "$0")/../Builds"
out="$PWD/Release"
mkdir -p "$out"
tmp=$(mktemp -d "$out/.pack.XXXXXX")
trap 'rm -rf "$tmp"' EXIT
app="macOS/The Last Watch.app"
win=TheLastWatch-Windows.zip
mac=TheLastWatch-macOS.zip
for path in 'The Last Watch.exe' UnityPlayer.dll 'The Last Watch_Data/level0' \
    'The Last Watch_Data/level1' MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll; do
    test -s "Windows/$path" || { echo "Missing Windows/$path" >&2; exit 1; }
done
file 'Windows/The Last Watch.exe' | grep -q 'x86-64'
test -s "$app/Contents/Resources/PlayerIcon.icns"
lipo -verify_arch arm64 "$app/Contents/MacOS/The Last Watch"
codesign --verify --deep --strict "$app"
(cd Windows && zip -q -r "$tmp/$win" . -x '*_BackUpThisFolder_ButDontShipItWithYourGame/*' \
    '*_BurstDebugInformation_DoNotShip/*' '*.pdb' '.DS_Store' '*/.DS_Store' '._*' '*/._*')
ditto -c -k --keepParent --norsrc "$app" "$tmp/$mac"
(
    cd "$tmp"
    unzip -tq "$win"
    unzip -tq "$mac"
    ditto -x -k "$mac" check
    test -x 'check/The Last Watch.app/Contents/MacOS/The Last Watch'
    codesign --verify --deep --strict 'check/The Last Watch.app'
    shasum -a 256 "$win" "$mac" > SHA256SUMS.txt
    mv "$win" "$mac" SHA256SUMS.txt "$out/"
)
