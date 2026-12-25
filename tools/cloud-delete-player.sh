#!/usr/bin/env bash
# Deletes the online data of a player who asked for it on the website (Q115, docs/online-data.md). The player gives the
# code that SETTINGS shows them, which nothing else keeps: the script lists the accounts of the game's Unity Cloud
# project, production's (U30), until it finds the one whose code it is (dotnet/CoveredLotCloud.Players), about 100
# accounts a second. Without --delete it changes nothing and says how the deletion stands: an account has the code; or
# the account is deleted, and its data is about to go; or nothing is online under the code any more, and then it prints
# the line to keep of the request, its date and its code (Q116). Players' ids are shown cut short, and nothing is
# written on this computer but the program it builds.
#
# With --delete it writes the player's request into two Private custom items, test-deletions and live-deletions, one for
# each of the game's modules (docs/live-server.md), and then deletes the account, so that the phone, when its player next
# opens an online page, starts with a new one. The data goes later: a token the phone was given before still reaches the
# modules for up to an hour, so the requests fall due after WAIT_SECONDS, and each module's function DeletePlayers, which
# the schedule calls at 35 minutes past each hour, then deletes what that module keeps of the player and closes its
# request. When the script stops on the way, run it again: it finds the account again and goes on.
#
# The UGS tool must already be signed in; this script never reads its login. Set UGS to the tool's path when it is not on
# PATH.
#
# Usage: tools/cloud-delete-player.sh <code> [--delete]
# Exit codes: 0 when it said how the deletion stands, or began it; 1 when a step failed; 2 on wrong arguments, or a text
# that is no player's code.
export LC_ALL=C LANG=C
set -euo pipefail

readonly SCRIPT_NAME=cloud-delete-player
readonly WORK=artifacts/local/cloud
readonly TOOL=dotnet/CoveredLotCloud.Players/bin/Release/net10.0/CoveredLotCloud.Players.dll
# The Private custom items of the open requests, one for each module (DeletionRequest.Item of dotnet/CoveredLotCloud and
# its OtherItem).
readonly REQUESTS_ITEMS=(test-deletions live-deletions)
# Twice the hour that a token of Unity's sign-in lives.
readonly WAIT_SECONDS=7200
# How many accounts one call of the UGS tool lists, and after how many of them the script says how far it is.
readonly ACCOUNTS_LISTED=100
readonly ACCOUNTS_TOLD=1000

usage() {
  echo "usage: tools/cloud-delete-player.sh <code> [--delete]" >&2
  exit 2
}
refuse() {
  echo "$SCRIPT_NAME: $1" >&2
  exit 1
}

if [ "$#" -lt 1 ] || [ "$#" -gt 2 ] || { [ "$#" -eq 2 ] && [ "$2" != --delete ]; }; then
  usage
fi

cd "$(dirname "${BASH_SOURCE[0]}")/.."
# shellcheck source=tools/cloud-test-player.sh
source tools/cloud-test-player.sh

mkdir -p "$WORK"
if ! (cd dotnet && dotnet build CoveredLotCloud.Players -c Release -nologo) > "$WORK/players-build.log" 2>&1; then
  tail -n 40 "$WORK/players-build.log" >&2
  refuse "dotnet/CoveredLotCloud.Players did not build"
fi
code="$(dotnet "$TOOL" read "$1")" || exit 2

# texts_of <member> <json>: the member's texts in the UGS tool's output, a line each.
texts_of() {
  grep -o "\"$1\": *\"[^\"]*\"" <<< "$2" | cut -d '"' -f 4 || true
}

# player_in <ids>: prints the one of the ids, a line each, that has the code, and nothing when none of them has.
player_in() {
  local status=0
  dotnet "$TOOL" find "$code" <<< "$1" || status=$?
  if [ "$status" -gt 1 ]; then
    refuse "dotnet/CoveredLotCloud.Players ended with $status"
  fi
}

