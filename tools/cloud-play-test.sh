#!/usr/bin/env bash
# The game's sign-in, end to end against production (Q171, docs/unity-cloud-lead-part.md section 3), run on demand and
# never by tools/check.sh, because it makes a player in production. Under each culture the Unity tests run in, it runs
# the PlayMode test assembly CoveredLot.Tests.Online through `unity test`, with COVEREDLOT_ONLINE_TEST naming the folder
# that the test and this script share, artifacts/local/cloud/online-test. The test signs in a new anonymous player as
# the game will and writes its id to player.txt there before anything else, sends form A's Level 1 won along its par
# path and checks the module's answer. Then, whether that passed or not, it deletes the player's Cloud Save data through
# the module's DeleteMyData and asks for the board's part with board-purge-wanted. This script shows that the player
# holds no Cloud Save item, purges its board scores and shows them gone, and answers board-purged, or
# board-purge-failed when it could not; only then does the test delete the account, last (the stats map's consequence
# 2), with DeleteAccountAsync, as the phone will. Once Unity ends, the script shows that nothing of the player is left,
# the account included, removes the player file, and reads the run's report. When the account may still be there, the
# player file stays and stops the next run: run with --delete-left-player, which deletes what is left in the same order
# once the Cloud Save data is gone (delete that on the dashboard when it is not). Each run's console output, report and
# editor log go to artifacts/local/cloud/Online-<culture>.cli.txt, .xml and .log. This script's own output shows the
# player's id cut short, the full id stays in the player file only, and no token is written anywhere. The Unity editor
# must be closed, and the UGS tool signed in.
#
# Usage: tools/cloud-play-test.sh [--delete-left-player]
# Exit codes: 0 when every check held and each test player is deleted; 1 otherwise; 2 when Temp/UnityLockfile exists.
export LC_ALL=C LANG=C
set -euo pipefail

readonly SCRIPT_NAME=cloud-play-test
readonly CULTURES=(tr-TR sv-SE)
readonly TEST_ASSEMBLY=CoveredLot.Tests.Online
readonly TEST_CASE=A_new_player_signs_in_and_the_module_accepts_its_won_level
readonly RUNS_DIR=artifacts/local/cloud
readonly FOLDER="$RUNS_DIR/online-test"
readonly PLAYER_FILE="$FOLDER/player.txt"
readonly WANTED_FILE="$FOLDER/board-purge-wanted"
readonly PURGED_FILE="$FOLDER/board-purged"
readonly FAILED_FILE="$FOLDER/board-purge-failed"
readonly LOCK_FILE=Temp/UnityLockfile
# As tools/check.sh gives each run after its first: the project is imported already.
readonly UNITY_TIMEOUT_SECONDS=1800
# How often the script looks for the test's ask while Unity runs.
readonly POLL_SECONDS=2

cd "$(dirname "${BASH_SOURCE[0]}")/.."
repo_root="$(pwd -W 2>/dev/null || pwd)"
# shellcheck source=tools/cloud-test-player.sh
source tools/cloud-test-player.sh

# answer_ask <unity pid>: while Unity runs, waits for the test's ask for the board's part and answers it once.
answer_ask() {
  local unity_pid="$1" id
  while kill -0 "$unity_pid" 2> /dev/null; do
    if [ -f "$WANTED_FILE" ]; then
      id="$(head -n 1 "$PLAYER_FILE")"
      if no_cloud_save_items "$id" && purge_board_scores "$id"; then
        echo "$SCRIPT_NAME: test player $(mask "$id"): no Cloud Save item and no board score left, so the test may delete the account"
        : > "$PURGED_FILE"
      else
        : > "$FAILED_FILE"
      fi
      return 0
    fi
    sleep "$POLL_SECONDS"
  done
}

# report_passed <report>: succeeds when the NUnit report shows a passed run with nothing failed, inconclusive or
# skipped, and the sign-in test among its passed tests.
report_passed() {
  local report="$1" run_line
  run_line="$(grep -o -E '<test-run [^>]*>' "$report" | head -n 1)" || return 1
  [[ "$run_line" == *' result="Passed"'* && "$run_line" == *' failed="0"'* &&
    "$run_line" == *' inconclusive="0"'* && "$run_line" == *' skipped="0"'* ]] || return 1
  grep -q -E "<test-case [^>]* name=\"$TEST_CASE\"[^>]* result=\"Passed\"" "$report"
}

