#!/usr/bin/env bash
# What tools/cloud-check.sh and tools/cloud-play-test.sh share about a test player in production (Q171), and
# tools/cloud-delete-player.sh about a player who asked on the website that their data be deleted (Q115): each sources
# this file from the repository root, after it set SCRIPT_NAME, the name its messages start with. It names the
# environment and the test board, finds the UGS tool (set UGS to its path when it is not on PATH) and the project, and
# defines the checks and deletions of a player's data, a test player's in the order the phone deletes it: its Cloud Save
# data first, then its board scores, its account last (the stats map's consequence 2). The UGS tool names a player in
# full, so every output these functions show has the player's id cut short. It is meant to be sourced, not run.
export LC_ALL=C LANG=C

readonly ENVIRONMENT=production
readonly BOARD=test-bracket
# The Cloud Save access classes the UGS tool lists: the modules write Protected items, a player may write the other two,
# and the modules write no Private item, which the tool cannot list.
readonly CLOUD_SAVE_VISIBILITIES=(default protected public)
# The start of the names of the Private custom items that hold a player's duel records, one of each of the game's modules,
# before the player's id (DuelItems.PlayerPrefix of dotnet/CoveredLotCloud and dotnet/CoveredLotLive).
readonly DUEL_PLAYER_ITEMS=(test-duel-player- live-duel-player-)
# The most times a command of the UGS tool is run while the service answers that it gets too many requests.
readonly MOST_ASKS=5
ugs="${UGS:-ugs}"

project_id="$(sed -n 's/^  cloudProjectId: \([0-9a-f-]*\)$/\1/p' ProjectSettings/ProjectSettings.asset)"
if [ -z "$project_id" ]; then
  echo "$SCRIPT_NAME: ProjectSettings.asset names no cloud project" >&2
  exit 1
fi

# mask <id>: the id cut to its first four characters.
mask() {
  printf '%s...' "${1:0:4}"
}

# ask <command>...: runs the UGS tool's command and prints its output. While the service answers that it gets too many
# requests, code 50, which clearing many players at once can bring on, it did nothing: the command runs again after a
# pause, which grows and differs between the players cleared at once.
ask() {
  local output status asked
  for ((asked = 1; ; asked++)); do
    status=0
    output="$("$@" < /dev/null 2>&1)" || status=$?
    if [ "$status" -eq 0 ] || [ "$asked" -ge "$MOST_ASKS" ] || ! grep -q -E '^ *Code: 50 *$' <<< "${output//$'\r'/}"; then
      break
    fi
    sleep "$((asked * 2 + RANDOM % 4))"
  done
  printf '%s\n' "$output"
  return "$status"
}

# quietly <id> <command>...: runs the command and shows its output only when it fails, with the id cut short.
quietly() {
  local id="$1" output status=0
  shift
  output="$(ask "$@")" || status=$?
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
  output="$(ask "$@")" || status=$?
  if [ "$status" -eq 0 ]; then
    echo "$SCRIPT_NAME: player $(mask "$id") still has $what" >&2
    return 1
  fi
  if ! grep -q -E -i 'not ?found|404' <<< "$output"; then
    echo "$SCRIPT_NAME: could not tell whether $what of player $(mask "$id") is gone:" >&2
    head -n 3 <<< "${output//$id/$(mask "$id")}" >&2
    return 1
  fi
}

# no_items <id> <what> <command>...: succeeds when the command, which lists the what named, lists none. It shows the id
# it is given cut short, and never an item's value.
no_items() {
  local id="$1" what="$2" output status=0
  shift 2
  output="$(ask "$@" -p "$project_id" -e "$ENVIRONMENT" --json)" || status=$?
  if [ "$status" -ne 0 ]; then
    echo "$SCRIPT_NAME: could not look for $what:" >&2
    head -n 3 <<< "${output//$id/$(mask "$id")}" >&2
    return 1
  fi
  if [[ "$(tr -d ' \t\r\n' <<< "$output")" != *'"Items":[]'* ]]; then
    echo "$SCRIPT_NAME: still there: $what" >&2
    return 1
  fi
}

# no_duel_record <id>: succeeds when no duel record of the player is left with either module. The program's own check of a
# deletion cannot tell, since it reads as the player, and no player may read the items. The tool answers an empty list for a
# custom item it does not know.
no_duel_record() {
  local item
  for item in "${DUEL_PLAYER_ITEMS[@]}"; do
    no_items "$1" "the item $item... of test player $(mask "$1")" \
      "$ugs" cloud-save data custom get --custom-id "$item$1" --visibility private || return 1
  done
}

# no_duel_item <custom id>: succeeds when the item of a duel or of a friend duel's code, which holds no player's id in its
# own, is gone.
no_duel_item() {
  no_items "$1" "the duels' item ${1:0:20}..." "$ugs" cloud-save data custom get --custom-id "$1" --visibility private
}

# no_cloud_save_items <id>: succeeds when the player holds no Cloud Save item in any class the UGS tool lists, and no
# duel record. The tool answers an empty list for a player it does not know, so this holds after the account is deleted
# too.
no_cloud_save_items() {
  local id="$1" visibility
  for visibility in "${CLOUD_SAVE_VISIBILITIES[@]}"; do
    no_items "$id" "the $visibility Cloud Save items of test player $(mask "$id")" \
      "$ugs" cloud-save data player get --player-id "$id" --visibility "$visibility" || return 1
  done
  no_duel_record "$id"
}

# purge_board_scores <id>: deletes the player's scores from every board and checks that the test board holds none of
# them. The UGS tool purges a player with no score as well.
purge_board_scores() {
  local id="$1"
  if ! quietly "$id" "$ugs" leaderboards scores purge "$id" -p "$project_id" -e "$ENVIRONMENT"; then
    echo "$SCRIPT_NAME: the board scores of test player $(mask "$id") were not purged" >&2
    return 1
  fi
  gone "a board score" "$id" "$ugs" leaderboards scores get "$BOARD" "$id" -p "$project_id" -e "$ENVIRONMENT"
}

# delete_account <id>: deletes the player's account and checks that it is gone. A test player's goes last, once the rest is
# gone.
delete_account() {
  local id="$1"
  if ! quietly "$id" "$ugs" player delete "$id" -p "$project_id"; then
    echo "$SCRIPT_NAME: the account of player $(mask "$id") was not deleted" >&2
    return 1
  fi
  gone "an account" "$id" "$ugs" player get "$id" -p "$project_id"
}

# account_gone <id>: succeeds when the player's account is gone.
account_gone() {
  gone "an account" "$1" "$ugs" player get "$1" -p "$project_id"
}

# delete_left_player <id>: deletes what an earlier run left of the player in the phone's order, once its Cloud Save data
# is gone: its board scores, then its account, unless that is gone already.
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
