#!/bin/bash
# The Linux ARM64 dedicated server in Docker against bot clients of the macOS spike player.
# Usage: Tools/run_docker_server.sh spike [one-way-latency-ms] [loss] [seconds]   prediction run (free play)
#        Tools/run_docker_server.sh duel [map]                                    a whole bot match on a map
# Needs Builds/Spike/linux-arm64-server (Tools/build.sh server-linux-arm64), Builds/Spike/mac and Docker.
# The image is rebuilt from the current server build. Logs: Logs/spike/docker-*/ and Logs/docker/duel-<map>/.
set -euo pipefail
cd "$(dirname "$0")/.."
SCENARIO=${1:?scenario}
APP=$(ls -d "$PWD"/Builds/Spike/mac/spike.app/Contents/MacOS/* | head -1)
IMAGE=dream-duel-arena-server:dev
NAME=dda-server-test
COMMON=(-batchmode -nographics)
docker build -q -f Deployment/Dockerfile.server -t "$IMAGE" . >/dev/null
docker rm -f "$NAME" >/dev/null 2>&1 || true

case "$SCENARIO" in
  spike)
    LATENCY=${2:-37}; LOSS=${3:-0.01}; SECONDS_TO_RUN=${4:-60}
    OUT="$PWD/Logs/spike/docker-lat${LATENCY}-loss${LOSS}"
    rm -rf "$OUT"; mkdir -p "$OUT"
    docker run -d --name "$NAME" -p 7770:7770/udp -e MAP=spike \
      -e SERVER_ARGS="-spike-free-play -spike-seconds $((SECONDS_TO_RUN + 8))" "$IMAGE" >/dev/null
    sleep 5
    for n in 1 2; do
      "$APP" "${COMMON[@]}" -logFile "$OUT/client$n.log" -spike-role client -spike-bot \
        -spike-latency "$LATENCY" -spike-loss "$LOSS" -spike-seconds "$SECONDS_TO_RUN" >/dev/null 2>&1 &
    done
    wait
    sleep 8
    docker logs "$NAME" > "$OUT/server.log" 2>&1
    grep -h "overEpsilon" "$OUT"/client*.log || true
    python3 Tools/check_prediction.py 2>&1 | grep "docker-lat${LATENCY}-loss${LOSS}" || true
    ;;
  duel)
    MAP=${2:-ring}
    OUT="$PWD/Logs/docker/duel-$MAP"
    rm -rf "$OUT"; mkdir -p "$OUT"
    docker run -d --name "$NAME" -p 7770:7770/udp -e MAP="$MAP" -e SERVER_ARGS="-spike-duel -spike-seconds 90" \
      "$IMAGE" >/dev/null
    sleep 5
    for n in 1 2; do
      "$APP" "${COMMON[@]}" -logFile "$OUT/client$n.log" -spike-role client -spike-bot -spike-duel \
        -spike-seconds 80 >/dev/null 2>&1 &
    done
    wait
    sleep 3
    docker logs "$NAME" > "$OUT/server.log" 2>&1
    grep -E "\[Map\] (bound|client)|lifecycle|\[Match\] (round [0-9]+ over|finished)|Exception" "$OUT/server.log" || true
    ;;
  *) echo "unknown scenario $SCENARIO"; exit 2 ;;
esac
docker rm -f "$NAME" >/dev/null 2>&1 || true
