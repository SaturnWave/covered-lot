#!/usr/bin/env bash
# The live check of the Cloud Code module against production (Q171, docs/unity-cloud-lead-part.md section 5), run on
# demand and never by tools/check.sh, because it makes a player in production. dotnet/CoveredLotCloud.Check makes an
# anonymous test player, writes its id to artifacts/local/cloud/test-player.txt before anything else, sends a won level's
# record and three the server must refuse, checks the answers, the player's Protected item and board score, checks that
# the player cannot write a score, and deletes the player's Cloud Save data. This script then deletes the player's board
# scores and, last, the account (the stats map's consequence 2), checks that each is gone, and removes the player file.
# The console log, artifacts/local/cloud/cloud-check.txt, shows the player's id cut short; the full id stays in the
# player file only, and no token is written anywhere. When the console could not delete the Cloud Save data, the
# account stays and so does the player file, which stops the next run: delete that player's data on the dashboard, then
# run with --delete-left-player. The UGS tool must already be signed in; set UGS to its path when it is not on PATH.
#
# Usage: tools/cloud-check.sh [--delete-left-player]
# Exit codes: 0 when every check held and the test player is deleted; 1 otherwise.
export LC_ALL=C LANG=C
set -euo pipefail

readonly ENVIRONMENT=production
readonly BOARD=test-bracket
readonly PLAYER_FILE=artifacts/local/cloud/test-player.txt
readonly LOG=artifacts/local/cloud/cloud-check.txt
ugs="${UGS:-ugs}"

cd "$(dirname "${BASH_SOURCE[0]}")/.."

project_id="$(sed -n 's/^  cloudProjectId: \([0-9a-f-]*\)$/\1/p' ProjectSettings/ProjectSettings.asset)"
if [ -z "$project_id" ]; then
  echo "cloud-check: ProjectSettings.asset names no cloud project" >&2
  exit 1
fi

# mask <id>: the id cut to its first four characters.
mask() {
  printf '%s...' "${1:0:4}"
}

# quietly <id> <command>...: runs the command and shows its output only when it fails, with the id cut short, since the
# UGS tool names the player in full.
quietly() {
  local id="$1" output status=0
  shift
  output="$("$@" 2>&1)" || status=$?
  if [ "$status" -ne 0 ]; then
    head -n 5 <<< "${output//$id/$(mask "$id")}" >&2
  fi
  return "$status"
}

# gone <what> <id> <command>...: succeeds when the command fails because what it asks for is not found. Any other
# failure, and a success, means that the data may still be there.
gone() {
  local what="$1" id="$2" output status=0
  shift 2
  output="$("$@" 2>&1)" || status=$?
  if [ "$status" -eq 0 ]; then
    echo "cloud-check: test player $(mask "$id") still has $what" >&2
    return 1
  fi
  if ! grep -q -E -i 'not ?found|404' <<< "$output"; then
    echo "cloud-check: could not tell whether $what of test player $(mask "$id") is gone:" >&2
    head -n 3 <<< "${output//$id/$(mask "$id")}" >&2
    return 1
  fi
}

# delete_player <id>: deletes the player's board scores, then the account, and checks that each is gone.
delete_player() {
  local id="$1"
  if ! quietly "$id" "$ugs" leaderboards scores purge "$id" -p "$project_id" -e "$ENVIRONMENT"; then
    echo "cloud-check: the board scores of test player $(mask "$id") were not purged" >&2
    return 1
  fi
  gone "a board score" "$id" "$ugs" leaderboards scores get "$BOARD" "$id" -p "$project_id" -e "$ENVIRONMENT" || return 1
  if ! quietly "$id" "$ugs" player delete "$id" -p "$project_id"; then
    echo "cloud-check: the account of test player $(mask "$id") was not deleted" >&2
    return 1
  fi
  gone "an account" "$id" "$ugs" player get "$id" -p "$project_id" || return 1
  echo "cloud-check: test player $(mask "$id"): board scores and account deleted"
}

if [ -f "$PLAYER_FILE" ]; then
  left="$(head -n 1 "$PLAYER_FILE")"
  if [ "${1:-}" != "--delete-left-player" ]; then
    echo "cloud-check: an earlier run left test player $(mask "$left") in $PLAYER_FILE; delete its Cloud Save data on the dashboard, then run with --delete-left-player" >&2
    exit 1
  fi
  delete_player "$left"
  rm -f "$PLAYER_FILE"
  exit 0
fi

mkdir -p "$(dirname "$LOG")"
status=0
(cd dotnet && dotnet run --project CoveredLotCloud.Check -c Release -v q -- \
  --project-id "$project_id" --player-file "../$PLAYER_FILE") 2>&1 | tee "$LOG" || status=$?

if [ ! -f "$PLAYER_FILE" ]; then
  echo "cloud-check: no test player was made (see $LOG)" >&2
  exit 1
fi
id="$(head -n 1 "$PLAYER_FILE")"
if [ "$status" -ne 0 ] && [ "$status" -ne 1 ]; then
  echo "cloud-check: the check ended with $status, and test player $(mask "$id") may still hold Cloud Save data, so its account stays; delete its data on the dashboard, then run with --delete-left-player" >&2
  exit 1
fi

delete_player "$id"
rm -f "$PLAYER_FILE"
if [ "$status" -ne 0 ]; then
  echo "cloud-check: some checks failed (see $LOG)" >&2
  exit 1
fi
echo "cloud-check: green"
