#!/usr/bin/env bash
# Checks that an APK asks Android for no permission beyond the one the release build may hold (Q200). The closed test's
# release build sends nothing anywhere, as its store listing and privacy policy say, so it must not hold INTERNET:
# without it, Android lets the game open no connection at all. The change that opens the pages that ask Unity Cloud to
# every player (ReleaseManifest) allows INTERNET here too. tools/build-release.sh runs this on the universal APK that
# bundletool builds from the bundle, so that it reads what a phone gets. aapt2, from the Android SDK Unity ships, dumps
# the merged manifest's permissions. The one always allowed is the package's own
# DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION, which AndroidX declares at the signature level and asks for itself, so that no
# other app can reach the receivers it registers. A build with Google Play's billing (P15 item 6) must ask for the
# permission to sell, com.android.vending.BILLING, and may ask for INTERNET and ACCESS_NETWORK_STATE: Google's billing
# library brings all three, the last two to report to Google how its calls went. One with Google's ads (P15 item 5) must ask
# for the phone's advertising id, and may ask for those two, for the three of Android's own service for ads, which its ad
# library brings along, and for WAKE_LOCK and FOREGROUND_SERVICE, which that library's own work in the background does.
# Google Play Games (P15 item 7) speaks with Google's own app on the phone, and so asks for nothing. The
# development and the trial APK keep INTERNET, for the pages that ask Unity Cloud and Unity's profiler, so
# tools/build-android.sh does not run this check.
#
# Usage: tools/check-permissions.sh [--billing] [--ads] [--play-games] <aapt2> <apk>
#   --billing: the APK is to hold Google Play's billing;
#   --ads: the APK is to hold Google's ads;
#   --play-games: the APK is to hold Google Play Games.
# Exit codes: 0 when the APK asks for no other permission, and for the one of each part it is to hold; 1 when it does not
# hold to that; 2 for a wrong argument, a missing aapt2 or APK, or an APK aapt2 cannot read. For 1 and 2 the one line on
# standard output says why, with the start of aapt2's own message when aapt2 failed.
export LC_ALL=C LANG=C
set -euo pipefail

readonly PACKAGE=com.saturnwave.deduce
readonly TO_SELL=com.android.vending.BILLING
readonly AD_ID=com.google.android.gms.permission.AD_ID
readonly NETWORK="android.permission.INTERNET android.permission.ACCESS_NETWORK_STATE"
readonly ANDROIDS_ADS="android.permission.ACCESS_ADSERVICES_AD_ID android.permission.ACCESS_ADSERVICES_ATTRIBUTION android.permission.ACCESS_ADSERVICES_TOPICS"
allowed="$PACKAGE.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION"

# The permission by which each part shows that the APK holds it.
needed=()
while [ "$#" -gt 0 ]; do
  case "$1" in
    --billing) needed+=("$TO_SELL"); allowed="$allowed $TO_SELL $NETWORK" ;;
    --ads) needed+=("$AD_ID"); allowed="$allowed $AD_ID $ANDROIDS_ADS $NETWORK android.permission.WAKE_LOCK android.permission.FOREGROUND_SERVICE" ;;
    --play-games) ;;
    *) break ;;
  esac
  shift
done
if [ "$#" -ne 2 ]; then
  echo "usage: tools/check-permissions.sh [--billing] [--ads] [--play-games] <aapt2> <apk>"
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
if ! MSYS_NO_PATHCONV=1 "$aapt2" dump permissions "$apk" > "$work/dump.txt" 2> "$work/errors.txt"; then
  echo "aapt2 dump permissions failed: $(tr -d '\r' < "$work/errors.txt" | head -n 3 | tr '\n' ' ')"
  exit 2
fi
tr -d '\r' < "$work/dump.txt" > "$work/permissions.txt"
if ! awk -v package="package: $PACKAGE" '$0 == package { found = 1 } END { exit found ? 0 : 1 }' "$work/permissions.txt"; then
  echo "aapt2 names no package $PACKAGE in the APK's permissions"
  exit 2
fi

# aapt2 writes "uses-permission: name='<name>'" for each permission the app asks for ("uses-permission-sdk-23: ..." for
# one asked from Android 6 on) and "permission: <name>" for each it declares; only the asked ones are read here.
awk '
  /^uses-permission[^:]*: name=\047/ {
    name = $0
    sub(/^[^\047]*\047/, "", name)
    sub(/\047.*$/, "", name)
    print name
  }
' "$work/permissions.txt" | sort -u > "$work/asked.txt"
unexpected="$(awk -v allowed=" $allowed " 'index(allowed, " " $0 " ") == 0' "$work/asked.txt")"
if [ -n "$unexpected" ]; then
  echo "it asks for $(tr '\n' ' ' <<< "$unexpected" | sed 's/ $//'), beyond $allowed"
  exit 1
fi
for permission in ${needed[@]+"${needed[@]}"}; do
  if ! grep -q -x -F "$permission" "$work/asked.txt"; then
    echo "it does not ask for $permission, so it does not hold what it is to"
    exit 1
  fi
done
