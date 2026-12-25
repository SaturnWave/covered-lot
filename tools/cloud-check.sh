#!/usr/bin/env bash
# The live check of the tests' Cloud Code module against production (Q171, docs/unity-cloud-lead-part.md section 5; the
# Daily Lot's, docs/daily-lot-server.md section 4; the league's, docs/league-server.md section 8; the duels',
# docs/duel-server.md section 12), the check of the players' module (docs/live-server.md), the bots' run (the Daily Lot
# note's section 3) and the duel bots' and the friend duels' runs (the duels note's section 12), run on demand and never
# by tools/check.sh, because they make players in production. dotnet/CoveredLotCloud.Check makes anonymous test players
# and writes each one's id to artifacts/local/cloud/test-player.txt, a line each, before it uses the player. In the live
# check, the first player sends a won level's record and four the server must refuse, checks the answers, its Protected
# item and board score, and that it can write no score and reach no game data, and calls a function and a module that
# are not there, which must be refused in the way that tells the phone that the game is too old
# (docs/server-versions.md); then it opens today's test board, sends the par path's win twice at once and copies the
# server must refuse, and keeps copies of its progress, as two linked phones do (docs/play-games.md); a second player
# sends records the server must refuse before and after it opens the day; and two more meet the league: one with no
# daily, one that wins today's board, joins, leaves and is deleted; and two more duel: the first opens a duel and plays
# it first, the second takes its result, and both see the result, their changed ratings and each other's replay, and the
# rating board without themselves on it, and say a ready-made line to each other, while neither reaches the duel's item
# nor the first its own duel record, nor may it call the duels' hourly cleanup; and the last two play a friend duel by
# its code, and then the one who opened it deletes its data with a duel in every stage, which the other sees withdrawn.
# With --duels, the program runs the two duels' steps alone. With --live, one player instead tries the players' module
# by calls that open no day and no duel and change none of the players' figures, and sees that what the two modules keep
# of it is apart: run it after a deploy of that module (tools/cloud-deploy.sh --live). With --bots <count>, that many
# players instead play today's test board with the engine's planner bots and send their attempts, the day's figures must
# grow by exactly theirs, and each joins this week's and this month's league. With --duel-bots <count>, that many
# players play rated duels against each other as the same bots, all at once and then one after another, and every answer
# must fit all the answers before it; it takes about three boards for each player from the duels' test pool
# (tools/duel-pool.sh fills it). With --friend-duels <count>, two players play that many friend duels, so that their
# deletion shows how long that of a long duel record takes; it takes a board for each duel. In each case the program
# then deletes every player's Cloud Save data; the day's figures keep their counts, which are counts only, in the test
# pool's figures. This script then checks that no item of the duels is left, whose ids the program writes to
# artifacts/local/cloud/duel-items.txt, a line each, and that each player's duel record is gone, deletes the players'
# board scores and, last, the accounts (the stats map's consequence 2), checks that each is gone, and takes each
# player's line out of the player file. A duel's item that is left goes in the hourly cleanup, 30 days after the duel
# ended. The console log, artifacts/local/cloud/cloud-check.txt, cloud-duels.txt, cloud-live.txt, cloud-bots.txt,
# cloud-duel-bots.txt or cloud-friend-duels.txt, shows each player's id cut short and no board's text; the full ids stay
# in the player file only. When a player may still hold Cloud Save data, its line and its account stay, which stops the
# next run: run with --delete-left-player, which deletes what is left of each player once its Cloud Save data is gone
# (delete that on the dashboard when it is not). Today's test board must be in the pool (tools/daily-pool.sh). The UGS
# tool must already be signed in; set UGS to its path when it is not on PATH.
#
# With --bots <count> --keep-for-close, a run in which every expectation held, and whose first bot signs in again with
# its session token as the close will, keeps its bots for their week's close instead of deleting them:
# artifacts/local/cloud/league-close.json holds each bot's id, its session token and the week's result its standings
# gave it, and league-close-players.txt holds the ids; both are ignored by git, and these are the only tokens a run
# writes, test players' only. Once the week is final, from the Tuesday after it at 00:00 UTC, --league-close signs each
# kept bot in again, checks that its week's close gives it that result, and deletes it as above; then both files go. A
# close that could not sign in every kept bot keeps them all, to run again. While bots are kept, a live check or a bots'
# run that starts in their week is refused, since its league steps would join that week and change the bots' standings;
# from the Monday after it, at 00:00 UTC, its players join the next week. The duels and the check of the players' module
# join no league, so --duels, --live, --duel-bots and --friend-duels run in any week.
#
# Usage: tools/cloud-check.sh [--duels | --live | --bots <count> [--keep-for-close] | --duel-bots <count> |
#        --friend-duels <count>] | --league-close | --delete-left-player
# Exit codes: 0 when every check held and each test player is deleted or kept for its close; 1 otherwise; 2 on wrong
# arguments.
export LC_ALL=C LANG=C
set -euo pipefail

