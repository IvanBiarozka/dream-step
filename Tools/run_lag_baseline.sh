#!/bin/bash
# T12a: lag baseline. For every network profile a server and two bot clients play a strafe duel (the attacker
# swings and throws, the target strafes with its block up) in free play, with the lag probe on. Fish-Net delays
# only outgoing packets, so the same -net-profile goes to all three processes (half the RTT per direction).
# Usage: Tools/run_lag_baseline.sh [profile ...]   (default: the seven T12a profiles)
# Then Tools/lag_baseline.py turns Logs/lag/<profile>/*.csv into the table of docs/decisions/lag-baseline.md.
set -euo pipefail
cd "$(dirname "$0")/.."
APP=$(ls -d "$PWD"/Builds/Spike/mac/spike.app/Contents/MacOS/* | head -1)
# Profile names of Assets/Game/Network/NetworkProfiles.asset (any of them works, e.g. rtt150-j30-l3, rtt100-burst).
DEFAULT_PROFILES=(rtt0 rtt50 rtt100 rtt150 rtt100-clean rtt100-jitter30 rtt100-loss3)
# Extra server flags, e.g. LAG_SERVER_ARGS="-lag-policy current" for the T12a baseline or "-lag-rewind-ms 600".
read -r -a SERVER_EXTRA <<< "${LAG_SERVER_ARGS:-}"
if [ $# -gt 0 ]; then PROFILES=("$@"); else PROFILES=("${DEFAULT_PROFILES[@]}"); fi
for name in "${PROFILES[@]}"; do
  OUT="$PWD/Logs/lag/$name"
  rm -rf "$OUT"; mkdir -p "$OUT"
  NET=(-net-profile "$name" -lag-probe "$OUT")
  DUEL=(-spike-duel -spike-strafe)
  echo "== $name"
  "$APP" -batchmode -nographics -logFile "$OUT/server.log" -spike-role server -map spike -spike-free-play -spike-seconds 75 \
    "${DUEL[@]}" "${NET[@]}" ${SERVER_EXTRA[@]+"${SERVER_EXTRA[@]}"} >/dev/null 2>&1 &
  SERVER=$!
  sleep 4
  "$APP" -batchmode -nographics -logFile "$OUT/client1.log" -spike-role client -spike-bot -spike-seconds 67 \
    "${DUEL[@]}" "${NET[@]}" -net-stats "$OUT/netstats-client1.csv" >/dev/null 2>&1 &
  "$APP" -batchmode -nographics -logFile "$OUT/client2.log" -spike-role client -spike-bot -spike-seconds 67 \
    "${DUEL[@]}" "${NET[@]}" >/dev/null 2>&1 &
  wait
done
python3 Tools/lag_baseline.py Logs/lag
