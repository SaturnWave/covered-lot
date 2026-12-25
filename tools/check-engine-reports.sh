#!/usr/bin/env bash
# Checks that a build of the game leaves out the part of Unity's engine that reports to Unity by itself: notes on the phone
# and on each start and stop of the game (deviceInfo, appStart, appRunning, appStop), sent without a question to the player.
# Unity leaves the part out as long as nothing in the project uses it (engine code stripping), and what the game tells its
# players and Google about their data rests on that (P15 item 7, Q112): a package or a line of code that uses it would bring
# it back without a word. The check looks into the engine's library of the build for the names of those notes, and into
# Unity's own whole library first, which has to hold them: a Unity that calls them otherwise would leave the check blind.
# tools/build-android.sh and tools/build-release.sh run it.
#
# Usage: tools/check-engine-reports.sh <Unity's AndroidPlayer folder> <APK or bundle>
# Exit codes: 0 when the build leaves the part out; 1 when it holds it; 2 for a wrong argument, a whole library that is
# missing or lacks one of the names, or a build whose engine library unzip cannot read. For 1 and 2 the one line on standard
# output says why.
export LC_ALL=C LANG=C
set -euo pipefail

readonly NOTES=(deviceInfo appStart appRunning appStop)
readonly ABI=arm64-v8a

if [ "$#" -ne 2 ] || [ ! -d "$1" ] || [ ! -f "$2" ]; then
  echo "usage: tools/check-engine-reports.sh <Unity's AndroidPlayer folder> <APK or bundle>, both of them there"
  exit 2
fi
readonly whole="$1/Variations/il2cpp/Release/Libs/$ABI/libunity.so"
readonly build="$2"

# names_in <library>: those of the notes that the library names.
names_in() {
  local note
  for note in "${NOTES[@]}"; do
    if grep -a -q -F "$note" "$1"; then printf '%s ' "$note"; fi
  done
}

if [ ! -f "$whole" ]; then
  echo "Unity's whole library is not at $whole"
  exit 2
fi
if [ "$(names_in "$whole")" != "${NOTES[*]} " ]; then
  echo "Unity's whole library names only these of the notes, so the check is blind to the others: $(names_in "$whole")"
  exit 2
fi

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
# An APK has its libraries in lib, a bundle those of its base module in base/lib.
library="$(unzip -Z1 "$build" 2> /dev/null | tr -d '\r' | grep -x -E "(base/)?lib/$ABI/libunity\.so" || true)"
if [ -z "$library" ] || ! unzip -p "$build" "$library" > "$work/libunity.so" 2> /dev/null; then
  echo "unzip cannot read the engine's library for $ABI in $build"
  exit 2
fi
held="$(names_in "$work/libunity.so")"
if [ -n "$held" ]; then
  echo "the engine's library holds the part, as it names: $held"
  exit 1
fi
