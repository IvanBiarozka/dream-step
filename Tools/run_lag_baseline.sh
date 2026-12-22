#!/bin/bash
# T12a: lag baseline. For every network profile a server and two bot clients play a strafe duel (the attacker
# swings and throws, the target strafes with its block up) in free play, with the lag probe on. Fish-Net delays
# only outgoing packets, so each profile is applied to all three processes: latency = RTT / 2 per direction.
# Then Tools/lag_baseline.py turns Logs/lag/<profile>/*.csv into the table of docs/decisions/lag-baseline.md.
# Usage: Tools/run_lag_baseline.sh [profile ...]   (default: all)
set -euo pipefail
cd "$(dirname "$0")/.."
APP=$(ls -d "$PWD"/Builds/Spike/mac/spike.app/Contents/MacOS/* | head -1)
# name rtt_ms jitter_ms loss
PROFILES=(
  "rtt0 0 0 0"
  "rtt50 50 10 0.01"
  "rtt100 100 10 0.01"
  "rtt150 150 10 0.01"
  "rtt100-clean 100 0 0"
  "rtt100-jitter30 100 30 0.01"
  "rtt100-loss3 100 10 0.03"
)
# Extra server flags, e.g. LAG_SERVER_ARGS="-lag-policy current" for the T12a baseline or "-lag-rewind-ms 600".
read -r -a SERVER_EXTRA <<< "${LAG_SERVER_ARGS:-}"
WANTED=("$@")
for profile in "${PROFILES[@]}"; do
  read -r name rtt jitter loss <<< "$profile"
  if [ ${#WANTED[@]} -gt 0 ] && [[ ! " ${WANTED[*]} " =~ " $name " ]]; then continue; fi
  OUT="$PWD/Logs/lag/$name"
  rm -rf "$OUT"; mkdir -p "$OUT"
  NET=(-spike-latency $((rtt / 2)) -spike-jitter "$jitter" -spike-loss "$loss" -lag-probe "$OUT")
  DUEL=(-spike-duel -spike-strafe)
  echo "== $name: rtt=$rtt jitter=$jitter loss=$loss"
  "$APP" -batchmode -nographics -logFile "$OUT/server.log" -spike-role server -spike-free-play -spike-seconds 75 \
    "${DUEL[@]}" "${NET[@]}" ${SERVER_EXTRA[@]+"${SERVER_EXTRA[@]}"} >/dev/null 2>&1 &
  SERVER=$!
  sleep 4
  "$APP" -batchmode -nographics -logFile "$OUT/client1.log" -spike-role client -spike-bot -spike-seconds 67 \
    "${DUEL[@]}" "${NET[@]}" >/dev/null 2>&1 &
  "$APP" -batchmode -nographics -logFile "$OUT/client2.log" -spike-role client -spike-bot -spike-seconds 67 \
    "${DUEL[@]}" "${NET[@]}" >/dev/null 2>&1 &
  wait
done
python3 Tools/lag_baseline.py Logs/lag
