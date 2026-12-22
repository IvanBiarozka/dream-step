#!/bin/bash
# T07a: one server and two bot clients as separate processes of the macOS spike player.
# Usage: Tools/run_spike.sh [one-way-latency-ms] [one-way-loss 0..1] [seconds]
# RTT is roughly 2x latency; loss applies in each direction on each client. Reports land in Logs/spike/.
# The server runs free play (no match rounds): the bots need the spawn they got, and resets would move them.
set -euo pipefail
cd "$(dirname "$0")/.."
LATENCY=${1:-50}; LOSS=${2:-0.005}; SECONDS_TO_RUN=${3:-60}
APP=$(ls -d "$PWD"/Builds/Spike/mac/spike.app/Contents/MacOS/* | head -1)
OUT="$PWD/Logs/spike/lat${LATENCY}-loss${LOSS}"
rm -rf "$OUT"; mkdir -p "$OUT"
COMMON=(-batchmode -nographics)
"$APP" "${COMMON[@]}" -logFile "$OUT/server.log" -spike-role server -map spike -spike-free-play -spike-seconds $((SECONDS_TO_RUN + 8)) >/dev/null 2>&1 &
sleep 4
for n in 1 2; do
  "$APP" "${COMMON[@]}" -logFile "$OUT/client$n.log" -spike-role client -spike-bot \
    -spike-latency "$LATENCY" -spike-loss "$LOSS" -spike-seconds "$SECONDS_TO_RUN" >/dev/null 2>&1 &
done
wait
for f in "$OUT"/*.log; do echo "=== $f"; sed -n '/\[Spike\] report/,/\[Spike\] report written/p' "$f"; done