readonly SCRIPT_NAME=cloud-check
readonly PLAYER_FILE=artifacts/local/cloud/test-player.txt
readonly DUEL_ITEM_FILE=artifacts/local/cloud/duel-items.txt
readonly CLOSE_FILE=artifacts/local/cloud/league-close.json
readonly CLOSE_PLAYER_FILE=artifacts/local/cloud/league-close-players.txt
readonly USAGE="usage: tools/cloud-check.sh [--duels | --live | --bots <count> [--keep-for-close] | --duel-bots <count> | --friend-duels <count>] | --league-close | --delete-left-player"
# The most players or items cleared at once, each by the UGS tool's calls one after another.
readonly CLEARED_AT_ONCE=10

cd "$(dirname "${BASH_SOURCE[0]}")/.."
# shellcheck source=tools/cloud-test-player.sh
source tools/cloud-test-player.sh

# delete_player <id>: checks that the program's DeleteMyData took the player's duel record, then deletes their board
# scores and the account, and checks that each is gone.
delete_player() {
  local id="$1"
  no_duel_record "$id" || return 1
  purge_board_scores "$id" || return 1
  delete_account "$id" || return 1
  echo "$SCRIPT_NAME: test player $(mask "$id"): no duel record left, board scores and account deleted"
}

# clear_one <function> <id>: runs the function on the id and shows what it printed in one piece, since others run
# beside it.
clear_one() {
  local output status=0
  output="$("$1" "$2" 2>&1)" || status=$?
  if [ "$status" -ne 0 ]; then
    printf '%s\n' "$output" >&2
  elif [ -n "$output" ]; then
    printf '%s\n' "$output"
  fi
  return "$status"
}

# clear_each <function> <file> <next step>: runs the function on each id in the file, CLEARED_AT_ONCE of them at a time,
# keeps in the file only the ids it failed on, and removes the file when it failed on none. Fails, naming the next step,
# when it failed on any.
clear_each() {
  local clear="$1" file="$2" next="$3" id start index
  local ids=() left=() running=()
  mapfile -t ids < <(grep . "$file")
  for ((start = 0; start < ${#ids[@]}; start += CLEARED_AT_ONCE)); do
    running=()
    for id in "${ids[@]:start:CLEARED_AT_ONCE}"; do
      clear_one "$clear" "$id" &
      running+=("$!")
    done
    for index in "${!running[@]}"; do
      if ! wait "${running[index]}"; then
        left+=("${ids[start + index]}")
      fi
    done
  done
  if [ "${#left[@]}" -eq 0 ]; then
    rm -f "$file"
    return 0
  fi
  printf '%s\n' "${left[@]}" > "$file"
  echo "$SCRIPT_NAME: ${#left[@]} left in $file; $next" >&2
  return 1
}

# no_duel_items: succeeds when no item of the run's duels is left, now that every player of the run deleted their data,
# and when the run made none.
no_duel_items() {
  local made
  if [ ! -f "$DUEL_ITEM_FILE" ]; then
    return 0
  fi
  made="$(grep -c . "$DUEL_ITEM_FILE")"
  clear_each no_duel_item "$DUEL_ITEM_FILE" "the hourly cleanup deletes a duel 30 days after it ended" || return 1
  echo "$SCRIPT_NAME: none of the $made items of the run's duels and codes is left"
}

# refuse_kept_week: exits with 1 when an earlier run keeps bots for the close of the week that is this one in UTC, or of
# a week the close file does not name in its shape, since this run's league steps would join that week. Reads only the
# week from the close file, never its tokens.
refuse_kept_week() {
  local kept_week this_week
  if [ ! -f "$CLOSE_FILE" ]; then
    return 0
  fi
  kept_week=$(grep -o '"week": *"[0-9]\{4\}-[0-9]\{2\}-[0-9]\{2\}"' "$CLOSE_FILE" | grep -o '[0-9]\{4\}-[0-9]\{2\}-[0-9]\{2\}' || true)
  this_week=$(date -u -d "$(date -u +%F) -$(( $(date -u +%u) - 1 )) days" +%F)
  if [ -z "$kept_week" ] || [ "$kept_week" = "$this_week" ]; then
    echo "$SCRIPT_NAME: an earlier run keeps bots for the close of the week of ${kept_week:-(unread)}, which this run's league steps would join; run from the Monday after it, at 00:00 UTC" >&2
    exit 1
  fi
}

# run_check <log> <argument>...: runs the program with the project, the player file, a new item file and the arguments,
# its output shown and kept in the log, and sets status to its exit code.
run_check() {
  local log="$1"
  shift
  mkdir -p "$(dirname "$log")"
  rm -f "$DUEL_ITEM_FILE"
  status=0
  (cd dotnet && dotnet run --project CoveredLotCloud.Check -c Release -v q -- \
    --project-id "$project_id" --player-file "../$PLAYER_FILE" --item-file "../$DUEL_ITEM_FILE" "$@") 2>&1 | tee "$log" || status=$?
}

# close_league: the week's close of the bots an earlier run kept, then their deletion. The kept bots' accounts go only
# when the program signed every one of them in again and deleted its Cloud Save data.
close_league() {
  if [ ! -f "$CLOSE_FILE" ] || [ ! -f "$CLOSE_PLAYER_FILE" ]; then
    echo "$SCRIPT_NAME: no run keeps test players for a week's close" >&2
    exit 1
  fi
  run_check artifacts/local/cloud/cloud-close.txt --league-close "../$CLOSE_FILE"
  if [ "$status" -ne 0 ] && [ "$status" -ne 1 ]; then
    echo "$SCRIPT_NAME: the close ended with $status, and the kept test players may still hold Cloud Save data, so they stay kept; run with --league-close again" >&2
    exit 1
  fi
  if ! clear_each delete_player "$CLOSE_PLAYER_FILE" "run with --league-close again"; then
    exit 1
  fi
  rm -f "$CLOSE_FILE"
  if [ "$status" -ne 0 ]; then
    echo "$SCRIPT_NAME: some checks of the close failed (see artifacts/local/cloud/cloud-close.txt)" >&2
    exit 1
  fi
  echo "$SCRIPT_NAME: the week's close is green, and its test players are deleted"
  exit 0
}

usage_error() {
  echo "$USAGE" >&2
  exit 2
}

run_arguments=()
log=artifacts/local/cloud/cloud-check.txt
delete_left=false
keep=false
joins_league=true
case "$#" in
  0) ;;
  1)
    case "$1" in
      --delete-left-player) delete_left=true ;;
      --league-close) close_league ;;
      --duels)
        run_arguments=(--only duels)
        log=artifacts/local/cloud/cloud-duels.txt
        joins_league=false
        ;;
      --live)
        run_arguments=(--only players-module)
        log=artifacts/local/cloud/cloud-live.txt
        joins_league=false
        ;;
      *) usage_error ;;
    esac
    ;;
  2 | 3)
    run_arguments=("$1" "$2")
    case "$1" in
      --bots) log=artifacts/local/cloud/cloud-bots.txt ;;
      --duel-bots)
        log=artifacts/local/cloud/cloud-duel-bots.txt
        joins_league=false
        ;;
      --friend-duels)
        log=artifacts/local/cloud/cloud-friend-duels.txt
        joins_league=false
        ;;
      *) usage_error ;;
    esac
    if [ "$#" -eq 3 ]; then
      if [ "$1" != --bots ] || [ "$3" != --keep-for-close ]; then
        usage_error
      fi
      if [ -f "$CLOSE_FILE" ] || [ -f "$CLOSE_PLAYER_FILE" ]; then
        echo "$SCRIPT_NAME: an earlier run keeps test players for a week's close; run with --league-close once that week is final" >&2
        exit 1
      fi
      keep=true
      run_arguments+=(--close-file "../$CLOSE_FILE")
    fi
    ;;
  *) usage_error ;;
