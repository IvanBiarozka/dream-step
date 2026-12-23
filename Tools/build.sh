#!/bin/bash
# Builds a player with the editor already on the right platform (Addressables builds map content for the
# active platform, and switching platforms inside one batch call does not finish before the build).
# Usage: Tools/build.sh spike-mac | game-mac | server-linux-arm64
# Output: Builds/Spike/mac, Builds/Game/mac, Builds/Spike/linux-arm64-server. Log: Logs/build-<target>.log.
set -euo pipefail
cd "$(dirname "$0")/.."
UNITY=${UNITY_EDITOR:-/Applications/Unity/Hub/Editor/6000.5.0f1/Unity.app/Contents/MacOS/Unity}
TARGET=${1:?target}
case "$TARGET" in
  spike-mac) ARGS=(-buildTarget OSXUniversal -standaloneBuildSubtarget Player
    -executeMethod DreamDuelArena.Editor.SpikeTools.BuildMacPlayer) ;;
  game-mac) ARGS=(-buildTarget OSXUniversal -standaloneBuildSubtarget Player
    -executeMethod DreamDuelArena.Editor.MenuTools.BuildMacGame) ;;
  server-linux-arm64) ARGS=(-buildTarget Linux64 -standaloneBuildSubtarget Server
    -executeMethod DreamDuelArena.Editor.SpikeTools.BuildLinuxArm64Server) ;;
  *) echo "unknown target $TARGET"; exit 2 ;;
esac
mkdir -p Logs
LOG="$PWD/Logs/build-$TARGET.log"
"$UNITY" -batchmode -projectPath "$PWD" "${ARGS[@]}" -quit -logFile "$LOG" || true
# Unity rewrites a few settings files while building; they are not part of the project change.
git checkout -- ProjectSettings/Physics2DSettings.asset ProjectSettings/ProjectSettings.asset \
  ProjectSettings/UnityConnectSettings.asset Assets/Settings 2>/dev/null || true
grep -E "Spike build|Game build|Spike build error|error CS" "$LOG" || { echo "no build result in $LOG"; exit 1; }
grep -qE "build .*: Succeeded|Game build: Succeeded" "$LOG"
