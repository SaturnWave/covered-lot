#!/usr/bin/env bash
# Checks that Google Play Games in an APK waits for the player (P15 item 7, Q114): Google's library for it would start with
# the app, sign the player in by itself and greet them, unless what starts it is out of the manifest
# (Assets/Plugins/Android/GooglePlayGames.androidlib). tools/build-android.sh runs this on a trial APK that is to hold Google
# Play Games, and tools/build-release.sh on the universal APK that bundletool builds from such a bundle, so that both read
# what a phone gets. aapt2, from the Android SDK Unity ships, reads the merged manifest:
#   - no provider of Google's library for it, com.google.android.gms.games.provider and what follows: Android makes a
#     provider as the app starts, and Google's starts the library then;
#   - com.google.android.gms.games.SUPPRESS_GAME_PROFILE_CREATION is true, so that Google does not ask a player without a
#     profile to make one before they press CONNECT;
#   - com.google.android.gms.games.APP_ID names the game (PlayGamesManifest), as a text of digits, which is how Google's
#     library reads it: a short id written plainly is packed as a number. With --without-ids it names none, as in a check of
#     the pipeline without the game's ids.
# Then unzip reads the APK's code: its dex files must hold the class of the game's own piece.
#
# Usage: tools/check-play-games.sh [--without-ids] <aapt2> <apk>
# Exit codes: 0 when the APK holds all of that; 1 when it does not; 2 for a wrong argument, a missing aapt2 or APK, or an
# APK aapt2 or unzip cannot read. For 1 and 2 the one line on standard output says why, with the start of the tool's own
# message when aapt2 or unzip failed. No line holds the game's id.
export LC_ALL=C LANG=C
set -euo pipefail

readonly GAMES=com.google.android.gms.games

has_ids=1
if [ "${1:-}" = --without-ids ]; then
  has_ids=0
  shift
fi

source tools/apk-xml.sh
open_apk "$@"

# The manifest's facts, a line for each: "provider <name>" for each provider of the application's, and "<name> <value>" for
# each meta-data of its. A text stands in quotes there, and a number or a flag without.
dump "$work/manifest.txt" xmltree --file AndroidManifest.xml
facts="$(awk -v android="$ANDROID_NAMESPACE" "$AWK_XMLTREE"'
  /^ *E: / { element($0); next }
  /^ *A: / {
    raw = $0
    sub(/^[^=]*=/, "", raw)
    sub(/ \(Raw: .*\)$/, "", raw)
    attribute($0)
    if (parent != "application") next
    if (name == "provider" && attribute_name == android "name") print "provider " attribute_value
    if (name == "meta-data" && attribute_name == android "name") named = attribute_value
    if (name == "meta-data" && attribute_name == android "value") print named " " raw
  }
' "$work/manifest.txt")"

starts="$(awk -v games="provider $GAMES." 'index($0, games) == 1 { print $2 }' <<< "$facts" | tr '\n' ' ')"
[ -z "$starts" ] || fail "Google Play Games starts with the app, by ${starts% }"
grep -q -x -F "$GAMES.SUPPRESS_GAME_PROFILE_CREATION true" <<< "$facts" \
  || fail "nothing keeps Google from asking the player to make a profile there: $GAMES.SUPPRESS_GAME_PROFILE_CREATION is not true"
named="$(awk -v id="$GAMES.APP_ID" '$1 == id { print $2 }' <<< "$facts")"
if [ "$has_ids" -eq 0 ]; then
  [ -z "$named" ] || fail "it names the game to Google Play Games, though it was given no id"
elif ! [[ "$named" =~ ^\"[0-9]+\"$ ]]; then
  fail "it does not name the game to Google Play Games by a text of digits ($GAMES.APP_ID)"
fi

need_class com.saturnwave.deduce.games.GooglePlayGames
