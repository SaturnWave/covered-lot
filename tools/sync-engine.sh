#!/usr/bin/env bash
# Copies the rules engine into the Unity project, from one commit of the engine repository
# (SaturnWave/puzzle-engine):
#   - the Release builds of PuzzleCore.dll, PuzzleCore.Jam.dll, PuzzleCore.Bot.dll, PuzzleMeta.dll
#     and PuzzleClient.dll (no PDBs); the shared client package references PuzzleMeta.dll for the
#     gold and money its analytics events carry (P12 item 8) and PuzzleClient.dll for what they say
#     of the ads (P15 item 7), which Core asks whether one may come between two levels (P15 item 5);
#     and the development builds' game bot plays the engine's bots from PuzzleCore.Bot.dll, whose
#     .meta keeps it out of release builds;
#   - the Release build of PuzzleCore.Validation.dll, the engine's replay validator, with which the
#     Cloud Code module (dotnet/CoveredLotCloud) judges records (Q171). It goes to CloudCode~, a
#     folder Unity never imports because its name ends in a tilde, so the game does not change;
#   - the greybox test's two forms (P12): the canonical level texts and the presentation file
#     of each, as the engine's own greybox command writes them from the engine's greybox plan,
#     checked byte for byte against the forms the engine commits and pins;
#   - the campaign (P15 item 9): the engine's committed pack and presentation file, written in the
#     parts the game loads them in, 25 levels each, by dotnet/CoveredLot.PackParts, the index that
#     says what each slot holds, and every map from one version of the pack to the next (Q120),
#     which the engine commits beside the pack once it has a second version;
#   - the brief's covered 6x6 board, the Example;
#   - the engine's golden records, which EngineSmokeTest replays (P11);
#   - the shared client package's Runtime and Tests/Editor folders, which Unity compiles (P11).
# It also writes a provenance record (engine-sync.txt) and sha256sum-format checksums of
# every staged file (engine-sync.sha256). Nothing is generated on the phone.
#
# Usage:
#   tools/sync-engine.sh <engine-dir> <commit>     copy from that commit into Assets/Generated
#   tools/sync-engine.sh <engine-dir> --check      rebuild at the recorded commit and compare
#
# The commit must be an ancestor of the engine's origin/master; this script never fetches.
# It works on a `git archive` of the commit, so the engine checkout (which another session
# shares) is never touched. Close the Unity editor first: Unity must not import half a sync.
# Exit codes: 0 done (or, with --check, identical), 1 refused or different, 2 usage error.
export LC_ALL=C LANG=C
set -euo pipefail

readonly ENGINE_REPOSITORY=https://github.com/SaturnWave/puzzle-engine
readonly GREYBOX=greybox-jam-1
readonly GREYBOX_FOLDER=packs/jam/greybox
readonly GREYBOX_PLAN=packs/jam/greybox/greybox-jam.plan.json
readonly FORMS=("$GREYBOX-a" "$GREYBOX-b")
readonly CAMPAIGN=campaign-jam
readonly CAMPAIGN_FOLDER=packs/jam
readonly EXAMPLE=packs/jam/golden/six-by-six.pc-lot
readonly GOLDEN=packs/jam/golden
readonly SHARED_CLIENT=unity/shared-client

usage() {
  echo "usage: tools/sync-engine.sh <engine-dir> <commit> | tools/sync-engine.sh <engine-dir> --check" >&2
  exit 2
}
fail() {
  echo "sync-engine: $1" >&2
  exit 1
}

[ "$#" -eq 2 ] || usage
engine="$1"
repo_root="$(git rev-parse --show-toplevel)"
cd "$repo_root"

readonly GENERATED=Assets/Generated
readonly RECORD="$GENERATED/engine-sync.txt"
readonly CHECKSUMS="$GENERATED/engine-sync.sha256"

if [ "$2" = --check ]; then
  mode=check
  [ -f "$RECORD" ] || fail "no $RECORD to check against"
  commit_arg="$(sed -n 's/^engine-commit //p' "$RECORD")"
  [ -n "$commit_arg" ] || fail "$RECORD names no engine commit"