# run_under <culture>: one run of the sign-in test under the culture. Fails when Unity, the report or a check fails;
# removes the player file only once nothing of the player is left.
run_under() {
  local culture="$1"
  local run="Online-$culture" status=0 unity_pid id
  local report="$RUNS_DIR/$run.xml" log="$RUNS_DIR/$run.log" cli="$RUNS_DIR/$run.cli.txt"
  mkdir -p "$FOLDER"
  rm -f "$WANTED_FILE" "$PURGED_FILE" "$FAILED_FILE" "$FOLDER"/*.part "$report" "$log" "$cli"
  COVEREDLOT_ONLINE_TEST="$repo_root/$FOLDER" PUZZLE_TEST_CULTURE="$culture" unity test . --mode PlayMode \
    --output "$repo_root/$report" --timeout "$UNITY_TIMEOUT_SECONDS" --no-banner \
    -- -logFile "$repo_root/$log" -assemblyNames "$TEST_ASSEMBLY" > "$cli" 2>&1 &
  unity_pid=$!
  answer_ask "$unity_pid"
  wait "$unity_pid" || status=$?

  if [ ! -f "$PLAYER_FILE" ]; then
    echo "$SCRIPT_NAME: the $run run made no test player (Unity's exit code $status); see $cli and $log" >&2
    return 1
  fi
  id="$(head -n 1 "$PLAYER_FILE")"
  if ! account_gone "$id"; then
    echo "$SCRIPT_NAME: the $run run left test player $(mask "$id") in $PLAYER_FILE (see $cli and $log); run with --delete-left-player" >&2
    return 1
  fi
  no_cloud_save_items "$id" || return 1
  gone "a board score" "$id" "$ugs" leaderboards scores get "$BOARD" "$id" -p "$project_id" -e "$ENVIRONMENT" || return 1
  rm -f "$PLAYER_FILE"
  echo "$SCRIPT_NAME: test player $(mask "$id"): nothing left, the account included"

  if [ "$status" -ne 0 ] || ! report_passed "$report"; then
    echo "$SCRIPT_NAME: the $run run did not pass (Unity's exit code $status); see $report and $log" >&2
    return 1
  fi
  echo "$SCRIPT_NAME: the $run run passed"
}

# delete_left_player <id>: deletes what an earlier run left of the player in the phone's order, once its Cloud Save data
# is gone: its board scores, then its account, unless the test deleted that already.
delete_left_player() {
  local id="$1"
  if ! no_cloud_save_items "$id"; then
    echo "$SCRIPT_NAME: delete the Cloud Save data of test player $(mask "$id") on the dashboard, then run with --delete-left-player again" >&2
    return 1
  fi
  purge_board_scores "$id" || return 1
  if "$ugs" player get "$id" -p "$project_id" > /dev/null 2>&1; then
    delete_account "$id" || return 1
  elif ! account_gone "$id"; then
    return 1
  fi
  echo "$SCRIPT_NAME: test player $(mask "$id"): nothing left, the account included"
}

if [ -e "$LOCK_FILE" ]; then
  echo "$SCRIPT_NAME: $LOCK_FILE exists: close the Unity editor, or delete the file when no editor has the project open" >&2
  exit 2
fi

if [ -f "$PLAYER_FILE" ]; then
  left="$(head -n 1 "$PLAYER_FILE")"
  if [ "${1:-}" != "--delete-left-player" ]; then
    echo "$SCRIPT_NAME: an earlier run left test player $(mask "$left") in $PLAYER_FILE; run with --delete-left-player" >&2
    exit 1
  fi
  delete_left_player "$left"
  rm -f "$PLAYER_FILE"
  exit 0
fi

for culture in "${CULTURES[@]}"; do
  run_under "$culture"
done
echo "$SCRIPT_NAME: green"
