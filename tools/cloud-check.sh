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

readonly SCRIPT_NAME=cloud-check
readonly PLAYER_FILE=artifacts/local/cloud/test-player.txt
readonly LOG=artifacts/local/cloud/cloud-check.txt

cd "$(dirname "${BASH_SOURCE[0]}")/.."
# shellcheck source=tools/cloud-test-player.sh
source tools/cloud-test-player.sh

# delete_player <id>: deletes the player's board scores, then the account, and checks that each is gone.
delete_player() {
  local id="$1"
  purge_board_scores "$id" || return 1
  delete_account "$id" || return 1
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
