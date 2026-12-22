#!/bin/bash
# T16: the game build end to end. Clients boot into the menu and join through it (-connect skips the clicks),
# play a duel to the results (a bot against an idle human), then return to the menu once the server closes the
# match. A third client is refused (server full), a fourth aims at a closed port (cannot connect). Logs: Logs/game/.
# Needs Builds/Spike (server) and Builds/Game (clients): SpikeTools.BuildMacPlayer and MenuTools.BuildMacGame.
set -euo pipefail
cd "$(dirname "$0")/.."
SERVER_APP=$(ls -d "$PWD"/Builds/Spike/mac/spike.app/Contents/MacOS/* | head -1)
GAME_APP=$(ls -d "$PWD"/Builds/Game/mac/DreamDuelArena.app/Contents/MacOS/* | head -1)
OUT="$PWD/Logs/game"
rm -rf "$OUT"; mkdir -p "$OUT"
COMMON=(-batchmode -nographics)
"$SERVER_APP" "${COMMON[@]}" -logFile "$OUT/server.log" -spike-role server -map spike -exit-on-finish -spike-duel \
  -spike-seconds 110 >/dev/null 2>&1 &
SERVER=$!
sleep 4
"$GAME_APP" "${COMMON[@]}" -logFile "$OUT/client1.log" -connect 127.0.0.1 -spike-bot -spike-duel >/dev/null 2>&1 &
C1=$!
# The second client is a human who never touches anything: it shows the control switching (cursor, input) and
# loses to the bot.
"$GAME_APP" "${COMMON[@]}" -logFile "$OUT/client2.log" -connect 127.0.0.1:7770 -spike-duel >/dev/null 2>&1 &
C2=$!
sleep 10
"$GAME_APP" "${COMMON[@]}" -logFile "$OUT/client3.log" -connect 127.0.0.1 >/dev/null 2>&1 &
C3=$!
"$GAME_APP" "${COMMON[@]}" -logFile "$OUT/client4.log" -connect 127.0.0.1:7999 >/dev/null 2>&1 &
C4=$!
wait "$SERVER" || true
sleep 6
kill "$C1" "$C2" "$C3" "$C4" 2>/dev/null || true
wait 2>/dev/null || true
for f in "$OUT"/*.log; do
  echo "=== $f"
  grep -E "\[App\]|\[Menu\]|\[Session\]|\[Control\]|handshake|\[Match\] (finished|round 1 countdown)|lifecycle|results shown|Exception" "$f" || true
done
