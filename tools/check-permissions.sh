#!/usr/bin/env bash
# Checks that an APK asks Android for no permission beyond the one the release build may hold (Q200). The closed test's
# release build sends nothing anywhere, as its store listing and privacy policy say, so it must not hold INTERNET:
# without it, Android lets the game open no connection at all. The change that opens the pages that ask Unity Cloud to
# every player (ReleaseManifest) allows INTERNET here too. tools/build-release.sh runs this on the universal APK that
# bundletool builds from the bundle, so that it reads what a phone gets. aapt2, from the Android SDK Unity ships, dumps
# the merged manifest's permissions. The one allowed is the package's own DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION,
# which AndroidX declares at the signature level and asks for itself, so that no other app can reach the receivers it
# registers. The development and the trial APK keep INTERNET, for the pages that ask Unity Cloud and Unity's profiler, so
# tools/build-android.sh does not run this check.
#
# Usage: tools/check-permissions.sh <aapt2> <apk>
# Exit codes: 0 when the APK asks for no other permission; 1 when it does; 2 for a wrong argument, a missing aapt2 or
# APK, or an APK aapt2 cannot read. For 1 and 2 the one line on standard output says why, with the start of aapt2's own
# message when aapt2 failed.
export LC_ALL=C LANG=C
set -euo pipefail

readonly PACKAGE=com.saturnwave.deduce
readonly ALLOWED="$PACKAGE.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION"

if [ "$#" -ne 2 ]; then
  echo "usage: tools/check-permissions.sh <aapt2> <apk>"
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
unexpected="$(awk -v allowed="$ALLOWED" '
  /^uses-permission[^:]*: name=\047/ {
    name = $0
    sub(/^[^\047]*\047/, "", name)
    sub(/\047.*$/, "", name)
    if (name != allowed) print name
  }
' "$work/permissions.txt" | sort -u)"
if [ -n "$unexpected" ]; then
  echo "it asks for $(tr '\n' ' ' <<< "$unexpected" | sed 's/ $//'), beyond $ALLOWED"
  exit 1
fi
