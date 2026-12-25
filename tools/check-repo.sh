#!/usr/bin/env bash
# Checks the repository's ignore and attribute rules against a fixed table, so a change to
# .gitignore or .gitattributes cannot silently start tracking build output or secrets, or
# stop tracking source. It also pins what the scripts and .editorconfig promise: every
# tools/*.sh is executable and fixes its locale first, the level texts keep no final newline,
# and editors leave the bytes Unity writes alone. It checks the repository it belongs to, from
# whatever folder it is started.
# Exit code 0 when every expectation holds.
export LC_ALL=C LANG=C
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."

failures=0
fail() {
  echo "FAIL  $1"
  failures=$((failures + 1))
}

must_be_ignored=(
  Library/x
  Temp/x
  Obj/x
  Logs/x
  UserSettings/x
  Builds/Android/a.apk
  Build/x
  artifacts/local/x
  dotnet/CoveredLot.Core/bin/x
  dotnet/CoveredLot.Core/obj/x
  dotnet/CoveredLot.Core.Tests/bin/Release/x.dll
  dotnet/CoveredLot.Online.Tests/bin/Release/x.dll
  dotnet/CoveredLot.Online.Tests/obj/x
  dotnet/CoveredLot.UnityChecks/bin/Release/x.dll
  dotnet/CoveredLot.UnityChecks/obj/x
  dotnet/CoveredLot.PlayDataCheck/bin/Release/x.dll
  dotnet/CoveredLot.PlayDataCheck/obj/x
  dotnet/CoveredLotCloud/bin/Release/x.dll
  dotnet/CoveredLotCloud/obj/x
  dotnet/CoveredLotCloud.Check/bin/Release/x.dll
  dotnet/CoveredLotCloud.Check/obj/x
  dotnet/CoveredLotCloud.Pool/bin/Release/x.dll
  dotnet/CoveredLotCloud.Pool/obj/x
  dotnet/CoveredLotCloud.Players/bin/Release/x.dll
  dotnet/CoveredLotCloud.Players/obj/x
  dotnet/CoveredLotLive/bin/Release/x.dll
  dotnet/CoveredLotLive/obj/x
  dotnet/CoveredLotLive.Pool/bin/Release/x.dll
  dotnet/CoveredLotLive.Pool/obj/x
  dotnet/CoveredLot.PackParts/bin/Release/x.dll
  dotnet/CoveredLot.PackParts/obj/x
  dotnet/CoveredLot.Words/bin/Release/x.dll
  dotnet/CoveredLot.Words/obj/x
  CoveredLot.Core.csproj
  Assembly-CSharp.csproj
  covered-lot.sln
  covered-lot.slnx
  Assets/InitTestScene123.unity
  .env
  .vs/x
  .idea/x
  .vscode/x
  x.pdb
  x.log
  Assets/CoveredLot/Core/PlayDataCopy.Filled.cs
  Assets/CoveredLot/Core/PlayDataCopy.Filled.cs.meta
)
# Signing files, built here so that this file does not trip the scan's keystore pattern.
for extension in keystore jks p12 p8 pfx pem mobileprovision; do
  must_be_ignored+=("signing/a.$extension")
done
must_be_tracked=(
  dotnet/CoveredLot.Core/CoveredLot.Core.csproj
  dotnet/CoveredLot.Core.Tests/CoveredLot.Core.Tests.csproj
  dotnet/CoveredLot.Online.Tests/CoveredLot.Online.Tests.csproj
  dotnet/CoveredLot.UnityChecks/CoveredLot.UnityChecks.csproj
  dotnet/CoveredLot.PlayDataCheck/CoveredLot.PlayDataCheck.csproj
  dotnet/CoveredLotCloud/CoveredLotCloud.csproj
  dotnet/CoveredLotCloud.Check/CoveredLotCloud.Check.csproj
  dotnet/CoveredLotCloud.Pool/CoveredLotCloud.Pool.csproj
  dotnet/CoveredLotCloud.Pool/daily-jam.plan.json
  dotnet/CoveredLotCloud.Players/CoveredLotCloud.Players.csproj
  dotnet/CoveredLotLive/CoveredLotLive.csproj
  dotnet/CoveredLotLive.Pool/CoveredLotLive.Pool.csproj
  dotnet/CoveredLot.PackParts/CoveredLot.PackParts.csproj
  dotnet/CoveredLot.Words/CoveredLot.Words.csproj
  cloud/test-bracket.lb
  cloud/players-cannot-write-scores.ac
  cloud/players-cannot-reach-game-data.ac
  cloud/players-cannot-close-leagues.ac
  cloud/close-leagues.sched
  cloud/close-leagues.tr
  cloud/close-leagues-live.tr
  cloud/players-cannot-clean-duels.ac
  cloud/clean-duels.sched
  cloud/clean-duels.tr
  cloud/clean-duels-live.tr
  cloud/players-cannot-delete-players.ac
  cloud/delete-players.sched
  cloud/delete-players.tr
  cloud/delete-players-live.tr
  dotnet/Shared/Samples/UnityReports/passed.xml
  dotnet/Shared/Samples/UnityLogs/clean.txt
  Assets/Tests/EditMode/CoreInUnityTests.cs
  Assets/Tests/Support/csc.rsp
  Assets/CoveredLot/Editor/Build/Probe.cs
  Assets/CoveredLot/Logs/Probe.cs
  Assets/Generated/PuzzleCore/PuzzleCore.dll
  Assets/Generated/CloudCode~/PuzzleCore.Validation.dll
  Assets/Generated/Resources/Levels/greybox-jam-1-a/greybox-jam-1-a-0000.txt
  Assets/Generated/Resources/Levels/greybox-jam-1-b/presentation.json
  Assets/Generated/Resources/Golden/six-by-six-win.pc-record.json
  Assets/Generated/SharedClient/Runtime/PlayCounters.cs
  Assets/Generated/SharedClient/Tests/Editor/Shared.Client.Tests.asmdef
  Assets/Generated/engine-sync.txt
  tools/check.sh
  tools/release-blanks.template.txt
  tools/play-versions.txt
  .gitattributes
  .editorconfig
)

