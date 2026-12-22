#!/bin/bash
# T07d: failure scenarios against the macOS spike player. Logs land in Logs/t07d/<scenario>/.
# Usage: Tools/run_t07d.sh freeze-short|freeze-long|third-client|hostile
#   freeze-short  a client is frozen for 3 s: its held buttons are released, the match goes on
#   freeze-long   a client is frozen for 9 s: technical loss, lifecycle Finished
#   third-client  a third client is refused by the handshake (server full)
#   hostile       a client sends NaN input: rejected, then disconnected
#   duel          bots face each other 2 m apart: blocks, hits, shurikens, pickups, a match to 3 wins and a rematch
set -euo pipefail
cd "$(dirname "$0")/.."
SCENARIO=${1:?scenario}
APP=$(ls -d "$PWD"/Builds/Spike/mac/spike.app/Contents/MacOS/* | head -1)
OUT="$PWD/Logs/t07d/$SCENARIO"
rm -rf "$OUT"; mkdir -p "$OUT"
COMMON=(-batchmode -nographics)
start() { # name, seconds, extra args...
  local name=$1 secs=$2; shift 2
  "$APP" "${COMMON[@]}" -logFile "$OUT/$name.log" -spike-seconds "$secs" "$@" >/dev/null 2>&1 &
  PID=$!
}
DUEL=(); SERVER_SECS=50; CLIENT_SECS=40
# A whole match to three wins takes about 35 s of client time, and the bots stop 10 s before the end.
if [ "$SCENARIO" = duel ]; then DUEL=(-spike-duel); SERVER_SECS=80; CLIENT_SECS=70; fi
start server "$SERVER_SECS" -spike-role server -map spike -exit-on-finish ${DUEL[@]+"${DUEL[@]}"}; SERVER=$PID
# In the duel both bots also ask for a rematch on the results screen, so a second match starts.
if [ "$SCENARIO" = duel ]; then DUEL+=(-spike-rematch); fi
sleep 4
start client1 "$CLIENT_SECS" -spike-role client -spike-bot -spike-latency 30 ${DUEL[@]+"${DUEL[@]}"}; C1=$PID
if [ "$SCENARIO" = hostile ]; then
  start client2 40 -spike-role client -spike-bot -spike-hostile -spike-latency 30; C2=$PID
else
  start client2 "$CLIENT_SECS" -spike-role client -spike-bot -spike-latency 30 ${DUEL[@]+"${DUEL[@]}"}; C2=$PID
fi
case "$SCENARIO" in
  freeze-short) sleep 15; kill -STOP "$C2"; sleep 3; kill -CONT "$C2" ;;
  freeze-long)  sleep 15; kill -STOP "$C2"; sleep 9; kill -CONT "$C2" ;;
  third-client) sleep 10; start client3 15 -spike-role client -spike-bot; C3=$PID ;;
esac
wait
for f in "$OUT"/*.log; do
  echo "=== $f"
  grep -E "handshake|\[Server\]|\[Combat\]|\[Pickup\]|\[Match\]|match phase|\[Hud\]|lifecycle|guard role" "$f" || true
done