else
  mode=sync
  commit_arg="$2"
fi

# 1. The commit must be on the engine's published master.
commit="$(git -C "$engine" rev-parse --verify --quiet "$commit_arg^{commit}")" ||
  fail "$commit_arg is not a commit of the engine repository"
if ! git -C "$engine" merge-base --is-ancestor "$commit" origin/master; then
  fail "$commit is not on the engine's origin/master (fetch the engine first if it should be)"
fi

work=artifacts/local/engine-sync
archive="$work/$commit"
stage="$work/$commit-stage"
rm -rf "$archive" "$stage"
mkdir -p "$archive" "$stage/gen" "$stage/out/PuzzleCore" "$stage/out/CloudCode~" "$stage/out/Resources/Levels" "$stage/out/Resources/Golden" "$stage/out/SharedClient/Tests"
trap 'rm -rf "$archive" "$stage"' EXIT

# 2. Unpack the commit. The archive is read from stdin: GNU tar would take a "D:" file
#    name for a remote host.
git -C "$engine" archive "$commit" | (cd "$archive" && tar -x -f -)

# 3. Build the CLI in Release. That builds PuzzleCore, PuzzleCore.Jam, PuzzleCore.Bot, PuzzleMeta
#    and PuzzleClient under the engine's own build guards, with the engine's global.json and
#    nuget.config from the archive.
if ! (cd "$archive" && dotnet build src/PuzzleCore.Cli/PuzzleCore.Cli.csproj -c Release -nologo) > "$stage/build.log" 2>&1; then
  tail -n 40 "$stage/build.log" >&2
  fail "the engine build failed"
fi
sdk_version="$(cd "$archive" && dotnet --version)"

# 4. Build the greybox forms with the engine's own greybox command (P12). Each form's pack and
#    presentation file must be the engine's committed one byte for byte, which the engine pins,
#    so the game ships exactly the forms testers play and validate judges.
gen_dir="$repo_root/$stage/gen"
if ! (cd "$archive" && dotnet src/PuzzleCore.Cli/bin/Release/net10.0/PuzzleCore.Cli.dll greybox "$GREYBOX" "$gen_dir" --plan "$GREYBOX_PLAN") > "$stage/greybox.log" 2>&1; then
  tail -n 20 "$stage/greybox.log" >&2
  fail "the engine's greybox command failed"
fi

# level_ids_of <form>: the level ids the form's presentation file lists, in its order.
level_ids_of() {
  grep -o -E '"levelId"[[:space:]]*:[[:space:]]*"[^"]+"' "$stage/gen/$1.presentation.json" | sed -E 's/.*"([^"]+)"$/\1/'
}
level_counts=()
written=0
for form in "${FORMS[@]}"; do
  for file in "$form.pack.json" "$form.presentation.json"; do
    [ -f "$stage/gen/$file" ] || fail "greybox wrote no $file"
    cmp -s "$stage/gen/$file" "$archive/$GREYBOX_FOLDER/$file" || fail "greybox wrote a $file other than the engine's committed one"
  done
  count=0
  while IFS= read -r id; do
    [[ "$id" =~ ^$form-[0-9]{4}$ ]] || fail "unexpected level id in $form's presentation file"
    [ -f "$stage/gen/$id.pc-lot" ] || fail "greybox wrote no level file for $id"
    count=$((count + 1))
  done < <(level_ids_of "$form")
  [ "$count" -gt 0 ] || fail "$form's presentation file lists no level"
  level_counts+=("$count")
  written=$((written + count))
done
on_disk="$(find "$stage/gen" -maxdepth 1 -name '*.pc-lot' | wc -l)"
[ "$on_disk" -eq "$written" ] || fail "greybox wrote $on_disk level files for $written listed levels"