# listed <what> <command>...: runs the UGS tool's command, which lists the what named, and prints what it lists.
listed() {
  local what="$1" output status=0
  shift
  output="$(ask "$@" -p "$project_id" --json)" || status=$?
  if [ "$status" -ne 0 ]; then
    head -n 3 <<< "$output" | sed -E 's/[A-Za-z0-9_-]{24,}/<id>/g' >&2
    refuse "could not list $what"
  fi
  printf '%s\n' "$output"
}

# account_with_the_code: prints the id of the account that has the code, and nothing when no account has.
account_with_the_code() {
  local page id next="" before="" seen=0
  while :; do
    page="$(listed "the accounts" "$ugs" player list -l "$ACCOUNTS_LISTED" ${next:+-n "$next"})" || exit 1
    id="$(player_in "$(texts_of id "$page")")" || exit 1
    before="$next"
    next="$(texts_of next "$page")"
    if [ -n "$id" ] || [ -z "$next" ]; then
      printf '%s' "$id"
      return
    fi
    if [ "$next" = "$before" ]; then
      refuse "the list of the accounts comes round to a page it gave before"
    fi
    seen=$((seen + ACCOUNTS_LISTED))
    if [ $((seen % ACCOUNTS_TOLD)) -eq 0 ]; then
      echo "$SCRIPT_NAME: looked through $seen accounts" >&2
    fi
  done
}

# open_request: prints the id of the player with the code whose request is open with any module, and nothing when none is.
open_request() {
  local item id
  for item in "${REQUESTS_ITEMS[@]}"; do
    id="$(open_request_in "$item")" || exit 1
    if [ -n "$id" ]; then
      printf '%s' "$id"
      return
    fi
  done
}

# open_request_in <item>: the same for the requests in the item.
open_request_in() {
  local page id next="" before=""
  while :; do
    page="$(listed "the open requests" "$ugs" cloud-save data custom get --custom-id "$1" --visibility private \
      -e "$ENVIRONMENT" ${next:+--after "$next"})" || exit 1
    id="$(player_in "$(texts_of key "$page")")" || exit 1
    before="$next"
    # The link to the next page ends in the key to start after.
    next="$(texts_of Next "$page")"
    next="${next##*after=}"
    if [ -n "$id" ] || [ -z "$next" ]; then
      printf '%s' "$id"
      return
    fi
    if [ "$next" = "$before" ]; then
      refuse "the list of the open requests comes round to a page it gave before"
    fi
  done
}

# request_deletion <id>: writes the player's request, which falls due after WAIT_SECONDS, for each module, over an earlier
# one of theirs.
request_deletion() {
  local due item
  due="$(($(date +%s) + WAIT_SECONDS))"
  for item in "${REQUESTS_ITEMS[@]}"; do
    quietly "$1" "$ugs" cloud-save data custom set --custom-id "$item" --key "$1" --value "{\"v\":1,\"due\":$due}" \
      --visibility private -p "$project_id" -e "$ENVIRONMENT" || return 1
  done
}

id="$(account_with_the_code)" || exit 1
if [ -n "$id" ] && [ "${2:-}" != --delete ]; then
  echo "$SCRIPT_NAME: the account $(mask "$id") has the code $code; run with --delete to delete it and its data"
  exit 0
fi
if [ -n "$id" ]; then
  request_deletion "$id" || refuse "the requests were not all written, and the account is not deleted; run it again"
  delete_account "$id" || refuse "the account is not deleted yet; run it again"
  echo "$SCRIPT_NAME: the account $(mask "$id") with the code $code is deleted, and its data goes within about three hours; then run it again without --delete"
  exit 0
fi
id="$(open_request)" || exit 1
if [ -n "$id" ]; then
  echo "$SCRIPT_NAME: the account $(mask "$id") with the code $code is deleted, and its data goes at 35 minutes past an hour, about three hours after it at the latest"
  exit 0
fi
echo "$SCRIPT_NAME: nothing is online under the code $code: no account has it, and no deletion of it is under way"
echo "$SCRIPT_NAME: to keep of the request: $(date -u +%F) $code"