esac

if [ -f "$PLAYER_FILE" ]; then
  if [ "$delete_left" != true ]; then
    echo "$SCRIPT_NAME: an earlier run left $(grep -c . "$PLAYER_FILE" || true) test player(s) in $PLAYER_FILE; run with --delete-left-player" >&2
    exit 1
  fi
  clear_each delete_left_player "$PLAYER_FILE" "run with --delete-left-player"
  exit 0
fi
if [ "$delete_left" = true ]; then
  echo "$SCRIPT_NAME: no earlier run left a test player"
  exit 0
fi

if [ "$joins_league" = true ]; then
  refuse_kept_week
fi
run_check "$log" ${run_arguments[@]+"${run_arguments[@]}"}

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

if [ "$keep" = true ] && [ -f "$CLOSE_FILE" ]; then
  # The program wrote the close file, so it kept every bot's Cloud Save data: the bots wait for their week's close.
  mv "$PLAYER_FILE" "$CLOSE_PLAYER_FILE"
  if [ "$status" -ne 0 ]; then
    echo "$SCRIPT_NAME: some checks failed (see $log), and the bots stay kept; run with --league-close once their week is final" >&2
    exit 1
  fi
  echo "$SCRIPT_NAME: green; the bots stay kept for their week's close: run with --league-close once that week is final"
  exit 0
fi
duel_items_left=false
no_duel_items || duel_items_left=true
clear_each delete_player "$PLAYER_FILE" "run with --delete-left-player"
if [ "$duel_items_left" = true ]; then
  echo "$SCRIPT_NAME: the run's duels left items behind (see $DUEL_ITEM_FILE)" >&2
  exit 1
fi
if [ "$status" -ne 0 ]; then
  echo "$SCRIPT_NAME: some checks failed (see $log)" >&2
  exit 1
fi
echo "$SCRIPT_NAME: green"
