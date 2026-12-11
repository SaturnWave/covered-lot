#!/usr/bin/env bash
# Checks that an APK launches the game's own activity with Q176's orientation rule in place. tools/build-android.sh runs
# it on the development APK, and tools/build-release.sh on the universal APK that bundletool builds from the bundle, so
# that both read what a phone gets. aapt2, from the Android SDK Unity ships, reads the merged manifest:
#   - the activities a launcher can start: com.saturnwave.deduce.CoveredLotActivity, which the custom main manifest names
#     (Assets/Plugins/Android/AndroidManifest.xml), and no other;
#   - that activity's screenOrientation, fullUser (13): Unity writes it for Player Settings' Auto Rotation, and the
#     activity alone keeps phones upright. Its configChanges must hold orientation, screenLayout, screenSize,
#     smallestScreenSize and density (0x1d80), so a fold, an unfold or a move to another display reaches the activity,
#     which chooses again, instead of restarting the game;
#   - the application's appCategory, game (0): Android 16 ignores the orientation an app asks for on a large screen
#     unless the app is a game.
# Then unzip reads the APK's code: its dex files must hold that activity's class. Unity builds the Java source plug-in
# (Assets/Plugins/Android/CoveredLotActivity.java) into them only while the plug-in is enabled for Android, and a
# launcher activity whose class is missing stops the game at its start.
#
# Usage: tools/check-orientation.sh <aapt2> <apk>
# Exit codes: 0 when the APK holds all of that; 1 when it does not; 2 for a wrong argument, a missing aapt2 or APK, or
# an APK aapt2 or unzip cannot read. For 1 and 2 the one line on standard output says why, with the start of the tool's
# own message when aapt2 or unzip failed.
export LC_ALL=C LANG=C
set -euo pipefail

readonly ACTIVITY=com.saturnwave.deduce.CoveredLotActivity
# The activity's class as a dex file names it: a type descriptor, L, the name with / for each dot, and ;.
readonly ACTIVITY_DESCRIPTOR="L${ACTIVITY//.//};"
readonly ANDROID_NAMESPACE='http://schemas.android.com/apk/res/android:'
# ActivityInfo.SCREEN_ORIENTATION_FULL_USER.
readonly FULL_USER=13
# ActivityInfo.CONFIG_ORIENTATION 0x80, CONFIG_SCREEN_LAYOUT 0x100, CONFIG_SCREEN_SIZE 0x400,
# CONFIG_SMALLEST_SCREEN_SIZE 0x800 and CONFIG_DENSITY 0x1000.
readonly DISPLAY_CHANGES=$((0x1d80))
# ApplicationInfo.CATEGORY_GAME, which aapt2 shows for android:appCategory="game".
readonly GAME_CATEGORY=0

if [ "$#" -ne 2 ]; then
  echo "usage: tools/check-orientation.sh <aapt2> <apk>"
  exit 2
fi
aapt2="$1"
apk="$2"
if [ ! -x "$aapt2" ]; then
  echo "there is no aapt2 at '$aapt2'"
  exit 2
fi
if [ ! -f "$apk" ]; then
  echo "there is no APK at '$apk'"
  exit 2
fi
apk="$(cygpath -m "$apk" 2> /dev/null || echo "$apk")"

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

# dump <file> <what> <arguments...>: writes what aapt2 dumps of the APK to the file, carriage returns taken out. When
# aapt2 fails, the script ends with exit code 2, naming the dump and giving the start of aapt2's own message.
dump() {
  local file="$1"
  shift
  if ! MSYS_NO_PATHCONV=1 "$aapt2" dump "$@" "$apk" > "$work/dump.txt" 2> "$work/errors.txt"; then
    echo "aapt2 dump $1 failed: $(tr -d '\r' < "$work/errors.txt" | head -n 3 | tr '\n' ' ')"
    exit 2
  fi
  tr -d '\r' < "$work/dump.txt" > "$file"
}

# fail <reason>: ends the script with exit code 1, for this reason the APK does not hold Q176's rule.
fail() {
  echo "$1"
  exit 1
}

