#!/bin/sh
# Starts the dedicated server with the log on stdout (docker logs). SERVER_ARGS is split on spaces on purpose.
set -eu
# shellcheck disable=SC2086
exec /opt/dream-duel-arena/DreamDuelArenaServer -batchmode -nographics -logFile - \
  -spike-role server -map "$MAP" -exit-on-finish $SERVER_ARGS
