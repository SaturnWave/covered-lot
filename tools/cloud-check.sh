#!/usr/bin/env bash
# The live check of the Cloud Code module against production (Q171, docs/unity-cloud-lead-part.md section 5; the Daily
# Lot's, docs/daily-lot-server.md section 4) and the bots' run (that note's section 3), run on demand and never by
# tools/check.sh, because they make players in production. dotnet/CoveredLotCloud.Check makes anonymous test players and
# writes each one's id to artifacts/local/cloud/test-player.txt, a line each, before it uses the player. In the live
# check, the first player sends a won level's record and four the server must refuse, checks the answers, its Protected
# item and board score, and that it can write no score and reach no game data; then it opens today's test board, sends
# the par path's win twice at once and copies the server must refuse; and a second player sends records the server must
# refuse before and after it opens the day. With --bots <count>, that many players instead play today's test board with
# the engine's planner bots and send their attempts, and the day's figures must grow by exactly theirs. Either way the
# program then deletes every player's Cloud Save data; the day's figures keep their counts, which are counts only, in
# the test pool's figures. This script then deletes each player's board scores and, last, the account (the stats map's
# consequence 2), checks that each is gone, and takes the player's line out of the player file. The console log,
# artifacts/local/cloud/cloud-check.txt or cloud-bots.txt, shows each player's id cut short and no board's text; the
# full ids stay in the player file only, and no token is written anywhere. When a player may still hold Cloud Save
# data, its line and its account stay, which stops the next run: run with --delete-left-player, which deletes what is
# left of each player once its Cloud Save data is gone (delete that on the dashboard when it is not). Today's test
# board must be in the pool (tools/daily-pool.sh). The UGS tool must already be signed in; set UGS to its path when it
# is not on PATH.
#
# Usage: tools/cloud-check.sh [--bots <count>] | --delete-left-player
# Exit codes: 0 when every check held and each test player is deleted; 1 otherwise; 2 on wrong arguments.
export LC_ALL=C LANG=C
set -euo pipefail

readonly SCRIPT_NAME=cloud-check
readonly PLAYER_FILE=artifacts/local/cloud/test-player.txt
readonly USAGE="usage: tools/cloud-check.sh [--bots <count>] | --delete-left-player"

cd "$(dirname "${BASH_SOURCE[0]}")/.."
# shellcheck source=tools/cloud-test-player.sh
source tools/cloud-test-player.sh

# delete_player <id>: deletes the player's board scores, then the account, and checks that each is gone.
delete_player() {
  local id="$1"
  purge_board_scores "$id" || return 1
  delete_account "$id" || return 1
  echo "$SCRIPT_NAME: test player $(mask "$id"): board scores and account deleted"
}

# delete_each <function>: runs the function on each id in the player file, in order, keeps in the file only the ids it
# failed on, and removes the file when it failed on none. Fails when it failed on any.
delete_each() {
  local delete="$1" id
  local ids=() left=()
  mapfile -t ids < "$PLAYER_FILE"
  for id in ${ids[@]+"${ids[@]}"}; do
    if [ -n "$id" ] && ! "$delete" "$id"; then
      left+=("$id")
    fi
  done
  if [ "${#left[@]}" -eq 0 ]; then
    rm -f "$PLAYER_FILE"
    return 0
  fi
  printf '%s\n' "${left[@]}" > "$PLAYER_FILE"
  echo "$SCRIPT_NAME: ${#left[@]} test player(s) left in $PLAYER_FILE; run with --delete-left-player" >&2
  return 1
}

run_arguments=()
log=artifacts/local/cloud/cloud-check.txt
delete_left=false
case "$#" in
  0) ;;
  1)
    if [ "$1" != --delete-left-player ]; then
      echo "$USAGE" >&2
      exit 2
    fi
    delete_left=true
    ;;
  2)
    if [ "$1" != --bots ]; then
      echo "$USAGE" >&2
      exit 2
    fi
    run_arguments=(--bots "$2")
    log=artifacts/local/cloud/cloud-bots.txt
    ;;
  *)
    echo "$USAGE" >&2
    exit 2
    ;;
esac

if [ -f "$PLAYER_FILE" ]; then
  if [ "$delete_left" != true ]; then
    echo "$SCRIPT_NAME: an earlier run left $(grep -c . "$PLAYER_FILE" || true) test player(s) in $PLAYER_FILE; run with --delete-left-player" >&2
    exit 1
  fi
  delete_each delete_left_player
  exit 0
fi
if [ "$delete_left" = true ]; then
  echo "$SCRIPT_NAME: no earlier run left a test player"
  exit 0
fi

mkdir -p "$(dirname "$log")"
status=0
(cd dotnet && dotnet run --project CoveredLotCloud.Check -c Release -v q -- \
  --project-id "$project_id" --player-file "../$PLAYER_FILE" ${run_arguments[@]+"${run_arguments[@]}"}) 2>&1 | tee "$log" || status=$?

if [ ! -f "$PLAYER_FILE" ]; then
  if [ "$status" -eq 2 ]; then
    echo "$SCRIPT_NAME: the check refused the arguments; $USAGE" >&2
    exit 2
  fi
  echo "$SCRIPT_NAME: no test player was made (see $log)" >&2
  exit 1
fi
if [ "$status" -ne 0 ] && [ "$status" -ne 1 ]; then
  echo "$SCRIPT_NAME: the run ended with $status, and its test players may still hold Cloud Save data, so their accounts stay; run with --delete-left-player" >&2
  exit 1
fi

delete_each delete_player
if [ "$status" -ne 0 ]; then
  echo "$SCRIPT_NAME: some checks failed (see $log)" >&2
  exit 1
fi
echo "$SCRIPT_NAME: green"