# 5. Stage exactly the files the game ships, with their bytes unchanged: each form in a folder
#    named by its pack id.
out="$stage/out"
cp "$archive/src/PuzzleCore/bin/Release/netstandard2.1/PuzzleCore.dll" "$out/PuzzleCore/"
cp "$archive/src/PuzzleCore.Jam/bin/Release/netstandard2.1/PuzzleCore.Jam.dll" "$out/PuzzleCore/"
cp "$archive/src/PuzzleCore.Bot/bin/Release/netstandard2.1/PuzzleCore.Bot.dll" "$out/PuzzleCore/"
cp "$archive/src/PuzzleMeta/bin/Release/netstandard2.1/PuzzleMeta.dll" "$out/PuzzleCore/"
cp "$archive/src/PuzzleClient/bin/Release/netstandard2.1/PuzzleClient.dll" "$out/PuzzleCore/"
cp "$archive/src/PuzzleCore.Validation/bin/Release/netstandard2.1/PuzzleCore.Validation.dll" "$out/CloudCode~/"
for form in "${FORMS[@]}"; do
  mkdir -p "$out/Resources/Levels/$form"
  while IFS= read -r id; do
    cp "$stage/gen/$id.pc-lot" "$out/Resources/Levels/$form/$id.txt"
  done < <(level_ids_of "$form")
  cp "$stage/gen/$form.presentation.json" "$out/Resources/Levels/$form/presentation.json"
done
# The campaign, by the game's own tool, built against the engine DLLs just staged: the game's Core may not compile against
# them yet, which the tool does not need. It prints how many levels the pack has.
if ! (cd dotnet && dotnet build CoveredLot.PackParts -c Release -nologo -o "$repo_root/$stage/pack-parts" \
  "-p:EngineDlls=$repo_root/$out/PuzzleCore/") > "$stage/pack-parts.log" 2>&1; then
  tail -n 40 "$stage/pack-parts.log" >&2
  fail "dotnet/CoveredLot.PackParts did not build"
fi
campaign_maps=()
for map in "$archive/$CAMPAIGN_FOLDER/$CAMPAIGN".v*.pack-map.json; do
  [ -f "$map" ] || continue
  campaign_maps+=("$map")
done
campaign_levels="$(dotnet "$stage/pack-parts/CoveredLot.PackParts.dll" "$archive/$CAMPAIGN_FOLDER/$CAMPAIGN.pack.json" \
  "$archive/$CAMPAIGN_FOLDER/$CAMPAIGN.presentation.json" "$out/Resources/Levels" "${campaign_maps[@]}")" ||
  fail "the campaign's parts were not written"