for path in "${must_be_ignored[@]}"; do
  if ! git check-ignore -q --no-index -- "$path"; then
    fail "$path should be ignored"
  fi
done
for path in "${must_be_tracked[@]}"; do
  if git check-ignore -q --no-index -- "$path"; then
    fail "$path should not be ignored"
  fi
done

# The C# file of the user's details lives only while a release build runs; one left behind would put them into every
# later build and test run.
for leftover in Assets/CoveredLot/Core/PlayDataCopy.Filled.cs Assets/CoveredLot/Core/PlayDataCopy.Filled.cs.meta; do
  if [ -e "$leftover" ]; then
    fail "$leftover is left from a release build and holds the user's details: delete it"
  fi
done

# attribute_is <attribute> <expected value> <path>...
attribute_is() {
  local attribute="$1" expected="$2" path value
  shift 2
  for path in "$@"; do
    value="$(git check-attr "$attribute" -- "$path" | sed 's/^.*: //')"
    if [ "$value" != "$expected" ]; then
      fail "$path has $attribute=$value, expected $expected"
    fi
  done
}
attribute_is eol lf x.sh x.cs x.txt x.json x.md x.asmdef x.uss x.unity x.meta x.asset
attribute_is binary set x.dll x.png x.ttf x.wav x.ogg

# Every tracked text file is stored with LF line endings.
while IFS= read -r line; do
  index_eol="$(awk '{ print $1 }' <<< "$line")"
  if [ "$index_eol" != "i/lf" ] && [ "$index_eol" != "i/-text" ] && [ "$index_eol" != "i/none" ]; then
    fail "stored with $index_eol: ${line##*$'\t'}"
  fi
done < <(git ls-files --eol)

# Every tracked script is stored executable, so it runs on macOS and in CI as it does here.
while IFS= read -r entry; do
  mode="${entry%% *}"
  if [ "$mode" != 100755 ]; then
    fail "${entry##*$'\t'} is stored with mode $mode, expected 100755 (git update-index --chmod=+x)"
  fi
done < <(git ls-files -s -- 'tools/*.sh')

# Every script fixes its locale before anything else, so sorting and character classes do not
# depend on the shell that starts it.
for script in tools/*.sh; do
  first_command="$(awk 'NR > 1 && NF > 0 && !/^#/ { print; exit }' "$script")"
  if [ "$first_command" != "export LC_ALL=C LANG=C" ]; then
    fail "$script does not start with export LC_ALL=C LANG=C"
  fi
done

# section_sets <section header> <setting>...: fails for each setting that the .editorconfig
# section with exactly this header does not hold.
section_sets() {
  local header="$1" settings setting
  shift
  settings="$(awk -v header="$header" '/^\[/ { in_section = ($0 == header); next } in_section' .editorconfig)"
  for setting in "$@"; do
    if ! grep -q -x -F -e "$setting" <<< "$settings"; then
      fail ".editorconfig does not set $setting for $header"
    fi
  done
}
# Editors must leave Assets/Generated as the sync script and Unity wrote it, with no line
# trimmed and no final newline added or removed; the level texts and the forms' presentation
# files, which stay byte-identical to the engine's output, keep having none, in the forms'
# folders too (** reaches them, * does not).
section_sets "[Assets/Generated/**]" "insert_final_newline = unset" "trim_trailing_whitespace = false"
section_sets "[Assets/Generated/Resources/Levels/**.{txt,json}]" "insert_final_newline = false"
# Unity's own files keep the trailing spaces and the missing final newlines Unity writes, so an
# editor that saves one leaves nothing for the next Unity run to write back.
section_sets "[{Assets/**.meta,Assets/**.asset,Assets/**.unity,Assets/**.inputactions,ProjectSettings/**,Packages/packages-lock.json}]" \
  "insert_final_newline = unset" "trim_trailing_whitespace = false"

if [ "$failures" -gt 0 ]; then
  echo "check-repo: $failures failure(s)" >&2
  exit 1
fi
echo "check-repo: every ignore, attribute, script and .editorconfig expectation holds"
