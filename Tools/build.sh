#!/bin/bash
# Builds a player through BuildEntry with the editor already on the right platform (Addressables builds the map
# content for the active platform, and switching platforms inside one batch call does not finish in time).
# Usage: Tools/build.sh TARGET [release]
#   server-linux-arm64 | server-linux-x64   dedicated server (IL2CPP)  -> Builds/Server/linux-<arch>/
#   spike-mac                               arena player for the scripted runs -> Builds/Spike/mac/
#   game-mac | game-windows                 the game (menu first)       -> Builds/Game/<platform>/
# "release" drops the development build (no latency simulator, no debug symbols). Log: Logs/build-<target>.log.
set -euo pipefail
cd "$(dirname "$0")/.."
UNITY=${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/6000.5.0f1/Unity.app/Contents/MacOS/Unity}
TARGET=${1:?target}
RELEASE=()
if [ "${2:-}" = release ]; then RELEASE=(-ddaRelease); fi
case "$TARGET" in
  server-linux-arm64|server-linux-x64) PLATFORM=(-buildTarget Linux64 -standaloneBuildSubtarget Server) ;;
  spike-mac|game-mac) PLATFORM=(-buildTarget OSXUniversal -standaloneBuildSubtarget Player) ;;
  game-windows) PLATFORM=(-buildTarget Win64 -standaloneBuildSubtarget Player) ;;
  *) echo "unknown target $TARGET"; exit 2 ;;
esac
mkdir -p Logs
LOG="$PWD/Logs/build-$TARGET.log"
STATUS=0
"$UNITY" -batchmode -projectPath "$PWD" "${PLATFORM[@]}" \
  -executeMethod DreamDuelArena.Editor.BuildEntry.BuildFromCommandLine -ddaTarget "$TARGET" \
  ${RELEASE[@]+"${RELEASE[@]}"} -logFile "$LOG" || STATUS=$?
# Unity rewrites a few settings files while building; they are not part of the project change.
git checkout -- ProjectSettings/Physics2DSettings.asset ProjectSettings/ProjectSettings.asset \
  ProjectSettings/UnityConnectSettings.asset Assets/Settings 2>/dev/null || true
grep -E "^Build [a-z0-9-]+ \(|Build error|Build: |error CS" "$LOG" || true
exit "$STATUS"
