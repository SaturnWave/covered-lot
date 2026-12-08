#!/usr/bin/env bash
# Judges the play data of a run of the game bot (Q160; P12's gate): its events against shared §5 and its records as the
# server will judge them. dotnet/CoveredLot.PlayDataCheck, the schema test, reads the run's play data (each leg folder's
# outbox file and the envelopes its sink kept) with the shared client package's own reader, checks every event against
# shared-design.md §5, and writes each record to a file of its own; its lines say what each folder held. The engine's own
# validate, built from the engine commit the game synced (Assets/Generated/engine-sync.txt) out of a `git archive` of it,
# as tools/sync-engine.sh builds it, then judges every record against the greybox test's two forms. <folder> is a leg's
# folder or any folder above legs' folders: the editor's copies in artifacts/local/bot, or a run's folder copied off a
# phone.
#
# The engine's CLI is built once per synced commit and kept in artifacts/local/validate-records; the records of the last
# run are left in artifacts/local/validate-records/records. The engine checkout is only read (git archive), so another
# session may share it. A record that does not end in a win costs validate a solve of its final position, so a whole form
# with many fails takes minutes.
#
# Usage: tools/validate-records.sh <engine-dir> <folder>
# Exit codes, the worst of the steps': 0 every event as §5 writes it and every record valid; 1 an event not as §5 writes
# it, a record refused or an engine fault, another rule of the play data broken, or no record at all; 2 bad arguments, an
# engine commit or build problem, no play data at or under the folder, or a file that cannot be read or a malformed
# record.
export LC_ALL=C LANG=C
set -euo pipefail

readonly GREYBOX_FOLDER=packs/jam/greybox
readonly FORMS=(greybox-jam-1-a greybox-jam-1-b)
readonly RECORD=Assets/Generated/engine-sync.txt
readonly WORK=artifacts/local/validate-records
readonly CLI=src/PuzzleCore.Cli/bin/Release/net10.0/PuzzleCore.Cli.dll
readonly READER=dotnet/CoveredLot.PlayDataCheck/bin/Release/net10.0/CoveredLot.PlayDataCheck.dll
# Records per validate, so that a whole form's run stays far inside Windows' limit on a command line.
readonly CHUNK=200

usage() {
  echo "usage: tools/validate-records.sh <engine-dir> <folder>" >&2
  exit 2
}
refuse() {
  echo "validate-records: $1" >&2
  exit 2
}

[ "$#" -eq 2 ] || usage
engine="$1"
folder="$(cd "$2" 2> /dev/null && pwd)" || refuse "$2 is not a folder"

cd "$(dirname "${BASH_SOURCE[0]}")/.."
repo_root="$(pwd)"

# 1. The engine's CLI at the synced commit, built from a git archive of it unless an earlier run built it.
[ -f "$RECORD" ] || refuse "no $RECORD: sync the engine first (tools/sync-engine.sh)"
commit_arg="$(sed -n 's/^engine-commit //p' "$RECORD")"
[ -n "$commit_arg" ] || refuse "$RECORD names no engine commit"
commit="$(git -C "$engine" rev-parse --verify --quiet "$commit_arg^{commit}")" ||
  refuse "$commit_arg is not a commit of the engine repository in $engine"
archive="$WORK/engine-$commit"
mkdir -p "$WORK"
if [ ! -f "$archive.built" ] || [ ! -f "$archive/$CLI" ]; then
  rm -rf "$archive" "$archive.built"
  mkdir -p "$archive"
  # The archive is read from stdin: GNU tar would take a "D:" file name for a remote host.
  if ! git -C "$engine" archive "$commit" | (cd "$archive" && tar -x -f -); then
    refuse "the engine commit $commit could not be unpacked"
  fi
  if ! (cd "$archive" && dotnet build src/PuzzleCore.Cli/PuzzleCore.Cli.csproj -c Release -nologo) > "$WORK/engine-build.log" 2>&1; then
    tail -n 40 "$WORK/engine-build.log" >&2
    refuse "the engine's CLI did not build"
  fi
  touch "$archive.built"
fi

# 2. The reader, built from dotnet/ so that dotnet/global.json pins the SDK.
if ! (cd dotnet && dotnet build CoveredLot.PlayDataCheck -c Release -nologo) > "$WORK/reader-build.log" 2>&1; then
  tail -n 40 "$WORK/reader-build.log" >&2
  refuse "dotnet/CoveredLot.PlayDataCheck did not build"
fi

# 3. The schema test, which also writes the records out of the play data.
records="$WORK/records"
rm -rf "$records"
read_status=0
dotnet "$READER" "$folder" "$records" || read_status=$?
[ "$read_status" -le 2 ] || refuse "CoveredLot.PlayDataCheck ended with exit code $read_status"
files=()
if [ -d "$records" ]; then
  while IFS= read -r file; do
    files+=("$file")
  done < <(cd "$records" && find . -type f -name '*.json' | sed 's|^\./||' | sort)
fi
if [ "${#files[@]}" -eq 0 ]; then
  [ "$read_status" -eq 2 ] && exit 2
  echo "validate-records: the play data hold no record" >&2
  exit 1
fi

# 4. validate, against both forms, from the records' folder so that each line names a record by its leg.
packs=()
for form in "${FORMS[@]}"; do
  packs+=(--pack "$repo_root/$archive/$GREYBOX_FOLDER/$form.pack.json")
done
worst="$read_status"
valid=0
for ((start = 0; start < ${#files[@]}; start += CHUNK)); do
  status=0
  output="$(cd "$records" && dotnet "$repo_root/$archive/$CLI" validate "${packs[@]}" "${files[@]:start:CHUNK}")" || status=$?
  [ "$status" -le 2 ] || refuse "the engine's validate ended with exit code $status"
  printf '%s\n' "$output" | sed '/^valid [0-9]*\/[0-9]*$/d'
  counted="$(printf '%s\n' "$output" | sed -n 's|^valid \([0-9]*\)/[0-9]*$|\1|p')"
  [ -n "$counted" ] || refuse "the engine's validate gave no count"
  valid=$((valid + counted))
  [ "$status" -le "$worst" ] || worst="$status"
done
echo "valid $valid/${#files[@]}"
exit "$worst"