cp "$archive/$EXAMPLE" "$out/Resources/Levels/six-by-six.txt"
golden_records=0
for record in "$archive/$GOLDEN"/*.pc-record.json; do
  [ -f "$record" ] || continue
  cp "$record" "$out/Resources/Golden/"
  golden_records=$((golden_records + 1))
done
[ "$golden_records" -gt 0 ] || fail "the engine commit has no golden record in $GOLDEN"
[ -d "$archive/$SHARED_CLIENT/Runtime" ] && [ -d "$archive/$SHARED_CLIENT/Tests/Editor" ] ||
  fail "the engine commit has no shared client package in $SHARED_CLIENT"
# The game stages the package's Runtime and Tests/Editor; anything else the engine adds to it (a PlayMode Tests/Runtime,
# say) needs this script's decision first, so it stops instead of dropping the file unseen.
unstaged="$(cd "$archive/$SHARED_CLIENT" && find . -type f ! -path './Runtime/*' ! -path './Tests/Editor/*' \
  ! -path ./package.json ! -path ./README.md | sed 's#^\./##' | LC_ALL=C sort | tr '\n' ' ')"
[ -z "$unstaged" ] || fail "the shared client package holds files this script does not stage: $unstaged"
cp -R "$archive/$SHARED_CLIENT/Runtime" "$out/SharedClient/Runtime"
cp -R "$archive/$SHARED_CLIENT/Tests/Editor" "$out/SharedClient/Tests/Editor"

# 6. The provenance record: no time and no local path, so a re-sync is a no-op.
printf '%s\n' \
  "engine-repository $ENGINE_REPOSITORY" \
  "engine-commit $commit" \
  "dotnet-sdk $sdk_version" \
  "configuration Release" \
  "greybox $GREYBOX $GREYBOX_PLAN" \
  "campaign $CAMPAIGN $CAMPAIGN_FOLDER" \
  "example $EXAMPLE" \
  "levels ${FORMS[0]} ${level_counts[0]}" \
  "levels ${FORMS[1]} ${level_counts[1]}" \
  "levels $CAMPAIGN $campaign_levels" \
  "golden $GOLDEN $golden_records" \
  "shared-client $SHARED_CLIENT" > "$out/engine-sync.txt"

# 7. One sha256sum line per staged file, sorted by path, relative to Assets/Generated.
#    Checked with: cd Assets/Generated && sha256sum -c engine-sync.sha256
(
  cd "$out"
  find . -type f ! -name 'engine-sync.*' | sed 's#^\./##' | LC_ALL=C sort | while IFS= read -r file; do
    printf '%s  %s\n' "$(sha256sum < "$file" | cut -d' ' -f1)" "$file"
  done
) > "$out/engine-sync.sha256"

if [ "$mode" = check ]; then
  different=0
  for record in engine-sync.txt engine-sync.sha256; do
    if ! cmp -s "$out/$record" "$GENERATED/$record"; then
      echo "sync-engine: $GENERATED/$record differs from a rebuild at $commit" >&2
      diff "$GENERATED/$record" "$out/$record" >&2 || true
      different=1
    fi
  done
  if ! (cd "$GENERATED" && sha256sum -c --quiet engine-sync.sha256); then
    echo "sync-engine: files under $GENERATED do not match their checksums" >&2
    different=1
  fi
  [ "$different" -eq 0 ] || exit 1
  echo "sync-engine: $GENERATED matches a rebuild at $commit ($written levels in the forms, $campaign_levels in the campaign)"
  exit 0
fi

# 8. Copy into Assets/Generated. Files with unchanged bytes are left alone, so Unity does
#    not re-import them, and Unity's .meta files are never rewritten. A file this script no
#    longer ships (a level that disappeared) is deleted together with its .meta.
mkdir -p "$GENERATED"
while IFS= read -r -d '' existing; do
  relative="${existing#"$GENERATED"/}"
  case "$relative" in
    *.meta) continue ;;
  esac
  if [ ! -f "$out/$relative" ]; then
    rm -f "$existing" "$existing.meta"
    echo "removed $relative"
  fi
done < <(find "$GENERATED" -type f -print0)
# A folder this script no longer ships (one the engine dropped from the package) goes too, with its .meta, once only
# .meta files are left in it: Unity would delete such a folder's .meta on import, and so change what git sees. The
# deepest folders come first, so a parent left empty by its children goes as well.
while IFS= read -r -d '' folder; do
  relative="${folder#"$GENERATED"/}"
  if [ ! -d "$out/$relative" ] && [ -z "$(find "$folder" -type f ! -name '*.meta' -print -quit)" ]; then
    rm -rf "$folder"
    rm -f "$folder.meta"
    echo "removed $relative/"
  fi
done < <(find "$GENERATED" -mindepth 1 -type d -print0 | LC_ALL=C sort -z -r)

copied=0
while IFS= read -r -d '' staged; do
  relative="${staged#"$out"/}"
  target="$GENERATED/$relative"
  if ! cmp -s "$staged" "$target"; then
    mkdir -p "$(dirname "$target")"
    cp "$staged" "$target"
    copied=$((copied + 1))
  fi
done < <(find "$out" -type f -print0)

(cd "$GENERATED" && sha256sum -c --quiet engine-sync.sha256) || fail "the copied files do not match their checksums"
echo "sync-engine: $GENERATED holds engine $commit with $written levels in the forms and $campaign_levels in the campaign ($copied file(s) changed)"
