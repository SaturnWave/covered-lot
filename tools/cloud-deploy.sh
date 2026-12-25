#!/usr/bin/env bash
# Deploys one of the game's two Cloud Code modules, which are built from the same code (docs/live-server.md), to the
# production environment of the game's Unity Cloud project, the one the game is linked to in ProjectSettings.asset (Q115,
# Q171, Q182, U30): dotnet/CoveredLotCloud, the tests', or with --live dotnet/CoveredLotLive, the players', which the
# version in the store calls. A change goes to the tests' module first, and to the players' once the live check of the
# tests' module is green (tools/cloud-check.sh). With either go the files both need: the access rules
# cloud/players-cannot-reach-game-data.ac, cloud/players-cannot-close-leagues.ac, cloud/players-cannot-clean-duels.ac and
# cloud/players-cannot-delete-players.ac; and three schedules: the league's hourly cloud/close-leagues.sched
# (docs/league-server.md), the duels' cloud/clean-duels.sched (docs/duel-server.md) and the hourly
# cloud/delete-players.sched of the deletions asked for on the website (docs/online-data.md). Then each module's own: the
# triggers by which each schedule calls it, and with the tests' module the test board cloud/test-bracket.lb and its rule,
# cloud/players-cannot-write-scores.ac. It publishes the module for linux-x64 and zips the output into
# artifacts/local/cloud/<module>.ccm, shows the UGS tool's dry run, then deploys. It never passes --reconcile, so nothing
# else in the project changes. The UGS tool must already be signed in; this script never reads its login. Set UGS to the
# tool's path when it is not on PATH.
#
# Two limits of Unity's side shape the files. The board has no buckets: the UGS tool 2.1.0 sends a bucket size as a
# decimal, 30.0, and the Leaderboards service refuses anything but a whole number. The board's rule denies players every
# Leaderboards write (urn:ugs:leaderboards:*, as Unity's Leaderboards building block does): with only the add-score
# pattern of Unity's Cloud Code docs, a test player's own score write still went through, and the broad pattern denied it
# within a minute of its deploy. The rule on game data denies players every call on Cloud Save's custom items, which hold
# the Daily Lot's pool and figures (docs/daily-lot-server.md), on top of their Private access class; the modules reach
# them with their service token, which no player rule touches. The last three deny players the CloseLeagues, CleanDuels
# and DeletePlayers of every module, which only the schedules' triggers call.
#
# The UGS tool deploys a schedule and a trigger anew each time: Unity's Scheduler and Triggers keep no change of a
# config in place. The service account needs the roles Scheduler Configuration Editor and Triggers Configuration Editor
# for them.
#
# Usage: tools/cloud-deploy.sh [--live] [--dry-run]
# Exit codes: 0 when the deploy, or with --dry-run the dry run, succeeded; 1 otherwise; 2 on wrong arguments.
export LC_ALL=C LANG=C
set -euo pipefail

readonly ENVIRONMENT=production
ugs="${UGS:-ugs}"

shared_files=(cloud/players-cannot-reach-game-data.ac
  cloud/players-cannot-close-leagues.ac cloud/close-leagues.sched
  cloud/players-cannot-clean-duels.ac cloud/clean-duels.sched
  cloud/players-cannot-delete-players.ac cloud/delete-players.sched)
tests_files=(cloud/test-bracket.lb cloud/players-cannot-write-scores.ac
  cloud/close-leagues.tr cloud/clean-duels.tr cloud/delete-players.tr)
live_files=(cloud/close-leagues-live.tr cloud/clean-duels-live.tr cloud/delete-players-live.tr)

module=CoveredLotCloud
own_files=("${tests_files[@]}")
if [ "${1:-}" = --live ]; then
  module=CoveredLotLive
  own_files=("${live_files[@]}")
  shift
fi
dry_run=false
if [ "${1:-}" = --dry-run ]; then
  dry_run=true
  shift
fi
if [ "$#" -ne 0 ]; then
  echo "usage: tools/cloud-deploy.sh [--live] [--dry-run]" >&2
  exit 2
fi

cd "$(dirname "${BASH_SOURCE[0]}")/.."

project_id="$(sed -n 's/^  cloudProjectId: \([0-9a-f-]*\)$/\1/p' ProjectSettings/ProjectSettings.asset)"
if [ -z "$project_id" ]; then
  echo "cloud-deploy: ProjectSettings.asset names no cloud project" >&2
  exit 1
fi

# MSBuild and the UGS tool are Windows programs on Windows: hand them Windows paths there.
native_path() {
  if command -v cygpath > /dev/null; then cygpath -m "$1"; else printf '%s' "$1"; fi
}

archive="$(pwd)/artifacts/local/cloud/$module.ccm"
mkdir -p "$(dirname "$archive")"
rm -f "$archive"
(cd dotnet && dotnet publish "$module" -c Release -r linux-x64 --self-contained false -nologo \
  -p:ModuleArchive="$(native_path "$archive")")
if [ ! -f "$archive" ]; then
  echo "cloud-deploy: the publish made no module archive" >&2
  exit 1
fi

files=("$(native_path "$archive")" "${shared_files[@]}" "${own_files[@]}")
"$ugs" deploy "${files[@]}" -p "$project_id" -e "$ENVIRONMENT" --dry-run
if [ "$dry_run" = true ]; then
  exit 0
fi
"$ugs" deploy "${files[@]}" -p "$project_id" -e "$ENVIRONMENT"
echo "cloud-deploy: deployed $module to $ENVIRONMENT"
