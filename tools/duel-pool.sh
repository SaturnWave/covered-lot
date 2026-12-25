#!/usr/bin/env bash
# Fills the duels' pool (docs/duel-server.md section 1) in the production environment of the game's Unity Cloud project:
# boards in numbered slots, until at least <boards> are left to hand out. It is tools/daily-pool.sh's duels mode, which
# says how, and the same rules hold: the boards stay in a folder of their own in <pool-dir>, outside every repository;
# nothing it prints holds a board or a run's pack id; it never runs in tools/check.sh; and the UGS tool must already be
# signed in. Run one fill at a time. With --live it fills the pool of the players' module (docs/live-server.md).
#
# Usage: tools/duel-pool.sh [--live] <engine-dir> <pool-dir> <boards> [--dry-run]
# Exit codes: 0 the boards asked for are left (with --dry-run: a checked board was made for each one it lacks); 1 a step
# failed, or the pool still lacks some; 2 bad arguments, or a pool folder inside a repository.
export LC_ALL=C LANG=C
set -euo pipefail

live=()
if [ "${1:-}" = --live ]; then
  live=(--live)
  shift
fi
exec bash "$(dirname "${BASH_SOURCE[0]}")/daily-pool.sh" "${live[@]+"${live[@]}"}" --duels "$@"
