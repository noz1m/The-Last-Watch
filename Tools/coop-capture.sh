#!/bin/bash
# Two-instance co-op capture on one machine (macOS build).
# Usage: bash tools/coop-capture.sh "<path to The Last Watch Demo.app>" <absolute output folder> [signal]
# Optional third argument "signal" runs the Story 004 scenario (signal -> publish -> own crew -> tracking -> save/load):
# host-before.png, guest-priorities-before.png, guest-priorities.png, host-published.png, host-brigades.png,
# host-dispatched.png, guest-tracking.png, host-after-load.png and the save/load verdict in host.log.
# Starts a host (tower A) and a guest (tower B); the guest asks the host to dispatch a tower A crew,
# and the host's rejection is saved as <folder>/guest-rejected.png (host view: host.png).
# The in-game logic lives in Assets/Project/Networking/Bootstrap/CoopCaptureOnArg.cs.
set -u
APP="${1:?path to the .app}"
OUT="${2:?absolute output folder}"
MODE="${3:-}"
BIN="$(ls "$APP/Contents/MacOS/"* | head -1)"
mkdir -p "$OUT"
rm -f "$OUT/invite.txt" "$OUT/signal.ready" "$OUT/guest.done" "$OUT/host.log" "$OUT/guest.log"

"$BIN" -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile "$OUT/host-player.log" \
  -coop-capture host "$OUT" $MODE >/dev/null 2>&1 &
HOST=$!
sleep 4
"$BIN" -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -logFile "$OUT/guest-player.log" \
  -coop-capture guest "$OUT" $MODE >/dev/null 2>&1 &
GUEST=$!

for _ in $(seq 1 150); do
  kill -0 $HOST 2>/dev/null || kill -0 $GUEST 2>/dev/null || break
  sleep 1
done
kill $HOST $GUEST 2>/dev/null
wait $HOST; H=$?
wait $GUEST; G=$?
echo "host exit $H, guest exit $G"
cat "$OUT/host.log" "$OUT/guest.log" 2>/dev/null
