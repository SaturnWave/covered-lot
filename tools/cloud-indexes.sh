#!/usr/bin/env bash
# Creates the Cloud Save indexes that the modules' searches need, on the production environment of the game's Unity Cloud
# project, the one the game is linked to in ProjectSettings.asset (U30; docs/duel-server.md section 1). All are the duels',
# on Private custom items, three for the tests' module: the key "waiting", ascending, which StartDuel searches for the
# results that wait for an opponent; the keys "rating" and "last-duel", in that order, both descending, which
# GetRatingBoard searches for the highest ratings, and for those just above and just below a player's; and the key "due",
# ascending, which the hourly CleanDuels searches for the duels it has something to do with. The same three for the
# players' module have "live-" before each key (docs/live-server.md): an index goes over every custom item of the project,
# so the two would find each other's. Unity allows 20 keys in all of a project's indexes; these are 8. An index covers only
# what is written after it exists, so this runs before the module that writes its keys is deployed. It reads the project's
# indexes first and creates only those it does not find, so a second run changes nothing. An index is taken as there when
# the list names its first key: every index of the project is this script's, each on a first key of its own. The UGS tool
# must already be signed in; this script never reads its login. Set UGS to the tool's path when it is not on PATH.
#
# Usage: tools/cloud-indexes.sh [--dry-run]
# Exit codes: 0 when every index is there, or with --dry-run once the list was read; 1 otherwise.
export LC_ALL=C LANG=C
set -euo pipefail

readonly ENVIRONMENT=production
ugs="${UGS:-ugs}"

cd "$(dirname "${BASH_SOURCE[0]}")/.."

project_id="$(sed -n 's/^  cloudProjectId: \([0-9a-f-]*\)$/\1/p' ProjectSettings/ProjectSettings.asset)"
if [ -z "$project_id" ]; then
  echo "cloud-indexes: ProjectSettings.asset names no cloud project" >&2
  exit 1
fi

# The project's indexes as one line, without spaces, so that a key reads the same however the tool lays its JSON out.
indexes() {
  "$ugs" cloud-save data index list -p "$project_id" -e "$ENVIRONMENT" -j | tr -d ' \r\n\t'
}

# Whether the list names the key as an index's field.
names_key() {
  printf '%s' "$1" | grep -E -i -q "\"key\":\"$2\""
}

# ensure_index <first key> <fields>: creates the index on the Private custom items with the fields, a JSON array, unless
# the list names its first key already; with --dry-run it only says which it is.
ensure_index() {
  local key="$1" fields="$2"
  if names_key "$listed" "$key"; then
    echo "cloud-indexes: the index on $key is there"
    return 0
  fi

  echo "cloud-indexes: no index on $key yet"
  if [ "$dry_run" = true ]; then
    return 0
  fi

  "$ugs" cloud-save data index custom create -p "$project_id" -e "$ENVIRONMENT" --fields "$fields" --visibility private
  if ! names_key "$(indexes)" "$key"; then
    echo "cloud-indexes: the index on $key is not in the list after its creation" >&2
    exit 1
  fi
  echo "cloud-indexes: created the index on $key"
}

dry_run=false
if [ "${1:-}" = "--dry-run" ]; then
  dry_run=true
fi

listed="$(indexes)"
ensure_index waiting '[{"key":"waiting","asc":true}]'
ensure_index rating '[{"key":"rating","asc":false},{"key":"last-duel","asc":false}]'
ensure_index due '[{"key":"due","asc":true}]'
ensure_index live-waiting '[{"key":"live-waiting","asc":true}]'
ensure_index live-rating '[{"key":"live-rating","asc":false},{"key":"live-last-duel","asc":false}]'
ensure_index live-due '[{"key":"live-due","asc":true}]'
