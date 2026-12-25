#!/usr/bin/env bash
# Fills the Daily Lot's hidden pool (Q99, Q182) in the production environment of the game's Unity Cloud project, the one
# the game is linked to in ProjectSettings.asset (U30): a board for each day from today (UTC) on, up to <days> days, that
# has none yet. The engine's generator, built at the engine commit the game is synced to (tools/engine-cli.sh), makes the
# boards by dotnet/CoveredLotCloud.Pool/daily-jam.plan.json under a pack id drawn at random for each run. The boards are
# made into a folder of their own in <pool-dir>, which must be outside every repository, and stay there. The engine builds
# a board from public inputs only, so that pack id is what keeps a board unknown until its day; it is never shown.
# dotnet/CoveredLotCloud.Pool checks each board. Through the UGS tool it then writes at zero each part of the figures that
# a day with a board lacks, into the Private custom item of the day's month (test-daily-figures-<yyyy-MM>, Q185); and for
# each new day the parts it lacks and then its board, into the Private custom item test-daily-pool, so no day already
# written changes. Then it reads every day back. With --dry-run it generates and checks the boards, and writes nothing.
# Nothing it prints holds a board or a run's pack id; a failed UGS call's output goes to <pool-dir>/ugs-errors.txt. It
# never runs in tools/check.sh. The UGS tool must already be signed in; this script never reads its login. Set UGS to the
# tool's path when it is not on PATH.
#
# With --duels first, as tools/duel-pool.sh gives it, it fills the duels' pool instead (docs/duel-server.md section 1),
# the same way and by the same plan, under a pack id of the duels' own: boards in numbered slots, 2,000 to the Private
# custom item test-duel-pool-<nnnn>, until at least <boards> are left to hand out. None may be a board of either pool.
# It writes at zero each part of the count that the item test-duel-pool-count lacks, then the new boards in the slots
# from the slots made on, reads them back, and only then raises the slots made, so that no duel gets a slot before its
# board is there. Run one fill of the duels' pool at a time: two would write the same new slots.
#
# With --live before all else it fills a pool of the players' module instead, whose items have "live-" in the place of
# "test-" (docs/live-server.md): dotnet/CoveredLotLive.Pool is the same tool, built with that module's names. Give it a
# <pool-dir> of its own. Players see these boards, so fill them only with the settings that are decided for them.
#
# Usage: tools/daily-pool.sh [--live] <engine-dir> <pool-dir> <days> [--dry-run]
#        tools/daily-pool.sh [--live] --duels <engine-dir> <pool-dir> <boards> [--dry-run]
# Exit codes: 0 the pool holds a board for every day asked for, or the boards asked for are left (with --dry-run: a
# checked board was made for each one it lacks); 1 a step failed, or the pool still lacks some; 2 bad arguments, or a
# pool folder inside a repository.
export LC_ALL=C LANG=C
set -euo pipefail

readonly ENVIRONMENT=production
readonly PLAN=dotnet/CoveredLotCloud.Pool/daily-jam.plan.json
readonly WORK=artifacts/local/daily-pool
ugs="${UGS:-ugs}"

usage() {
  echo "usage: tools/daily-pool.sh [--live] <engine-dir> <pool-dir> <days> [--dry-run]" >&2
  echo "       tools/daily-pool.sh [--live] --duels <engine-dir> <pool-dir> <boards> [--dry-run]" >&2
  exit 2
}
refuse() {
  echo "daily-pool: $1" >&2
  exit 1
}

tool_project=CoveredLotCloud.Pool
if [ "$#" -ge 1 ] && [ "$1" = --live ]; then
  tool_project=CoveredLotLive.Pool
  shift
fi
count_option=--days
if [ "$#" -ge 1 ] && [ "$1" = --duels ]; then
  count_option=--duel-boards
  shift
fi
dry_run=()
if [ "$#" -eq 4 ] && [ "$4" = --dry-run ]; then
  dry_run=(--dry-run)
elif [ "$#" -ne 3 ]; then
  usage
fi
engine="$1"
count="$3"
mkdir -p "$2"
pool_dir="$(cd "$2" && pwd)"
if git -C "$pool_dir" rev-parse --is-inside-work-tree > /dev/null 2>&1; then
  echo "daily-pool: $pool_dir is inside a git repository; the boards must stay outside every repository" >&2
  exit 2
fi

cd "$(dirname "${BASH_SOURCE[0]}")/.."
project_id="$(sed -n 's/^  cloudProjectId: \([0-9a-f-]*\)$/\1/p' ProjectSettings/ProjectSettings.asset)"
[ -n "$project_id" ] || refuse "ProjectSettings.asset names no cloud project"

# The .NET tool and the UGS tool are Windows programs on Windows: hand them Windows paths there.
native_path() {
  if command -v cygpath > /dev/null; then cygpath -m "$1"; else printf '%s' "$1"; fi
}
if [[ "$ugs" == */* ]]; then
  ugs="$(native_path "$ugs")"
fi

source tools/engine-cli.sh
build_engine_cli "$engine"

mkdir -p "$WORK"
if ! (cd dotnet && dotnet build "$tool_project" -c Release -nologo) > "$WORK/build.log" 2>&1; then
  tail -n 40 "$WORK/build.log" >&2
  refuse "dotnet/$tool_project did not build"
fi

dotnet "dotnet/$tool_project/bin/Release/net10.0/$tool_project.dll" --engine-cli "$(native_path "$(pwd)/$engine_cli")" --plan "$(native_path "$(pwd)/$PLAN")" \
  --pool-dir "$(native_path "$pool_dir")" "$count_option" "$count" --ugs "$ugs" --project-id "$project_id" \
  --environment "$ENVIRONMENT" "${dry_run[@]+"${dry_run[@]}"}"
