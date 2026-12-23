#!/bin/sh
# LAUNCHER_TOKEN must be the EMU_LAUNCHER_TOKEN of data-sync/.env.
# Does not need root.
: "${LAUNCHER_TOKEN:?Set LAUNCHER_TOKEN}"
nohup node ./emu-worker-launcher.js >> log.txt 2>&1 &