# The manifest's facts, a line for each: "application <attribute> <value>" for the application element's android
# attributes, "activity <n> <attribute> <value>" for those of the n-th activity, and "launcher <n>" when the n-th
# activity has an intent filter with the LAUNCHER category. aapt2 writes an "E: <name>" line for each element, its
# attributes on the "A: " lines that follow it, then its children further in; an attribute's name carries the resource
# ID aapt2 gives a framework attribute, and its value quotes and a "(Raw: ...)", which are taken out here.
dump "$work/manifest.txt" xmltree --file AndroidManifest.xml
facts="$(awk -v android="$ANDROID_NAMESPACE" '
  function indent_of(line) { match(line, /^ */); return RLENGTH }
  /^ *E: / {
    name = $2
    if (activity > 0 && indent_of($0) <= activity_indent) activity = 0
    if (name == "activity") { activities++; activity = activities; activity_indent = indent_of($0) }
    owner = name == "application" ? "application" : (name == "activity" ? "activity " activity : "")
    in_category = (name == "category")
    next
  }
  /^ *A: / {
    line = $0
    sub(/^ *A: /, "", line)
    separator = index(line, "=")
    attribute = substr(line, 1, separator - 1)
    value = substr(line, separator + 1)
    sub(/\(0x[0-9a-f]+\)$/, "", attribute)
    sub(/ \(Raw: .*\)$/, "", value)
    gsub(/^"|"$/, "", value)
    if (index(attribute, android) != 1) next
    attribute = substr(attribute, length(android) + 1)
    if (owner != "") print owner " " attribute " " value
    if (in_category && activity > 0 && attribute == "name" && value == "android.intent.category.LAUNCHER") print "launcher " activity
  }
' "$work/manifest.txt")"

# value_of <owner> <attribute>: the owner's value of the android attribute, the owner being "application" or
# "activity <n>"; nothing when it has none.
value_of() {
  awk -v owner="$1" -v attribute="$2" '
    owner == "application" && $1 == "application" && $2 == attribute { sub(/^[^ ]* [^ ]* /, ""); print }
    owner != "application" && $1 " " $2 == owner && $3 == attribute { sub(/^[^ ]* [^ ]* [^ ]* /, ""); print }
  ' <<< "$facts"
}

launchers="$(awk '$1 == "launcher" { print $2 }' <<< "$facts" | sort -u)"
launcher_names="$(for n in $launchers; do value_of "activity $n" name; done)"
[ "$launcher_names" = "$ACTIVITY" ] \
  || fail "its launcher activities are '$(tr '\n' ' ' <<< "$launcher_names" | sed 's/ $//')', not $ACTIVITY alone"
activity="activity $launchers"

orientation="$(value_of "$activity" screenOrientation)"
[ "$orientation" = "$FULL_USER" ] \
  || fail "$ACTIVITY's screenOrientation is '${orientation:-nothing}', not fullUser ($FULL_USER)"
changes="$(value_of "$activity" configChanges)"
[[ "$changes" =~ ^0x[0-9a-f]+$ ]] || fail "$ACTIVITY's configChanges is '${changes:-nothing}', not a set of flags"
[ $((changes & DISPLAY_CHANGES)) -eq "$DISPLAY_CHANGES" ] \
  || fail "$ACTIVITY's configChanges $changes lacks some of orientation, screenLayout, screenSize, smallestScreenSize and density ($(printf '0x%x' "$DISPLAY_CHANGES"))"

category="$(value_of application appCategory)"
[ "$category" = "$GAME_CATEGORY" ] || fail "its application's appCategory is '${category:-nothing}', not game ($GAME_CATEGORY)"

if ! unzip -p "$apk" 'classes*.dex' > "$work/classes.dex" 2> "$work/errors.txt"; then
  echo "unzip could not read the APK's dex files: $(tr -d '\r' < "$work/errors.txt" | head -n 3 | tr '\n' ' ')"
  exit 2
fi
grep -q -a -F "$ACTIVITY_DESCRIPTOR" "$work/classes.dex" || fail "the APK's dex files hold no class $ACTIVITY"
