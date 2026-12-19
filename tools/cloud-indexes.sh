#!/usr/bin/env bash
# Creates the Cloud Save indexes that the module's searches need, on the production environment of the game's Unity Cloud
# project, the one the game is linked to in ProjectSettings.asset (U30; docs/duel-server.md section 1). Today that is one
# index: the Private custom items on the key "waiting", ascending, which StartDuel searches for the results that wait for
# an opponent. An index covers only what is written after it exists, so this runs before the module that writes duels is
# deployed. It reads the project's indexes first and creates only those it does not find, so a second run changes
# nothing. An index is taken as there when the list names its key: every index of the project is this script's, each on
# a key of its own. The UGS tool must already be signed in; this script never reads its login. Set UGS to the tool's path
# when it is not on PATH.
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

readonly WAITING_KEY=waiting
listed="$(indexes)"
if names_key "$listed" "$WAITING_KEY"; then
  echo "cloud-indexes: the index on $WAITING_KEY is there"
  exit 0
fi

echo "cloud-indexes: no index on $WAITING_KEY yet"
if [ "${1:-}" = "--dry-run" ]; then
  exit 0
fi

"$ugs" cloud-save data index custom create -p "$project_id" -e "$ENVIRONMENT" \
  --fields "[{\"key\":\"$WAITING_KEY\",\"asc\":true}]" --visibility private
if ! names_key "$(indexes)" "$WAITING_KEY"; then
  echo "cloud-indexes: the index on $WAITING_KEY is not in the list after its creation" >&2
  exit 1
fi
echo "cloud-indexes: created the index on $WAITING_KEY"
